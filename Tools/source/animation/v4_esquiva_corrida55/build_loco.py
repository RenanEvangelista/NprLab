"""keys_loco -> curves -> bones. args: [240]. Writes ctl_loco.blend, loco60.npz, loco240.npz."""
import bpy,sys,os,time,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
TAG='_D' if os.environ.get('LADO')=='D' else ''
import keys_loco as K; from solve import *
Z0=np.load(D+'/c3_60.npz')['axe'][141]; u0,x0=Z0[:3,2],Z0[:3,0]; b1=nrm(np.array([0,0,1.])-u0[2]*u0); FIO=float(np.degrees(np.arctan2(x0@np.cross(u0,b1),x0@b1))); print('FIO da guarda',round(FIO))
if not K.C['machado']['fio']: K.C['machado']['fio']=[(0,FIO),(K.END,FIO)]                       # same edge as the first pose of the combo
bpy.ops.wm.read_factory_settings(use_empty=True); FC={}
for ctl,chs in K.C.items():
    o=bpy.data.objects.new('CTL_'+ctl,None); bpy.context.scene.collection.objects.link(o)
    for n,ks in chs.items():
        ks=dict(ks)                                                                         # same frame twice: the last one wins
        for f,v in sorted(ks.items()): o[n]=float(v); o.keyframe_insert(f'["{n}"]',frame=f)
        fc=[c for c in o.animation_data.action.layers[0].strips[0].channelbags[0].fcurves if c.data_path==f'["{n}"]'][0]
        for q in fc.keyframe_points: q.interpolation='BEZIER'; q.handle_left_type=q.handle_right_type='AUTO_CLAMPED'
        fc.update(); FC[ctl+'.'+n]=fc
bpy.ops.wm.save_as_mainfile(filepath=D+'/ctl_loco'+TAG+'.blend')
# ---- path along s
ss=np.arange(-3,45,.01); kap=np.zeros_like(ss)
for a,b,k in K.BEND: kap[(ss>=a)&(ss<b)]=k
ker=np.hanning(161); ker/=ker.sum(); kap=np.convolve(kap,ker,'same'); hd=np.cumsum(kap)*.01; px=np.cumsum(np.cos(hd))*.01; py=np.cumsum(np.sin(hd))*.01; z=np.argmin(abs(ss)); px-=px[z]; py-=py[z]; hd-=hd[z]
def path(s,r): h=np.interp(s,ss,hd); return np.interp(s,ss,px)+np.sin(h)*r, -np.interp(s,ss,py)+np.cos(h)*r, np.degrees(h)     # left is -r
def herm(X,Y,x):
    """Cubic through points, flat at both ends."""
    X,Y=np.array(X,float),np.array(Y,float); m=np.gradient(Y,X); m[0]=m[-1]=0; i=min(max(np.searchsorted(X,x,'right')-1,0),len(X)-2); h=X[i+1]-X[i]; t=(x-X[i])/h; return (2*t**3-3*t**2+1)*Y[i]+(t**3-2*t**2+t)*h*m[i]+(-2*t**3+3*t**2)*Y[i+1]+(t**3-t**2)*h*m[i+1]
PG=((0,.25,.5,.75,.9,1),(0,.165,.50,.865,.985,1)); PZ=((0,.12,.3,.5,.75,.92,1),(0,.52,1,.95,.62,.17,0))
def foot(side,t):
    ev=sorted(K.FEET[side]); f,r,y=K.INI[side]; air=toe=0.; heel=6. if side=='pe_D' else 0.; land=-99
    for n,(a,b,F,R_,Y,h,off,pk,kind) in enumerate(ev):
        if kind=='p':
            lead=min(9,max(4,a-land-1))
            if a-lead<t<a: x=(t-a+lead)/lead; q=x*x*(3-2*x); heel=heel+(off-heel)*q
        if t<a: break
        x=min(1,(t-a)/(b-a)); e=x*x*(3-2*x)
        if kind=='p':
            f=f+(F-f)*herm(*PG,x); r=r+(R_-r)*e; y=y+(Y-y)*e; end=6. if side=='pe_D' and Y in(-52,128) and n in(len(ev)-1,) else 0.
            heel=herm((0,.28,.52,.78,.92,1),(off,pk,pk*.66,18,-4,end),x) if x<1 else end; air=max(0.,h*herm(*PZ,x)) if x<1 else 0.; toe=heel*min(1,x/.25) if x<1 else 0.; land=b
        else: y=y+(Y-y)*e; heel=heel+(28*np.sin(np.pi*x) if x<1 else 0)
    return f,r,y,air,toe,heel
def sample(times):
    ch={n:np.array([fc.evaluate(float(t)) for t in times]) for n,fc in FC.items()}; s=ch['quadril.f']; fps=60/(times[1]-times[0]); v=np.gradient(s)*fps; k=np.interp(s,ss,kap)
    bank=(np.degrees(np.arctan(v*v*k/9.8))*.62); bank[v<0]=0; bank=smooth(bank[:,None],5*fps/60)[:,0]                          # into the curve, a bit less than physics asks
    ch['quadril.lado']=ch['quadril.lado']-bank*.8; ch['peito.lado']=ch['peito.lado']-bank; ch['quadril.r']=ch['quadril.r']-np.tan(np.radians(bank*.8))*.80; ch['quadril.u']=ch['quadril.u']-abs(bank)*.0015; ch['cabeca.yaw']=ch['cabeca.yaw']+bank*.9; ch['peito.yaw']=ch['peito.yaw']+bank*.4; ch['machado.yaw']=ch['machado.yaw']+bank*.7; ch['machado.arfagem']=ch['machado.arfagem']+abs(bank)*.35
    X_,Y_,H=path(s,ch['quadril.r']); ch['quadril.f'],ch['quadril.r']=X_,Y_
    for n in K.YAWS: ch[n]=ch[n]+H
    ft={}
    for side,l in(('pe_E','Left'),('pe_D','Right')):
        q=np.array([foot(side,t) for t in times]); a,b,h=path(q[:,0],q[:,1]); ft[l]=dict(f=a,r=b,yaw=q[:,2]+h,air=q[:,3],toe=q[:,4],heel=q[:,5])
    return ch,ft,H,bank
t60=np.arange(0,K.END+1.); t0=time.time(); ch,ft,H,bank=sample(t60); info={}; ch['_dir']=95; ch['_solta']=.7; ch['_lim']=.95; full,axe,arms=solve(ch,ft,60,None,info); print('SOLVE',round(time.time()-t0,1))
full=cloth(full,60,K.CYC/60); np.savez(D+'/loco60'+TAG+'.npz',full=full,axe=axe,t=t60,head=H); print('CLOTH',round(time.time()-t0,1))
if '240' in sys.argv:
    t=np.arange(0,K.END+.001,.25); ch2,ft2,H2,_=sample(t); a2={l:tuple(smooth(np.interp(t,t60,x)[:,None],3)[:,0] for x in arms[l]) for l in arms}; f2,ax2,_=solve(ch2,ft2,240,a2); f2=cloth(f2,240,K.CYC/60); np.savez(D+'/loco240.npz',full=f2,axe=ax2,t=t,head=H2)
print('MARCAS',{k:v for k,v in K.CLIPS.items()},'fim',K.END)
P=full[:,:,:3,3]; J=lambda b:P[:,i_(b)]; T=len(t60)
def worst(x): i=int(np.argmax(x)); return f'{x[i]:.2f} @{i}'
for l in('Left','Right'):
    lg=info['leg'+l]; bad=np.where(lg>.01)[0]; print('MED perna curta',l,worst(lg*1000),'mm; quadros',bad[:40].tolist())
    q=J(l+'ToeBase'); on=(ft[l]['air'][1:]==0)&(ft[l]['air'][:-1]==0); v=np.linalg.norm(np.diff(q[:,:2],axis=0),axis=1)*60*on; print('MED pe',l,'deslize max',worst(v),'media %.4f'%v[on].mean()); an=J(l+'Foot')[:,2]; print('MED tornozelo min %.3f'%an.min(),'bola min %.3f'%q[:,2].min(),'joelho min',round(float(info['knee'+l].min()),3),'@',int(info['knee'+l].argmin()))
    print('MED mao',l,'fora',worst(info['hand'+l]*1000),'mm; punho',worst(info['bend'+l]),'; torcao',worst(abs(info['tor'+l])),'; cotovelo min %.2f'%info['elbow'+l].min())
S=axe[:,:3,3][:,None]+axe[:,:3,2][:,None]*np.linspace(.17,.70,8)[None,:,None]; B=np.concatenate([S+axe[:,:3,0][:,None]*w for w in(-.27,0,.27)],1); print('MED machado altura min',worst(-B[:,:,2].min(1)))
for l in('Left','Right'):
    for a,b in((l+'UpLeg',l+'Leg'),(l+'Leg',l+'Foot')):
        A_,B_=J(a)[:,None],J(b)[:,None]; dd=B_-A_; q=np.clip(dot(B-A_,dd)/dot(dd,dd),0,1); m=np.linalg.norm(B-A_-dd*q,axis=-1).min(1); print('MED machado x',a,'menor distancia',f'{m.min():.2f} @{int(m.argmin())}')
for l in('Left','Right'): print('TOR',l,' '.join(f'{i}:{info["tor"+l][i]:.0f}/{info["bend"+l][i]:.0f}' for i in range(100,T-100,12)))
print('MED chao',[(i,round(float(x),2)) for i,x in enumerate(B[:,:,2].min(1)) if x<.04][::3])
a,b=K.CLIPS['corrida']; h_=i_('Hips'); print('MED emenda da corrida, maior diferenca por osso (mm):',sorted([(round(float(np.linalg.norm((full[a,j,:3,3]-full[a,h_,:3,3])-(full[b,j,:3,3]-full[b,h_,:3,3]))*1000)),n) for j,n in enumerate(N)])[-4:])
a,b=0,120; print('MED emenda da guarda (mm):',sorted([(round(float(np.linalg.norm(full[a,j,:3,3]-full[b,j,:3,3])*1000)),n) for j,n in enumerate(N)])[-3:])
Zc=np.load(D+'/c3_60.npz')['full'][0]; print('MED contra o quadro 0 do combo (mm):',sorted([(round(float(np.linalg.norm(full[0,j,:3,3]-Zc[j,:3,3])*1000)),n) for j,n in enumerate(N) if 'ca' not in n[:2]])[-3:],'giro da mao',[round(float(np.degrees(np.linalg.norm(logv(full[:1,i_(l+'Hand'),:3,:3]@Zc[None,i_(l+'Hand'),:3,:3].transpose(0,2,1)))))) for l in('Left','Right')])
print('MED puxada do machado',worst(info['off']),'bank',worst(abs(bank)))
for b in('Hips','Spine2','Head','RightHand','LeftHand','LeftForeArm','LeftLeg','RightLeg'):
    a=np.linalg.norm(np.diff(J(b),2,axis=0),axis=1)*3600; w=np.degrees(np.linalg.norm(logv(full[1:,i_(b),:3,:3]@full[:-1,i_(b),:3,:3].transpose(0,2,1)),axis=-1)); print('JUNTA',b,'acel',worst(a),'giro/quadro',worst(w))
