"""Gera as imagens do D0 em Docs/concepts/ e confere os criterios da spec. Um comando so, na raiz do projeto:

  & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup --python Tools/source/concepts/conceitos.py

Sem argumento faz o ciclo 3 (F, G e H, corpo e rosto). Com "-- 2" no fim refaz o ciclo 2 (D, E e F); com "-- 1", o ciclo 1 (A, B, C e o corpo base).
Para iterar: NPR_SO=D (so uma direcao), NPR_VISTAS=frente,costas,jogo,corpo,rosto (so algumas) e NPR_CONCEITOS=<pasta de rascunho>.
Leva cerca de 1 minuto, sem instalar nada. Conceitos provisorios: nenhuma malha daqui segue para o D2.
Arquivos: corpo.py (corpo CC0 e pose), pecas.py (modelagem), direcoes.py (A, B e C), direcoes2.py (D, E e F), direcoes3.py (G e H), folhas3.py (corpo e rosto), desenho.py (imagem), conferir.py (numeros).
"""
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI); sys.dont_write_bytecode = True
import bpy
import numpy as np

import conferir
import corpo
import desenho as D
import direcoes
import direcoes2
import direcoes3
import folhas3
import pecas as K

RAIZ = os.path.normpath(os.path.join(AQUI, '..', '..', '..')); SAIDA = os.environ.get('NPR_CONCEITOS', os.path.join(RAIZ, 'Docs', 'concepts')); os.makedirs(SAIDA, exist_ok=True)
TMP = bpy.app.tempdir

# ---- condicoes iguais para A, B e C: definidas aqui, uma vez
CICLO = corpo.CICLO; R = {1: direcoes, 2: direcoes2, 3: direcoes3}[CICLO]; LETRAS = {1: 'ABC', 2: 'DEF', 3: 'FGH'}[CICLO]; PREFIXO = {1: 'D0', 2: 'D0c2', 3: 'D0c3'}[CICLO]; TITULO = {1: 'D0-', 2: 'D0, ciclo 2 - ', 3: 'D0, ciclo 3 - '}[CICLO]
VISTAS = os.environ.get('NPR_VISTAS', 'frente,costas,jogo' + (',corpo,rosto' if corpo.CICLO == 3 else '')).split(',')
AZ_FRENTE, AZ_COSTAS = 25, 205                            # graus em volta dela; 0 = de frente
FUNDO = 'e9e6df'
PISO, PREDIOS, SOL = '70438a', '6c1e61', 'ecc386'         # medianas de Docs/approved_frame.png (piso, predios da direita, disco do sol)
FOV_JOGO, LONGE, PERTO = 46., 5.6, 3.4
INCL = np.radians(4)                                      # inclinacao da camera em PlayMode.cs
LUZ_FRENTE, LUZ_COSTAS = (-.55, -.65, .75), (-.80, .42, .80)    # no mundo, a mesma para as tres
FOLHA = dict(dist=6., fov=22.0, mira=1.03, w=900, h=868)
if CICLO >= 2: FOLHA.update(fov=23.8, mira=1.07)
DESVIO = {1: 78, 2: 84, 3: 84}[CICLO]


def olho(az, dist, alvo):
    a = np.radians(az); return np.array([np.sin(a) * dist * np.cos(INCL), -np.cos(a) * dist * np.cos(INCL), alvo + dist * np.sin(INCL)])


def limpa():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)


def altura_px(X, o, alvo, fov, h):
    """Altura em pixels do corpo (da sola ao topo da cabeca, sem cabelo) vista pela camera."""
    f = corpo.norm(np.array(alvo) - o); r = corpo.norm(np.cross(f, [0, 0, 1])); u = np.cross(r, f); q = X - o; y = (q @ u) / (q @ f) / np.tan(np.radians(fov / 2)) * h / 2; return y.max() - y.min()


def fundo_jogo():
    img = np.zeros((720, 1280, 3)); D.retangulo(img, 0, 0, 1280, 250, SOL); D.retangulo(img, 0, 250, 1280, 500, PREDIOS); D.retangulo(img, 0, 500, 1280, 720, PISO); return img


def folha(titulo):
    img = np.zeros((1080, 1920, 3)); img[:] = D.hexa(FUNDO); D.texto(img, titulo, 40, 56, 27, negrito=True); return img


def corpo_base():
    """Imagem 6: o ponto de partida sem custo, em repouso, sem roupa detalhada."""
    img = folha('D0-6  Corpo de partida da opção sem custo: MakeHuman, licença CC0 (uso livre)')
    c = corpo.Corpo(mascara=False);
    limpa(); X = c.V; me = bpy.data.meshes.new('b'); me.from_pydata(X.tolist(), [], [list(map(int, f)) for f in c.faces]); o = bpy.data.objects.new('b', me); bpy.context.scene.collection.objects.link(o); me.shade_smooth(); o.pass_index = 1
    o.modifiers.new('s', 'SUBSURF').render_levels = 1
    for i, (az, nome) in enumerate(((0, 'Frente'), (90, 'Perfil'), (180, 'Costas'))):
        a = np.radians(az); e = np.array([np.sin(a) * 6, -np.cos(a) * 6, .95]); cam = D.camera('b', e, (0, 0, .87), 640, 860, 20.6); b = D.passes(cam, 640, 860, TMP); luz = corpo.norm(np.array([-.5 * np.cos(a) + .7 * np.sin(a), -.5 * np.sin(a) - .7 * np.cos(a), .65]))
        l = np.clip(b['n'] @ luz, 0, 1); tom = (.55 + .50 * l)[..., None]; x, z = np.abs(b['p'][..., 0]), b['p'][..., 2]; cor = np.where(((z > 1.455) | (z < .085) | ((np.stack([x, b['p'][..., 1], z], -1) - c.cab['hand_l']) @ (c.cab['hand_l'] - c.cab['lowerarm_l']) > .001) & (z > .7) & (x > .3))[..., None], D.hexa('eab48c'), D.hexa('8a93a6')) * tom; m = b['reg'] > 0
        D.cola(img, D.reduz(cor * m[..., None]) / np.maximum(D.reduz(m), 1e-6), D.reduz(m.astype(float)), i * 640, 78); D.texto(img, nome, 320 + i * 640, 978, 34, centro=True, negrito=True)
    T = len(c.tri); D.texto(img, 'Já vem com: proporção adulta, dedos, rosto neutro e esqueleto de jogo. %s triângulos.' % format(T, ',').replace(',', '.'), 40, 1022, 21); D.texto(img, 'Falta fazer: rosto com personalidade, cabelo, roupa e machado. O macacão cinza é só pintura.', 40, 1054, 21); D.grava(img, os.path.join(SAIDA, 'D0_6_corpo_base.png'))


def main():
    so = os.environ.get('NPR_SO', LETRAS); c = corpo.Corpo(); p = corpo.guarda(c); velho = (c, p); novo = None; completo = so == LETRAS and {'frente', 'costas', 'jogo'} <= set(VISTAS); dados = dict(paletas=R.PALETAS, fundo=(PISO, PREDIOS, SOL), dirs={}, saida=SAIDA)
    f1, f2, f3 = folha(TITULO + '1  Silhueta'), folha(TITULO + '2  Cores, de frente'), folha(TITULO + '3  Cores, de costas'); j4, j5 = fundo_jogo(), fundo_jogo(); prox = {}
    for i, L in enumerate(LETRAS):
        if L not in so: continue
        limpa()
        if CICLO == 3 and novo is None and (L != 'F' or 'corpo' in VISTAS): n = corpo.Corpo(novo=True); novo = (n, corpo.guarda(n, novo=True)); m = corpo.medidas(n); dados['medidas'] = {'corpo antigo': corpo.medidas(c), 'corpo novo': m}; zc = m['z_cintura']
        c, p = velho if CICLO < 3 or L == 'F' else novo; s = K.Cena(c, p); s.z_cintura = zc if c is not velho[0] else 0; R.MONTA[L](s); cores = {k: D.hexa(v) for k, v in zip((K.PELE, K.CLARO, K.MEDIO, K.ESCURO, K.ACENTO), R.PALETAS[L].values())}; cores.update({k: D.hexa(v) for k, v in getattr(R, 'DETALHE', {}).items()}); w, h = FOLHA['w'], FOLHA['h']; dx = i * 640 + 320 - w // 2
        cam = lambda az, d, alvo, fov, w, h: D.camera('cam', olho(az, d, alvo), (0, 0, alvo), w, h, fov)
        frente = None; visivel = {}
        if 'frente' in VISTAS: b = D.passes(cam(AZ_FRENTE, FOLHA['dist'], FOLHA['mira'], FOLHA['fov'], w, h), w, h, TMP); D.cola(f1, *D.pinta(b, cores, 'preto'), dx + DESVIO, 62); D.cola(f2, *D.pinta(b, cores, 'chapado'), dx + DESVIO, 62); frente = b
        if 'costas' in VISTAS: b = D.passes(cam(AZ_COSTAS, FOLHA['dist'], FOLHA['mira'], FOLHA['fov'], w, h), w, h, TMP); D.cola(f3, *D.pinta(b, cores, 'chapado'), dx - DESVIO, 62)
        alturas = {}; X = p.pele(c.V[c.usados], c.W[c.usados]); X = np.concatenate([X, X[X[:, 2].argsort()[:60]] - [0, 0, .03]])
        for img, d, nome in ((j4, PERTO, 'perto'), (j5, LONGE, 'longe')) if 'jogo' in VISTAS else ():
            b = D.passes(cam(AZ_COSTAS, d, 1., FOV_JOGO, 700, 720), 700, 720, TMP); luz = D.luz_visivel(b, LUZ_COSTAS, TMP); D.cola(img, *D.pinta(b, cores, 'dois_tons', luz, traco=None), int(1280 * (i + .5) / 3) - 350 - (44 if nome == 'perto' else 27), 0)
            alturas[nome] = altura_px(X, olho(AZ_COSTAS, d, 1.), (0, 0, 1.), FOV_JOGO, 720)
        if L == 'G' and 'rosto' in VISTAS: folhas3.rostos(s, p, cores, SAIDA)
        if CICLO >= 2 and completo and not (CICLO == 3 and L == 'F'):               # criterios 13 e 14: o machado sozinho, de frente e nas cameras das imagens 1 e 5
            longe = b
            for o in s.objs: o.hide_render = o.pass_index != K.MACHADO
            ce = corpo.PUNHO + corpo.EIXO * .8; so_m = D.passes(D.camera('m', ce + corpo.GROSSO * 5, ce, 1200, 1200, orto=2.), 1200, 1200, TMP, 1); visivel['razao'], visivel['largura'] = conferir.gumes(so_m)
            for nome, com, sem in (('imagem 1', frente, D.passes(cam(AZ_FRENTE, FOLHA['dist'], FOLHA['mira'], FOLHA['fov'], w, h), w, h, TMP)), ('imagem 5', longe, D.passes(cam(AZ_COSTAS, LONGE, 1., FOV_JOGO, 700, 720), 700, 720, TMP))): visivel[nome] = conferir.a_mostra(com, sem)
            for o in s.objs: o.hide_render = False
        dep = bpy.context.evaluated_depsgraph_get(); a = np.concatenate([np.array([v.co[:] for v in o.evaluated_get(dep).data.vertices]) for o in s.objs if o.pass_index == K.MACHADO]) @ corpo.EIXO
        dados['dirs'][L] = dict(frente=frente, alturas=alturas, machado=np.ptp(a), corpo=corpo.ALTURA, gumes=visivel, ombros=2 * c.cab['upperarm_l'][0] + .08, recorte=(i * 640, (i + 1) * 640), tri=sum(len(o.evaluated_get(dep).data.loop_triangles) or sum(len(q.vertices) - 2 for q in o.evaluated_get(dep).data.polygons) for o in s.objs))
        for img, y in ((f1, 972), (f2, 958), (f3, 958)): D.texto(img, '%s   %s' % (L, R.NOMES[L]), 320 + i * 640, y, 40, centro=True, negrito=True)
        for img in (f2, f3):
            for k, v in enumerate(R.PALETAS[L].values()):
                x = i * 640 + 70 + k * 102; D.retangulo(img, x - 1, 981, x + 93, 1033, D.TINTA); D.retangulo(img, x, 982, x + 92, 1032, v); D.texto(img, '#' + v, x + 46, 1056, 18, centro=True)
        for img in (j4, j5): D.retangulo(img, int(1280 * (i + .5) / 3) - 22, 676, int(1280 * (i + .5) / 3) + 22, 716, FUNDO); D.texto(img, L, int(1280 * (i + .5) / 3), 706, 32, centro=True, negrito=True)
    D.texto(f1, 'Conceito provisório de volumes simples: mostra forma, contraste e leitura. Não mostra beleza do rosto, acabamento, tecido, shader Verse, animação nem topologia.', 40, 1050, 19)
    for n, img in (('1_silhueta', f1), ('2_cor_frente', f2), ('3_cor_costas', f3), ('4_jogo_perto', j4), ('5_jogo_longe', j5)): D.grava(img, os.path.join(SAIDA, '%s_%s.png' % (PREFIXO, n)))
    if 'corpo' in VISTAS: folhas3.corpos(velho[0], novo[0], SAIDA)
    if completo:
        if CICLO == 1: corpo_base()
        conferir.confere(dados)


main()
