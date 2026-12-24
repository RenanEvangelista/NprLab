"""Funcoes comuns do refino da heroina: caminhos, malha em numpy, furos, subdivisao e render."""
import bpy, os, glob, math, heapq, tempfile
import numpy as np
from mathutils import Vector, Matrix

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.normpath(os.path.join(AQUI, '..', '..', '..'))
ORIG = os.path.join(RAIZ, 'Docs', 'Refs', 'bowa', '3dmodels')
TRAB = os.path.join(ORIG, 'trabalho')
TMP = os.environ.get('REFINO_TMP') or os.path.join(tempfile.gettempdir(), 'refino')
os.makedirs(TMP, exist_ok=True)
FBX = glob.glob(os.path.join(ORIG, 'person', '*.fbx'))[0]
GLB = os.path.join(ORIG, 'machado.glb')
ALTURA, ALTURA_MACHADO = 1.72, 1.24
MIX = 'mixamorig:'


# ---------------------------------------------------------------- malha <-> numpy
def ler(ob):
    """Vertices no mundo, triangulos e pesos (dict por osso, sem prefixo)."""
    me = ob.data
    me.calc_loop_triangles()
    V = np.array([ob.matrix_world @ v.co for v in me.vertices])
    F = np.array([t.vertices[:] for t in me.loop_triangles])
    nomes = [g.name.replace(MIX, '') for g in ob.vertex_groups]
    W = np.zeros((len(V), max(1, len(nomes))))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    return V, F, W, nomes


def criar(nome, V, F, colecao=None, liso=True):
    me = bpy.data.meshes.new(nome)
    me.from_pydata([tuple(v) for v in V], [], [tuple(int(i) for i in f) for f in F])
    me.update()
    if liso:
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    ob = bpy.data.objects.new(nome, me)
    (colecao or bpy.context.scene.collection).objects.link(ob)
    return ob


def arestas(F):
    """dict (menor, maior) -> lista de (face, sentido)."""
    d = {}
    for f, (a, b, c) in enumerate(F.tolist()):
        for i, j in ((a, b), (b, c), (c, a)):
            d.setdefault((min(i, j), max(i, j)), []).append((f, i < j))
    return d


class Uniao:
    def __init__(s, n): s.p = list(range(n))
    def acha(s, a):
        while s.p[a] != a:
            s.p[a] = s.p[s.p[a]]; a = s.p[a]
        return a
    def une(s, a, b): s.p[s.acha(a)] = s.acha(b)


def ilhas(n, F):
    u = Uniao(n)
    for a, b, c in F.tolist():
        u.une(a, b); u.une(b, c)
    return np.array([u.acha(i) for i in range(n)])


def normais(V, F):
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    a = np.linalg.norm(fn, axis=1, keepdims=True)
    fu = fn / np.maximum(a, 1e-20)
    N = np.zeros_like(V)
    for k in range(3):      # peso pelo angulo do canto
        p, q, r = V[F[:, k]], V[F[:, (k + 1) % 3]], V[F[:, (k + 2) % 3]]
        x, y = q - p, r - p
        co = (x * y).sum(1) / np.maximum(np.linalg.norm(x, axis=1) * np.linalg.norm(y, axis=1), 1e-20)
        np.add.at(N, F[:, k], fu * np.arccos(np.clip(co, -1, 1))[:, None])
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-20), fu, a[:, 0] / 2


# ---------------------------------------------------------------- limpeza
def soldar(V, F, W, dist):
    """Solda por distancia e tira faces degeneradas ou repetidas."""
    from mathutils.kdtree import KDTree
    k = KDTree(len(V))
    for i, v in enumerate(V): k.insert(v, i)
    k.balance()
    u = Uniao(len(V))
    for i, v in enumerate(V):
        for _, j, _ in k.find_range(v, dist):
            if j != i: u.une(j, i)
    r = np.array([u.acha(i) for i in range(len(V))])
    F = r[F]
    F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]
    vistos, ok = set(), []
    for i, f in enumerate(F.tolist()):
        ch = tuple(sorted(f))
        if ch not in vistos: vistos.add(ch); ok.append(i)
    return compactar(V, F[ok], W)


def compactar(V, F, W):
    usa = np.unique(F); m = -np.ones(len(V), int); m[usa] = np.arange(len(usa))
    return V[usa], m[F], W[usa]


def componentes_de_face(F, E):
    u = Uniao(len(F))
    for l in E.values():
        if len(l) == 2: u.une(l[0][0], l[1][0])
    return np.array([u.acha(i) for i in range(len(F))])


def orientar(F):
    """Deixa todas as faces de cada pedaco viradas para o mesmo lado, pela maioria."""
    viz = {}
    for l in arestas(F).values():
        if len(l) == 2: viz.setdefault(l[0][0], []).append((l[1][0], l[0][1] == l[1][1])); viz.setdefault(l[1][0], []).append((l[0][0], l[0][1] == l[1][1]))
    lado = {}; F = F.copy(); trocadas = 0
    for f in range(len(F)):
        if f in lado: continue
        lado[f] = False; st = [f]; g = [f]
        while st:
            x = st.pop()
            for y, inv in viz.get(x, []):
                if y not in lado: lado[y] = lado[x] ^ inv; st.append(y); g.append(y)
        v = [x for x in g if lado[x]]; v = v if len(v) * 2 <= len(g) else [x for x in g if not lado[x]]
        F[v] = F[v][:, ::-1]; trocadas += len(v)
    return F, trocadas


def abrir_nao_manifold(V, F, W, minimo=6):
    """Descarta lascas presas por aresta com 3+ faces e separa o resto em superficies 2-variedade."""
    tiradas = 0
    while True:
        E = arestas(F); C = componentes_de_face(F, E)
        q = np.bincount(C, minlength=len(F))
        ruim = q[C] < minimo
        if not ruim.any(): break
        tiradas += int(ruim.sum()); F = F[~ruim]
    # dentro de um mesmo pedaco, a aba menor sai
    area = normais(V, F)[2]
    fora = set()
    for l in E.values():
        if len(l) > 2 and len({C[f] for f, _ in l}) == 1:
            fora.add(min((f for f, _ in l), key=lambda f: area[f]))
    if fora:
        tiradas += len(fora); F = np.delete(F, list(fora), 0); E = arestas(F); C = componentes_de_face(F, E)
    # cada canto de face vira um vertice; cantos se unem so por aresta com par valido
    u = Uniao(len(F) * 3); L = F.tolist()
    for (a, b), l in E.items():
        par = None
        if len(l) == 2: par = l
        elif len(l) > 2:
            for i in range(len(l)):
                for j in range(i):
                    if C[l[i][0]] == C[l[j][0]] and l[i][1] != l[j][1]: par = (l[i], l[j])
        if par:
            f, g = par[0][0], par[1][0]
            for v in (a, b): u.une(f * 3 + L[f].index(v), g * 3 + L[g].index(v))
    r = np.array([u.acha(i) for i in range(len(F) * 3)]); usa, inv = np.unique(r, return_inverse=True)
    vo = F.reshape(-1)[usa]
    return V[vo], inv.reshape(-1, 3), W[vo], tiradas


def lacos(F):
    """Ciclos de borda, no sentido oposto ao das faces vizinhas."""
    prox = {}
    for (a, b), l in arestas(F).items():
        if len(l) == 1:
            i, j = (a, b) if l[0][1] else (b, a)
            prox.setdefault(j, []).append(i)
    out = []
    while prox:
        s = next(iter(prox)); c = [s]; x = s
        while True:
            y = prox[x].pop()
            if not prox[x]: del prox[x]
            if y == s: break
            c.append(y); x = y
        out.append(c)
    return out


def tampar(V, c, E):
    """Triangulacao de menor area que usa so os pontos da propria borda e por isso segue a curva dela."""
    n = len(c); P = V[c]
    if n < 3: return []
    area = lambda i, j, k: np.linalg.norm(np.cross(P[j] - P[i], P[k] - P[i])) / 2
    proibe = lambda i, j: (abs(i - j) not in (1, n - 1)) and (min(c[i], c[j]), max(c[i], c[j])) in E
    M = np.zeros((n, n)); K = np.zeros((n, n), int)
    for d in range(2, n):
        for i in range(n - d):
            j = i + d; best = (1e9, i + 1)
            for k in range(i + 1, j):
                q = M[i, k] + M[k, j] + area(i, k, j) + (1e3 if (proibe(i, k) or proibe(k, j)) else 0)
                if q < best[0]: best = (q, k)
            M[i, j], K[i, j] = best
    out, st = [], [(0, n - 1)]
    while st:
        i, j = st.pop()
        if j - i < 2: continue
        k = int(K[i, j]); out.append((c[i], c[k], c[j])); st += [(i, k), (k, j)]
    return out


def fechar(V, F):
    ls = lacos(F); E = arestas(F); novas = []
    for c in ls: novas += tampar(V, c, E)
    return (np.vstack([F, np.array(novas, int)]) if novas else F), [len(c) for c in ls], len(novas)


def dobrar_tiras(V, F, W, razao=.38):
    """Tira fina e aberta (cilio) ganha o verso, em vez de tampa: a frente fica identica."""
    I = ilhas(len(V), F)[F[:, 0]]; borda = np.zeros(len(F), int)
    for l in arestas(F).values():
        if len(l) == 1: borda[l[0][0]] += 1
    fica = np.ones(len(F), bool); novas = []; n = 0
    for i in np.unique(I):
        s = I == i
        if borda[s].sum() < razao * s.sum() or s.sum() > 200: continue
        E = arestas(F[s]); livres = {x for e, l in E.items() if len(l) == 1 for x in e}
        # aresta interna com as duas pontas na borda ganha ponto proprio, para frente e verso nao se confundirem
        corta = {e for e, l in E.items() if len(l) == 2 and e[0] in livres and e[1] in livres}
        V, G, W, _ = subdividir(V, F[s], W, lambda a, b: (min(a, b), max(a, b)) in corta, None)
        dentro = [v for v in np.unique(G) if v not in livres]; m = {v: len(V) + k for k, v in enumerate(dentro)}
        V = np.vstack([V, V[dentro]]); W = np.vstack([W, W[dentro]])
        novas += [G, np.array([[m.get(x, x) for x in f[::-1]] for f in G.tolist()])]; fica &= ~s; n += 1
    T = np.zeros(fica.sum(), bool)
    for k, x in enumerate(novas): T = np.concatenate([T, np.full(len(x), k % 2 == 1)])
    return V, np.vstack([F[fica]] + novas), W, T, n

def normais_vistas(V, F, T):
    """Normal por posicao, sem contar tampa nem verso: o sombreado em volta fica como no original."""
    _, g = np.unique(np.round(V, 6), axis=0, return_inverse=True); g = g.reshape(-1)
    n = g.max() + 1; P = np.zeros((n, 3)); P[g] = V
    N, fu, _ = normais(P, g[F[~T]]); q = np.ones(n)
    for k in range(3): np.minimum.at(q, g[F[~T][:, k]], (fu * N[g[F[~T][:, k]]]).sum(1))
    return N[g], q[g]


def por_normais(ob, V, F, T):
    N, _ = normais_vistas(V, F, T); fu = normais(V, F)[1]
    verso = (np.stack([(fu * N[F[:, k]]).sum(1) for k in range(3)]).max(0) < -.2) & T
    # tira de dois lados (cilio): volume quase nulo; sombreado suave dos dois lados, cada face com a normal do seu lado
    I = ilhas(len(V), F)[F[:, 0]]; area = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1) / 2; c = V[F].mean(1); tira = np.zeros(len(F), bool)
    for i in np.unique(I):
        s = I == i; o = V[F[s]].mean((0, 1)); vol = abs(np.einsum('ij,ij->', V[F[s][:, 0]] - o, np.cross(V[F[s][:, 1]] - o, V[F[s][:, 2]] - o))) / 6
        tira[s] = vol < .004 * area[s].sum() ** 1.5
    _, g = np.unique(np.round(V, 6), axis=0, return_inverse=True); g = g.reshape(-1); em = {}
    for f in np.nonzero(tira)[0]:
        for v in F[f]: em.setdefault(g[v], []).append(f)
    def suave(f, v):                        # so faces do mesmo lado: menos de 70 graus entre elas
        q = [x for x in em[g[v]] if fu[x] @ fu[f] > .34]; n = (fu[q] * area[q][:, None]).sum(0); return n / max(np.linalg.norm(n), 1e-12)
    if tira.any(): print('TIRAS de dois lados', len(np.unique(I[tira])), 'faces', int(tira.sum()))
    ob.data.normals_split_custom_set([tuple(suave(f, v) if tira[f] else -N[v] if verso[f] else fu[f] if T[f] else N[v]) for f in range(len(F)) for v in F[f]])


def limpar(V, F, W, dist=1e-6, minimo=6, verso=True):
    if dist: V, F, W = soldar(V, F, W, dist)
    F, v = orientar(F)
    V, F, W, t = abrir_nao_manifold(V, F, W, minimo)
    tiras, T = 0, np.zeros(len(F), bool)
    if verso: V, F, W, T, tiras = dobrar_tiras(V, F, W)
    F, v2 = orientar(F); v += v2
    F, ls, n = fechar(V, F)
    T = np.concatenate([T, np.ones(n, bool)]); V, F, W = compactar(V, F, W)
    return V, F, W, T, dict(viradas=v, tiras=tiras, lascas=t, furos=len(ls), tampas=n)


# ---------------------------------------------------------------- subdivisao
def subdividir(V, F, W, marca, curva, T=None):
    """Divide as arestas marcadas. O ponto novo segue a curva das normais (PN) onde `curva` permite."""
    T = np.zeros(len(F), bool) if T is None else T; N = normais_vistas(V, F, T)[0]; fu = normais(V, F)[1]
    E = arestas(F); meio = {}; nv, nw = [], []; tampa = lambda l: any(T[f] for f, _ in l)
    vinco = {}                              # quina que corre em curva (barra do casaco, gume)
    for (a, b), l in E.items():
        if len(l) == 2 and not tampa(l) and fu[l[0][0]] @ fu[l[1][0]] < .5: vinco.setdefault(a, []).append(b); vinco.setdefault(b, []).append(a)
    tang = {}
    for v, x in vinco.items():
        if len(x) == 2:
            i, j = V[v] - V[x[0]], V[x[1]] - V[v]; li, lj = np.linalg.norm(i), np.linalg.norm(j)
            if i @ j > .8 * li * lj: tang[v] = (x[0], (i / li * lj + j / lj * li) / (li + lj))
    for (a, b), l in E.items():
        if not marca(a, b): continue
        p, q = V[a], V[b]; m = (p + q) / 2
        if curva is None: meio[(a, b)] = len(V) + len(nv); nv.append(m); nw.append((W[a] + W[b]) / 2); continue        # reto
        k = min(curva[a], curva[b])
        if a in tang and b in tang and b in vinco[a]:
            e = q - p; L = np.linalg.norm(e); ta, tb = tang[a][1], tang[b][1]
            ta = ta * np.sign(ta @ e); tb = tb * np.sign(tb @ e); m = m + (ta - tb) * L / 8
        elif k > 0 and not tampa(l) and (len(l) < 2 or fu[l[0][0]] @ fu[l[1][0]] > .5):
            b1 = (2 * p + q - ((q - p) @ N[a]) * N[a]) / 3; b2 = (2 * q + p - ((p - q) @ N[b]) * N[b]) / 3
            d = (p + 3 * b1 + 3 * b2 + q) / 8 - m
            lim = .12 * np.linalg.norm(q - p); t = np.linalg.norm(d)
            m = m + d * k * min(1, lim / max(t, 1e-12))
        meio[(a, b)] = len(V) + len(nv); nv.append(m); nw.append((W[a] + W[b]) / 2)
    if not nv: return V, F, W, T
    V2 = np.vstack([V, nv]); out = []; de = []
    g = lambda i, j: meio.get((min(i, j), max(i, j)))
    for f, (a, b, c) in enumerate(F.tolist()):
        de += [f - 1] * (len(out) - len(de)); t = [(a, b, c), (b, c, a), (c, a, b)]; m = [g(a, b), g(b, c), g(c, a)]; k = sum(x is not None for x in m)
        if k == 0: out.append((a, b, c))
        elif k == 3: out += [(a, m[0], m[2]), (b, m[1], m[0]), (c, m[2], m[1]), tuple(m)]
        elif k == 1:
            for (i, j, l) in t:
                x = g(i, j)
                if x is not None: out += [(i, x, l), (x, j, l)]
        else:
            for (i, j, l) in t:
                if g(l, i) is None:
                    x, y = g(i, j), g(j, l); out.append((x, j, y))
                    if np.linalg.norm(V2[i] - V2[y]) < np.linalg.norm(V2[x] - V2[l]): out += [(i, x, y), (i, y, l)]
                    else: out += [(i, x, l), (x, y, l)]
    de += [len(F) - 1] * (len(out) - len(de))
    return V2, np.array(out), np.vstack([W, nw]), T[de]


def vizinhos(n, F):
    s = [set() for _ in range(n)]
    for a, b, c in F.tolist():
        s[a] |= {b, c}; s[b] |= {a, c}; s[c] |= {a, b}
    return [list(x) for x in s]


def alisar(X, viz, livre, passos, f=.5, V=None):
    """Media com os vizinhos, so nos vertices livres (mascara ou forca de 0 a 1)."""
    X = X.copy(); livre = np.asarray(livre, float); idx = np.nonzero(livre > 0)[0]
    A = np.concatenate([np.full(len(viz[i]), i) for i in idx]); B = np.concatenate([viz[i] for i in idx]).astype(int)
    w = np.ones(len(A)) if V is None else 1 / (np.linalg.norm(V[A] - V[B], axis=1) + 1e-5)        # com V, vizinho perto pesa mais
    q = np.bincount(A, w, minlength=len(X))[:, None]
    for _ in range(passos):
        S = np.zeros_like(X); np.add.at(S, A, X[B] * w[:, None])
        X[idx] += (S[idx] / q[idx] - X[idx]) * (f * livre[idx])[:, None]
    return X


# ---------------------------------------------------------------- render
def cena(rx, ry, cor='SINGLE', fundo=None):
    s = bpy.context.scene; s.render.engine = 'BLENDER_WORKBENCH'; s.render.resolution_x = rx; s.render.resolution_y = ry
    s.render.resolution_percentage = 100; s.view_settings.view_transform = 'Standard'
    sh = s.display.shading; sh.light = 'STUDIO'; sh.show_cavity = True; sh.cavity_type = 'WORLD'; sh.color_type = cor
    s.display.render_aa = '16'
    if fundo:
        s.world = s.world or bpy.data.worlds.new('w'); s.world.color = fundo; s.render.film_transparent = False
        sh.background_type = 'WORLD'
    cam = s.camera
    if not cam:
        cam = bpy.data.objects.new('camera', bpy.data.cameras.new('camera')); s.collection.objects.link(cam); s.camera = cam
    cam.data.clip_start = .001
    return s, cam


def foto(arq, d, centro, escala=None, fov=None, longe=6):
    s = bpy.context.scene; cam = s.camera; d = Vector(d).normalized()
    cam.location = Vector(centro) + d * longe; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    if fov: cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(fov)
    else: cam.data.type = 'ORTHO'; cam.data.ortho_scale = escala
    s.render.filepath = arq; bpy.ops.render.render(write_still=True)


def pixels(arq):
    im = bpy.data.images.load(arq, check_existing=False); w, h = im.size
    a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(h, w, 4)


def gravar(arq, a):
    h, w = a.shape[:2]; im = bpy.data.images.new('x', w, h, alpha=True); im.pixels.foreach_set(a.astype(np.float32).ravel())
    im.filepath_raw = arq; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)


def montar(arqs, colunas, destino, fator=1):
    """Folha de contato, da esquerda para a direita e de cima para baixo."""
    P = [pixels(a)[::fator, ::fator] for a in arqs]; h, w = P[0].shape[:2]; n = math.ceil(len(P) / colunas)
    T = np.ones((h * n, w * colunas, 4), np.float32)
    for i, p in enumerate(P):
        l, c = divmod(i, colunas); y = h * (n - 1 - l); T[y:y + h, c * w:(c + 1) * w] = p
    gravar(destino, T)
