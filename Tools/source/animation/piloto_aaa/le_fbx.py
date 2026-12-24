import bpy,sys,glob,os
for f in sorted(glob.glob(sys.argv[-1]+'/*.fbx')):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); r=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; s=bpy.context.scene; a=r.animation_data.action; e=[int(v) for v in a.frame_range]; P=[]
    for t in range(e[0],e[1]+1): s.frame_set(t); P.append([(r.matrix_world@r.pose.bones[b].head).copy() for b in('mixamorig:Hips','mixamorig:RightHand')])
    print('LIDO',os.path.basename(f),e,'pose',r.data.pose_position,'quadril z %.2f a %.2f'%(min(p[0].z for p in P),max(p[0].z for p in P)),'queda por quadro max %.2f'%max(P[i][0].z-P[i+1][0].z for i in range(len(P)-1)))
