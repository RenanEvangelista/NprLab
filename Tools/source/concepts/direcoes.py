"""As tres direcoes. Cada funcao so monta pecas; corpo, pose, cameras e luz vem de fora e sao iguais para todas."""
import numpy as np

from corpo import norm
from pecas import *

# pele, claro, medio (calca), escuro (cabelo, bota, cabo), acento
PALETAS = dict(
    A=dict(pele='eab48c', claro='efe7d6', medio='5f8a94', escuro='202a38', acento='b4f000'),
    B=dict(pele='f3c9ab', claro='e6eef5', medio='7fa6cf', escuro='1f2f66', acento='ff4020'),
    C=dict(pele='c98a60', claro='fff3e2', medio='d9643f', escuro='14464a', acento='1fb2ff'))
NOMES = dict(A='Rompe-Aço', B='Agulha', C='Bigorna')


def dir_(az, el):
    """Direcao a partir do cranio: az 0 = frente, 90 = esquerda dela, 180 = nuca; el = altura."""
    a, e = np.radians(az), np.radians(el); return np.array([np.sin(a) * np.cos(e), -np.cos(a) * np.cos(e), np.sin(e)])


def comum(s, mostra, sobrancelha=ESCURO, bravo=0.):
    c = s.c; cab = c.em('head', 'neck') & (c.V[:, 2] > 1.40); mao = c.em('hand', *('index', 'middle', 'ring', 'pinky', 'thumb'))
    s.corpo(cab, PELE, ROSTO); s.corpo(mao | mostra, PELE, CORPO); s.rosto(sobrancelha, bravo=bravo)


def antebraco(c, lado, t):
    a, b = c.cab['lowerarm_' + lado], c.cab['hand_' + lado]; return a + (b - a) * t, norm(b - a)


# ---------------------------------------------------------------- A: pesada em cima, leve embaixo
def A(s):
    c = s.c; V = c.V; z = V[:, 2]; bra = c.em('upperarm', 'lowerarm'); wr = np.minimum(np.linalg.norm(V - c.cab['hand_l'], axis=1), np.linalg.norm(V - c.cab['hand_r'], axis=1))
    comum(s, c.em('lowerarm') & (wr < .06))
    # calca justa e bota pesada
    s.casca(c.em('pelvis', 'spine_01', 'thigh', 'calf') & (z > .22), .020, MEDIO, CALCA, [((0, 0, 1.05), (0, 0, 1)), ((0, 0, .26), (0, 0, -1))], relax=9)
    s.botas(.36, .027, sola=.034, bico=.020)
    for l in 'lr':
        k = c.cab['calf_' + l] + (c.cab['foot_' + l] - c.cab['calf_' + l]) * .34; s.anel(k + [0, .012, 0], [0, 0, 1], .070, .072, .030, ESCURO, BOTA, osso='calf_' + l)
    # jaqueta curta e enorme, com ombro quadrado e manga bufante
    dorso = c.em('spine', 'clavicle', 'neck'); ombro = np.clip((z - 1.22) / .10, 0, 1)
    off = np.where(bra, .040 + .024 * np.clip((.30 - wr) / .18, 0, 1), .040 + .014 * ombro + .012 * np.clip((1.2 - z) / .1, 0, 1)); sel = (dorso & (z > 1.0) & (z < 1.47)) | (bra & (wr > .045))
    cort = [((0, 0, 1.085), (0, 0, -1)), ((0, 0, 1.43), (0, 0, 1))] + [(tuple(antebraco(c, l, .80)[0]), tuple(antebraco(c, l, .80)[1])) for l in 'lr']
    s.casca(sel, off, CLARO, ROUPA, cort, relax=9, grossura=.012, aperta=.7)
    tronco = dorso & (z > 1.0) & (z < 1.47)
    s.casca(c.em('spine', 'pelvis'), .050, ESCURO, ROUPA, [((0, 0, 1.045), (0, 0, -1)), ((0, 0, 1.100), (0, 0, 1))], relax=6, grossura=.02, aperta=.8)   # barra canelada
    s.casca(c.em('spine', 'neck', 'clavicle', 'head') & (z > 1.35) & (z < 1.56), .009, ESCURO, GOLA, [((0, 0, 1.38), (0, 0, -1)), ((0, 0, 1.495), (0, -.25, 1))], relax=3)   # gola justa por baixo
    for l in 'lr':
        q, e = antebraco(c, l, .80); s.anel(q, e, .056, .056, .050, ESCURO, ROUPA, osso='lowerarm_' + l)
        a, b = c.cab['upperarm_' + l], c.cab['lowerarm_' + l]; s.anel(a + (b - a) * .62, b - a, .083, .083, .036, ACENTO, ROUPA, osso='upperarm_' + l)
    # gola alta: aberta na frente, sobe ate a nuca
    n, t = 41, np.linspace(-142, 142, 41); X = []
    for k, (r, h) in enumerate(((.082, 0), (.098, .33), (.112, .7), (.122, 1))):
        for a in t:
            f = np.clip((abs(a) - 60) / 82, 0, 1); alto = .135 - .070 * f; d = dir_(180 - a, 0); X.append(np.array([0, -.022, 1.405 - .035 * f]) + d * [r * 1.18, r * 1.02, 0] + [0, 0, alto * h])
    F = [[k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i] for k in range(3) for i in range(n - 1)]; X = np.array(X); ce = np.array([0, -.022, 0])
    for esc, mat in ((1.06, CLARO), (.96, ESCURO)): s.veste((X - ce) * [esc, esc, 1] + ce, F, mat, GOLA, osso='spine_03', mods=[('SOLIDIFY', dict(thickness=.009, offset=0)), ('SUBSURF', dict(levels=1, render_levels=1))])   # forro escuro: destaca o rosto
    s.casca(sel, off + .005, ACENTO, ROUPA, [((0, 0, 1.185), (0, 0, -1)), ((0, 0, 1.222), (0, 0, 1)), ((.125, 0, 1.2), (1, 0, 0)), ((-.125, 0, 1.2), (-1, 0, 0))], relax=9, grossura=.012, aperta=.7)   # faixa refletiva
    # aba de tras, como em casaco de bombeiro: e o que se move
    u = np.linspace(-1, 1, 25); X = []
    for v in np.linspace(0, 1, 13):
        X.append(np.stack([u * (.150 + .035 * v) + .06 * v ** 1.7, .030 + .105 * np.sqrt(1 - .75 * u * u) + .17 * v ** 1.5 + .014 * v * np.sin(u * 8), 1.075 - (.40 - .07 * u * u) * v + .03 * v * v], 1))
    X = np.concatenate(X); F = np.array([[k * 25 + i, k * 25 + i + 1, (k + 1) * 25 + i + 1, (k + 1) * 25 + i] for k in range(12) for i in range(24)])
    s.veste(X, F, np.where(np.arange(len(F)) // 24 == 9, ACENTO, CLARO), ROUPA, osso='pelvis', mods=[('SOLIDIFY', dict(thickness=.010, offset=0)), ('SUBSURF', dict(levels=1, render_levels=1))])
    # cabelo: corte em cunha, rente do lado do machado e longo ate o queixo do outro
    ez = c.olhos['l'][2]; s.couro(lambda az: np.interp(az, [0, 50, 78, 100, 180], [ez + .062, ez + .052, ez + .010, ez - .02, ez - .035]), .010)
    risca = s.raio(dir_(-38, 62)); rng = np.random.default_rng(4)
    for az, el, fim, ponta, w in ((22, 30, -2, .030, .024), (42, 26, -34, .030, .027), (60, 24, -44, .045, .030), (80, 22, -46, .060, .032), (102, 20, -42, .072, .032), (124, 18, -36, .080, .032), (146, 16, -30, .080, .032), (168, 16, -25, .074, .032), (190, 16, -20, .064, .030), (212, 18, -14, .054, .028), (234, 20, -6, .044, .026), (256, 24, 4, .036, .024), (278, 30, 14, .030, .022)):
        d1, d2 = dir_(az, el), dir_(az + 6, fim); q1, q2 = s.raio(d1) + d1 * .026, s.cranio + d2 * .118; meio = s.raio(norm(risca - s.cranio + (q1 - s.cranio) * .9)); meio = meio + norm(meio - s.cranio) * .030
        s.mecha([risca - norm(risca - s.cranio) * .004, meio, q1, q2 + dir_(az, 0) * .006, q2 + dir_(az + 14, -8) * ponta], w, .015, ESCURO, n=20, raiz=.7, meio=.55)
    for az, el, comp in ((-60, 58, .075), (-95, 60, .080), (-130, 62, .080), (-20, 74, .085), (60, 80, .090), (150, 76, .085)):   # topo repicado
        d = dir_(az, el); r = s.raio(d) + d * .006; s.mecha([r, r + d * .030 + dir_(100, 0) * .020, r + d * .034 + dir_(105, 10) * comp], .026, .013, ESCURO)
    for alvo, el, w, mat in ((-24, 30, .019, ESCURO), (-4, 26, .021, ESCURO), (14, 22, .022, ESCURO)):                             # franja cai para o lado longo
        q = s.raio(dir_(alvo, el)); o = norm(q - s.cranio); m_ = s.raio(norm((risca - s.cranio) * .55 + (q - s.cranio) * .55)); s.mecha([risca, m_ + norm(m_ - s.cranio) * .026, q + o * .016, q + o * .012 + [.020, 0, -.022]], w, .008, mat, n=18)
    # machado: talhadeira de resgate, chapa cheia com mordida reta e picareta
    s.cabo(1.47); s.luva(.0, .05, .024, ACENTO); s.luva(1.06, 1.12, .026, CLARO)
    L = [(1.18, .0, .026), (1.165, .10, .024), (1.085, .10, .022), (1.075, .19, .018), (1.00, .19, .015), (.975, .290, .004), (1.24, .325, .004), (1.505, .290, .004), (1.50, .17, .020), (1.455, .13, .024), (1.455, .0, .026)]
    s.chapa(L, MEDIO); s.chapa([(.966, .275, .022), (.945, .350, .001), (1.24, .402, .001), (1.535, .362, .001), (1.515, .275, .022), (1.24, .308, .022)], CLARO)
    s.chapa([(1.44, .005, .026), (1.43, -.075, .022), (1.36, -.17, .012), (1.27, -.235, .001), (1.315, -.145, .012), (1.30, -.075, .022), (1.21, -.055, .024), (1.20, .005, .026)], MEDIO)
    s.disco(1.32, .095, .066, .036, ESCURO); s.disco(1.32, .095, .046, .044, ACENTO)
    for b in (.195, .235, .275): s.chapa([(1.22, b, .022), (1.22, b + .016, .021), (1.42, b + .016, .021), (1.42, b, .022)], ACENTO)


# ---------------------------------------------------------------- B: linha fina, tranca comprida e meia capa de um lado so
def B(s):
    c = s.c; V = c.V; z = V[:, 2]; bra = c.em('upperarm', 'lowerarm'); wr = np.minimum(np.linalg.norm(V - c.cab['hand_l'], axis=1), np.linalg.norm(V - c.cab['hand_r'], axis=1))
    comum(s, c.em('lowerarm') & (wr < .05)); dorso = c.em('spine', 'clavicle', 'neck', 'pelvis')
    s.casca(c.em('pelvis', 'spine_01', 'thigh', 'calf') & (z > .3), .012, MEDIO, CALCA, [((0, 0, 1.02), (0, 0, 1)), ((0, 0, .44), (0, 0, -1))], relax=7)
    s.botas(.56, .015, sola=.030, bico=.013)
    for l in 'lr':                                                                                          # joelheira
        k = c.cab['calf_' + l]; s.casca(c.em('calf_' + l, 'thigh_' + l), .024, CLARO, BOTA, [(tuple(k + [0, 0, .075]), (.6, .3, 1)), (tuple(k + [0, 0, .075]), (-.6, .3, 1)), (tuple(k + [0, 0, -.085]), (.8, .3, -1)), (tuple(k + [0, 0, -.085]), (-.8, .3, -1)), (tuple(k + [0, -.028, 0]), (0, 1, 0))], relax=3, grossura=.012)
    s.casca((dorso & (z > .93) & (z < 1.52)) | (bra & (wr > .03)), .010, CLARO, ROUPA, [((0, 0, 1.0), (0, 0, -1)), ((0, 0, 1.485), (0, 0, 1))] + [(tuple(antebraco(c, l, .93)[0]), tuple(antebraco(c, l, .93)[1])) for l in 'lr'], relax=5)
    for l in 'lr': s.casca(c.em('lowerarm_' + l), .017, ESCURO, ROUPA, [(tuple(antebraco(c, l, .42)[0]), tuple(-antebraco(c, l, .42)[1])), (tuple(antebraco(c, l, .90)[0]), tuple(antebraco(c, l, .90)[1]))], relax=3)
    s.casca(dorso, .018, ESCURO, ROUPA, [((0, 0, .985), (0, 0, -1)), ((0, 0, 1.030), (0, 0, 1))], relax=3)
    # meia capa: sai da gola, cobre so o ombro esquerdo e termina em ponta
    topo = curva([[.050, -.105, 1.430], [.10, -.115, 1.405], [.155, -.095, 1.395], [.205, -.045, 1.395], [.215, .03, 1.395], [.14, .072, 1.425], [.03, .080, 1.445], [-.07, .062, 1.440]], 44); u = np.linspace(0, 1, 44)
    comp = np.interp(u, [0, .15, .42, .62, .85, 1], [.05, .12, .40, .88, .46, .16]); topo = s.p.pele(topo, s.pesos(topo, c.em('spine_03', 'clavicle', 'neck'))); X = []; m = 22
    ce = topo.mean(0); fora = norm((topo - ce) * [1, 1, 0])
    for v in np.linspace(0, 1, m):
        prega = (.020 * np.sin(u * 34) + .010 * np.sin(u * 61 + 1)) * v
        X.append(topo + fora * (.012 + .105 * np.sin(min(v * 1.9, 1.57)) * (comp > .1) * .55 + prega)[:, None] + np.stack([.16 * comp * v ** 1.6, .20 * comp * v ** 1.5, -comp * v], 1))
    X = np.concatenate(X); n = 44; F = [[k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i] for k in range(m - 1) for i in range(n - 1)]
    s.malha(X, F, ESCURO, GOLA, mods=[('SOLIDIFY', dict(thickness=.010, offset=0)), ('SUBSURF', dict(levels=1, render_levels=1))])
    s.anel([0, -.012, 1.462], [0, -.25, 1], .066, .068, .060, ESCURO, GOLA, sel=c.em('spine_03', 'neck'))
    # cabelo preso, com franja em lamina e tranca que varre para o lado oposto ao machado
    ez = c.olhos['l'][2]; s.couro(lambda az: np.interp(az, [0, 50, 75, 100, 180], [ez + .060, ez + .050, ez + .015, ez - .005, ez - .030]), .009)
    for az, alvo, comp, w in ((-20, -52, .115, .020), (-2, -30, .050, .017), (14, 36, .060, .018), (30, 58, .150, .020)):
        d = dir_(az, 60); r = s.raio(d) - d * .006; q = s.raio(dir_(alvo, 26)); o = norm(q - s.cranio); s.mecha([r, r + d * .018 + (q - r) * .45, q + o * .012, q + o * .010 + [0, 0, -comp * .55], q + o * .002 + [0, -.004, -comp]], w, .007, ESCURO, n=18)
    no = s.raio(dir_(180, 52)); b0 = s.p.ponto('head', no + norm(no - s.cranio) * .035); s.veste(*varre([no - [0, 0, 0], no + norm(no - s.cranio) * .03], .038, .038, [1, 0, 0], 16), ACENTO, CABELO, osso='head')
    P = curva([b0, b0 + [.03, .085, .045], b0 + [.12, .19, -.02], b0 + [.22, .25, -.20], b0 + [.31, .27, -.42], b0 + [.44, .30, -.60], b0 + [.60, .33, -.67]], 200); T = norm(np.gradient(P, axis=0)); q = 27; s.malha(*varre(P[2:182], np.linspace(.026, .014, 180), np.linspace(.026, .014, 180), [0, 1, 0], 10), ESCURO, CABELO)
    for i in range(q):                                                                                      # gomos alternados
        k = int(4 + i * 176 / q); lado = 1 if i % 2 else -1; e = norm(np.cross(T[k], [0, 1, .2])); g = .050 * (1 - .42 * i / q)
        a = P[k] + e * lado * g * .42; s.gomo(a, norm(T[k] - e * lado * .75), g * 1.30, g * .74, ESCURO)
    f = P[182]; d = T[182]; s.malha(*varre([f - d * .012, f + d * .012], .021, .021, [0, 1, 0], 12), ACENTO, CABELO)
    for a in (-1, 0, 1): e = norm(np.cross(d, [0, 1, 0])); s.mecha([f, f + d * .07 + e * a * .022, f + d * .16 + e * a * .030], .019, .012, ESCURO, mundo=True, frente=[0, 1, 0])
    # machado: lamina comprida paralela ao cabo; o nucleo e uma barra acesa no vao
    s.cabo(1.36); s.luva(0, .035, .023, CLARO)
    ext = [(.80, .135), (.845, .285), (1.10, .292), (1.36, .285), (1.615, -.010)]; inte = [(1.615, -.010), (1.45, .035), (1.37, .115), (.90, .115), (.80, .135)]
    s.chapa([(a, b, .004) for a, b in ext] + [(a, b, .015) for a, b in inte[1:-1]], CLARO)
    s.chapa([(.93, .112, .021), (1.36, .112, .021), (1.41, .090, .021), (1.35, .175, .019), (.96, .175, .019)], MEDIO)
    for a, w in ((.955, .024), (1.315, .026)): s.chapa([(a - w, -.03, .024), (a - w * .8, .135, .019), (a + w * .8, .125, .019), (a + w, -.03, .024)], ESCURO)
    s.malha(*varre(s.noeixo(np.array([.985, 1.0, 1.27, 1.285]), np.full(4, .066)), .025 * np.array([.8, 1, 1, .8]), .025 * np.array([.8, 1, 1, .8]), GROSSO, 14), ACENTO, MACHADO)
    s.chapa([(1.33, 0, .018), (1.40, -.035, .010), (1.30, -.115, .002), (1.24, -.05, .010), (1.25, 0, .018)], CLARO)


# ---------------------------------------------------------------- C: nuvem de cabelo, colete seco e calca larga
def C(s):
    c = s.c; V = c.V; z = V[:, 2]; dorso = c.em('spine', 'clavicle', 'neck', 'pelvis'); comum(s, c.em('upperarm', 'lowerarm', 'clavicle', 'spine_03'), ESCURO)
    s.botas(.30, .016, sola=.032, bico=.017)
    perna = c.em('pelvis', 'spine_01', 'thigh', 'calf'); cx = np.where(V[:, 0] > 0, c.cab['calf_l'][0], c.cab['calf_r'][0]); dentro = np.clip(-(V[:, 0] - cx) * np.sign(cx) / .05, 0, 1)
    off = np.interp(z, [.20, .26, .33, .45, .62, .80, .95, 1.0], [.028, .050, .092, .105, .088, .060, .022, .012]) * (1 - .35 * dentro)
    s.casca(perna & (z > .20), off, MEDIO, CALCA, [((0, 0, 1.0), (0, 0, 1)), ((0, 0, .245), (0, 0, -1))], relax=8, aperta=.75)
    for l in 'lr':
        k = c.cab['calf_' + l] + (c.cab['foot_' + l] - c.cab['calf_' + l]) * .60; s.anel(k + [0, .012, .030], [0, 0, 1], .083, .086, .058, CLARO, CALCA, osso='calf_' + l)
    s.casca(dorso & (z > .95) & (z < 1.54), .012 + .006 * np.clip((z - 1.4) / .05, 0, 1), ESCURO, ROUPA, [((0, 0, .97), (0, 0, -1)), ((0, 0, 1.495), (0, 0, 1)), ((.138, 0, 1.36), (1, 0, .55)), ((-.138, 0, 1.36), (-1, 0, .55))], relax=4, grossura=.010)
    for l in 'lr':                                                                                          # faixas de punho
        s.casca(c.em('lowerarm_' + l, 'hand_' + l), .012, CLARO, ROUPA, [(tuple(antebraco(c, l, .48)[0]), tuple(-antebraco(c, l, .48)[1])), (tuple(antebraco(c, l, .96)[0]), tuple(antebraco(c, l, .96)[1]))], relax=3)
        q, e = antebraco(c, l, .50); s.anel(q, e, .043, .043, .020, ACENTO, ROUPA, osso='lowerarm_' + l)
    # faixa larga na cintura com no e duas pontas curtas
    for h, r in ((1.045, .024), (1.000, .032)): s.casca(dorso, r, CLARO, ROUPA, [((0, 0, h - .030), (0, .08, -1)), ((0, 0, h + .030), (0, -.08, 1))], relax=4, grossura=.012, aperta=.8)
    s.veste(*varre(curva([[-.02, .12, 1.0], [.03, .150, .985], [.08, .12, .97]], 9), np.array([.02, .03, .036, .038, .038, .038, .036, .03, .02]), .030, [0, 1, 0], 12), CLARO, ROUPA, osso='pelvis')
    for x, comp, v in ((.05, .42, .15), (.01, .33, .03)): s.fita(curva([[x - .01, .135, .99], [x, .195, .92], [x + v * .3, .225, .98 - comp * .5], [x + .05 + v, .27, .98 - comp * .82], [x + .16 + v * 1.6, .36, .98 - comp * .86]], 20), .046, CLARO, ROUPA, 'pelvis')
    # cabelo: nuvem de cachos, aberta no rosto
    rng = np.random.default_rng(11); ez = c.olhos['l'][2]; s.couro(lambda az: np.interp(az, [0, 50, 78, 100, 180], [ez + .055, ez + .045, ez + .01, ez - .03, ez - .05]), .012, CLARO); bolas = []
    for i in range(150):
        e = np.degrees(np.arcsin(1 - 1.42 * (i + .5) / 150)); az = (i * 137.508) % 360 - 180
        if abs(az) < np.interp(e, [-30, 0, 30, 48], [84, 74, 60, 0]): continue
        d = dir_(az, e); r = .148 + .030 * max(0, -np.cos(np.radians(az))) + .024 * abs(np.sin(np.radians(az))) + .018 * np.sin(np.radians(max(e, 0))) + rng.uniform(-.014, .014); bolas.append((s.cranio + [0, .022, .018] + d * r * [1, 1, .92], rng.uniform(.040, .058)))
    s.nuvem(bolas, CLARO); s.nuvem([(s.cranio + dir_(a, e) * q, r) for a, e, q, r in ((30, 47, .150, .042), (46, 38, .164, .042), (62, 28, .172, .040), (78, 14, .176, .036), (88, -2, .172, .030))], ACENTO)
    # machado: bigorna vazada, nucleo solto no vao e martelo do outro lado
    s.cabo(1.45); s.luva(0, .045, .025, CLARO); s.luva(1.08, 1.12, .026, ACENTO)
    fora = [(1.14, .0, .028), (1.10, .10, .026), (.985, .27, .020), (.965, .310, .004), (1.21, .345, .004), (1.475, .320, .004), (1.50, .25, .020), (1.42, .12, .026), (1.42, .0, .028)]
    s.chapa(fora, ESCURO, [[(1.18, .055, .028), (1.165, .115, .026), (1.095, .245, .020), (1.40, .245, .020), (1.365, .115, .026), (1.365, .055, .028)]])
    s.chapa([(.955, .295, .021), (.930, .372, .001), (1.21, .425, .001), (1.505, .392, .001), (1.490, .300, .021), (1.21, .330, .021)], CLARO)
    s.chapa([(1.252, .04, .010), (1.258, .265, .010), (1.272, .265, .010), (1.278, .04, .010)], CLARO)      # eixo que segura o nucleo
    s.gomo(s.noeixo(1.265, .155), EIXO, .054, .054, ACENTO, MACHADO)
    s.chapa([(1.23, .02, .030), (1.23, -.075, .030), (1.37, -.075, .030), (1.37, .02, .030)], ESCURO); s.chapa([(1.205, -.075, .046), (1.205, -.150, .046), (1.395, -.150, .046), (1.395, -.075, .046)], CLARO)


MONTA = dict(A=A, B=B, C=C)
