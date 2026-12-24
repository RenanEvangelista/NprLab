"""Etapa 4: regioes e cor. Le trabalho/3_uv.blend e grava trabalho/albedo_*.png e 4_cor.blend.
blender -b --factory-startup --disable-autoexec --python Tools/source/heroine/etapa4_cor.py
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from regioes import *


if __name__ == '__main__':
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '3_uv.blend')); ela, ax = Tela(bpy.data.objects['heroina'], 'traje'), Tela(bpy.data.objects['machado'], 'aco'); pintar_heroina(ela); pintar_machado(ax)
    np.savez_compressed(os.path.join(TMP, 'regioes.npz'), reg=ela.reg, mix=ela.mix, P=ela.P.astype(np.float32)); gravar(os.path.join(TRAB, 'albedo_machado.png'), ax.imagem())
    for n, t in OPCOES.items(): gravar(os.path.join(TRAB, f'albedo_heroina_{n}.png'), ela.imagem(t))
    for ob, arq in ((ela.ob, f'albedo_heroina_{ESCOLHIDA}.png'), (ax.ob, 'albedo_machado.png')):
        m = bpy.data.materials.new(ob.name); no = m.node_tree.nodes; im = no.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(os.path.join(TRAB, arq)); no.active = im; b = next(n for n in no if n.type == 'BSDF_PRINCIPLED'); m.node_tree.links.new(im.outputs['Color'], b.inputs['Base Color']); ob.data.materials.clear(); ob.data.materials.append(m)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(TRAB, '4_cor.blend'), check_existing=False)
