"""args: sol(60|240) view tag from to step w h. Frames of the take (60) or quarters (240)."""
import bpy,sys,os,math,json,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from mathutils import Matrix,Vector
sol,view,tag,a0,a1,step,w,h=sys.argv[sys.argv.index('--')+1:][:8]; a0,a1,step,w,h=map(int,(a0,a1,step,w,h)); Z=np.load(f'{D}/{sol}_60.npz'); F,AX=Z['full'],Z['axe']; HD=np.zeros(len(F)); m=1; NM=json.load(open(D+'/rest.json'))['bones']; HIP=NM.index('mixamorig:Hips')
bpy.ops.wm.open_mainfile(filepath=D+'/hero.blend'); sc=bpy.context.scene
rig=bpy.data.objects['heroina_rig']; body=bpy.data.objects['heroina']; axe=bpy.data.objects['machado']; axe.parent=None
for o in bpy.data.objects:
    if o.type in('LIGHT','CAMERA'): o.hide_render=True
for i in bpy.data.images: i.alpha_mode='NONE' if i.source=='FILE' else i.alpha_mode
def mat(n,c): x=bpy.data.materials.new(n); x.diffuse_color=c; x.use_nodes=False; return x
def add(n,v,f,c): e=bpy.data.meshes.new(n); e.from_pydata(v,[],f); o=bpy.data.objects.new(n,e); sc.collection.objects.link(o); e.materials.append(mat(n,c)); return o
add('chao',[(-90,-90,0),(90,-90,0),(90,90,0),(-90,90,0)],[(0,1,2,3)],(.46,.41,.56,1))
v=[];f=[]
for i in range(-90,91):
    for q in(((i-.01,-90),(i+.01,-90),(i+.01,90),(i-.01,90)),((-90,i-.01),(90,i-.01),(90,i+.01),(-90,i+.01))): n=len(v); v+=[(x,y,.003) for x,y in q]; f.append((n,n+1,n+2,n+3))
add('linhas',v,f,(.62,.55,.74,1))
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.sensor_fit='VERTICAL'; cam.data.angle=math.radians(46)
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_object_outline=True; sh.show_shadows=True; sh.shadow_intensity=.45; sh.show_cavity=True; sh.background_type='VIEWPORT'; sh.background_color=(.80,.76,.88); sc.display.light_direction=(-.35,.55,.75); sc.display.render_aa='8'
sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.resolution_percentage=100; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=False

T=len(F); hip=F[:,HIP,:3,3]; n=int(7*m); ker=np.hanning(2*n+1); ker/=ker.sum(); hs=np.stack([np.convolve(np.pad(hip[:,i],n,mode='edge'),ker,'valid') for i in(0,1)],1)
face=HD+0; cy=np.empty(T); y=face[0]; v=0; dt=1/60/m
for i in range(T): a=9*(face[i]-y)-6*v; v+=a*dt; y+=v*dt; cy[i]=y                            # the camera comes back behind her without hurry
cs=np.empty(T); y=HD[0]; v=0
for i in range(T): a=30*(HD[i]-y)-11*v; v+=a*dt; y+=v*dt; cs[i]=y                           # side view: stays on the same side through the about-turn
hz=np.convolve(np.pad(np.maximum(hip[:,2]-1.0,0),12,mode='edge'),np.hanning(27)[1:-1]/np.hanning(27).sum(),'valid')                  # KIT7
def camera(i):
    if view=='tras': yaw,dist,piv,sh_,pit=cy[i],4.8,1.3,.65,11
    elif view=='alto': yaw,dist,piv,sh_,pit=75,5.6,1.7,0,3
    elif view=='video': yaw,dist,piv,sh_,pit=48,4.7,1.15,0,9
    elif view=='perto': yaw,dist,piv,sh_,pit=cy[i],3.0,1.0,.35,11
    elif view=='frente': yaw,dist,piv,sh_,pit=cy[i]+150,3.2,1.0,0,8
    else: yaw,dist,piv,sh_,pit=cs[i]+90,4.0,1.0,0,5
    if sol=='vid': piv+=.62*hz[i]; dist+=.75*hz[i]
    y=math.radians(yaw); p=math.radians(pit); d=Vector((math.sin(y)*math.cos(p),-math.cos(y)*math.cos(p),-math.sin(p))); r=d.cross(Vector((0,0,1))).normalized(); u=r.cross(d); e=Vector((hs[i,0],hs[i,1],piv))+r*sh_-d*dist; cam.matrix_world=Matrix.Translation(e)@Matrix((r,u,-d)).transposed().to_4x4()
B0={b.name:b.matrix_local.copy() for b in rig.data.bones}; REL={b.name:((B0[b.parent.name].inverted()@B0[b.name]) if b.parent else B0[b.name]).inverted() for b in rig.data.bones}; PN={b.name:b.parent.name if b.parent else None for b in rig.data.bones}
os.makedirs(f'{D}/tiles/{tag}',exist_ok=True)
for i in range(a0,min(a1,T),step):
    M={n:Matrix(F[i,j]) for j,n in enumerate(NM)}
    for b in rig.pose.bones: p=PN[b.name]; b.matrix_basis=REL[b.name]@(M[p].inverted()@M[b.name] if p else M[b.name])
    axe.matrix_world=Matrix(AX[i]); camera(i); sc.render.filepath=f'{D}/tiles/{tag}/{i:04d}.png'; bpy.ops.render.render(write_still=True)
print('RENDERED',T)