"""Confere os criterios numericos da spec D0-heroina.md. Chamado no fim de conceitos.py; imprime cada numero e PASSA ou FALHA."""
import colorsys
import itertools
import os

import numpy as np

import corpo
import desenho as D
import pecas as K

ARQUIVOS = {'D0_1_silhueta.png': (1920, 1080), 'D0_2_cor_frente.png': (1920, 1080), 'D0_3_cor_costas.png': (1920, 1080),
            'D0_4_jogo_perto.png': (1280, 720), 'D0_5_jogo_longe.png': (1280, 720), 'D0_6_corpo_base.png': (1920, 1080)}
CHAVE = {K.PELE: 'pele', K.CLARO: 'claro', K.MEDIO: 'medio', K.ESCURO: 'escuro', K.ACENTO: 'acento'}
matiz = lambda h: colorsys.rgb_to_hsv(*D.hexa(h))[0] * 360
volta = lambda a, b: abs((a - b + 180) % 360 - 180)


if corpo.CICLO >= 2: ARQUIVOS = {k.replace('D0_', 'D0c%d_' % corpo.CICLO): v for k, v in ARQUIVOS.items() if 'corpo_base' not in k}
if corpo.CICLO == 3: ARQUIVOS.update({'D0c3_6_corpo.png': (1920, 1080), 'D0c3_7_rosto.png': (1920, 1080)})


def lados(b):
    """Pixels de cada lamina: o que e machado, na altura da cabeca, de cada lado do eixo do cabo."""
    q = b['p'] - corpo.PUNHO; a, l = q @ corpo.EIXO, q @ corpo.FACE; c = (b['reg'] == K.MACHADO) & (a > .85); return c & (l > .05), c & (l < -.05), l


def gumes(b):
    f, d, l = lados(b); return min(f.sum(), d.sum()) / max(f.sum(), d.sum()), np.ptp(l[f | d])


def a_mostra(com, sem):
    """Fracao de cada lamina que corpo, roupa e cabelo deixam ver."""
    return [x.sum() / y.sum() for x, y in zip(lados(com)[:2], lados(sem)[:2])]


def luminancia(c):
    c = np.asarray(c); l = np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); return l @ [.2126, .7152, .0722]


def contraste(a, b):
    x, y = luminancia(a) + .05, luminancia(b) + .05; return max(x, y) / min(x, y)


def vizinhos(b, de, para):
    """Pares de cores que de fato se encostam na imagem de frente, entre dois grupos de regioes."""
    o = {}
    for ax in (0, 1):
        for sinal in (1, -1):
            r2, m2 = np.roll(b['reg'], sinal, ax), np.roll(b['mat'], sinal, ax); s = np.isin(b['reg'], de) & np.isin(r2, para)
            for x, y in zip(b['mat'][s], m2[s]): o[(x, y)] = o.get((x, y), 0) + 1
    t = sum(o.values()); return {k: v / t for k, v in o.items() if v / t > .05}


def confere(d):
    falhas = []

    def diz(n, ok, texto):
        print('CRITERIO %-2s %-6s %s' % (n, 'PASSA' if ok else 'FALHA', texto)); falhas.extend([] if ok else [n])
    print('\n==== Conferencia D0 ====')
    for nome, t in ARQUIVOS.items():
        f = os.path.join(d['saida'], nome); a = D.le(f) if os.path.exists(f) else np.zeros((0, 0, 3)); diz(1, a.shape[:2] == t[::-1], '%s %dx%d' % (nome, a.shape[1], a.shape[0]))
    print('CRITERIO 2  OLHAR  corpo, pose, cameras, luz e fundo sao definidos uma vez em conceitos.py/corpo.py e usados pelas tres' if corpo.CICLO < 3 else 'G e H usam o mesmo corpo, pose, roupa, cameras, luz e fundo; F e a do ciclo 2, so para comparar')
    m = {}
    for L, q in d['dirs'].items(): m[L] = q['frente']['reg'] > 0       # mesma camera e mesma origem: ja alinhadas pelos pes
    for a, b in itertools.combinations(m, 2) if corpo.CICLO < 3 else ():
        i = (m[a] & m[b]).sum() / (m[a] | m[b]).sum(); diz(3, i <= .80, 'silhueta %s x %s: intersecao/uniao = %.3f (max. 0,80)' % (a, b, i))
    print('CRITERIO 4  OLHAR  cabeca, duas pernas e machado na imagem 1')
    for L, q in d['dirs'].items():
        if corpo.CICLO == 3 and L == 'F': continue
        P = d['paletas'][L]; cor = lambda k: D.hexa(P[CHAVE[k]]); r = q['machado'] / q['corpo']; diz(5, .80 <= r <= .95, '%s machado %.2f m = %.1f%% de %.2f m' % (L, q['machado'], r * 100, q['corpo']))
        if corpo.CICLO >= 2:
            g = q['gumes']; diz(13, g['razao'] >= .80, '%s dois gumes, de frente e pela silhueta: menor / maior = %.3f (min. 0,80); cabeca com %.2f m de largura, ombros com %.2f m' % (L, g['razao'], g['largura'], q['ombros']))
            for k in ('imagem 1', 'imagem 5'): diz(14, min(g[k]) >= .95, '%s %s: lamina de fora %.0f%% a mostra, de dentro %.0f%% (aviso abaixo de 95%%)' % (L, k, g[k][0] * 100, g[k][1] * 100))
        dist = [volta(matiz(P['acento']), matiz(f)) for f in d['fundo']]; diz(6, min(dist) >= 25, '%s acento #%s matiz %.0f; distancia de piso %.0f, predios %.0f, sol %.0f graus (min. 25)' % ((L, P['acento'], matiz(P['acento'])) + tuple(dist)))
        for n, de, para, luz, som, nome in ((7, [K.ROSTO], [K.CABELO, K.GOLA], 2., 1.5, 'rosto x'), (8, [K.CALCA], [K.BOTA], 1.5, 1.3, 'calca x bota')):
            v = vizinhos(q['frente'], de, para)
            if n == 8 and corpo.CICLO == 1: v.setdefault((K.MEDIO, K.ESCURO), 0.)            # cor principal da calca x cor principal da bota, sempre
            if not v: diz(n, False, '%s %s nao se encostam na imagem' % (L, nome))
            for (x, y), fr in sorted(v.items(), key=lambda t: -t[1]):
                a, b = contraste(cor(x), cor(y)), contraste(cor(x) * D.SOMBRA, cor(y) * D.SOMBRA); diz(n, a >= luz and b >= som, '%s %s (%s/%s, %.0f%% da borda): luz %.2f (min. %.1f), sombra %.2f (min. %.1f)' % (L, nome, CHAVE[x], CHAVE[y], fr * 100, a, luz, b, som))
        for k, alvo in (('perto', 430), ('longe', 260)):
            h = q['alturas'][k]; diz(9, abs(h / alvo - 1) <= .05, '%s %s: %.0f px (alvo %d, erro %+.1f%%)' % (L, k, h, alvo, (h / alvo - 1) * 100))
        print('            nota   %s conceito com %d triangulos (provisorio, nao vai para a engine)' % (L, q['tri']))
    for nome, q in d.get('medidas', {}).items():
        a, b = q['cintura'] / q['quadril'], q['cintura'] / q['ombros']; t = '%s: ombros %.1f cm, cintura %.1f cm, quadril %.1f cm; cintura/quadril %.3f (max. 0,74; exagero abaixo de 0,66), cintura/ombros %.3f (max. 0,68); %.2f cabecas (7,5 a 8)' % (nome, q['ombros'] * 100, q['cintura'] * 100, q['quadril'] * 100, a, b, q['cabecas'])
        if nome == 'corpo novo': diz(16, .66 <= a <= .74 and b <= .68, t); diz(17, 7.5 <= q['cabecas'] <= 8, '%.2f cabecas; magreza e musculo: OLHAR imagem 6' % q['cabecas'])
        else: print('            nota   ' + t)
    if corpo.CICLO == 3: print('CRITERIO 18 e 19 OLHAR  cintura com roupa nas imagens 1 e 3; rosto nas imagens 2 e 7')
    print('CRITERIO 10 OLHAR  lista proibida item a item em direcoes.md'); print('CRITERIO 11 LER    origem-da-malha.md' if corpo.CICLO == 1 else 'CRITERIO 12 e 15 OLHAR  duas laminas com fio; sem preto e roxo, estrela ou faixa com espinhos'); print('RESULTADO: %s\n' % ('todos os criterios numericos passam' if not falhas else 'FALHAM %s' % sorted(set(falhas))))
