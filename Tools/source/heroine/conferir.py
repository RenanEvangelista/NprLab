"""Confere os criterios 1 a 8 e a parte do 14 que cabe nas etapas 1 e 2 (spec D2). Sai com codigo 1 se algum falhar.
blender -b --factory-startup --disable-autoexec --python Tools/source/heroine/conferir.py
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from poses import *
from etapa2_rig import ROT
falhas = []


def diz(n, ok, txt):
    print(f'CRITERIO {n}: {"PASSA" if ok else "FALHA"} | {txt}')
    if not ok: falhas.append(n)


def mascara(nome, ob, d, centro, escala):
    s, cam = cena(1000, 1000); s.display.shading.light = 'FLAT'; s.display.shading.show_cavity = False; s.render.film_transparent = True; s.display.render_aa = 'OFF'
    for o in s.objects: o.hide_render = o is not ob and o.type == 'MESH'
    a = os.path.join(TMP, f'sil_{nome}.png'); foto(a, d, centro, escala); return pixels(a)[..., 3] > .5


VISTAS = dict(frente=(0, -1, 0), perfil=(1, 0, 0), costas=(0, 1, 0))
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=FBX); o = next(x for x in bpy.data.objects if x.type == 'MESH')
z0 = min((o.matrix_world @ v.co).z for v in o.data.vertices); h0 = max((o.matrix_world @ v.co).z for v in o.data.vertices) - z0
sil0 = {n: mascara('o_' + n, o, d, (0, 0, z0 + h0 / 2), h0 * 1.05) for n, d in VISTAS.items()}; tri0 = len(o.data.loop_triangles) or sum(len(p.vertices) - 2 for p in o.data.polygons)

bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '2_rig.blend')); b = Boneca(); ob, ax, arm = b.ob, b.ax, b.arm; b.zera()
# 1
for n, x in (('heroina', ob), ('machado', ax)):
    V, F, _, _ = ler(x); E = arestas(F); I = ilhas(len(V), F)[F[:, 0]]; q = np.unique(I, return_counts=True)[1]; nm = sum(len(l) > 2 for l in E.values()); bo = sum(len(l) == 1 for l in E.values()); soltos = len(V) - len(np.unique(F))
    vol = sum(1 for i in np.unique(I) if np.einsum('ij,ij->', V[F[I == i][:, 0]], np.cross(V[F[I == i][:, 1]], V[F[I == i][:, 2]])) < 0 and (I == i).sum() > 40)
    diz(1, nm == 0 and bo == 0 and q.min() >= 5 and soltos == 0, f'{n}: {nm} arestas com 3+ faces, {bo} arestas abertas (lista de aberturas vazia), {len(q)} pecas, menor com {q.min()} triangulos, {soltos} vertices soltos, {vol} pecas viradas do avesso')
    teto = 45000 if x is ob else 10000; diz(2, len(F) <= teto, f'{n}: {len(F)} triangulos, teto {teto}' + (f', original {tri0}' if x is ob else ''))
    alt = np.ptp(b.V[:, 2]) if x is ob else np.ptp(np.array([v.co for v in x.data.vertices])[:, 2]); alvo, tol = (ALTURA, .01) if x is ob else (ALTURA_MACHADO, .05); diz(3, abs(alt / alvo - 1) <= tol, f'{n}: {alt:.3f} m')
# 4
for n, d in VISTAS.items():
    m = mascara('n_' + n, ob, d, (0, 0, ALTURA / 2), ALTURA * 1.05); iou = (m & sil0[n]).sum() / (m | sil0[n]).sum(); diz(4, iou >= .97, f'{n}: intersecao/uniao {iou:.4f}')
# 5
P = b.V / ALTURA; saia = np.isin(b.R, [R_[x] for x in ('saia_FE', 'saia_FD', 'saia_T')]); I = ilhas(len(b.V), b.F)
bolsos = np.zeros(len(P), bool)
for i in np.unique(I[b.R == R_['fivelas']]): bolsos |= I == i
abaixo = (saia | bolsos) & (P[:, 2] < .62); bra = [i for i, n in enumerate(b.nm) if any(x in n for x in ('Arm', 'Hand', 'Shoulder'))]; ruins = int((b.W[abaixo][:, bra].sum(1) > 0).sum()); base = b.pele()
for l in ('Left', 'Right'):
    for n in ('Arm', 'ForeArm', 'Hand'): b.gira(l + n, 'X', -50); b.gira(l + n, 'Y', 25)
    for f in DEDOS + ('Thumb',): b.gira(f'{l}Hand{f}1', 'X', 40)
mov = np.linalg.norm(b.pele() - base, axis=1); diz(5, ruins == 0 and mov[abaixo].max() == 0, f'{int(abaixo.sum())} vertices de saia, bolso e correia: {ruins} com peso de braco, movimento maximo {mov[abaixo].max() * 1000:.4f} mm; cabelo {mov[b.R == R_["cabelo"]].max() * 1000:.2f} mm, mochila {mov[b.R == R_["mochila"]].max() * 1000:.2f} mm'); b.zera()
# 6
k = (b.W > 0).sum(1); so = b.W.sum(1); diz(6, k.max() <= 4 and k.min() >= 1 and abs(so - 1).max() < 1e-3, f'influencias de {k.min()} a {k.max()}, soma entre {so.min():.5f} e {so.max():.5f}')
# 14
fal = [n for n in ('blade_base', 'blade_tip', 'blade_base_b', 'blade_tip_b') if n not in bpy.data.objects]; Vm = np.array([v.co for v in ax.data.vertices]); fio = {}
for s_ in (1, -1):
    im = ilhas(len(Vm), ler(ax)[1]); L = Vm[im == im[(Vm[:, 0] * s_).argmax()]]; suf = '' if s_ == 1 else '_b'        # a peca da lamina, de ponta a ponta
    for n, i in (('blade_base', L[:, 2].argmin()), ('blade_tip', L[:, 2].argmax())): fio[n + suf] = np.linalg.norm(np.array(bpy.data.objects[n + suf].location) - L[i]) * 1000
ar = arm.data.bones.get('arma_r'); diz(14, not fal and max(fio.values()) <= 10 and ar and ar.parent.name == MIX + 'RightHand' and ax.parent_bone == 'arma_r', 'distancia as pontas em mm ' + str({n: round(float(x), 2) for n, x in fio.items()}) + '; arma_r filho de ' + ar.parent.name)
cad = [x.name for x in arm.data.bones if x.name.startswith(('casaco', 'cabelo'))]; print('OSSOS', len(arm.data.bones), 'mixamorig', sum(x.name.startswith(MIX) for x in arm.data.bones), 'novos', cad)
# 7 e a parte numerica do 8
Fp = b.F[np.isin(b.R, [R_['pernas']])[b.F].all(1)]
for i, p in enumerate(POSES):
    r = posar(b, p); Q = b.pele(); E, a, q = estica(b, Q)
    diz(7, (q > 2).mean() <= .005 and q.max() <= 4, f'{p["nome"]}: {(q > 2).mean() * 100:.3f}% acima de 2x, maximo {q.max():.2f}x')
    bvh = BVHTree.FromPolygons([tuple(v) for v in Q], [tuple(map(int, f)) for f in Fp]); fundo = 0; n = 0
    for v in Q[saia & (P[:, 2] < .56)]:
        c, nn, _, d = bvh.find_nearest(Vector(v), .05)
        if c is not None and (Vector(v) - c).dot(nn) < -.004: n += 1; fundo = max(fundo, d)
    print(f'   casaco dentro da perna: {n} de {int((saia & (P[:, 2] < .56)).sum())} vertices, ate {fundo * 1000:.0f} mm | folga das maos ao cabo {r["dir"]["folga_mm"]} e {r["esq"]["folga_mm"]} mm')
print('RESULTADO', 'TODOS PASSAM' if not falhas else f'FALHAM {sorted(set(falhas))}'); sys.exit(1 if falhas else 0)
