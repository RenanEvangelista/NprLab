"""Ciclo 3: F (Cometa do ciclo 2, intocada) ao lado de G e H, a mesma personagem com corpo, rosto e roupa novos e dois machados."""
import bmesh
import numpy as np

import direcoes2 as d2
from corpo import norm, relaxa
from direcoes import dir_
from direcoes2 import VENTO, haste, lamina, machado_fenda, mechao, pano, poe
from pecas import *

BOCA, VINHO, PELE_ESCURA = 6, 7, 8                        # tons de detalhe do rosto: derivados da pele e do vermelho
DETALHE = {BOCA: 'cf5a50', VINHO: '7d1f24', PELE_ESCURA: 'eeb79c'}
PALETAS = {k: d2.PALETAS['F'] for k in 'FGH'}
NOMES = dict(F='Cometa, ciclo 2', G='Nova, machado cometa', H='Nova, machado fenda')


# ---------------------------------------------------------------- roupa
def traje(s, sel, off, mat, reg, paineis=(), cortes=(), relax=2, grossura=.005, aperta=.85):
    """Malha colada ao corpo com recortes de cor retos. Planos (ponto, normal para fora) valem para os dois lados, em |x|."""
    c = s.c; off = np.broadcast_to(off, len(c.V)); F = [f for f in c.faces if sel[f].all()]; ed = np.unique(np.sort([[f[i], f[(i + 1) % len(f)]] for f in F for i in range(len(f))], 1), axis=0); X = c.V + c.N * off[:, None]
    for _ in range(relax): X = relaxa(X, ed, 1., 1); d = ((X - c.V) * c.N).sum(1); X = X + c.N * np.maximum(off * aperta - d, 0)[:, None]
    u, inv = np.unique(np.concatenate(F), return_inverse=True); bm = bmesh.new(); vs = [bm.verts.new(x) for x in X[u]]
    for q in np.split(inv, np.cumsum([len(f) for f in F])[:-1]): bm.faces.new([vs[i] for i in q])
    corta = lambda pl, fora: [bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(l * q[0], q[1], q[2]), plane_no=(l * n[0], n[1], n[2]), clear_outer=fora) for q, n in pl for l in ((1, -1) if q[0] or n[0] else (1,))]
    corta(cortes, True); corta([pl for _, ps in paineis for pl in ps], False); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=.0012)
    bm.verts.index_update(); X = np.array([v.co[:] for v in bm.verts]); F = [[v.index for v in f.verts] for f in bm.faces]; ce = np.array([f.calc_center_median()[:] for f in bm.faces]) * [1, 1, 1]; ce[:, 0] = np.abs(ce[:, 0]); bm.free(); m = np.full(len(F), mat)
    for k, ps in paineis: m[np.all([(ce - np.array(q)) @ np.array(n) < 0 for q, n in ps], axis=0)] = k
    W = s.pesos(X, sel)
    for k in np.unique(m[m > 0]):                                # uma peca por cor: o modificador perde o indice de material
        f = [F[i] for i in np.nonzero(m == k)[0]]; u, inv = np.unique(np.concatenate(f), return_inverse=True); s.malha(s.p.pele(X[u], W[u]), np.split(inv, np.cumsum([len(q) for q in f])[:-1]), int(k), reg, mods=[('SOLIDIFY', dict(thickness=grossura, offset=-1))])


def aba(s, a0, a1, z0, barra, folga, abre, mat, osso, n=25, m=7, esp=.008, reg=ROUPA):
    """Placa que contorna o quadril de a0 a a1 graus e cai de z0 ate barra(t), com a ponta para fora."""
    X = []
    for v in np.linspace(0, 1, m):
        for t in np.linspace(0, 1, n):
            d = dir_(a0 + (a1 - a0) * t, 0); r = s.raio(d, np.array([0, .01, z0])); X.append(r + d * (folga + abre * v ** 1.3) + [0, 0, (barra(t) - z0) * v])
    F = [[k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i] for k in range(m - 1) for i in range(n - 1)]; s.veste(X, F, mat, reg, osso=osso, mods=[('SOLIDIFY', dict(thickness=esp, offset=1))])


dente = lambda t, p, z_ponta, z_base: z_base + (z_ponta - z_base) * np.interp(t, [0, p, 1], [0, 1, 0])


# ---------------------------------------------------------------- rosto
def chapa_olho(s, x0, z0):
    """Superficie de segundo grau ajustada a regiao do olho e empurrada para a frente ate cobrir a pele."""
    G = np.array([(x, z) for x in np.linspace(-.026, .028, 12) for z in np.linspace(-.014, .016, 9)]); y = np.array([s.bvh.ray_cast(Vector((x0 + x, -1, z0 + z)), Vector((0, 1, 0)))[0].y for x, z in G]); M = lambda q: np.stack([np.ones(len(q)), q[:, 0], q[:, 1], q[:, 0] ** 2, q[:, 0] * q[:, 1], q[:, 1] ** 2], 1); k = np.linalg.lstsq(M(G), y, rcond=None)[0]; folga = np.percentile(M(G) @ k - y, 92)
    return lambda x, z: M(np.stack([x - x0, z - z0], 1)) @ k - folga


def pinta(s, chao, x, zb, zt, alt, mat, linhas=5):
    n = len(x); zb, zt = np.broadcast_to(zb, n), np.broadcast_to(zt, n); X = np.concatenate([np.stack([x, chao(x, z) - alt, z], 1) for z in (zb + (zt - zb) * k for k in np.linspace(0, 1, linhas))])
    s.veste(X, [[a * n + i, a * n + i + 1, (a + 1) * n + i + 1, (a + 1) * n + i] for a in range(linhas - 1) for i in range(n - 1)], mat, TRACO, osso='head')


def rosto(s):
    """Olhos amendoados com cilio grosso, sobrancelha em angulo, sombra do nariz e dois labios. Tudo desenhado sobre a malha."""
    ex, _, ez = s.c.olhos['l']; t = np.linspace(-1, 1, 25); u = np.linspace(0, 1, 25); ab = np.clip(1 - np.abs(t) ** 2.3, 0, 1) ** .62
    for l in (1, -1):
        chao = chapa_olho(s, l * ex * 1.06, ez)           # todas as camadas do olho sobre a mesma superficie lisa
        x = ex * 1.06 + t * .0205; eixo = ez - .004 + .0030 * t; cima = eixo + .0108 * ab * (1 + .14 * t) - .0030 * np.clip(-t, 0, 1) * ab; baixo = eixo - .0082 * ab
        pinta(s, chao, l * x, baixo, cima, .0012, CLARO)
        r = np.linspace(-1, 1, 21); cx, cz, ra = ex * 1.04, ez - .0022, .0106; xi = cx + r * ra; h = np.sqrt(np.clip(1 - r * r, 0, 1)) * ra * 1.10; yb, yt = np.interp(xi, x, baixo), np.interp(xi, x, cima)
        corta = lambda b, c_: (np.clip(b, yb, yt), np.clip(c_, yb, yt))
        pinta(s, chao, l * xi, *corta(cz - h, cz + h), .0020, ESCURO); q = .80; pinta(s, chao, l * (cx + r * ra * q), *[np.clip(k, np.interp(cx + r * ra * q, x, baixo), np.interp(cx + r * ra * q, x, cima)) for k in (cz - h * q, cz - h * q + h * q * 1.25)], .0026, ACENTO)
        pinta(s, chao, l * (cx + r * ra * .42), *[np.clip(k, np.interp(cx + r * ra * .42, x, baixo), np.interp(cx + r * ra * .42, x, cima)) for k in (cz - h * .46, cz + h * .46)], .0032, ESCURO); pinta(s, chao, cx * l + .0042 + r * .0026, cz + .0036 - h * .24, cz + .0036 + h * .24, .0040, CLARO)
        xc = np.append(x, x[-1] + np.array([.0022, .0046, .0070])); zc = np.append(cima, cima[-1] + np.array([.0014, .0032, .0054])); g = np.append(.0014 + .0036 * u ** .8, [.0040, .0024, .0002]); pinta(s, chao, l * xc, zc - .0010, zc + g, .0034, ESCURO, linhas=3)     # cilio com ponta
        pinta(s, chao, l * x[9:], baixo[9:] - .0012 * u[9:], baixo[9:] + .0002, .0030, VINHO, linhas=3); pinta(s, chao, l * x[4:23], cima[4:23] + .0066, cima[4:23] + .0066 + .0010 * np.sin(np.pi * np.linspace(0, 1, 19)), .0016, PELE_ESCURA, linhas=3)
        xb = ex * 1.08 + np.linspace(-1, 1, 25) * .0235; zb = ez + .0158 + np.interp(u, [0, .62, 1], [.0, .0125, .0080]); g = np.interp(u, [0, .12, .62, 1], [.0014, .0027, .0019, .0002]); s.decalque(l * xb, zb - g, zb + g, .0024, VINHO, linhas=3, largo=.002)
    z = np.linspace(ez - .062, ez - .018, 60); y = np.array([s.bvh.ray_cast(Vector((0, -1, k)), Vector((0, 1, 0)))[0].y for k in z]); zn = z[y.argmin()]; t = np.linspace(-1, 1, 15); s.decalque(t * .0085, zn - .0065 - .0035 * (1 - t * t), zn - .0050 - .0015 * (1 - np.abs(t)), .0016, PELE_ESCURA, linhas=3)
    for l in (1, -1): s.decalque(l * (.0052 + np.linspace(-1, 1, 7) * .0020), np.full(7, zn - .0082), zn - .0082 + .0016 * np.sqrt(1 - np.linspace(-1, 1, 7) ** 2), .0024, VINHO, linhas=3, largo=.003)
    zm = s.zboca(); chao = chapa_olho(s, 0, zm); t = np.linspace(-1, 1, 25); a = np.abs(t); lin = zm + .0012 * a ** 2 - .0004 + .0012 * np.clip(t, 0, 1) ** 2; pinta(s, chao, t * .0205, lin, lin + np.interp(a, [0, .24, 1], [.0044, .0062, .0002]), .0020, BOCA); pinta(s, chao, t * .0185, lin - .0078 * np.clip(1 - a ** 2.4, 0, 1), lin, .0020, BOCA); pinta(s, chao, t * .0215, lin - .0007 - .0004 * (1 - a), lin + .0007, .0032, VINHO, linhas=3)
    s.decalque(t * .0080, zm - .0150 - .0012 * (1 - a), zm - .0135, .0012, PELE_ESCURA, linhas=3)


def cabelo(s):
    """O cabelo da Cometa: comprido, em mechas largas que fogem do golpe."""
    c = s.c; ez = c.olhos['l'][2]; s.couro(lambda az: np.interp(az, [0, 40, 62, 80, 100, 180], [ez + .062, ez + .052, ez + .020, ez + .0, ez - .02, ez - .050]), .012, MEDIO); rng = np.random.default_rng(5)
    for az, el, comp in [(a, e, l) for e, l, lista in ((66, .60, (30, 90, 150, 210, 270, 330)), (40, .70, (62, 95, 128, 160, 192, 225, 258, 290)), (12, .66, (88, 115, 142, 170, 198, 226, 252)), (-12, .52, (120, 150, 180, 210, 236))) for a in lista]:
        d = dir_(az, el); r = s.raio(d) + d * .002; q = comp * rng.uniform(.82, 1.10); v = norm(VENTO + d * .30 + [0, 0, np.interp(el, [-12, 66], [-.50, .02])] + rng.normal(0, .05, 3)); onda = .045 * np.sin(az * .05 + el)
        mechao(s, [r, r + d * .042 + v * .05, r + d * .056 + v * q * .42 + [0, 0, -.05 + onda], r + d * .045 + v * q * .75 + [0, 0, -.03 - onda], r + d * .03 + v * q + [0, 0, .050]], .052, .020, MEDIO, n=24, raiz=.8, meio=.38)
    for a0, alvo, comp, w in ((-34, -62, .20, .024), (-18, -40, .105, .024), (-2, -14, .070, .022), (14, 16, .062, .018), (28, 44, .11, .024), (42, 66, .25, .026)):
        d = dir_(a0, 60); r = s.raio(d) - d * .004; q = s.raio(dir_(alvo, 28)); o = norm(q - s.cranio); mechao(s, [r, r + d * .026 + (q - r) * .4, q + o * .018, q + o * .022 + [.010 + comp * .10, comp * .10, -comp * .5], q + o * .014 + [.02 + comp * .42, comp * .36, -comp * .92]], w, .008, MEDIO, n=16)


def heroina(s):
    c = s.c; V = c.V; z = V[:, 2]; J = c.cab; ez = c.olhos['l'][2]; cin = s.z_cintura; zo = J['upperarm_l'][2]; jo = J['calf_l'][2]; zq = J['thigh_l'][2] + .055
    s.corpo(c.em('head', 'neck') & (z > J['neck_01'][2] - .02), PELE, ROSTO); s.corpo(c.em('hand', 'index', 'middle', 'ring', 'pinky', 'thumb', *d2.BRACOS), PELE, CORPO); rosto(s); d2.risco(s, .038, .052, -.021, -.044, .0036)
    # macacao colado, marinho, com gola justa
    perna = c.em('pelvis', 'spine_01', 'thigh', 'calf') & (z < cin + .10)
    traje(s, perna, np.where(z < jo - .015, .0005, .006), ESCURO, CALCA, (), [((0, 0, zq + .008), (0, 0, 1)), ((0, 0, jo - .09), (0, 0, -1))], relax=2)
    tronco = c.em('spine', 'clavicle', 'neck', 'head', 'pelvis', 'upperarm', 'thigh') & (z > zq - .06) & (z < J['neck_01'][2] + .13); ax = J['upperarm_l'][0]; cava = ((ax - .022, 0, zo), (1, 0, .32))
    traje(s, tronco, .006, ESCURO, ROUPA, [(CLARO, [((.016, 0, zq), (1, 0, -.40)), ((.005, 0, zq), (-1, 0, .40)), ((0, 0, 0), (0, 1, 0))])], [((0, 0, zq - .012), (0, 0, -1)), ((0, 0, J['neck_01'][2] + .074), (0, -.35, 1)), cava], relax=4)
    # colete curto vermelho: decote em V sobre a gola do macacao, barra em bico com friso claro, bem acima da cintura
    zb, k = cin + .080, .42; traje(s, tronco, .016, MEDIO, ROUPA, [(CLARO, [((0, 0, zb + .020), (-k, 0, 1))]), (0, [((0, 0, cin + .215), (1, 0, -.62)), ((0, 0, 0), (0, 1, 0))])], [((0, 0, zb), (-k, 0, -1)), ((cava[0][0] + .003, 0, zo), cava[1]), ((0, 0, J['neck_01'][2] - .010), (0, 0, 1))], relax=9, grossura=.009, aperta=.75)
    # cinto baixo e placas curtas so nos lados
    bacia = c.em('spine', 'pelvis', 'thigh') & (z > zq - .16) & (z < zq + .14); traje(s, bacia, .013, CLARO, ROUPA, (), [((0, 0, zq - .020), (0, 0, -1)), ((0, 0, zq + .020), (0, 0, 1))], relax=2, grossura=.012)
    for l in (1, -1):
        o = 'thigh_' + 'lr'[l < 0]; aba(s, 74 * l, 146 * l, zq + .004, lambda t: dente(t, .50, zq - .215, zq - .075), .016, .050, CLARO, 'pelvis'); aba(s, 66 * l, 122 * l, zq + .008, lambda t: dente(t, .52, zq - .180, zq - .050), .028, .078, MEDIO, 'pelvis')
    s.veste(*casco(s.raio(dir_(0, 0), np.array([0, 0, zq])) + np.array([[0, -.022, .034], [.026, -.020, 0], [-.026, -.020, 0], [0, -.022, -.048], [0, -.034, -.002], [0, 0, 0]])), ACENTO, ROUPA, osso='pelvis', liso=False)
    # botas menores, com bico na frente do joelho e caneleira clara
    s.botas(jo - .030, .011, MEDIO, ESCURO, sola=.024, bico=.008)
    for l in 'lr':
        k = J['calf_' + l]; s.casca(c.em('calf_' + l, 'thigh_' + l), .021, CLARO, BOTA, [(tuple(k + [0, 0, .105]), (.85, 0, .36)), (tuple(k + [0, 0, .105]), (-.85, 0, .36)), (tuple(k + [0, 0, -.16]), (.85, 0, -.30)), (tuple(k + [0, 0, -.16]), (-.85, 0, -.30)), (tuple(k + [0, -.018, 0]), (0, 1, 0))], relax=3, grossura=.009)
        a, b = J['lowerarm_' + l], J['hand_' + l]; e = norm(b - a); lado = norm(np.cross(e, [0, 1, 0])); lado = lado * np.sign(lado[2]); s.casca(c.em('lowerarm_' + l, 'hand_' + l), .008, MEDIO, ROUPA, [(tuple(a + (b - a) * .30), tuple(-e + lado * .55)), (tuple(a + (b - a) * 1.0), tuple(e))], relax=2)
        s.casca(c.em('lowerarm_' + l, 'hand_' + l), .012, CLARO, ROUPA, [(tuple(a + (b - a) * .80), tuple(-e)), (tuple(a + (b - a) * .90), tuple(e))], relax=2)
    # manto de dentes: curto na frente, deixa o ombro a mostra e cai em pontas nas costas
    n, m = 97, 9; den = np.abs((np.arange(n) % 12) / 6 - 1); X = []; zg = J['neck_01'][2]
    for v in np.linspace(0, 1, m):
        for a, q in zip(np.linspace(-152, 152, n), den):
            f = np.clip((abs(a) - 80) / 70, 0, 1); d = dir_(180 - a, 0); lar = np.sin(min(v * 1.2, 1.) * np.pi / 2); queda = v * (.105 - .035 * f + (.125 - .055 * f) * (1 - q) * v)
            X.append(np.array([0, J['neck_01'][1] + .010 - .012 * f, zg + .016 - .022 * f]) + d * [.070 + .064 * lar, .072 + .040 * lar + .012 * v, 0] - [0, 0, queda])
    s.veste(X, [[k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i] for k in range(m - 1) for i in range(n - 1)], CLARO, GOLA, osso='spine_03', mods=[('SOLIDIFY', dict(thickness=.008, offset=1))])
    pano(s, curva([[.075, .085, zq], [.105, .150, zq - .09], [.15, .20, zq - .23], [.22, .27, zq - .37], [.34, .37, zq - .47]], 22), .064, MEDIO, mat_ponta=CLARO)
    cabelo(s)


def machado_cometa(s):
    """Cada lamina e uma foice cheia presa por um pescoco so; chifre de baixo longo, risco aceso do nucleo a ponta. Sem raios nem circulo."""
    haste(s, MEDIO, CLARO, .305)
    for lado, k in ((1, 1.), (-1, .97)):
        lamina(s, lado, (-.385, .150 * k), (-.040, .350 * k), (.235, .290 * k), (-.080, .080), ((-.105, .165), (.105, .190)), .066, ESCURO, CLARO)
        P = curva([(-.012, .070), (.010, .170), (-.070, .238), (-.190, .238), (-.300, .188)], 26); T = norm(np.gradient(P, axis=0)); w = np.interp(np.linspace(0, 1, 26), [0, .25, 1], [.013, .015, .001])[:, None]; N = np.stack([-T[:, 1], T[:, 0]], 1); L = np.concatenate([P + N * w, (P - N * w)[::-1]]); poe(s, [(a, b, .026) for a, b in L], lado, ACENTO)
    s.chapa([(CENTRO + .082 * np.cos(q), .066 * np.sin(q), .056) for q in np.linspace(0, 2 * np.pi, 6, endpoint=False)], ESCURO); s.chapa([(CENTRO + .085 * np.cos(q), .032 * np.sin(q), .064) for q in np.linspace(0, 2 * np.pi, 4, endpoint=False)], ACENTO)


CENTRO = d2.CENTRO


def G(s): heroina(s); machado_cometa(s)


def H(s): heroina(s); machado_fenda(s, MEDIO, CLARO)


MONTA = dict(F=d2.F, G=G, H=H)
