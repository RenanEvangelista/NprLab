"""Etapa 3: UV de uma folha para ela e outra para o machado. Le trabalho/2_rig.blend e salva trabalho/3_uv.blend.
blender -b --factory-startup --disable-autoexec --python Tools/source/heroine/etapa3_uv.py
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comum import *
from etapa2_rig import R_
LADO = 2048


def rasterizar(uv, N=LADO, cobre=0.):
    """uv [faces,3,2] em 0..1. Devolve por pixel: face, pesos dos 3 cantos e quantas faces caem ali (linha 0 = v 0)."""
    T = np.full((N, N), -1, np.int32); B = np.zeros((N, N, 3), np.float32); C = np.zeros((N, N), np.uint8); P = uv * N - .5
    for f, (a, b, c) in enumerate(P):
        x0, y0 = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)), 0).astype(int); x1, y1 = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)), N - 1).astype(int)
        d = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if x1 < x0 or y1 < y0 or abs(d) < 1e-9: continue
        X = np.arange(x0, x1 + 1)[None]; Y = np.arange(y0, y1 + 1)[:, None]
        v = ((X - a[0]) * (c[1] - a[1]) - (Y - a[1]) * (c[0] - a[0])) / d; w = ((b[0] - a[0]) * (Y - a[1]) - (b[1] - a[1]) * (X - a[0])) / d; u = 1 - v - w
        m = (u > -cobre) & (v > -cobre) & (w >= -cobre)
        if m.any(): s = np.s_[y0:y1 + 1, x0:x1 + 1]; T[s][m] = f; C[s][m] += 1; B[s][m] = np.stack([u, v, w], -1)[m]
    return T, B, C


def cantos(ob):
    uv = np.empty(len(ob.data.loops) * 2, np.float32); ob.data.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    return np.array([uv[list(p.loop_indices)] for p in ob.data.polygons], np.float64)


def pecas(V, F, cone, menor):
    """Agrupa faces vizinhas cuja direcao cabe num cone; depois junta as pecas pequenas a vizinha com mais borda em comum."""
    _, N, _ = normais(V, F); A = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1); E = [(l[0][0], l[1][0], np.linalg.norm(V[a] - V[b])) for (a, b), l in arestas(F).items() if len(l) == 2]
    viz = [[] for _ in F]
    for a, b, c in E: viz[a].append((b, c)); viz[b].append((a, c))
    G = np.full(len(F), -1); n = 0
    for s in np.argsort(-A):
        if G[s] >= 0: continue
        m = N[s] * A[s]; h = [(0., s)]; G[s] = n; h = [(1 - N[s] @ N[b], b) for b, _ in viz[s] if G[b] < 0]; heapq.heapify(h)
        while h:
            _, f = heapq.heappop(h); d = m / np.linalg.norm(m)
            if G[f] >= 0 or N[f] @ d < cone: continue
            G[f] = n; m = m + N[f] * A[f]
            for b, _ in viz[f]:
                if G[b] < 0: heapq.heappush(h, (1 - N[b] @ d, b))
        n += 1
    for lim in (menor // 4, menor, menor):
        q = np.bincount(G, minlength=n); med = np.zeros((n, 3)); np.add.at(med, G, N * A[:, None]); borda = {}
        for a, b, c in E:
            if G[a] != G[b]: borda.setdefault(G[a], {}); borda.setdefault(G[b], {}); borda[G[a]][G[b]] = borda[G[a]].get(G[b], 0) + c; borda[G[b]][G[a]] = borda[G[b]].get(G[a], 0) + c
        novo = np.arange(n); usado = set()
        for g in np.argsort(q):
            if q[g] == 0 or q[g] >= lim or g not in borda or g in usado: continue
            for k, _ in sorted(borda[g].items(), key=lambda x: -x[1] * (1.2 + med[g] @ med[x[0]] / max(np.linalg.norm(med[g]) * np.linalg.norm(med[x[0]]), 1e-12))):
                if novo[k] == k and k != g: novo[g] = k; usado.add(k); break
        G = novo[G]
    return G


def abrir(ob, escala, cone, menor, margem):
    """Corta em pecas, abre cada uma, da mais pixels as faces pedidas e empacota tudo na folha."""
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; me = ob.data
    if not me.uv_layers: me.uv_layers.new(name='UVMap')
    V = np.array([v.co for v in me.vertices]); F = np.array([p.vertices[:] for p in me.polygons]); G = pecas(V, F, cone, menor); ar = arestas(F)

    def desdobrar(G):
        corte = {e for e, l in ar.items() if len(l) != 2 or G[l[0][0]] != G[l[1][0]]}
        for e in me.edges: e.use_seam = tuple(sorted(e.vertices)) in corte
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED', fill_holes=False, margin=.001); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT'); return cantos(ob)
    a3 = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1) / 2; N = normais(V, F)[1]
    for volta in range(4):                                     # peca que se dobra sobre si ou estica demais e partida ao meio
        uv = desdobrar(G); d = uv[:, 1:] - uv[:, :1]; s2 = (d[:, 0, 0] * d[:, 1, 1] - d[:, 0, 1] * d[:, 1, 0]) / 2; n = G.max() + 1; ruins = 0
        for g in np.unique(G):
            s = np.nonzero(G == g)[0]; sinal = np.sign(s2[s].sum()) or 1; k = abs(s2[s]).sum() / a3[s].sum(); r = s2[s] * sinal / np.maximum(a3[s] * k, 1e-15); c = uv[s] - uv[s].min((0, 1)); c /= max(np.ptp(uv[s][..., 0]), np.ptp(uv[s][..., 1]), 1e-9)
            C = rasterizar(c, 160)[2]; ruim = (C > 1).sum() > .012 * (C > 0).sum() or a3[s][(r < .12) | (r > 7)].sum() > .04 * a3[s].sum()
            if ruim and len(s) > 3:
                P = V[F[s]].mean(1) if volta % 2 else N[s] * .1 + V[F[s]].mean(1); P = P - P.mean(0); e = np.linalg.svd(P, full_matrices=False)[2][0]; m = P @ e > np.median(P @ e); G[s[m]] = n; n += 1; ruins += 1
        print('  volta', volta, 'pecas', len(np.unique(G)), 'partidas', ruins)
        if not ruins: break
    uv = desdobrar(G)    # ilhas pela ligacao dos cantos em UV
    u = Uniao(len(F)); viz = {}
    for f in range(len(F)):
        for k in range(3):
            a, b = F[f, k], F[f, (k + 1) % 3]; ka, kb = tuple(uv[f, k].round(5)), tuple(uv[f, (k + 1) % 3].round(5)); ch = (a, b, ka, kb) if a < b else (b, a, kb, ka)
            if ch in viz: u.une(f, viz[ch])
            else: viz[ch] = f
    I = np.array([u.acha(f) for f in range(len(F))]); esc = np.ones(len(F))
    for i in np.unique(I):
        s = I == i; e = np.average(escala[s]); esc[s] = e; c = uv[s].mean((0, 1)); uv[s] = c + (uv[s] - c) * e
    fl = np.empty((len(ob.data.loops), 2), np.float32)
    for f, p in enumerate(ob.data.polygons): fl[list(p.loop_indices)] = uv[f]
    ob.data.uv_layers.active.data.foreach_set('uv', fl.ravel())
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=margem, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
    return len(np.unique(I))


def medir(ob, rosto=None):
    uv = cantos(ob); V = np.array([v.co for v in ob.data.vertices]); F = np.array([p.vertices[:] for p in ob.data.polygons]); T, _, C = rasterizar(uv)
    a3 = np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1) / 2; d = uv[:, 1:] - uv[:, :1]; a2 = abs(d[:, 0, 0] * d[:, 1, 1] - d[:, 0, 1] * d[:, 1, 0]) / 2
    r = dict(uso=(C > 0).mean(), sobra=(C > 1).sum() / (C > 0).sum(), dentro=bool(uv.min() >= 0 and uv.max() <= 1), px_m=math.sqrt(a2.sum() / a3.sum()) * LADO)
    if rosto is not None: r['rosto'] = math.sqrt(a2[rosto].sum() / a3[rosto].sum()) * LADO / r['px_m']
    return r


def faces_rosto(ob):
    R = np.array([a.value for a in ob.data.attributes['rotulo'].data]); V = np.array([v.co for v in ob.data.vertices]); F = np.array([p.vertices[:] for p in ob.data.polygons]); c = V[F].mean(1)
    return (R[F] == R_['cabeca']).all(1) & (c[:, 1] < -.055) & (c[:, 2] > 1.46)


if __name__ == '__main__':
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '2_rig.blend')); ob, ax = bpy.data.objects['heroina'], bpy.data.objects['machado']; r = faces_rosto(ob)
    V = np.array([v.co for v in ob.data.vertices]); F = np.array([p.vertices[:] for p in ob.data.polygons]); c = V[F].mean(1); R = np.array([a.value for a in ob.data.attributes['rotulo'].data])
    n = abrir(ob, np.where(r, 2.45, 1.), .45, 60, .0018); print('HEROINA ilhas', n, medir(ob, r))
    n = abrir(ax, np.ones(len(ax.data.polygons)), .45, 12, .003); print('MACHADO ilhas', n, medir(ax))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(TRAB, '3_uv.blend'), check_existing=False)
