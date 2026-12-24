"""Rest data of the heroine: joints, grips and closed fingers. Writes rest.json."""
import sys,json,os; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D+'/lib')
import bpy
bpy.ops.wm.open_mainfile(filepath=D+'/hero.blend')
from poses import *
b=Boneca(); A=b.arm
out=dict(bones=[x.name for x in A.data.bones],parent=[x.parent.name if x.parent else None for x in A.data.bones],
 M=[[list(r) for r in x.matrix_local] for x in A.data.bones],tail=[list(x.tail_local) for x in A.data.bones],
 grip={l:[list(v) for v in b.peg[l]] for l in b.peg},fingers={n:[list(r) for r in q] for l in b.curva for n,q in b.curva[l].items()},
 axe=[list(r) for r in b.ax.matrix_world])
json.dump(out,open(D+'/rest.json','w')); print('REST ok',{l:[[round(x,3) for x in v] for v in out['grip'][l]] for l in out['grip']})
V=np.array([v.co for v in b.ax.data.vertices]); print('AXE',V.min(0),V.max(0)); 
for z in np.arange(-.55,.75,.1): 
    q=V[abs(V[:,2]-z)<.05]; print('  z',round(z,2),q[:,:2].min(0).round(3) if len(q) else '',q[:,:2].max(0).round(3) if len(q) else '')