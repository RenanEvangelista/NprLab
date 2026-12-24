"""The routes of the sheet, played the way the game does: simulation height added, the pose on screen flows into the next clip. Writes vid_60.npz."""
import os,sys,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
L=np.load(D+'/locais.npz'); h=i_('Hips'); BH=M0[h]; AX_=np.linalg.inv(M0[I['arma_r']])@AX0
G=lambda n,e=.16:('GUARDA',0,n,e)
L1,L2,L3,L4=('COMBO_LEVE',0,20,.09),('COMBO_LEVE',20,17,.07),('COMBO_LEVE',37,26,.07),('COMBO_LEVE',63,54,.07)
LA,A1,A2,ME,PE=('LANCADOR',0,17,.09),('AEREO_1',0,15,.05),('AEREO_2',0,17,.05),('MERGULHO',0,39,.05),('PESADO',0,51,.08)
R=[('combo',[G(24),L1,L2,L3,L4,G(24,.22),L1,L2,L3,L4,G(30,.22)]),
 ('pesado',[G(20),PE,G(20),L1,L2,PE,G(20),('PESADO',0,11,.08),('CARGA',0,36,.10),('PESADO',11,40,.05),G(24)]),
 ('mergulho',[G(20),L1,LA,ME,G(20)]),
 ('subida',[G(20),L1,L2,LA,A1,A2,('MERGULHO',0,26,.05),('COMBO_LEVE',37,26,.13),L4,G(24,.22)]),
 ('queda',[G(20),('LANCADOR',0,34,.06),('QUEDA',0,36,.12),G(24)])]
P=0.; out=[]; prev=None; marks=[]; n0=0; alt=[]; rise=None; z0=0.
for tag,SEQ in R:
    marks.append((tag,n0))
    for name,s,n,ent in SEQ:
        C=L[name]; T=len(C)-1; q=s+np.arange(n+1); F=C[q%T if name in('GUARDA','CARGA') else np.minimum(q,T)].copy()
        H=np.einsum('ij,tj->ti',BH[:3,:3],F[:,h,:3,3])+BH[:3,3]
        if name in('GUARDA','CARGA'): H[:,:2]-=H[0,:2]
        f=-(H[:,1]-H[0,1]); H[:,1]=-(P+f); H[:,0]-=H[0,0]; P+=f[n]
        if name=='LANCADOR': rise=n0+10
        z=np.zeros(n+1)
        if rise is not None: x=np.clip((n0+np.arange(n+1)-rise)/18,0,1); z=2*(1-(1-x)**2)
        if name=='MERGULHO': z=np.where(np.arange(n+1)<=10,z,z[10]*np.clip((13-np.arange(n+1))/3,0,1)); rise=None
        if name=='QUEDA': z=z[0]*(1-np.minimum(np.arange(n+1)/18,1)**2); rise=None
        F[:,h,:3,3]=np.einsum('ij,tj->ti',BH[:3,:3].T,H-BH[:3,3])
        if prev is not None:
            v=logv(prev[:,:3,:3]@F[0,:,:3,:3].transpose(0,2,1)); dp=prev[h,:3,3]-F[0,h,:3,3]; m=max(2,int(round(ent*60))); x=np.minimum(np.arange(n+1)/m,1); w=1-(10*x**3-15*x**4+6*x**5)
            a=np.degrees(np.linalg.norm(v,axis=-1)); print('LIGA',tag,name,'maior giro',sorted([(round(float(a[i])),N[i].replace('mixamorig:','')) for i in range(len(N)) if 'cab' not in N[i] and 'cas' not in N[i]])[-3:],'quadril %.0f mm'%(np.linalg.norm(dp)*1000))
            for j in range(n+1):
                if w[j]>0: F[j,:,:3,:3]=rot(v+[0,0,1e-12],a*w[j])@F[j,:,:3,:3]; F[j,h,:3,3]+=dp*w[j]
        out.append(F[:n]); alt.append(z[:n]); prev=F[n]; n0+=n
A=np.concatenate(out); Zs=np.concatenate(alt); full=np.empty_like(A)
RL=np.array([np.linalg.inv(np.linalg.inv(M0[PAR[i]])@M0[i] if PAR[i]>=0 else M0[i]) for i in range(len(N))]); done=set()
def do(i):
    if i in done: return
    if PAR[i]>=0: do(PAR[i])
    loc=np.linalg.inv(RL[i])@A[:,i]; full[:,i]=full[:,PAR[i]]@loc if PAR[i]>=0 else loc; done.add(i)
for i in range(len(N)): do(i)
full[:,:,2,3]+=Zs[:,None]
np.savez(D+'/vid_60.npz',full=full,axe=full[:,I['arma_r']]@AX_); u=full[:,h,2,3]
print('VIDEO',len(A),'quadros; rotas',marks)
low=[i for i in range(1,len(u)) if u[i-1]-u[i]>.25]; print('QUEDAS',[(i,round(float(u[i-1]),2),round(float(u[i]),2)) for i in low])
