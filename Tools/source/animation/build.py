"""Keys -> curves in Blender -> bones. args: [240]. Writes ctl.blend, sol60.npz, sol240.npz and prints the measures."""
import bpy,sys,os,numpy as np,time; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
import keys as K; from solve import *
bpy.ops.wm.read_factory_settings(use_empty=True); FC={}
for ctl,chs in K.C.items():
    if ctl.startswith('pe_'): chs={'calcanhar':chs['calcanhar']}
    o=bpy.data.objects.new('CTL_'+ctl,None); bpy.context.scene.collection.objects.link(o)
    for n,ks in chs.items():
        for f,v in ks: o[n]=float(v); o.keyframe_insert(f'["{n}"]',frame=f)
        fc=[c for c in (o.animation_data.action.layers[0].strips[0].channelbags[0].fcurves) if c.data_path==f'["{n}"]'][0]
        for q in fc.keyframe_points: q.interpolation='BEZIER'; q.handle_left_type=q.handle_right_type='AUTO_CLAMPED'
        fc.update(); FC[ctl+'.'+n]=fc
bpy.ops.wm.save_as_mainfile(filepath=D+'/ctl.blend')
WRAP={'quadril.f':K.TRAVEL}
for n in('quadril.yaw','peito.yaw','cabeca.yaw','maos.az','machado.yaw'): WRAP[n]=-360
def ease(x): return x*x*(3-2*x)
def foot(side,t):
    c=K.C[side]; f,r,y=c['ini']; ev=sorted([(a,b,'p',(F,R_,Y,h)) for a,b,F,R_,Y,h in c['passos']]+[(a,b,'g',(Y,)) for a,b,Y in c['giros']]); air=0; toe=0
    for a,b,k,v in ev:
        if t<a: break
        x=min(1,(t-a)/(b-a))
        if k=='p':
            g=.5*x*x*x*(x*(6*x-15)+10)+.5*ease(x); f,r=f+(v[0]-f)*g,r+(v[1]-r)*g; y=y+(v[2]-y)*ease(x); air=v[3]*np.sin(np.pi*x) if x<1 else 0; toe=np.sin(np.pi*x)*16
        else: y=y+(v[0]-y)*ease(x)
    return f,r,y,max(0.,air),toe
def sample(times):
    ch={}; lp=np.floor(times/K.PERIOD)
    for n,fc in FC.items(): ch[n]=np.array([fc.evaluate(float(t-l*K.PERIOD)) for t,l in zip(times,lp)])+lp*WRAP.get(n,0)
    ft={}
    for side,l in(('pe_E','Left'),('pe_D','Right')):
        q=np.array([foot(side,t-l_*K.PERIOD) for t,l_ in zip(times,lp)]); hl=ch.pop(side+'.calcanhar'); ft[l]=dict(f=q[:,0]+lp*K.TRAVEL,r=q[:,1],yaw=q[:,2]-360*lp,air=q[:,3],heel=hl,toe=np.minimum(q[:,4],hl))
    return ch,ft
loops=2; t60=np.arange(0,loops*K.PERIOD,1.); t0=time.time()
ch,ft=sample(t60); info={}; full,axe,arms=solve(ch,ft,60,None,info); print('SOLVE',round(time.time()-t0,1))
full=cloth(full,60); np.savez(D+'/sol60.npz',full=full,axe=axe,t=t60); print('CLOTH',round(time.time()-t0,1))
if '240' in sys.argv:
    t=np.arange(0,loops*K.PERIOD-1+.001,.25); ch2,ft2=sample(t); a2={l:tuple(smooth(np.interp(t,t60,x)[:,None],3)[:,0] for x in arms[l]) for l in arms}
    f2,ax2,_=solve(ch2,ft2,240,a2); f2=cloth(f2,240); np.savez(D+'/sol240.npz',full=f2,axe=ax2,t=t)
# ---------------------------------------------------------------- measures of one loop
n=K.PERIOD; P=full[:n+1,:,:3,3]; J=lambda b:P[:,i_(b)]
print('MED perna curta (mm):',[(int(i),round(float(info['legLeft'][i]*1000)),round(float(info['legRight'][i]*1000))) for i in range(n) if max(info['legLeft'][i],info['legRight'][i])>.01])
for l in('Left','Right'):
    m=info['hand'+l][:n]; b=info['bend'+l][:n]; to=info['tor'+l][:n]; print(f'MED mao {l}: fora do cabo max {m.max()*1000:.0f} mm @{m.argmax()} | punho dobra max {b.max():.0f} @{b.argmax()} | torcao max {abs(to).max():.0f} @{abs(to).argmax()} | cotovelo p/ dentro min {info["elbow"+l][:n].min():.2f} | joelho {info["knee"+l][:n].min():.3f}@{info["knee"+l][:n].argmin()}')
    q=J(l+'ToeBase'); f=ft[l]; on=(f['air'][1:n]==0)&(f['air'][:n-1]==0); v=np.linalg.norm(np.diff(q[:n,:2],axis=0),axis=1)*60; print(f'MED pe {l}: apoio {on.sum()} quadros, desliza max {v[on].max():.3f} m/s, media {v[on].mean():.4f}')
for l in('Left','Right'): print('TOR',l,' '.join(f'{i}:{info["tor"+l][i]:.0f}/{info["bend"+l][i]:.0f}' for i in range(0,n,4)))
print('MED aproximacao do machado max %.2f @%d'%(info['off'][:n].max(),info['off'][:n].argmax()))
hd=axe[:,:3,3]+axe[:,:3,2]*.435; sp=np.linalg.norm(np.diff(hd,axis=0),axis=1)*60; print('VEL machado',' '.join(f'{i}:{sp[i]:.0f}' for i in range(0,n,3)))
for c in K.CONTACTS: q=hd[c]-P[c,i_('Hips')]; print('CONTATO',c,round(c/60*1000),'ms cabeca do machado frente %.2f lado %.2f altura %.2f'%(-q[1],-q[0],hd[c,2]),'veloc %.0f'%sp[c-1])
for b in('Hips','Spine2','Head','RightArm','LeftArm','RightHand','LeftHand','RightForeArm','LeftForeArm','LeftLeg','RightLeg'):
    a=np.linalg.norm(np.diff(J(b),2,axis=0),axis=1)*3600; w=np.degrees(np.linalg.norm(logv(full[1:n,i_(b),:3,:3]@full[:n-1,i_(b),:3,:3].transpose(0,2,1)),axis=-1)); print(f'JUNTA {b}: acel max {a.max():.0f} @{a.argmax()+1} | giro max {w.max():.0f} graus/quadro @{w.argmax()}')