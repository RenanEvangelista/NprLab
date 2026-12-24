"""Reads the exported FBX back: length, height, seam, heading; renders a strip on the real mesh of jogo source. args: folder"""
import bpy,sys,os,math,glob,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); out=sys.argv[-1]
from mathutils import Matrix,Vector
bpy.ops.wm.open_mainfile(filepath=D+'/hero.blend'); sc=bpy.context.scene; rig=bpy.data.objects['heroina_rig']; axe=bpy.data.objects['machado']; sc.render.fps=60
for o in bpy.data.objects:
    if o.type in('LIGHT','CAMERA'): o.hide_render=True
for i in bpy.data.images: i.alpha_mode='NONE' if i.source=='FILE' else i.alpha_mode
base=bpy.data.actions.get('maos_no_cabo'); 
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.sensor_fit='VERTICAL'; cam.data.angle=math.radians(46)
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_object_outline=True; sh.background_type='VIEWPORT'; sh.background_color=(.80,.76,.88); sc.render.resolution_x=300; sc.render.resolution_y=330; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=False
AX=np.linalg.inv(np.array(rig.data.bones['arma_r'].matrix_local))@np.array(__import__('json').load(open(D+'/rest.json'))['axe']); axe.parent=None
os.makedirs(D+'/tiles/fbx',exist_ok=True)
for f in glob.glob(D+'/tiles/fbx/*'): os.remove(f)
row=0
for n in('COMBO_LEVE','GUARDA','CORRIDA','ARRANCADA','FREADA','CURVA_E','CURVA_D'):
    old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{out}/{n}.fbx'); new=[o for o in bpy.data.objects if o not in old]; r2=[o for o in new if o.type=='ARMATURE'][0]; act=r2.animation_data.action; a,b=(int(round(x)) for x in act.frame_range)
    G=lambda t:(sc.frame_set(t),{x.name:np.array(r2.matrix_world@x.matrix) for x in r2.pose.bones})[1]
    H=[]; 
    for t in range(a,b+1): sc.frame_set(t); H.append(np.array((r2.matrix_world@r2.pose.bones['mixamorig:Hips'].matrix).translation))
    H=np.array(H); p0,p1=G(a),G(b); way=H[-1]-H[0]; way[2]=0; seam=max(np.linalg.norm(p1[k][:3,3]-p0[k][:3,3]-way) for k in p0); sd=lambda P:math.degrees(math.atan2(*(lambda v:(v[0],-v[1]))(np.cross(P['mixamorig:LeftUpLeg'][:3,3]-P['mixamorig:RightUpLeg'][:3,3],[0,0,1.]))))
    print(f'FBX {n}: {b-a} quadros, ossos {len(p0)}, quadril {H[:,2].min():.3f} a {H[:,2].max():.3f} (sobe {H[:,2].max()-H[0,2]:.2f}), frente {-way[1]:.2f}, quadril aponta {sd(p0):.0f} -> {sd(p1):.0f} graus, fim menos inicio {seam*1000:.0f} mm')
    if n in('CURVA_E','CURVA_D','FREADA','GUARDA','CORRIDA','ARRANCADA'):
        for c in range(8):
            t=a+round((b-a)*c/7); P=G(t); inv=None
            for bn in rig.data.bones:
                M=Matrix(P[bn.name]); par=bn.parent; rig.pose.bones[bn.name].matrix_basis=(bn.matrix_local.inverted()@M) if par is None else ((par.matrix_local.inverted()@bn.matrix_local).inverted()@(Matrix(P[par.name]).inverted()@M))
            axe.matrix_world=Matrix(P['arma_r']@AX); h_=P['mixamorig:Hips'][:3,3]; cam.matrix_world=Matrix.Translation((h_[0]-2.0,h_[1]+3.0,1.75))@(Vector((2.0,-3.0,-.85)).to_track_quat('-Z','Y').to_matrix().to_4x4())
            r2.hide_render=True; sc.render.filepath=f'{D}/tiles/fbx/{row*8+c:04d}.png'; bpy.ops.render.render(write_still=True)
        row+=1
    for o in new: bpy.data.objects.remove(o)
    bpy.data.actions.remove(act)
