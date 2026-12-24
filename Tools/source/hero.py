"""Original hero built from the CC0 MakeHuman base: heroic proportions, coat, hood, boots, scarf, blade, posed by aiming bones."""
import json, gzip, numpy as np, sys

D = 'mesh_src/'; R = D+'data/'
norm = lambda v: v/np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def rot_between(a, b):
    a, b = norm(np.array(a, float)), norm(np.array(b, float)); v = np.cross(a, b); c = a@b
    if c < -.9999: v = norm(np.cross(a, [1, .1, 0])); return 2*np.outer(v, v)-np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3)+K+K@K/(1+c)
def axis(ax, deg):
    ax = norm(np.array(ax, float)); t = np.radians(deg); K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]]); return np.eye(3)+np.sin(t)*K+(1-np.cos(t))*K@K
def vnormals(co, tri):
    P = co[tri]; fn = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); n = np.zeros_like(co)
    for k in range(3): np.add.at(n, tri[:, k], fn)
    return norm(n)
def load():
    V, G, g = [], {}, None
    for l in open(D+'base.obj'):
        if l.startswith('v '): V.append([float(x) for x in l.split()[1:4]])
        elif l.startswith('g '): g = l.split()[1]
        elif l.startswith('f '): G.setdefault(g, []).append([int(x.split('/')[0])-1 for x in l.split()[1:]])
    V = np.array(V)
    for t, w in (('universal-male-young-averagemuscle-averageweight', .35), ('universal-male-young-maxmuscle-averageweight', .65), ('caucasian-male-young', 1)):
        for l in gzip.open(R+f'targets/macrodetails/{t}.target.gz', 'rt'):
            if l[0] not in '#\n': i, x, y, z = l.split(); V[int(i)] += w*np.array([float(x), float(y), float(z)])
    V = np.stack([V[:, 0], -V[:, 2], V[:, 1]], 1)*.1                          # z up, metres, facing -Y
    return V, G
def tris(F): 
    o = []
    for f in F: o += [[f[0], f[i], f[i+1]] for i in range(1, len(f)-1)]
    return np.array(o)
def build():
    V, G = load(); gi = {k: np.unique(np.concatenate(f)) for k, f in G.items()}
    crotch = V[gi['joint-pelvis']].mean(0)[2]-.06; z = V[:, 2].copy(); lo = V[gi['body'], 2].min()
    V[:, 2] = np.where(z < crotch, crotch-(crotch-z)*1.17, z)                 # long legs
    nk = V[gi['joint-neck']].mean(0) if 'joint-neck' in gi else V[gi['joint-head']].mean(0)
    hw = np.clip((V[:, 2]-nk[2])/.06, 0, 1)[:, None]; V = V*(1-hw)+(nk+(V-nk)*.90)*hw
    rig = json.load(open(R+'rigs/standard/rig.game_engine.json')); W = json.load(open(R+'rigs/standard/weights.game_engine.json'))['weights']
    def J(d):
        if d['strategy'] == 'CUBE': return V[gi[d['cube_name']]].mean(0)
        if d['strategy'] == 'VERTEX': return V[d['vertex_index']]
        if d['strategy'] == 'MEAN': return V[d['vertex_indices']].mean(0)
        return np.array(d['default_position'])
    bones = [b for b in rig]; head = {b: J(rig[b]['head']) for b in bones}; tail = {b: J(rig[b]['tail']) for b in bones}; par = {b: rig[b]['parent'] for b in bones}
    M = np.zeros((len(V), len(bones)))
    for b, l in W.items():
        if not l: continue
        l = np.array(l); M[l[:, 0].astype(int), bones.index(b)] = l[:, 1]
    M /= np.maximum(M.sum(1, keepdims=True), 1e-6); dom = np.array(bones)[M.argmax(1)]; at = lambda *k: np.isin(dom, [b for b in bones if any(b.startswith(x) for x in k)])
    bt = tris(G['body']); bn = vnormals(V, bt); parts = []
    def part(co, tri, mat, w, smooth=True): parts.append(dict(co=co.copy(), tri=tri.copy(), mat=np.full(len(tri), mat) if np.isscalar(mat) else mat, w=w.copy()))
    def shell(sel, off, mat, thick=.0):
        t = bt[sel[bt].all(1)]; u, inv = np.unique(t, return_inverse=True); inv = inv.reshape(-1, 3); o = off[u][:, None] if np.ndim(off) else off
        part(V[u]+bn[u]*o, inv, mat, M[u])
        if thick: part(V[u]+bn[u]*(o-thick), inv[:, ::-1], mat, M[u])
    x, y, zz = V.T; headj, ankle, knee = head['head'], head['foot_l'][2], head['calf_l'][2]; hz = headj[2]
    # blank mask and toeless boots: relax the surface where detail should not read
    ed = np.unique(np.sort(np.concatenate([bt[:, [0, 1]], bt[:, [1, 2]], bt[:, [2, 0]]]), 1), axis=0)
    rel = np.clip((V[:, 2]-hz+.02)/.02, 0, 1)*np.clip((headj[1]+.01-V[:, 1])/.03, 0, 1)*(np.abs(V[:, 0]) < .085)*at('head') + at('foot', 'ball')*np.clip((ankle+.02-zz)/.04, 0, 1); rel = np.clip(rel, 0, 1)[:, None]
    for _ in range(90):
        A = np.zeros_like(V); c0 = np.zeros(len(V)); np.add.at(A, ed[:, 0], V[ed[:, 1]]); np.add.at(A, ed[:, 1], V[ed[:, 0]]); np.add.at(c0, ed[:, 0], 1); np.add.at(c0, ed[:, 1], 1)
        V = V+rel*.5*(A/np.maximum(c0, 1)[:, None]-V)*(c0 > 0)[:, None]
    bn = vnormals(V, bt); x, y, zz = V.T
    # suit with graphic colour blocking; hidden parts under the coat stay for safety
    c = V[bt].mean(1); fd = dom[bt[:, 0]]; mat = np.zeros(len(bt), int)                                         # 0 suit
    leg = np.char.startswith(fd.astype(str), 'thigh') | np.char.startswith(fd.astype(str), 'calf'); 
    hand = np.isin(fd, [b for b in bones if b.split('_')[0] in ('hand', 'index', 'middle', 'ring', 'pinky', 'thumb')]); mat[hand] = 2
    face = (c[:, 2] > nk[2]+.01); mat[face] = 3; 
    bodyv = np.zeros(len(V), bool); bodyv[np.unique(bt)] = True; foot = bodyv & (zz < ankle+.03); part(V, bt[~foot[bt].any(1)], mat[~foot[bt].any(1)], M)
    from scipy.spatial import ConvexHull, cKDTree
    for sd_ in ('_l', '_r'):                                                    # moulded boots: hull of the foot, slightly inflated
        ii = np.nonzero(foot & ((x > 0) == (sd_ == '_l')))[0]; Q = V[ii]; Q = np.concatenate([Q+bn[ii]*.018, Q[Q[:, 2] < Q[:, 2].min()+.03]*[1, 1, 1]-[0, 0, .022]]); hu = ConvexHull(Q); u, inv = np.unique(hu.simplices, return_inverse=True); f = inv.reshape(-1, 3); X = Q[u]; ce = X.mean(0)
        nrm = np.cross(X[f[:, 1]]-X[f[:, 0]], X[f[:, 2]]-X[f[:, 0]]); fl = ((X[f].mean(1)-ce)*nrm).sum(1) < 0; f[fl] = f[fl][:, ::-1]; part(X, f, 5, M[ii][cKDTree(V[ii]).query(X)[1]])
    boots = at('calf', 'foot', 'ball') & (zz > ankle-.01) & (zz < ankle+(knee-ankle)*.62); shell(boots, .017+.012*np.clip((zz-(ankle+(knee-ankle)*.5))/.05, 0, 1), 5)
    arm = at('upperarm', 'lowerarm'); wrist = np.minimum(np.linalg.norm(V-head['hand_l'], axis=1), np.linalg.norm(V-head['hand_r'], axis=1))
    coat = (at('spine', 'clavicle', 'pelvis') & (zz > crotch+.10) & (zz < nk[2]+.02)) | (arm & (wrist > .075)) | (at('neck') & (zz < nk[2]+.02))
    open_front = (np.abs(x) < .055-.10*np.clip((zz-(crotch+.3))/.5, 0, 1)) & (y < -.02) & ~arm
    shell(coat, .020+.016*np.clip(1-wrist/.16, 0, 1)*arm+.008*np.sin(zz*46+x*9), 6, .008)
    # coat tail from the skirt helper, open at the front
    st = tris(G['helper-skirt']); u, inv = np.unique(st, return_inverse=True); inv = inv.reshape(-1, 3); S = V[u].copy(); ctr = np.array([0, S[:, 1].mean()]); a = np.arctan2(S[:, 0], S[:, 1]-ctr[1])
    dz = np.clip((S[:, 2].max()-S[:, 2])/(np.ptp(S[:, 2])), 0, 1); S[:, :2] = ctr+(S[:, :2]-ctr)*(1.10+.42*dz)[:, None]*(1+.07*np.sin(a*7)*dz)[:, None]; S[:, 2] -= dz*.10
    keep = (np.abs(a)[inv] < 2.35).all(1); Wt = np.zeros((len(u), len(bones))); Wt[:, bones.index('pelvis')] = 1; tail_ = (len(parts), S, inv[keep], dz, a); part(S, inv[keep], 6, Wt); part(S*np.array([.985, .985, 1])+[0, 0, .002], inv[keep][:, ::-1], 7, Wt)
    # hood: inflated skull, face opening, small peak at the back
    H = at('head', 'neck') & (zz > nk[2]-.02); q = V-np.array([0, headj[1], hz+.07]); opening = (q[:, 1] < -.035) & (np.abs(x) < .078) & (zz > nk[2]+.0) & (zz < hz+.165)
    off = .046+.045*np.clip(q[:, 1]/.1, 0, 1)*np.clip((zz-hz)/.1, 0, 1)+.042*np.clip(-q[:, 1]/.06, 0, 1)*np.clip((zz-hz-.10)/.05, 0, 1); shell(H & ~opening, off, 6, .010)
    # collar ring
    n = 40; th = np.linspace(0, 2*np.pi, n, endpoint=False); ring = []
    for k, (r, h_, ) in enumerate(((.105, -.045), (.128, -.005), (.118, .035), (.092, .045))): ring.append(np.stack([np.sin(th)*r*1.12, np.cos(th)*r*.98+nk[1]+.005, nk[2]+h_+.018*np.sin(th*3+k)], 1))
    ring = np.concatenate(ring); f = [[k*n+i, k*n+(i+1) % n, (k+1)*n+(i+1) % n] for k in range(3) for i in range(n)]+[[k*n+i, (k+1)*n+(i+1) % n, (k+1)*n+i] for k in range(3) for i in range(n)]
    Wc = np.zeros((len(ring), len(bones))); Wc[:, bones.index('spine_03')] = .5; Wc[:, bones.index('neck_01')] = .5; part(ring, np.array(f)[:, ::-1], 8, Wc)
    # belt
    return dict(parts=parts, bones=bones, head=head, tail=tail, par=par, tail_part=tail_, nk=nk, V=V, hz=hz, hy=headj[1], knee=knee, tx=abs(head['thigh_l'][0]), crotch=crotch)
def pose(h, aim, twist, root=np.eye(3), hip=(0, 0, 0), swing={}):
    """aim: bone -> world direction. twist: bone -> degrees about its own axis."""
    Rw, T = {}, {}; order = []
    def visit(b):
        if b in Rw: return
        p = h['par'][b]
        if p: visit(p); Rp = Rw[p]; hp = T[p]@np.append(h['head'][b], 1)
        else: Rp = root; hp = h['head'][b]+np.array(hip)
        d0 = Rp@(h['tail'][b]-h['head'][b]); Rb = Rp
        if b in aim: Rb = rot_between(d0, aim[b])@Rp
        if b in twist: Rb = axis(Rb@(h['tail'][b]-h['head'][b]), twist[b])@Rb
        if b in swing: Rb = axis(*swing[b])@Rb
        Rw[b] = Rb; A = np.eye(4); A[:3, :3] = Rb; A[:3, 3] = hp[:3]-Rb@h['head'][b]; T[b] = A[:3]
    for b in h['bones']: visit(b)
    TT = np.stack([T[b] for b in h['bones']]); return Rw, T, TT
def skin(p, TT):
    X = np.einsum('vb,bij->vij', p['w'], TT); return np.einsum('vij,vj->vi', X, np.c_[p['co'], np.ones(len(p['co']))])
