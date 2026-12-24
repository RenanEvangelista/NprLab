"""Skinned test: plays clips from a baked FBX in the set, renders strokes on the CPU, scores pops on the moving surface."""
import sys, os, json, subprocess, numpy as np, cv2, bpy
from preview_stroke_map import Scene, camera, raster, norm, sample
def posed(o, me0uv, dg):
    e = o.evaluated_get(dg); m = e.to_mesh(); m.transform(o.matrix_world); m.calc_tangents(uvmap=me0uv); n, L = len(m.vertices), len(m.loops)
    g = lambda c, a, k, N: (lambda b: (c.foreach_get(a, b), b)[1])(np.empty(N*k, np.float32)).reshape(N, k)
    i = np.empty(L, np.int32); m.loops.foreach_get('vertex_index', i); r = dict(co=g(m.vertices, 'co', 3, n), vn=g(m.vertices, 'normal', 3, n), tri=i.reshape(-1, 3), tan=g(m.loops, 'tangent', 3, L).reshape(-1, 3, 3), sign=g(m.loops, 'bitangent_sign', 1, L).reshape(-1, 3, 1)); e.to_mesh_clear(); return r
def attrs(d): return np.concatenate([d['co'][d['tri']], d['vn'][d['tri']], d['tan'], d['sign'], d['uv']], -1)
if __name__ == '__main__':
    baked, court, out = sys.argv[1:4]; ch, st = Scene(baked+'/bake.npz'), Scene(court+'/bake.npz'); os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.wm.fbx_import(filepath=baked+'/mesh.fbx')
    o = [x for x in bpy.context.scene.objects if x.type == 'MESH'][0]; rig = [x for x in bpy.context.scene.objects if x.type == 'ARMATURE'][0]
    if not rig.animation_data: rig.animation_data_create()
    W, H = 960, 540; res = {}; vid = cv2.VideoWriter(out+'/t.avi', cv2.VideoWriter_fourcc(*'MJPG'), 30, (W, H)); G = 0; stat_at = st.at
    for name, secs in (('Idle', .8), ('Running_A', 1.4), ('1H_Melee_Attack_Slice_Diagonal', 1.0), ('1H_Melee_Attack_Chop', 1.0)):
        act = [a for a in bpy.data.actions if a.name.endswith(name)][0]; rig.animation_data.action = act
        if hasattr(rig.animation_data, 'action_slot') and act.slots: rig.animation_data.action_slot = act.slots[0]
        f0, f1 = act.frame_range; prev = None; pop = {'stroke': [], 'smooth': []}
        for k in range(int(secs*30)):
            t = f0+(k*24/30) % (f1-f0); bpy.context.scene.frame_set(int(t), subframe=t % 1)
            d = posed(o, 'StrokeUV', bpy.context.evaluated_depsgraph_get()); d['uv'] = ch.d['uv']; at = attrs(d); at = at.copy(); at[..., :3] *= .8
            cam = camera(-24+G*.25, 5.6, np.array([0, 0, 1.0]), W, H, pitch=9, fov=36); eye, proj = cam
            A = np.concatenate([stat_at, at]); P = A[..., :3]; xy, z = proj(P); keep = (z > .3).all(1); w = 1/z[..., None]
            b, tid, _ = raster(xy[keep], np.concatenate([A*w, w], -1)[keep], W, H, -w[..., 0][keep]); tid = np.where(tid >= 0, np.nonzero(keep)[0][tid], -1); m = tid >= 0; b[m, :-1] /= b[m, -1:]; zz = 1/np.where(m, b[..., -1], 1)
            y = np.linspace(0, 1, H)[:, None, None]; bg = np.broadcast_to((1-y)*np.array([.30, .33, .50])+y*np.array([.72, .55, .52]), (H, W, 3)); fr = {}
            isc = tid >= len(stat_at); pics = {}
            for mode in pop:
                img = bg.copy()
                for S, mk, alb in ((st, m & ~isc, np.array([.62, .58, .66])), (ch, isc, None)):
                    if not mk.any(): continue
                    p, n, v = S.smooth(b, mk, eye); sn, h, sid = (n, np.full(len(n), .6), np.full(len(n), .5)) if mode == 'smooth' else S.strokes(b, mk, zz, H)
                    c = S.shade(n, sn, h, sid, v, 'stroke' if mode == 'stroke' else 'smooth')
                    if S is st: g = c@np.array([.4, .4, .2]); c = c*.45+g[:, None]*alb*.6
                    img[mk] = c
                pics[mode] = np.clip(img, 0, 1)
            if prev is not None:                                    # same surface point, previous frame
                tt = tid[isc]-len(stat_at); X = b[isc][:, :3]; T = at[tt][..., :3]; e1, e2 = T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]; q = X-T[:, 0]
                d11, d12, d22 = (e1*e1).sum(1), (e1*e2).sum(1), (e2*e2).sum(1); q1, q2 = (q*e1).sum(1), (q*e2).sum(1); den = np.maximum(d11*d22-d12*d12, 1e-14)
                u, v = (d22*q1-d12*q2)/den, (d11*q2-d12*q1)/den; pT = prev['at'][tt][..., :3]; pX = pT[:, 0]+u[:, None]*(pT[:, 1]-pT[:, 0])+v[:, None]*(pT[:, 2]-pT[:, 0])
                pxy, pz = prev['cam'][1](pX); from scipy.ndimage import map_coordinates as mc; c = [pxy[:, 1]-.5, pxy[:, 0]-.5]
                er = cv2.erode(prev['isc'].astype(np.uint8), np.ones((5, 5))); ok = (mc(er.astype(float), c, order=1) > .99) & (np.abs(mc(prev['z'], c, order=1)-pz) < .02) & (cv2.erode(isc.astype(np.uint8), np.ones((5, 5)))[isc] > 0)
                for mode in pop:
                    L = np.array([.2126, .7152, .0722]); pop[mode].append((np.abs(mc(prev[mode]@L, c, order=1)-(pics[mode]@L)[isc])[ok] > .08).mean())
            prev = dict(at=at, cam=cam, isc=isc, z=zz, **pics); vid.write((pics['stroke'][..., ::-1]*255+.5).astype(np.uint8)); G += 1
            if k == int(secs*15): cv2.imwrite(f'{out}/{name}.png', (pics['stroke'][..., ::-1]*255+.5).astype(np.uint8))
        res[name] = {k: round(100*float(np.mean(v)), 2) for k, v in pop.items()}; print(name, res[name], flush=True)
    vid.release(); json.dump(res, open(out+'/animated_stability.json', 'w'), indent=1)
