"""Previa sem Unity: desenha a malha em numpy com a rampa, o contraluz e o contorno do VerseCore.hlsl. Usado nas imagens 3 a 6."""
from comum import *


def olhar(alvo, d, longe):
    d = np.array(d, float); d /= np.linalg.norm(d); x = np.cross([0, 0, 1.], d); x /= np.linalg.norm(x); return np.array(alvo, float) + d * longe, np.array([x, np.cross(d, x), d])


def projetar(P, cam, w, h, fov=None, escala=None):
    o, M = cam; q = (P - o) @ M.T; z = -q[:, 2]; f = h / 2 / math.tan(math.radians(fov) / 2) if fov else w / escala; k = f / z if fov else np.full(len(P), f)
    return np.c_[q[:, 0] * k + w / 2 - .5, q[:, 1] * k + h / 2 - .5, z]


def zbuffer(S, F, w, h, costas=True):
    """Face visivel e pesos por pixel. Linha 0 embaixo."""
    Z = np.full((h, w), 1e9, np.float32); T = np.full((h, w), -1, np.int32); B = np.zeros((h, w, 3), np.float32); A, C, D = S[F[:, 0]], S[F[:, 1]], S[F[:, 2]]
    det = (C[:, 0] - A[:, 0]) * (D[:, 1] - A[:, 1]) - (C[:, 1] - A[:, 1]) * (D[:, 0] - A[:, 0]); lo = np.floor(np.minimum(np.minimum(A, C), D)[:, :2]).astype(int) ; hi = np.ceil(np.maximum(np.maximum(A, C), D)[:, :2]).astype(int); lo = np.maximum(lo, 0); hi = np.minimum(hi, [w - 1, h - 1])
    for f in np.nonzero((det > 1e-6) & (hi >= lo).all(1))[0]:
        a, c, d = A[f], C[f], D[f]; x0, y0 = lo[f]; x1, y1 = hi[f]; X = np.arange(x0, x1 + 1)[None] - a[0]; Y = np.arange(y0, y1 + 1)[:, None] - a[1]
        v = (X * (d[1] - a[1]) - Y * (d[0] - a[0])) / det[f]; u = ((c[0] - a[0]) * Y - (c[1] - a[1]) * X) / det[f]; t = 1 - u - v; z = t * a[2] + v * c[2] + u * d[2]; s = np.s_[y0:y1 + 1, x0:x1 + 1]
        m = (t >= 0) & (v >= 0) & (u >= 0) & (z < Z[s])
        if m.any(): Z[s][m] = z[m]; T[s][m] = f; B[s][m] = np.stack([t, v, u], -1)[m]
    return Z, T, B


def amostra(tex, uv):
    n = tex.shape[0]; p = np.clip(uv * n - .5, 0, n - 1.001); i = p.astype(int); f = (p - i)[:, :, None]; x, y = i[:, 0], i[:, 1]
    return (tex[y, x] * (1 - f[:, 0]) + tex[y, x + 1] * f[:, 0]) * (1 - f[:, 1]) + (tex[y + 1, x] * (1 - f[:, 0]) + tex[y + 1, x + 1] * f[:, 0]) * f[:, 1]


def menor(tex): return (tex[::2, ::2] + tex[1::2, ::2] + tex[::2, 1::2] + tex[1::2, 1::2]) / 4


def passo(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def tinta(alb, cls, n, v, L, R, sombra):
    """VerseHero sem pontilhado, hachura nem mapa de pinceladas (a etapa 5 ainda nao existe)."""
    k = np.clip(np.minimum(n @ L * .5 + .5, .30 + .70 * sombra), 0, 1); r = np.array([.30, .17, .62]) + np.clip(k / .34, 0, 1)[:, None] * (np.array([.40, .20, .72]) - [.30, .17, .62])
    for a, b, c in ((.34, .18, (.74, .34, .78)), (.52, .12, (1.02, .92, 1.)), (.64, .31, (1.28, 1.24, 1.12))): r = r + np.clip((k - a) / b, 0, 1)[:, None] * (np.array(c) - r)
    c = alb * r + (np.clip(-n[:, 2] * .5 + .35, 0, 1) * np.clip(1 - k * 1.4, 0, 1))[:, None] * [.30, .05, .20]
    br = np.clip(n @ R, 0, 1) * np.clip(1.12 - (n * v).sum(1), 0, 1); c = c + (passo(.24, .34, br) * .92)[:, None] * (np.array([1, .561, .290]) * 1.12 - c); c = c + (passo(.5, .62, br) * .85)[:, None] * (np.array([1, .941, .71]) - c)
    h = L + v; h /= np.linalg.norm(h, axis=1, keepdims=True); g = (cls > .25) & (cls < .75); c = c + (passo(.955, .972, (n * h).sum(1)) * g * sombra * .75)[:, None] * (np.clip(alb * 1.2 + .45, 0, 1.2) - c)
    c = np.where((cls >= .75)[:, None], alb * 1.12, c); return np.clip(c / (1 + np.maximum(c - .85, 0) * .55), 0, 1)


def desenhar(corpos, w, h, cam, fov=None, escala=None, L=None, R=None, traco=1.6, amostras=2, luz=True):
    """corpos: lista de (P, N, F, uv por canto, textura rgba). Devolve rgba com fundo transparente."""
    w, h = w * amostras, h * amostras; n0 = 0; Ps, Fs, Q = [], [], []
    for i, (P, N, F, uv, tex) in enumerate(corpos): Ps.append(P); Fs.append(F + n0); Q.append(np.full(len(F), i)); n0 += len(P)
    P, F, Q = np.concatenate(Ps), np.concatenate(Fs), np.concatenate(Q); N = np.concatenate([c[1] for c in corpos]); U = np.concatenate([c[3] for c in corpos]); S = projetar(P, cam, w, h, fov, escala); Z, T, B = zbuffer(S, F, w, h)
    m = T >= 0; t, b = T[m], B[m]
    if fov: b = b / S[F[t], 2]; b /= b.sum(1, keepdims=True)
    pos = (P[F[t]] * b[..., None]).sum(1); n = (N[F[t]] * b[..., None]).sum(1); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); uv = (U[t] * b[..., None]).sum(1); a = np.zeros((len(t), 4), np.float32)
    dens = (h / 2 / math.tan(math.radians(fov) / 2) / np.median(Z[m])) if fov else w / escala
    for i, c in enumerate(corpos):
        tex = c[4]; s = Q[t] == i
        for _ in range(int(max(0, round(math.log2(max(700 / dens, 1)))))): tex = menor(tex)
        if s.any(): a[s] = amostra(tex, uv[s])
    out = np.zeros((h, w, 4), np.float32)
    if luz:
        L = np.array(L, float) / np.linalg.norm(L); R = np.array(R, float) / np.linalg.norm(R); v = cam[0] - pos if fov else np.broadcast_to(cam[1][2], pos.shape); v = v / np.linalg.norm(v, axis=1, keepdims=True)
        cl = olhar(P.mean(0), L, 5); e = np.ptp(P @ cl[1][:2].T, 0).max() * 1.05; meio = P @ cl[1].T; cl = (cl[0] + cl[1][0] * ((meio[:, 0].max() + meio[:, 0].min()) / 2 - cl[0] @ cl[1][0]) + cl[1][1] * ((meio[:, 1].max() + meio[:, 1].min()) / 2 - cl[0] @ cl[1][1]), cl[1])
        Ls = 900; zl = zbuffer(projetar(P, cl, Ls, Ls, escala=e), F, Ls, Ls)[0]; q = projetar(pos + n * .008, cl, Ls, Ls, escala=e); i = np.clip(q[:, :2].round().astype(int), 0, Ls - 1); sombra = np.zeros(len(q))
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)): sombra += q[:, 2] < zl[np.clip(i[:, 1] + dy, 0, Ls - 1), np.clip(i[:, 0] + dx, 0, Ls - 1)] + .012
        out[m, :3] = tinta(a[:, :3], a[:, 3], n, v, L, R, sombra / 5)
    else: out[m, :3] = a[:, :3]
    out[m, 3] = 1
    if traco:                                                   # contorno: borda da silhueta e degraus de profundidade
        r = max(1, round(traco * amostras)); zz = np.where(m, Z, 1e3); mn = zz.copy()
        for _ in range(r):
            for eixo in (0, 1):
                for s in (1, -1): mn = np.minimum(mn, np.roll(mn, s, eixo))
        fora = (~m) & (mn < 900); dentro = m & (zz - mn > .035)
        c = 2 * r + 2; vale = np.zeros_like(m); vale[c:-c, c:-c] = True; fora &= vale; dentro &= vale; ink = np.array([.055, .03, .16]); out[fora, :3] = ink; out[fora, 3] = 1; out[dentro, :3] = ink
    out[..., :3] *= out[..., 3:4]
    for _ in range(int(math.log2(amostras))): out = menor(out)
    out[..., :3] /= np.maximum(out[..., 3:4], 1e-6); return out


def compor(fundo, frente, x=0, y=0):
    x, y = int(x), int(y); h, w = frente.shape[:2]; H, W = fundo.shape[:2]; x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H); f = frente[y0 - y:y1 - y, x0 - x:x1 - x]; s = np.s_[y0:y1, x0:x1]; fundo[s][..., :3] = fundo[s][..., :3] * (1 - f[..., 3:4]) + f[..., :3] * f[..., 3:4]; return fundo
