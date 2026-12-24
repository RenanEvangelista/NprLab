"""Variante anime (spec D2-B): cor e mascaras da heroina e do machado em 4096, nas mesmas UVs do jogo. Le trabalho/3_uv.blend; nao altera a Verse.
blender -b --factory-startup --disable-autoexec --python Tools/source/heroine/anime_cor.py -- pasta_de_saida [heroina | machado]
Os arquivos 3D originais nao tem textura nem UV: a cor vem da folha de modelo do Renan, redesenhada em vetor por regioes_anime.py.
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pintura, etapa3_uv
N = 4096; pintura.LADO = N; pintura.rasterizar = lambda uv, cobre=0.: etapa3_uv.rasterizar(uv, N, cobre)
from regioes_anime import *
MAT = dict(pele=0, cabelo=1, tecido=2, couro=3, metal=4, luz=5, olho=6)
TINTA = '191320'
# regiao: (cor, segunda cor, material, emissao, brilho)
P = dict(pele=('e4c0ac', 'c8917f', 'pele', 0, .15), labio=('b0706a', '6c3a3e', 'pele', 0, .35), pelo=('1c161c', '1c161c', 'cabelo', 0, 0), esclera=('eee6ee', 'a593ae', 'olho', 0, .3), olho=('eee6ee', 'a593ae', 'olho', 0, .3), iris=('6b34c4', 'dc93ff', 'olho', .55, .6), pupila=('1a0c2c', '1a0c2c', 'olho', .1, .6), brilho=('ffffff', 'ffffff', 'olho', .8, 1), implante=('5a3a38', '5a3a38', 'pele', 0, .1),
    cabelo=('18171d', '2a2a34', 'cabelo', 0, .5), conta=('d86bf2', 'd86bf2', 'luz', .8, .5), anel=('8a64c8', '8a64c8', 'metal', 0, .8), brinco=('b9c6e2', 'e4ecfa', 'metal', 0, 1),
    casaco=('483575', '3a2a60', 'tecido', 0, .35), borda=('6a53a6', '6a53a6', 'tecido', 0, .4), forro=('a83cba', '7a2ea0', 'tecido', .15, .2), veia=('e07cee', 'e07cee', 'luz', .5, .2), canelado=('74286e', '4d1a4c', 'tecido', 0, .1), braceira=('513e8c', '6550a8', 'metal', 0, .75), costura=(TINTA, TINTA, 'tecido', 0, 0),
    traje=('2f2c40', '3e3a55', 'couro', 0, .5), calca=('262534', '34324a', 'couro', 0, .4), luva=('26252d', '3a3843', 'couro', 0, .4), correia=('3f3a3a', '2f2b2c', 'couro', 0, .25), metal=('9296aa', 'c0c4d4', 'metal', 0, .9), mochila=('544c4b', '423b3b', 'couro', 0, .2), bolso=('433d3e', '343031', 'couro', 0, .2),
    bota=('3d3561', '4d437a', 'couro', 0, .6), sapato=('2c2a35', '3c3947', 'couro', 0, .3), sola=('6f57b4', '513f8c', 'tecido', 0, .3), luz=('e85cf0', 'e85cf0', 'luz', 1, 0), luzclara=('cf62f4', 'cf62f4', 'luz', 1, 0),
    lamina=('9da2c2', '7e83a6', 'metal', 0, 1), fio=('d6daee', 'd6daee', 'metal', 0, 1), lam_dentro=('3a3566', '3a3566', 'metal', 0, .8), arco=('ee7cf8', 'ee7cf8', 'luz', .9, 0), haste=('37325f', '37325f', 'metal', 0, .7), nucleo=('452e84', '452e84', 'metal', .12, .8), moldura=('2a2548', '2a2548', 'metal', 0, .7), encaixe=('c43a3e', '8e272c', 'metal', 0, .6), aco=('a2a6ba', '7e8298', 'metal', 0, .9), cabo=('2f3143', '2f3143', 'metal', 0, .6), punho=('1f1e28', '37343f', 'couro', 0, .2), anelv=('c43a3e', 'c43a3e', 'metal', 0, .6))
SEM_LINHA = {'pele', 'labio', 'pelo', 'esclera', 'olho', 'iris', 'pupila', 'brilho', 'implante', 'brinco', 'luz', 'luzclara', 'conta', 'veia', 'forro', 'costura', 'arco', 'fio', 'lamina', 'lam_dentro'}; LIMPA = ('cabeca', 'cabelo', 'saia_FE', 'saia_FD', 'saia_T')


class Fina(Tela):
    """As linhas acesas da folha sao mais finas que as da Verse."""
    def linha(s, vista, pts, larg, reg, *a, **k): Tela.linha(s, vista, pts, np.asarray(larg) * .68 if reg == 'luz' else larg, reg, *a, **k)


def linhas(t, me):
    """Traco interno: onde duas pecas pintadas se encontram e nas dobras concavas compridas da malha."""
    R = np.full((N, N), 255, np.uint8); R[t.m] = t.reg; tem = np.ones(256, bool); tem[[IDX[n] for n in SEM_LINHA]] = False; tem[255] = False; L = np.zeros((N, N), bool)
    for e in (0, 1): r = np.roll(R, 1, e); d = (r != R) & (r != 255) & (R != 255) & (tem[r] | tem[R]) & ~((r == IDX['luz']) | (R == IDX['luz'])); L |= d
    L |= R == IDX['costura']; rot = np.array([a.value for a in me.attributes['rotulo'].data]) if 'rotulo' in me.attributes else None; V, F = t.V, t.F; fu = normais(V, F)[1]; c = V[F].mean(1); uv = cantos(t.ob); E = []
    for (a, b), l in arestas(F).items():
        if len(l) != 2 or (rot is not None and rot[a] in [R_[n] for n in LIMPA]): continue
        f, g = l[0][0], l[1][0]; m = (V[a] + V[b]) / 2
        if rot is not None and m[1] > 0 and abs(m[0]) < .13 and .89 < m[2] < .975: continue              # emenda da saia sob o cinto
        if fu[f] @ fu[g] < .72 and (c[g] - c[f]) @ fu[f] > 1e-4: E.append((a, b, f, g))
    u = Uniao(len(V)); comp = {}
    for a, b, *_ in E: u.une(a, b)
    for a, b, *_ in E: comp[u.acha(a)] = comp.get(u.acha(a), 0) + np.linalg.norm(V[a] - V[b])
    n = 0
    for a, b, f, g in E:
        if comp[u.acha(a)] < .05: continue
        n += 1
        for h in (f, g):
            k = F[h].tolist(); p, q = uv[h, k.index(a)] * N, uv[h, k.index(b)] * N; s = p + (q - p) * np.linspace(0, 1, int(np.abs(q - p).max() * 1.5) + 2)[:, None]; s = np.clip(s.astype(int), 0, N - 1); L[s[:, 1], s[:, 0]] = True
    print('  dobras da malha com traco', n, 'de', len(E)); G = L.copy()
    for e in (0, 1): G |= np.roll(L, 1, e)
    return G & t.m


def espalha(a, m, voltas=10):
    ok = m.copy()
    for _ in range(voltas):
        for e in (0, 1):
            for d in (1, -1): r = np.roll(ok, d, e); n = r & ~ok; a[n] = np.roll(a, d, e)[n]; ok |= r
    return a


def suave(a, m):
    w = m[..., None].astype(np.float32); num, den = a * w, w
    for e in (0, 1): num = num * 2 + np.roll(num, 1, e) + np.roll(num, -1, e); den = den * 2 + np.roll(den, 1, e) + np.roll(den, -1, e)
    return np.where(m[..., None], num / np.maximum(den, 1e-6), a)


def sair(t, nome, pasta):
    nomes = list(IDX); c1, c2 = (np.array([hexa(P[n][k]) if n in P else [1, 0, 1] for n in nomes], np.float32) for k in (0, 1)); L = linhas(t, t.ob.data); cor = np.zeros((N, N, 4), np.float32); cor[t.m, :3] = c1[t.reg] + (c2[t.reg] - c1[t.reg]) * t.mix[:, None]; tab = np.array([[P[n][3], P[n][4]] if n in P else [0, 0] for n in nomes], np.float32); mk = np.zeros((N, N, 4), np.float32); mk[t.m, 0] = tab[t.reg, 0]; mk[t.m, 3] = tab[t.reg, 1]
    if nome == 'heroina': s = t.reg == IDX['cabelo']; q = mk[t.m]; q[s, 3] = .15 + .7 * t.mix[s]; mk[t.m] = q
    cor[L, :3] = cor[L, :3] * .22 + hexa(TINTA) * .5; mk[L, 0] = 0; mk[..., 2] = L; ids = np.zeros((N, N), np.float32); ids[t.m] = np.array([MAT[P[n][2]] * 32 / 255 if n in P else 0 for n in nomes], np.float32)[t.reg]
    cor[..., :3] = suave(cor[..., :3], t.m); mk = suave(mk, t.m); mk[..., 1] = ids; cor, mk = espalha(cor, t.m), espalha(mk, t.m); cor[..., 3] = 1; gravar(os.path.join(pasta, f'{nome}_cor.png'), cor); gravar(os.path.join(pasta, f'{nome}_mascara.png'), mk); print(nome, 'emissao em', round(float((mk[t.m][:, 0] > .15).mean() * 100), 1), '% da folha; linha', round(float(L[t.m].mean() * 100), 1), '%')


if __name__ == '__main__':
    pasta = sys.argv[sys.argv.index('--') + 1]; os.makedirs(pasta, exist_ok=True); bpy.ops.wm.open_mainfile(filepath=os.path.join(TRAB, '3_uv.blend'))
    for n, ini, f in (('heroina', 'traje', pintar_heroina), ('machado', 'aco', pintar_machado)):
        if sys.argv[-1] in ('heroina', 'machado') and n != sys.argv[-1]: continue
        t = Fina(bpy.data.objects[n], ini); f(t); sair(t, n, pasta); del t