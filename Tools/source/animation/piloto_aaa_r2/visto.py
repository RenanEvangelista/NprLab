"""How much of the axe shows beside the body from the rear camera. args: clip offset. Points on shaft and blade against capsules of the body, in the picture."""
import sys,os,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
clip,o=sys.argv[-2],int(sys.argv[-1]); K=__import__('keys_'+clip); Z=np.load(f'{D}/{clip}_60.npz'); F=Z['full']; A=Z['axe']; J=lambda b,i:F[i,i_(b),:3,3]
B=[('Head','HeadTop_End',.12),('Neck','Hips',.17),('LeftArm','RightArm',.09)]+[(s+a,s+b,r) for s in('Left','Right') for a,b,r in(('Arm','ForeArm',.06),('ForeArm','Hand',.05),('UpLeg','Leg',.10),('Leg','Foot',.07))]
def seen(i):
    h=J('Hips',i); e=np.array([-.65,h[1]+4.71,1.3+.92]); pit=np.radians(11); d=np.array([0,-np.cos(pit),-np.sin(pit)]); r=np.cross(d,[0,0,1.]); u=np.cross(r,d); pr=lambda x:(lambda v:(np.array([v@r,v@u])/(v@d),v@d))(x-e)
    a=A[i]; pts=[(a[:3,3]+a[:3,2]*z,0) for z in np.linspace(-.35,.35,15)]+[(a[:3,3]+a[:3,2]*z+a[:3,0]*x,1) for z in np.linspace(.38,.62,5) for x in np.linspace(-.24,.24,7)]; ok=[[],[]]
    for x,w in pts:
        s,dp=pr(x); hid=False
        for b0,b1,rad in B:
            p0,z0=pr(J(b0,i)); p1,z1=pr(J(b1,i)); v=p1-p0; t=np.clip((s-p0)@v/max(v@v,1e-9),0,1); zz=z0+(z1-z0)*t
            if np.linalg.norm(s-p0-v*t)<rad/zz and zz<dp: hid=True
        ok[w].append(not hid)
    return 100*np.mean(ok[0]),100*np.mean(ok[1])
for h in K.HITS: print('VISTO',clip,h,' '.join('q%+d cabo %.0f lamina %.0f;'%((j,)+seen(o+h+j)) for j in(-1,0,1,2)))
