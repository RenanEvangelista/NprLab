"""Etapa 5: mapa de pinceladas, a receita de Tools/bake_stroke_map.py so com numpy e o que vem no Blender.
... --python etapa5_pinceladas.py -- conferir   (criterio 13 no heroi atual, sem gravar nada em Assets)
... --python etapa5_pinceladas.py               (grava trabalho/stroke_map_heroina.png e stroke_map_machado.png)
Diferenca de metodo: cada pincelada procura seus pixels; o limite das 28 pinceladas mais proximas do original entra como raio, medido em blocos de 4 x 4 pixels.
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from etapa3_uv import *
import mathutils.kdtree
LARGURA, MINIMO, DETALHE, SEMENTE, ASPECTO, PASSOS, VIZINHAS = .046, .42, .62, 7, 2.6, 40, 28
norma = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def malha(ob):
    """Dados em metros no repouso. Normais e tangentes sao as dos cantos, as mesmas que vao no FBX."""
    me = ob.data; me.calc_tangents(uvmap=me.uv_layers.active.name); M = np.array(ob.matrix_world); R = norma(M[:3, :3].T).T; g = lambda c, a, k: (lambda x: (c.foreach_get(a, x), x)[1])(np.empty(len(c) * k, np.float32)).reshape(-1, k).astype(float); F = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', F); T = len(me.polygons)
    return dict(co=g(me.vertices, 'co', 3) @ M[:3, :3].T + M[:3, 3], tri=F.reshape(T, 3), vn=norma(g(me.vertices, 'normal', 3) @ R.T), cn=norma(g(me.loops, 'normal', 3) @ R.T).reshape(T, 3, 3), tan=(g(me.loops, 'tangent', 3) @ R.T).reshape(T, 3, 3), sinal=g(me.loops, 'bitangent_sign', 1).reshape(T, 3, 1), uv=cantos(ob))


def direcao(d):
    """Direcao da curvatura principal, alisada como tensor, e quanto cada vertice curva."""
    co, tri, vn = d['co'], d['tri'], d['vn']; P, N = co[tri], vn[tri]; fn = norma(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])); e = norma(P[:, 1] - P[:, 0]); f = np.cross(fn, e)
    E = np.stack([P[:, 1] - P[:, 0], P[:, 2] - P[:, 1], P[:, 0] - P[:, 2]], 1); dN = np.stack([N[:, 1] - N[:, 0], N[:, 2] - N[:, 1], N[:, 0] - N[:, 2]], 1); x, y = (E * e[:, None]).sum(-1), (E * f[:, None]).sum(-1); p, q = (dN * e[:, None]).sum(-1), (dN * f[:, None]).sum(-1)
    A = np.zeros((len(tri), 6, 3)); A[:, :3, 0] = x; A[:, :3, 1] = y; A[:, 3:, 1] = x; A[:, 3:, 2] = y; At = A.transpose(0, 2, 1); s = np.linalg.solve(At @ A + 1e-9 * np.eye(3), At @ np.concatenate([p, q], 1)[..., None])[..., 0]
    w, V = np.linalg.eigh(np.stack([np.stack([s[:, 0], s[:, 1]], 1), np.stack([s[:, 1], s[:, 2]], 1)], 1)); v = V[np.arange(len(s)), :, np.argsort(np.abs(w), 1)[:, 0]]; dr = v[:, :1] * e + v[:, 1:] * f
    conf = np.abs(np.abs(w[:, 0]) - np.abs(w[:, 1])) * np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1); T = np.zeros((len(co), 3, 3)); o3 = dr[:, :, None] * dr[:, None, :] * conf[:, None, None]
    for k in range(3): np.add.at(T, tri[:, k], o3)
    ed = np.unique(np.sort(np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]), 1), axis=0); I = np.eye(3) - vn[:, :, None] * vn[:, None, :]
    for _ in range(PASSOS):
        M = T.copy(); np.add.at(M, ed[:, 0], T[ed[:, 1]]); np.add.at(M, ed[:, 1], T[ed[:, 0]]); T = I @ M @ I; T /= np.maximum(np.trace(T, axis1=1, axis2=2), 1e-20)[:, None, None]
    kf = np.abs(w).max(1); kv = np.zeros(len(co)); c = np.zeros(len(co))
    for j in range(3): np.add.at(kv, tri[:, j], kf); np.add.at(c, tri[:, j], 1)
    kv /= np.maximum(c, 1)
    for _ in range(6):
        m = kv.copy(); c = np.ones(len(co))
        for a, b in ((0, 1), (1, 0)): np.add.at(m, ed[:, a], kv[ed[:, b]]); np.add.at(c, ed[:, a], 1)
        kv = m / c
    return np.linalg.eigh(T)[1][:, :, 2], kv


def sementes(d, campo, tam, passo, rng):
    """Centros das pinceladas, a distancia minima um do outro dentro da mesma peca."""
    P = d['co'][d['tri']]; ar = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) / 2; q = ar / tam[d['tri']].mean(1) ** 2; M = int(8 * q.sum() / passo ** 2); t = rng.choice(len(ar), M, p=q / q.sum()); r = np.sqrt(rng.random(M)); s = rng.random(M); w = np.stack([1 - r, r * (1 - s), r * s], 1)[:, :, None]
    p = (P[t] * w).sum(1); n = norma((d['cn'][t] * w).sum(1)); F = campo[d['tri'][t]]; F = F * np.sign((F * F[:, :1]).sum(-1, keepdims=True) + 1e-9); f = (F * w).sum(1); f = norma(f - (f * n).sum(1, keepdims=True) * n); z = (tam[d['tri'][t]] * w[..., 0]).sum(1); pt = d['peca'][d['tri'][t, 0]]
    kd = mathutils.kdtree.KDTree(M); [kd.insert(x, i) for i, x in enumerate(p.tolist())]; kd.balance(); viva = np.ones(M, bool); fica = []
    for i in range(M):
        if viva[i]:
            fica.append(i)
            for _, j, _ in kd.find_range(p[i], passo * .75 * z[i]):
                if pt[j] == pt[i]: viva[j] = False
    return p[fica], n[fica], f[fica], z[fica], pt[fica]


def carimbo(u, v, sid):
    h = lambda k: np.modf(np.abs(np.sin(k * 127.1 + sid * 311.7) * 43758.5453))[0]; b = v * 7 + 7; i = np.floor(b); fr = b - i; fr = fr * fr * (3 - 2 * fr); br = h(i) * (1 - fr) + h(i + 1) * fr
    c = np.clip((1 - np.abs(v) ** 2.5 - np.abs(u * (1 + .35 * (br - .5) * np.sign(u))) ** 4) * 6, 0, 1); return c, c * (.45 + .55 * br)


def raio_vizinhas(p, m, sp):
    """Distancia a 28a pincelada mais proxima, contando todas as pecas, como no original."""
    N = m.shape[0]; y, x = np.nonzero(m); b = (y // 4) * N + x // 4; u, prim, inv = np.unique(b, return_index=True, return_inverse=True); kd = mathutils.kdtree.KDTree(len(sp)); [kd.insert(q, i) for i, q in enumerate(sp.tolist())]; kd.balance(); k = min(VIZINHAS, len(sp))
    return np.array([kd.find_n(q, k)[-1][2] for q in p[prim].tolist()])[inv]

def pintar(p, n, peca, sem, L, W, rng, raio):
    """Pinceladas largas primeiro e detalhe por cima; vale a ultima que cobre o pixel."""
    sp, sn, sf, z0, spt = sem; M = len(sp); ordem = np.argsort(-z0 * (1 + .6 * rng.random(M))); sid = ((rng.permutation(M) + .5) / M).astype(np.float32); jit = rng.random((M, 2)) - .5; a = jit[:, :1] * .7; sb = np.cross(sn, sf); sf = np.cos(a) * sf + np.sin(a) * sb; sb = np.cross(sn, sf); sz = z0 * (1 + .5 * jit[:, 1])
    cel = .03; o = p.min(0) - 1e-4; g = ((p - o) / cel).astype(np.int64); dim = g.max(0) + 1; ch = (g[:, 0] * dim[1] + g[:, 1]) * dim[2] + g[:, 2]; so = np.argsort(ch); cs = ch[so]; oi = np.full(len(p), -1, np.int32); oh = np.zeros(len(p), np.float32)
    for k in ordem:
        lo = np.maximum(((sp[k] - o - np.abs(sf[k]) * L * sz[k] * 1.3 - np.abs(sb[k]) * W * sz[k] - np.abs(sn[k]) * L) / cel).astype(int), 0); hi = np.minimum(((sp[k] - o + np.abs(sf[k]) * L * sz[k] * 1.3 + np.abs(sb[k]) * W * sz[k] + np.abs(sn[k]) * L) / cel).astype(int), dim - 1); X, Y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1), indexing='ij'); base = (X.ravel() * dim[1] + Y.ravel()) * dim[2]
        i0, i1 = np.searchsorted(cs, base + lo[2]), np.searchsorted(cs, base + hi[2], side='right'); F = [so[a:b] for a, b in zip(i0, i1) if b > a]
        if not F: continue
        i = np.concatenate(F); i = i[(peca[i] == spt[k])]; dl = p[i] - sp[k]; u, v = dl @ sf[k] / (L * sz[k]), dl @ sb[k] / (W * sz[k]); q = (np.abs(v) < 1) & (np.abs(u) < 1.3) & (n[i] @ sn[k] > .35) & (np.linalg.norm(dl, axis=1) <= raio[i] + 1e-6); i = i[q]; c, h = carimbo(u[q], v[q], sid[k]); q = c > .5; oi[i[q]] = k; oh[i[q]] = h[q]
    return oi, oh, sid


def assar(d, N=LADO):
    rng = np.random.default_rng(SEMENTE); T, B, _ = rasterizar(d['uv'], N); m = T >= 0; t, b = T[m], B[m][..., None]; campo, curva = direcao(d); d['peca'] = ilhas(len(d['co']), d['tri']); tam = np.clip(DETALHE / np.maximum(curva * LARGURA, 1e-6), MINIMO, 1); sem = sementes(d, campo, tam, LARGURA * .62, rng)
    p = (d['co'][d['tri'][t]] * b).sum(1); n = norma((d['cn'][t] * b).sum(1)); i, h, sid = pintar(p, n, d['peca'][d['tri'][t, 0]], sem, LARGURA * ASPECTO / 2, LARGURA / 2, rng, raio_vizinhas(p, m, sem[0])); sn = np.where(i[:, None] >= 0, sem[1][i], n)
    ta = (d['tan'][t] * b).sum(1); ta = norma(ta - (ta * n).sum(1, keepdims=True) * n); bt = np.cross(n, ta) * np.sign((d['sinal'][t] * b).sum(1)); img = np.zeros((N, N, 4), np.float32); img[..., :2] = .5; img[m] = np.c_[(sn * ta).sum(1) * .5 + .5, (sn * bt).sum(1) * .5 + .5, h, np.where(i >= 0, sid[i], .5)]; ok = m.copy()
    for _ in range(8):
        for e in (0, 1):
            for s in (1, -1): r = np.roll(ok, s, e); q = r & ~ok; img[q] = np.roll(img, s, e)[q]; ok |= r
    return img, m, dict(pinceladas=len(sem[0]), cobertura=float((i >= 0).mean()), p95=float(np.degrees(np.arccos(np.clip(np.percentile((sn * n).sum(1), 5), -1, 1)))))


# rotulo: (passos de alisamento, quanto fica da pincelada). O resto usa (6, .6).
SUAVE = dict(cabeca=(10, .10), cabelo=(30, .15), bracoE=(30, .12), bracoD=(30, .12), pernas=(26, .12), corpo=(20, .25), gola=(14, .25), mochila=(20, .15))


def acalmar(img, d, rotulo):
    """So heroina: leva a normal da pincelada para perto da forma larga, para luz, contraluz e pontilhado cairem em massas. Altura e id ficam; no rosto a altura vai ao neutro (0,6)."""
    co, tri, vn = d['co'], d['tri'], d['vn']; N = img.shape[0]; T, B, _ = rasterizar(d['uv'], N); m = T >= 0; t, b = T[m], B[m][..., None]; passos = np.full(len(co), 6); fica = np.full(len(co), .6)
    for n, (p, f) in SUAVE.items(): s = rotulo == R_[n]; passos[s] = p; fica[s] = f
    ed = np.unique(np.sort(np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]), 1), axis=0); larga = vn.copy()
    for k in range(passos.max()):
        M = larga.copy()
        for i in range(3): M[:, i] += np.bincount(ed[:, 0], larga[ed[:, 1], i], len(co)) + np.bincount(ed[:, 1], larga[ed[:, 0], i], len(co))
        larga = np.where((k < passos)[:, None], norma(M), larga)
    r = (rotulo == R_['cabeca']) & (co[:, 1] < -.05); larga[r] = norma(larga[r] * [2., 1, .5])                # rosto: a passagem de luz para sombra vira uma faixa vertical estreita
    n = norma((d['cn'][t] * b).sum(1)); ta = (d['tan'][t] * b).sum(1); ta = norma(ta - (ta * n).sum(1, keepdims=True) * n); bt = np.cross(n, ta) * np.sign((d['sinal'][t] * b).sum(1)); xy = img[m][:, :2] * 2 - 1; s = xy[:, :1] * ta + xy[:, 1:] * bt + np.sqrt(np.maximum(1 - (xy ** 2).sum(1, keepdims=True), 0)) * n
    f = (fica[tri[t]] * b[..., 0]).sum(1, keepdims=True); q = norma(norma((larga[tri[t]] * b).sum(1)) * (1 - f) + s * f); z = (q * n).sum(1, keepdims=True); q = norma(q + n * np.maximum(.3 - z, 0)); o = img[m]; o[:, 0] = (q * ta).sum(1) * .5 + .5; o[:, 1] = (q * bt).sum(1) * .5 + .5
    cab = (rotulo[tri[t, 0]] == R_['cabeca']) & (o[:, 2] > .02); o[cab, 2] = .6 + (o[cab, 2] - .6) * .2; img[m] = o; ok = m.copy()
    for _ in range(8):
        for e in (0, 1):
            for s in (1, -1): r = np.roll(ok, s, e); q = r & ~ok; img[q] = np.roll(img, s, e)[q]; ok |= r
    return img


def ler_mapa(img, m):
    """As duas medidas do criterio 13 tiradas so da imagem, para comparar mapas pela mesma regua."""
    a = img[m]; xy = a[:, :2] * 2 - 1; return dict(cobertura=float((a[:, 2] > .02).mean()), p95=float(np.degrees(np.arcsin(np.clip(np.percentile(np.linalg.norm(xy, axis=1), 95), 0, 1)))))


if __name__ == '__main__':
    if 'conferir' in sys.argv:
        art = os.path.join(RAIZ, 'Assets', 'NprLab', 'Art', 'Hero'); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.wm.fbx_import(filepath=os.path.join(art, 'mesh.fbx'))
        for o in bpy.data.objects:
            if o.type == 'ARMATURE': o.data.pose_position = 'REST'
        bpy.context.view_layer.update(); ob = [o for o in bpy.data.objects if o.type == 'MESH']; print('malhas', [(o.name, len(o.data.polygons), [u.name for u in o.data.uv_layers]) for o in ob]); d = malha(ob[0]); print('altura', np.ptp(d['co'], axis=0)); img, m, r = assar(d); print('direto', r); gravar(os.path.join(TMP, 'pinc_heroi.png'), img)
        A, B = ler_mapa(pixels(os.path.join(art, 'stroke_map.png')), m), ler_mapa(pixels(os.path.join(TMP, 'pinc_heroi.png')), m); print('atual', A, '\nadaptado', B)
        dif = {k: abs(B[k] / A[k] - 1) * 100 for k in A}; ok = max(dif.values()) <= 5; print('PASSA' if ok else 'FALHA', '13 no heroi atual: diferenca em %', dif); sys.exit(0 if ok else 1)
    bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '4_cor.blend')); bpy.data.objects['heroina_rig'].data.pose_position = 'REST'; bpy.context.view_layer.update(); ruim = 0
    for n in ('heroina', 'machado'):
        d = malha(bpy.data.objects[n]); img, m, r = assar(d); img = acalmar(img, d, np.array([v.value for v in bpy.data.objects[n].data.attributes['rotulo'].data])) if n == 'heroina' else img; a = os.path.join(TRAB, f'stroke_map_{n}.png'); gravar(a, img); v = ler_mapa(pixels(a), m); ok = min(r['cobertura'], v['cobertura']) >= .99; ruim += not ok; print('PASSA' if ok else 'FALHA', '13', n, r, 'lido do arquivo', v)
    sys.exit(3 if ruim else 0)                                      # 3: criterio nao cumprido, mapa gravado; 1: erro