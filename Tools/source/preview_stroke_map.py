"""CPU preview of a baked stroke map: smooth ramp / cel / per-stroke, and a camera-motion stability test."""
import sys, json, os; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import numpy as np, cv2
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates
from bake_stroke_map import raster, norm, stamp
def mips(img):
    m = [img]
    while m[-1].shape[0] > 8: m.append(m[-1].reshape(m[-1].shape[0]//2, 2, -1, 2, 4).mean((1, 3)))
    return m
def sample(M, uv, lod):
    def bil(I, u):
        N = I.shape[0]; x = np.clip(u[:, 0]*N-.5, 0, N-1.001); y = np.clip((1-u[:, 1])*N-.5, 0, N-1.001)
        i, j = x.astype(int), y.astype(int); a, b = (x-i)[:, None], (y-j)[:, None]
        return (I[j, i]*(1-a)+I[j, i+1]*a)*(1-b)+(I[j+1, i]*(1-a)+I[j+1, i+1]*a)*b
    lod = np.clip(lod, 0, len(M)-1.001); l0 = lod.astype(int); out = np.zeros((len(uv), 4))
    for l in np.unique(l0):
        s = l0 == l; f = (lod[s]-l)[:, None]; out[s] = bil(M[l], uv[s])*(1-f)+bil(M[l+1], uv[s])*f
    return out
def camera(yaw, dist, tgt, W, H, fov=30, pitch=4):
    y, p = np.radians(yaw), np.radians(pitch); f = -np.array([np.sin(y)*np.cos(p), -np.cos(y)*np.cos(p), np.sin(p)])
    r = norm(np.cross(f, [0, 0, 1])); u = np.cross(r, f); R = np.stack([r, u, f]); eye = tgt-f*dist; s = H/2/np.tan(np.radians(fov/2))
    def proj(P):
        q = (P-eye)@R.T; return np.stack([W/2+s*q[..., 0]/q[..., 2], H/2-s*q[..., 1]/q[..., 2]], -1), q[..., 2]
    return eye, proj
class Scene:
    def __init__(s, path):
        z = np.load(path); s.d = {k: z[k] for k in z.files}; d = s.d; s.M = mips(d['img'].astype(np.float32)); s.h = float(d['height'])
        s.at = np.concatenate([d['co'][d['tri']], d['vn'][d['tri']], d['tan'], d['sign'], d['uv']], -1)
        s.key = norm(np.array([-.75, -.75, .75])); s.rim = norm(np.array([.9, .7, .35]))
    def gbuf(s, cam, W, H):
        eye, proj = cam; P = s.at[..., :3]; xy, z = proj(P); w = 1/z[..., None]
        b, tid, _ = raster(xy, np.concatenate([s.at*w, w], -1), W, H, -w[..., 0]); m = tid >= 0; b[m, :-1] /= b[m, -1:]
        return b, m, 1/np.where(m, b[..., -1], 1)
    def smooth(s, b, m, eye):
        v = b[m]; n = norm(v[:, 3:6]); return v[:, :3], n, norm(eye-v[:, :3])
    def strokes(s, b, m, z, H):
        v = b[m]; n = norm(v[:, 3:6]); t = norm(v[:, 6:9]-(v[:, 6:9]*n).sum(1, keepdims=True)*n); bt = np.cross(n, t)*np.sign(v[:, 9:10])
        uv = v[:, 10:12]; px = z[m]*2*np.tan(np.radians(15))/H                       # metres per pixel
        d = s.d; P = d['co'][d['tri']]; a3 = np.linalg.norm(np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]), axis=1).sum()
        e = d['uv']; a2 = np.abs((e[:, 1, 0]-e[:, 0, 0])*(e[:, 2, 1]-e[:, 0, 1])-(e[:, 1, 1]-e[:, 0, 1])*(e[:, 2, 0]-e[:, 0, 0])).sum()
        lod = np.log2(np.maximum(px*np.sqrt(a2/a3)*s.M[0].shape[0], 1)); q = sample(s.M, uv, lod)
        xy = q[:, :2]*2-1; nz = np.sqrt(np.maximum(1-(xy**2).sum(1), .02))
        return norm(xy[:, :1]*t+xy[:, 1:]*bt+nz[:, None]*n), q[:, 2], q[:, 3]
    def shade(s, n, sn, h, sid, v, mode, k=.85):
        N = norm(n*(1-k)+sn*k) if mode == 'stroke' else n
        w = (N@s.key)*.5+.5; up = N[:, 2]*.5+.5
        if mode == 'stroke': w = w+(h-.6)*.10
        if mode == 'cel': w = np.where(w > .55, .8, .25)
        xs = [0, .30, .47, .56, .72, 1]; C = np.array([[.10, .09, .24], [.20, .15, .37], [.50, .22, .34], [.85, .46, .33], [.96, .70, .48], [1, .87, .66]])
        c = np.stack([np.interp(w, xs, C[:, i]) for i in range(3)], 1)
        rim = np.clip(N@s.rim, 0, 1)**2*np.clip(1-(n*v).sum(1), 0, 1)**2.2
        if mode == 'cel': rim = (rim > .12)*.5
        c = c+rim[:, None]*np.array([.25, .75, .95])+(up*(1-w))[:, None]*np.array([.02, .05, .12])
        if mode == 'stroke': c *= 1+((sid*7.13) % 1-.5)[:, None]*np.array([.16, .10, .20])
        return np.clip(c, 0, 1)
def frame(s, cam, W, H, mode, scr=None):
    b, m, z = s.gbuf(cam, W, H); p, n, v = s.smooth(b, m, cam[0]); sn, h, sid = n, np.full(len(n), .6), np.full(len(n), .5)
    if mode == 'stroke': sn, h, sid = s.strokes(b, m, z, H)
    if mode == 'screen':                                                              # same footprint, fixed to the screen
        sd, tree, L, Wd = scr; yx = np.argwhere(m)[:, ::-1]+.5; k = tree.query(yx, 14)[1]; dl = yx[:, None]-sd[k]
        cov, hh = stamp(dl[..., 1]/L, dl[..., 0]/Wd, (k*.61803) % 1); sc = np.where(cov > .5, (k*7919) % len(sd), -1); j = sc.argmax(1); r = np.arange(len(k)); q = k[r, j]
        nm = np.zeros((H, W, 3)); nm[m] = n; c = np.clip(sd[q].astype(int), 0, [W-1, H-1]); g = nm[c[:, 1], c[:, 0]]; ok = (np.abs(g).sum(1) > 0) & (sc[r, j] >= 0)
        sn = np.where(ok[:, None], g, n); h = hh[r, j]; sid = (q*.61803) % 1; mode = 'stroke'
    y = np.linspace(0, 1, H)[:, None, None]; img = np.broadcast_to((1-y)*np.array([.17, .19, .30])+y*np.array([.33, .27, .33]), (H, W, 3)).copy()
    img[m] = s.shade(n, sn, h, sid, v, mode); return img, b, m, z
if __name__ == '__main__':
    s = Scene(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True); co = s.d['co']; top = co[:, 2].max(); mid = (co.max(0)+co.min(0))/2
    up8 = lambda i: (np.clip(i, 0, 1)[..., ::-1]*255+.5).astype(np.uint8)
    def shot(tgt, dist, yaw, W, H, mode): return cv2.resize(up8(frame(s, camera(yaw, dist, tgt, W*2, H*2), W*2, H*2, mode)[0]), (W, H), interpolation=cv2.INTER_AREA)
    face = np.array([mid[0], mid[1], top-s.h*.15])
    for nm, tgt, dist, W, H in [('body', mid, s.h*2.15, 420, 720), ('bust', face, s.h*.85, 420, 560)]:
        cv2.imwrite(f'{out}/{nm}.png', np.hstack([shot(tgt, dist, 28, W, H, k) for k in ('smooth', 'cel', 'stroke')]))
    # stability: orbit 0.5 deg per frame, warp previous frame with exact reprojection
    W, H, F = 480, 640, 9; rng = np.random.default_rng(1); Wd = float(s.d['W'])/2; tgt = np.array([mid[0], mid[1], top-s.h*.25]); dist = s.h*1.2
    ppm = H/2/np.tan(np.radians(15))/dist; r = Wd*2*.62*ppm; q = rng.random((int(8*W*H/r**2), 2))*[W, H]; tr = cKDTree(q); al = np.ones(len(q), bool); kp = []
    for i, nb in enumerate(tr.query_ball_point(q, r*.75)):
        if al[i]: kp.append(i); al[nb] = False
    sd = q[kp]; scr = (sd, cKDTree(sd), float(s.d['L'])*ppm, Wd*ppm); res = {}
    for mode in ('smooth', 'stroke', 'screen'):
        prev = None; e = []; p95 = []
        for f in range(F):
            cam = camera(20+f*.5, dist, tgt, W, H); im, b, m, z = frame(s, cam, W, H, mode, scr); g = im@np.array([.2126, .7152, .0722])
            if prev is not None:
                pg, pc, pz, pm = prev; xy, zz = pc[1](b[m][:, :3]); mp = (xy-.5).astype(np.float32)
                a = lambda I: map_coordinates(I.astype(np.float32), [mp[:, 1], mp[:, 0]], order=1)
                inner = cv2.erode(pm.astype(np.uint8), np.ones((5, 5))); inn2 = cv2.erode(m.astype(np.uint8), np.ones((5, 5)))[m]
                ok = (a(inner) > .99) & (np.abs(a(pz)-zz) < s.h*.006) & (inn2 > 0); dlt = np.abs(a(pg)-g[m])[ok]; e.append(dlt.mean()); p95.append((dlt > .08).mean())
            prev = (g, cam, z, m)
        res[mode] = dict(mean_residual_pct=round(100*float(np.mean(e)), 3), pixels_popping_pct=round(100*float(np.mean(p95)), 3))
        cv2.imwrite(f'{out}/motion_{mode}.png', up8(im))
    json.dump(res, open(f'{out}/stability.json', 'w'), indent=1); print(res)
