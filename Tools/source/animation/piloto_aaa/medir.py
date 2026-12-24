"""Conference table of the directive, measured on the bones. args: clip offset; HITS and BLOWS come from keys_<clip>. 60 fps, peaks refined between frames."""
import sys,os,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
clip,off=sys.argv[-2],int(sys.argv[-1]); K=__import__('keys_'+clip); Z=np.load(f'{D}/{clip}_60.npz'); F=Z['full'][off:off+K.PERIOD+1]; A=Z['axe'][off:off+K.PERIOD+1]; n=len(F)
J=lambda b:F[:,i_(b),:3,3]
def spin(R): 
    w=logv(R[1:]@R[:-1].transpose(0,2,1)); return np.degrees(np.linalg.norm(w,axis=-1))*60
def dirspin(v): v=nrm(v); return np.degrees(np.arccos(np.clip((v[1:]*v[:-1]).sum(-1),-1,1)))*60
W_=dict(quadril=spin(F[:,i_('Hips'),:3,:3]),peito=spin(F[:,i_('Spine2'),:3,:3]),braco=dirspin(J('RightHand')-J('RightArm')),machado=dirspin(A[:,:3,2]))
tip=A[:,:3,3]+A[:,:3,2]*.62; vt=np.linalg.norm(np.diff(tip,axis=0),axis=1)*60
def yaw(b): x=F[:,i_(b),:3,:3]@np.linalg.inv(M0[i_(b),:3,:3]); return np.degrees(np.unwrap(np.arctan2(x[:,1,0],x[:,0,0])))
yh,yc=yaw('Hips'),yaw('Spine2'); sep=yc-yh; sep-=360*np.round(np.median(sep)/360)
SEG=[('Head','HeadTop_End',.081),('Hips','Neck',.497)]+[(s+a,s+b,m) for s in('Left','Right') for a,b,m in(('Arm','ForeArm',.028),('ForeArm','Hand',.022),('UpLeg','Leg',.10),('Leg','Foot',.0465),('Foot','ToeBase',.0145))]
com=sum(m*(J(a)+J(b))/2 for a,b,m in SEG)/sum(m for *_,m in SEG)
def peak(w,a,b):
    a=max(a,1); b=min(b,len(w)-2); i=a+int(np.argmax(w[a:b+1])); y0,y1,y2=w[i-1],w[i],w[i+1]; d=y0-2*y1+y2; return i+.5+(0 if abs(d)<1e-9 else np.clip(.5*(y0-y2)/d,-.5,.5)),y1
print('CLIPE',clip)
HB=[h for h in K.HITS]; B=list(K.BLOWS.values()); prev=None
for bn,(a,c,e) in K.BLOWS.items():
    g=max(a,c-14); pk={k:peak(w,g,min(c+3,n-3)) for k,w in W_.items()}; t=[pk[k][0]/60*1000 for k in pk]; print(f'== {bn}: pico em ms antes do contato', ' '.join(f'{k} {c/60*1000-x:.0f} ({pk[k][1]:.0f} g/s)' for k,x in zip(pk,t)),'| intervalos',[round(t[i+1]-t[i]) for i in range(3)])
    wa=slice(a,c); s=sep[wa]; i=int(np.argmax(abs(s))); after=sep[c-2:min(c+7,n)]; print(f'   torcao armacao {s[i]:.0f} @{a+i}; do corte {after[np.argmin(after*np.sign(s[i]))]:.0f}')
    ends=min([x for x in [q[0] for q in B]+[n-1] if x>c]); lim=min(ends+4,n-2)
    def stop(w,frac=.12):
        p=max(w[g:c+4]); i=c
        for i in range(c,lim):
            if w[i]<p*frac: return i-c
        return 99
    speeds=dict(quadril=W_['quadril'],peito=W_['peito'],cabeca=spin(F[:,i_('Head'),:3,:3]),braco_livre=np.linalg.norm(np.diff(J('LeftHand')-J('Spine2'),axis=0),axis=1),machado=W_['machado'],cabelo=np.linalg.norm(np.diff(J('cabelo_T_3')-J('Head'),axis=0),axis=1),casaco=np.linalg.norm(np.diff(J('casaco_TE_3')-J('Hips'),axis=0),axis=1))
    print('   para, quadros depois do contato:',' '.join(f'{k} {stop(w)}' for k,w in speeds.items()))
    pre=vt[a:max(a+3,c-5)]; print(f'   contraste ponta: pico {vt[g:c+3].max():.0f} m/s, armacao {np.median(pre):.1f} m/s, razao {vt[g:c+3].max()/max(np.median(pre),.1):.1f}')
    fl,fr=J('LeftToeBase'),J('RightToeBase')
    def frac(i):
        back,front=(fr[i],fl[i]) if -fl[i,1]>-fr[i,1] else (fl[i],fr[i]); v=(front-back)[:2]; return float((com[i]-back)[:2]@v/(v@v))
    print('   peso (0 pe de tras, 1 pe da frente): armacao %.2f, contato %.2f, depois %.2f; CM desce %.2f m, anda %.2f m'%(min(frac(i) for i in range(a,max(a+2,c-4))),frac(c),frac(min(c+4,n-1)),com[a:c+1,2].max()-com[c:c+4,2].min(),-(com[c,1]-com[a,1])))
    dv=np.diff(tip[a:min(e+1,n)],axis=0); sp=np.linalg.norm(dv,axis=1)*60; an=np.degrees(np.arccos(np.clip((nrm(dv[1:])*nrm(dv[:-1])).sum(-1),-1,1))); bad=[(a+i+1,round(float(an[i]))) for i in range(len(an)) if min(sp[i],sp[i+1])>5 and an[i]>60]; print('   quinas da ponta (>60 g entre quadros, >5 m/s):',bad)
    u=A[:,:3,2]; end=u[min(c+9,n-1)]; d=np.degrees(np.arccos(np.clip(u[c:min(c+10,n)]@end,-1,1))); j=int(np.argmin(d[:-2])) if len(d)>3 else 0; print('   passa do ponto: machado volta %.0f g'%max(0,max(d[j:]) if len(d)>j else 0),'; peito volta %.0f g'%(lambda q:abs(q[np.argmax(abs(q-q[0]))]-q[-1]))(yc[c:min(c+10,n)]))
R=(J('RightToeBase'),J('LeftToeBase')); sl=[np.linalg.norm(np.diff(q[:,:2],axis=0),axis=1)*60*((q[1:,2]<.05)&(q[:-1,2]<.05)) for q in R]; print('PES deslize max D %.2f @%d, E %.2f @%d; quadros >0.15: %d'%(sl[0].max(),sl[0].argmax(),sl[1].max(),sl[1].argmax(),sum((s>.15).sum() for s in sl)))
acc=np.linalg.norm(np.diff(com,2,axis=0),axis=1)*3600; print('CM aceleracao max %.0f m/s2 @%d'%(acc.max(),acc.argmax()))
quiet=[(i) for i in range(1,n-1) if all(w[i]<40 for w in W_.values())]; print('QUADROS com tudo quase parado (<40 g/s):',quiet)
