"""Seis poses de golpe, com braco e perna por IK, dedos fechados no cabo, casaco e cabelo que cedem ao corpo.
Usado por etapa2_imagens.py e conferir.py. Nada aqui altera o modelo.
"""
from comum import *
from etapa2_rig import pegada, R_
from mathutils.bvhtree import BVHTree
VEC = lambda *a: Vector(a)
DEDOS = ('Index', 'Middle', 'Ring', 'Pinky')


class Boneca:
    def __init__(s):
        s.arm = bpy.data.objects['heroina_rig']; s.ob = bpy.data.objects['heroina']; s.ax = bpy.data.objects['machado']
        s.V, s.F, s.W, s.nm = ler(s.ob); s.nm = [g.name for g in s.ob.vertex_groups]; s.R = np.array([a.value for a in s.ob.data.attributes['rotulo'].data])
        s.B0 = {b.name: b.matrix_local.copy() for b in s.arm.data.bones}; s.viz = vizinhos(len(s.V), s.F)
        s.peg = {l: pegada(s.arm, l) for l in ('Left', 'Right')}; s.curva = {l: s._dedos(l) for l in ('Left', 'Right')}

    # ---- basico
    def pb(s, n): return s.arm.pose.bones[n if n in s.arm.pose.bones else MIX + n]
    def rep(s, n): return s.B0[n if n in s.B0 else MIX + n]
    def zera(s):
        for b in s.arm.pose.bones: b.matrix_basis = Matrix()
        s.up()
    def up(s): bpy.context.view_layer.update()
    def gira(s, n, eixo, g):
        b = s.pb(n); M = b.matrix.copy(); h = M.translation.copy()
        b.matrix = Matrix.Translation(h) @ Matrix.Rotation(math.radians(g), 4, eixo) @ Matrix.Translation(-h) @ M; s.up()
    def orienta(s, n, Q):
        """Poe no osso a rotacao de mundo Q aplicada ao repouso, sem tirar a junta do lugar."""
        b = s.pb(n); b.matrix = Matrix.Translation(b.matrix.translation) @ (Q @ s.rep(n).to_3x3()).to_4x4(); s.up()
    def pele(s):
        M = np.array([np.array(s.arm.pose.bones[n].matrix @ s.B0[n].inverted()) for n in s.nm]); H = np.c_[s.V, np.ones(len(s.V))]
        return np.einsum('vb,bij,vj->vi', s.W, M, H)[:, :3]

    # ---- dedos
    def _dedos(s, l):
        o, e, n = s.peg[l]; raio = .0272; out = {}; rng = np.random.default_rng(3)
        for d in DEDOS + ('Thumb',):
            J = [s.rep(f'{l}Hand{d}{i}').translation.copy() for i in (1, 2, 3, 4)]; ossos = [f'{l}Hand{d}{i}' for i in (1, 2, 3)]
            fora = (J[0] - o) - (J[0] - o).dot(e) * e
            ao = (s.rep(l + 'HandMiddle1').translation - s.rep(l + 'Hand').translation).normalized(); giro = e.cross(ao); sinal = 1 if giro.dot(n) > 0 else -1
            grosso = .0085 if d != 'Thumb' else .0105
            def pos(a):
                Q = Matrix.Identity(3); P = [J[0]]; Qs = []
                for i in range(3):
                    eixo = e * sinal
                    if d == 'Thumb' and i == 0: Q = Matrix.Rotation(a[3], 3, n) @ Matrix.Rotation(a[4], 3, ao) @ Matrix.Rotation(a[0], 3, eixo)
                    else: Q = Matrix.Rotation(a[i], 3, eixo) @ Q
                    Qs.append(Q.copy()); P.append(P[-1] + Q @ (J[i + 1] - J[i]))
                return P, Qs
            def custo(a):
                P, _ = pos(a); c = 0
                for i in range(3):
                    for t in (.5, 1.):
                        q = P[i].lerp(P[i + 1], t) - o; dist = (q - q.dot(e) * e).length; x = dist - raio - grosso; c += (x * (3 if x < 0 else 1)) ** 2 * 1e4
                c += .004 * sum(x * x for x in a)
                if d == 'Thumb':                                  # polegar fecha pelo outro lado e pousa de frente para os dedos
                    rr = raio + grosso
                    for q, a0, dz, peso in ((P[2], -15, .024, 1.), (P[3], 50, .012, 2.)):
                        a0 = math.radians(a0); c += ((q - o) - (-ao * math.cos(a0) * rr + n * math.sin(a0) * rr + e * dz)).length_squared * 1.5e4 * peso
                return c
            m = 5 if d == 'Thumb' else 3; lo = np.radians([-100, -45, -45, -80, -80][:m]) if m == 5 else np.radians([-5, 0, 0]); hi = np.radians([100, 45, 45, 80, 80][:m]) if m == 5 else np.radians([95, 105, 80])
            f = 1e9
            for tenta in range(4):                                # quatro partidas, fica a melhor
                y0 = np.radians([25, 25, 25]) if m == 3 else rng.uniform(lo, hi) * (.5 if tenta else 0); f0 = custo(y0); sig = .5 if m == 5 else .25
                for k in range(500):
                    y = np.clip(y0 + rng.normal(0, sig, m), lo, hi); g = custo(y)
                    if g < f0: y0, f0 = y, g
                    if k % 90 == 89: sig *= .55
                if f0 < f: x, f = y0, f0
            out.update(zip(ossos, pos(x)[1]))
            if os.environ.get('REFINO_VER'): print('DEDO', l, d, 'custo', round(f, 3), np.degrees(x).round().tolist(), 'dist mm', [round(((q - o) - (q - o).dot(e) * e).length * 1000 - raio * 1000) for q in pos(x)[0]])
        return out

    def fecha(s, l, Q):
        for n, q in s.curva[l].items(): s.orienta(n, Q @ q)

    # ---- IK
    def ik2(s, a, b, c, alvo, polo):
        """Leva a ponta de b (junta c) ao alvo; o cotovelo ou joelho aponta para o polo. Devolve as rotacoes."""
        A0, B0, C0 = (s.rep(n).translation for n in (a, b, c)); A = s.pb(a).matrix.translation.copy(); la, lb = (B0 - A0).length, (C0 - B0).length
        v = alvo - A; D = min(v.length, (la + lb) * .995); v.normalize(); x = (la * la - lb * lb + D * D) / (2 * D); h = math.sqrt(max(la * la - x * x, 1e-9))
        p = polo - polo.dot(v) * v; p.normalize(); Bp = A + v * x + p * h; Cp = A + v * D
        Q = []
        polo0 = (B0 - A0.lerp(C0, .5)); eixo0 = (C0 - A0).normalized(); polo0 = polo0 - polo0.dot(eixo0) * eixo0
        if polo0.length < .004 or a.endswith('UpLeg'): polo0 = VEC(0, -1, 0) if a.endswith('UpLeg') else VEC(0, 1, 0)
        for (P0, Q0), (P1, Q1) in (((A0, B0), (A, Bp)), ((B0, C0), (Bp, Cp))):
            def tri(d, up):
                d = d.normalized(); z = (up - up.dot(d) * d).normalized(); return Matrix((d, z, d.cross(z))).transposed()
            Q.append(tri(Q1 - P1, p) @ tri(Q0 - P0, polo0).inverted())
        return Q, Bp, Cp

    def braco(s, l, C, u, punho_livre=True):
        """Acha a melhor volta da mao em torno do cabo e o melhor lugar do cotovelo."""
        o, e, n = s.peg[l]; lado = 1 if l == 'Left' else -1; W0 = s.rep(l + 'Hand').translation; peito = s.pb('Spine2').matrix @ s.rep('Spine2').inverted(); Rp = peito.to_3x3()
        f0 = (W0 - s.rep(l + 'ForeArm').translation).normalized(); ombro = s.pb(l + 'Arm').matrix.translation; melhor = (1e9,)
        base = Matrix((e, n, e.cross(n))).transposed(); centro = [s.pb(x).matrix.translation for x in ('Hips', 'Spine1', 'Spine2', 'Head')]
        aux = u.orthogonal().normalized(); la = (s.rep(l + 'ForeArm').translation - s.rep(l + 'Arm').translation).length; lb = (W0 - s.rep(l + 'ForeArm').translation).length
        for k in range(36):
            n1 = Matrix.Rotation(k * math.pi / 18, 3, u) @ aux; Q = Matrix((u, n1, u.cross(n1))).transposed() @ base.inverted(); punho = C + Q @ (W0 - o); r = (punho - ombro).length; est = max(0, r / (la + lb) - .985)
            for w in range(-6, 7):
                polo = Rp @ (Matrix.Rotation(math.radians(w * 20) * lado, 3, 'Y') @ VEC(lado * .5, .35, -1))
                (Qa, Qb), E, Wp = s.ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', punho, polo); f = (Wp - E).normalized(); m = Q @ f0
                dobra = f.angle(m, 0); T = (Q @ Qb.inverted()).to_quaternion(); tor = 2 * math.atan2(Vector((T.x, T.y, T.z)).dot(f), T.w); tor = (tor + math.pi) % (2 * math.pi) - math.pi
                dentro = 0
                for x in (E, E.lerp(Wp, .5), Wp):
                    for ci in range(3):
                        q, t = mathutils_seg(x, centro[ci], centro[ci + 1]); dentro += max(0, (.17 if ci < 2 else .13) - (x - q).length)
                qa = (Rp.inverted() @ Qa).to_quaternion(); ta = 2 * math.atan2(Vector((qa.x, qa.y, qa.z)).dot((s.rep(l + 'ForeArm').translation - s.rep(l + 'Arm').translation).normalized()), qa.w); ta = (ta + math.pi) % (2 * math.pi) - math.pi
                c = est * 60 + (dobra / .6) ** 2 + max(0, dobra - .8) * 8 + (tor / 1.2) ** 2 + (ta / 1.4) ** 2 + dentro * 40 + max(0, (Rp.inverted() @ (E - ombro)).normalized().dot(VEC(0, 1, .3))) * 1.5 + max(0, .06 - lado * (Rp.inverted() @ (E - ombro)).x) * 30
                if c < melhor[0]: melhor = (c, Q, Qa, Qb, tor, f, dobra, est, punho)
        c, Q, Qa, Qb, tor, f, dobra, est, punho = melhor
        s.orienta(l + 'Arm', Qa); s.orienta(l + 'ForeArm', Matrix.Rotation(tor * .55, 3, f) @ Qb); s.orienta(l + 'Hand', Q); s.fecha(l, Q)
        b = s.pb(l + 'Hand').matrix; real = b @ s.rep(l + 'Hand').inverted() @ o; return dict(custo=round(c, 2), dobra=round(math.degrees(dobra)), torcao=round(math.degrees(tor)), folga_mm=round((real - C).length * 1000, 1))

    def perna(s, l, tornozelo, polo, pe=(0, 0)):
        (Qa, Qb), _, _ = s.ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', VEC(*tornozelo), VEC(*polo)); s.orienta(l + 'UpLeg', Qa); s.orienta(l + 'Leg', Qb)
        s.orienta(l + 'Foot', Matrix.Rotation(math.radians(pe[1]), 3, 'Z') @ Matrix.Rotation(math.radians(pe[0]), 3, 'X'))

    # ---- tecido e cabelo
    def solta(s, cad, vento, obst, folga=.018, rig=1., par=None):
        """Corrente pende com a gravidade e o vento, e se afasta ate nao entrar no corpo."""
        nomes = [f'{cad}_{i}' for i in (1, 2, 3)]; ids = [s.nm.index(n) for n in nomes]; sel = np.nonzero(s.W[:, ids].sum(1) > .02)[0]; pai = s.arm.pose.bones[nomes[0]].parent; Mp = pai.matrix @ s.B0[pai.name].inverted()
        J = [s.B0[n].translation for n in nomes]; H = np.c_[s.V[sel], np.ones(len(sel))]; Wc = s.W[sel][:, ids]; outros = [i for i in range(len(s.nm)) if i not in ids]
        fixo = sum(s.W[sel, i][:, None] * (H @ np.array(s.arm.pose.bones[s.nm[i]].matrix @ s.B0[s.nm[i]].inverted()).T) for i in outros if s.W[sel, i].any()); fixo = np.zeros((len(sel), 4)) + fixo
        bvh, d0 = obst; dir0 = [(s.arm.data.bones[n].tail_local - s.arm.data.bones[n].head_local).normalized() for n in nomes]; R0 = Mp.to_3x3()
        alvo = []
        for i in range(3):
            livre = R0 @ dir0[i]; peso = Vector(vento) * (.4 + .4 * i); d = (livre + VEC(0, 0, -.55 - .2 * i) * rig + peso).normalized(); alvo.append(d)
        def pose(x):
            Ms, M = [], Mp.copy(); Qp = R0
            for i in range(3):
                d = alvo[i]; a = d.orthogonal(); lat = d.cross(VEC(0, 0, 1)); lat = lat if lat.length > .1 else VEC(1, 0, 0); lat.normalize(); fr = lat.cross(d).normalized()
                d2 = (d + lat * x[2 * i] + fr * x[2 * i + 1]).normalized(); Q = (R0 @ dir0[i]).rotation_difference(d2).to_matrix() @ R0
                h = (Mp if i == 0 else Ms[-1]) @ J[i]; T = Matrix.Translation(h) @ Q.to_4x4() @ Matrix.Translation(-J[i]); Ms.append(T)
            return Ms
        def pts(Ms): return fixo[:, :3] + sum(Wc[:, i][:, None] * (H @ np.array(Ms[i]).T)[:, :3] for i in range(3))
        am = np.arange(len(sel)) if len(sel) < 260 else np.random.default_rng(1).choice(len(sel), 260, False); lim = np.minimum(d0[sel], folga)
        if par:                                       # as duas abas de tras andam lado a lado, sem se cruzar
            J2 = [s.B0[f'{par}_{i}'].translation for i in (2, 3)] + [s.arm.data.bones[par + '_3'].tail_local]; irma = [s.arm.pose.bones[f'{par}_{i}'].tail.copy() for i in (1, 2, 3)]
            meus = [s.arm.data.bones[n].tail_local for n in nomes]; quero = [q + R0 @ (m - j) for q, m, j in zip(irma, meus, J2)]
        def custo(x):
            Ms = pose(x); P = pts(Ms); c = sum((Ms[i] @ meus[i] - quero[i]).length_squared for i in range(3)) * 1.2 if par else 0
            for j in am:
                q, n, _, dist = bvh.find_nearest(Vector(P[j]), .14)
                if q is not None:
                    e = lim[j] - (Vector(P[j]) - q).dot(n)
                    if e > 0: c += min(e, .08) ** 2
            return c * 3e4 / len(am) * 10 + (x ** 2).sum() * .6 + ((x[2:] - x[:-2]) ** 2).sum() * 1.2
        x = np.zeros(6); f = custo(x); rng = np.random.default_rng(5); sig = .35
        for k in range(260):
            y = x + rng.normal(0, sig, 6) * (rng.random(6) < .6); g = custo(y)
            if g < f: x, f = y, g
            if k % 50 == 49: sig *= .6
        for n, M in zip(nomes, pose(x)):
            b = s.arm.pose.bones[n]; b.matrix = M @ s.B0[n]; s.up()
        return round(f, 2)

    def obstaculo(s, rotulos, P):
        ok = np.isin(s.R, [R_[r] for r in rotulos]); G = s.F[ok[s.F].all(1)]; faz = lambda X: BVHTree.FromPolygons([tuple(v) for v in X], [tuple(map(int, f)) for f in G])
        ch = tuple(rotulos)
        if ch not in getattr(s, '_d0', {}):
            b = faz(s.V); d0 = np.full(len(s.V), 1.)
            for i in np.nonzero(~ok)[0]:
                q, n, _, _ = b.find_nearest(Vector(s.V[i]), .14)
                if q is not None: d0[i] = (Vector(s.V[i]) - q).dot(n)
            s._d0 = {**getattr(s, '_d0', {}), ch: d0}
        return faz(P), s._d0[ch]


def mathutils_seg(p, a, b):
    d = b - a; t = max(0, min(1, (p - a).dot(d) / max(d.dot(d), 1e-9))); return a + d * t, t


# giro: graus em Z (positivo vira para a esquerda dela). tronco: inclinacao para a frente. arma: no referencial do peito.
POSES = [
    dict(nome='Machado acima da cabeca', quadril=(0, 0, -.07), giro=12, coluna=(0, -14, 6), cabeca=(-6, -10), arma=((-.07, -.20, .47), (-.06, .74, .67), .21), clav=26,
         pes=dict(Left=((.13, -.30, .117), (.25, -1, 0), (0, 14)), Right=((-.19, .24, .15), (-.35, -1, 0), (22, -22))), vento=(0, .12, 0)),
    dict(nome='Giro para a esquerda', quadril=(0, -.02, -.12), giro=30, coluna=(34, 10, 0), cabeca=(-10, -34), arma=((-.02, -.38, -.12), (.86, -.50, -.08), -.17), clav=6,
         pes=dict(Left=((.22, -.02, .117), (.5, -1, 0), (0, 40)), Right=((-.25, .20, .16), (-.2, -1, 0), (26, 10))), vento=(-.55, .1, .1)),
    dict(nome='Giro para a direita', quadril=(0, -.02, -.12), giro=-30, coluna=(-32, 8, 0), cabeca=(-6, 34), arma=((-.17, -.40, -.05), (-.85, -.42, .30), .24), clav=6,
         pes=dict(Left=((.24, .16, .15), (.2, -1, 0), (24, -10)), Right=((-.22, -.06, .117), (-.5, -1, 0), (0, -40))), vento=(.55, .1, .1)),
    dict(nome='Descida agachada', quadril=(0, .02, -.42), giro=0, coluna=(6, 26, 0), cabeca=(-22, 0), arma=((-.10, -.42, -.10), (-.78, -.50, -.20), .24), clav=4,
         pes=dict(Left=((.21, -.26, .117), (.45, -1, 0), (0, 18)), Right=((-.24, .20, .16), (-.55, -1, 0), (34, -28))), vento=(0, .25, .35)),
    dict(nome='Corrida', quadril=(0, 0, -.06), giro=0, coluna=(-8, 16, 0), cabeca=(-12, 6), arma=((-.13, -.34, -.02), (-.80, -.12, .52), .24), clav=2,
         pes=dict(Left=((.08, -.42, .22), (.05, -1, 0), (-14, 4)), Right=((-.09, .50, .42), (-.05, -1, -.1), (62, -4))), vento=(0, .85, .15)),
    dict(nome='Salto', quadril=(0, 0, .34), giro=-14, coluna=(-12, -6, -4), cabeca=(4, 14), arma=((-.13, -.22, .49), (-.16, .70, .70), .21), clav=20,
         pes=dict(Left=((.13, -.22, .72), (.2, -1, .2), (28, 8)), Right=((-.13, .30, .46), (-.2, -1, 0), (48, -8))), vento=(0, .25, .55)),
]


def posar(b, p):
    b.zera(); h = b.pb('Hips'); h.matrix = Matrix.Translation(p['quadril']) @ h.matrix; b.up()
    b.gira('Hips', 'Z', p['giro']); base = Matrix.Rotation(math.radians(p['giro']), 3, 'Z'); g, inc, lat = p['coluna']
    b.gira('Hips', base @ VEC(1, 0, 0), inc * .25)
    for n, f in (('Spine', .3), ('Spine1', .35), ('Spine2', .35)):
        b.gira(n, 'Z', g * f); Q = (b.pb('Spine2').matrix @ b.rep('Spine2').inverted()).to_3x3(); b.gira(n, Q @ VEC(1, 0, 0), inc * f); b.gira(n, Q @ VEC(0, 1, 0), lat * f)
    Q = (b.pb('Spine2').matrix @ b.rep('Spine2').inverted()).to_3x3()
    for n, f in (('Neck', .45), ('Head', .55)): b.gira(n, Q @ VEC(1, 0, 0), p['cabeca'][0] * f); b.gira(n, 'Z', p['cabeca'][1] * f)
    for l, s in (('Left', 1), ('Right', -1)): b.gira(l + 'Shoulder', Q @ VEC(0, 1, 0), -s * p['clav'])
    rel = {}
    for l, (t, polo, pe) in p['pes'].items(): b.perna(l, t, polo, pe)
    c, u, dist = p['arma']; O = (b.pb('Spine2').matrix @ b.rep('Spine2').inverted()) @ b.rep('Spine2').translation; u = (Q @ VEC(*u)).normalized(); C = O + Q @ VEC(*c)
    rel['dir'] = b.braco('Right', C, u); rel['esq'] = b.braco('Left', C - u * dist, u)
    P = b.pele(); pernas = b.obstaculo(('pernas',), P)
    for n in ('casaco_FE', 'casaco_FD', 'casaco_TE', 'casaco_TD'): rel[n] = b.solta(n, p['vento'], pernas, par='casaco_TE' if n == 'casaco_TD' else None)
    corpo = b.obstaculo(('corpo', 'bracoE', 'bracoD', 'mochila', 'gola'), P)
    for n in ('cabelo_E', 'cabelo_D', 'cabelo_T'): rel[n] = b.solta(n, tuple(x * .45 for x in p['vento']), corpo, .004, .6)
    return rel


def estica(b, P):
    E = np.array(list(arestas(b.F))); a = np.linalg.norm(b.V[E[:, 0]] - b.V[E[:, 1]], axis=1); c = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1); q = c / np.maximum(a, 1e-6); return E, a, q
