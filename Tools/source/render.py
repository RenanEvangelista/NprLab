from shot import *; from pose_test import hero_mesh
YAW, PUSH, ARC = [float(a) for a in (sys.argv[3:6] or (0, 1, 1))]; W, H = (int(sys.argv[6]), int(sys.argv[6])*9//16) if len(sys.argv) > 6 else (1920, 1080); SS = float(sys.argv[2]) if len(sys.argv) > 2 else 1; w_, h_ = int(W*SS), int(H*SS); out = sys.argv[1]; t0 = time.time(); U = h_/1080.
parts, hd, sd, be, bg_, hinfo = hero_mesh()
eye = np.array([-.95, -2.62, .46]); tgt = np.array([-.20, .05, .98]); rel_ = eye-np.array([.05, .05, 0]); cy_, sy_ = np.cos(np.radians(YAW)), np.sin(np.radians(YAW)); eye = np.array([rel_[0]*cy_-rel_[1]*sy_, rel_[0]*sy_+rel_[1]*cy_, rel_[2]/PUSH])*PUSH+[.05, .05, 0]; proj, K = look(eye, tgt, 46, w_, h_, roll=-7)
KEY = norm(np.array([-.75, -.45, .75])); SUN = norm(np.array([.75, .80, .38])); RIML = norm(np.array([.90, .30, .42]))
# ---------- geometry
co, rest, tri, mat, prt = [], [], [], [], []; n0 = 0
for i, p in enumerate(parts): co.append(p['co']); rest.append(p['rest']); tri.append(p['tri']+n0); mat.append(p['mat']); prt.append(np.full(len(p['co']), i)); n0 += len(p['co'])
co, rest, tri, mat, prt = map(np.concatenate, (co, rest, tri, mat, prt)); co = co.astype(float); vn = np.concatenate([vnormals(p['co'], p['tri']) for p in parts]); rn = np.concatenate([vnormals(p['rest'], p['tri']) for p in parts])
B, BT, BM = [], [], []; n0 = 0
def addbox(c, s, yaw, m):
    global n0; v, f = box(np.array(c, float), np.array(s, float), yaw); B.append(v); BT.append(f+n0); BM.append(np.full(len(f), m)); n0 += len(v)
gx, gy = np.meshgrid(np.arange(-8, 8.01, .4), np.arange(-3.2, 3.21, .4)); G_ = np.stack([gx.ravel(), gy.ravel(), 0*gx.ravel()], 1); nx_ = gx.shape[1]; F_ = np.array([[j*nx_+i, j*nx_+i+1, (j+1)*nx_+i+1] for j in range(gx.shape[0]-1) for i in range(nx_-1)]+[[j*nx_+i, (j+1)*nx_+i+1, (j+1)*nx_+i] for j in range(gx.shape[0]-1) for i in range(nx_-1)]); B.append(G_); BT.append(F_); BM.append(np.full(len(F_), 20)); n0 = len(G_); addbox([.4, 3.1, 0], [16, .3, .30], .12, 21)
addbox([3.3, 2.0, 0], [.7, .7, .62], .5, 21); addbox([-3.4, 2.1, 0], [.9, .5, .45], .2, 21)
r2 = np.random.default_rng(11)
for k in range(120):
    ang = r2.uniform(-1.15, 1.2); d = r2.uniform(26, 95); c = np.array([-.95+np.sin(ang+.45)*d, -2.62+np.cos(ang+.45)*d]); ht = r2.uniform(.12, .50)*d*(1-.62*np.exp(-((ang+.02)/.30)**2)); s = r2.uniform(3, 8); addbox([c[0], c[1], -14], [s, s*r2.uniform(.7, 1.3), 14+ht], r2.uniform(-.5, .5), 22)
    if r2.random() < .4: addbox([c[0], c[1], ht], [s*.4, s*.4, r2.uniform(.5, 3)], 0, 22)
B, BT, BM = map(np.concatenate, (B, BT, BM)); bf = norm(np.cross(B[BT[:, 1]]-B[BT[:, 0]], B[BT[:, 2]]-B[BT[:, 0]]))
nb = len(BT); TC = np.concatenate([co[tri], B[BT]]); TN = np.concatenate([vn[tri], np.repeat(bf[:, None], 3, 1)]); TR = np.concatenate([rest[tri], B[BT]]); TRN = np.concatenate([rn[tri], np.repeat(bf[:, None], 3, 1)]); TM = np.concatenate([mat, BM]); TP = np.concatenate([prt[tri[:, 0]], np.full(nb, 99)])
xy, z = proj(TC); ok = (z > .15).all(1); idx = np.nonzero(ok)[0]; iw = 1/z[..., None]
buf, tid, _ = raster(xy[ok], np.concatenate([TC*iw, TN*iw, TR*iw, TRN*iw, iw], -1)[ok], w_, h_, -iw[..., 0][ok]); m = tid >= 0; T = np.where(m, idx[tid], -1); buf[m, :-1] /= buf[m, -1:]; Z = np.where(m, 1/np.where(m, buf[..., -1], 1), 1e3)
Pw, Nw, Pr, Nr = [buf[..., i:i+3] for i in (0, 3, 6, 9)]; Nw = norm(Nw); V = norm(eye-Pw); flip = (Nw*V).sum(-1) < 0; Nw[flip] *= -1; Nr = norm(Nr); Nr[flip] *= -1
M = np.where(m, TM[T], -1); PT = np.where(m, TP[T], -1); hero = m & (M < 20); env = m & (M >= 20); print('gbuf', round(time.time()-t0, 1), flush=True)
# ---------- shadows from the key
def shadow(L, P, res=2200, ext=3.4, bias=.02):
    r = norm(np.cross(L, [0, 0, 1])); u = np.cross(r, L); q = lambda X: np.stack([(X@r)/ext*res/2+res/2, (X@u)/ext*res/2+res/2], -1); X = TC[:len(tri)]-[.3, .2, 1]; D = -(X@L)
    _, t, _ = raster(q(X), D[..., None], res, res, D); d = np.where(t >= 0, _[..., 0], 1e3); Y = P-[.3, .2, 1]; c = q(Y); s = 0
    for ox, oy in ((-1.2, -.6), (.7, -1.1), (1.2, .7), (-.6, 1.2)): s = s+(mc(d, [np.clip(c[:, 1]+oy, 0, res-1), np.clip(c[:, 0]+ox, 0, res-1)], order=0) > -(Y@L)-bias)
    return s/4
# ---------- strokes, evaluated at rest so they belong to the surface
vm = np.array([mat[0]]*0); d = dict(co=rest, tri=tri, vn=rn, part=prt); fld, curv = direction_field(d, 30, True); SW = .046
size = np.clip(.62/np.maximum(curv*SW, 1e-6), .42, 1.); size[prt == 0] = np.clip(size[prt == 0], .35, .8); seeds = scatter(d, fld, size, SW*.62, rng)
sel = hero; i_, sh, sid = paint(Pr[sel], Nr[sel], PT[sel], seeds, SW*1.6, SW/2, rng, K=24); from scipy.spatial import cKDTree
vi = np.zeros(len(seeds[0]), int)
for q in np.unique(prt): a = np.nonzero(prt == q)[0]; b = seeds[4] == q; vi[b] = a[cKDTree(rest[a]).query(seeds[0][b])[1]]
sn = np.where(i_[:, None] >= 0, vn[vi][i_], Nw[sel]); sn[(sn*Nw[sel]).sum(1) < 0] *= -1; Sn = Nw.copy(); Sn[sel] = sn; Sh = np.full((h_, w_), .6); Sh[sel] = np.where(i_ >= 0, sh, .6); Si = np.full((h_, w_), .5); Si[sel] = np.where(i_ >= 0, sid[i_], .5); print('strokes', len(seeds[0]), round(time.time()-t0, 1), flush=True)
# ---------- sky: painted gradient, giant sun
yy, xx = np.mgrid[0:h_, 0:w_].astype(np.float32); u, v = xx/w_, yy/h_; n1 = noise(h_, w_, 60*U, 1, 5); n2 = noise(h_, w_, 14*U, 2, 7); n3 = noise(h_, w_, 220*U, 3, 2.2)
g = np.clip(v*1.12+.10*(n3-.5)+.07*(n1-.5), 0, 1); stops = [0, .30, .55, .78, 1]; cols = np.array([H_('1b1250'), H_('5a1a8c'), H_('d3247f'), H_('ff6a4d'), H_('ffc15a')]); sky = np.stack([np.interp(g, stops, cols[:, c]) for c in range(3)], -1)
sc = np.array([.600+np.tan(np.radians(YAW))*K/w_, .43]); sr = .40; dd = np.hypot((u-sc[0])*W/H, v-sc[1]); disc = sst(sr+.003, sr-.003, dd+.004*(n2-.5)); sunc = lerp(H_('fff0b0'), H_('ff8a4a'), np.clip((v-sc[1]+sr)/(2*sr)+.12*(n1-.5), 0, 1)[..., None]); 
halo = np.exp(-np.maximum(dd-sr, 0)*5.5)[..., None]; img = sky+halo*np.array([.55, .22, .10])*.9
def dots(x, y, cell, ang, amt, soft=1.1):
    """amt 0..1 coverage -> antialiased dot mask"""
    a = np.radians(ang); X, Y = (x*np.cos(a)+y*np.sin(a))/cell, (-x*np.sin(a)+y*np.cos(a))/cell; r = np.hypot(X-np.floor(X)-.5, Y-np.floor(Y)-.5); return np.clip((np.sqrt(np.clip(amt, 0, 1))*.72-r)*cell/soft+.5, 0, 1)
hd_ = dots(xx, yy, 15*U, 24, np.clip((dd-sr)*-0+np.clip(.62-(dd-sr)*2.0, 0, 1)*.8, 0, 1))*(dd > sr)
img = img*(1-hd_[..., None]*.42)+hd_[..., None]*.42*H_('ffb45e'); img = lerp(img, sunc, disc[..., None]); inn = dots(xx, yy, 13*U, 24, np.clip((v-sc[1])/sr*.75+.05, 0, .8))*disc; img = lerp(img, H_('ff5a4d'), inn[..., None]*.55)
# ---------- city
e = env & (M == 22); P, N = Pw[e], Nw[e]; fog = np.clip((Z[e]-12)/72, 0, 1); q = np.floor((Z[e]-12)/9)/8; lit = np.clip(N@SUN, 0, 1); side = np.abs(N[:, 0]) > np.abs(N[:, 1]); hx = np.where(side, P[:, 1], P[:, 0]); wx, wz = hx/1.05, P[:, 2]/1.35; fx, fz = wx-np.floor(wx), wz-np.floor(wz)
base = lerp(H_('1a0f4a'), H_('c2307f'), np.clip(q, 0, 1)[:, None]**.8); base = base+lit[:, None]*np.array([.75, .30, .22])*(.35+.5*fog[:, None]); rnd = np.modf(np.abs(np.sin(np.floor(wx)*12.9898+np.floor(wz)*78.233)*43758.5))[0]; win = (fx > .22) & (fx < .78) & (fz > .25) & (fz < .75) & (np.abs(N[:, 2]) < .5)
wcol = np.where((rnd > .975)[:, None], H_('45f0ff'), np.where((rnd > .86)[:, None], H_('ffd25e'), base*.72)); base = np.where(win[:, None], lerp(wcol, base, fog[:, None]*.55), base); base = lerp(base, H_('ff7a5a'), (np.exp(-np.clip(P[:, 2]+8, 0, None)/7)*fog)[:, None]*.75); base *= 1+.16*(n1[e]-.5)[:, None]+.10*(n2[e]-.5)[:, None]; img[e] = base
# ---------- roof
e = env & (M != 22); P, N = Pw[e], Nw[e]; s = shadow(KEY, P); s2 = shadow(SUN, P); up = N[:, 2] > .5; br = noise(h_, w_, 10*U, 7, 9)[e]; k = np.clip(N@KEY, 0, 1)*s; r_ = np.clip(N@SUN, 0, 1)*s2; c = H_('241552')+k[:, None]*H_('3f66c8')*.75+r_[:, None]*H_('ff6a4d')*1.05
gl = np.abs(((P[:, 0]*np.cos(.12)+P[:, 1]*np.sin(.12))/1.1) % 1-.5) > .488; gl |= np.abs(((-P[:, 0]*np.sin(.12)+P[:, 1]*np.cos(.12))/1.1) % 1-.5) > .488; refl = np.exp(-((xx[e]/w_-sc[0]+.02*(n2[e]-.5))/.17)**2)*up*sst(.35, .62, br*.75+.35*n1[e]); c = lerp(c, H_('ff7a4a'), (refl*.80)[:, None]); tile = np.modf(np.abs(np.sin(np.floor((P[:, 0]*np.cos(.12)+P[:, 1]*np.sin(.12))/1.1+.5)*12.9+np.floor((-P[:, 0]*np.sin(.12)+P[:, 1]*np.cos(.12))/1.1+.5)*78.2)*4375.5))[0]; c = c*(.80+.34*tile)[:, None]; c = np.where((gl & up)[:, None], c*.45, c); c *= (.80+.40*br)[:, None]
x_, y_ = xx[e], yy[e]; tone = np.clip(k*.8+r_*.5, 0, 1); hd2 = dots(P[:, 0]*150, P[:, 1]*150, 9, 45, np.clip(.75-np.abs(tone-.45)*1.7, 0, .7), 2.2)*up; c = lerp(c, H_('ff4fa0'), hd2[:, None]*.22); away = np.clip(np.abs(xx[e]/w_-sc[0])*1.5, 0, 1); c = c*np.where(up, .92-.50*away, 1)[:, None]; img[e] = c
# ---------- hero
e = hero; P, N, S, Vv = Pw[e], Nw[e], Sn[e], V[e]; R_ = Pr[e]; mt = M[e].copy(); hz, hy = hinfo['hz'], hinfo['hy']
suit = mt == 0; leg = suit & (R_[:, 2] < hinfo['crotch']+.05) & (R_[:, 2] > hinfo['knee']+.04) & (np.abs(R_[:, 0])-hinfo['tx']*1.02 > .034); mt[leg] = 1
fz = np.abs(R_[:, 0]); vy = R_[:, 2]-hz; visor = (mt == 3) & (vy > .024+.30*fz) & (vy < .040+fz*.62) & (R_[:, 1] < hy-.02) & (fz > .012) & (fz < .062); mt[visor] = 4
opening = (mt == 6) & (R_[:, 2] > hinfo['crotch']+.10) & (R_[:, 1] < -.02) & (fz < .060-.07*np.clip((R_[:, 2]-hinfo['crotch']-.3)/.5, 0, 1)) & (fz < .2) & (PT[e] < 4); seam = (mt == 6) & (PT[e] < 4) & (R_[:, 1] < -.02) & ~opening & (fz < .072-.07*np.clip((R_[:, 2]-hinfo['crotch']-.3)/.5, 0, 1)) & (R_[:, 2] > hinfo['crotch']+.10) & (R_[:, 2] < hz-.1); mt[opening] = 0; mt[seam] = 8
A = {0: '3a3560', 1: '18c7d8', 2: '2c2850', 3: '4a4380', 4: 'eaffff', 5: '43265e', 6: '2f55c9', 7: 'e0216f', 8: 'ffb21a', 9: 'bff7ff', 10: 'c22a55'}; alb = np.stack([np.array([H_(A[i]) for i in range(11)])[mt][:, c] for c in range(3)], 1)
nn = norm(lerp(N, S, .86)); s = shadow(KEY, P+(S-N)*.03+N*.012); hgt = Sh[e]; w = nn@KEY*.5+.5+(hgt-.6)*.13; w = np.minimum(w, .30+.7*s); kk = np.clip(w, 0, 1)
ramp = np.array([[.30, .17, .62], [.40, .20, .72], [.74, .34, .78], [1.02, .92, 1.0], [1.28, 1.24, 1.12]]); sh_ = np.stack([np.interp(kk, [0, .34, .52, .64, .95], ramp[:, c]) for c in range(3)], 1); col = alb*sh_
bounce = np.clip(-nn[:, 2]*.5+.35, 0, 1)*np.clip(1-kk*1.4, 0, 1); col += bounce[:, None]*np.array([.30, .05, .20]); col *= 1+(Si[e]-.5)[:, None]*np.array([.20, .16, .26])
s2 = shadow(RIML, P+N*.03); rimw = np.clip(nn@RIML, 0, 1)*np.clip(1.12-(N*Vv).sum(1), 0, 1); rim = sst(.24, .34, rimw+(hgt-.6)*.08)*np.clip(s2+.25, 0, 1); col = lerp(col, H_('ff8f4a')*1.12, (rim*.92)[:, None]); hot = sst(.50, .62, rimw)*s2; col = lerp(col, H_('fff0b5'), hot[:, None]*.85)
hv = norm(KEY+Vv); sp = (nn*hv).sum(1); gloss = np.isin(mt, (1, 2, 3, 5, 6)); spec = sst(.955, .972, sp+(hgt-.6)*.02)*gloss*s; col = lerp(col, np.clip(alb*1.2+.45, 0, 1.2), (spec*.75)[:, None])
em = np.isin(mt, (4, 9)); col[em] = alb[em]*np.where(mt[em] == 9, .72+.6*kk[em], 1.15)[:, None]
# halftone lives in the terminator band, on the surface; hatching only in the dark
org = proj(np.array([[.1, 0, 1.0]]))[0][0]; X, Y = xx[e]-org[0], yy[e]-org[1]; band = np.clip(1-np.abs(kk-.50)/.15, 0, 1)*np.isin(mt, (0, 1, 2, 3, 5, 6, 7, 8)); dm = dots(X, Y, 8.6*U, 33, band*.62)*(rim < .4); col = lerp(col, np.clip(alb*np.array([1.55, 1.0, 1.35])+[.30, .02, .16], 0, 1.2), (dm*.72)[:, None])
wob = 5*U*np.sin(Y/(37*U))+(N[:, 0]*26+N[:, 2]*18)*U; hl = lambda a, p, wd: (lambda q: np.clip((wd-np.abs(q-np.floor(q)-.5)*p/U)/1.1+.5, 0, 1))(((X*np.cos(np.radians(a))+Y*np.sin(np.radians(a))+wob)/(p)))
dark = np.clip((.36-kk)/.16, 0, 1)*(rim < .3)*~em; brk = n2[e] > .30; ht_ = hl(52, 9*U, 1.25)*dark*brk; col = lerp(col, H_('120a38'), (ht_*.72)[:, None]); ht2 = hl(-38, 11*U, 1.1)*np.clip((.22-kk)/.12, 0, 1)*(rim < .3)*~em*brk; col = lerp(col, H_('120a38'), (ht2*.6)[:, None]); img[e] = col; print('shade', round(time.time()-t0, 1), flush=True)
# ---------- ink: heavier on the shadow side, broken by a dry brush
idm = np.where(hero, PT*20+M, np.where(m, 5000, 9000)).astype(np.float32); mm = np.full((h_, w_), -1); mm[hero] = mt; hm = hero.astype(np.uint8)
kf = np.zeros((h_, w_)); kf[hero] = kk; rf = np.zeros((h_, w_)); rf[hero] = rim; Zs = np.where(hero, Z, 50); lap = np.abs(Zs-cv2.blur(Zs.astype(np.float32), (3, 3))); crease = np.zeros((h_, w_)); nx = np.where(hero[..., None], Nw, 0).astype(np.float32); gn = sum(np.abs(cv2.Sobel(nx[..., c], cv2.CV_32F, 1, 0, ksize=3))+np.abs(cv2.Sobel(nx[..., c], cv2.CV_32F, 0, 1, ksize=3)) for c in range(3))
er = lambda a, r: cv2.erode(a, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2*r+1, 2*r+1))); di = lambda a, r: cv2.dilate(a, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2*r+1, 2*r+1)))
sx = noise(h_, w_, 34*U, 9); wv = np.clip(.55+.9*(sx-.35), .1, 1.2); R1 = max(1, int(round(4.6*U))); D = cv2.distanceTransform(1-hm, cv2.DIST_L2, 5); Din = cv2.distanceTransform(hm, cv2.DIST_L2, 5); offx = int(3*U); 
kb = cv2.blur(np.where(hero, kf, 0).astype(np.float32), (int(25*U)|1,)*2)/np.maximum(cv2.blur(hm.astype(np.float32), (int(25*U)|1,)*2), .05); rb = cv2.blur(rf.astype(np.float32), (int(17*U)|1,)*2)/np.maximum(cv2.blur(hm.astype(np.float32), (int(17*U)|1,)*2), .05)
wd = (1.2+4.6*np.clip(1-kb*1.15, 0, 1))*wv*U*np.clip(1-rb*2.6, 0, 1); ink = np.clip(wd-D+.5, 0, 1)*(hm == 0)
inner = ((lap > .010*np.maximum(Zs, .5)) & hero & (mm != 9) & (Din > 2*U)); pe = np.zeros((h_, w_), bool); q = np.where(hero, PT*20+mm, -1); pe[:, 1:] |= q[:, 1:] != q[:, :-1]; pe[1:] |= q[1:] != q[:-1]; pe &= hero & (Din > 2*U); cr = (gn > 2.1/np.maximum(U, .5)) & hero & ~np.isin(mm, (4, 9, 10)) & (Din > 3*U); L = cv2.distanceTransform(1-(inner | pe | cr).astype(np.uint8), cv2.DIST_L2, 5); wi = (.4+2.4*np.clip(1-kf*1.1, 0, 1))*wv*U*(1-rf); ink = np.maximum(ink, np.clip(wi-L+.5, 0, 1)*hero*(wv > .42)); img = lerp(img, H_('0d0730'), (ink*.96)[..., None])
# loose second contour, like a pen pass that missed
sl = np.clip(1.0*U-np.abs(D-(7*U+5*U*(noise(h_, w_, 90*U, 21)-.5)))+.4, 0, 1)*(noise(h_, w_, 70*U, 22) > .60)*(hm == 0); img = lerp(img, H_('fff3d0'), (sl*.8)[..., None])
# ---------- blade arc: hand-drawn smear on the swing plane
tip = 1.30; pl = norm(np.array([.10, -.80, .62])); pl = norm(pl-sd*(pl@sd)); th = np.linspace(0, -158*ARC, 90); arc = lambda r: np.stack([hd+(axis(pl, t)@(sd*r+be*.10*(r/1.28)**2)) for t in th]); 
def strip(r0, r1, colr, a, seed, gap):
    global img
    A0, A1 = proj(arc(r0))[0], proj(arc(r1))[0]; lay = np.zeros((h_, w_), np.float32); t = np.linspace(0, 1, 90)
    for i in range(89): cv2.fillConvexPoly(lay, np.round(np.array([A0[i], A1[i], A1[i+1], A0[i+1]])*16).astype(np.int32), float((1-t[i])**.8), cv2.LINE_AA, 4)
    um = np.zeros((h_, w_), np.float32); 
    for i in range(89): cv2.fillConvexPoly(um, np.round(np.array([A0[i], A1[i], A1[i+1], A0[i+1]])).astype(np.int32), float(t[i]))
    br_ = noise(h_, w_, 5*U, seed, 1); lay2 = sst(gap, gap+.12, lay+.0*br_); img = lerp(img, colr, (lay2*a*np.where(hero & (Z < np.quantile(Z[hero], .99)+.1), .0, 1))[..., None])
for r0, r1, c, a, gp in ((.62, 1.31, H_('38e8ff'), .50, .10), (.86, 1.33, H_('9ffcff'), .62, .22), (1.10, 1.335, H_('ffffff'), .92, .34), (1.20, 1.36, H_('ff3fa4'), .85, .05), (1.24, 1.335, H_('ffffff'), 1., .10), (.70, .73, H_('ffffff'), .9, .30), (.78, .79, H_('ffffff'), .8, .22), (.98, 1.0, H_('0d0730'), .75, .2)): strip(r0, r1, c, a, 3, gp)
glow = np.zeros((h_, w_), np.float32); glow[(mm == 9) | (mm == 4)] = 1; gb = cv2.GaussianBlur(cv2.resize(glow, (w_//4, h_//4), interpolation=cv2.INTER_AREA), (0, 0), 7*U); img += cv2.resize(gb, (w_, h_))[..., None]*np.array([.10, .62, .75])*1.2
# ---------- print: background plates slip out of register instead of blurring
bk = 1-cv2.GaussianBlur(di(hm, max(1, int(3*U))).astype(np.float32), (0, 0), 1.5*U); far = np.clip((Z-9)/40, 0, 1); sf = (1.2+5.2*np.where(m, far, .45))*U*bk+1.0*U
def shift(ch, k): return cv2.remap(ch.astype(np.float32), (xx+sf*k).astype(np.float32), (yy+sf*k*.35).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
img = np.stack([shift(img[..., 0], 1), img[..., 1], shift(img[..., 2], -1)], -1)
lum = img@np.array([.3, .55, .15]); img = lerp(lum[..., None], img, 1.08); img = np.clip(img, 0, None); img = img/(1+np.maximum(img-0.85, 0)*.55); vg = 1-.42*np.clip(np.hypot((u-.52)*1.05, (v-.48)*1.0)-.36, 0, 1)**1.3*1.6; img *= vg[..., None]; img += (np.random.default_rng(1).random((h_, w_, 1))-.5)*.030
o = cv2.resize((np.clip(img, 0, 1)[..., ::-1]*255+.5).astype(np.uint8), (W, H), interpolation=cv2.INTER_AREA); cv2.imwrite(out, o); print('done', round(time.time()-t0, 1))
