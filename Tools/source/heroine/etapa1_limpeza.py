"""Etapa 1: limpeza, silhueta, dedos, machado e escala. Salva trabalho/1_limpo.blend.
blender -b --factory-startup --disable-autoexec --python Tools/source/heroine/etapa1_limpeza.py
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comum import *


def heroina():
    bpy.ops.import_scene.fbx(filepath=FBX)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); ob = next(o for o in bpy.data.objects if o.type == 'MESH')
    V, F, W, nomes = ler(ob); print('HEROINA antes', len(V), len(F))
    B = {b.name.replace(MIX, ''): (np.array(arm.matrix_world @ b.head_local), np.array(arm.matrix_world @ b.tail_local)) for b in arm.data.bones}
    V, F, W, T, rel = limpar(V, F, W); print('LIMPEZA', rel, len(V), len(F))
    zmin, zmax = V[:, 2].min(), V[:, 2].max()

    # onde a malha pode mudar: rosto e olhos ficam exatamente como vieram
    def regioes(V):
        rosto = (V[:, 2] > .872) & (V[:, 1] < -.03) & (abs(V[:, 0]) < .05)
        perto = lambda nome, r: np.linalg.norm(V - B[nome][0], axis=1) < r
        dobra = np.zeros(len(V), bool)
        for l in ('Left', 'Right'):
            dobra |= perto(l + 'Arm', .055) | perto(l + 'ForeArm', .05) | perto(l + 'Leg', .06) | perto(l + 'UpLeg', .06)
        mao = (abs(V[:, 0]) > .165) & (V[:, 2] < .56) & (V[:, 2] > .43) & (V[:, 1] < .0) & (V[:, 1] > -.095)
        for l, s in (('Left', 1), ('Right', -1)):
            mao |= perto(l + 'Hand', .02)
        # mao de verdade: ilha acima do bolso, separada por distancia aos ossos
        dm = np.min([dist_seg(V, *B[n]) for n in B if 'Hand' in n and not n.endswith('4')], axis=0)
        mao &= dm < .022
        saia = (V[:, 2] < .6) & ((V[:, 1] > .035) | (np.min([dist_seg(V, B[l + 'UpLeg'][0], B[l + 'Leg'][1]) for l in ('Left', 'Right')], axis=0) > .062)) & (V[:, 2] > .17) & ~mao
        return rosto, dobra, mao, saia

    def dist_seg(P, a, b):
        t = np.clip(((P - a) @ (b - a)) / max((b - a) @ (b - a), 1e-12), 0, 1); return np.linalg.norm(P - a - t[:, None] * (b - a), axis=1)

    for passo in range(2):
        rosto, dobra, mao, saia = regioes(V); N, quina = normais_vistas(V, F, T)
        # quina viva nao recebe curva: senao bolso e fivela inflam
        curva = np.clip((quina - .4) / .3, 0, 1); curva[rosto] = 0
        def marca(a, b):
            if rosto[a] or rosto[b]: return False
            e = V[b] - V[a]; L = math.sqrt(e @ e); s = abs(e @ N[a] - e @ N[b]) / 8 * min(curva[a], curva[b])
            if s > (.0008 if mao[a] and mao[b] else .0012): return True
            if L > .021 and dobra[a] and dobra[b]: return True
            return L > .040 and saia[a] and saia[b]
        V, F, W, T = subdividir(V, F, W, marca, curva, T); print('SUBDIV', passo, len(V), len(F))
    # mais uma vez so nas maos, para os dedos girarem redondos
    rosto, dobra, mao, saia = regioes(V)
    V, F, W, T = subdividir(V, F, W, lambda a, b: mao[a] and mao[b] and np.linalg.norm(V[a] - V[b]) > .0045, mao * .8, T)

    # pontas dos dedos: perfil de elipse no ultimo trecho
    ultimo = 0; pontas = np.zeros(len(V))
    for l in ('Left', 'Right'):
        for d in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky'):
            p2, p3, p4 = B[f'{l}Hand{d}2'][0], B[f'{l}Hand{d}3'][0], B[f'{l}Hand{d}4'][0]
            cad = [(n, dist_seg(V, B[f'{l}Hand{n}2'][0], B[f'{l}Hand{n}4'][1])) for n in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')]
            meu = np.argmin([c[1] for c in cad], axis=0) == [c[0] for c in cad].index(d)
            ax = p4 - p3; ax /= np.linalg.norm(ax); t = (V - p3) @ ax
            sel = meu & (dist_seg(V, p3, p4 + ax * .012) < .009) & (t > -.004); fim = t[sel].max()
            faixa = sel & (t < fim * .45); c0 = V[faixa].mean(0); r0 = np.percentile(np.linalg.norm((V - c0) - ((V - c0) @ ax)[:, None] * ax, axis=1)[faixa], 70)
            ini = fim - r0 * 1.7; idx = np.nonzero(sel & (t > ini))[0]
            c1 = c0 + ax * ((V[idx] - c0) @ ax).mean()
            # centro da ponta acompanha metade da curva natural do dedo
            c1 = c1 + (V[idx].mean(0) - c1) * .5
            for i in idx:
                u = (t[i] - ini) / (fim - ini); q = u; base = c0 + (c1 - c0) * min(1, .35 + q); eixo = base + ax * ((V[i] - base) @ ax)
                r = V[i] - eixo; m = np.linalg.norm(r); alvo = r0 * math.sqrt(max(0, 1 - (u * .985) ** 2.2)) * .98
                V[i] = eixo + r * (1 + (alvo / max(m, 1e-9) - 1) * min(1, u * 1.6)) if m > 1e-5 else V[i]
            pontas[idx] = np.clip((t[idx] - ini) / (fim - ini) * 1.5, 0, 1); ultimo += len(idx)
    # a dobra que sobra na ponta sai com uma media curta, so no ultimo trecho
    viz = vizinhos(len(V), F); V = alisar(V, viz, pontas, 5, .5); print('DEDOS vertices de ponta', ultimo)
    assert all(len(l) == 2 for l in arestas(F).values()), 'sobrou borda ou aresta com 3 faces'

    k = ALTURA / (V[:, 2].max() - V[:, 2].min()); V = (V - [0, 0, V[:, 2].min()]) * k
    arm.data.transform(Matrix.Scale(k, 4) @ Matrix.Translation((0, 0, -zmin)))
    for b in arm.data.bones: b.use_deform = True
    bpy.data.objects.remove(ob); novo = criar('heroina', V, F); por_normais(novo, V, F, T)
    novo.data.attributes.new('tampa', 'BOOLEAN', 'FACE').data.foreach_set('value', T)
    for n in nomes: novo.vertex_groups.new(name=MIX + n)
    for i in range(len(V)):
        for j in np.nonzero(W[i] > 1e-5)[0]: novo.vertex_groups[int(j)].add([i], float(W[i, j]), 'REPLACE')
    novo.parent = arm; m = novo.modifiers.new('armacao', 'ARMATURE'); m.object = arm; arm.name = 'heroina_rig'
    print('HEROINA depois', len(V), len(F))


def torno(P, z0, z1, lados, corte=None):
    """Solido de revolucao com o perfil externo medido na peca original."""
    r = np.linalg.norm(P[:, :2], axis=1); z = P[:, 2]; ordem = np.argsort(z); niveis = []
    for i in ordem:
        if not niveis or z[i] - niveis[-1][0] > (z1 - z0) * .02: niveis.append([z[i], r[i]])
        else: niveis[-1][1] = max(niveis[-1][1], r[i])
    p = [niveis[0]]                       # tira pontos quase alinhados
    for i in range(1, len(niveis) - 1):
        (za, ra), (zb, rb), (zc, rc) = p[-1], niveis[i], niveis[i + 1]
        if abs(ra + (rc - ra) * (zb - za) / max(zc - za, 1e-9) - rb) > .00035: p.append(niveis[i])
    p.append(niveis[-1]); p = corte(p) if corte else p
    V, F = [], []
    for z_, r_ in p: V += [(r_ * math.cos(2 * math.pi * i / lados), r_ * math.sin(2 * math.pi * i / lados), z_) for i in range(lados)]
    for a in range(len(p) - 1):
        for i in range(lados):
            j = (i + 1) % lados; x, y, u, v = a * lados + i, a * lados + j, (a + 1) * lados + i, (a + 1) * lados + j; F += [(x, y, v), (x, v, u)]
    b, t = len(V), len(V) + 1; V += [(0, 0, p[0][0]), (0, 0, p[-1][0])]; o = (len(p) - 1) * lados
    for i in range(lados): j = (i + 1) % lados; F += [(b, j, i), (t, o + i, o + j)]
    return np.array(V), np.array(F)


def machado():
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=GLB)
    novos = [o for o in bpy.data.objects if o not in antes]; pecas = []
    for o in novos:
        if o.type == 'MESH': V, F, W, _ = ler(o); pecas.append((o.name, V, F))
    zt = max(p[1][:, 2].max() for p in pecas); print('MACHADO antes', sum(len(p[2]) for p in pecas), len(pecas))
    k = ALTURA_MACHADO / zt; saida = []; soltos = 0; boa = None
    centro = lambda V: (V.min(0) + V.max(0)) / 2
    laminas = [p for p in pecas if abs(centro(p[1])[0]) > .1 and np.ptp(p[1][:, 2]) > .3]
    defeitos = lambda p: sum(len(l) != 2 for l in arestas(soldar(p[1], p[2], np.zeros((len(p[1]), 1)), 1e-6)[1]).values())
    fio_bom = min(laminas, key=defeitos)
    losangos = [p for p in pecas if abs(centro(p[1])[1]) > .04]; los_bom = min(losangos, key=defeitos)
    for nome, V, F in pecas:
        c = centro(V); d = np.ptp(V, axis=0)
        if len(F) < 30 and max(d) < .02: soltos += 1; continue
        W = np.zeros((len(V), 1))
        redonda = abs(c[0]) < .004 and abs(c[1]) < .004 and abs(d[0] - d[1]) < .005 and c[2] < .6
        if any(nome == p[0] for p in laminas) and nome != fio_bom[0]: continue
        if any(nome == p[0] for p in losangos) and nome != los_bom[0]: continue
        if redonda:
            corte = None
            if c[2] < .02:                # calota do pomo: arco limpo no lugar da borda roida
                def corte(p, R=np.linalg.norm(V[:, :2], axis=1).max(), z0=V[:, 2].min(), z1=V[:, 2].max()):
                    return [[z1 - (z1 - z0) * math.sin(a), R * (.42 + .58 * math.cos(a))] for a in np.linspace(math.pi / 2, 0, 6)]
            V, F = torno(V, V[:, 2].min(), V[:, 2].max(), 24, corte)
        else:
            V, F, W, _, rel = limpar(V, F, W, minimo=2 if nome == los_bom[0] else 6, verso=False)
            if nome == fio_bom[0]:
                for _ in range(2): V, F, W, _ = subdividir(V, F, W, lambda a, b: V[a][0] * c[0] > 0 and np.linalg.norm(V[a] - V[b]) > .022 and min(abs(V[a][0]), abs(V[b][0])) > .15, np.zeros(len(V)))
            if any(rel.values()): print('  ', nome, rel)
        saida.append((nome, V, F))
        if nome == los_bom[0]: saida.append(('espelho', V * [1, -1, 1], F[:, ::-1]))
        if nome == fio_bom[0]: saida.append(('espelho', V * [-1, 1, 1], F[:, ::-1]))
    print('  fragmentos fora', soltos, 'gume bom', fio_bom[0])
    for o in novos: bpy.data.objects.remove(o)
    VV, FF, n = [], [], 0
    for _, V, F in saida: VV.append(V); FF.append(F + n); n += len(V)
    V, F = np.vstack(VV) * k, np.vstack(FF)
    # a origem fica onde a mao direita segura
    pega = np.array([0, 0, .435 * ALTURA_MACHADO]); ob = criar('machado', V - pega, F)
    for p in ob.data.polygons: p.use_smooth = True
    ob.data.set_sharp_from_angle(angle=math.radians(38))
    L = fio_bom[1] * k - pega; L[:, 0] = abs(L[:, 0])
    for suf, s in (('', 1), ('_b', -1)):
        for n, i in (('blade_base', L[:, 2].argmin()), ('blade_tip', L[:, 2].argmax())):
            e = bpy.data.objects.new(n + suf, None); e.empty_display_size = .03; e.location = L[i] * [s, 1, 1]; e.parent = ob; bpy.context.scene.collection.objects.link(e)
    print('MACHADO depois', len(F), 'altura', np.ptp(V[:, 2]))


bpy.ops.wm.read_factory_settings(use_empty=True)
heroina(); machado()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(TRAB, '1_limpo.blend'), check_existing=False)
