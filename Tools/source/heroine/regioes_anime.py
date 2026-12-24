"""Regioes da variante anime (spec D2-B): todos os detalhes da folha de modelo do Renan, em metros na pose de repouso. Usado por anime_cor.py."""
import pintura
from pintura import *
for _n in ('costura', 'veia', 'esclera', 'lam_dentro', 'arco'): CORES[_n] = ('000000', '000000', 0); IDX[_n] = len(IDX)


def pintar_heroina(t):
    x, y, z = t.P.T; ax = abs(x); nx, ny, nz = t.G.T; corpo = t.rot('corpo'); cab = t.rot('cabeca'); gola = t.rot('gola'); br = t.rot('bracoE', 'bracoD'); per = t.rot('pernas'); lado = np.sign(x)
    # ---- tronco: traje por dentro da frente aberta, casaco no resto
    borda_frente = np.interp(z, [.90, .95, 1.0, 1.05, 1.10, 1.17, 1.20, 1.30, 1.385, 1.45], [.17, .15, .122, .108, .097, .095, .088, .08, .075, .10])
    casaco = corpo & ((y > -.03) | (ax > borda_frente)); t.pinta(casaco, 'casaco'); t.pinta(corpo & ~casaco, 'traje'); frente = corpo & ~casaco
    t.linha('F', [(.17, .90), (.15, .95), (.122, 1.0), (.108, 1.05), (.097, 1.10), (.095, 1.17)], .012, 'borda', corpo, True)
    t.poli('F', [(.075, 1.392), (.156, 1.355), (.106, 1.20), (.093, 1.11), (.082, 1.2)], 'borda', corpo, True); t.poli('F', [(.080, 1.380), (.142, 1.350), (.098, 1.21), (.093, 1.15), (.088, 1.21)], 'forro', corpo, True)
    # pescoco e pele do colo
    t.pinta((corpo | gola) & (z > 1.468) & (ax < .085) & (y < .03) & corpo, 'pele'); t.pinta(corpo & (z > 1.40) & (z <= 1.468) & (ax < .08) & (y < .04), 'traje')
    t.poli('F', [(-.056, 1.355), (0, 1.372), (.056, 1.355), (.066, 1.31), (.045, 1.292), (.02, 1.298), (0, 1.285), (-.02, 1.298), (-.045, 1.292), (-.066, 1.31)], 'pele', frente)
    t.linha('F', [(-.075, 1.42), (0, 1.385), (.075, 1.42)], .012, 'correia', frente); t.linha('F', [(.075, 1.42), (0, 1.385), (-.075, 1.35)], .012, 'correia', frente); t.linha('F', [(0, 1.385), (.075, 1.35)], .012, 'correia', frente); t.bola('F', (0, 1.385), .012, 'metal', frente)
    t.poli('F', [(.026, 1.448), (.036, 1.4515), (.042, 1.465), (.031, 1.461)], 'luz', corpo | gola, True)
    # linhas acesas da frente: poucas e grossas
    t.linha('F', [(.080, 1.17), (.060, 1.12), (.055, 1.06), (.045, 1.035)], .009, 'luz', frente, True); t.poli('F', [(-.026, 1.228), (.026, 1.228), (.015, 1.206), (-.015, 1.206)], 'luz', frente); t.linha('F', [(.030, 1.272), (.068, 1.285)], .008, 'luz', frente, True)
    t.poli('F', [(.078, 1.075), (.108, 1.05), (.10, 1.022), (.074, 1.03)], 'pele', frente, True)
    # cinto (repintado depois das pernas)
    t.pinta(corpo & (z < 1.03) & (z > .978) & (y < -.03) & (ax < .125), 'correia'); t.poli('F', [(-.034, .972), (.034, .972), (.034, 1.036), (-.034, 1.036)], 'metal', corpo); t.poli('F', [(-.022, .986), (.022, .986), (.022, 1.022), (-.022, 1.022)], 'bolso', corpo); t.pinta(corpo & (z <= .978) & (y < -.03) & ~casaco, 'calca')
    t.poli('B', [(-.2, 1.055), (.2, 1.055), (.2, 1.102), (-.2, 1.102)], 'correia', corpo, face=-.6)
    t.poli('B', [(.062, 1.048), (.088, 1.048), (.088, 1.110), (.062, 1.110)], 'metal', corpo, True, .35, .5)
    for p in ([(0, 1.212), (.092, 1.212)], [(.0205, 1.202), (0, 1.157)], [(.036, 1.275), (.084, 1.219)], [(.030, 1.157), (.026, 1.035)]): t.linha('F', p, .0021, 'costura', frente, True)
    t.bola('F', (.063, 1.180), .0065, 'luz', frente, True); t.bola('F', (.124, 1.338), .006, 'metal', corpo, True)
    for p in ([(0, 1.185), (0, .90)], [(.077, 1.30), (.077, 1.10)]): t.linha('B', p, .0021, 'costura', casaco, True)
    # correias do ombro
    t.linha('F', [(.100, 1.47), (.128, 1.375)], .026, 'correia', casaco, True)
    # ---- gola
    r = np.stack([x - .01, y + .03], 1); r /= np.linalg.norm(r, axis=1, keepdims=True) + 1e-9; dentro = gola & ((t.N[:, :2] * r).sum(1) < -.05); t.pinta(gola, 'casaco'); t.pinta(dentro & ~((y > -.02) & (z < 1.462)), 'forro')
    # ---- rosto
    t.pinta(cab, 'pele'); rosto(t, cab)
    # ---- cabelo e contas
    cabelos(t)
    # ---- bracos
    bracos(t, br)
    # ---- pernas
    pernas(t, per)
    # ---- abas do casaco: fora casaco, dentro forro
    for n, cx, cy in (('saia_FE', .10, -.02), ('saia_FD', -.10, -.02)):
        m = t.rot(n); d = np.stack([x - cx, y - cy], 1); d /= np.linalg.norm(d, axis=1, keepdims=True); f = (t.G[:, :2] * d).sum(1); t.pinta(m, 'casaco'); t.pinta(m & (f < 0), 'forro')
    m = t.rot('saia_T'); t.pinta(m, 'casaco'); t.pinta(m & (ny < .02) & (z < .97), 'forro')
    abas = t.rot('saia_FE', 'saia_FD', 'saia_T'); veias(t, (t.reg == IDX['forro']) & abas); t.beira(('forro', 'veia'), ('casaco',), .012, 'borda', abas | gola)
    t.beira(('casaco',), ('forro', 'borda'), .0158, 'costura', abas | gola); t.beira(('casaco', 'costura'), ('forro', 'borda'), .0138, 'casaco', abas | gola); q = np.isin(t.reg, [IDX['borda'], IDX['costura']]) & abas & (z > .955); t.pinta(q, 'casaco')
    for p in ([(.101, .985), (.153, .665), (.168, .66)], [(.035, .605), (.0735, .584), (.093, .515)]): t.linha('B', p, .0021, 'costura', t.rot('saia_T') & (t.reg == IDX['casaco']), True)
    t.linha('B', [(0, .97), (0, .80)], .0021, 'costura', t.rot('saia_T') & (t.reg == IDX['casaco'])); t.linha('B', [(.128, .985), (.112, .955)], .0045, 'luz', t.rot('saia_T'), True)
    for p in ([(.30, .80), (.06, .60)], [(-.02, .80), (.03, .62), (.03, .52)]): t.linha('L', p, .0021, 'costura', t.rot('saia_FE', 'saia_FD') & (t.reg == IDX['casaco']), True)
    t.linha('B', [(.168, .66), (.186, .497)], .017, 'luz', t.rot('saia_T'), True)
    # ---- bolsas e tiras do quadril
    m = t.rot('fivelas'); t.pinta(m, 'correia'); t.pinta(m & (z < 1.008) & (ax > .158) & (z > .84) & (y < 0) & ((ax - .16) * 1.6 + (z - .84) > .04), 'mochila'); t.pinta(m & (x < -.165) & (z < .84), 'bolso')
    # ---- mochila (o rotulo dela guarda tambem mechas do cabelo)
    mochila(t)
    # ---- cinto da frente
    c = (corpo | per) & (y < -.02) & (ax < .15); t.pinta(c & (z < 1.032) & (z > .975) & (ax < borda_frente), 'correia'); t.poli('F', [(-.036, .970), (.036, .970), (.036, 1.038), (-.036, 1.038)], 'metal', c); t.poli('F', [(-.020, .986), (.020, .986), (.020, 1.022), (-.020, 1.022)], 'bolso', c)

def veias(t, m):
    """Rede clara do forro: bordas de celulas espalhadas na folha aberta (angulo, altura), finas e quebradas."""
    x, y, z = t.P.T; i = np.nonzero(m)[0]; q = np.stack([np.arctan2(x[i], -y[i] + .02) * .16, z[i] * .62], 1); q += (np.stack([ruido(q * 55 + 40, 11), ruido(q * 55 + 90, 12)], 1) - .5) * .022; kd = mathutils.kdtree.KDTree(400); rng = np.random.default_rng(4); [kd.insert((a, b, 0), k) for k, (a, b) in enumerate(rng.random((400, 2)) * [1.1, .5] + [-.55, .26])]; kd.balance()
    d = np.array([(lambda r: r[1][2] - r[0][2])(kd.find_n((a, b, 0), 2)) for a, b in q.tolist()]); t.reg[i[d <   .0013 * (.3 + 1.1 * ruido(q * 30 + 9, 13))]] = IDX['veia']


def rosto(t, cab):
    x, y, z = t.P.T; ax = abs(x); pele = cab & (y < -.05)
    t.linha('F', [(.0168, 1.5675), (.0235, 1.5755), (.030, 1.5795), (.038, 1.5815), (.046, 1.5815), (.0575, 1.584)], [.002, .003, .0042, .005, .0055, .002], 'pelo', pele, True, -.9)
    t.linha('F', [(.0115, 1.5845), (.022, 1.5890), (.0315, 1.5940), (.0415, 1.5980), (.049, 1.5975), (.059, 1.5925)], [.0045, .0058, .0062, .0056, .0045, .002], 'pelo', pele, True, -.9)
    for s in (1, -1):
        c = [i for i in np.unique(t.C[cab]) if (t.C == i).sum() > 0 and len(np.nonzero(t.I == i)[0]) in (146,) and t.V[t.I == i, 0].mean() * s > 0]; g = np.isin(t.C, c); t.pinta(g, 'esclera'); cx, cz = .0355 * s, 1.5742
        t.linha('F', [(.018 * s, 1.5775), (.055 * s, 1.5810)], .0045, 'esclera', g, face=-1, mix=.8); t.bola('F', (cx, cz), .0076, 'pelo', g, face=-1); t.bola('F', (cx, cz), .0067, 'iris', g, face=-1); k = g & (t.reg == IDX['iris']); t.mix[k] = np.clip((cz + .003 - z[k]) / .008, 0, 1); t.bola('F', (cx, cz + .0002), .0027, 'pupila', g, face=-1); t.bola('F', (cx + .0024, cz + .0024), .0014, 'brilho', g, face=-1); t.bola('F', (cx - .0026, cz - .0030), .0007, 'brilho', g, face=-1)
    for i in np.unique(t.C[cab]):
        if (t.I == i).sum() == 70: t.pinta(t.C == i, 'pelo')
    t.poli('F', [(-.024, 1.507), (-.008, 1.5145), (0, 1.5125), (.008, 1.5145), (.024, 1.507), (.012, 1.497), (0, 1.495), (-.012, 1.497)], 'labio', pele); t.linha('F', [(-.024, 1.507), (0, 1.5055), (.024, 1.507)], .0022, 'labio', pele, mix=1.)
    t.linha('F', [(.0415, 1.556), (.048, 1.5425), (.061, 1.5385)], .0012, 'implante', pele, True); t.linha('F', [(.030, 1.640), (.030, 1.618), (.038, 1.608)], .0012, 'implante', pele); t.linha('F', [(-.034, 1.640), (-.041, 1.622), (-.036, 1.608)], .0012, 'implante', pele)
    t.linha('F', [(-.020, 1.5555), (-.007, 1.5585), (.007, 1.5585), (.020, 1.5555)], .0011, 'implante', pele, face=-.5)
    n = pele & (z > 1.516) & (z < 1.5265) & (ax < .0165) & (t.G[:, 2] < -.35); t.mix[n] = .9
    for c, r in (((-.054, 1.584), .0055), ((-.056, 1.574), .0045), ((-.062, 1.552), .0045)): t.bola('L', c, r, 'brinco', cab & (x > .06), face=-1, mix=.3)


def cabelos(t):
    x, y, z = t.P.T; m = t.rot('cabelo'); az = np.arctan2(x, y + .02); n = ruido(np.stack([az * 16 + 40, z * 3 + 5], 1), 1) * .5 + ruido(np.stack([az * 60 + 200, z * 4 + 5], 1), 2) * .5; t.pinta(m, 'cabelo', np.clip((n - .5) * 2.6, 0, 1).astype(np.float32))


    # duas trancas violeta no lado esquerdo, do alto da orelha ate as costas
    for pts in ([(-.062, 1.632), (-.02, 1.625), (.020, 1.585), (.045, 1.52), (.058, 1.455), (.082, 1.40), (.082, 1.335), (.092, 1.27)], [(-.050, 1.612), (-.020, 1.600), (.004, 1.555), (.018, 1.49), (.030, 1.42), (.042, 1.35)]):
        t.linha('L', pts, .017, 'cabelo', m, face=-.1); p = np.array(pts); d = np.r_[0, np.linalg.norm(np.diff(p, axis=0), axis=1).cumsum()]
        for q in np.arange(.006, d[-1], .0165):
            a, b = (np.array([np.interp(q + e, d, p[:, k]) for k in (0, 1)]) for e in (0, .008)); v = (b - a) / max(np.linalg.norm(b - a), 1e-9); w = np.array([-v[1], v[0]]); t.linha('L', [a + w * .0055, b, a - w * .0055], .0045, 'conta', m, face=-.1)
    for i in np.unique(t.C[m]):
        s = t.I == i; q = t.C == i; n = s.sum()
        if n == 311:
            t.mix[q] = (np.sin(z[q] * 620 + x[q] * 500) > .3) * .8; t.pinta(q & (z < 1.440) & (z > 1.424), 'conta'); t.pinta(q & (z <= 1.424) & (z > 1.417), 'brinco'); t.pinta(q & (z <= 1.417) & (z > 1.407), 'anel')


def bracos(t, m):
    x, y, z = t.P.T; ax = abs(x); t.pinta(m, 'casaco'); eixo = np.array([.092, -.062, -.209]); L = np.linalg.norm(eixo); s = (np.stack([ax - .251, y + .003, z - 1.148], 1) @ eixo) / L; fora = t.N[:, 0] * np.sign(x); m2 = m & (z < 1.2)
    # ombreira escura com V aceso, bolsa e correia
    t.poli('L', [(-.085, 1.355), (-.062, 1.392), (-.02, 1.408), (.022, 1.394), (.042, 1.355), (.030, 1.30), (-.060, 1.30)], 'traje', m | t.rot('corpo') & (ax > .13), True, .15); t.linha('L', [(-.046, 1.382), (-.032, 1.352), (-.004, 1.352), (.010, 1.382)], .011, 'luz', m | t.rot('corpo') & (ax > .13), True)
    t.pinta(m & (z > 1.250) & (z < 1.277) & (ax < .30), 'correia'); t.poli('L', [(-.061, 1.318), (.029, 1.318), (.029, 1.227), (-.061, 1.227)], 'bolso', m, True, .0); t.poli('R', [(-.040, 1.300), (.008, 1.300), (.008, 1.246), (-.040, 1.246)], 'luz', m, face=.2); t.linha('L', [(-.036, 1.287), (.004, 1.287)], .009, 'metal', m, face=.2)
    t.linha('L', [(.0, 1.218), (-.008, 1.190), (.009, 1.166), (-.002, 1.138)], .010, 'luz', m, True, 0); t.linha('L', [(-.075, 1.21), (-.1425, 1.1825), (-.146, 1.12)], .009, 'luz', t.rot('corpo') & (ax > .08), True, 0)
    # punho canelado, correia, bracadeira, munhequeira, luva
    t.pinta(m2 & (s > .035), 'canelado'); t.pinta(m2 & (s > .080), 'correia'); t.pinta(m2 & (s > .108), 'casaco'); t.pinta(m2 & (s > .045) & (s < .19) & (fora > .35), 'braceira', .15)
    t.linha('L', [(-.036, 1.112), (-.043, 1.071), (-.058, 1.044), (-.073, .985)], .008, 'luz', m2, True, .1); t.linha('L', [(.001, 1.108), (-.0145, 1.062), (-.021, 1.031), (-.040, .985)], .008, 'luz', m2, True, .1); t.linha('L', [(-.043, 1.071), (-.0145, 1.062)], .008, 'luz', m2, True, .1)
    t.pinta(m2 & (s > .186), 'braceira', .8); t.linha('L', [(-.084, .966), (-.046, .952)], .012, 'luz', m2, True, .3); t.pinta(m2 & (s > .246), 'luva')
    t.poli('L', [(-.098, .916), (-.064, .916), (-.070, .884), (-.102, .884)], 'luz', m2, True, .3); t.poli('L', [(-.092, .910), (-.070, .910), (-.075, .890), (-.096, .890)], 'braceira', m2, True, .3); t.linha('L', [(-.112, .862), (-.075, .862)], .009, 'metal', m2, True, .45)
    pol = m2 & (ax < .352) & (y < -.1) & (z < .90); t.pinta(m2 & ~pol & (z < .835), 'pele'); t.pinta(pol & (z < .853), 'pele')


def pernas(t, m):
    x, y, z = t.P.T; ax = abs(x); t.pinta(m, 'calca'); f = m & (y < 0)
    dobra = 0; t.linha('F', [(.148, .84), (.148, .81), (.106, .782), (.106, .713), (.075, .685)], .0021, 'costura', m & (x > 0), face=-.1); t.linha('F', [(-.150, .92), (-.140, .83)], .0021, 'costura', m); t.linha('B', [(.12, .90), (.135, .62)], .0021, 'costura', m, True)
    t.linha('F', [(.160, .84), (.166, .76), (.180, .69), (.194, .665)], .010, 'luz', m & (x > 0), face=-.2)
    for c in (.795, .725):
        t.pinta(m & (x < 0) & (abs(z - c - (x + .13) * .12) < .015), 'correia'); t.poli('F', [(-.160, c + .019), (-.112, c + .024), (-.112, c - .015), (-.160, c - .021)], 'metal', m); t.poli('F', [(-.147, c + .009), (-.125, c + .012), (-.125, c - .005), (-.147, c - .009)], 'bolso', m)
    # joelho, cano, tornozelo, sapato
    t.pinta(m & (z < .478), 'bota', dobra); t.poli('F', [(.112, .600), (.190, .600), (.200, .55), (.180, .492), (.126, .492), (.106, .55)], 'metal', m, True); t.poli('F', [(.128, .585), (.176, .585), (.170, .567), (.134, .567)], 'metal', m, True, mix=.8)
    t.linha('F', [(.140, .617), (.166, .617)], .013, 'luz', m, True); t.linha('F', [(.142, .455), (.172, .455)], .014, 'luz', m, True); t.linha('F', [(.112, .400), (.136, .365)], .011, 'luz', m, True); t.linha('F', [(.202, .400), (.186, .365)], .011, 'luz', m, True)
    t.poli('F', [(.157, .416), (.171, .416), (.171, .406), (.157, .406)], 'luz', m, True)
    for p in ([(.182, .432), (.126, .432), (.133, .387), (.175, .387), (.182, .432)], [(.200, .385), (.182, .345), (.133, .345), (.114, .385)], [(.186, .339), (.182, .207)], [(.133, .339), (.143, .207)]): t.linha('F', p, .0021, 'costura', m & (z < .47) & (z > .2), True)
    for p in ([(.101, .401), (.157, .401), (.181, .373), (.157, .352), (.101, .352), (.084, .373), (.101, .401)], [(.091, .285), (.108, .258), (.150, .258), (.164, .285)]): t.linha('B', [(a + .025, b) for a, b in p], .0021, 'costura', m, True)
    t.pinta(m & (z < .318) & (z > .288), 'correia'); t.pinta(m & (z < .195) & (z > .150), 'sola'); t.pinta(m & (z <= .150), 'sapato')
    t.linha('F', [(.165, .108), (.255, .108)], .030, 'sola', f & (z < .15) & (y < -.07), True, .1); t.linha('F', [(.190, .108), (.232, .108)], .013, 'luz', f, True, .1); t.bola('L', (.0, .105), .024, 'sola', m, True, .3); t.bola('L', (.0, .105), .012, 'luz', m, True, .3)
    t.pinta(m & (z < .046), 'sola'); t.pinta(m & (z < .036) & (z > .008) & ((y < -.150) | (y > .020)), 'luz')


def mochila(t):
    x, y, z = t.P.T; m = t.rot('mochila'); cab = t.rot('cabelo'); t.pinta(m, 'bolso'); fios = m & ((z < 1.185) | (x > .133)); t.pinta(fios, 'cabelo', .2); m = m & ~fios
    t.poli('B', [(-.035, 1.44), (.118, 1.44), (.118, 1.35), (.085, 1.300), (-.010, 1.300), (-.045, 1.35)], 'mochila', m | cab & (y > .05) & (z < 1.40)); t.linha('B', [(.000, 1.372), (.014, 1.335), (.058, 1.335), (.072, 1.372)], .010, 'luz', m); t.linha('B', [(.018, 1.314), (.054, 1.314)], .011, 'luz', m); t.poli('B', [(-.001, 1.281), (.049, 1.281), (.049, 1.236), (-.001, 1.236)], 'mochila', m); t.poli('B', [(.010, 1.269), (.038, 1.269), (.038, 1.247), (.010, 1.247)], 'braceira', m); t.linha('B', [(.017, 1.258), (.031, 1.258)], .009, 'luz', m)
    # faixa entre a gola e a mochila: painel do casaco com barra acesa; blocos da alca disfarcam a emenda no ombro esquerdo
    p = cab & (y > .02); t.poli('B', [(-.11, 1.475), (.118, 1.475), (.118, 1.395), (-.08, 1.395)], 'casaco', p, face=.2); t.poli('B', [(-.062, 1.452), (.090, 1.452), (.066, 1.412), (-.038, 1.412)], 'forro', p, face=.2); t.linha('B', [(-.010, 1.434), (.038, 1.434)], .011, 'luz', p, face=.2)
    t.poli('B', [(.118, 1.455), (.158, 1.455), (.185, 1.415), (.165, 1.37), (.118, 1.37)], 'correia', p, face=-.2); t.poli('B', [(.128, 1.428), (.160, 1.418), (.152, 1.392), (.122, 1.402)], 'metal', p, face=0, mix=.9)
    q = t.rot('corpo', 'gola') & (y > 0); t.linha('B', [(-.072, 1.445), (-.094, 1.396), (-.080, 1.345), (-.066, 1.305)], .030, 'correia', q); t.poli('B', [(-.078, 1.412), (-.106, 1.402), (-.112, 1.380), (-.084, 1.388)], 'metal', q, mix=.9); t.linha('B', [(-.056, 1.232), (-.095, 1.255), (-.125, 1.285)], .026, 'correia', q)

def pintar_machado(t):
    x, y, z = t.P.T; ax = abs(x); I = t.I; V = t.V
    for i in np.unique(I):
        s = I == i; lo, hi = V[s].min(0), V[s].max(0); c = (lo + hi) / 2; q = t.C == i; w = hi - lo; n = 'aco'
        if abs(c[0]) > .2 and w[2] > .4: n = 'lamina'
        elif w[0] > .15: n = 'haste'
        elif lo[2] > .5 and w[2] > .15: n = 'aco'
        elif lo[2] > .48: n = 'moldura'
        elif lo[2] > .35 and w[1] < .02 and w[0] < .05: n = 'luzclara'
        elif lo[2] > .35 and w[1] < .02: n = 'moldura'
        elif lo[2] > .34 and w[0] > .12: n = 'nucleo'
        elif lo[2] > .16 and w[2] > .15: n = 'encaixe'
        elif hi[2] < -.08 and w[2] > .3: n = 'punho'
        elif lo[2] < 0 and hi[2] > .1: n = 'cabo'
        elif -.445 < c[2] < -.434: n = 'anelv'
        t.pinta(q, n)
    lam = t.reg == IDX['lamina']; r = np.hypot(ax - .03, (z - .435)); fio = np.interp(abs(z - .435), [0, .04, .08, .12, .16, .20, .235, .263], [.266, .262, .252, .235, .211, .180, .146, .115]); cx = np.linspace(.16, .72, 120); b = np.clip(np.digitize(z, cx), 0, 120); lo = np.full(121, 9.); np.minimum.at(lo, b[lam], ax[lam]); dl = ax - lo[b]; lg = np.maximum(fio - lo[b], .004); t.pinta(lam & (dl < lg * .55), 'lam_dentro'); t.pinta(lam & (dl > lg * .10) & (dl < lg * .10 + .007) & (abs(z - .435) < .10), 'arco'); t.pinta(lam & (ax > fio), 'fio')
    ca = t.reg == IDX['punho']; t.mix[ca] = ((z[ca] * 1 + np.arctan2(y[ca], x[ca]) / 6.283 * .035) / .035 % 1 < .22) * 1.
