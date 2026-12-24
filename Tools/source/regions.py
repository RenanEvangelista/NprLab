"""Bakes colour regions, ink seams and material class into one texture: RGB display-space colour, A = 0 matte, .5 gloss, 1 emissive."""
import bpy, json, numpy as np, cv2, os, sys; os.chdir(os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, '..'); from bake_stroke_map import raster; from scipy.ndimage import distance_transform_edt as edt
H_ = lambda s: np.array([int(s[i:i+2], 16) for i in (0, 2, 4)])/255.
bpy.ops.wm.open_mainfile(filepath='build/hero.blend'); me = bpy.data.meshes['Hero']; n = len(me.polygons); reg, prt = np.empty(n, np.int32), np.empty(n, np.int32); me.attributes['region'].data.foreach_get('value', reg); me.attributes['part'].data.foreach_get('value', prt); c0 = np.empty(n*3, np.float32); me.polygons.foreach_get('center', c0)
z = np.load('build/Hero/bake.npz'); tri, co, uv = z['tri'], z['co'], z['uv']; assert len(tri) == n and np.abs(co[tri].mean(1)-c0.reshape(-1, 3)).max() < 1e-3
N = 2048; h = json.load(open('build/hero.json')); xy = uv.copy(); xy[..., 1] = 1-xy[..., 1]; P, tid, _ = raster(xy*N, co[tri], N, N); m = tid >= 0; R_ = P[m]; mt = reg[tid[m]].copy(); pt = prt[tid[m]]
fz = np.abs(R_[:, 0]); leg = (mt == 0) & (R_[:, 2] < h['crotch']+.05) & (R_[:, 2] > h['knee']+.04) & (fz-h['tx']*1.02 > .034); mt[leg] = 1; vy = R_[:, 2]-h['hz']; vis = (mt == 3) & (vy > .024+.30*fz) & (vy < .040+fz*.62) & (R_[:, 1] < h['hy']-.02) & (fz > .012) & (fz < .062); mt[vis] = 4
C = np.array([H_(x) for x in ('3a3560', '18c7d8', '2c2850', '4a4380', 'eaffff', '43265e', '2f55c9', 'e0216f', 'ffb21a', 'bff7ff', 'c22a55')]); cls = np.array([0, .5, .5, .5, 1, .5, .5, 0, 0, 1, 0])
rm = np.full((N, N), -1, np.int32); rm[m] = mt; e = np.zeros((N, N), bool)
for ax in (0, 1): r2 = np.roll(rm, 1, ax); d = (rm != r2) & (rm >= 0) & (r2 >= 0); e |= d | np.roll(d, -1, ax)
ink = np.clip(2.4-edt(~e), 0, 1)*m*(rm != 4); img = np.zeros((N, N, 4)); img[m, :3] = C[mt]; img[m, 3] = cls[mt]; img[..., :3] = img[..., :3]*(1-ink[..., None])+H_('0d0730')*ink[..., None]; img[..., 3] *= 1-(ink > .5)
d, ii = edt(~m, return_indices=True); g = d < 24; img[g] = img[ii[0][g], ii[1][g]]; cv2.imwrite('build/Hero/albedo.png', (img[..., [2, 1, 0, 3]]*255+.5).astype(np.uint8)); print('regions', np.bincount(mt))
# city, exported untouched so the shader can use the same world-space rules
src = open('render.py').read(); a = src.index("B, BT, BM = [], [], []"); b = src.index("nb = len(BT)"); ns = dict(np=np, box=None); from shot import box, norm; ns.update(box=box, norm=norm); exec(src[a:b].replace('np.arange(-8, 8.01, .4), np.arange(-3.2, 3.21, .4)', 'np.arange(-10, 10.01, .8), np.arange(-9.6, 3.21, .8)'), ns)
bpy.ops.wm.read_factory_settings(use_empty=True)
for nm, f in (('City', ns['BM'] == 22), ('Roof', ns['BM'] != 22)):
    T = ns['BT'][f]; u, inv = np.unique(T, return_inverse=True); V = ns['B'][T].reshape(-1, 3) if nm == 'City' else ns['B'][T].reshape(-1, 3); me = bpy.data.meshes.new(nm); me.from_pydata(V.tolist(), [], np.arange(len(V)).reshape(-1, 3).tolist()); bm_ = me; o = bpy.data.objects.new(nm, me); bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.object.mode_set(mode='OBJECT'); print(nm, len(me.polygons))
bpy.ops.export_scene.fbx(filepath='build/city.fbx', bake_anim=False, mesh_smooth_type='FACE')
