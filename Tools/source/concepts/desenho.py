"""Transforma as pecas em imagem chapada: o Cycles so entrega mascaras (material, regiao, normal, posicao); a cor exata e pintada em numpy."""
import os
import bpy
import numpy as np
import OpenImageIO as oiio
from mathutils import Matrix, Vector

SS = 3                                                    # amostras por lado de pixel
TINTA = '17121f'
SOMBRA = np.array([.40, .20, .72])                        # segundo tom da rampa do VerseCore.hlsl, em valores de tela
hexa = lambda s: np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)]) / 255.


def grava(img, caminho):
    a = (np.clip(img, 0, 1) * 255 + .5).astype(np.uint8); b = oiio.ImageBuf(oiio.ImageSpec(a.shape[1], a.shape[0], 3, 'uint8'))
    b.set_pixels(oiio.ROI(), a); b.write(caminho)


def le(caminho):
    return oiio.ImageBuf(caminho).get_pixels(oiio.FLOAT)[..., :3]


def camera(nome, olho, alvo, w, h, fov_v=None, orto=None):
    cd = bpy.data.cameras.new(nome); o = bpy.data.objects.new(nome, cd); bpy.context.scene.collection.objects.link(o)
    d = Vector(alvo) - Vector(olho); o.matrix_world = Matrix.Translation(olho) @ d.to_track_quat('-Z', 'Y').to_matrix().to_4x4()
    cd.sensor_fit = 'VERTICAL'; cd.clip_end = 100
    if orto: cd.type = 'ORTHO'; cd.ortho_scale = orto     # altura em metros; w e h iguais no mapa de sombra
    else: cd.angle_y = np.radians(fov_v)
    return o


def passes(cam, w, h, tmp, ss=SS):
    """Uma amostra por pixel, sem filtro: cada pixel pertence a exatamente uma peca."""
    sc = bpy.context.scene; vl = bpy.context.view_layer; r = sc.render; sc.camera = cam; r.engine = 'CYCLES'
    c = sc.cycles; c.device = 'CPU'; c.samples = 1; c.max_bounces = 0; c.pixel_filter_type = 'BOX'; c.use_denoising = False; c.use_adaptive_sampling = False
    for k in ('z', 'normal', 'position', 'material_index', 'object_index'): setattr(vl, 'use_pass_' + k, True)
    r.resolution_x, r.resolution_y, r.resolution_percentage = w * ss, h * ss, 100
    s = r.image_settings; s.media_type = 'MULTI_LAYER_IMAGE'; s.file_format = 'OPEN_EXR_MULTILAYER'; s.color_depth = '32'
    f = os.path.join(tmp, 'passe.exr'); r.filepath = f; bpy.ops.render.render(write_still=True)
    i = oiio.ImageInput.open(f); out = {}; k = 0
    while i.seek_subimage(k, 0):
        out[i.spec().channelnames[0].split('.')[1]] = np.asarray(i.read_image(k, 0, 0, i.spec().nchannels, oiio.FLOAT)); k += 1
    i.close()
    return dict(mat=out['Material Index'][..., 0].round().astype(int), reg=out['Object Index'][..., 0].round().astype(int), n=out['Normal'], p=out['Position'], z=out['Depth'][..., 0])


def luz_visivel(b, luz, tmp, n=1400, tam=3.6, centro=(0, 0, 1.)):
    """Luz ou sombra por pixel: angulo com a luz e sombra projetada por mapa de profundidade."""
    luz = np.array(luz, float) / np.linalg.norm(luz); centro = np.array(centro, float); cam = camera('luz', centro + luz * 6, centro, n, n, orto=tam)
    m = passes(cam, n, n, tmp, 1); R = np.array(cam.matrix_world)[:3, :3]; q = (b['p'] - (centro + luz * 6)) @ R; bpy.data.objects.remove(cam)
    prof = -(m['p'] - (centro + luz * 6)) @ R[:, 2]; prof[m['reg'] == 0] = 1e9; d = np.full(b['z'].shape, False)
    x = (q[..., 0] / tam + .5) * n; y = (.5 - q[..., 1] / tam) * n
    for dx, dy in ((0, 0), (1.5, 0), (-1.5, 0), (0, 1.5), (0, -1.5)):                    # so conta como tapado se todos os vizinhos concordam
        ix, iy = np.clip(x + dx, 0, n - 1).astype(int), np.clip(y + dy, 0, n - 1).astype(int); d |= prof[iy, ix] > -q[..., 2] - .022
    return d & ((b['n'] @ luz) > .12)


def contorno(b, extra=0):
    """Traco onde muda peca, cor, profundidade ou quina."""
    e = np.zeros(b['mat'].shape, bool)
    for ax in (0, 1):
        g = lambda a: np.roll(a, -1, ax)
        z0, z1 = np.where(b['reg'] > 0, b['z'], 50), np.where(g(b['reg']) > 0, g(b['z']), 50)
        rosto = np.isin(b['reg'], (2, 9)) & np.isin(g(b['reg']), (2, 9)); d = ~rosto & (b['reg'] != g(b['reg'])) | (~rosto & (b['mat'] != g(b['mat']))) | (np.abs(z0 - z1) > .035) | (((b['n'] * g(b['n'])).sum(-1) < .45) & (b['reg'] > 0) & (np.abs(z0 - z1) > .002))
        sl = [slice(None)] * 2; sl[ax] = -1; d[tuple(sl)] = False; e |= d
    for _ in range(1 + extra):
        e = e | np.roll(e, 1, 0) | np.roll(e, 1, 1)
    return e


def reduz(a, ss=SS):
    h, w = a.shape[0] // ss, a.shape[1] // ss
    return a[:h * ss, :w * ss].reshape(h, ss, w, ss, -1).mean((1, 3))


def pinta(b, cores, modo, luz=None, traco=0, sombra=SOMBRA):
    """Devolve cor e cobertura. modo: preto, chapado ou dois_tons."""
    m = b['reg'] > 0; T = np.zeros((max(cores) + 1, 3))
    for k, v in cores.items(): T[k] = v
    c = T[np.where(m, b['mat'], 0)]
    if modo == 'preto': c = np.zeros_like(c)
    if modo == 'dois_tons': c = np.where(luz[..., None], c, c * sombra)
    if traco is not None and modo != 'preto':
        e = contorno(b, traco); c = np.where(e[..., None], hexa(TINTA), c); m = m | e
    a = m[..., None].astype(float); A = reduz(a)
    return reduz(c * a) / np.maximum(A, 1e-6), A


def cola(img, c, a, x, y):
    """Cola na tela aceitando sobras para fora."""
    h, w = a.shape[:2]; H, W = img.shape[:2]; x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
    s = (slice(y0 - y, y1 - y), slice(x0 - x, x1 - x)); d = (slice(y0, y1), slice(x0, x1)); img[d] = img[d] * (1 - a[s]) + c[s] * a[s]


_txt = {}


def texto(img, t, x, y, px, cor='17121f', centro=False, negrito=False):
    """Texto com a fonte Inter do Blender, renderizado numa cena separada. y e a linha de base."""
    k = (t, px, negrito)
    if k not in _txt:
        ant = bpy.context.window.scene if bpy.context.window else bpy.context.scene
        sc = bpy.data.scenes.new('txt'); cu = bpy.data.curves.new('t', 'FONT'); cu.body = t; cu.size = 1; cu.offset = .012 if negrito else 0
        fonte = os.path.join(bpy.utils.system_resource('DATAFILES'), 'fonts', 'Inter.woff2'); cu.font = bpy.data.fonts.load(fonte, check_existing=True)
        o = bpy.data.objects.new('t', cu); sc.collection.objects.link(o); mt = bpy.data.materials.new('t'); cu.materials.append(mt)
        sc.view_layers[0].update(); larg = max(v[0] for v in o.bound_box) + .1; w, h = int(larg * px) + 4, int(px * 1.5)
        cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cd.sensor_fit = 'VERTICAL'; cd.ortho_scale = h / px; co = bpy.data.objects.new('c', cd); sc.collection.objects.link(co)
        co.location = (w / px / 2, h / px / 2 - .4, 5); sc.camera = co; sc.render.engine = 'CYCLES'; sc.cycles.samples = 16; sc.cycles.device = 'CPU'; sc.cycles.max_bounces = 0; sc.cycles.use_denoising = False
        sc.render.film_transparent = True; sc.render.resolution_x, sc.render.resolution_y = w, h; s = sc.render.image_settings; s.file_format = 'PNG'; s.color_mode = 'RGBA'
        f = os.path.join(bpy.app.tempdir, 'txt.png'); sc.render.filepath = f; bpy.ops.render.render(write_still=True, scene=sc.name)
        _txt[k] = oiio.ImageBuf(f).get_pixels(oiio.FLOAT)[..., 3:4].copy(); bpy.data.scenes.remove(sc)
        oiio.ImageCache().invalidate_all() if hasattr(oiio, 'ImageCache') else None
    a = _txt[k]; cola(img, np.broadcast_to(hexa(cor), a.shape[:2] + (3,)), a, int(x - (a.shape[1] / 2 if centro else 0)), int(y - px * 1.1)); return a.shape[1]


def retangulo(img, x0, y0, x1, y1, cor):
    img[int(y0):int(y1), int(x0):int(x1)] = hexa(cor) if isinstance(cor, str) else cor
