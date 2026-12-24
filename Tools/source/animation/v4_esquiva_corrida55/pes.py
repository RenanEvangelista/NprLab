import os,sys,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
F=np.load(D+'/vid_60.npz')['full']; m=[0,50,74,104,139,259,301,331,343,484,529]; nm='guarda esquiva guarda arrancada corrida freada guarda esquiva combo guarda'.split()
for a,b,n in zip(m,m[1:],nm):
    s=''
    for l in('Left','Right'):
        q=F[a:b,i_(l+'ToeBase'),:3,3]; v=np.linalg.norm(np.diff(q[:,:2],axis=0),axis=1)*60; on=(q[1:,2]<.045)&(q[:-1,2]<.045); s+=f' {l}: max {(v*on).max():.2f} m/s @{int((v*on).argmax())}, soma {(v*on).sum()/60:.2f} m;'
    print('PE',a,n,s,'min altura %.3f'%F[a:b,[i_('LeftToeBase'),i_('RightToeBase')],2,3].min())
v=np.linalg.norm(np.diff(F[:,i_('Hips'),:2,3],axis=0),axis=1)*60; print('QUADRIL m/s',[round(float(x),1) for x in v[100:145:3]],'freada',[round(float(x),1) for x in v[255:285:3]])
