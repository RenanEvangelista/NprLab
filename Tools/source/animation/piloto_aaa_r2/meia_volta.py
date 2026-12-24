"""She lets the shaft turn half a turn in her hand while she hangs in the air, so the axe enters blow 1 and leaves blow 4 the same way round as in the guard."""
import os,sys,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
z=np.load(D+'/r2_60.npz'); F=z['full'].copy(); A=z['axe'].copy(); a=I['arma_r']
for i in range(len(F)):
    t=i%117 if i<234 else 117; x=np.clip((t-71)/13,0,1); g=180*(1-x*x*(3-2*x)); A[i,:3,:3]=A[i,:3,:3]@rot([0,0,1],np.array([g]))[0]; F[i,a]=A[i]@np.linalg.inv(AX0)@M0[a]
np.savez(D+'/r2_60.npz',full=F,axe=A); print('MEIA VOLTA ok')
