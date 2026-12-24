"""Procedural stroke-map baker. Pure Python: pip install bpy numpy scipy pillow

  python bake_stroke_map.py character.obj out_dir --size 2048 --strokes-per-height 45

Input  : .obj .glb .gltf .fbx .blend (all visible meshes are joined, rest pose)
Outputs: stroke_map.png  RG = tangent-space stroke normal, B = stroke height, A = stroke ID
         mesh.fbx / .glb triangulated, rigged mesh. UV0 = stroke layout; UV1 = source layout if UV0 was rebuilt
         bake.npz        raw arrays, used by preview_stroke_map.py
         report.json     UV checks, stroke count, coverage, timings
Strokes are evaluated in 3D per texel, so they cross UV seams without a break.
"""
import argparse, json, os, re, sys, time
import numpy as np

def raster(tri_xy, attrs, W, H, z=None):
    """Barycentric rasteriser. tri_xy (T,3,2) pixels, attrs (T,3,A). Returns (H,W,A), triangle id, overlap count."""
    out = np.zeros((H, W, attrs.shape[2]), np.float32)
    tid = np.full((H, W), -1, np.int32); cnt = np.zeros((H, W), np.uint8)
    zb = np.full((H, W), np.inf, np.float32)
    lo = np.floor(tri_xy.min(1) - .5).astype(int); hi = np.ceil(tri_xy.max(1) + .5).astype(int)
    a, b, c = tri_xy[:, 0], tri_xy[:, 1], tri_xy[:, 2]
    area = (b[:, 0]-a[:, 0])*(c[:, 1]-a[:, 1]) - (b[:, 1]-a[:, 1])*(c[:, 0]-a[:, 0])
    for t in np.nonzero(np.abs(area) > 1e-9)[0]:
        x0, y0 = max(lo[t, 0], 0), max(lo[t, 1], 0); x1, y1 = min(hi[t, 0], W), min(hi[t, 1], H)
        if x0 >= x1 or y0 >= y1: continue
        X = np.arange(x0, x1) + .5; Y = (np.arange(y0, y1) + .5)[:, None]
        A, B, C = a[t], b[t], c[t]
        w0 = ((B[0]-X)*(C[1]-Y) - (B[1]-Y)*(C[0]-X)) / area[t]
        w1 = ((C[0]-X)*(A[1]-Y) - (C[1]-Y)*(A[0]-X)) / area[t]
        w2 = 1 - w0 - w1
        m = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        if not m.any(): continue
        s = np.s_[y0:y1, x0:x1]
        cnt[s] += m
        if z is not None:
            d = w0*z[t, 0] + w1*z[t, 1] + w2*z[t, 2]
            m &= d < zb[s]; zb[s][m] = d[m]
        w = np.stack([w0[m], w1[m], w2[m]], 1)
        out[s][m] = w @ attrs[t]; tid[s][m] = t
    return out, tid, cnt

def parts(tri, n):
    """Connected component per vertex, so strokes never bleed between separate pieces."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    i = np.concatenate([tri[:, 0], tri[:, 1]]); j = np.concatenate([tri[:, 1], tri[:, 2]])
    return connected_components(coo_matrix((np.ones(len(i)), (i, j)), (n, n)), directed=False)[1]

def norm(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)

def load_mesh(path, keep_group, force_uv, exclude='', clips=''):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ext = os.path.splitext(path)[1].lower()
    {'.obj': lambda: bpy.ops.wm.obj_import(filepath=path, use_split_groups=True),
     '.glb': lambda: bpy.ops.import_scene.gltf(filepath=path), '.gltf': lambda: bpy.ops.import_scene.gltf(filepath=path),
     '.fbx': lambda: bpy.ops.wm.fbx_import(filepath=path),
     '.blend': lambda: bpy.ops.wm.open_mainfile(filepath=path, use_scripts=False)}[ext]()
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH' and (not keep_group or o.name.split('.')[0].endswith(keep_group))]
    if any(o.type == 'ARMATURE' for o in bpy.context.scene.objects):          # drop stray helpers such as bone shapes
        obs = [o for o in obs if o.parent or any(m.type == 'ARMATURE' for m in o.modifiers)]
    if exclude: obs = [o for o in obs if not re.search(exclude, o.name)]
    if not obs: sys.exit('no mesh found')
    for o in [o for o in bpy.context.scene.objects if o.type == 'MESH' and o not in obs]: bpy.data.objects.remove(o)
    for o in obs:                                                             # props parented to a bone become skinned to it
        if o.parent_type == 'BONE' and o.parent_bone:
            rig, b = o.parent, o.parent_bone; rig.data.pose_position = 'REST'; bpy.context.view_layer.update()
            M = o.matrix_world.copy(); o.vertex_groups.clear(); o.vertex_groups.new(name=b).add(range(len(o.data.vertices)), 1.0, 'REPLACE')
            o.parent_type = 'OBJECT'; o.parent = rig; o.matrix_world = M
            if not any(m.type == 'ARMATURE' for m in o.modifiers): o.modifiers.new('Armature', 'ARMATURE').object = rig
    if clips:
        for act in list(bpy.data.actions):
            if not re.fullmatch(clips, act.name): bpy.data.actions.remove(act)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    rigs = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']
    for r in rigs: r.data.pose_position = 'REST'
    if not rigs: bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=1e-6)
    bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.mesh.delete_loose()
    if force_uv or not ob.data.uv_layers:
        # stroke layout goes in UV0 so engine tangents match it; the source layout moves to UV1 for albedo
        bpy.ops.object.mode_set(mode='OBJECT'); ul = ob.data.uv_layers
        if len(ul):
            src = np.empty(len(ob.data.loops)*2, np.float32); ul[0].data.foreach_get('uv', src)
            while len(ul) > 1: ul.remove(ul[-1])
            ul[0].name = 'StrokeUV'; ul.new(name='SourceUV'); ul['SourceUV'].data.foreach_set('uv', src)
        else: ul.new(name='StrokeUV')
        ul['StrokeUV'].active = True; ul['StrokeUV'].active_render = True; bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.003)
        bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=0.0015)
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.shade_smooth()
    for r in rigs: r.select_set(True)
    me = ob.data; me.calc_tangents()
    n, L, T = len(me.vertices), len(me.loops), len(me.polygons)
    g = lambda col, attr, k, N: (lambda a: (col.foreach_get(attr, a), a)[1])(np.empty(N*k, np.float32)).reshape(N, k)
    co = g(me.vertices, 'co', 3, n); idx = np.empty(L, np.int32); me.loops.foreach_get('vertex_index', idx)
    d = dict(co=co, tri=idx.reshape(T, 3), vn=g(me.vertices, 'normal', 3, n),
             tan=g(me.loops, 'tangent', 3, L).reshape(T, 3, 3), sign=g(me.loops, 'bitangent_sign', 1, L).reshape(T, 3, 1),
             uv=g(me.uv_layers.active.data, 'uv', 2, L).reshape(T, 3, 2))
    return ob, d

def direction_field(d, iters, along):
    """Sign-free tangent field: principal curvature per face, smoothed as 3x3 tensors."""
    co, tri, vn = d['co'], d['tri'], d['vn']; P, N = co[tri], vn[tri]
    fn = norm(np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0])); e = norm(P[:, 1]-P[:, 0]); f = np.cross(fn, e)
    E = np.stack([P[:, 1]-P[:, 0], P[:, 2]-P[:, 1], P[:, 0]-P[:, 2]], 1); dN = np.stack([N[:, 1]-N[:, 0], N[:, 2]-N[:, 1], N[:, 0]-N[:, 2]], 1)
    x, y = (E*e[:, None]).sum(-1), (E*f[:, None]).sum(-1); p, q = (dN*e[:, None]).sum(-1), (dN*f[:, None]).sum(-1)
    A = np.zeros((len(tri), 6, 3)); A[:, :3, 0] = x; A[:, :3, 1] = y; A[:, 3:, 1] = x; A[:, 3:, 2] = y
    r = np.concatenate([p, q], 1)[..., None]; At = A.transpose(0, 2, 1)
    s = np.linalg.solve(At @ A + 1e-9*np.eye(3), At @ r)[..., 0]
    S = np.stack([np.stack([s[:, 0], s[:, 1]], 1), np.stack([s[:, 1], s[:, 2]], 1)], 1)
    w, V = np.linalg.eigh(S); o = np.argsort(np.abs(w), 1); k = o[:, 0] if along else o[:, 1]
    v = V[np.arange(len(S)), :, k]; dr = v[:, :1]*e + v[:, 1:]*f
    conf = np.abs(np.abs(w[:, 0]) - np.abs(w[:, 1])) * np.linalg.norm(np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]), axis=1)
    T = np.zeros((len(co), 3, 3)); o3 = dr[:, :, None]*dr[:, None, :]*conf[:, None, None]
    for k in range(3): np.add.at(T, tri[:, k], o3)
    ed = np.unique(np.sort(np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]), 1), axis=0)
    I = np.eye(3) - vn[:, :, None]*vn[:, None, :]
    for _ in range(iters):
        M = T.copy(); np.add.at(M, ed[:, 0], T[ed[:, 1]]); np.add.at(M, ed[:, 1], T[ed[:, 0]])
        T = I @ M @ I; T /= np.maximum(np.trace(T, axis1=1, axis2=2), 1e-20)[:, None, None]
    # detail measure: strongest curvature, lightly smoothed over the mesh
    kf = np.abs(w).max(1); kv = np.zeros(len(co)); c = np.zeros(len(co))
    for j in range(3): np.add.at(kv, tri[:, j], kf); np.add.at(c, tri[:, j], 1)
    kv /= np.maximum(c, 1)
    for _ in range(6):
        m = kv.copy(); c = np.ones(len(co))
        for a, b in ((0, 1), (1, 0)): np.add.at(m, ed[:, a], kv[ed[:, b]]); np.add.at(c, ed[:, a], 1)
        kv = m/c
    return np.linalg.eigh(T)[1][:, :, 2], kv

def scatter(d, field, size, spacing, rng):
    """Poisson-disk seeds on the surface."""
    from scipy.spatial import cKDTree
    P = d['co'][d['tri']]; ar = np.linalg.norm(np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]), axis=1)/2
    sf = size[d['tri']].mean(1); q = ar/sf**2; M = int(8*q.sum()/spacing**2); t = rng.choice(len(ar), M, p=q/q.sum())
    r = np.sqrt(rng.random(M)); s = rng.random(M); w = np.stack([1-r, r*(1-s), r*s], 1)[:, :, None]
    p = (P[t]*w).sum(1); n = norm((d['vn'][d['tri'][t]]*w).sum(1))
    F = field[d['tri'][t]]; F = F*np.sign((F*F[:, :1]).sum(-1, keepdims=True)+1e-9)
    f = (F*w).sum(1); f = norm(f-(f*n).sum(1, keepdims=True)*n)
    z = (size[d['tri'][t]]*w[..., 0]).sum(1); nb = cKDTree(p).query_ball_point(p, spacing*.75*z, workers=-1); pt = d['part'][d['tri'][t, 0]]; alive = np.ones(M, bool); keep = []
    for i in range(M):
        if alive[i]: keep.append(i); j = np.asarray(nb[i]); alive[j[pt[j] == pt[i]]] = False
    return p[keep], n[keep], f[keep], z[keep], d['part'][d['tri'][t[keep], 0]]

def stamp(u, v, sid, seed=0):
    """Brush footprint in stroke space: (coverage 0..1, height 0..1). Bristles run along u."""
    h = lambda k: np.modf(np.abs(np.sin(k*127.1+sid*311.7+seed)*43758.5453))[0]
    b = v*7+7; i = np.floor(b); fr = b-i; fr = fr*fr*(3-2*fr); br = h(i)*(1-fr)+h(i+1)*fr
    edge = 1 - np.abs(v)**2.5 - np.abs(u*(1+.35*(br-.5)*np.sign(u)))**4
    cov = np.clip(edge*6, 0, 1); return cov, cov*(.45+.55*br)

def paint(p, n, part, seeds, L, Wd, rng, K=28, chunk=300000):
    """Top-most covering stroke for each surface point."""
    from scipy.spatial import cKDTree
    sp, sn, sf, sz0, spt = seeds; tree = cKDTree(sp); M = len(sp)
    pri = np.empty(M, np.float32); pri[np.argsort(-sz0*(1+.6*rng.random(M)))] = np.arange(M)   # broad strokes first, detail on top
    sid = ((rng.permutation(M)+.5)/M).astype(np.float32); jit = (rng.random((M, 2))-.5)
    a = jit[:, :1]*.7; sb = np.cross(sn, sf); sf2 = np.cos(a)*sf+np.sin(a)*sb; sb2 = np.cross(sn, sf2); sz = sz0*(1+.5*jit[:, 1])
    oi = np.full(len(p), -1, np.int32); oh = np.zeros(len(p), np.float32)
    for s in range(0, len(p), chunk):
        q = p[s:s+chunk]; dist, k = tree.query(q, K, workers=-1)
        dl = q[:, None]-sp[k]; u = (dl*sf2[k]).sum(-1)/(L*sz[k]); v = (dl*sb2[k]).sum(-1)/(Wd*sz[k])
        cov, h = stamp(u, v, sid[k]); ok = (cov > .5) & ((n[s:s+chunk][:, None]*sn[k]).sum(-1) > .35) & (spt[k] == part[s:s+chunk][:, None])
        sc = np.where(ok, pri[k], -1); b = sc.argmax(1); r = np.arange(len(q)); hit = sc[r, b] >= 0
        oi[s:s+chunk] = np.where(hit, k[r, b], -1); oh[s:s+chunk] = np.where(hit, h[r, b], 0)
    return oi, oh, sid

def main():
    ap = argparse.ArgumentParser(); A = ap.add_argument
    A('mesh'); A('out'); A('--size', type=int, default=2048); A('--strokes-per-height', type=float, default=45)
    A('--aspect', type=float, default=2.6); A('--seed', type=int, default=7); A('--smooth', type=int, default=40)
    A('--min-size', type=float, default=.28, help='smallest stroke relative to the base size'); A('--detail', type=float, default=.55)
    A('--around', action='store_true', help='strokes wrap the form instead of following it')
    A('--keep-group', default=''); A('--exclude', default='', help='regex of object names to leave out'); A('--clips', default='', help='regex of animation clips to keep')
    A('--stroke-width', type=float, default=0, help='base stroke width in metres; overrides --strokes-per-height')
    A('--fbx-anim', action='store_true', help='also write clips into the FBX'); A('--force-uv', action='store_true')
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True); rng = np.random.default_rng(a.seed); T0 = time.time(); tm = {}
    def lap(k, t=[T0]): tm[k] = round(time.time()-t[0], 2); t[0] = time.time()
    ob, d = load_mesh(os.path.abspath(a.mesh), a.keep_group, a.force_uv, a.exclude, a.clips); N = a.size
    chk = lambda: raster(d['uv']*512, np.zeros((len(d['uv']), 3, 1)), 512, 512)[2]
    c = chk(); ov = float((c > 1).sum()/max((c > 0).sum(), 1)); out01 = bool((d['uv'] < -1e-3).any() or (d['uv'] > 1.001).any()); rebuilt = a.force_uv
    if not a.force_uv and (ov > .02 or out01):       # shared or tiled UVs cannot hold unique strokes
        ob, d = load_mesh(os.path.abspath(a.mesh), a.keep_group, True, a.exclude, a.clips); rebuilt = True
    lap('load_uv')
    field, curv = direction_field(d, a.smooth, not a.around); lap('direction')
    at = np.concatenate([d['co'][d['tri']], d['vn'][d['tri']], d['tan'], d['sign']], -1)
    xy = d['uv'].copy(); xy[..., 1] = 1-xy[..., 1]
    buf, tid, cnt = raster(xy*N, at, N, N); m = tid >= 0; lap('uv_raster')
    height = np.ptp(d['co'], axis=0).max(); W = a.stroke_width or height/a.strokes_per_height; L = W*a.aspect/2
    d['part'] = parts(d['tri'], len(d['co'])); size = np.clip(a.detail/np.maximum(curv*W, 1e-6), a.min_size, 1)
    seeds = scatter(d, field, size, W*.62, rng); lap('scatter')
    p, n = buf[m][:, :3], norm(buf[m][:, 3:6]); idx, h, sid = paint(p, n, d['part'][d['tri'][tid[m], 0]], seeds, L, W/2, rng); lap('paint')
    sn = np.where(idx[:, None] >= 0, seeds[1][idx], n)
    t = buf[m][:, 6:9]; t = norm(t-(t*n).sum(1, keepdims=True)*n); bt = np.cross(n, t)*np.sign(buf[m][:, 9:10])
    ts = np.stack([(sn*t).sum(1), (sn*bt).sum(1)], 1)
    img = np.zeros((N, N, 4), np.float32); img[..., :2] = .5
    img[m] = np.concatenate([ts*.5+.5, h[:, None], np.where(idx >= 0, sid[idx], .5)[:, None]], 1)
    from scipy.ndimage import distance_transform_edt
    dd, ii = distance_transform_edt(~m, return_indices=True); g = dd < 16; img[g] = img[ii[0][g], ii[1][g]]; lap('pack')
    from PIL import Image
    Image.fromarray((np.clip(img, 0, 1)*255+.5).astype(np.uint8), 'RGBA').save(os.path.join(a.out, 'stroke_map.png'))
    np.savez(os.path.join(a.out, 'bake.npz'), img=img.astype(np.float32), height=height, W=W, L=L, **d)
    import bpy
    src = [i for i in bpy.data.images if i.size[0] > 0 and i.type == 'IMAGE' and not re.search('normal|rough|metal|orm', i.name, re.I)]
    if src:
        src[0].filepath_raw = os.path.join(os.path.abspath(a.out), 'albedo.png'); src[0].file_format = 'PNG'; src[0].save()
    for o in bpy.context.selected_objects:
        if o.type == 'ARMATURE': o.data.pose_position = 'POSE'          # rest pose was only for baking; clips must export posed
    bpy.ops.export_scene.gltf(filepath=os.path.join(os.path.abspath(a.out), 'mesh.glb'), export_tangents=True, use_selection=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(os.path.abspath(a.out), 'mesh.fbx'), use_selection=True, use_tspace=True, add_leaf_bones=False, bake_anim=a.fbx_anim); lap('export')
    rep = dict(triangles=len(d['tri']), vertices=len(d['co']), source_uv_overlap=round(ov, 4), uv_out_of_range=out01, uv_rebuilt=rebuilt,
               atlas_used=round(float(m.mean()), 3), parts=int(d['part'].max()+1), strokes=len(seeds[0]), smallest_stroke=round(float(seeds[3].min()), 2), rigs_kept=sum(o.type == 'ARMATURE' for o in bpy.context.selected_objects), skin_weights=len(ob.vertex_groups), texels_covered=round(float((idx >= 0).mean()), 4),
               max_stroke_tilt_deg_p95=round(float(np.degrees(np.arccos(np.clip(np.percentile((sn*n).sum(1), 5), -1, 1)))), 1),
               seconds=tm, total_seconds=round(time.time()-T0, 1))
    json.dump(rep, open(os.path.join(a.out, 'report.json'), 'w'), indent=1); print(json.dumps(rep))
if __name__ == '__main__': main()
