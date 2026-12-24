"""Ferramentas de modelagem dos conceitos: cascas de roupa, mechas, tubos, decalques do rosto e chapas do machado."""
import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import tessellate_polygon

from corpo import EIXO, FACE, GROSSO, PUNHO, norm, relaxa

PELE, CLARO, MEDIO, ESCURO, ACENTO = 1, 2, 3, 4, 5        # indices da paleta de 5 cores
CORPO, ROSTO, CABELO, ROUPA, CALCA, BOTA, MACHADO, GOLA, TRACO = 1, 2, 3, 4, 5, 6, 7, 8, 9   # regioes, usadas na conferencia


def curva(pts, n):
    """Catmull-Rom reamostrada em n pontos."""
    P = np.asarray(pts, float); P = np.concatenate([[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]); o = []
    for t in np.linspace(0, len(P) - 3 - 1e-6, n):
        i = int(t); f = t - i; a, b, c, d = P[i:i + 4]
        o.append(.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return np.array(o)


def varre(P, rx, ry, frente, n=10):
    """Tubo de secao eliptica ao longo de P. 'frente' orienta o lado fino. Devolve vertices e faces."""
    P = np.asarray(P, float); m = len(P); rx, ry = np.broadcast_to(rx, m), np.broadcast_to(ry, m); T = norm(np.gradient(P, axis=0)); f = norm(frente); X = []
    for i in range(m):
        s = norm(np.cross(T[i], f)); f = norm(np.cross(s, T[i])); a = np.linspace(0, 2 * np.pi, n, endpoint=False)
        X.append(P[i] + np.cos(a)[:, None] * s * rx[i] + np.sin(a)[:, None] * f * ry[i])
    F = [[i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k] for i in range(m - 1) for k in range(n)]
    return np.concatenate(X), F + [list(range(n))[::-1], [(m - 1) * n + k for k in range(n)]]


class Cena:
    def __init__(self, c, p):
        self.c, self.p, self.objs = c, p, []
        self.bvh = BVHTree.FromPolygons([Vector(v) for v in c.V], [list(map(int, t)) for t in c.tri])
        self.cranio = np.array([0, c.olhos['l'][1] + .072, c.olhos['l'][2] + .028])

    # -- criacao
    def malha(self, X, F, mat, reg, liso=True, mods=()):
        me = bpy.data.meshes.new('p'); me.from_pydata(np.asarray(X).tolist(), [], [list(map(int, f)) for f in F]); me.validate()
        for k in ([mat] if np.isscalar(mat) else range(1, 6)):
            nome = 'paleta%d' % k; m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.pass_index = k; me.materials.append(m)
        if not np.isscalar(mat): me.polygons.foreach_set('material_index', (np.asarray(mat) - 1).astype(np.int32))
        o = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(o); o.pass_index = reg
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        if liso: me.shade_smooth()
        for tipo, kw in mods:
            m = o.modifiers.new(tipo, tipo)
            for k, v in kw.items(): setattr(m, k, v)
        self.objs.append(o); return o

    def veste(self, X, F, mat, reg, sel=None, osso=None, **kw):
        """Peca modelada em repouso: segue a pose pelos pesos do corpo mais proximo ou por um osso so."""
        X = np.asarray(X, float); W = self.c.rigido(osso, len(X)) if osso else self.pesos(X, sel)
        return self.malha(self.p.pele(X, W), F, mat, reg, **kw)

    def pesos(self, X, sel=None, k=4):
        idx = self.c.usados if sel is None else np.nonzero(sel & np.isin(np.arange(len(sel)), self.c.usados))[0]; o = []
        for x in np.array_split(X, max(1, len(X) // 300)):
            d = ((x[:, None] - self.c.V[idx][None]) ** 2).sum(-1); q = np.argpartition(d, k, 1)[:, :k]; w = 1 / (np.take_along_axis(d, q, 1) + 1e-6)
            o.append((self.c.W[idx[q]] * (w / w.sum(1, keepdims=True))[..., None]).sum(1))
        return np.concatenate(o)

    # -- corpo e roupa
    def corpo(self, sel, mat, reg):
        """Mostra so as faces do corpo cujos vertices estao todos em sel."""
        F = [f for f in self.c.faces if sel[f].all()]; u, inv = np.unique(np.concatenate(F), return_inverse=True); q = np.split(inv, np.cumsum([len(f) for f in F])[:-1])
        return self.malha(self.p.pele(self.c.V[u], self.c.W[u]), q, mat, reg, mods=[('SUBSURF', dict(levels=1, render_levels=1))])

    def casca(self, sel, off, mat, reg, cortes=(), relax=4, grossura=.007, aperta=.55):
        """Roupa: copia do corpo afastada da pele, alisada e cortada por planos. cortes: (ponto, normal do lado que sai)."""
        c = self.c; off = np.broadcast_to(off, len(c.V)); F = [f for f in c.faces if sel[f].all()]; ed = np.unique(np.sort([[f[i], f[(i + 1) % len(f)]] for f in F for i in range(len(f))], 1), axis=0)
        X = c.V + c.N * off[:, None]
        for _ in range(relax):
            X = relaxa(X, ed, 1., 2); d = ((X - c.V) * c.N).sum(1); X = X + c.N * np.maximum(off * aperta - d, 0)[:, None]
        u, inv = np.unique(np.concatenate(F), return_inverse=True); q = np.split(inv, np.cumsum([len(f) for f in F])[:-1])
        bm = bmesh.new(); vs = [bm.verts.new(x) for x in X[u]]
        for f in q: bm.faces.new([vs[i] for i in f])
        for ponto, nor in cortes: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=ponto, plane_no=nor, clear_outer=True)
        bm.verts.index_update(); X = np.array([v.co[:] for v in bm.verts]); F = [[v.index for v in f.verts] for f in bm.faces]; bm.free()
        return self.veste(X, F, mat, reg, sel=sel, mods=[('SOLIDIFY', dict(thickness=grossura, offset=-1)), ('SUBSURF', dict(levels=1, render_levels=1))])

    def anel(self, centro, eixo, rx, ry, alt, mat, reg, osso=None, frente=(0, 1, 0), bojo=.12, sel=None):
        """Faixa que abraca um membro ou a cintura, com cantos arredondados."""
        t = np.array([-.5, -.46, -.25, .25, .46, .5]); k = np.array([.93, 1, 1 + bojo, 1 + bojo, 1, .93]); P = np.asarray(centro) + norm(eixo) * (t * alt)[:, None]
        X, F = varre(P, rx * k, ry * k, frente, 28); return self.veste(X, F, mat, reg, osso=osso, sel=sel)

    def botas(self, topo, folga, mat=ESCURO, mat_sola=ESCURO, sola=.03, bico=.014):
        """Pe sem dedos (casco convexo), cano e sola grossa."""
        c = self.c; z = c.V[:, 2]
        for s, lado in (('l', 1), ('r', -1)):
            pe = c.em('foot_' + s, 'ball_' + s) & (z < .10) & np.isin(np.arange(len(z)), c.usados); Q = c.V[pe] + c.N[pe] * bico
            X, F = casco(Q); self.veste(X, F, mat, BOTA, sel=pe, mods=[('REMESH', dict(mode='VOXEL', voxel_size=.007)), ('SMOOTH', dict(factor=.6, iterations=8))])
            B = Q[Q[:, 2] < .035]; ce = B.mean(0); B = ce + (B - ce) * [1.10, 1.05, 1]; B = np.concatenate([B * [1, 1, 0] + [0, 0, .012], B * [1, 1, 0] - [0, 0, sola]])
            X, F = casco(B); self.veste(X, F, mat_sola, BOTA, osso='foot_' + s, liso=False, mods=[('BEVEL', dict(width=.006, segments=2))])
            cano = c.em('calf_' + s, 'foot_' + s, 'thigh_' + s) & (z < topo + .10)
            o = folga + .010 * np.clip((z - topo + .08) / .08, 0, 1) if np.isscalar(folga) else folga
            self.casca(cano, o, mat, BOTA, [((0, 0, topo), (0, 0, 1)), ((0, 0, .055), (0, 0, -1))], relax=6)

    # -- rosto e cabelo
    def raio(self, d, o=None):
        o = self.cranio if o is None else o; h = self.bvh.ray_cast(Vector(np.asarray(o) + norm(d) * .6), Vector(-norm(d))); return np.array(h[0]) if h[0] else np.asarray(o) + norm(d) * .1

    def decalque(self, x, zb, zt, alt, mat, reg=TRACO, linhas=5, largo=0):
        """Forma chapada projetada no rosto, dada por uma borda de baixo e uma de cima."""
        n = len(x); X = []; zb, zt = np.broadcast_to(zb, n), np.broadcast_to(zt, n)
        for k in np.linspace(0, 1, linhas):
            for i in range(n):
                y = min(self.bvh.ray_cast(Vector((x[i], -1, zb[i] + (zt[i] - zb[i]) * k + e)), Vector((0, 1, 0)))[0].y for e in ((-largo, 0, largo) if largo else (0,))); X.append([x[i], y - alt, zb[i] + (zt[i] - zb[i]) * k])
        F = [[a * n + i, a * n + i + 1, (a + 1) * n + i + 1, (a + 1) * n + i] for a in range(linhas - 1) for i in range(n - 1)]; self.veste(X, F, mat, reg, osso='head')

    def rosto(self, sobrancelha=ESCURO, iris=ESCURO, bravo=0.):
        ex, _, ez = self.c.olhos['l']; t = np.linspace(-1, 1, 17)
        for s in (1, -1):
            x = ex * 1.10 + t * .0215; base = ez - .004 + (t * .5 + .1) * .0035; cima = base + .0135 * np.sqrt(np.clip(1 - np.abs(t) ** 2.6, 0, 1)); baixo = base - .0100 * np.sqrt(np.clip(1 - np.abs(t) ** 2.6, 0, 1))
            self.decalque(s * x, baixo, cima, .0012, CLARO)
            r = np.linspace(-1, 1, 13); xi = ex * 1.07 + r * .0098; yb, yt = np.interp(xi, x, baixo), np.interp(xi, x, cima); h = np.sqrt(1 - r * r * .96) * .0140
            self.decalque(s * xi, np.maximum(ez - .003 - h, yb), np.minimum(ez - .003 + h, yt), .0022, iris)
            self.decalque(s * (x + .0015 * (t > .8)), cima - .0012, cima + .0034 + .0030 * (t + 1) / 2, .0030, ESCURO, linhas=3)
            xb = ex * 1.12 + t * .0225; zb = ez + .0270 + .0050 * (1 - (t - .25) ** 2) + t * .0010 + bravo * (.0062 * t - .0045); g = .0022 * (1 + .35 * bravo) * (1 - .75 * np.clip(t, 0, 1)); self.decalque(s * xb, zb - g, zb + g, .0020, sobrancelha, linhas=3)
        t = np.linspace(-1, 1, 15); zm = self.zboca(); self.decalque(t * .0165, zm - .0022 * (1 - t * t) - .0004, zm + .0012 * (1 - t * t), .0025, ESCURO, linhas=3)

    def zboca(self):
        ez = self.c.olhos['l'][2]; z = np.linspace(ez - .085, ez - .050, 40)       # a fenda da boca e o ponto mais fundo entre os labios
        y = np.array([self.bvh.ray_cast(Vector((0, -1, q)), Vector((0, 1, 0)))[0].y for q in z]); f = y - np.convolve(np.pad(y, 4, 'edge'), np.ones(9) / 9, 'valid'); return z[f.argmax()]

    def couro(self, linha, off, mat=ESCURO):
        """Base do cabelo. linha(az, V) -> altura minima de z; az 0 = frente, 180 = nuca."""
        c = self.c; q = c.V - self.cranio; az = np.degrees(np.abs(np.arctan2(q[:, 0], -q[:, 1]))); orelha = (np.abs(c.V[:, 0]) > .080) & (c.V[:, 2] < c.olhos['l'][2] + .03)
        sel = c.em('head', 'neck') & (c.V[:, 2] > linha(az)) & ~orelha; return self.casca(sel, off, mat, CABELO, relax=5, grossura=.004)

    def mecha(self, pts, larg, fina, mat=ESCURO, osso='head', mundo=False, n=14, raiz=.55, meio=.35, frente=None):
        P = curva(pts, n); t = np.linspace(0, 1, n); perfil = np.interp(t, [0, meio, 1], [raiz, 1, .02]) ** .85
        f = P[0] - self.cranio if frente is None else frente; X, F = varre(P, larg * perfil, fina * perfil, f, 8)
        return self.malha(X, F, mat, CABELO) if mundo else self.veste(X, F, mat, CABELO, osso=osso)

    def fita(self, P, larg, mat, reg, osso, esp=.006):
        n = len(P); w = larg * np.interp(np.linspace(0, 1, n), [0, .2, 1], [.7, 1, 1.15]); X, F = varre(P, w, esp, [0, 1, 0], 6); return self.veste(X, F, mat, reg, osso=osso)

    def gomo(self, centro, eixo, comp, raio, mat, reg=CABELO):
        t = np.linspace(-1, 1, 11); r = raio * np.sqrt(np.clip(1 - t * t, .0004, 1)); X, F = varre(np.asarray(centro) + norm(eixo) * (t * comp)[:, None], r, r, [0, 1, .1], 14); return self.malha(X, F, mat, reg)

    def nuvem(self, bolas, mat):
        """Une esferas numa massa unica de cachos."""
        X, F, k = [], [], 0
        for ce, r in bolas:
            t = np.linspace(-1, 1, 9); x, f = varre(np.asarray(ce) + np.array([0, 0, 1]) * (t * r)[:, None], r * np.sqrt(np.clip(1 - t * t, .001, 1)), r * np.sqrt(np.clip(1 - t * t, .001, 1)), [0, 1, 0], 12); X.append(x); F += [[i + k for i in q] for q in f]; k += len(x)
        return self.veste(np.concatenate(X), F, mat, CABELO, osso='head', mods=[('REMESH', dict(mode='VOXEL', voxel_size=.009)), ('SMOOTH', dict(factor=.5, iterations=3))])

    # -- machado, no sistema (a ao longo do cabo, b para o fio, t espessura)
    def noeixo(self, a, b, t=0.):
        return PUNHO + EIXO * np.asarray(a, float)[..., None] + FACE * np.asarray(b, float)[..., None] + GROSSO * np.asarray(t, float)[..., None]

    def cabo(self, fim, raio=.0165, mat=ESCURO):
        X, F = varre(self.noeixo(np.array([0, .01, fim - .01, fim]), np.zeros(4)), raio * np.array([.8, 1, 1, .8]), raio * np.array([.8, 1, 1, .8]), GROSSO, 14); self.malha(X, F, mat, MACHADO)

    def luva(self, a0, a1, raio, mat):
        a = np.array([a0, a0 + .004, a1 - .004, a1]); r = raio * np.array([.85, 1, 1, .85]); X, F = varre(self.noeixo(a, a * 0), r, r, GROSSO, 16); self.malha(X, F, mat, MACHADO)

    def chapa(self, fora, mat, furos=()):
        """Placa com meia espessura por vertice: (a, b, e). Fio = e quase zero."""
        lacos = [np.array(fora, float)] + [np.array(f, float) for f in furos]; P = np.concatenate(lacos); n = len(P); X = np.concatenate([self.noeixo(P[:, 0], P[:, 1], P[:, 2]), self.noeixo(P[:, 0], P[:, 1], -P[:, 2])])
        T = [list(t) for t in tessellate_polygon([[Vector((p[0], p[1], 0)) for p in l] for l in lacos])]; F = T + [[i + n for i in t[::-1]] for t in T]; k = 0
        for l in lacos:
            m = len(l); F += [[k + i, k + (i + 1) % m, k + (i + 1) % m + n, k + i + n] for i in range(m)]; k += m
        return self.malha(X, F, mat, MACHADO, liso=False)

    def disco(self, a, b, raio, esp, mat, n=24):
        t = np.linspace(0, 2 * np.pi, n, endpoint=False); return self.chapa(np.stack([a + raio * np.cos(t), b + raio * np.sin(t), np.full(n, esp)], 1), mat)


def casco(Q):
    bm = bmesh.new()
    for q in Q: bm.verts.new(q)
    r = bmesh.ops.convex_hull(bm, input=bm.verts[:]); bmesh.ops.delete(bm, geom=list({v for v in r['geom_interior'] + r['geom_unused'] if isinstance(v, bmesh.types.BMVert)}), context='VERTS')
    bm.verts.index_update(); X = np.array([v.co[:] for v in bm.verts]); F = [[v.index for v in f.verts] for f in bm.faces]; bm.free(); return X, F
