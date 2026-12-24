"""Imagens da textura anime ao lado do quadro ref_7, em Results/estilo_anime/textura. Previa em numpy: 3 tons, contraluz fina e brilho; o render final e o da Unity.
... --python anime_imagens.py -- pasta_das_texturas [frente costas tres rosto]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import etapa2_imagens as e2, quadro as qd
from etapa4_imagens import *
SAIDA = os.path.join(RAIZ, 'Results', 'estilo_anime', 'textura'); REF = os.path.join(RAIZ, 'Results', 'estilo_anime', 'referencia')


SOMBRA = True                                                  # a sombra projetada da previa serrilha no close


def tinta(alb, emi, n, v, L, R, sombra):
    sombra = sombra if SOMBRA else 1.
    k = np.minimum(n @ L * .5 + .5, .25 + .75 * sombra); a, b = qd.passo(.40, .46, k)[:, None], qd.passo(.70, .78, k)[:, None]; c = alb * (np.array([.40, .38, .56]) * (1 - a) + a * ((1 - b) * np.array([.84, .84, .92]) + b * np.array([1.08, 1.08, 1.12])))
    f = 1 - np.clip((n * v).sum(1), 0, 1); r = (qd.passo(.68, .78, f) * np.clip(n @ R * 1.6, 0, 1))[:, None]; c = c + r * (np.array([.52, .46, .85]) - c) * .7; return np.clip(c + (alb * 1.15 - c) * np.clip(emi * 1.2, 0, 1)[:, None], 0, 1)


def fundo(w, h): Y = np.linspace(0, 1, h)[:, None, None]; f = np.ones((h, w, 4), np.float32); f[..., :3] = np.array([.035, .06, .085]) * (1 - Y) + np.array([.10, .19, .23]) * Y; return f


def quadrado(corpos, cor, emi, w, h, cam, **k):
    """Desenha a cor e, de novo sem luz, so o que acende; o borrao vira o brilho."""
    a = desenhar([(*c[:4], t) for c, t in zip(corpos, cor)], w, h, cam, traco=k.pop('traco', 1), **k); k.pop('L'); k.pop('R'); g = desenhar([(*c[:4], t) for c, t in zip(corpos, emi)], w, h, cam, traco=0, luz=False, **k); f = compor(fundo(w, h), a); g = np.pad(g[..., :3] * g[..., 3:4], ((99, 99), (99, 99), (0, 0))); s = np.zeros_like(g)
    for r in (3, 9, 24):
        x = g.copy()
        for e in (0, 1):
            for _ in range(2): z = np.zeros_like(x); [np.add(z, np.roll(x, d, e), out=z) for d in range(-r, r + 1)]; x = z / (2 * r + 1)
        s += x * .5
    s = s[99:-99, 99:-99]; f[..., :3] = 1 - (1 - f[..., :3]) * (1 - np.clip(s, 0, 1)); return f


if __name__ == '__main__':
    arg = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(SAIDA, exist_ok=True); qd.tinta = tinta; ela, parada = modelo(); cor, emi = [], []
    for n in ('heroina', 'machado'): c, m = pixels(os.path.join(arg[0], n + '_cor.png')), pixels(os.path.join(arg[0], n + '_mascara.png')); c[..., 3] = m[..., 0]; g = c.copy(); g[..., :3] *= m[..., :1]; g[..., 3] = 1; cor.append(c); emi.append(g)
    ref = pixels(os.path.join(REF, 'ref_7.png')); r3 = pixels(os.path.join(REF, 'ref_3.png')); q = arg[1:] or ['frente', 'costas', 'tres', 'rosto', 'machado']
    def folha(nome, partes, rot): F = np.concatenate(partes, 1); legenda(np.concatenate([F, np.tile(np.array([.03, .04, .06, 1], np.float32), (44, F.shape[1], 1))], 0), nome + '.png', [(sum(p.shape[1] for p in partes[:i]) + p.shape[1] / 2, 8, 23, x, 'CENTER') for i, (p, x) in enumerate(zip(partes, rot))])
    import etapa4_imagens; etapa4_imagens.TRAB = SAIDA; corpo = ref[720 - 680:720 - 80, 390:1050]
    for nome, d in (('frente', (0, -1, .06)), ('costas', (.12, 1, .10)), ('tres', (.62, -.8, .08))):
        if nome not in q: continue
        cam = olhar((0, 0, .87), d, 5); x, y, z = cam[1]; L, R = z * .5 - x * .45 + y * .8, x * .8 + y * .4 - z * .3; a = quadrado(parada(), cor[:1], emi[:1], 640, 900, cam, escala=1.24, L=L, R=R, traco=1); cam = olhar((0, 0, .95), d, 3.4); b = quadrado(ela(), cor, emi, 640, 900, cam, fov=36, L=L, R=R, traco=1); c = reduz(corpo, 990, 900); folha('1_frente' if nome == 'frente' else '2_costas' if nome == 'costas' else '3_tres_quartos', [a, b, c], ('A textura no modelo, em repouso', 'Em guarda, com o machado', 'O v\u00eddeo (ref_7)'))
    if 'machado' in q:
        bpy.ops.wm.open_mainfile(filepath=os.path.join(ORIG, 'trabalho', '3_uv.blend')); o = bpy.data.objects['machado']; V = np.array([v.co for v in o.data.vertices]) * [1, 1, -1]; F = np.array([p.vertices[:] for p in o.data.polygons])[:, ::-1]; cam = olhar((0, 0, -.08), (.12, -1, .05), 5); x, y, z = cam[1]
        a = quadrado([(V, normais(V, F)[0], F, cantos(o)[:, ::-1])], cor[1:], emi[1:], 560, 900, cam, escala=.84, L=z * .8 - x * .4 + y * .6, R=x, traco=1); folha('5_machado', [a, reduz(ref[720 - 655:720 - 115, 762:1098], 560, 900)], ('A textura no machado', 'O v\u00eddeo (ref_7)'))
    if 'rosto' in q:
        SOMBRA = False; P = []
        for d in ((0, -1, .02), (.62, -.78, .02)): cam = olhar((0, -.03, 1.565), d, 3); x, y, z = cam[1]; P.append(quadrado(parada(), cor[:1], emi[:1], 640, 720, cam, escala=.30, L=z * .7 - x * .45 + y * .7, R=x * .8 + y * .4 - z * .3, traco=1.6))
        folha('4_rosto', P + [r3[:, 330:950], reduz(ref[720 - 270:720 - 110, 575:717], 639, 720)], ('A textura no modelo, de frente', 'De tr\u00eas quartos', 'O v\u00eddeo em close (ref_3)', 'O v\u00eddeo no corpo inteiro (ref_7)'))