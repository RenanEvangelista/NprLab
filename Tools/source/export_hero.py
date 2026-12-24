"""Writes hero.blend (skinned, animated) and city.blend from the approved look-dev shot."""
import bpy, sys, numpy as np, json
from mathutils import Matrix
sys.argv = [sys.argv[0]]; from shot import *; import pose_test as pt
AIM, TW = pt.AIM, pt.TW
out, hd, sd, be, bg_, h = pt.hero_mesh(); Rw, T, TT = pose(h, AIM, TW); bones = h['bones']; nb = len(bones); ix = bones.index
def inv(b, X): A = T[b]; return (X-A[:, 3])@A[:, :3]                                    # posed -> rest of bone b
lo = min((skin(p, TT))[:, 2].min() for p in h['parts'][:3]); co, tri, mat, w, prt = [], [], [], [], []; n = 0
for i, o in enumerate(out):
    if i < len(h['parts']):
        p = h['parts'][i]; X, Wt = p['co'].copy(), p['w']
        if i in (h['tail_part'][0], h['tail_part'][0]+1): X = inv('pelvis', o['co']+[0, 0, lo])
    else:
        b = 'spine_03' if o['mat'][0] == 8 and len(o['co']) > 200 else 'hand_r'; X = inv(b, o['co']+[0, 0, lo]); Wt = np.zeros((len(X), nb)); Wt[:, ix(b)] = 1
    co.append(X); tri.append(o['tri']+n); mat.append(o['mat']); w.append(Wt); prt.append(np.full(len(X), i)); n += len(X)
# extra bones: scarf and coat chains that sway, and markers for the blade
def bone(b, p, a, c): bones.append(b); h['par'][b] = p; h['head'][b] = np.array(a); h['tail'][b] = np.array(c)
sheets = []
for i in range(len(w)):
    if mat[i][0] == 8 and len(co[i]) > 600: sheets.append((i, 'scarf%d' % len([q for q in sheets]), 'spine_03', np.tile(np.repeat(np.linspace(0, 1, 70), 9), 2), 3))
tp = h['tail_part'][0]
for i in (tp, tp+1): sheets.append((i, 'coat', 'pelvis', h['tail_part'][3], 3))
nb0 = len(bones); done = {}
for i, nm, par, t, k in sheets:
    if nm in done: continue
    pts = [co[i][np.abs(t-q) < .05].mean(0) if (np.abs(t-q) < .05).any() else co[i][np.argmin(np.abs(t-q))] for q in np.linspace(.04, 1, k+1)]
    for j in range(k): bone(f'{nm}_{j}', par if j == 0 else f'{nm}_{j-1}', pts[j], pts[j+1])
    done[nm] = 1
bone('blade_base', 'hand_r', inv('hand_r', hd+[0, 0, lo]+sd*.07), inv('hand_r', hd+[0, 0, lo]+sd*.17)); bone('blade_tip', 'hand_r', inv('hand_r', hd+[0, 0, lo]+sd*1.28+be*.10), inv('hand_r', hd+[0, 0, lo]+sd*1.38+be*.10))
w = [np.c_[q, np.zeros((len(q), len(bones)-nb0))] for q in w]
for i, nm, par, t, k in sheets:
    c = np.clip(t*k, 0, k-1e-6); w[i][:] = 0; edge = np.clip(t/.10, 0, 1); w[i][:, ix(par)] = 1-edge
    for j in range(k): w[i][:, ix(f'{nm}_{j}')] += edge*np.clip(1-np.abs(c-.5-j) if 0 < j < k-1 else np.where((c < .5) if j == 0 else (c > k-.5), 1, 1-np.abs(c-.5-j)), 0, 1)
    w[i] /= w[i].sum(1, keepdims=True)
def sway(ph, amp):
    o = {}
    for nm, a, q in (('scarf0', 1., 0.), ('scarf1', 1.1, 1.3), ('coat', .55, 2.1)):
        for j in range(3): o[f'{nm}_{j}'] = ((-.75, .55, .25) if j % 2 else (-.6, .7, .1), amp*a*(.7+.5*j)*(np.sin(ph+q-j*1.1)-np.sin(q-j*1.1)))
    return o
co, tri, mat, w, prt = map(np.concatenate, (co, tri, mat, w, prt))
# ---- poses as bone directions
L = lambda d: {k: np.array(v, float) for k, v in d.items()}
fing = lambda s, c: {f'{f}_{j}_{s}': v for f in ('index', 'middle', 'ring', 'pinky') for j, v in zip(('01', '02', '03'), c)}
grip = [(-.45, -.55, -.7), (.45, .1, -.8), (.7, .4, .3)]
def stance(lean=.12, bob=0, sway=0):
    return L(dict(pelvis=(sway, -.05, 1), spine_01=(sway, -lean, 1), spine_02=(0, -lean, 1), spine_03=(0, -lean-.05, 1), neck_01=(0, -.35, 1), head=(0, -.10, 1), clavicle_r=(-1, -.1, .1), clavicle_l=(1, -.1, .1),
      upperarm_r=(-.55, -.10, -.85), lowerarm_r=(-.35, -.75, -.55), hand_r=(-.25, -.8, -.5), upperarm_l=(.50, .10, -.86), lowerarm_l=(.28, -.45, -.85), hand_l=(.15, -.5, -.85), thigh_r=(-.22, -.28, -1), calf_r=(-.05, .20, -1), foot_r=(-.2, -.80, -.55), ball_r=(-.2, -1, 0), thigh_l=(.30, .16, -1), calf_l=(.10, .32, -1), foot_l=(.35, -.75, -.55), ball_l=(.3, -1, 0))) | L(fing('r', [(-.2, -.5, -.85), (.5, .3, -.7), (.6, .6, .2)])) | L(fing('l', [(.1, -.45, -.9), (.05, -.2, -1), (0, .1, -1)]))
def cyc(ph, st, knee, arm, lean, w_=.12):
    p = stance(lean); s, c = np.sin(ph), np.cos(ph)
    for sd_, sg, q in (('r', -1, 1), ('l', 1, -1)):
        a = s*q; lift = max(0, c*q); p['thigh_'+sd_] = np.array([sg*w_, -st*a-.12*lift, -1]); p['calf_'+sd_] = np.array([sg*.03, st*.55*(-a)*.6+knee*(.25+lift), -1]); p['foot_'+sd_] = np.array([sg*.12, -.85, -.5-.6*lift]); p['ball_'+sd_] = np.array([sg*.1, -1, -.1-.4*max(0, -a)])
        if sd_ == 'l': p['upperarm_l'] = np.array([.42, st*a*.9*arm, -1]); p['lowerarm_l'] = np.array([.05, -.9*arm+st*a*.4, -.45])
        else: p['upperarm_r'] = np.array([-.55, .35+st*a*.35*arm, -.8]); p['lowerarm_r'] = np.array([-.55, .25+.25*a, -.7]); p['hand_r'] = np.array([-.5, .35, -.7])
    p['pelvis'] = np.array([.03*s, -.06-.3*lean, 1]); p['spine_03'] = np.array([-.05*s, -lean*1.3, 1]); return p
def mix(a, b, t): return {k: norm(norm(a.get(k, b.get(k)))*(1-t)+norm(b.get(k, a.get(k)))*t) for k in set(a) | set(b)}
hit = L(AIM); idle = stance()
wind = idle | L(dict(pelvis=(-.1, .1, 1), spine_01=(.12, .05, 1), spine_02=(.18, .1, 1), spine_03=(.2, .1, 1), head=(-.1, -.35, 1), upperarm_r=(.05, -.55, .70), lowerarm_r=(.80, .25, .55), hand_r=(.75, .45, .35), upperarm_l=(.35, -.85, .05), lowerarm_l=(-.35, -.9, .2), hand_l=(-.3, -.9, .2), thigh_r=(-.35, -.65, -.8), calf_r=(-.05, .55, -1), thigh_l=(.35, .35, -.9), calf_l=(.2, .75, -.8)))
low = mix(hit, idle, .45) | L(dict(upperarm_r=(-.75, .35, -.45), lowerarm_r=(-.8, .45, -.35), hand_r=(-.75, .5, -.35)))
FPS = 24; clips = {}
clips['Idle'] = [(stance(.12+.025*np.sin(2*np.pi*i/36), 0, .012*np.sin(2*np.pi*i/36)), {}, 0) for i in range(37)]
clips['Walk'] = [(cyc(2*np.pi*i/26, .42, .35, .5, .10), {}, 0) for i in range(27)]
clips['Run'] = [(cyc(2*np.pi*i/16, .95, 1.0, 1.0, .38, .08), {}, .05*abs(np.sin(2*np.pi*i/16))) for i in range(17)]
keys = [(0, idle, {}, 0), (6, wind, dict(spine_03=-35, spine_02=-15), 0), (8, wind, dict(spine_03=-40, spine_02=-18), 0), (10, hit, TW, .10), (18, hit, TW, .06), (23, low, dict(spine_03=22, spine_02=10), 0), (31, idle, {}, 0)]
fr = []
for i in range(32):
    k = max(j for j in range(len(keys)) if keys[j][0] <= i); a = keys[k]; b = keys[min(k+1, len(keys)-1)]; t = 0 if a is b else (i-a[0])/(b[0]-a[0]); t = t*t*(3-2*t); fr.append((mix(a[1], b[1], t), {q: a[2].get(q, 0)*(1-t)+b[2].get(q, 0)*t for q in set(a[2]) | set(b[2])}, a[3]*(1-t)+b[3]*t))
clips['Slash'] = fr
# ---- blender
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = FPS
arm = bpy.data.armatures.new('Rig'); rig = bpy.data.objects.new('Rig', arm); sc.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
for b in bones:
    e = arm.edit_bones.new(b); e.head = h['head'][b]; e.tail = h['tail'][b]
    if e.length < .01: e.tail = e.head+e.tail*0+type(e.head)((0, 0, .05))
for b in bones:
    if h['par'][b]: arm.edit_bones[b].parent = arm.edit_bones[h['par'][b]]
bpy.ops.object.mode_set(mode='OBJECT')
me = bpy.data.meshes.new('Hero'); me.from_pydata(co.tolist(), [], tri.tolist()); ob = bpy.data.objects.new('Hero', me); sc.collection.objects.link(ob); ob.parent = rig; ob.modifiers.new('Armature', 'ARMATURE').object = rig
me.polygons.foreach_set('material_index', np.zeros(len(tri), np.int32)); at = me.attributes.new('region', 'INT', 'FACE'); at.data.foreach_set('value', mat.astype(np.int32)); at = me.attributes.new('part', 'INT', 'FACE'); at.data.foreach_set('value', prt[tri[:, 0]].astype(np.int32))
for j, b in enumerate(bones):
    k = np.nonzero(w[:, j] > .004)[0]
    if len(k):
        g = ob.vertex_groups.new(name=b)
        for q in k: g.add([int(q)], float(w[q, j]), 'REPLACE')
R0 = {b: np.array(arm.bones[b].matrix_local) for b in bones}; M4 = lambda A: np.vstack([A, [0, 0, 0, 1]]); rig.animation_data_create(); foot = h['parts'][0]; ws = [i for i, p in enumerate(h['parts']) if (p['mat'] == 5).all()]
for name, frames in clips.items():
    act = bpy.data.actions.new(name); rig.animation_data.action = act; cyc_, amp_ = dict(Idle=(1, 7), Walk=(1, 10), Run=(1, 13), Slash=(2, 12))[name]
    for i, (aim, tw, up) in enumerate(frames):
        _, T0, TT0 = pose(h, aim, tw); lo_ = min(skin(h['parts'][k], TT0[:h['parts'][k]['w'].shape[1]])[:, 2].min() for k in ws); _, T1, _ = pose(h, aim, tw, hip=(0, 0, up-lo_), swing=sway(2*np.pi*cyc_*i/(len(frames)-1), amp_))
        for b in bones:
            pb = rig.pose.bones[b]; p = h['par'][b]; P = M4(T1[b])@R0[b]; base = R0[b] if not p else M4(T1[p])@R0[p]@np.linalg.inv(R0[p])@R0[b]; pb.rotation_mode = 'QUATERNION'; pb.matrix_basis = Matrix((np.linalg.inv(base)@P).tolist())
            pb.keyframe_insert('rotation_quaternion', frame=i+1)
            if not p or b == 'pelvis': pb.keyframe_insert('location', frame=i+1)
    act.use_fake_user = True
rig.animation_data.action = bpy.data.actions['Idle']; bpy.ops.wm.save_as_mainfile(filepath='build/hero.blend')
json.dump(dict(hz=h['hz'], hy=h['hy'], knee=h['knee'], tx=h['tx'], crotch=h['crotch']), open('build/hero.json', 'w')); print('hero', len(co), len(tri), 'root', [b for b in bones if not h['par'][b]])
