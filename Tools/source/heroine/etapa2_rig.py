"""Etapa 2: ossos do casaco e do cabelo, osso arma_r e pesos. Salva trabalho/2_rig.blend.
blender -b --factory-startup --disable-autoexec --python Tools/source/heroine/etapa2_rig.py
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comum import *

ROT = ['corpo', 'cabeca', 'gola', 'cabelo', 'mochila', 'saia_FE', 'saia_FD', 'saia_T', 'bracoE', 'bracoD', 'pernas', 'fivelas', 'brinco']
R_ = {n: i for i, n in enumerate(ROT)}
# sementes em fracao da altura: (rotulo, x, y, z); pousam no vertice mais proximo da ilha pedida
SEMENTES = [
    ('cabeca', 0, -.09, .915), ('cabeca', 0, -.085, .95), ('cabeca', .03, -.07, .90), ('cabeca', -.03, -.07, .90), ('cabeca', .047, -.02, .925), ('cabeca', -.047, -.02, .925), ('cabeca', 0, -.075, .885),
    ('corpo', 0, -.05, .85), ('corpo', .0, -.06, .83), ('corpo', .06, -.07, .80), ('corpo', -.06, -.07, .80), ('corpo', .08, -.02, .83), ('corpo', -.08, -.02, .83), ('corpo', 0, -.09, .75), ('corpo', .02, -.045, .865), ('corpo', -.02, -.045, .865),
    ('gola', .055, -.06, .875), ('gola', -.055, -.06, .875), ('gola', .05, -.05, .86), ('gola', -.05, -.05, .86), ('gola', .06, -.02, .875), ('gola', -.06, -.02, .875),
]
SEM_CABELO = [
    ('cabelo', 0, .02, .99), ('cabelo', 0, .03, .93), ('cabelo', 0, .04, .88), ('cabelo', .10, .03, .80), ('cabelo', .12, .04, .76), ('cabelo', .15, .06, .78), ('cabelo', .12, .06, .70), ('cabelo', .13, .07, .65), ('cabelo', .10, .05, .83), ('cabelo', .02, .06, .84), ('cabelo', -.05, .05, .85),
    ('mochila', .0, .08, .77), ('mochila', .0, .085, .72), ('mochila', -.04, .06, .74), ('mochila', .045, .06, .74), ('mochila', 0, .05, .75), ('cabelo', .055, .085, .87), ('mochila', .075, .075, .815), ('mochila', .06, .075, .77), ('mochila', .055, .07, .74), ('mochila', .055, .05, .79), ('mochila', .07, .03, .70), ('mochila', .035, .04, .66), ('mochila', .06, .03, .74), ('mochila', 0, .07, .80), ('mochila', .08, .03, .63),
]


def rotular(V, F):
    """Separa as pecas pela propria malha: cortes por altura e crescimento que evita atravessar vincos."""
    k = V[:, 2].max(); P = V / k; I = ilhas(len(V), F); N, fu, _ = normais(V, F); R = np.zeros(len(V), int); E = arestas(F)
    princ = np.bincount(I).argmax(); cab = I[V[:, 2].argmax()]; moch = [i for i in np.unique(I) if i not in (princ, cab) and (I == i).sum() > 300 and P[I == i, 1].max() > .08 and P[I == i, 2].max() > .78 and P[I == i, 2].min() < .7]
    custo = [[] for _ in V]
    for (a, b), l in E.items():
        L = np.linalg.norm(P[a] - P[b]); q = 0
        if len(l) == 2:
            f, g = l[0][0], l[1][0]; q = max(0, .9 - fu[f] @ fu[g])
            if q and (P[F[g]].mean(0) - P[F[f]].mean(0)) @ fu[f] < 0: q *= .3          # canto saliente separa menos que o reentrante
        c = L * (1 + 14 * q); custo[a].append((b, c)); custo[b].append((a, c))

    def crescer(sem, alvo):
        idx = np.nonzero(alvo)[0]; D = np.full(len(V), 1e9); fila = []
        for n, *p in sem:
            i = idx[np.linalg.norm(P[idx] - p, axis=1).argmin()]; D[i] = 0; R[i] = R_[n]; fila.append((0, i))
        heapq.heapify(fila)
        while fila:
            dd, i = heapq.heappop(fila)
            if dd > D[i]: continue
            for j, c in custo[i]:
                if alvo[j] and dd + c < D[j]: D[j] = dd + c; R[j] = R[i]; heapq.heappush(fila, (D[j], j))

    crescer(SEMENTES, (I == princ) & (P[:, 2] > .78))
    if moch: R[I == cab] = R_['cabelo']; R[np.isin(I, moch)] = R_['mochila']        # ja separados
    else: crescer(SEM_CABELO, I == cab)
    # abaixo do corte z a malha se separa sozinha em pernas, saia e bracos
    def partes(ok):
        u = Uniao(len(V))
        for a, b, c in F.tolist():
            for i, j in ((a, b), (b, c), (c, a)):
                if ok[i] and ok[j]: u.une(i, j)
        return np.array([u.acha(i) if ok[i] else -1 for i in range(len(V))])
    C = partes((I == princ) & (P[:, 2] < .6))
    for c in np.unique(C[C >= 0]):
        s = C == c; q = P[s]; lo, hi = q.min(0), q.max(0)
        if lo[2] < .05: R[s] = R_['pernas']
        elif abs(q[:, 0]).min() > .13 and s.sum() > 200: R[s] = R_['bracoE' if q[:, 0].mean() > 0 else 'bracoD']
        elif s.sum() > 200: R[s] = np.where(q[:, 1] > .03, R_['saia_T'], np.where(q[:, 0] > 0, R_['saia_FE'], R_['saia_FD']))
    # os paineis da saia tambem sao pecas separadas mais abaixo
    saia = np.isin(R, [R_['saia_FE'], R_['saia_FD'], R_['saia_T']]); C = partes(saia & (P[:, 2] < .56))
    for c in np.unique(C[C >= 0]):
        s = C == c; q = P[s]
        if s.sum() < 40: continue
        R[s] = R_['saia_FE'] if q[:, 0].min() > .03 else R_['saia_FD'] if q[:, 0].max() < -.03 else R_['saia_T']
    # braco inteiro: do punho ate o ombro
    C = partes((I == princ) & (abs(P[:, 0]) > .095) & (R != R_['saia_FE']) & (R != R_['saia_FD']) & (R != R_['pernas']))
    for n, s in (('bracoE', 1), ('bracoD', -1)):
        m = np.nonzero(R == R_[n])[0]; R[(C == C[m[P[m, 2].argmin()]]) & (P[:, 0] * s > .095)] = R_[n]
    # ilhas soltas
    for i in np.unique(I):
        if i in (princ, cab) or i in moch: continue
        s = I == i; q = P[s]; lo, hi = q.min(0), q.max(0)
        if hi[2] - lo[2] < .03 and lo[2] > .9 and hi[1] < -.05 and abs(q[:, 0]).max() < .04 and hi[0] - lo[0] > .015: R[s] = R_['cabeca']        # olhos e cilios
        elif lo[2] > .80 and np.ptp(q[:, 0]) > .1: R[s] = R_['gola']
        elif lo[2] > .80: R[s] = R_['cabelo']
        else: R[s] = R_['fivelas']
    return R


CORPO = ['Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head'] + [l + n for l in ('Left', 'Right') for n in ('Shoulder', 'Arm', 'ForeArm', 'Hand', 'UpLeg', 'Leg', 'Foot', 'ToeBase')]
suave = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))


def cadeias(P, R):
    """Pontos das correntes, medidos na malha: centro de cada painel por altura."""
    meio = lambda s, z, h=.02: P[s & (abs(P[:, 2] - z) < h)].mean(0)
    C = {}
    for n, s in (('casaco_FE', R == R_['saia_FE']), ('casaco_FD', R == R_['saia_FD']),
                 ('casaco_TE', (R == R_['saia_T']) & (P[:, 0] > .003)), ('casaco_TD', (R == R_['saia_T']) & (P[:, 0] < -.003))):
        fim = P[s, 2].min() + .02; pts = [meio(s, z) for z in (.575, .575 - (.575 - fim) / 3, .575 - (.575 - fim) * 2 / 3, fim)]
        C[n] = np.array(pts)
    c = R == R_['cabelo']
    C['cabelo_E'] = np.array([[.052, .005, .895]] + [meio(c & (P[:, 0] > .07), z) for z in (.80, .71)] + [P[c & (P[:, 0] > .1)][P[c & (P[:, 0] > .1), 2].argmin()]])
    C['cabelo_D'] = np.array([[-.048, -.05, .945]] + [meio(c & (P[:, 0] < -.04) & (P[:, 1] < -.03), z, .01) for z in (.90, .86)] + [P[c & (P[:, 0] < -.04) & (P[:, 1] < -.03)][P[c & (P[:, 0] < -.04) & (P[:, 1] < -.03), 2].argmin()]])
    C['cabelo_T'] = np.array([[.01, .025, .925], [.012, .035, .885], [.012, .043, .85], [.012, .055, .812]])
    return C


def ao_longo(P, c):
    """Pesos dos 3 ossos da corrente pela altura do ponto entre as juntas, com passagem macia."""
    z = P[:, 2]; j1, j2 = c[1][2], c[2][2]; h1 = (c[0][2] - j1) * .42; h2 = (j1 - j2) * .42
    a = suave((j1 + h1 - z) / (2 * h1)); b = suave((j2 + h2 - z) / (2 * h2))
    return np.stack([(1 - a), a * (1 - b), a * b], 1)


def alisar_espaco(P, H, s, raio):
    from mathutils.kdtree import KDTree
    idx = np.nonzero(s)[0]; k = KDTree(len(idx)); H = H.copy(); n = []
    for j, i in enumerate(idx): k.insert(P[i], j)
    k.balance()
    for i in idx:
        q = k.find_range(P[i], raio); w = np.array([math.exp(-(x[2] / raio) ** 2 * 3) for x in q]); n.append(w @ H[idx[[x[1] for x in q]]] / w.sum())
    H[idx] = n; return H


def soltar_cabelo(ob, V, F, W, nomes):
    """O modelo veio com cabelo e mochila fundidos. Separa nas duas pecas e fecha as duas bocas."""
    T = np.array([a.value for a in ob.data.attributes['tampa'].data]); R = rotular(V, F); viz = vizinhos(len(V), F); cab = np.isin(R, [R_['cabelo'], R_['mochila']])
    m = alisar((R == R_['mochila'])[:, None] * 1., viz, cab, 6)[:, 0] > .5           # emenda sem serrilhado
    R[cab] = np.where(m[cab], R_['mochila'], R_['cabelo']); fm = m[F].sum(1) >= 2; troca = {}; F = F.copy()
    dos_dois = np.intersect1d(np.unique(F[fm]), np.unique(F[~fm]))
    for j, v in enumerate(dos_dois): troca[v] = len(V) + j
    V = np.vstack([V, V[dos_dois]]); W = np.vstack([W, W[dos_dois]]); F[fm] = np.vectorize(lambda x: troca.get(x, x))(F[fm]); V, F, W, tir = abrir_nao_manifold(V, F, W, 1)
    G, ls, n = fechar(V, F); T = np.concatenate([T, np.ones(n, bool)]); print('CABELO SOLTO bocas', ls, 'faces', n, 'perdidas', tir)
    I = ilhas(len(V), G); q = np.bincount(I[G[:, 0]], minlength=len(V)); ok = q[I[G[:, 0]]] >= 20; G, T = G[ok], T[ok]; V, G, W = compactar(V, G, W)
    novo = criar('heroina', V, G); por_normais(novo, V, G, T); novo.data.attributes.new('tampa', 'BOOLEAN', 'FACE').data.foreach_set('value', T)
    for n in nomes: novo.vertex_groups.new(name=MIX + n)
    pai = ob.parent; bpy.data.objects.remove(ob); novo.name = 'heroina'; novo.parent = pai; a = novo.modifiers.new('armacao', 'ARMATURE'); a.object = pai
    return novo, V, G, W


def pesar(ob, arm, V, F, Wo, nomes):
    k = V[:, 2].max(); P = V / k; R = rotular(V, F); C = cadeias(P, R)
    # 1. ossos novos
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones
    for n, c in C.items():
        pai = eb[MIX + ('Hips' if n.startswith('casaco') else 'Head')]
        for i in range(3):
            b = eb.new(f'{n}_{i + 1}'); b.head = c[i] * k; b.tail = c[i + 1] * k; b.parent = pai; b.use_connect = i > 0; pai = b
            fora = Vector((c[i][0], c[i][1] + .03, 0)); b.align_roll(fora if fora.length > 1e-4 else Vector((0, 1, 0)))
    for lado, nome in (('Right', 'arma_r'),):
        o, eixo, _palma = pegada(arm, lado); b = eb.new(nome); b.head = o; b.tail = o + eixo * .10; b.parent = eb[MIX + lado + 'Hand']; b.align_roll(_palma); b.use_deform = False
    bpy.ops.object.mode_set(mode='OBJECT')
    # 2. corpo: calor dos ossos num volume fechado, sem saia, cabelo nem mochila
    base = np.isin(R, [R_[x] for x in ('corpo', 'cabeca', 'bracoE', 'bracoD', 'pernas')])
    G = F[base[F].all(1)]; Vp, Gp, _ = compactar(V, G, np.zeros((len(V), 1)))
    Gp, _, _ = fechar(Vp, Gp); prox = criar('proxy', Vp, Gp); m = prox.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .009
    bpy.context.view_layer.objects.active = prox; bpy.ops.object.modifier_apply(modifier='r')
    antes = {b.name: b.use_deform for b in arm.data.bones}
    for b in arm.data.bones: b.use_deform = b.name.replace(MIX, '') in CORPO
    bpy.ops.object.select_all(action='DESELECT'); prox.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    Vq, Fq, Wq, nq = ler(prox); print('PROXY', len(Vq), 'sem peso', int((Wq.sum(1) < .01).sum()))
    for b in arm.data.bones: b.use_deform = antes[b.name]
    bpy.data.objects.remove(prox)
    todos = [n.replace(MIX, '') for n in nomes] + [f'{n}_{i}' for n in C for i in (1, 2, 3)]; ix = {n: i for i, n in enumerate(todos)}
    from mathutils.bvhtree import BVHTree
    bvh = BVHTree.FromPolygons([tuple(v) for v in Vq], [tuple(map(int, f)) for f in Fq]); H = np.zeros((len(V), len(todos))); col = [ix[n] for n in nq]
    for i in np.nonzero(base)[0]:
        q, _, f, _ = bvh.find_nearest(V[i]); T = Fq[f]; dd = 1 / (np.linalg.norm(Vq[T] - np.array(q), axis=1) + 1e-6); H[i, col] = (Wq[T] * (dd / dd.sum())[:, None]).sum(0)
    # 3. cada peca so ouve os ossos que podem mexe-la
    def so(s, permitidos):
        z = np.ones(len(todos), bool); z[[ix[n] for n in permitidos]] = False; H[np.ix_(np.nonzero(s)[0], np.nonzero(z)[0])] = 0
    X, Z = P[:, 0], P[:, 2]; tronco = ['Hips', 'Spine', 'Spine1', 'Spine2', 'Neck']
    so(R == R_['corpo'], tronco + ['Head', 'LeftShoulder', 'LeftArm', 'RightShoulder', 'RightArm'])
    so((R == R_['corpo']) & (Z < .645), tronco[:3]); so((R == R_['corpo']) & (X > .02), tronco + ['Head', 'LeftShoulder', 'LeftArm']); so((R == R_['corpo']) & (X < -.02), tronco + ['Head', 'RightShoulder', 'RightArm'])
    for l, n, s in (('Left', 'bracoE', 1), ('Right', 'bracoD', -1)):
        so(R == R_[n], ['Spine2'] + [l + x for x in ('Shoulder', 'Arm', 'ForeArm', 'Hand')])
        so((R == R_['pernas']) & (X * s > .012), ['Hips', 'Spine'] + [l + x for x in ('UpLeg', 'Leg', 'Foot', 'ToeBase')])
        # mao: os pesos originais dos dedos sao bons
        dedos = [n_ for n_ in ix if n_.startswith(l + 'Hand')]; mao = np.nonzero(R == R_[n])[0]; pulso = np.array(arm.data.bones[MIX + l + 'Hand'].head_local) / k; ponta = np.array(arm.data.bones[MIX + l + 'HandMiddle1'].head_local) / k
        e = ponta - pulso; f_ = suave(((P[mao] - pulso) @ e / (e @ e) + .10) / .35); O = np.zeros((len(mao), len(todos))); O[:, :Wo.shape[1]] = Wo[mao]; O[:, [i for i in range(len(todos)) if i not in [ix[x] for x in dedos]]] = 0
        soma = O.sum(1, keepdims=True); O[:, ix[l + 'Hand']] += (soma[:, 0] < 1e-3); O /= O.sum(1, keepdims=True)
        H[mao] = H[mao] / np.maximum(H[mao].sum(1, keepdims=True), 1e-9) * (1 - f_)[:, None] + O * f_[:, None]
    # cinto rigido: a coxa so comanda abaixo dele e a coluna so acima
    for s, f_, bs in ((R == R_['pernas'], suave((Z - .54) / .03), ('LeftUpLeg', 'RightUpLeg', 'Spine')), (R == R_['corpo'], suave((.645 - Z) / .035), ('Spine', 'Spine1', 'Spine2'))):
        for n in bs: d_ = H[s, ix[n]] * f_[s]; H[s, ix[n]] -= d_; H[s, ix['Hips']] += d_
    H[R == R_['cabeca']] = 0; H[R == R_['cabeca'], ix['Head']] = 1
    H[R == R_['gola']] = 0; H[R == R_['gola'], ix['Spine2']] = 1
    s = H.sum(1) < 1e-4; H[s & (R == R_['corpo']), ix['Spine']] = 1; H[s & (R == R_['pernas']), ix['Hips']] = 1
    s = H.sum(1) > 0; H[s] /= H[s].sum(1, keepdims=True)
    # 4. casaco
    saia = np.isin(R, [R_['saia_FE'], R_['saia_FD'], R_['saia_T']])
    def casaco(p, r):
        out = np.zeros((len(p), len(todos))); solta = suave((.605 - p[:, 2]) / .075); lado = {}
        esq = suave((p[:, 0] + .025) / .05); esq = np.where(p[:, 2] < .40, p[:, 0] > 0, esq)     # abaixo da fenda cada aba e so de um lado
        lado['casaco_FE'] = (r == R_['saia_FE']) * 1.; lado['casaco_FD'] = (r == R_['saia_FD']) * 1.; lado['casaco_TE'] = (r == R_['saia_T']) * esq; lado['casaco_TD'] = (r == R_['saia_T']) * (1 - esq)
        for n, f in lado.items():
            A = ao_longo(p, C[n])
            for i in range(3): out[:, ix[f'{n}_{i + 1}']] = A[:, i] * f * solta
        out[:, ix['Hips']] = 1 - solta; return out
    H[saia] = casaco(P[saia], R[saia])
    # 5. cabelo e mochila
    c = R == R_['cabelo']; p = P[c]; dist = []
    for n in ('cabelo_E', 'cabelo_D', 'cabelo_T'):
        q = np.stack([np.interp(-p[:, 2], -C[n][:, 2], C[n][:, a]) for a in range(2)], 1); dist.append(np.linalg.norm(p[:, :2] - q, axis=1))
    dist = np.array(dist); quem = np.exp(-(dist - dist.min(0)) / .012); quem /= quem.sum(0); h = np.zeros((len(p), len(todos)))
    for j, (n, topo, baixo) in enumerate((('cabelo_E', .925, .865), ('cabelo_D', .955, .905), ('cabelo_T', .93, .88))):
        A = ao_longo(p, C[n]); f = suave((topo - p[:, 2]) / (topo - baixo)) * quem[j]
        for i in range(3): h[:, ix[f'{n}_{i + 1}']] = A[:, i] * f
        h[:, ix['Head']] += quem[j] - f
    ic = ilhas(len(V), F)[c]; solto = ic != ilhas(len(V), F)[V[:, 2].argmax()]; h[solto] *= .35; h[solto, ix['Head']] += .65        # fio fino junto do rosto quase nao balanca
    presa = suave((.855 - p[:, 2]) / .045) * (abs(p[:, 0] - .012) < .055) * (p[:, 1] < .075) * quem[2]          # lencol de cabelo preso entre gola e mochila
    h *= (1 - presa)[:, None]; h[:, ix['Spine2']] += presa; H[c] = h
    m = R == R_['mochila']; H[m] = 0; H[m, ix['Spine2']] = 1
    H = conter_braco(P, R, H, todos)
    # 6. passagem macia entre pecas ligadas pela malha; dedos ficam de fora
    viz = vizinhos(len(V), F); dedo = np.zeros(len(V)); dedo[:] = H[:, [i for n, i in ix.items() if 'Hand' in n and n[-1].isdigit()]].sum(1) > .02
    mov = np.where(dedo > 0, 0, 1.); mov[(R == R_['cabeca']) & (P[:, 1] < -.055)] = 0; H = alisar(H, viz, mov, 5)
    # faixa em torno de cada emenda: passagem mais longa, para a malha ceder em vez de rasgar
    perto = np.array([any(R[j] != R[i] for j in viz[i]) for i in range(len(V))]) * 1.
    for _ in range(4): perto = np.maximum(perto, [.75 * max([perto[j] for j in viz[i]] or [0]) for i in range(len(V))])
    H = alisar(H, viz, mov * perto, 30)
    # superficies encostadas mas nao ligadas (forro e lado de fora, mecha e raiz) recebem pesos vizinhos no espaco
    H = alisar_espaco(P, H, np.isin(R, [R_['corpo'], R_['gola']]) | (np.isin(R, [R_['bracoE'], R_['bracoD']]) & (P[:, 2] > .73)), .022)
    H = alisar_espaco(P, H, (R == R_['pernas']) & (P[:, 2] > .47), .018); H = alisar_espaco(P, H, np.isin(R, [R_['bracoE'], R_['bracoD']]) & (P[:, 2] < .73) & (P[:, 2] > .55), .014)
    H = alisar_espaco(P, H, R == R_['cabelo'], .016); H = alisar(H, viz, mov * (R != R_['cabeca']), 3)
    # 7. bolso, correia e fivela copiam a peca em que se apoiam, com um peso quase rigido
    f = R == R_['fivelas']; I = ilhas(len(V), F); sup = {}
    for n, rot in (('perna', ('pernas',)), ('casaco', ('saia_FE', 'saia_FD', 'saia_T', 'corpo'))):
        G = F[np.isin(R, [R_[x] for x in rot])[F].all(1)]; sup[n] = G, BVHTree.FromPolygons([tuple(v) for v in V], [tuple(map(int, x)) for x in G])
    for i in np.unique(I[f]):
        s = np.nonzero(I == i)[0]; lo, hi = P[s].min(0), P[s].max(0); bolso = np.ptp(P[s, 2]) > .085 and abs(P[s, 0]).max() > .13 and lo[2] > .45
        G, bvh = sup['perna' if lo[2] < .45 or P[s, 1].mean() < -.06 and not bolso else 'casaco']; A = np.zeros((len(s), len(todos)))
        for j, v in enumerate(s):
            q, _, g, _ = bvh.find_nearest(V[v]); T = G[g]; dd = 1 / (np.linalg.norm(V[T] - np.array(q), axis=1) + 1e-6); A[j] = (H[T] * (dd / dd.sum())[:, None]).sum(0)
        rigida = bolso or np.ptp(P[s], axis=0).max() < .035 or lo[2] < .45; H[s] = A.mean(0) if rigida else A        # peca dura gira inteira; correia cede
        if not rigida: H = alisar(H, viz, (I == i) * 1., 30)
    # 8. criterio 5: nada de braco abaixo do cinto fora dos proprios bracos
    bra = [i for n, i in ix.items() if any(x in n for x in ('Arm', 'Hand', 'Shoulder'))]; s = (P[:, 2] < .645) & ~np.isin(R, [R_['bracoE'], R_['bracoD']]) & ~c; H[np.ix_(np.nonzero(s)[0], bra)] = 0
    # pontos que coincidem no espaco (contato de tampas) andam juntos
    _, g = np.unique(np.c_[np.round(V, 4), R == R_['mochila'], R == R_['cabelo']], axis=0, return_inverse=True); g = g.reshape(-1); S = np.zeros((g.max() + 1, len(todos))); np.add.at(S, g, H); H = (S / np.bincount(g)[:, None])[g]
    # 9. ate 4 influencias, soma 1
    o = np.argsort(-H, 1)[:, 4:]; np.put_along_axis(H, o, 0, 1); H[H < .004] = 0; H /= H.sum(1, keepdims=True)
    gravar_pesos(ob, H, todos)
    at = ob.data.attributes.new('rotulo', 'INT', 'POINT'); at.data.foreach_set('value', R.astype(np.int32)); return H, todos


def conter_braco(P, R, H, todos):
    """No tronco, o braco so puxa perto da axila: nada na cintura nem no meio das costas."""
    bra = [i for i, n in enumerate(todos) if n in ('LeftArm', 'RightArm')]; s = np.nonzero(R == R_['corpo'])[0]
    teto = suave((P[s, 2] - .665) / .09) * suave((abs(P[s, 0]) - .015) / .07); H[np.ix_(s, bra)] = np.minimum(H[np.ix_(s, bra)], teto[:, None]); return H


def gravar_pesos(ob, H, todos):
    ob.vertex_groups.clear(); usados = [i for i in range(len(todos)) if H[:, i].any()]
    for i in usados:
        n = todos[i]; g = ob.vertex_groups.new(name=n if n.startswith(('casaco', 'cabelo')) else MIX + n)
        for v in np.nonzero(H[:, i])[0]: g.add([int(v)], float(H[v, i]), 'REPLACE')
    print('PESOS ok', len(usados), 'grupos')


def afinar(ob, H, todos, voltas=22):
    """Poe a boneca nas seis poses e amacia os pesos so onde a malha estica demais."""
    import poses
    b = poses.Boneca(); Ms = []
    for p in poses.POSES: poses.posar(b, p); Ms.append(np.array([np.array(b.pb(n).matrix @ b.rep(n).inverted()) if (n in b.B0 or MIX + n in b.B0) else np.eye(4) for n in todos]))
    b.zera(); V, F, viz, R = b.V, b.F, b.viz, b.R; E = np.array(list(arestas(F))); a = np.maximum(np.linalg.norm(V[E[:, 0]] - V[E[:, 1]], axis=1), 1e-6); U = np.c_[V, np.ones(len(V))]
    _, g = np.unique(np.c_[np.round(V, 4), R == R_['mochila'], R == R_['cabelo']], axis=0, return_inverse=True); g = g.reshape(-1); livre = ~((R == R_['cabeca']) & (V[:, 1] < -.095))
    bra = [i for i, n in enumerate(todos) if any(x in n for x in ('Arm', 'Hand', 'Shoulder'))]; baixo = (V[:, 2] / V[:, 2].max() < .645) & ~np.isin(R, [R_['bracoE'], R_['bracoD'], R_['cabelo']])
    for v in range(voltas):
        pior = np.zeros(len(E))
        for M in Ms: Q = np.einsum('vb,bij,vj->vi', H, M, U)[:, :3]; pior = np.maximum(pior, np.linalg.norm(Q[E[:, 0]] - Q[E[:, 1]], axis=1) / a)
        ruim = pior > 1.7; f = np.zeros(len(V)); f[E[ruim].ravel()] = 1
        if v % 4 == 0 or v == voltas - 1: print('  AFINA', v, 'acima de 2x em alguma pose', int((pior > 2).sum()), 'pior', round(float(pior.max()), 1))
        if v == voltas - 1: break
        for _ in range(3 if v > 5 else 1): f = np.maximum(f, [.75 * max([f[j] for j in viz[i]] or [0]) for i in range(len(V))])
        fg = np.zeros(g.max() + 1); np.maximum.at(fg, g, f); f = fg[g] * livre        # quem coincide no espaco amacia junto
        if v % 4 == 3: H = alisar_espaco(V / V[:, 2].max(), H, (R == R_['cabelo']) & (f > .3), .010)        # mechas coladas sem ligacao andam juntas
        H = alisar(H, viz, f, 4, .6, V); S = np.zeros((g.max() + 1, H.shape[1])); np.add.at(S, g, H); H = (S / np.bincount(g)[:, None])[g]; H[np.ix_(np.nonzero(baixo)[0], bra)] = 0; H = conter_braco(V / V[:, 2].max(), R, H, todos)
        o = np.argsort(-H, 1)[:, 4:]; np.put_along_axis(H, o, 0, 1); H[H < .004] = 0; H /= H.sum(1, keepdims=True)
    gravar_pesos(ob, H, todos)


def pegada(arm, lado):
    """Centro e eixo do cabo na mao, em repouso: cruza a palma do mindinho ao indicador."""
    h = lambda n: np.array(arm.matrix_world @ arm.data.bones[MIX + lado + 'Hand' + n].head_local)
    pulso, ind, mind, med = h(''), h('Index1'), h('Pinky1'), h('Middle1'); eixo = ind - mind; eixo /= np.linalg.norm(eixo)
    ao = med - pulso; ao /= np.linalg.norm(ao); n = np.cross(eixo, ao); n /= np.linalg.norm(n)
    dentro = np.array([-1. if lado == 'Left' else 1., 0, 0]); n = n * np.sign(n @ dentro)        # palma virada para o corpo
    c = (ind + mind) / 2 - ao * .012 + n * (.0275 + .013)
    return Vector(c), Vector(eixo), Vector(n)


if __name__ == '__main__':
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '1_limpo.blend')); ob = bpy.data.objects['heroina']; arm = bpy.data.objects['heroina_rig']
    V, F, W, nomes = ler(ob); ob, V, F, W = soltar_cabelo(ob, V, F, W, nomes); H, todos = pesar(ob, arm, V, F, W, nomes)
    ax = bpy.data.objects['machado']; b = arm.data.bones['arma_r']                      # machado preso ao osso da mao direita
    ax.parent = arm; ax.parent_type = 'BONE'; ax.parent_bone = 'arma_r'; bpy.context.view_layer.update()
    ax.matrix_world = arm.matrix_world @ b.matrix_local @ Matrix.Rotation(math.radians(-90), 4, 'X')
    arm.data.pose_position = 'POSE'; afinar(ob, H, todos); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(TRAB, '2_rig.blend'), check_existing=False)