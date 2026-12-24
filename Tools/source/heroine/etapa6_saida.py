"""Etapa 6: trabalho/heroina.fbx e trabalho/machado.fbx, com a mesma receita de Tools/export_heroine.py (a dos clipes ja no jogo), reimportados e conferidos (criterios 14 e 15).
O machado sai sozinho, com a origem na pegada direita e +Z (Y na Unity) para as laminas. Sem clipes: a animacao vem de outro arquivo.
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from etapa3_uv import *
from para_animar import pegadas, ENTRE_MAOS
PONTOS = ('blade_base', 'blade_tip', 'blade_base_b', 'blade_tip_b', 'pegada_dir', 'pegada_esq'); ruins = 0


def diz(c, ok, txt):
    global ruins; ruins += not ok; print(f'CRITERIO {c}:', 'PASSA' if ok else 'FALHA', '|', txt)


def retrato(ob):
    """O que tem de sobreviver a ida e volta, em metros de mundo."""
    me = ob.data; M = np.array(ob.matrix_world); R = M[:3, :3] / np.linalg.norm(M[:3, :3], axis=0); n = np.empty(len(me.loops) * 3, np.float32); me.loops.foreach_get('normal', n); F = np.array([p.vertices[:] for p in me.polygons]); W = {}
    for g in ob.vertex_groups: W[g.name] = np.zeros(len(me.vertices))
    nm = [g.name for g in ob.vertex_groups]
    for v in me.vertices:
        for g in v.groups: W[nm[g.group]][v.index] = g.weight
    return dict(V=np.array([v.co for v in me.vertices]) @ M[:3, :3].T + M[:3, 3], F=F, uv=cantos(ob), n=n.reshape(-1, 3, 3) @ R.T, W=W)


def ossos(arm): return {b.name: (np.array(arm.matrix_world @ b.head_local), np.array(arm.matrix_world.to_3x3() @ b.matrix_local.to_3x3().normalized()), b.parent and b.parent.name) for b in arm.data.bones}


def exportar(obs, nome):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.export_scene.fbx(filepath=os.path.join(TRAB, nome), use_selection=True, use_tspace=True, add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')


def unidade(nome):
    """Escala gravada no arquivo. A reimportacao no Blender a desfaz; a Unity poria 100 em cada no se ela nao fosse 1 no no e 100 na unidade."""
    from io_scene_fbx import parse_fbx; r = parse_fbx.parse(os.path.join(TRAB, nome))[0]; e = lambda n, i: next(x for x in n.elems if x.id == i); P = lambda n: {p.props[0]: p.props[4:] for p in e(n, b'Properties70').elems}; g = P(e(r, b'GlobalSettings')); u = g[b'UnitScaleFactor'][0]; S = [P(m).get(b'Lcl Scaling', (1, 1, 1)) for m in e(r, b'Objects').elems if m.id == b'Model']; d = max(abs(x - 1) for s in S for x in s)
    diz(15, abs(u - 100) < 1e-6 and d < 1e-4, f'{nome}: unidade {u:.0f} cm, {len(S)} nos com escala 1 (desvio {d:.0e}), eixo de cima {g[b"UpAxis"][0]}')


def compara(c, a, b, nome):
    dv = np.linalg.norm(a['V'] - b['V'], axis=1).max() * 1000 if len(a['V']) == len(b['V']) else 9e9; f = a['F'].shape == b['F'].shape and (a['F'] == b['F']).all(); du = abs(a['uv'] - b['uv']).max() if f else 9; ang = np.degrees(np.arccos(np.clip((a['n'] * b['n']).sum(-1), -1, 1))).max() if f else 180; P = a['V'][a['F']]; nula = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) / 2 < 1e-10; ang = np.degrees(np.arccos(np.clip((a['n'] * b['n']).sum(-1), -1, 1)))[~nula].max() if f else 180  # triangulo sem area nao tem normal nem aparece
    diz(c, dv < .05 and f and du < 1e-4 and ang < 1, f"{nome}: altura {np.ptp(b['V'][:, 2]):.4f} m, {len(b['F'])} triangulos iguais {bool(f)}, vertice a ate {dv:.4f} mm, UV a ate {du:.1e}, normal a ate {ang:.2f} graus fora de {nula.sum()} triangulos de area zero")


if __name__ == '__main__':
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '4_cor.blend')); pegadas(); ob, arm, ax = (bpy.data.objects[n] for n in ('heroina', 'heroina_rig', 'machado')); assert not any(tuple(b.rotation_quaternion) != (1, 0, 0, 0) for b in arm.pose.bones); arm.data.pose_position = 'POSE'
    A, OA = retrato(ob), ossos(arm); ax.parent = None; ax.matrix_world = Matrix(); bpy.context.view_layer.update(); X = retrato(ax); PA = {n: np.array(bpy.data.objects[n].matrix_world.translation) for n in PONTOS}; exportar([ob, arm], 'heroina.fbx'); exportar([ax] + [bpy.data.objects[n] for n in PONTOS], 'machado.fbx')
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, 'para_animar.blend')); OP, P = ossos(bpy.data.objects['heroina_rig']), retrato(bpy.data.objects['heroina'])
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(TRAB, 'heroina.fbx'), use_custom_normals=True); o = next(x for x in bpy.data.objects if x.type == 'MESH'); r = next(x for x in bpy.data.objects if x.type == 'ARMATURE'); B, OB = retrato(o), ossos(r); compara(15, A, B, 'heroina.fbx'); compara(15, P, B, 'heroina.fbx contra para_animar.blend')
    for nome, Q in (('4_cor.blend', OA), ('para_animar.blend', OP)):
        ig = set(Q) == set(OB) and all(Q[k][2] == OB[k][2] for k in Q); d = max(np.linalg.norm(Q[k][0] - OB[k][0]) for k in Q if k in OB) * 1000; g = max(np.degrees(np.arccos(np.clip((np.trace(Q[k][1].T @ OB[k][1]) - 1) / 2, -1, 1))) for k in Q if k in OB); diz(15, ig and d < .05 and g < .1, f'ossos contra {nome}: {len(OB)}, mesmos nomes e pais {ig}, junta a ate {d:.4f} mm, eixo a ate {g:.3f} graus')
    dw = lambda a, b: max(abs(a[k] - b.get(k, 0 * a[k])).max() for k in a); s = sum(B['W'].values()); diz(15, dw(A['W'], B['W']) < 1e-3 and dw(P['W'], B['W']) < 1e-3 and abs(s - 1).max() < 1e-3, f"pesos a ate {dw(A['W'], B['W']):.1e} dos aprovados e {dw(P['W'], B['W']):.1e} de para_animar, soma 1")
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(TRAB, 'machado.fbx'), use_custom_normals=True); bpy.context.view_layer.update(); o = next(x for x in bpy.data.objects if x.type == 'MESH'); Y = retrato(o); compara(15, X, Y, 'machado.fbx'); fal = [n for n in PONTOS if n not in bpy.data.objects]; pt = {n: np.array(bpy.data.objects[n].matrix_world.translation) for n in PONTOS if n not in fal}
    gume = lambda s: Y['V'][(Y['V'][:, 0] * s > .14) & (abs(Y['V'][:, 1]) < .016) & (Y['V'][:, 2] > .16)]; lado = np.sign(pt['blade_tip'][0]) if not fal else 1; e = {}
    for suf, s in (('', lado), ('_b', -lado)): L = gume(s); e['blade_base' + suf] = np.linalg.norm(pt['blade_base' + suf] - L[L[:, 2].argmin()]) * 1000; e['blade_tip' + suf] = np.linalg.norm(pt['blade_tip' + suf] - L[L[:, 2].argmax()]) * 1000
    diz(14, not fal and max(e.values()) <= 10 and OB['arma_r'][2] == MIX + 'RightHand', 'pontas dos gumes a mm ' + str({k: round(float(v), 2) for k, v in e.items()}) + '; arma_r filho de ' + OB['arma_r'][2]); diz(14, not fal and np.linalg.norm(pt['pegada_dir']) < 1e-5 and np.linalg.norm(pt['pegada_esq'] - [0, 0, -ENTRE_MAOS]) < 1e-5, 'origem na pegada direita; pontos ' + str({k: v.round(4).tolist() for k, v in pt.items()}))
    unidade('heroina.fbx'); unidade('machado.fbx')
    print('RESULTADO', 'TODOS PASSAM' if not ruins else f'{ruins} FALHAS'); sys.exit(1 if ruins else 0)