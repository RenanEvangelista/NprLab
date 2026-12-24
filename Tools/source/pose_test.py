from shot import *
AIM = dict(pelvis=(.10, -.20, 1), spine_01=(.05, -.32, 1), spine_02=(-.02, -.42, 1), spine_03=(-.06, -.45, 1), neck_01=(-.10, -.55, .9), head=(-.04, -.22, 1),
  clavicle_r=(-1, -.30, .05), upperarm_r=(-.86, -.45, -.02), lowerarm_r=(-.80, -.62, .06), hand_r=(-.78, -.62, .0),
  clavicle_l=(1, .25, .22), upperarm_l=(.78, .52, .10), lowerarm_l=(.66, .30, .72), hand_l=(.5, .1, .85),
  thigh_r=(-.52, -.80, -.42), calf_r=(-.18, .30, -1), foot_r=(-.28, -.95, -.30), ball_r=(-.25, -1, -.02),
  thigh_l=(.62, .42, -.75), calf_l=(.42, .74, -.62), foot_l=(.35, -.42, -.85), ball_l=(.3, -1, -.12))
for f in ('index', 'middle', 'ring', 'pinky'):
    AIM[f+'_01_r'] = (-.45, -.55, -.7); AIM[f+'_02_r'] = (.45, .1, -.8); AIM[f+'_03_r'] = (.7, .4, .3)
    k = dict(index=.25, middle=.08, ring=-.1, pinky=-.3)[f]; AIM[f+'_01_l'] = (.45+k, -.1, .9); AIM[f+'_02_l'] = (.35+k, -.35, .8); AIM[f+'_03_l'] = (.25+k, -.5, .6)
TW = dict(spine_02=14, spine_03=16, head=-12)
def hero_mesh():
    h = build(); Rw, T, TT = pose(h, AIM, TW); parts = h['parts']; out = []
    for i, p in enumerate(parts):
        X = skin(p, TT)
        if i in (h['tail_part'][0], h['tail_part'][0]+1):                       # coat tail blown back
            _, S, _, dz, a = h['tail_part']; X = X+dz[:, None]**1.3*(np.array([.30, .62, .16])+np.stack([.10*np.sin(a*3+dz*4), .06*np.cos(a*5), .12*np.sin(a*4+dz*3)], 1))
        out.append(dict(rest=p['co'], co=X, tri=p['tri'], mat=p['mat']))
    nk = T['neck_01']@np.append(h['nk'], 1)
    for k, (pa, w) in enumerate((([[0, -.02, .02], [.14, .16, .06], [.42, .40, .20], [.78, .52, .20], [1.12, .74, .42], [1.5, .80, .50], [1.85, .95, .78]], .105), ([[0, .02, .0], [.16, .22, -.02], [.40, .52, .02], [.70, .74, -.06], [1.0, .95, .10], [1.25, 1.05, .10]], .085))):
        X, F, m = ribbon([nk+np.array(q)*np.array([1, 1, 1]) for q in pa], w, np.array([.2, -.5, 1.]), 8); nr = vnormals(X, F); n0_ = len(X); X = np.concatenate([X+nr*.006, X-nr*.006]); F = np.concatenate([F, F[:, ::-1]+n0_]); out.append(dict(rest=X*1+[5+k*3, 0, 0], co=X, tri=F, mat=np.full(len(F), 8)))
    hd = T['hand_r']@np.append(h['tail']['hand_r'], 1); sd = norm(np.array([-.95, .16, .10])); g = norm(np.cross(sd, [0, 0, 1])); e = np.cross(g, sd)
    def prism(L0, L1, w0, w1, th, mat, curve=0.):
        n = 24; t = np.linspace(0, 1, n); C = hd+sd*(L0+(L1-L0)*t)[:, None]+e*(curve*t*t)[:, None]; w = np.interp(t, [0, .9, 1], [w0, w1, .004]) if mat == 9 else np.interp(t, [0, 1], [w0, w1])
        X = np.concatenate([C+e*w[:, None], C+g*th, C-e*w[:, None], C-g*th]); F = [[a*n+i, a*n+i+1, ((a+1) % 4)*n+i+1] for a in range(4) for i in range(n-1)]+[[a*n+i, ((a+1) % 4)*n+i+1, ((a+1) % 4)*n+i] for a in range(4) for i in range(n-1)]
        F = np.array(F); q_ = X[F]; F = F if ((q_.mean(1)-C.mean(0))*np.cross(q_[:, 1]-q_[:, 0], q_[:, 2]-q_[:, 0])).sum() > 0 else F[:, ::-1]
        out.append(dict(rest=X+[12+mat*2, 0, 0], co=X, tri=np.array(F), mat=np.full(len(F), mat)))
    prism(.07, 1.28, .026, .020, .006, 9, .10); prism(-.24, .06, .015, .017, .013, 10); prism(.055, .08, .055, .055, .03, 8)
    lo = min(o['co'][:, 2].min() for o in out[:3]); 
    for o in out: o['co'] = o['co']-[0, 0, lo]
    return out, hd-[0, 0, lo], sd, e, g, h
if __name__ == '__main__':
    P, hd, *_ = hero_mesh(); W, H = 1200, 675
    for nm, eye, tgt, fov in (('a', np.array([-1.0, -3.6, .55]), np.array([.1, 0, .95]), 42), ('b', np.array([3.2, -2.2, 1.2]), np.array([.1, 0, .9]), 42)):
        pr, _ = look(np.array(eye), tgt, fov, W, H); co = np.concatenate([p['co'] for p in P]); o = np.cumsum([0]+[len(p['co']) for p in P[:-1]]); tri = np.concatenate([p['tri']+k for p, k in zip(P, o)]); mat = np.concatenate([p['mat'] for p in P]); n = vnormals(co, tri)
        xy, z = pr(co[tri]); w = 1/z[..., None]; b, tid, _ = raster(xy, np.concatenate([n[tri]*w, w], -1), W, H, -w[..., 0]); m = tid >= 0; N = norm(b[m][:, :3]); C = np.array([[.3, .3, .4], [.2, .7, .8], [.2, .2, .25], [.35, .35, .45], [.9, 1, 1], [.25, .2, .3], [.35, .4, .75], [.5, .2, .4], [1, .7, .15], [.9, 1, 1], [.3, .1, .1]])
        im = np.full((H, W, 3), .85); im[m] = C[mat[tid[m]]]*(.35+.75*np.clip(N@norm(np.array([-.5, -.7, .8])), 0, 1))[:, None]; cv2.imwrite(f'pose_{nm}.png', (np.clip(im, 0, 1)[..., ::-1]*255).astype(np.uint8))
    print(len(tri), co.min(0), co.max(0))
