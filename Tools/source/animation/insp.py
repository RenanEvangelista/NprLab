import bpy,sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
for o in bpy.data.objects:
    print('O',o.name,o.type,o.parent and o.parent.name,[round(x,3) for x in o.location],[round(x,3) for x in o.rotation_euler],[round(x,3) for x in o.scale],'dim',[round(x,2) for x in o.dimensions],'vis',not o.hide_render, len(o.data.vertices) if o.type=='MESH' else '', [(m.name,m.type) for m in o.modifiers], o.vertex_groups and len(o.vertex_groups), [m.name if m else None for m in o.data.materials] if o.type=='MESH' else '')
    if o.type=='ARMATURE':
        w=o.matrix_world
        for b in o.data.bones: print('B',b.name,'<',b.parent.name if b.parent else '-',[round(x,3) for x in w@b.head_local],[round(x,3) for x in w@b.tail_local],'conn' if b.use_connect else '')
for m in bpy.data.materials:
    if m.use_nodes: print('M',m.name,[(n.type,n.image.filepath if n.type=='TEX_IMAGE' and n.image else '') for n in m.node_tree.nodes][:8])
for i in bpy.data.images: print('I',i.name,i.size[:],i.filepath,bool(i.packed_file))
for a in bpy.data.actions: print('A',a.name,a.frame_range[:])