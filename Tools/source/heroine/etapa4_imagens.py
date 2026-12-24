"""Imagens da Parada 2: 3_cor_casaco, 4_jogo_perto, 5_jogo_longe e 6_rosto, em trabalho/. Uso: ... --python etapa4_imagens.py -- 3 4 5 6"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import etapa2_imagens as e2
from poses import *
from quadro import *
from etapa3_uv import cantos
from pintura import ESCOLHIDA
FIGHT = os.path.join(RAIZ, 'Results', 'fight_a4'); CONC = os.path.join(RAIZ, 'Docs', 'concepts')
GUARDA = dict(quadril=(0, 0, -.045), giro=14, coluna=(-6, 5, 0), cabeca=(-2, -6), arma=((-.20, -.28, -.10), (-.66, -.14, .74), .22), clav=4, pes=dict(Left=((.15, -.14, .117), (.3, -1, 0), (0, 14)), Right=((-.17, .14, .125), (-.45, -1, 0), (4, -26))), vento=(.10, .30, .05))


def modelo():
    """Malhas em guarda, em repouso (para o rosto) e as texturas."""
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '4_cor.blend')); b = Boneca(); uv = cantos(b.ob); posar(b, GUARDA); P = b.pele(); Va = np.array([b.ax.matrix_world @ v.co for v in b.ax.data.vertices]); Fa = np.array([p.vertices[:] for p in b.ax.data.polygons]); tex = {n: pixels(os.path.join(TRAB, f'albedo_heroina_{n}.png')) for n in 'ABC'}
    P[:, 2] -= 0; m = (Va, normais(Va, Fa)[0], Fa, cantos(b.ax), pixels(os.path.join(TRAB, 'albedo_machado.png')))
    return lambda n=ESCOLHIDA: [(P, normais(P, b.F)[0], b.F, uv, tex[n]), m], lambda n=ESCOLHIDA: [(b.V, normais(b.V, b.F)[0], b.F, uv, tex[n])]


def luzes(cam, clara, lado=1):
    x, y, z = cam[1]
    return (dict(L=z * .75 + x * .6 * lado + y * .55, R=-z * .75 - x * .75 * lado + y * .1) if clara else dict(L=-z * .8 + x * .3 * lado + y * .35, R=-z * .7 - x * .8 * lado + y * .1))


def reduz(a, w, h):
    H, W = a.shape[:2]; y = np.clip((np.arange(h) + .5) * H / h - .5, 0, H - 1.001); x = np.clip((np.arange(w) + .5) * W / w - .5, 0, W - 1.001); i, j = y.astype(int), x.astype(int); f, g = (y - i)[:, None, None], (x - j)[None, :, None]
    return (a[i][:, j] * (1 - g) + a[i][:, j + 1] * g) * (1 - f) + (a[i + 1][:, j] * (1 - g) + a[i + 1][:, j + 1] * g) * f


def quadro(nome, x0, x1, y0=66, y1=720): p = pixels(os.path.join(FIGHT, nome + '.png')); p[:27] = p[54:27:-1]; return p[720 - y1:720 - y0, x0:x1].copy()
def legenda(folha, arq, linhas): e2.H, e2.W = folha.shape[:2]; folha[..., 3] = 1; gravar(os.path.join(TRAB, arq), e2.texto(folha, linhas))
def sombra_chao(f, cx, cy, rx, ry):
    h, w = f.shape[:2]; Y, X = np.mgrid[0:h, 0:w]; k = np.clip(1.25 - np.hypot((X - cx) / rx, (Y - cy) / ry), 0, .55)[..., None]; f[..., :3] = f[..., :3] * (1 - k) + np.array([.08, .03, .15]) * k


def imagem3(ela):
    F = np.ones((1080, 1920, 4), np.float32); F[..., :3] = (.075, .05, .12); fundo = reduz(quadro('12_canto_dir_frente_145_9', 655, 1060), 632, 960); nomes = dict(A='A. Roxo do concept', B='B. Roxo clareado', C='C. Roxo do concept com bordas claras'); T = [(24, 12, 29, 'Tr\u00eas roxos para o casaco, no cen\u00e1rio real do jogo. \u00c0 esquerda de cada quadro, na luz; \u00e0 direita, na sombra.', 'LEFT')]
    for i, n in enumerate('ABC'):
        p = fundo.copy()
        for d, clara, x, lado in (((.50, 1, .10), True, -112, 1), ((.22, 1, .10), False, 196, 1)):
            cam = olhar((0, 0, .90), d, 5.6); a = desenhar(ela(n), 520, 900, cam, fov=2 * math.degrees(math.atan(900 / 2 / (365 * 5.6))), traco=1.5, **luzes(cam, clara, lado)); sombra_chao(p, x + 260, 142, 130, 26); compor(p, a, x, 20)
        F[70:1030, 4 + i * 640:636 + i * 640] = p[:, :632]; T.append((320 + i * 640, 1036, 27, nomes[n], 'CENTER'))
    legenda(F, '3_cor_casaco.png', T)


def imagem45(ela, longe, arq, titulo):
    """Quatro recortes na lente do jogo (46 graus, 720 linhas), sem ampliar nem reduzir a personagem."""
    F = np.ones((720, 1280, 4), np.float32); T = [(16, 8, 21, titulo, 'LEFT')]; x0 = 0
    for w, fundo, (d, clara, lado), dx, nome in ((370, quadro('12_canto_dir_frente_145_9', 655, 1025, 0), ((.32, -1, .10), True, 1), 78, 'frente, na luz'), (370, reduz(quadro('03_esquiva_b', 564, 880, 80, 695), 370, 720), ((.12, -1, .10), False, -1), 78, 'frente, na sombra'),
                                               (270, quadro('12_canto_dir_frente_145_9', 1010, 1280, 0), ((.50, 1, .10), True, 1), -26, 'costas, na luz'), (270, quadro('13_canto_dir_fundo_145_9', 655, 925, 0), ((.22, 1, .10), False, 1), -26, 'costas, na sombra')):
        cam = olhar((0, 0, 1.0), d, longe); a = desenhar(ela(), 600, 720, cam, fov=46, traco=1.1, **luzes(cam, clara, lado)); x = int(w / 2 - 300 + dx * 3.4 / longe); pe = projetar(np.array([[0, 0, 0.]]), cam, 600, 720, fov=46)[0]
        sombra_chao(fundo, pe[0] + x, pe[1] + 6, 330 / longe, 70 / longe); compor(fundo, a, x, 0); F[:, x0:x0 + w] = fundo; F[:, x0 + w - 1] = (.05, .03, .1, 1); T.append((x0 + w / 2, 40, 18, nome, 'CENTER')); x0 += w
    F[-66:, :, :3] = (.075, .05, .12); legenda(F, arq, T)

def imagem6(parada):
    F = np.ones((1080, 1920, 4), np.float32); F[..., :3] = (.17, .20, .25); c = pixels(os.path.join(CONC, 'heroina_escolhida_rosto.webp')); h = c.shape[0]
    for i, d in enumerate(((0, -1, .02), (.72, -.72, .02))):
        cam = olhar((0, -.03, 1.510), d, 3); x, y, z = cam[1]; a = desenhar(parada(), 700, 960, cam, escala=.36, traco=2.2, L=z * .9 + x * (-.35 if i == 0 else .1) + y * .55, R=-z * .8 + x * .8 + y * .2); compor(F, a, i * 690, 40)
        q = c[h - 715:h - 95, (80 if i == 0 else 732):(542 if i == 0 else 1262)]; g = np.ones((480, 410, 4), np.float32); g[..., :3] = q[0, 0, :3]; lw = 410 if i else 357; g[:, (410 - lw) // 2:(410 - lw) // 2 + lw] = reduz(q, lw, 480); s = np.s_[(560 if i == 0 else 40):(1040 if i == 0 else 520), 1480:1890]; F[s] = g
    legenda(F, '6_rosto.png', [(24, 12, 29, 'O rosto pintado no modelo, de frente e de tr\u00eas quartos. \u00c0 direita, o seu concept.', 'LEFT')])


if __name__ == '__main__':
    q = sys.argv[sys.argv.index('--') + 1:] or list('3456'); ela, parada = modelo()
    if '3' in q: imagem3(ela)
    if '4' in q: imagem45(ela, 3.4, '4_jogo_perto.png', 'No tamanho em que ela aparece no jogo quando a c\u00e2mera est\u00e1 perto.')
    if '5' in q: imagem45(ela, 5.6, '5_jogo_longe.png', 'No tamanho em que ela aparece no jogo quando a c\u00e2mera est\u00e1 longe.')
    if '6' in q: imagem6(parada)