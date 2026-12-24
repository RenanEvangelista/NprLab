"""Ciclo 2: D, E e F, com machado de dois gumes. Mesmo corpo, pose, cameras e luz para as tres."""
import numpy as np

from corpo import GROSSO, norm
from direcoes import antebraco, comum, dir_
from pecas import *

PALETAS = dict(
    D=dict(pele='cf9066', claro='fff3e2', medio='d2502f', escuro='15323a', acento='1fb2ff'),
    E=dict(pele='eab48c', claro='dfe3dc', medio='6f8f86', escuro='1a2322', acento='b4f000'),
    F=dict(pele='f9dac4', claro='e6eef5', medio='d8402f', escuro='1c2740', acento='1ff0b4'))
NOMES = dict(D='Trovoada', E='Fenda', F='Cometa')
CENTRO = 1.27                                             # onde a cabeca cruza o cabo
VENTO = np.array([.62, .58, .06])                         # cabelo e panos fogem para o lado oposto ao machado


# ---------------------------------------------------------------- machado: cada lado e uma lamina propria; lado = +1 (fora) ou -1 (perto dela)
def poe(s, pts, lado, mat, furos=()):
    f = lambda L: [(CENTRO + a, b * lado, e) for a, b, e in L]; return s.chapa(f(pts), mat, [f(q) for q in furos])


def arco3(p, q, r, n):
    """Arco de circulo que passa por tres pontos."""
    p, q, r = (np.array(k, float) for k in (p, q, r)); A = 2 * np.array([q - p, r - p]); ce = np.linalg.solve(A, [q @ q - p @ p, r @ r - p @ p]); g = lambda k: np.arctan2(*(k - ce)[::-1])
    a, b, c = g(p), g(q), g(r); b = a + (b - a + np.pi) % (2 * np.pi) - np.pi; c = b + (c - b + np.pi) % (2 * np.pi) - np.pi; t = np.linspace(a, c, n); return ce + np.linalg.norm(p - ce) * np.stack([np.cos(t), np.sin(t)], 1)


def tira(s, fora, dentro, e0, e1, lado, mat):
    """Faixa entre duas curvas de mesmo tamanho, em quads: o gume, sem quina quebrada."""
    n = len(fora); P = lambda c, e, k: s.noeixo(CENTRO + c[:, 0], c[:, 1] * lado, np.full(n, e * k)); X = np.concatenate([P(fora, e0, 1), P(dentro, e1, 1), P(fora, e0, -1), P(dentro, e1, -1)]); q = np.arange(n - 1)
    F = [[i, i + 1, n + i + 1, n + i] for i in q] + [[2 * n + i, 3 * n + i, 3 * n + i + 1, 2 * n + i + 1] for i in q] + [[i, 2 * n + i, 2 * n + i + 1, i + 1] for i in q] + [[n + i, n + i + 1, 3 * n + i + 1, 3 * n + i] for i in q]; s.malha(X, F, mat, MACHADO)


def lamina(s, lado, baixo, meio, cima, colo, cava, recuo, mat, mat_fio, furos=(), n=23):
    """Leque: colo (a0, a1) junto ao cabo, laterais concavas e gume convexo continuo de uma ponta aguda a outra."""
    gume = arco3(baixo, meio, cima, n); g = 1 - np.abs(np.linspace(-1, 1, n)) ** 1.5
    desce = curva([cima, cava[1], (colo[1], .040)], 9)[1:]; sobe = curva([(colo[0], .040), cava[0], baixo], 9)[:-1]
    dentro = gume - np.stack([g * 0, recuo * g], 1); e = lambda p: .024 - .017 * min(p[1] / .26, 1)
    poe(s, [(a, b, .004) for a, b in dentro] + [(a, b, e((a, b))) for a, b in desce] + [(a, b, e((a, b))) for a, b in sobe], lado, mat, furos)
    tira(s, gume, dentro, .001, .017, lado, mat_fio)


def haste(s, mat_cone, mat_anel, topo):
    """Cabo, ponteira, anel e cone de encaixe."""
    s.cabo(CENTRO + .10); s.malha(*varre(s.noeixo(np.array([-.045, -.01, .03, .045]), np.zeros(4)), [.002, .022, .024, .018], [.002, .022, .024, .018], GROSSO, 12), mat_anel, MACHADO)
    a = CENTRO + np.array([-.34, -.335, -.315, -.31]); r = np.array([.022, .031, .031, .022]); s.malha(*varre(s.noeixo(a, a * 0), r, r, GROSSO, 8), mat_anel, MACHADO, liso=False)
    a = CENTRO + np.array([-.31, -.16, -.06, .075, .10]); r = np.array([.019, .032, .050, .050, .030]); s.malha(*varre(s.noeixo(a, a * 0), r, r * .9, GROSSO, 12), mat_cone, MACHADO)
    poe(s, [(.07, -.032, .022), (topo * .55, -.022, .016), (topo, 0, .001), (topo * .55, .022, .016), (.07, .032, .022)], 1, mat_anel)


def machado_fenda(s, cone, anel):
    """Chapas cheias com barba comprida, rasgadas por um raio unico de ponta a ponta."""
    haste(s, cone, anel, .300)
    lamina(s, 1, (-.385, .165), (-.075, .350), (.215, .275), (-.070, .085), ((-.135, .120), (.120, .150)), .052, ESCURO, CLARO); lamina(s, -1, (-.340, .165), (-.065, .340), (.222, .268), (-.070, .085), ((-.125, .120), (.125, .150)), .052, ESCURO, CLARO)
    R_ = np.array([(-.150, .262), (-.045, .205), (-.085, .150), (.030, .085), (-.030, .035), (.050, -.040), (-.020, -.095), (.075, -.155), (.025, -.205), (.125, -.262)]); w = np.array([.002, .013, .015, .018, .021, .021, .018, .015, .013, .002])
    s.chapa([(CENTRO + a - q, b, .058) for (a, b), q in zip(R_, w)] + [(CENTRO + a + q, b, .058) for (a, b), q in zip(R_[::-1], w[::-1])], ACENTO)


# ---------------------------------------------------------------- roupa e cabelo pontudos
def pano(s, P, larg, mat, osso='pelvis', esp=.007, reg=ROUPA, mat_ponta=None):
    """Tira que alarga e termina em ponta."""
    n = len(P); t = np.linspace(0, 1, n); w = larg * np.interp(t, [0, .25, .62, 1], [.55, 1, .92, .03]); X, F = varre(P, w, esp, [0, 1, 0], 8)
    m = mat if mat_ponta is None else np.append(np.where(np.arange(len(F) - 2) // 8 >= (n - 1) * .72, mat_ponta, mat), [mat, mat_ponta]); return s.veste(X, F, m, reg, osso=osso)


def mechao(s, pts, larg, fina, mat, ponta=None, corte=.68, n=18, raiz=.7, meio=.3, frente=None):
    """Mecha com a ponta de outra cor."""
    P = curva(pts, n); t = np.linspace(0, 1, n); q = np.interp(t, [0, meio, 1], [raiz, 1, .02]) ** .9; X, F = varre(P, larg * q, fina * q, P[0] - s.cranio if frente is None else frente, 8)
    m = np.append(np.where(np.arange(len(F) - 2) // 8 >= (n - 1) * corte, ponta, mat), [mat, ponta]) if ponta else mat; s.veste(X, F, m, CABELO, osso='head')


def colete(s, off, mat, z0, cava=.150, topo=1.485, inclina=.22):
    """Sem manga: a selecao passa do ombro e um plano so corta a cava, por isso a borda sai limpa."""
    c = s.c; z = c.V[:, 2]; sel = c.em('spine', 'clavicle', 'neck', 'pelvis', 'upperarm') & (z > z0 - .06) & (z < topo + .06)
    s.casca(sel, off, mat, ROUPA, [((0, 0, z0), (0, 0, -1)), ((0, 0, topo), (0, -.2, 1)), ((cava, 0, 1.36), (1, 0, inclina)), ((-cava, 0, 1.36), (-1, 0, inclina))], relax=4, grossura=.010)


def cinto(s, z, alt, off, mat):
    s.casca(s.c.em('spine', 'pelvis', 'thigh'), off, mat, ROUPA, [((0, 0, z - alt / 2), (0, 0, -1)), ((0, 0, z + alt / 2), (0, 0, 1))], relax=4, grossura=.012, aperta=.8)


def faixa_braco(s, lado, osso, t0, t1, off, mat):
    c = s.c; filho = dict(lowerarm='hand_', upperarm='lowerarm_')[osso] + lado; a, b = c.cab[osso + '_' + lado], c.cab[filho]; e = norm(b - a)
    s.casca(c.em('lowerarm_' + lado, 'hand_' + lado, 'upperarm_' + lado), off, mat, ROUPA, [(tuple(a + (b - a) * t0), tuple(-e)), (tuple(a + (b - a) * t1), tuple(e))], relax=3)


def risco(s, x0, x1, z0, z1, g, mat=ACENTO):
    """Pintura de guerra: traco que afina, nos dois lados do rosto. z medido a partir do olho."""
    t = np.linspace(0, 1, 9); ez = s.c.olhos['l'][2]
    for l in (1, -1): z = ez + z0 + (z1 - z0) * t; w = g * np.sin(np.pi * np.clip(t * .8 + .15, 0, 1)); s.decalque(l * (x0 + (x1 - x0) * t), z - w, z + w, .0018, mat, linhas=3)


def gola(s, mat, altura, ang, base=1.415, r0=.078, r1=.112):
    """Gola em pe; altura(|angulo a partir da nuca|)."""
    n = 41; X = []
    for k, r in enumerate((r0, (r0 * 2 + r1) / 3 + .003, (r0 + r1 * 2) / 3 + .003, r1)):
        for a in np.linspace(-ang, ang, n):
            d = dir_(180 - a, 0); X.append(np.array([0, -.020, base - .030 * np.clip((abs(a) - 60) / 80, 0, 1)]) + d * [r * 1.12, r * 1.02, 0] + [0, 0, altura(abs(a)) * k / 3])
    F = [[k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i] for k in range(3) for i in range(n - 1)]; s.veste(X, F, mat, GOLA, osso='spine_03', mods=[('SOLIDIFY', dict(thickness=.009, offset=0)), ('SUBSURF', dict(levels=1, render_levels=1))])


BRACOS = ('upperarm', 'lowerarm', 'clavicle', 'spine_03')


# ---------------------------------------------------------------- D: evolucao da Bigorna
def D(s):
    c = s.c; V = c.V; z = V[:, 2]; ez = c.olhos['l'][2]; comum(s, c.em(*BRACOS), bravo=1.); risco(s, .020, .064, -.022, -.036, .0042); risco(s, .026, .060, -.036, -.050, .0034)
    s.botas(.34, .018, sola=.034, bico=.017)
    perna = c.em('pelvis', 'spine_01', 'thigh', 'calf'); cx = np.where(V[:, 0] > 0, c.cab['calf_l'][0], c.cab['calf_r'][0]); dentro = np.clip(-(V[:, 0] - cx) * np.sign(cx) / .05, 0, 1)
    off = np.interp(z, [.26, .32, .40, .52, .68, .82, .95, 1.02], [.022, .040, .066, .078, .066, .044, .020, .012]) * (1 - .72 * dentro)      # folga so por fora: as pernas nao se misturam
    s.casca(perna & (z > .24), off, MEDIO, CALCA, [((0, 0, 1.02), (0, 0, 1)), ((0, 0, .31), (0, 0, -1))], relax=7, aperta=.75)
    for l in 'lr': k = c.cab['calf_' + l] + (c.cab['foot_' + l] - c.cab['calf_' + l]) * .44; s.anel(k + [0, .010, .010], [0, 0, 1], .076, .080, .058, CLARO, CALCA, osso='calf_' + l)
    colete(s, .012, ESCURO, .99); cinto(s, 1.005, .085, .028, CLARO)
    # tira cruzada no peito e nas costas, com gola em duas pontas
    s.casca(c.em('spine', 'clavicle'), .021, CLARO, ROUPA, [((0, 0, 1.22), (.75, 0, -.66)), ((-.030, 0, 1.25), (-.75, 0, .66)), ((.150, 0, 1.36), (1, 0, .22)), ((-.150, 0, 1.36), (-1, 0, .22)), ((0, 0, 1.06), (0, 0, -1)), ((0, 0, 1.42), (0, 0, 1))], relax=3)
    gola(s, ESCURO, lambda a: .055 + .085 * np.clip((a - 95) / 40, 0, 1) ** 1.5, 138)
    for l in 'lr': faixa_braco(s, l, 'lowerarm', .30, .97, .012, ESCURO); faixa_braco(s, l, 'lowerarm', .24, .32, .017, ACENTO)
    faixa_braco(s, 'l', 'upperarm', .50, .60, .010, CLARO)
    for x, comp, v, w in ((.045, .60, .10, .052), (-.02, .50, -.02, .046), (.09, .36, .13, .040)):
        pano(s, curva([[x, .130, 1.00], [x + .01, .185, .92], [x + .03 + v * .4, .215, .99 - comp * .50], [x + .06 + v, .29, .99 - comp * .82], [x + .15 + v * 1.7, .39, .99 - comp]], 22), w, CLARO, mat_ponta=ACENTO if comp == .60 else None)
    # juba: a nuvem da Bigorna agora estoura em pontas que voam para tras
    s.couro(lambda az: np.interp(az, [0, 50, 78, 100, 180], [ez + .055, ez + .045, ez + .01, ez - .03, ez - .05]), .012, CLARO); rng = np.random.default_rng(3); bolas = []
    for i in range(110):
        e = np.degrees(np.arcsin(1 - 1.40 * (i + .5) / 110)); az = (i * 137.508) % 360 - 180
        if abs(az) < np.interp(e, [-30, 0, 30, 48], [88, 78, 62, 0]): continue
        bolas.append((s.cranio + [0, .020, .010] + dir_(az, e) * (.122 + rng.uniform(-.008, .010)), rng.uniform(.036, .048)))
    s.nuvem(bolas, CLARO)
    for i in range(62):
        e = np.degrees(np.arcsin(1 - 1.44 * (i + .5) / 62)); az = (i * 137.508 + 40) % 360 - 180
        if abs(az) < np.interp(e, [-30, 0, 30, 60], [100, 92, 80, 50]): continue
        d = dir_(az, e); fuga = max(0, d @ norm(VENTO)); comp = .085 + .36 * fuga + rng.uniform(-.02, .05); r = s.cranio + [0, .02, .01] + d * .105; v = norm(d * .55 + VENTO * (.75 + .8 * fuga) + [0, 0, -.10 + .12 * np.sin(i * 2.1)]); cacho = np.cross(v, [0, 0, 1]) * .022 * (-1) ** i + np.array([0, 0, .030]) * np.cos(i * 1.7)
        mechao(s, [r, r + d * .055, r + d * .055 + (d * .35 + v * .65) * comp * .42 + cacho, r + d * .055 + v * comp * .74 - cacho, r + d * .055 + v * comp + cacho], .044, .027, CLARO, ACENTO if i % 5 == 0 else None, .60)
    # machado: a moldura vazada, agora dos dois lados, com o nucleo no meio
    haste(s, MEDIO, CLARO, .305); jan = [(-.052, .100, .020), (-.150, .205, .012), (-.080, .238, .010), (.0, .248, .009), (.070, .238, .010), (.132, .208, .012), (.052, .100, .020)]
    lamina(s, 1, (-.290, .225), (.0, .358), (.255, .240), (-.100, .095), ((-.150, .125), (.138, .128)), .064, ESCURO, CLARO, [jan]); lamina(s, -1, (-.272, .220), (.0, .346), (.250, .235), (-.100, .095), ((-.145, .122), (.136, .125)), .064, ESCURO, CLARO, [jan])
    s.disco(CENTRO, 0, .082, .058, CLARO); s.disco(CENTRO, 0, .060, .068, ACENTO)


# ---------------------------------------------------------------- E: crista, ombreira de um lado e duas caudas em ponta
def E(s):
    c = s.c; V = c.V; z = V[:, 2]; ez = c.olhos['l'][2]; comum(s, c.em(*BRACOS), bravo=1.3); risco(s, .012, .066, -.030, -.024, .0060)
    s.casca(c.em('pelvis', 'spine_01', 'thigh', 'calf') & (z > .28), .016, MEDIO, CALCA, [((0, 0, 1.03), (0, 0, 1)), ((0, 0, .36), (0, 0, -1))], relax=8)
    s.botas(.46, .019, sola=.036, bico=.018); cinto(s, 1.005, .045, .024, ESCURO)
    for l, x in (('l', 1), ('r', -1)):                                                                     # joelheira que sobe em ponta e placa na coxa
        q = c.cab['calf_' + l]; s.casca(c.em('calf_' + l, 'thigh_' + l), .030, CLARO, BOTA, [(tuple(q + [0, 0, .125]), (.75, 0, .5)), (tuple(q + [0, 0, .125]), (-.75, 0, .5)), (tuple(q + [0, 0, -.13]), (.7, 0, -.5)), (tuple(q + [0, 0, -.13]), (-.7, 0, -.5)), (tuple(q + [0, -.022, 0]), (0, 1, 0))], relax=4, grossura=.012)
        t = c.cab['thigh_' + l]; s.casca(c.em('thigh_' + l, 'pelvis'), .030, ESCURO, ROUPA, [((t[0] * .55, 0, .80), (-x, 0, 0)), ((0, 0, 1.0), (0, 0, 1)), ((t[0] + x * .055, 0, .665), (-x * .75, 0, -.5)), ((t[0] + x * .055, 0, .665), (x * .55, 0, -.8)), ((0, .010, 0), (0, 1, 0))], relax=5, grossura=.012)
    colete(s, .015, ESCURO, 1.0, cava=.138, inclina=.10)
    cinto(s, 1.105, .026, .024, CLARO); cinto(s, 1.060, .026, .024, CLARO)
    gola(s, ESCURO, lambda a: .060 + .105 * np.clip((a - 80) / 50, 0, 1) ** 1.3, 132, r1=.128)
    S = c.cab['upperarm_l']                                                                                 # ombreira: tres placas, cada uma com uma ponta
    for k, (dx, dz, g, mat) in enumerate(((.048, -.062, .90, ESCURO), (.026, -.018, 1.0, CLARO), (-.004, .026, .92, ESCURO))):
        o = S + [dx, 0, dz]; q = np.array([[-.075, -.070, .020], [-.075, .070, .020], [-.02, -.088, -.015], [-.02, .088, -.015], [.055, -.055, -.02], [.055, .055, -.02], [-.03, 0, .052], [.035, 0, .042], [.155, 0, .098]]) * g * 1.15; s.veste(*casco(o + q), mat, ROUPA, osso='upperarm_l' if k < 2 else 'clavicle_l', liso=False, mods=[('BEVEL', dict(width=.004, segments=1))])
    for l in 'lr': faixa_braco(s, l, 'lowerarm', .22, .96, .013, ESCURO); faixa_braco(s, l, 'lowerarm', .55, .66, .018, ACENTO)
    faixa_braco(s, 'r', 'upperarm', .40, .48, .010, ESCURO); faixa_braco(s, 'r', 'upperarm', .55, .60, .010, ESCURO)
    for x, comp, v in ((.085, .70, .16), (-.055, .62, .02)): pano(s, curva([[x, .110, 1.01], [x * 1.05, .170, .90], [x * 1.1 + v * .4, .215, 1.0 - comp * .52], [x * 1.1 + v, .30, 1.0 - comp * .82], [x * 1.1 + v * 1.8, .41, 1.0 - comp]], 24), .078, ESCURO, mat_ponta=ACENTO)
    # laterais raspadas e crista de laminas que corre da testa a nuca
    s.couro(lambda az: np.interp(az, [0, 50, 78, 100, 180], [ez + .060, ez + .050, ez + .012, ez - .02, ez - .035]), .006)
    for i, t in enumerate(np.linspace(0, 1, 17)):
        ang = 64 + t * 130; d = dir_(0, ang) if ang <= 90 else dir_(180, 180 - ang); r = s.raio(d) - d * .010; comp = np.interp(t, [0, .25, .55, .8, 1], [.14, .235, .30, .33, .30]) + (.035 if i % 2 else -.02)
        v = norm(d * .62 + np.array([.34, .62, 0]) + [0, 0, np.interp(t, [0, .5, 1], [.55, .15, -.45])]); lx = .012 if i % 2 else -.012
        mechao(s, [r + [lx, 0, 0], r + d * comp * .34 + [lx * 1.5, 0, 0], r + (d * .45 + v * .55) * comp * .72 + [lx * 2, 0, 0], r + v * comp], .042, .020, ACENTO, frente=[1, 0, .02], n=16, raiz=.9)
    machado_fenda(s, CLARO, ESCURO)


# ---------------------------------------------------------------- F: cabelo comprido em chama, manto curto rasgado e botas em ponta
def F(s):
    c = s.c; V = c.V; z = V[:, 2]; ez = c.olhos['l'][2]; comum(s, c.em(*BRACOS), bravo=1.1); risco(s, .040, .056, -.018, -.052, .0050)
    s.casca(c.em('pelvis', 'spine_01', 'thigh', 'calf') & (z > .3), .013, ESCURO, CALCA, [((0, 0, 1.03), (0, 0, 1)), ((0, 0, .40), (0, 0, -1))], relax=7)
    s.botas(.45, .020, MEDIO, ESCURO, sola=.036, bico=.017)
    for l in 'lr':
        k = c.cab['calf_' + l]; s.casca(c.em('calf_' + l, 'thigh_' + l), .032, CLARO, BOTA, [(tuple(k + [0, 0, .150]), (.80, 0, .40)), (tuple(k + [0, 0, .150]), (-.80, 0, .40)), (tuple(k + [0, 0, -.045]), (0, 0, -1)), (tuple(k + [0, -.020, 0]), (0, 1, 0))], relax=4, grossura=.012)
        faixa_braco(s, l, 'lowerarm', .18, .97, .012, MEDIO); faixa_braco(s, l, 'lowerarm', .80, .90, .018, CLARO)
    colete(s, .012, ESCURO, 1.0, cava=.142); cinto(s, 1.010, .050, .022, MEDIO)
    s.casca(c.em('spine'), .021, MEDIO, ROUPA, [((.012, 0, 1.2), (1, 0, .16)), ((-.030, 0, 1.2), (-1, 0, -.16)), ((0, 0, 1.03), (0, 0, -1)), ((0, 0, 1.40), (0, 0, 1)), ((0, -.03, 1.2), (0, 1, 0))], relax=3)
    # manto curto: so ate o ombro, barra em dentes desiguais
    n, m = 96, 9; dente = np.abs((np.arange(n) % 12) / 6 - 1); X = []
    for v in np.linspace(0, 1, m):
        for a, d_ in zip(np.linspace(-150, 150, n), dente):
            f = np.clip((abs(a) - 95) / 55, 0, 1); d = dir_(180 - a, 0); queda = v * (.150 - .045 * f + .105 * (1 - d_) * v); lar = 1 + 1.55 * np.sin(min(v * 1.25, 1.) * np.pi / 2)
            X.append(np.array([0, -.016, 1.455 - .045 * f]) + d * [.082 * lar * 1.10, .080 * (1 + .85 * np.sin(min(v * 1.2, 1.) * np.pi / 2)), 0] - [0, 0, queda])
    Fc = [[k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i] for k in range(m - 1) for i in range(n - 1)]; s.veste(X, Fc, CLARO, GOLA, osso='spine_03', mods=[('SOLIDIFY', dict(thickness=.010, offset=1))]); gola(s, ESCURO, lambda a: .075, 170, r1=.092)
    pano(s, curva([[.10, .095, 1.00], [.125, .150, .90], [.16, .19, .76], [.22, .26, .62], [.33, .36, .52]], 22), .070, MEDIO)
    # cabelo comprido, em mechas que voam para tras e para o lado
    s.couro(lambda az: np.interp(az, [0, 50, 78, 100, 180], [ez + .060, ez + .050, ez + .010, ez - .02, ez - .040]), .012, MEDIO); rng = np.random.default_rng(5)
    for az, el, comp in [(a, e, l) for e, l, lista in ((66, .58, (30, 90, 150, 210, 270, 330)), (40, .66, (62, 95, 128, 160, 192, 225, 258, 290)), (12, .60, (88, 115, 142, 170, 198, 226, 252)), (-12, .46, (120, 150, 180, 210, 236))) for a in lista]:
        d = dir_(az, el); r = s.raio(d) + d * .002; q = comp * rng.uniform(.80, 1.12); v = norm(VENTO + d * .32 + [0, 0, np.interp(el, [-12, 66], [-.45, .02])] + rng.normal(0, .05, 3)); onda = .035 * np.sin(az * .05 + el)
        mechao(s, [r, r + d * .045 + v * .05, r + d * .060 + v * q * .42 + [0, 0, -.05 + onda], r + d * .045 + v * q * .75 + [0, 0, -.03 - onda], r + d * .03 + v * q + [0, 0, .045]], .050, .020, MEDIO, n=24, raiz=.8, meio=.35)
    for a0, alvo, comp, w in ((-30, -56, .19, .022), (-14, -30, .085, .021), (6, 6, .075, .020), (24, 38, .10, .022), (40, 62, .22, .024)):
        d = dir_(a0, 60); r = s.raio(d) - d * .004; q = s.raio(dir_(alvo, 28)); o = norm(q - s.cranio); mechao(s, [r, r + d * .026 + (q - r) * .4, q + o * .018, q + o * .020 + [.012, 0, -comp * .5], q + o * .010 + [.030, .004, -comp]], w, .008, MEDIO, n=16)
    # machado: duas foices largas presas por garfos, com trilho aceso nas costas de cada uma
    haste(s, MEDIO, CLARO, .305)
    for lado, m_ in ((1, .352), (-1, .340)):
        n = 31; g = 1 - np.abs(np.linspace(-1, 1, n)) ** 2.2; gume = arco3((-.315, .165), (0, m_), (.292, .185), n); costas = arco3((-.315, .165), (0, m_ - .132), (.292, .185), n); meio = gume * .56 + costas * .44; luz = costas - np.stack([g * 0, .024 * g], 1)
        tira(s, gume, meio, .001, .016, lado, CLARO); tira(s, meio, costas, .013, .018, lado, ESCURO); tira(s, costas[9:-9], luz[9:-9], .013, .013, lado, ACENTO)
        for x in (-1, 1): poe(s, [(x * .020, .045, .024), (x * .098, .232, .020), (x * .150, .225, .020), (x * .066, .030, .024)], lado, ESCURO)
    s.chapa([(CENTRO + .078 * np.cos(q), .078 * np.sin(q), .056) for q in np.linspace(0, 2 * np.pi, 6, endpoint=False)], ESCURO); s.chapa([(CENTRO + .085 * np.cos(q), .030 * np.sin(q), .064) for q in np.linspace(0, 2 * np.pi, 4, endpoint=False)], ACENTO)


MONTA = dict(D=D, E=E, F=F)
