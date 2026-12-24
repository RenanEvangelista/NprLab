import bpy,sys,os,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); bpy.ops.wm.open_mainfile(filepath=D+'/hero.blend')
from mathutils.kdtree import KDTree
o=bpy.data.objects['machado']; V=np.array([v.co[:] for v in o.data.vertices]); print('TAM',V.min(0).round(3),V.max(0).round(3),len(V)); k=KDTree(len(V))
for i,v in enumerate(V): k.insert(v,i)
k.balance()
for nm,s in(('180 em z',(-1,-1,1)),('180 em x',(1,-1,-1)),('180 em y',(-1,1,-1))):
    e=np.array([k.find(v*np.array(s))[2] for v in V[::7]])*1000; print('SIM',nm,'media %.1f mm, p95 %.1f, max %.1f'%(e.mean(),np.percentile(e,95),e.max()))
