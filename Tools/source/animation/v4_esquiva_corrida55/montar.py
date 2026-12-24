"""Plays the clips the way the game does (simulation moves her, the pose on screen flows into the next clip) and writes vid_60.npz. No foot correction here."""
import os,sys,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
L=np.load(D+'/locais.npz'); h=i_('Hips'); BH=M0[h]; AX_=np.linalg.inv(M0[I['arma_r']])@AX0
t=lambda n:np.arange(n)/60.
go=lambda n:np.where(t(n)<.2,13.75*t(n)**2,.55+5.5*(t(n)-.2)); stop=lambda n:5.5*np.minimum(t(n),.25)-11*np.minimum(t(n),.25)**2
SEQ=[('GUARDA',50,.16,0),('ESQUIVA',24,.05,'w'),('GUARDA',30,.16,0),('ARRANCADA',35,.10,go),('CORRIDA',120,.13,'w'),('FREADA',42,.10,stop),('GUARDA',30,.16,0),('ESQUIVA',12,.05,'w'),('COMBO_LEVE',141,.09,'w'),('GUARDA',45,.22,0)]
if os.environ.get('RECUO'): SEQ=[('GUARDA',40,.16,0),('ESQUIVA_RECUO',24,.05,'w'),('GUARDA',36,.16,0),('ESQUIVA_RECUO',12,.05,'w'),('COMBO_LEVE',141,.09,'w'),('GUARDA',20,.22,0),('ESQUIVA_RECUO',18,.05,'w'),('CORRIDA',80,.13,'w'),('FREADA',42,.10,stop),('GUARDA',30,.16,0)]
P=0.; out=[]; prev=prev2=None
for name,n,ent,S in SEQ:
    C=L[name]; T=len(C)-1; loops=np.arange(n+1); F=C[loops%T if name in('GUARDA','CORRIDA') else np.minimum(loops,T)].copy()
    H=np.einsum('ij,tj->ti',BH[:3,:3],F[:,h,:3,3])+BH[:3,3]
    if name=='CORRIDA': H[:,1]-=(loops//T)*3.6667
    if name=='GUARDA': H[:,:2]-=H[0,:2]
    f=-(H[:,1]-H[0,1]); base=(0 if S in(0,'w') else S(n+1)); H[:,1]=-(P+f+base); end=P+(f[-1] if S in('w',) else (S(n+1)[-1] if callable(S) else 0))
    F[:,h,:3,3]=np.einsum('ij,tj->ti',BH[:3,:3].T,H-BH[:3,3])
    if prev is not None:
        q=prev[:,:3,:3]@F[0,:,:3,:3].transpose(0,2,1); v=logv(q); dp=prev[h,:3,3]-F[0,h,:3,3]; m=max(2,int(round(ent*60))); x=np.minimum(np.arange(n+1)/m,1); w=1-(10*x**3-15*x**4+6*x**5)
        for j in range(n+1):
            if w[j]>0: F[j,:,:3,:3]=rot(v+[0,0,1e-12],np.degrees(np.linalg.norm(v,axis=-1))*w[j])@F[j,:,:3,:3]; F[j,h,:3,3]+=dp*w[j]
    out.append(F[:n]); prev=F[n]; P=end
A=np.concatenate(out); full=np.empty_like(A)
RL=np.array([np.linalg.inv(np.linalg.inv(M0[PAR[i]])@M0[i] if PAR[i]>=0 else M0[i]) for i in range(len(N))])
done=set()
def do(i):
    if i in done: return
    if PAR[i]>=0: do(PAR[i])
    loc=np.linalg.inv(RL[i])@A[:,i]; full[:,i]=full[:,PAR[i]]@loc if PAR[i]>=0 else loc; done.add(i)
for i in range(len(N)): do(i)
np.savez(D+'/vid_60.npz',full=full,axe=full[:,I['arma_r']]@AX_); print('VIDEO',len(A),'quadros; marcas',np.cumsum([s[1] for s in SEQ]).tolist())
