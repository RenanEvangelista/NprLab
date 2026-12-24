import os, sys; os.chdir(os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, '..')
import numpy as np, cv2, time

from hero import *
from bake_stroke_map import raster, direction_field, scatter, paint, stamp
from scipy.ndimage import map_coordinates as mc, gaussian_filter as gf
H_ = lambda s: np.array([int(s[i:i+2], 16) for i in (0, 2, 4)])/255.
lerp = lambda a, b, t: a+(b-a)*t
sst = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1))
rng = np.random.default_rng(5)
def noise(h, w, s, seed=0, asp=1.):
    r = np.random.default_rng(seed).random((max(int(h/s), 2)+3, max(int(w/(s*asp)), 2)+3)).astype(np.float32); return cv2.resize(r, (w, h), interpolation=cv2.INTER_CUBIC)
def look(eye, tgt, fov, W, H, roll=0):
    f = norm(tgt-eye); r = norm(np.cross(f, [0, 0, 1])); u = np.cross(r, f); c, s = np.cos(np.radians(roll)), np.sin(np.radians(roll)); r, u = c*r+s*u, -s*r+c*u; k = H/2/np.tan(np.radians(fov/2))
    def P(p): q = (p-eye)@np.stack([r, u, f]).T; return np.stack([W/2+k*q[..., 0]/q[..., 2], H/2-k*q[..., 1]/q[..., 2]], -1), q[..., 2]
    return P, k
def ribbon(path, width, up, mat, thick=.012):
    path = np.array(path); t = np.linspace(0, len(path)-1, 70); C = np.stack([np.interp(t, range(len(path)), gf(np.array(path)[:, i], 0)) for i in range(3)], 1); C = gf(C, (2.5, 0), mode='nearest')
    d = norm(np.gradient(C, axis=0)); s = norm(np.cross(d, up)); ph = np.linspace(0, 9, 70); s = norm(s*np.cos(.55*np.sin(ph))[:, None]+np.cross(s, d)*np.sin(.55*np.sin(ph))[:, None]); w = np.interp(np.linspace(0, 1, 70), [0, .1, .8, 1], [.5, 1, 1.15, .75])*width; m = 9; v = np.linspace(-1, 1, m)
    nn = np.cross(s, d); X = (C[:, None]+s[:, None]*(v*1.)[None, :, None]*w[:, None, None]+nn[:, None]*(.18*np.sin(v*3+np.linspace(0, 12, 70)[:, None]))[..., None]*w[:, None, None]).reshape(-1, 3)
    F = [[i*m+j, i*m+j+1, (i+1)*m+j+1] for i in range(69) for j in range(m-1)]+[[i*m+j, (i+1)*m+j+1, (i+1)*m+j] for i in range(69) for j in range(m-1)]; return X, np.array(F), mat
def box(c, s, yaw=0):
    v = np.array([[x, y, z] for x in (-.5, .5) for y in (-.5, .5) for z in (0, 1)])*s; cy, sy = np.cos(yaw), np.sin(yaw); v = v@np.array([[cy, sy, 0], [-sy, cy, 0], [0, 0, 1]])+c
    q = [[0, 1, 3, 2], [4, 6, 7, 5], [0, 4, 5, 1], [2, 3, 7, 6], [1, 5, 7, 3], [0, 2, 6, 4]]; return v, np.array([[a, b, c_] for a, b, c_, d in q]+[[a, c_, d] for a, b, c_, d in q])
