"""Pintor em metros: cada pixel da textura sabe seu ponto na pose de repouso e recebe uma regiao. Cor e so uma troca de paleta.
Vistas: F frente (x, z), B costas (x, z), L lado esquerdo dela (y, z), R lado direito (y, z). x positivo = esquerda dela.
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from etapa3_uv import *
import mathutils.kdtree
VISTA = dict(F=(0, 2, (0, -1, 0)), B=(0, 2, (0, 1, 0)), L=(1, 2, (1, 0, 0)), R=(1, 2, (-1, 0, 0)))
hexa = lambda s: np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)]) / 255
# regiao: (cor, segunda cor para manchas e mechas, classe 0 fosco / 0,5 brilho / 1 aceso)
CORES = dict(pele=('dcab98', 'bd7a70', 0), labio=('b06068', '6c343c', 0), pelo=('1b141b', '1b141b', 0), olho=('e9dedd', 'a08c98', 0), iris=('8f8450', '5a5230', 0), pupila=('0d0a12', '0d0a12', 0), brilho=('ffffff', 'ffffff', 1), implante=('85504a', '85504a', 0),
    cabelo=('1a1921', '3d3c50', 0), conta=('c86bf2', 'c86bf2', 1), anel=('e8573a', 'e8573a', .5), brinco=('8fb2e6', 'c9dcff', .5),
    casaco=('41315a', '574079', 0), borda=('8f7bc4', '8f7bc4', 0), forro=('a83cb0', '7c2f98', 0), canelado=('6d2a72', '6d2a72', 0), braceira=('6a52b0', '8570cc', .5),
    traje=('2f2b3c', '433d56', 0), calca=('2f2b3c', '433d56', 0), luva=('26232c', '3d3947', 0), correia=('4e4545', '38302f', 0), metal=('a9adbd', '6d7080', .5), mochila=('736a6c', '564d50', 0), bolso=('51494a', '383133', 0),
    bota=('6650a8', '4d3c84', 0), sapato=('2b2833', '45404f', 0), sola=('8a72cc', '6a54a8', 0), luz=('dc7dff', 'dc7dff', 1), luzclara=('f3c9ff', 'f3c9ff', 1),
    lamina=('b9b4d6', '9a93c2', .5), fio=('f1eefc', 'f1eefc', .5), haste=('4d3f78', '3a2f5e', .5), nucleo=('5f4d96', '463873', .5), moldura=('241c3a', '241c3a', .5), encaixe=('e2492f', 'a82a22', .5), aco=('a9adc2', '777a92', .5), cabo=('44506e', '323b54', .5), punho=('1f1b26', '37313f', 0), anelv=('c93528', 'c93528', .5))
IDX = {n: i for i, n in enumerate(CORES)}
ESCOLHIDA = 'B'                                                 # opcao de casaco que vai para 4_cor.blend, ate o Renan decidir
OPCOES = dict(A=dict(casaco=('41315a', '4b3a67', 0), borda=('6a549a', '6a549a', 0)),
              B=dict(casaco=('7c5cd6', '5740a0', 0), borda=('a690f2', 'a690f2', 0)),
              C=dict(casaco=('41315a', '37294d', 0), borda=('b7a4ea', 'b7a4ea', 0)))


def ruido(p, seed=0):
    """Ruido suave 0..1 em pontos [n, d]."""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f); d = p.shape[1]; o = 0
    for k in range(2 ** d):
        b = np.array([(k >> j) & 1 for j in range(d)]); q = ((i + b) * np.array([374761393, 668265263, 2147483647][:d])).sum(1) + seed * 1274126177; q = (q ^ (q >> 13)) * 1103515245; q = ((q ^ (q >> 16)) & 0xffff) / 65535.
        o = o + q * np.prod(np.where(b, f, 1 - f), axis=1)
    return o


class Tela:
    def __init__(s, ob, inicial):
        s.ob = ob; me = ob.data; V = np.array([v.co for v in me.vertices]); F = np.array([p.vertices[:] for p in me.polygons]); s.T, B, _ = rasterizar(cantos(ob), cobre=.0); s.m = s.T >= 0; t, b = s.T[s.m], B[s.m]; N, fn, _ = normais(V, F); I = ilhas(len(V), F)
        s.P = (V[F[t]] * b[..., None]).sum(1); s.N = (N[F[t]] * b[..., None]).sum(1); s.N /= np.linalg.norm(s.N, axis=1, keepdims=True); s.G = fn[t]; k = b.argmax(1); vert = F[t, k]; s.C = I[vert]; s.V, s.F, s.I = V, F, I
        s.R = np.array([a.value for a in me.attributes['rotulo'].data])[vert] if 'rotulo' in me.attributes else np.zeros(len(t), int); s.reg = np.full(len(t), IDX[inicial], np.uint8); s.mix = np.zeros(len(t), np.float32)
    def rot(s, *n): return np.isin(s.R, [R_[x] for x in n])
    def peca(s, i): return s.C == s.I[i]
    def pinta(s, m, reg, mix=0): s.reg[m] = IDX[reg]; s.mix[m] = mix[m] if isinstance(mix, np.ndarray) else mix
    def _alvo(s, vista, pts, m, face, folga):
        a, b, d = VISTA[vista]; p = np.array(pts, float); k = (s.P[:, a] > p[:, 0].min() - folga) & (s.P[:, a] < p[:, 0].max() + folga) & (s.P[:, b] > p[:, 1].min() - folga) & (s.P[:, b] < p[:, 1].max() + folga) & (s.G @ np.array(d, float) > face)
        if m is not None: k &= m
        i = np.nonzero(k)[0]; return i, s.P[i][:, [a, b]], p
    def poli(s, vista, pts, reg, m=None, esp=False, face=.05, mix=0):
        i, q, p = s._alvo(vista, pts, m, face, 0); d = np.zeros(len(i), bool)
        for (x0, y0), (x1, y1) in zip(p, np.roll(p, -1, 0)):
            c = (y0 > q[:, 1]) != (y1 > q[:, 1])
            if y0 != y1: d ^= c & (q[:, 0] < (x1 - x0) * (q[:, 1] - y0) / (y1 - y0) + x0)
        s.reg[i[d]] = IDX[reg]; s.mix[i[d]] = mix
        if esp: s.poli(ESP.get(vista, vista), [(-x, y) if vista in 'FB' else (x, y) for x, y in pts], reg, m, False, face, mix)
    def linha(s, vista, pts, larg, reg, m=None, esp=False, face=.05, mix=0):
        i, q, p = s._alvo(vista, pts, m, face, np.max(larg)); d = np.full(len(i), 9.); L = np.broadcast_to(larg, len(p)).astype(float) / 2 if np.ndim(larg) else np.full(len(p), larg / 2)
        for j in range(len(p) - 1):
            a, v = p[j], p[j + 1] - p[j]; t = np.clip(((q - a) @ v) / max(v @ v, 1e-12), 0, 1); d = np.minimum(d, np.linalg.norm(q - a - t[:, None] * v, axis=1) - (L[j] + (L[j + 1] - L[j]) * t))
        s.reg[i[d < 0]] = IDX[reg]; s.mix[i[d < 0]] = mix
        if esp: s.linha(ESP.get(vista, vista), [(-x, y) if vista in 'FB' else (x, y) for x, y in pts], larg, reg, m, False, face, mix)
    def bola(s, vista, c, r, reg, m=None, esp=False, face=.05, mix=0): s.linha(vista, [c, (c[0] + 1e-5, c[1])], 2 * r, reg, m, esp, face, mix)
    def beira(s, reg_a, reg_b, larg, novo, m=None):
        """Faixa de largura fixa na regiao a, ao longo de onde ela encontra a regiao b na malha."""
        fr = np.zeros((len(s.F), len(CORES)), np.int32); np.add.at(fr, (s.T[s.m], s.reg), 1); g = fr.argmax(1); g[fr.sum(1) == 0] = -1; A, B = [np.isin(g, [IDX[n] for n in q]) for q in (reg_a, reg_b)]; pts = []
        ok = np.ones(len(s.F), bool) if m is None else np.bincount(s.T[s.m], m, len(s.F)) > 0
        for (a, b), l in arestas(s.F).items():
            if len(l) == 2:
                f, h = l[0][0], l[1][0]
                if ok[f] and ok[h] and ((A[f] and B[h]) or (A[h] and B[f])):
                    n = max(2, int(np.linalg.norm(s.V[a] - s.V[b]) / .003)); pts += [s.V[a] + (s.V[b] - s.V[a]) * k / n for k in range(n + 1)]
        kd = mathutils.kdtree.KDTree(len(pts)); [kd.insert(p, i) for i, p in enumerate(pts)]; kd.balance(); q = np.isin(s.reg, [IDX[n] for n in reg_a]) & (ok[s.T[s.m]] if m is None else m); i = np.nonzero(q)[0]
        k = np.array([kd.find(p)[2] < larg for p in s.P[i]], bool) if pts else np.zeros(0, bool); s.reg[i[k]] = IDX[novo]; s.mix[i[k]] = 0
    def imagem(s, troca=None):
        """Troca regiao por cor e espalha a borda das ilhas para o filtro nao puxar fundo."""
        pal = {**CORES, **(troca or {})}; c1 = np.array([[*hexa(pal[n][0]), pal[n][2]] for n in CORES]); c2 = np.array([[*hexa(pal[n][1]), pal[n][2]] for n in CORES]); a = np.zeros((LADO, LADO, 4), np.float32); a[s.m] = c1[s.reg] + (c2[s.reg] - c1[s.reg]) * s.mix[:, None]; ok = s.m.copy()
        for _ in range(8):
            for e in (0, 1):
                for d in (1, -1):
                    r = np.roll(ok, d, e); n = r & ~ok; a[n] = np.roll(a, d, e)[n]; ok |= r
        c = a[..., :3].copy(); w = s.m[..., None].astype(np.float32); num, den = c * w, w                # suaviza o serrilhado das bordas de cor
        for e in (0, 1): num = num * 2 + np.roll(num, 1, e) + np.roll(num, -1, e); den = den * 2 + np.roll(den, 1, e) + np.roll(den, -1, e)
        a[..., :3] = np.where(s.m[..., None], num / np.maximum(den, 1e-6), c); a[~ok, :3] = hexa('41315a'); return a


ESP = dict(L='R', R='L')
