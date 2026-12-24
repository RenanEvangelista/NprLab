"""Copia estavel para o animator: trabalho/para_animar.blend, com heroina, rig e machado em metros, texturas embutidas e as pegadas marcadas.
blender -b --factory-startup --disable-autoexec --python Tools/source/heroine/para_animar.py
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from poses import *
ENTRE_MAOS = .21                                                   # metros entre as duas pegadas, o mesmo das poses de golpe


def pegadas():
    """Dois vazios filhos do machado. A origem dele ja e a pegada direita; +Z do machado aponta para as laminas."""
    ax = bpy.data.objects['machado']
    for n, z in (('pegada_dir', 0.), ('pegada_esq', -ENTRE_MAOS)):
        e = bpy.data.objects.get(n) or bpy.data.objects.new(n, None)
        if not e.users_collection: bpy.context.scene.collection.objects.link(e)
        e.empty_display_size = .04; e.parent = ax; e.matrix_parent_inverse = Matrix(); e.matrix_basis = Matrix.Translation((0, 0, z))
    bpy.context.view_layer.update()


if __name__ == '__main__':
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '4_cor.blend')); pegadas(); b = Boneca(); b.zera(); arm = b.arm; ids = [n for l in b.curva.values() for n in l]
    for l in ('Left', 'Right'): b.fecha(l, Matrix.Identity(3))
    arm.animation_data_create(); acao = bpy.data.actions.new('maos_no_cabo'); acao.use_fake_user = True; arm.animation_data.action = acao
    for n in ids: p = b.pb(n); p.rotation_mode = 'QUATERNION'; p.keyframe_insert('rotation_quaternion', frame=1)
    arm.animation_data.action = None; b.zera(); arm.data.pose_position = 'POSE'; bpy.ops.file.pack_all(); s = bpy.context.scene; s.unit_settings.system = 'METRIC'; s.unit_settings.scale_length = 1
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(TRAB, 'para_animar.blend'), check_existing=False); print('SALVO', len(arm.data.bones), 'ossos', [o.name for o in bpy.data.objects], [i.name for i in bpy.data.images if i.packed_file])