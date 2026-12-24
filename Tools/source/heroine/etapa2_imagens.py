"""Imagens da Parada 1: trabalho/1_antes_depois.png e trabalho/2_poses.png (1920x1080).
Comando unico, na raiz do projeto, para refazer tudo (cerca de 3 min):
powershell -ExecutionPolicy Bypass -File Tools/source/heroine/refinar.ps1
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from poses import *
FUNDO = (.16, .16, .19); W, H = 1920, 1080


def texto(folha, linhas):
    """Escreve por cima da folha com o proprio Blender. linhas: (x, y do topo, tamanho, texto, alinhamento)."""
    bpy.ops.wm.read_factory_settings(use_empty=True); s, cam = cena(W, H, 'OBJECT'); s.render.film_transparent = True; s.display.shading.light = 'FLAT'; s.display.shading.show_cavity = False
    for x, y, t, txt, al in linhas:
        c = bpy.data.curves.new('t', 'FONT'); c.body = txt; c.size = t; c.align_x = al; o = bpy.data.objects.new('t', c); o.color = (.93, .93, .93, 1); o.location = (x - W / 2, H / 2 - y - t * .8, 0); s.collection.objects.link(o)
        fonte = r'C:\Windows\Fonts\segoeui.ttf'
        if os.path.exists(fonte): c.font = bpy.data.fonts.load(fonte, check_existing=True)
    cam.data.clip_end = 100; a = os.path.join(TMP, 'texto.png'); foto(a, (0, 0, 1), (0, 0, 0), W, longe=10); t = pixels(a)[::-1, ::-1]; k = t[..., 3:4]
    folha[..., :3] = folha[..., :3] * (1 - k) + t[..., :3] * k; return folha


def cola(folha, arq, x, y):
    p = pixels(arq); h, w = p.shape[:2]; y0 = H - y - h; k = p[..., 3:4]; folha[y0:y0 + h, x:x + w, :3] = folha[y0:y0 + h, x:x + w, :3] * (1 - k) + p[..., :3] * k


def prepara(w, h):
    s, cam = cena(w, h, 'OBJECT'); s.render.film_transparent = True; return s


def folha1():
    fotos = []; vistas = (('frente', (0, -1, 0)), ('perfil', (1, 0, 0)), ('costas', (0, 1, 0))); esc = 1.86
    for q in ('o', 'n'):
        for quem in ('ela', 'machado'):
            if q == 'o':
                bpy.ops.wm.read_factory_settings(use_empty=True)
                if quem == 'ela': bpy.ops.import_scene.fbx(filepath=FBX)
                else: bpy.ops.import_scene.gltf(filepath=GLB)
            else:
                bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '1_limpo.blend'))
            M = [o for o in bpy.data.objects if o.type == 'MESH' and (q == 'o' or o.name == ('heroina' if quem == 'ela' else 'machado'))]
            for o in bpy.data.objects: o.hide_render = o.type == 'MESH' and o not in M
            P = np.concatenate([[o.matrix_world @ v.co for v in o.data.vertices] for o in M]); lo, hi = P.min(0), P.max(0); k = (hi[2] - lo[2]) / (ALTURA if quem == 'ela' else ALTURA_MACHADO); prepara(300 if quem == 'ela' else 270, 480)
            for o in M: o.color = (.74, .74, .76, 1) if quem == 'ela' else (.80, .47, .37, 1)
            for n, d in (vistas if quem == 'ela' else vistas[:1]):
                eixo = max(range(2), key=lambda a: (hi - lo)[a]) if quem == 'machado' else 0; d = d if eixo == 0 else (1, 0, 0)
                a = os.path.join(TMP, f'f1_{q}_{quem}_{n}.png'); foto(a, d, (lo + hi) / 2, esc * k); fotos.append((q, quem, n, a))
    F = np.ones((H, W, 4), np.float32); F[..., :3] = FUNDO; T = [(40, 14, 30, 'Em cima, o modelo que voce gerou. Embaixo, o mesmo modelo limpo: buracos fechados, dedos mais redondos e machado inteiro.'.replace('voce', 'voc\u00ea'), 'LEFT')]
    for q, quem, n, a in fotos:
        c = 3 if quem == 'machado' else [v[0] for v in vistas].index(n); cola(F, a, 190 + c * 430, 62 if q == 'o' else 570)
        if q == 'n': T.append((190 + c * 430 + (150 if c < 3 else 135), 540, 22, 'machado' if c == 3 else n, 'CENTER'))
    T += [(40, 280, 26, 'original', 'LEFT'), (40, 790, 26, 'limpo', 'LEFT')]; gravar(os.path.join(TRAB, '1_antes_depois.png'), texto(F, T))


def folha2():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '2_rig.blend')); b = Boneca(); prepara(630, 500); b.ob.color = (.74, .74, .76, 1); b.ax.color = (.80, .47, .37, 1); A = []
    nomes = ['machado acima da cabe\u00e7a', 'giro para a esquerda', 'giro para a direita', 'descida agachada', 'corrida', 'salto']; dirs = [(-.45, -1, .12), (.35, -1, .12), (-.25, -1, .12), (-.55, -1, .15), (.9, -1, .12), (.55, -1, .05)]
    for i, p in enumerate(POSES):
        posar(b, p); P = np.concatenate([b.pele(), [b.ax.matrix_world @ v.co for v in b.ax.data.vertices]]); a = os.path.join(TMP, f'f2_{i}.png'); d = Vector(dirs[i]).normalized(); x = d.cross(VEC(0, 0, 1)).normalized() * -1; z = d.cross(x) * -1; u, v = P @ np.array(x), P @ np.array(z)
        c = x * float(u.min() + u.max()) / 2 + z * float(v.min() + v.max()) / 2; foto(a, d, c, max(np.ptp(v) * 630 / 500 * 1.12, np.ptp(u) * 1.06)); A.append(a)
    F = np.ones((H, W, 4), np.float32); F[..., :3] = FUNDO; T = [(40, 14, 30, 'Seis poses de golpe, com as duas m\u00e3os no cabo; o casaco abre com a perna e n\u00e3o segue mais as m\u00e3os.', 'LEFT')]
    for i, a in enumerate(A): x, y = 10 + (i % 3) * 635, 62 + (i // 3) * 508; cola(F, a, x, y); T.append((x + 315, y + 474, 22, nomes[i], 'CENTER'))
    gravar(os.path.join(TRAB, '2_poses.png'), texto(F, T))


if __name__ == '__main__': folha1(); folha2()
