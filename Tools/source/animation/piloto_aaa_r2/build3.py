"""keys3 -> curves -> bones. args: [seco] (no cloth, for poses) [240]. Writes ctl3.blend, c3_60.npz, c3_240.npz and prints the goals measured."""
import bpy,sys,os,time,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
import keys3 as K; from solve import *
DRY='seco' in sys.argv; LOOPS=2
bpy.ops.wm.read_factory_settings(use_empty=True); FC={}
for ctl,chs in K.C.items():
    o=bpy.data.objects.new('CTL_'+ctl,None); bpy.context.scene.collection.objects.link(o)
    for n,ks in chs.items():
        for f,v in ks: o[n]=float(v); o.keyframe_insert(f'["{n}"]',frame=f)
        fc=[c for c in o.animation_data.action.layers[0].strips[0].channelbags[0].fcurves if c.data_path==f'["{n}"]'][0]
        for q in fc.keyframe_points: q.interpolation='BEZIER'; q.handle_left_type=q.handle_right_type='AUTO_CLAMPED'
        fc.update(); FC[ctl+'.'+n]=fc
bpy.ops.wm.save_as_mainfile(filepath=D+'/ctl3.blend')
WRAP={'quadril.f':K.TRAVEL}
for n in('quadril.yaw','peito.yaw','cabeca.yaw','maos.az','machado.yaw'): WRAP[n]=K.TURN
def herm(X,Y,x):
    X,Y=np.array(X,float),np.array(Y,float); m=np.gradient(Y,X); m[0]=m[-1]=0; i=min(max(np.searchsorted(X,x,'right')-1,0),len(X)-2); h=X[i+1]-X[i]; t=(x-X[i])/h; return (2*t**3-3*t**2+1)*Y[i]+(t**3-2*t**2+t)*h*m[i]+(-2*t**3+3*t**2)*Y[i+1]+(t**3-t**2)*h*m[i+1]
S=lambda x:(lambda q:q*q*(3-2*q))(min(1,max(0,x)))
PG=((0,.25,.5,.75,.9,1),(0,.16,.50,.85,.98,1)); PZ=((0,.15,.4,.7,.92,1),(0,.6,1,.7,.15,0)); BALL=float(h0('LeftToeBase')[2])
def foot(side,t,hip):
    """hip(t): f, r, u, yaw inside this loop. Returns ball f, r, height over the floor, yaw, toe, heel."""
    c=K.FEET[side]; f,r,y,heel=c['ini']; air=toe=0.; ev=c['ev']
    for n,e in enumerate(ev):
        k,a,b=e[:3]
        if k=='p' and a-4<t<a: heel=heel+(e[7]-heel)*S((t-a+4)/4)
        if k=='a' and a-5<t<a: heel=heel+(62-heel)*S((t-a+5)/5)
        if t<a: break
        x=min(1,(t-a)/(b-a))
        if k=='g': y=y+(e[3]-y)*S(x); heel=heel+(e[4]-heel)*S(x*1.6)
        elif k=='p':
            F,R_,Y,h,off,pk,end=e[3:]; g=herm(*PG,x); f+=(F-f)*g; r+=(R_-r)*S(x); y+=(Y-y)*S(x); heel=herm((0,.3,.6,.85,1),(off,pk,pk*.7,max(8,end),end),x) if x<1 else end; air=max(0.,h*herm(*PZ,x)) if x<1 else 0.; toe=heel*S(x*4) if x<.8 else heel*S((1-x)*5)
        else:
            F,R_,Y,end,ks=e[3:]
            if x>=1: f,r,y,heel,air,toe=F,R_,Y,end,0.,0.; continue
            T_=[q[0] for q in ks]; v=[float(np.interp(t,T_,[q[j] for q in ks])) if len(ks)<3 else float(pchip(T_,[q[j] for q in ks],t)) for j in(1,2,3,4,5)]
            hf,hr,hu,hy=hip(t); q=np.radians(hy); pf=hf+np.cos(q)*v[0]+np.sin(q)*v[1]; pr=hr-np.sin(q)*v[0]+np.cos(q)*v[1]; pz=max(0,hu+v[2]-BALL)
            w0=S((t-a)/getattr(K,'SALTO',{}).get(a,4.5)); w1=S((b-t)/getattr(K,'POUSO',{}).get(b,3.5)); py=hy+v[4]
            f,r,air,y,heel=f+(pf-f)*w0,r+(pr-r)*w0,pz*w0,y+(py-y)*w0,62+(v[3]-62)*w0
            f,r,air,y,heel=F+(f-F)*w1,R_+(r-R_)*w1,air*w1,Y+(y-Y)*w1,end+(heel-end)*w1; toe=heel*min(w0,w1)
    return f,r,air,y,toe,heel
def pchip(X,Y,x):
    X,Y=np.array(X,float),np.array(Y,float); x=min(max(x,X[0]),X[-1]); d=np.diff(Y)/np.diff(X); m=np.zeros(len(X))
    for i in range(1,len(X)-1): m[i]=0 if d[i-1]*d[i]<=0 else 2*d[i-1]*d[i]/(d[i-1]+d[i])
    i=min(max(np.searchsorted(X,x,'right')-1,0),len(X)-2); h=X[i+1]-X[i]; t=(x-X[i])/h; return (2*t**3-3*t**2+1)*Y[i]+(t**3-2*t**2+t)*h*m[i]+(-2*t**3+3*t**2)*Y[i+1]+(t**3-t**2)*h*m[i+1]
def sample(times):
    lp=np.minimum(np.floor(times/K.PERIOD),LOOPS-1); lt=times-lp*K.PERIOD; ch={n:np.array([fc.evaluate(float(t)) for t in lt])+lp*WRAP.get(n,0) for n,fc in FC.items()}; ch['_dir']=95; ch['_solta']=.8; ch['_lim']=1.1; ch['_firme']=[(l*K.PERIOD+112,l*K.PERIOD+122,l*K.PERIOD+138) for l in range(LOOPS)]
    hip=lambda t:tuple(FC['quadril.'+n].evaluate(float(t)) for n in('f','r','u','yaw')); ft={}
    for side,l in(('pe_E','Left'),('pe_D','Right')):
        q=np.array([foot(side,t,hip) for t in lt]); ft[l]=dict(f=q[:,0]+lp*K.TRAVEL,r=q[:,1],air=q[:,2],yaw=q[:,3]+lp*K.TURN,toe=np.clip(q[:,4],0,np.maximum(q[:,5],0)),heel=q[:,5])
    return ch,ft
E=LOOPS*K.PERIOD; t60=np.arange(0,E+1.); t0=time.time(); ch,ft=sample(t60); info={}; full,axe,arms=solve(ch,ft,60,None,info); print('SOLVE',round(time.time()-t0,1))
if not DRY: full=cloth(full,60); print('CLOTH',round(time.time()-t0,1))
np.savez(D+'/c3_60.npz',full=full,axe=axe,t=t60)
if '240' in sys.argv:
    t=np.arange(0,E+.001,.25); ch2,ft2=sample(t); a2={l:tuple(smooth(np.interp(t,t60,x)[:,None],2)[:,0] for x in arms[l]) for l in arms}; f2,ax2,_=solve(ch2,ft2,240,a2); f2=cloth(f2,240); np.savez(D+'/c3_240.npz',full=f2,axe=ax2,t=t)
# ---------------------------------------------------------------- goals
n=K.PERIOD; P=full[:n+1,:,:3,3]; J=lambda b:P[:,i_(b)]
def worst(x): i=int(np.argmax(x)); return f'{x[i]:.2f} @{i}'
u=axe[:n+1,:3,2]; head=axe[:n+1,:3,3]+u*.435; ang=np.degrees(np.arccos(np.clip((u[1:]*u[:-1]).sum(-1),-1,1))); sp=np.linalg.norm(np.diff(head,axis=0),axis=1)*60
for a,b in K.CUTS: print(f'META corte {a}->{b}: {b-a} quadros, {ang[a:b].sum():.0f} graus; ponta max {sp[a:b+3].max():.0f} m/s')
print('META giro: volta em 0,35 s: %.0f graus (tronco)'%max(abs(ch['peito.yaw'][i+21]-ch['peito.yaw'][i]) for i in range(43,55)))
B=[i_(b) for b in('Hips','Spine2','Head','RightHand','LeftHand','LeftFoot','RightFoot')]
for a,b in K.HOLDS: v=np.linalg.norm(np.diff(P[a:b+1][:,B],axis=0),axis=-1)*60; print(f'META pose {a}->{b}: {(b-a)/60:.2f} s, velocidade media {v.mean():.2f} m/s, machado {ang[a:b].mean():.1f} graus/quadro')
fd=np.linalg.norm((J('LeftToeBase')-J('RightToeBase'))[:,:2],axis=1); leg=lambda l:np.linalg.norm(J(l+'Foot')-J(l+'UpLeg'),axis=1)/.8665
for c in K.GROUND+tuple(a+4 for a,b in K.HOLDS): print(f'META pes no quadro {c}: {fd[c]:.2f} m entre eles; perna E {leg("Left")[c]*100:.0f}% D {leg("Right")[c]*100:.0f}% esticada')
hu=J('Hips')[:,2]; top=np.where(hu>hu.max()-.15)[0]; print(f'META salto: quadril sobe {hu.max()-hu[0]:.2f} m, acima de {hu.max()-.15:.2f} por {len(top)/60:.2f} s, desce do quadro {top[-1]} ao 111; giro sobe {hu[48:66].max()-hu[0]:.2f}')
for a,b in((0,14),(24,34),(43,64),(74,111)): print(f'META arranque {a}->{b}: {ch["quadril.f"][b]-ch["quadril.f"][a]:.2f} m')
sl=full[:n+1,i_('Spine2'),:3,:3];
for l in('Left','Right'):
    print('MED perna curta',l,worst(info['leg'+l][:n]*1000),'mm; quadros',np.where(info['leg'+l][:n]>.015)[0].tolist())
    q=J(l+'ToeBase'); on=(ft[l]['air'][1:n+1]==0)&(ft[l]['air'][:n]==0); v=np.linalg.norm(np.diff(q[:,:2],axis=0),axis=1)*60*on; print('MED pe',l,'deslize max',worst(v),'media %.4f'%v[on].mean(),'joelho min %.2f @%d'%(info['knee'+l][:n].min(),info['knee'+l][:n].argmin()))
    w=(1-ch['braco.solta'][:n+1]) if l=='Left' else np.ones(n+1); ok=w>.99; print('MED mao',l,'fora do cabo quando segura',worst(info['hand'+l][:n+1]*1000*ok),'mm; punho',worst(info['bend'+l][:n+1]*ok),'; torcao',worst(abs(info['tor'+l][:n+1])*ok),'; cotovelo min %.2f'%info['elbow'+l][:n].min())
S_=axe[:n+1,:3,3][:,None]+u[:,None]*np.linspace(.17,.70,8)[None,:,None]; Bl=np.concatenate([S_+axe[:n+1,:3,0][:,None]*w for w in(-.27,0,.27)],1); z=Bl[:,:,2].min(1); print('MED machado abaixo do chao',[(int(i),round(float(z[i]),2)) for i in np.where(z<0)[0]]); print('MED puxada',worst(info['off'][:n]))
for c in K.HITS: q=head[c]-P[c,i_('Hips')]; print('CONTATO',c,round(c/60*1000),'ms frente %.2f lado %.2f altura %.2f'%(-q[1],-q[0],head[c,2]))
