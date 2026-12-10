# Kezor — Direção 2.0: restos do cerco em volta da Fortaleza de Cinzarrubra (WorldBuilder.Fortress.cs). O entulho de fora da
# muralha externa era um punhado de icosaedros soltos.
#   EntulhoCerco       — monte de alvenaria derrubada (~2,6 m): blocos talhados, uma ameia inteira tombada, uma viga
#                        queimada partida, duas pedras de catapulta e brasa ainda acesa entre as pedras.
#   CatapultaQuebrada  — catapulta de madeira dos atacantes (~4,5 m), caída de lado: chassi torto, uma roda solta, o braço
#                        partido no meio, a corda arrebentada e a concha com pedras derramadas.
# Origem no chão, frente -Y. Cores puxadas para o cinza-avermelhado da Fortaleza (o cliente ainda tinge por cima).
# Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_restos_cerco.py', encoding='utf-8').read(), G)
#   G['build_restos']()
#   G['export_v2'](RESTOS)   # Environment/
import math, random

RESTOS = ['EntulhoCerco', 'CatapultaQuebrada']


def _rc_mats():
    return dict(
        stone=mat('SiegeStone', '#6a5e58', rough=0.9),
        stoneD=mat('SiegeStoneDark', '#4e4440', rough=0.95),
        stoneL=mat('SiegeStoneLight', '#82746c', rough=0.9),
        ash=mat('SiegeAsh', '#3a3230', rough=1.0),
        wood=mat('SiegeWood', '#5a4232', rough=0.85),
        woodD=mat('SiegeWoodDark', '#3e2c22', rough=0.9),
        char=mat('SiegeCharred', '#221c1a', rough=1.0),
        rope=mat('SiegeRope', '#8a7458', rough=1.0),
        iron=mat('SiegeIron', '#2a2624', rough=0.6, metal=0.6),
        ember=mat('SiegeEmber', '#e8682a', emit=1.6),
    )


def _block(b, loc, size, rot, m):
    b.tf(loc=loc, rot=rot)
    b.box((0, 0, 0), size, m)
    b.reset()


def entulho_cerco(coll, name='EntulhoCerco'):
    global ROUND
    M = _rc_mats(); b = B(); rnd = random.Random(6101)
    old, ROUND = ROUND, False
    cols0 = (M['stone'], M['stoneD'])
    try:
        # leito de cascalho e cinza
        b.ico((0, 0, 0.0), (1.3, 0.95, 0.3), M['ash'], jit=0.3, seed=1, zmin=0.0)
        b.ico((0.4, 0.2, 0.05), (0.8, 0.6, 0.35), M['stoneD'], jit=0.35, seed=2, zmin=0.0)
        for k in range(7):   # cascalho miúdo espalhado na borda
            a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(1.0, 1.5)
            g = rnd.uniform(0.08, 0.16)
            b.ico((math.cos(a) * r, math.sin(a) * r * 0.8, g * 0.4), (g, g * 0.9, g * 0.7), cols0[k % 2], jit=0.3, seed=40 + k)
        # ameia inteira tombada (merlão com o pedaço de parapeito)
        _block(b, (-0.45, -0.1, 0.4), (0.95, 0.5, 0.6), (8, 72, 18), M['stone'])
        _block(b, (-0.3, -0.12, 0.78), (0.42, 0.45, 0.4), (8, 72, 18), M['stoneL'])
        # blocos talhados empilhados e caídos
        cols = (M['stone'], M['stoneL'], M['stoneD'])
        for k in range(12):
            a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.35, 1.15)
            s = rnd.uniform(0.22, 0.42)
            _block(b, (math.cos(a) * r, math.sin(a) * r * 0.8, s * 0.32), (s * 1.4, s * 0.8, s * 0.65),
                   (rnd.uniform(-14, 14), rnd.uniform(-20, 20), rnd.uniform(0, 360)), cols[k % 3])
        # dois blocos encostados um no outro, de pé
        _block(b, (0.75, 0.25, 0.55), (0.45, 0.42, 1.1), (0, 22, 30), M['stone'])
        _block(b, (0.98, -0.05, 0.4), (0.4, 0.4, 0.8), (0, -16, 12), M['stoneD'])
    finally:
        ROUND = old
    # viga queimada partida, atravessada no monte
    b.seg((-1.3, 0.55, 0.12), (0.1, 0.35, 0.62), 0.2, M['char'], d=0.18)
    b.seg((0.1, 0.35, 0.62), (0.45, 0.32, 0.7), 0.17, M['woodD'], w2=0.08, d=0.15, d2=0.06)   # ponta lascada
    b.seg((-1.6, -0.7, 0.08), (-0.9, -0.95, 0.12), 0.14, M['woodD'], d=0.12)                  # caibro caído
    # pedras de catapulta
    b.ico((0.3, -0.75, 0.24), (0.26, 0.26, 0.24), M['stoneL'], jit=0.12, seed=7, sub=2)
    b.ico((-1.1, 0.0, 0.2), (0.21, 0.21, 0.2), M['stone'], jit=0.12, seed=8, sub=2)
    # brasa ainda acesa entre as pedras
    b.ico((0.1, -0.35, 0.3), (0.2, 0.15, 0.1), M['ember'], jit=0.3, seed=9)
    b.ico((-0.85, 0.5, 0.26), (0.14, 0.12, 0.08), M['ember'], jit=0.3, seed=10)
    b.ico((0.55, -0.55, 0.22), (0.1, 0.1, 0.06), M['ember'], jit=0.3, seed=11)
    return env_single(name, coll, b)


def _wheel(b, c, rot, M):
    b.tf(loc=c, rot=rot)
    # aro: anel oco (dá para ver os raios por dentro) e a cinta de ferro por fora
    b.lathe((0, 0, -0.08), [(0.46, 0.0), (0.55, 0.0), (0.55, 0.16), (0.46, 0.16), (0.46, 0.0)], 10, M['woodD'], caps=False)
    b.lathe((0, 0, -0.06), [(0.55, 0.0), (0.58, 0.02), (0.58, 0.1), (0.55, 0.12)], 10, M['iron'], caps=False)
    b.cyl((0, 0, -0.12), 0.12, 0.12, 0.24, 6, M['wood'])
    for k in range(5):
        a = k * 2 * math.pi / 5
        b.seg((0, 0, 0), (math.cos(a) * 0.5, math.sin(a) * 0.5, 0), 0.07, M['wood'], d=0.06)
    b.reset()


def catapulta_quebrada(coll, name='CatapultaQuebrada'):
    M = _rc_mats(); b = B(); rnd = random.Random(6202)
    TILT = (0, 14, 6)   # chassi caído para um lado e torcido de leve
    L, W = 1.9, 0.8
    b.tf(loc=(0, 0, 0), rot=TILT)
    for s in (-1, 1):   # longarinas
        b.seg((s * W, -L, 0.35), (s * W, L, 0.35), 0.22, M['wood'], d=0.24)
    for y in (-L + 0.2, -0.3, L - 0.2):   # travessas
        b.seg((-W - 0.1, y, 0.38), (W + 0.1, y, 0.38), 0.18, M['woodD'], d=0.18)
    # torre de apoio: dois montantes, escoras e o travessão do batente
    for s in (-1, 1):
        b.seg((s * W, 0.1, 0.45), (s * W * 0.85, -0.5, 2.0), 0.18, M['wood'], d=0.18)
        b.seg((s * W, 0.9, 0.45), (s * W * 0.85, -0.45, 1.95), 0.14, M['woodD'], d=0.14)
    b.seg((-W, -0.52, 2.0), (W, -0.52, 2.0), 0.2, M['wood'], d=0.2)
    b.box((0, -0.52, 2.13), (0.5, 0.26, 0.12), M['rope'])   # almofada de corda no batente
    b.seg((-W, 0.6, 0.6), (W, 0.6, 0.6), 0.12, M['iron'], d=0.12)   # eixo
    # braço partido: o toco ainda preso ao eixo, apontando para cima
    b.seg((0, 0.6, 0.6), (0, -0.2, 1.55), 0.2, M['wood'], w2=0.16, d=0.2, d2=0.16)
    b.seg((0, -0.2, 1.55), (0.08, -0.32, 1.75), 0.14, M['woodD'], w2=0.05, d=0.13, d2=0.04)   # lascas da quebra
    b.seg((0, -0.2, 1.55), (-0.1, -0.28, 1.7), 0.08, M['char'], w2=0.03, d=0.08, d2=0.03)
    b.reset()
    # tambor de torção (feixe de corda em volta do eixo)
    b.tf(loc=(0, 0.6, 0.6), rot=(TILT[0], 90 + TILT[1], TILT[2]))
    b.lathe((0, 0, -0.35), [(0.2, 0.0), (0.25, 0.35), (0.2, 0.7)], 8, M['rope'])
    b.reset()
    # três rodas ainda presas
    _wheel(b, (0.95, -1.35, 0.72), (0, 90, 14), M)
    _wheel(b, (0.95, 1.35, 0.72), (0, 90, 14), M)
    _wheel(b, (-0.95, -1.35, 0.3), (0, 90, 14), M)
    # a quarta roda solta, deitada no chão ao lado
    _wheel(b, (-1.9, 1.3, 0.1), (4, 0, 25), M)
    # metade de cima do braço caída à frente, com a concha e as pedras derramadas
    b.seg((0.6, -2.0, 0.14), (-0.5, -3.3, 0.16), 0.17, M['wood'], w2=0.15, d=0.17, d2=0.15)
    b.seg((0.6, -2.0, 0.14), (0.78, -1.84, 0.2), 0.12, M['woodD'], w2=0.04, d=0.12, d2=0.04)
    b.tf(loc=(-0.65, -3.5, 0.18), rot=(0, 0, 40))
    b.lathe((0, 0, -0.1), [(0.0, 0.0), (0.18, 0.0), (0.42, 0.12), (0.46, 0.26), (0.38, 0.26), (0.3, 0.14), (0.0, 0.1)], 8, M['woodD'], caps=False)
    b.reset()
    for k in range(4):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.5, 1.2)
        s = rnd.uniform(0.17, 0.26)
        b.ico((-0.65 + math.cos(a) * r, -3.5 + math.sin(a) * r, s * 0.9), (s, s, s * 0.92), M['stoneL'] if k % 2 else M['stone'],
              jit=0.12, seed=20 + k, sub=2)
    # corda arrebentada pendurada do batente e um rolo dela no chão
    b.seg((0.3, -0.5, 2.05), (0.5, -0.9, 1.2), 0.04, M['rope'], d=0.04)
    b.seg((0.5, -0.9, 1.2), (0.62, -1.1, 0.75), 0.04, M['rope'], d=0.04)
    b.lathe((1.5, 0.2, 0.0), [(0.22, 0.0), (0.34, 0.0), (0.36, 0.05), (0.32, 0.09), (0.22, 0.09), (0.2, 0.04), (0.22, 0.0)], 8, M['rope'], caps=False)
    # chão queimado e brasa no meio do chassi
    b.ico((0, 0, 0.02), (2.0, 2.6, 0.05), M['ash'], jit=0.25, seed=30)
    b.ico((0.1, -0.4, 0.28), (0.22, 0.3, 0.1), M['ember'], jit=0.3, seed=31)
    b.ico((-0.4, 1.0, 0.22), (0.15, 0.2, 0.07), M['char'], jit=0.3, seed=32)
    return env_single(name, coll, b)


def build_restos():
    """Monta as duas peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (entulho_cerco, catapulta_quebrada)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 8, 140, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
