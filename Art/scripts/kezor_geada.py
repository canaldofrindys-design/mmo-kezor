# Kezor — Direção 2.0: miudezas e marcos da Escarpa da Geada Rubra e do Pico da Geada Eterna (WorldBuilder.Frost.cs). Os dois
# mapas espalhavam a árvore morta e o toco do pântano pintados de azul.
#   PinheiroNevado — pinheiro torto e ralo (~5 m), galhos em camadas desencontradas pesados de neve, gelo no tronco.
#   TroncoCaido    — tronco caído e partido (~4,2 m) com a raiz arrancada, neve por cima e pingentes por baixo.
#   PedraNevada    — rochedo de três pedras (~1,6 m) com capa de neve escorrida e gelo nas frestas.
#   CabecaColosso  — cabeça de pedra de um colosso antigo (~4 m), tombada e meio afundada na neve, com a coroa rachada,
#                    o gelo crescendo de um olho e uma brasa fria (azul) presa no outro.
# Organicamente assimétricos. Origem no chão, frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_geada.py', encoding='utf-8').read(), G)
#   G['build_geada']()
#   G['export_v2'](GEADA)   # Environment/
import math, random

GEADA = ['PinheiroNevado', 'TroncoCaido', 'PedraNevada', 'CabecaColosso']


def _gd_mats():
    return dict(
        bark=mat('FrostBark', '#4a3a32', rough=0.95),
        barkD=mat('FrostBarkDark', '#33281f', rough=0.95),
        wood=mat('FrostWoodCore', '#a08060', rough=0.9),
        pine=mat('FrostPine', '#3e6656', rough=0.9),
        pineD=mat('FrostPineDark', '#2f5246', rough=0.9),
        snow=mat('FrostSnow', '#eef4f8', rough=0.9),
        snowS=mat('FrostSnowShade', '#c8d6e4', rough=0.9),
        ice=mat('FrostIce', '#cfe8f5', rough=0.25),
        iceM=mat('FrostIceMid', '#9fc4dc', rough=0.25),
        rock=mat('FrostRock', '#5a6270', rough=0.95),
        rockL=mat('FrostRockLight', '#7a8696', rough=0.9),
        rockD=mat('FrostRockDark', '#3e4450', rough=0.95),
        glow=mat('FrostColdEmber', '#8fd0f0', emit=1.4),
    )


def _icicles(b, M, pts, rnd, lmin=0.15, lmax=0.45):
    for p in pts:
        b.tf(loc=p, rot=(180 + rnd.uniform(-6, 6), rnd.uniform(-6, 6), 0))
        b.cone((0, 0, 0), rnd.uniform(0.03, 0.06), rnd.uniform(lmin, lmax), 4, M['ice'] if rnd.random() < 0.5 else M['iceM'])
        b.reset()


def pinheiro_nevado(coll, name='PinheiroNevado'):
    M = _gd_mats(); b = B(); rnd = random.Random(2101)
    # tronco torto em três trechos
    trunk = [(0, 0, 0), (0.08, 0.04, 1.6), (-0.05, 0.1, 3.2), (0.06, 0.02, 4.6), (0.02, 0.06, 5.3)]
    for i in range(len(trunk) - 1):
        b.seg(trunk[i], trunk[i + 1], 0.3 - i * 0.06, M['bark'] if i % 2 == 0 else M['barkD'], w2=0.3 - (i + 1) * 0.06, d=0.3 - i * 0.06, d2=0.3 - (i + 1) * 0.06)
    # raízes
    for k in range(4):
        a = k * 1.57 + rnd.uniform(-0.3, 0.3)
        b.seg((0, 0, 0.25), (math.cos(a) * 0.6, math.sin(a) * 0.6, -0.05), 0.14, M['barkD'], w2=0.05, d=0.12, d2=0.05)
    # camadas de galhada (cones achatados e tortos), cada uma com a sua capa de neve
    tiers = ((1.3, 1.75, 0.95), (2.0, 1.5, 0.9), (2.7, 1.3, 0.85), (3.35, 1.0, 0.8), (3.95, 0.75, 0.75), (4.5, 0.48, 0.8))
    for i, (z, r, h) in enumerate(tiers):
        cx = trunk[min(i + 1, 3)][0] * 0.6; cy = trunk[min(i + 1, 3)][1] * 0.6
        n = 7 if i < 3 else 6
        ox, oy = rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25)
        sq = rnd.uniform(0.75, 1.0)   # galhada achatada de um lado (o vento)
        b.tf(loc=(cx + ox, cy + oy, z), rot=(rnd.uniform(-9, 9), rnd.uniform(-9, 9), rnd.uniform(0, 60)), scl=(1.0, sq, 1.0))
        prof = [(r, 0.0), (r * 0.82, h * 0.18), (r * 0.35, h * 0.75), (0.0, h)]
        b.lathe((0, 0, 0), prof, n, M['pine'] if i % 2 == 0 else M['pineD'])
        if i % 3 != 1:   # neve só em algumas camadas, e só no miolo de cima
            b.lathe((0, 0, 0.02), [(r * 0.76, h * 0.3), (r * 0.4, h * 0.75), (0.0, h * 1.05)], n, M['snow'])   # por cima da galhada
        else:
            b.ico((r * 0.35, 0, h * 0.5), (r * 0.35, r * 0.25, 0.08), M['snow'], jit=0.2, seed=60 + i)
        b.reset()
        # pontas de galho saindo da camada (sem simetria)
        for k in range(3):
            a = rnd.uniform(0, 2 * math.pi)
            b.seg((cx, cy, z + 0.1), (cx + math.cos(a) * (r + 0.3), cy + math.sin(a) * (r + 0.3), z - 0.15), 0.06, M['barkD'], w2=0.02, d=0.05, d2=0.02)
    # gelo escorrido no tronco e monte de neve no pé
    b.seg((0.18, -0.1, 1.2), (0.16, -0.12, 0.3), 0.07, M['iceM'], w2=0.03, d=0.05, d2=0.02)
    b.ico((0.1, 0.05, 0.02), (0.9, 0.8, 0.22), M['snow'], jit=0.2, seed=4, m2=M['snowS'])
    return env_single(name, coll, b)


def tronco_caido(coll, name='TroncoCaido'):
    M = _gd_mats(); b = B(); rnd = random.Random(2202)
    # tronco deitado ao longo de X, levemente torto, partido em dois com a ponta lascada
    pts = [(-2.0, 0.0, 0.32), (-0.9, 0.08, 0.36), (0.2, -0.05, 0.34), (0.75, 0.0, 0.3)]
    for i in range(len(pts) - 1):
        b.seg(pts[i], pts[i + 1], 0.62 - i * 0.04, M['bark'] if i % 2 == 0 else M['barkD'], w2=0.62 - (i + 1) * 0.04, d=0.6 - i * 0.04, d2=0.6 - (i + 1) * 0.04)
        if i > 0:   # nó na dobra, para fechar a emenda
            b.ico(pts[i], (0.33, 0.33, 0.32), M['bark'], jit=0.08, seed=i)
    for k in range(4):   # lascas da quebra
        b.tf(loc=(0.78, rnd.uniform(-0.15, 0.15), 0.3 + rnd.uniform(-0.12, 0.12)), rot=(rnd.uniform(-20, 20), 90 + rnd.uniform(-20, 20), 0))
        b.cone((0, 0, 0), 0.09, rnd.uniform(0.25, 0.45), 4, M['wood'])
        b.reset()
    # o pedaço que rolou, girado
    b.tf(loc=(1.3, 0.55, 0.25), rot=(0, 90, 24))
    b.lathe((0, 0, 0), [(0.0, 0.0), (0.24, 0.0), (0.25, 0.5), (0.22, 0.95), (0.0, 0.95)], 7, [M['wood'], M['barkD'], M['barkD'], M['wood']])
    b.reset()
    b.ico((1.75, 0.75, 0.47), (0.4, 0.2, 0.08), M['snow'], jit=0.2, seed=25)
    # raiz arrancada na ponta -X: discos de raiz tortos
    for k in range(7):
        a = k * 2 * math.pi / 7 + rnd.uniform(-0.2, 0.2)
        L = rnd.uniform(0.6, 1.0)
        p1 = (-2.2, math.cos(a) * L, 0.35 + math.sin(a) * L * 0.8)
        b.seg((-2.0, 0, 0.35), p1, 0.14, M['barkD'], w2=0.04, d=0.12, d2=0.04)
    b.ico((-2.25, 0.0, 0.3), (0.3, 0.55, 0.45), M['rockD'], jit=0.3, seed=9)   # terra presa na raiz
    # neve por cima do tronco e pingentes por baixo
    for i in range(len(pts) - 1):
        a, c = pts[i], pts[i + 1]
        b.ico(((a[0] + c[0]) / 2, (a[1] + c[1]) / 2, 0.62), (0.6, 0.3, 0.12), M['snow'], jit=0.2, seed=20 + i)
    _icicles(b, M, [(x, rnd.uniform(-0.28, 0.28), 0.1) for x in (-1.6, -1.1, -0.5, 0.1, 0.5)], rnd, 0.08, 0.15)
    b.ico((-0.4, 0.4, 0.0), (1.6, 0.6, 0.18), M['snow'], jit=0.2, seed=30, m2=M['snowS'])
    return env_single(name, coll, b)


def pedra_nevada(coll, name='PedraNevada'):
    M = _gd_mats(); b = B(); rnd = random.Random(2303)
    b.ico((0.0, 0.0, 0.55), (0.95, 0.8, 0.7), M['rock'], jit=0.35, seed=1, m2=M['rockD'], share=0.3)
    b.ico((0.75, 0.35, 0.3), (0.55, 0.5, 0.4), M['rockL'], jit=0.35, seed=2, m2=M['rock'])
    b.ico((-0.6, -0.45, 0.25), (0.45, 0.4, 0.3), M['rockD'], jit=0.35, seed=3, m2=M['rock'])
    b.ico((0.05, 0.05, 1.12), (0.75, 0.6, 0.22), M['snow'], jit=0.25, seed=4, m2=M['snowS'])
    b.ico((0.4, 0.35, 0.95), (0.35, 0.3, 0.12), M['snow'], jit=0.25, seed=5)
    b.ico((0.8, 0.4, 0.62), (0.35, 0.3, 0.1), M['snow'], jit=0.25, seed=6)
    b.seg((-0.3, -0.62, 0.8), (-0.35, -0.7, 0.25), 0.08, M['iceM'], w2=0.03, d=0.05, d2=0.02)
    b.ico((0.0, 0.0, 0.0), (1.4, 1.1, 0.16), M['snow'], jit=0.2, seed=7, m2=M['snowS'])
    return env_single(name, coll, b)


def cabeca_colosso(coll, name='CabecaColosso'):
    M = _gd_mats(); b = B(); rnd = random.Random(2404)
    # cabeça de rosto para -Y, afundada até o queixo (a neve sobe mais do lado +X)
    b.ico((0.0, 0.0, 1.5), (1.5, 1.35, 1.7), M['rock'], jit=0.18, seed=1, m2=M['rockD'], share=0.25)          # crânio
    b.ico((0.0, -1.0, 1.25), (1.0, 0.45, 1.1), M['rockL'], jit=0.15, seed=2, m2=M['rock'])                  # rosto
    b.ico((0.0, -1.35, 1.35), (0.2, 0.3, 0.42), M['rockL'], jit=0.12, seed=3)                               # nariz partido
    b.box((0.0, -1.28, 1.85), (1.3, 0.25, 0.18), M['rockD'])                                                 # sobrancelha
    for s in (-1, 1):
        b.ico((s * 0.45, -1.32, 1.6), (0.24, 0.12, 0.17), M['rockD'], jit=0.1, seed=4 + (s > 0))             # órbitas
    b.ico((0.0, -1.3, 0.75), (0.45, 0.14, 0.1), M['rockD'], jit=0.15, seed=6)                                # boca
    # coroa rachada: dentes de pedra irregulares, dois caídos
    for k in range(7):
        if k in (2, 5):
            continue
        a = math.pi * 0.15 + k * math.pi * 0.7 / 6
        x = math.cos(a) * 1.15; y = -0.2 + math.sin(a) * 0.2 - 0.6
        b.tf(loc=(x * 1.0, y + 0.55, 2.95), rot=(rnd.uniform(-8, 8), rnd.uniform(-8, 8), 0))
        b.cone((0, 0, 0), 0.28, rnd.uniform(0.5, 0.85), 4, M['rockL'] if k % 2 else M['rock'])
        b.reset()
    b.box((0.0, -0.05, 2.85), (2.4, 1.8, 0.3), M['rock'])
    # brasa fria presa no olho direito e gelo crescendo do esquerdo
    b.gem((0.45, -1.42, 1.6), 0.12, 0.2, M['glow'], n=5)
    b.reset()
    for k in range(5):
        a = rnd.uniform(-0.6, 0.6)
        b.tf(loc=(-0.6 + rnd.uniform(-0.1, 0.1), -1.5, 1.45 + rnd.uniform(-0.1, 0.1)), rot=(90 + rnd.uniform(-35, 25), 0, math.degrees(a)))
        b.lathe((0, 0, 0), [(0.08, 0.0), (0.1, 0.35), (0.05, 0.6), (0.0, 0.8 + k * 0.08)], 5, M['ice'] if k % 2 else M['iceM'])
        b.reset()
    # rachadura de gelo na testa
    b.seg((0.3, -1.2, 2.55), (0.05, -1.32, 2.05), 0.06, M['glow'], d=0.04)
    # neve acumulada: no topo, na lateral e afundando o queixo
    b.ico((0.4, 0.2, 3.05), (1.0, 0.9, 0.2), M['snow'], jit=0.25, seed=40)
    b.ico((0.0, -0.5, 0.15), (2.4, 2.0, 0.55), M['snow'], jit=0.22, seed=41, m2=M['snowS'], share=0.4)
    b.ico((1.6, 0.6, 0.25), (1.0, 1.2, 0.5), M['snowS'], jit=0.25, seed=42, m2=M['snow'])
    for k in range(3):   # lascas de pedra caídas
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(2.0, 2.6)
        b.ico((math.cos(a) * r, math.sin(a) * r, 0.18), (0.35, 0.3, 0.25), M['rockD'], jit=0.3, seed=50 + k, m2=M['rock'])
    return env_single(name, coll, b)


def build_geada():
    """Monta as quatro peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (pinheiro_nevado, tronco_caido, pedra_nevada, cabeca_colosso)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 10, 84, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
