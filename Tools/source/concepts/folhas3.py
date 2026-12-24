"""Folhas do ciclo 3 que nao tem machado: corpo antigo x novo (imagem 6) e rosto (imagem 7)."""
import os

import bpy
import numpy as np

import corpo
import desenho as D


def argila(b, az, base='a9a6a2'):
    """Luz de estudio em tons de cinza: mostra volume e musculo sem pintura."""
    a = np.radians(az); R = lambda v: corpo.norm(np.array([v[0] * np.cos(a) - v[1] * np.sin(a), v[0] * np.sin(a) + v[1] * np.cos(a), v[2]])); n = b['n']
    k = np.clip(n @ R((-.90, -.18, .62)), 0, 1); r = np.clip(n @ R((.9, .35, .15)), 0, 1); f = np.clip(n @ R((0, -1, 0)), 0, 1); return D.hexa(base) * (.26 + .86 * k + .30 * r + .16 * f)[..., None]


def corpos(antigo, novo, saida, rascunho=False):
    img = np.zeros((1080, 1920, 3)); img[:] = D.hexa('e9e6df'); D.texto(img, 'D0, ciclo 3 - 6  Corpo: antigo (F) e novo (G e H), sem roupa e sem pintura', 40, 56, 27, negrito=True); w, h, ss = 400, 880, 1 if rascunho else 2
    for j, (c, nome) in enumerate(((antigo, 'Antigo'), (novo, 'Novo'))):
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        p = corpo.descanso(c); u, inv = np.unique(np.concatenate(c.faces), return_inverse=True); F = np.split(inv, np.cumsum([len(f) for f in c.faces])[:-1])
        me = bpy.data.meshes.new('b'); me.from_pydata(p.pele(c.V[u], c.W[u]).tolist(), [], [list(map(int, f)) for f in F]); o = bpy.data.objects.new('b', me); bpy.context.scene.collection.objects.link(o); me.shade_smooth(); o.pass_index = 1; o.modifiers.new('s', 'SUBSURF').render_levels = 1
        for i, (az, v) in enumerate(((0, 'frente'), (90, 'perfil'), (180, 'costas'))):
            a = np.radians(az); cam = D.camera('b', np.array([np.sin(a) * 9, -np.cos(a) * 9, .87]), (0, 0, .87), w, h, 12.0); b = D.passes(cam, w, h, bpy.app.tempdir, ss); m = b['reg'] > 0; x = 960 * j + (190, 480, 770)[i] - w // 2
            D.cola(img, D.reduz(argila(b, az) * m[..., None], ss) / np.maximum(D.reduz(m, ss), 1e-6), D.reduz(m.astype(float), ss), x, 70); D.texto(img, v, x + w // 2, 965, 24, centro=True)
        m = corpo.medidas(c); D.texto(img, nome, 960 * j + 40, 118, 34, negrito=True)
        D.texto(img, ('Ombros %.1f cm, cintura %.1f cm, quadril %.1f cm. %.1f cabeças de altura.' % (m['ombros'] * 100, m['cintura'] * 100, m['quadril'] * 100, m['cabecas'])).replace('.', ',').replace('cm, c', 'cm, c').replace('cm, %', 'cm. ').replace(' cm, 7', ' cm. 7').replace('altura,', 'altura.'), 960 * j + 480, 1010, 24, centro=True)
        D.texto(img, ('Cintura / quadril %.2f; cintura / ombros %.2f' % (m['cintura'] / m['quadril'], m['cintura'] / m['ombros'])).replace('.', ','), 960 * j + 480, 1048, 24, centro=True, negrito=True)
    D.retangulo(img, 959, 100, 961, 1050, 'b5b0a6'); D.grava(img, os.path.join(saida, 'D0c3_6_corpo.png'))


def rostos(s, p, cores, saida, careca=False):
    """Rosto de G e H de frente e em 3/4, no mesmo personagem das outras imagens, com sombra suave de dois tons."""
    img = np.zeros((1080, 1920, 3)); img[:] = D.hexa('e9e6df'); D.texto(img, 'D0, ciclo 3 - 7  Rosto novo (G e H)', 40, 56, 27, negrito=True); R = p.R['head']; ce = p.ponto('head', s.c.olhos['l'] * [0, 1, 1] + [0, .03, -.012])
    for o in s.objs: o.hide_render = careca and o.pass_index == 3
    for i, (az, nome) in enumerate(((0, 'Frente'), (-38, 'Três quartos'))):
        a = np.radians(az); d = corpo.norm(R @ np.array([-np.sin(a), -np.cos(a), .03])); cam = D.camera('r', ce + d * 1.6, ce, 900, 880, 16.0); b = D.passes(cam, 900, 880, bpy.app.tempdir)
        D.retangulo(img, 40 + 940 * i, 90, 940 + 940 * i, 970, 'd9d4c9'); luz = D.luz_visivel(b, R @ np.array([-.55, -.70, .75]), bpy.app.tempdir, 1800, .9, ce); luz |= b['reg'] == 9; D.cola(img, *D.pinta(b, cores, 'dois_tons', luz, 1, np.array([.88, .70, .74])), 40 + 940 * i, 90); D.texto(img, nome, 490 + 940 * i, 1030, 30, centro=True, negrito=True)
    for o in s.objs: o.hide_render = False
    D.grava(img, os.path.join(saida, 'D0c3_7_rosto.png'))
