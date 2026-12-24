"""Corpo base feminino CC0 (MakeHuman hm08), pose de guarda por cinematica inversa e skinning. So numpy: roda no Blender puro."""
import gzip, json, os, sys
import numpy as np

CICLO = int(sys.argv[-1]) if sys.argv[-1] in ('1', '2') else 3      # blender ... conceitos.py -- 1 refaz A, B e C; -- 2, D, E e F; sem argumento, F, G e H
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'mesh_src')
MACRO = os.path.join(SRC, 'data', 'targets', 'macrodetails')
ALTURA = 1.72                                             # metros, descalca, sem cabelo: igual para A, B e C
MUSCULO = {1: .25, 2: .35, 3: .35}[CICLO]
TARGETS = (('universal-female-young-averagemuscle-averageweight', 1 - MUSCULO), ('universal-female-young-maxmuscle-averageweight', MUSCULO),
           ('proportions/female-young-averagemuscle-averageweight-idealproportions', .8),
           ('caucasian-female-young', .34), ('asian-female-young', .33), ('african-female-young', .33))
CABECA = .045
ALVOS = os.path.dirname(MACRO)
NOVO = {                                                  # corpo e rosto do ciclo 3; '?' vira l e r. Todos CC0, do MPFB (Docs/LICENSES.md)
    'macrodetails/universal-female-young-maxmuscle-averageweight': .85, 'macrodetails/universal-female-young-averagemuscle-averageweight': .15, 'macrodetails/proportions/female-young-averagemuscle-averageweight-idealproportions': .90, 'macrodetails/caucasian-female-young': .34,
    'macrodetails/asian-female-young': .33, 'macrodetails/african-female-young': .33, 'torso/measure-shoulder-dist-decr': .75, 'torso/torso-vshape-decr': .25,
    'torso/measure-waist-circ-incr': .30, 'torso/measure-waisttohip-dist-incr': .25, 'stomach/stomach-tone-incr': .80, 'pelvis/pelvis-tone-incr': .50,
    'hip/hip-waist-up': .40, 'hip/hip-scale-horiz-incr': .15, 'buttocks/buttocks-volume-decr': .25, 'legs/measure-upperleg-height-incr': .35,
    'legs/measure-lowerleg-height-incr': .35, 'legs/?-lowerleg-muscle-incr': .15, 'arms/?-lowerarm-fat-decr': .30, 'arms/measure-upperarm-circ-decr': .15,
    'neck/measure-neck-circ-decr': .50, 'neck/neck-scale-horiz-decr': .30, 'hands/?-hand-scale-decr': .45, 'hands/?-hand-fingers-diameter-decr': .40,
    'feet/?-foot-scale-decr': .45, 'feet/?-foot-scale-horiz-decr': .20, 'head/head-fat-decr': .40, 'chin/chin-width-decr': .50,
    'chin/chin-triangle': .30, 'chin/chin-bones-decr': .40, 'chin/chin-jaw-drop-decr': .30,
}
DEDOS = ('index', 'middle', 'ring', 'pinky')


def norm(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def gira(eixo, graus):
    a = norm(eixo); t = np.radians(graus)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K


def entre(a, b):
    a, b = norm(a), norm(b); v = np.cross(a, b); c = a @ b
    if c < -.9999:
        return gira(np.cross(a, [1, .1, 0]), 180)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)


def tris(faces):
    return np.array([[f[0], f[i], f[i + 1]] for f in faces for i in range(1, len(f) - 1)])


def normais(co, t):
    P = co[t]; fn = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); n = np.zeros_like(co)
    for k in range(3):
        np.add.at(n, t[:, k], fn)
    return norm(n)


def arestas(faces):
    return np.unique(np.sort([[f[i], f[(i + 1) % len(f)]] for f in faces for i in range(len(f))], 1), axis=0)


def relaxa(co, ed, peso, n):
    """Suaviza (laplaciano) so onde peso > 0."""
    peso = np.broadcast_to(peso, len(co))[:, None]; cnt = np.zeros(len(co))
    np.add.at(cnt, ed[:, 0], 1); np.add.at(cnt, ed[:, 1], 1)
    for _ in range(n):
        s = np.zeros_like(co); np.add.at(s, ed[:, 0], co[ed[:, 1]]); np.add.at(s, ed[:, 1], co[ed[:, 0]])
        co = np.where(cnt[:, None] > 0, co + .5 * peso * (s / np.maximum(cnt, 1)[:, None] - co), co)
    return co


class Corpo:
    """Malha em repouso (z para cima, olhando para -Y, metros), ossos e pesos."""

    def __init__(self, mascara=True, novo=False):
        V, G, g = [], {}, None
        with open(os.path.join(SRC, 'base.obj')) as f:
            for l in f:
                if l.startswith('v '): V.append([float(x) for x in l.split()[1:4]])
                elif l.startswith('g '): g = l.split()[1]
                elif l.startswith('f '): G.setdefault(g, []).append([int(x.split('/')[0]) - 1 for x in l.split()[1:]])
        V = np.array(V)
        lista = [(os.path.join(ALVOS, k.replace('?', l)), w) for k, w in NOVO.items() for l in ('lr' if '?' in k else 'l')] if novo else [(os.path.join(MACRO, k), w) for k, w in TARGETS]
        for nome, w in lista:
            with gzip.open(nome + '.target.gz', 'rt') as f:
                for l in f:
                    if l[0] not in '#\n':
                        i, x, y, z = l.split(); V[int(i)] += w * np.array([float(x), float(y), float(z)])
        V = np.stack([V[:, 0], -V[:, 2], V[:, 1]], 1)
        if mascara:                                       # proporcao de personagem: cabeca 9% maior e queixo mais fino
            j = lambda n: V[np.unique(np.concatenate(G[n]))].mean(0); pe, ol = j('joint-neck'), j('joint-l-eye'); r = np.clip((V[:, 2] - pe[2]) / (ol[2] - pe[2]) * 1.6, 0, 1)[:, None]
            g = CABECA if novo else .09; V = V + (V - pe) * g * r; ol = pe + (ol - pe) * (1 + g); V[:, 0] *= 1 - (.0 if novo else .09) * r[:, 0] * np.clip((ol[2] - V[:, 2]) / (ol[2] - pe[2]) * 2, 0, 1)
        corpo = np.unique(np.concatenate(G['body'])); lo, hi = V[corpo, 2].min(), V[corpo, 2].max()
        V = (V - [0, 0, lo]) * ALTURA / (hi - lo)
        self.G, gi = G, {k: np.unique(np.concatenate(f)) for k, f in G.items()}
        rig = json.load(open(os.path.join(SRC, 'data/rigs/standard/rig.game_engine.json')))
        pesos = json.load(open(os.path.join(SRC, 'data/rigs/standard/weights.game_engine.json')))['weights']

        def junta(d):
            if d['strategy'] == 'CUBE': return V[gi[d['cube_name']]].mean(0)
            if d['strategy'] == 'VERTEX': return V[d['vertex_index']]
            if d['strategy'] == 'MEAN': return V[d['vertex_indices']].mean(0)
            return np.array(d['default_position'])
        self.ossos = list(rig); self.pai = {b: rig[b]['parent'] for b in rig}
        self.cab = {b: junta(rig[b]['head']) for b in rig}; self.pta = {b: junta(rig[b]['tail']) for b in rig}
        M = np.zeros((len(V), len(self.ossos)))
        for b, l in pesos.items():
            if l:
                l = np.array(l); M[l[:, 0].astype(int), self.ossos.index(b)] = l[:, 1]
        self.W = M / np.maximum(M.sum(1, keepdims=True), 1e-6); self.dom = np.array(self.ossos)[M.argmax(1)]
        self.faces = G['body']; self.tri = tris(self.faces); self.ed = arestas(self.faces); self.usados = corpo
        self.olhos = {s: V[gi['joint-%s-eye' % s]].mean(0) for s in 'lr'}
        if mascara:                                       # palpebras viram superficie lisa: o olho e desenhado por cima
            w = np.zeros(len(V))
            for s in 'lr':
                d = np.linalg.norm((V - self.olhos[s]) * [1, .8, 1.25], axis=1); w = np.maximum(w, np.clip((.040 - d) / .012, 0, 1))
            V = relaxa(V, self.ed, w * self.em('head'), 140)
            boca = self.em('head', 'neck') * np.clip((.055 - np.abs(V[:, 0])) / .02, 0, 1) * np.clip((self.olhos['l'][2] - .02 - V[:, 2]) / .02, 0, 1)
            V = relaxa(V, self.ed, boca * .5, 5)
        peito = self.em('spine', 'clavicle') & np.isin(np.arange(len(V)), corpo) & (V[:, 2] > 1.1) & (V[:, 2] < 1.32); w = np.zeros(len(V))      # busto liso, como sob roupa
        for lado in (1, -1):
            q = np.nonzero(peito & (V[:, 0] * lado > .04))[0]; d = np.linalg.norm(V - V[q[V[q, 1].argmin()]], axis=1); w = np.maximum(w, np.clip(((.028 if novo else .050) - d) / (.014 if novo else .032), 0, 1))
        V = relaxa(V, self.ed, w * peito, 260)
        self.V = V; self.N = normais(V, self.tri)

    def em(self, *prefixos):
        return np.array([any(str(d).startswith(p) for p in prefixos) for d in self.dom])

    def rigido(self, osso, n):
        w = np.zeros((n, len(self.ossos))); w[:, self.ossos.index(osso)] = 1
        return w

    def pesos_proximos(self, X, sel=None):
        idx = self.usados if sel is None else np.nonzero(sel)[0]
        return np.concatenate([self.W[idx[((x[:, None] - self.V[idx][None]) ** 2).sum(-1).argmin(1)]] for x in np.array_split(X, max(1, len(X) // 400))])


def fatia(P, t, z):
    """Pontos onde o plano horizontal z corta os triangulos t."""
    a = P[t[:, [0, 1, 2]]].reshape(-1, 3); b = P[t[:, [1, 2, 0]]].reshape(-1, 3); m = (a[:, 2] > z) != (b[:, 2] > z); a, b = a[m], b[m]; return a + (b - a) * ((z - a[:, 2]) / (b[:, 2] - a[:, 2]))[:, None]


def medidas(c):
    """Criterios 16 e 17, em metros, no corpo sem roupa, de frente, com os bracos descidos."""
    p = descanso(c); P = p.pele(c.V, c.W); tr = c.em('spine', 'pelvis', 'clavicle', 'neck', 'thigh'); so = c.tri[tr[c.tri].all(1)]; om = c.tri[(tr | c.em('upperarm'))[c.tri].all(1)]; lar = lambda t, zs: np.array([np.ptp(fatia(P, t, z)[:, 0]) for z in zs])
    zo = p.ponto('upperarm_l', c.cab['upperarm_l'])[2]; zq = c.cab['thigh_l'][2]; zc = np.arange(zq + .08, zo - .22, .004); lc = lar(so, zc); q = c.em('head') & (np.abs(c.V[:, 0]) < .015) & np.isin(np.arange(len(c.V)), c.usados) & (c.V[:, 1] < c.olhos['l'][1] + .012); queixo = c.V[q, 2].min(); topo = c.V[c.usados, 2].max()
    return dict(ombros=lar(om, np.arange(zo - .07, zo + .04, .004)).max(), cintura=lc.min(), z_cintura=zc[lc.argmin()], quadril=lar(so, np.arange(zq - .12, zq + .06, .004)).max(), cabecas=topo / (topo - queixo), queixo=queixo, perna=c.cab['thigh_l'][2] / topo)


def descanso(c):
    """Em pe, bracos descidos ao lado do corpo: pose das medidas e da imagem do corpo."""
    p = Pose(c, [0, 0, 0], dict(clavicle_l=gira([0, 1, 0], 3), clavicle_r=gira([0, 1, 0], -3)))
    for s, x in (('l', 1), ('r', -1)): _mira(p, 'upperarm_' + s, 'lowerarm_' + s, [.20 * x, .02, -1]); _mira(p, 'lowerarm_' + s, 'hand_' + s, [.16 * x, -.12, -1]); _mira(p, 'thigh_' + s, 'calf_' + s, [.02 * x, -.03, -1]); _mira(p, 'calf_' + s, 'foot_' + s, [.02 * x, .06, -1]); p.fixo['foot_' + s] = np.eye(3); p.resolve()
    return p


def dobra(a, alvo, l1, l2, polo):
    """Junta intermediaria de dois ossos."""
    d = alvo - a; D = min(np.linalg.norm(d), (l1 + l2) * .995); u = norm(d); x = (D * D + l1 * l1 - l2 * l2) / (2 * D)
    p = np.asarray(polo, float); p = norm(p - (p @ u) * u)
    return a + u * x + p * np.sqrt(max(l1 * l1 - x * x, 0))


class Pose:
    """giro[osso]: rotacao no mundo somada a do pai. fixo[osso]: rotacao absoluta. mira[osso]: direcao no mundo."""

    def __init__(self, c, quadril, giro, mira=None, fixo=None):
        self.c, self.quadril, self.giro, self.mira, self.fixo = c, np.array(quadril, float), giro, mira or {}, fixo or {}; self.resolve()

    def resolve(self):
        c = self.c; R, T = {}, {}

        def visita(b):
            if b in R: return
            p = c.pai[b]
            if p: visita(p); Rp = R[p]; o = T[p] @ np.append(c.cab[b], 1)
            else: Rp = np.eye(3); o = c.cab[b] + self.quadril
            Rb = self.giro.get(b, np.eye(3)) @ Rp
            if b in self.mira: Rb = entre(Rb @ (c.pta[b] - c.cab[b]), self.mira[b]) @ Rb
            if b in self.fixo: Rb = self.fixo[b]
            R[b] = Rb; T[b] = np.c_[Rb, o - Rb @ c.cab[b]]
        for b in c.ossos: visita(b)
        self.R, self.T = R, T; self.M = np.stack([T[b] for b in c.ossos])

    def ponto(self, osso, p):
        return self.T[osso] @ np.append(p, 1)

    def pele(self, X, W):
        return np.einsum('vij,vj->vi', np.einsum('vb,bij->vij', W, self.M), np.c_[X, np.ones(len(X))])


# ---------------------------------------------------------------- pose unica: "guarda"
# Eixo do cabo (do punho para a cabeca do machado) e pontos de pega, em metros, no mundo.
EIXO = norm([-.57, -.09, .82]); PEGA_E = np.array([.13, -.345, .985]); PEGA_D = PEGA_E + EIXO * .46
if CICLO >= 2:                                            # a cabeca do machado fica de frente para as duas cameras (az 25 e 205)
    _d = np.array([np.cos(np.radians(25)), np.sin(np.radians(25)), 0]); EIXO = -_d * np.sin(np.radians(44)) + np.array([0, 0, np.cos(np.radians(44))])
    PEGA_E = np.array([.15, -.330, .930]); PEGA_D = PEGA_E + EIXO * .44
COMPRIMENTO = 1.48; SOBRA = .24                            # cabo inteiro e quanto passa da mao de baixo
PUNHO = PEGA_E - EIXO * SOBRA
FACE = norm(np.cross(EIXO, [0, 1, 0])); FACE = FACE if FACE[0] < 0 else -FACE      # lado do fio: para fora do corpo
GROSSO = norm(np.cross(EIXO, FACE))
if CICLO >= 2: GROSSO = np.array([np.sin(np.radians(25)), -np.cos(np.radians(25)), 0]); FACE = np.cross(EIXO, GROSSO); FACE = FACE if FACE[0] < 0 else -FACE


def guarda(c, sola=.03, novo=False):
    z = [0, 0, 1]; x = [1, 0, 0]; y = [0, 1, 0]
    giro = dict(pelvis=gira(z, -20) @ gira(x, 3), spine_01=gira(x, 5) @ gira(z, 2), spine_02=gira(x, 5) @ gira(z, 3), spine_03=gira(x, 3) @ gira(z, 4),
                clavicle_l=gira(z, -8), clavicle_r=gira(z, 6) @ gira(y, 3), neck_01=gira(x, 2) @ gira(z, 8), head=gira(x, -10) @ gira(z, 16) @ gira(y, -3))
    quadril, pes = [-.045, .055, -.055 + sola], (('l', [.165, -.235, .0], [.25, -1, 0], [.22, -1, -.42]), ('r', [-.215, .245, .0], [-.75, -1, 0], [-.72, -.70, -.42]))
    if CICLO >= 2:                                        # base mais aberta e baixa, tronco inclinado para o alvo, queixo recolhido
        quadril, pes = [-.030, .050, -.092 + sola], (('l', [.245, -.250, .0], [.35, -1, 0], [.35, -1, -.42]), ('r', [-.285, .270, .0], [-.80, -.9, 0], [-.80, -.60, -.42]))
        giro.update(spine_01=gira(x, 8) @ gira(z, 3), spine_02=gira(x, 7) @ gira(z, 4), head=gira(x, -13) @ gira(z, 18) @ gira(y, -5))
    if novo:                                              # ciclo 3: peso na perna de tras, quadril sobe de um lado e o ombro desce do mesmo lado
        quadril, pes = [-.075, .070, -.085 + sola], (('l', [.225, -.330, .0], [.30, -1, 0], [.30, -1, -.42]), ('r', [-.215, .200, .0], [-.70, -1, 0], [-.70, -.70, -.42]))
        giro = dict(pelvis=gira(z, -30) @ gira(y, 11) @ gira(x, 8), spine_01=gira(y, -6) @ gira(x, 5) @ gira(z, 9), spine_02=gira(y, -8) @ gira(x, 5) @ gira(z, 10), spine_03=gira(y, -6) @ gira(x, 3) @ gira(z, 8), clavicle_l=gira(z, -6), clavicle_r=gira(z, 6) @ gira(y, 3), neck_01=gira(x, 2) @ gira(y, 2) @ gira(z, 6), head=gira(x, -8) @ gira(z, 14) @ gira(y, 2))
    p = Pose(c, quadril, giro)
    L = lambda b: np.linalg.norm(c.pta[b] - c.cab[b])
    for s, alvo, polo, pe in pes:
        q = p.ponto('thigh_' + s, c.cab['thigh_' + s]); a = np.array(alvo) + [0, 0, c.cab['foot_' + s][2] + sola]
        k = dobra(q, a, np.linalg.norm(c.cab['calf_' + s] - c.cab['thigh_' + s]), np.linalg.norm(c.cab['foot_' + s] - c.cab['calf_' + s]), polo)
        _mira(p, 'thigh_' + s, 'calf_' + s, k - q); _mira(p, 'calf_' + s, 'foot_' + s, a - k)
        d0 = norm((c.cab['ball_' + s] - c.cab['foot_' + s]) * [1, 1, 0]); d1 = norm(np.array(pe) * [1, 1, 0])
        p.fixo['foot_' + s] = gira(z, np.degrees(np.arctan2(np.cross(d0, d1)[2], d0 @ d1)))   # pe chapado no chao
    p.resolve()
    for s, pega, polo in (('r', PEGA_D, [-1, .15, -.75]), ('l', PEGA_E, [.9, .5, -.75])):
        _mao(c, p, s, pega, polo)
    return p


def _mira(p, osso, filho, direcao):
    """Aponta a linha osso->filho (e nao a cauda do osso) para a direcao pedida."""
    p.mira.pop(osso, None); p.resolve(); v = p.R[osso] @ (p.c.cab[filho] - p.c.cab[osso]); p.fixo[osso] = entre(v, direcao) @ p.R[osso]; p.resolve()


def _mao(c, p, s, pega, polo, raio=.017):
    J = c.cab; h0 = norm(J['middle_01_' + s] - J['hand_' + s]); k0 = J['index_01_' + s] - J['pinky_01_' + s]; k0 = norm(k0 - (k0 @ h0) * h0)
    q = c.pta['middle_03_' + s] - J['middle_01_' + s]; p0 = norm(np.cross(h0, k0)); sinal = 1 if p0 @ q > 0 else -1; p0 = p0 * sinal
    palma = np.linalg.norm(J['middle_01_' + s] - J['hand_' + s]); ombro = p.ponto('upperarm_' + s, J['upperarm_' + s])
    l1, l2 = np.linalg.norm(J['lowerarm_' + s] - J['upperarm_' + s]), np.linalg.norm(J['hand_' + s] - J['lowerarm_' + s]); punho = pega.copy()
    for _ in range(12):                                   # a direcao da mao depende do cotovelo e vice-versa
        cot = dobra(ombro, punho, l1, l2, polo); h = pega - cot; h = norm(h - (h @ EIXO) * EIXO); n = sinal * np.cross(h, EIXO)
        h2 = norm(h - n * .45); n2 = sinal * np.cross(h2, EIXO); punho = pega - h2 * palma * .86 - n2 * (raio + .016)
    _mira(p, 'upperarm_' + s, 'lowerarm_' + s, cot - ombro); _mira(p, 'lowerarm_' + s, 'hand_' + s, punho - cot)
    Rm = np.stack([h2, EIXO, n2], 1) @ np.stack([h0, k0, p0], 1).T
    rel = Rm @ p.R['lowerarm_' + s].T; eixo = norm(punho - cot)                      # metade da torcao vai para o antebraco
    ang = 2 * np.degrees(np.arctan2(np.array([rel[2, 1] - rel[1, 2], rel[0, 2] - rel[2, 0], rel[1, 0] - rel[0, 1]]) @ eixo / 2, 1 + np.trace(rel))) if np.trace(rel) > -.99 else 0
    p.fixo['lowerarm_' + s] = gira(eixo, ang * .6) @ p.R['lowerarm_' + s]; p.fixo['hand_' + s] = Rm
    fecha = np.cross(h2, n2)
    for d in DEDOS:
        for i, a in ((1, 58), (2, 78), (3, 48)):
            p.giro['%s_0%d_%s' % (d, i, s)] = gira(fecha, a)
    p.resolve()
    t0 = p.ponto('thumb_01_' + s, J['thumb_01_' + s])     # polegar passa por cima do cabo
    alvo = pega + EIXO * .035 + n2 * .030 + h2 * .004
    _mira(p, 'thumb_01_' + s, 'thumb_02_' + s, norm(alvo - t0) + n2 * .35); p.resolve()
    a = p.ponto('thumb_02_' + s, J['thumb_02_' + s]); _mira(p, 'thumb_02_' + s, 'thumb_03_' + s, pega + EIXO * .034 + n2 * .034 + h2 * .022 - a)
    p.giro['thumb_03_' + s] = gira(fecha, 35); p.resolve()
