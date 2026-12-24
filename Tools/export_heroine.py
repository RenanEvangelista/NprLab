"""Exports the heroine for Unity with the settings LabImport expects. Runs in Blender 5.3; the .blend is never saved.
  blender -b --factory-startup --disable-autoexec --python Tools/export_heroine.py -- model file.blend Assets/NprLab/Art/Heroine
  blender -b --factory-startup --disable-autoexec --python Tools/export_heroine.py -- clips file.blend Assets/NprLab/Art/Heroine/Clips [ACTION ...]
model: heroina.fbx (mesh and rig heroina_rig) and machado.fbx (origin at the right grip, +Z toward the blades).
clips: one FBX per action, 60 frames per second, named like the action. Without names, every action whose name is all in capitals."""
import bpy, sys, os
from mathutils import Matrix
COMMON = dict(use_selection=True, add_leaf_bones=False, use_armature_deform_only=False, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')


def select(objects):
    for o in bpy.data.objects: o.select_set(False)
    for o in objects: o.hide_set(False); o.hide_viewport = False; o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def model(out):
    arm, axe = bpy.data.objects['heroina_rig'], bpy.data.objects['machado']
    if arm.animation_data: arm.animation_data.action = None
    for p in arm.pose.bones: p.matrix_basis = Matrix.Identity(4)
    arm.data.pose_position = 'POSE'; bpy.context.view_layer.update()
    select([arm, bpy.data.objects['heroina']]); bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'heroina.fbx'), object_types={'ARMATURE', 'MESH'}, use_tspace=True, bake_anim=False, **COMMON)
    axe.parent = None; axe.matrix_world = Matrix.Identity(4); bpy.context.view_layer.update()
    select([axe] + list(axe.children)); bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'machado.fbx'), object_types={'MESH', 'EMPTY'}, use_tspace=True, bake_anim=False, **COMMON)


def clip(arm, action, out):
    if not arm.animation_data: arm.animation_data_create()
    arm.animation_data.action = action
    if not arm.animation_data.action_slot and action.slots: arm.animation_data.action_slot = action.slots[0]
    s = bpy.context.scene; s.render.fps = 60; s.render.fps_base = 1; s.frame_start, s.frame_end = (int(round(f)) for f in action.frame_range)
    arm.data.pose_position = 'POSE'; select([arm])
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, action.name + '.fbx'), object_types={'ARMATURE'}, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                             bake_anim_use_all_bones=True, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0, **COMMON)
    print('CLIP', action.name, s.frame_end - s.frame_start, 'frames')


if __name__ == '__main__':
    what, blend, out, *names = sys.argv[sys.argv.index('--') + 1:]
    bpy.ops.wm.open_mainfile(filepath=os.path.abspath(blend)); out = os.path.abspath(out); os.makedirs(out, exist_ok=True)
    if what == 'model': model(out)
    else:
        for a in [a for a in bpy.data.actions if (a.name in names if names else a.name.isupper())]: clip(bpy.data.objects['heroina_rig'], a, out)
