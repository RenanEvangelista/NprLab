"""args: sol(60|240) view(tras|lado|perto) tag from to step w h   Frames are of the video: the clip stops a little at each contact, like the game does."""
import bpy,sys,os,math,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
import keys3 as K; from mathutils import Matrix,Vector
sol,view,tag,a0,a1,step,w,h=sys.argv[sys.argv.index('--')+1:][:8]; a0,a1,step,w,h=map(int,(a0,a1,step,w,h)); Z=np.load(f'{D}/c3_{sol}.npz'); F,AX,TT=Z['full'],Z['axe'],Z['t']; fps=60 if sol=='60' else 240; m=fps//60
import json; NM=json.load(open(D+'/rest.json'))['bones']; HIP=NM.index('mixamorig:Hips')
# time of the clip for each frame of the video
tl=[]; t=0.
hits=[c+l*K.PERIOD for l in range(3) for c in K.HITS]; held={}
tl=[i/m for i in range(int(TT[-1]*m)+1)]                                                  # the held poses are in the clip: nothing else stops the time
bpy.ops.wm.open_mainfile(filepath=D+'/hero.blend'); sc=bpy.context.scene
rig=bpy.data.objects['heroina_rig']; body=bpy.data.objects['heroina']; axe=bpy.data.objects['machado']; axe.parent=None
for o in bpy.data.objects:
    if o.type in('LIGHT','CAMERA'): o.hide_render=True
for i in bpy.data.images: i.alpha_mode='NONE' if i.source=='FILE' else i.alpha_mode
def mat(n,c): x=bpy.data.materials.new(n); x.diffuse_color=c; x.use_nodes=False; return x
def add(n,v,f,c): e=bpy.data.meshes.new(n); e.from_pydata(v,[],f); o=bpy.data.objects.new(n,e); sc.collection.objects.link(o); e.materials.append(mat(n,c)); return o
add('chao',[(-30,-30,0),(30,-30,0),(30,30,0),(-30,30,0)],[(0,1,2,3)],(.46,.41,.56,1))
v=[];f=[]
for i in range(-30,31):
    for q in(((i-.01,-30),(i+.01,-30),(i+.01,30),(i-.01,30)),((-30,i-.01),(30,i-.01),(30,i+.01),(-30,i+.01))): n=len(v); v+=[(x,y,.003) for x,y in q]; f.append((n,n+1,n+2,n+3))
add('linhas',v,f,(.62,.55,.74,1))
# target: a plain training post that gives way at each hit
def lathe(n,prof,c,seg=20):
    v=[(r*math.cos(2*math.pi*j/seg),r*math.sin(2*math.pi*j/seg),z) for r,z in prof for j in range(seg)]; return add(n,v,[(i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j) for i in range(len(prof)-1) for j in range(seg)],c)
post=lathe('alvo',[(0,0),(.22,0),(.22,.05),(.10,.08),(.12,.7),(.21,.95),(.24,1.3),(.18,1.45),(.07,1.5),(.12,1.58),(.13,1.68),(.09,1.78),(0,1.8)],(.80,.62,.42,1))
def clip(t): return min(len(F)-1,max(0,int(round(t*m))))
def lerp(t,A):
    x=min(max(t*m,0),len(A)-1.001); i=int(x); u=x-i; a,b,c,e=(A[min(max(i+j,0),len(A)-1)] for j in(-1,0,1,2)); return .5*(2*b+(c-a)*u+(2*a-5*b+4*c-e)*u*u+(3*b-a-3*c+e)*u**3)
hd=AX[:,:3,3]+AX[:,:3,2]*.50; HF=np.array([-hd[clip(x)][1] for x in hits if x<TT[-1]]); HR=[x for x in hits if x<TT[-1]]; PUSH=(.12,.12,.25,.45)
def target(t):
    """Where it stands, and how far it leans, at a time of the clip."""
    k=sum(1 for x in HR if x<=t); nxt=HF[min(k,len(HF)-1)]+.10
    if k==0: return nxt,0
    dt=(t-HR[k-1])/60; here=HF[k-1]+.10; e=1-math.exp(-dt*9); lean=[10,10,8,16,58][(k-1)%5]*math.exp(-dt*5)*math.sin(min(dt*16,math.pi*8)); 
    span=(HR[k]-HR[k-1])/60 if k<len(HR) else 1; return here+(max(nxt,here)-here)*min(1,e/(1-math.exp(-span*9))),lean
trm=bpy.data.meshes.new('rastro'); tro=bpy.data.objects.new('rastro',trm); sc.collection.objects.link(tro); trm.materials.append(mat('rastro',(.95,.85,1,.45)))
def trail(t):
    trm.clear_geometry(); ts=np.linspace(max(0,t-4.2),t,29); A=np.array([lerp(x,AX) for x in ts]); P=A[:,:3,3]; U=A[:,:3,2]; tip=P+U*.6
    if np.linalg.norm(tip[-1]-tip[-7])*60/(6*4.2/28)<11: return
    v=[]; n=len(ts)
    for i in range(n): x=i/(n-1); v+=[tuple(P[i]+U[i]*(.62-.36*x)),tuple(P[i]+U[i]*.68)]
    trm.from_pydata(v,[],[(2*i,2*i+1,2*i+3,2*i+2) for i in range(n-1)])
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.sensor_fit='VERTICAL'; cam.data.angle=math.radians(46)
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_object_outline=True; sh.show_shadows=True; sh.shadow_intensity=.45; sh.show_cavity=True; sh.background_type='VIEWPORT'; sh.background_color=(.80,.76,.88); sc.display.light_direction=(-.35,.55,.75); sc.display.render_aa='8'
sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.resolution_percentage=100; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=False
hip=np.array([-F[i,HIP,1,3] for i in range(len(F))]); n=int(9*m); ker=np.hanning(2*n+1); ker/=ker.sum(); hs=np.convolve(np.pad(hip,n,mode='edge'),ker,'valid')
hz=np.array([F[i,HIP,2,3] for i in range(len(F))]); hz=np.convolve(np.pad(hz,n,mode='edge'),ker,'valid')
def camera(t):
    f=float(np.interp(t,TT,hs)); up=max(0,float(np.interp(t,TT,hz))-.95)
    if view=='tras': yaw,dist,piv,sh_,pit=20,4.8+.5*up,1.3+.62*up,.65,11-3*up
    elif view=='lado': yaw,dist,piv,sh_,pit=90,4.3+.6*up,1.0+.62*up,0,5; f+=.55
    elif view=='frente': yaw,dist,piv,sh_,pit=215,3.1,1.0,-.3,8
    else: yaw,dist,piv,sh_,pit=20,3.4+.4*up,1.05+.75*up,.3,9
    y=math.radians(yaw); p=math.radians(pit); d=Vector((math.sin(y)*math.cos(p),-math.cos(y)*math.cos(p),-math.sin(p))); r=d.cross(Vector((0,0,1))).normalized(); u=r.cross(d); e=Vector((0,-f,piv))+r*sh_-d*dist
    cam.matrix_world=Matrix.Translation(e)@Matrix((r,u,-d)).transposed().to_4x4()
B0={b.name:b.matrix_local.copy() for b in rig.data.bones}; REL={b.name:((B0[b.parent.name].inverted()@B0[b.name]) if b.parent else B0[b.name]).inverted() for b in rig.data.bones}; PN={b.name:b.parent.name if b.parent else None for b in rig.data.bones}
os.makedirs(f'{D}/tiles/{tag}',exist_ok=True); print('VIDEO',len(tl),'quadros')
PO=[int(x) for x in os.environ.get('POSES','').split(',') if x]
for q in (PO or range(a0,min(a1,len(tl)),step)):
    t=tl[q]; i=clip(t); 
    M={n:Matrix(F[i,j]) for j,n in enumerate(NM)}
    for b in rig.pose.bones: p=PN[b.name]; b.matrix_basis=REL[b.name]@(M[p].inverted()@M[b.name] if p else M[b.name])
    axe.matrix_world=Matrix(AX[i]); f,ln=target(t); post.matrix_world=Matrix.Translation((0,-f,0))@Matrix.Rotation(math.radians(ln),4,'X'); trail(t); camera(t)
    sc.render.filepath=f'{D}/tiles/{tag}/{(PO.index(q) if PO else q):04d}.png'; bpy.ops.render.render(write_still=True)
print('RENDERED')