"""Confere os criterios 9 a 11 da spec D2 na textura gravada, e lista o que o 12 exige olhar. Uso: blender -b ... --python conferir_cor.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from regioes import *
import colorsys
PREDIO, PISO, CONCEITO = '6c1e61', '70438a', '41315a'; SOMBRA = np.array([.40, .20, .72]); ruins = 0
lum = lambda c: float(np.where(np.array(c) <= .04045, np.array(c) / 12.92, ((np.array(c) + .055) / 1.055) ** 2.4) @ [.2126, .7152, .0722])
def contraste(a, b): a, b = sorted((lum(a), lum(b)), reverse=True); return (a + .05) / (b + .05)
matiz = lambda c: colorsys.rgb_to_hsv(*c)[0] * 360
def diz(ok, txt):
    global ruins; ruins += not ok; print('PASSA ' if ok else 'FALHA ', txt)


bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '4_cor.blend')); ela, ax = bpy.data.objects['heroina'], bpy.data.objects['machado']; a, b = medir(ela, faces_rosto(ela)), medir(ax)
for n, m in (('heroina', a), ('machado', b)): diz(m['dentro'] and m['sobra'] <= .005, f"9 {n}: UV em 0-1 {m['dentro']}, sobreposicao {m['sobra'] * 100:.3f}% (limite 0,5%), folha usada {m['uso'] * 100:.0f}%, {m['px_m']:.0f} px por metro")
diz(a['rosto'] >= 2, f"9 rosto: {a['rosto']:.2f} vezes a densidade media (minimo 2)")
t = Tela(ela, 'traje'); d = np.load(os.path.join(TMP, 'regioes.npz')); T = {n: pixels(os.path.join(TRAB, f'albedo_heroina_{n}.png')) for n in 'ABC'}
def cor(op, reg, lim=.05): m = (d['reg'] == IDX[reg]) & (d['mix'] < lim); return np.median(T[op][t.m][m, :3], 0)
for n in 'ABC':
    c = cor(n, 'casaco'); p, q, h = contraste(c, hexa(PREDIO)), contraste(c, hexa(PISO)), abs(matiz(c) - matiz(hexa(CONCEITO))); ok = p >= 1.5 and q >= 1.5 and h <= 15; hx = ''.join(f'{round(v * 255):02x}' for v in c); s = c * SOMBRA; e = cor(n, 'borda')
    txt = f"10 opcao {n} #{hx}: predio {p:.2f}, piso {q:.2f} (minimo 1,5), matiz a {h:.0f} graus do concept; na sombra contra o predio {contraste(s, hexa(PREDIO)):.2f}, contra o predio na sombra {contraste(s, hexa(PREDIO) * SOMBRA):.2f}; borda contra predio {contraste(e, hexa(PREDIO)):.2f}, piso {contraste(e, hexa(PISO)):.2f}"
    if n == ESCOLHIDA: diz(ok, txt)
    else: print('PASSA ' if ok else 'NAO PASSA (mostrada com aviso) ', txt)
for x, y, l, s in (('pele', 'cabelo', 2., 1.5), ('traje', 'bota', 1.5, 1.3), ('calca', 'bota', 1.5, 1.3)):
    c, e = cor(ESCOLHIDA, x), cor(ESCOLHIDA, y); k, z = contraste(c, e), contraste(c * SOMBRA, e * SOMBRA); diz(k >= l and z >= s, f"11 {x} x {y}: luz {k:.2f} (minimo {l}), sombra {z:.2f} (minimo {s})")
al = np.unique((T[ESCOLHIDA][t.m][:, 3] * 255).round()); diz(set(al) <= {0., 127., 128., 255.}, f'textura {T["B"].shape[:2]}, alfa so com as classes fosco, brilho e aceso: {al.tolist()}')
V = np.array([v.co for v in ela.data.vertices]); W = [len(v.groups) for v in ela.data.vertices]; bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '2_rig.blend')); o = bpy.data.objects['heroina'].data
diz(len(o.vertices) == len(V) and abs(np.array([v.co for v in o.vertices]) - V).max() == 0 and [len(v.groups) for v in o.vertices] == W, 'forma e pesos aprovados na Parada 1 intactos'); ela, ax = bpy.data.objects['heroina'], bpy.data.objects['machado']; print('INFO  12 se julga olhando 4_jogo_perto.png e 5_jogo_longe.png'); print('INFO  triangulos', len(ela.data.polygons), len(ax.data.polygons), '| falhas', ruins)
sys.exit(1 if ruins else 0)
