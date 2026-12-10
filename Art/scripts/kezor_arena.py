# Kezor — Direção 2.0: coluna e tocha da Arena do Crepúsculo (mapa 12; design/gdd/event-arena.md §3.1 e §3.6).
#   ColunaArena — coluna do fosso (obstáculo do servidor de raio 1,3 m, ~5 m): plinto, quatro tambores lascados com caneluras e
#                 marcas de golpes, corrente com grilhão enrolada, faixa de estandarte rasgada amarrada e capitel com um canto
#                 quebrado; um suporte de tocha aceso na frente (-Y; o cliente vira para o centro do fosso).
#   TochaArena  — tocha de ferro da mureta do fosso: haste torcida, cesto de ferro e chama.
# Requer o mesmo namespace do kezor_monsters2.py (B, mat, loft, blob, env_single, midpoly). Cores de KezorPalette.ArenaCrepusculo.
#
# Uso no Blender:
#   exec(open(D + 'kezor_arena.py', encoding='utf-8').read(), G)
#   G['build_arena']()
#   G['export_v2'](['ColunaArena', 'TochaArena'])   # Environment/
import math, random


def _arena_mats():
    return dict(
        stone=mat('ArenaStone', '#55504a', rough=0.95),
        stoneD=mat('ArenaStoneDark', '#3e3836', rough=0.95),
        scar=mat('ArenaScar', '#2a2624', rough=1.0),
        iron=mat('ArenaIron', '#2a2624', rough=0.6, metal=0.5),
        ironL=mat('ArenaIronWorn', '#4a4440', rough=0.5, metal=0.55),
        banner=mat('ArenaBanner', '#6a2020'),
        bannerD=mat('ArenaBannerDark', '#4a1616'),
        flame=mat('ArenaTorchFlame', '#f07a30', emit=2.2),
        core=mat('ArenaTorchCore', '#ffc07a', emit=3.0),
        wood=mat('ArenaWood', '#3a2a22'),
    )


def _torch_head(b, M, c, s=1.0):
    """Cesto de ferro com a chama: anel de grades, brasa e duas línguas de fogo."""
    x, y, z = c
    b.lathe((x, y, z), [(0.06 * s, 0.0), (0.16 * s, 0.12 * s), (0.2 * s, 0.26 * s), (0.17 * s, 0.26 * s), (0.13 * s, 0.14 * s)], 8, M['iron'], caps=False)
    b.lathe((x, y, z), [(0.13 * s, 0.14 * s), (0.0, 0.18 * s)], 8, M['flame'], caps=False)
    loft(b, [(x, y, z + 0.16 * s, 0.13 * s, 0.11 * s, 2.0), (x + 0.02 * s, y, z + 0.34 * s, 0.11 * s, 0.09 * s, 2.0),
             (x + 0.05 * s, y, z + 0.62 * s, 0.0, 0.0)], M['flame'], n=6)
    loft(b, [(x, y, z + 0.16 * s, 0.07 * s, 0.06 * s, 2.0), (x - 0.02 * s, y, z + 0.4 * s, 0.0, 0.0)], M['core'], n=5)


def coluna_arena(coll, name='ColunaArena'):
    M = _arena_mats()
    b = B()
    R = 1.3
    rnd = random.Random(12)
    # plinto em dois degraus
    b.box((0, 0, 0.2), (R * 2.4, R * 2.4, 0.4), M['stoneD'], top=(0.96, 0.96))
    b.box((0, 0, 0.52), (R * 2.15, R * 2.15, 0.24), M['stone'], top=(0.97, 0.97))
    # tambores: cada um um pouco torto e mais fino, com lascas e caneluras escuras
    z = 0.64
    for k in range(4):
        h = 1.02
        r0, r1 = R * (1.0 - k * 0.035), R * (0.97 - k * 0.035)
        ox, oy = rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.03)
        b.lathe((ox, oy, z), [(r0, 0.0), (r0 * 1.01, 0.08), (r1 * 1.01, h - 0.08), (r1, h)], 16, M['stone'] if k % 2 else M['stoneD'])
        for i in range(16):   # caneluras
            a = i * 2 * math.pi / 16
            b.seg((ox + math.cos(a) * (r0 + 0.002), oy + math.sin(a) * (r0 + 0.002), z + 0.12),
                  (ox + math.cos(a) * (r1 + 0.002), oy + math.sin(a) * (r1 + 0.002), z + h - 0.12), 0.07, M['scar'], d=0.012,
                  up=(math.cos(a), math.sin(a), 0))
        for j in range(2):    # lascas na borda do tambor
            a = rnd.uniform(0, 2 * math.pi)
            b.ico((ox + math.cos(a) * r1, oy + math.sin(a) * r1, z + h - 0.04), (0.2, 0.2, 0.1), M['scar'], jit=0.3, seed=k * 10 + j)
        z += h
    # marcas de golpes: talhos diagonais escuros no lado do fosso (frente)
    for i in range(5):
        a = -math.pi / 2 + rnd.uniform(-0.9, 0.9)
        zz = rnd.uniform(1.2, 3.6)
        p0 = (math.cos(a) * (R * 0.98), math.sin(a) * (R * 0.98), zz)
        p1 = (math.cos(a + 0.18) * (R * 0.98), math.sin(a + 0.18) * (R * 0.98), zz - 0.3)
        b.seg(p0, p1, 0.05, M['scar'], d=0.03, up=(math.cos(a), math.sin(a), 0))
    # corrente enrolada em espiral no segundo tambor e o grilhão pendurado
    links = 26
    for i in range(links):
        t = i / links
        a = t * 2 * math.pi * 1.1 + 0.6
        zz = 1.9 + t * 0.5
        rr = R * 0.99 + 0.04
        p0 = (math.cos(a) * rr, math.sin(a) * rr, zz)
        a2 = (i + 1) / links * 2 * math.pi * 1.1 + 0.6
        p1 = (math.cos(a2) * rr, math.sin(a2) * rr, 1.9 + (i + 1) / links * 0.5)
        b.seg(p0, p1, 0.06, M['iron'] if i % 2 else M['ironL'], d=0.035)
    a = 0.6 + 2 * math.pi * 1.1
    hang = (math.cos(a) * (R + 0.05), math.sin(a) * (R + 0.05), 2.4)
    for k in range(5):
        b.seg((hang[0], hang[1], hang[2] - k * 0.12), (hang[0], hang[1], hang[2] - (k + 1) * 0.12), 0.05, M['iron'], d=0.035)
    for k in range(8):
        t0, t1 = 2 * math.pi * k / 8, 2 * math.pi * (k + 1) / 8
        b.seg((hang[0] + math.cos(t0) * 0.1, hang[1], hang[2] - 0.72 + math.sin(t0) * 0.1),
              (hang[0] + math.cos(t1) * 0.1, hang[1], hang[2] - 0.72 + math.sin(t1) * 0.1), 0.04, M['ironL'], d=0.04)
    # faixa de estandarte rasgada amarrada no terceiro tambor, pendendo para o lado de fora (-X)
    b.lathe((0, 0, 3.0), [(R * 0.94 + 0.03, 0.0), (R * 0.94 + 0.03, 0.18)], 16, M['bannerD'], caps=False)
    b.tf(loc=(-R * 0.94 - 0.05, 0.0, 3.0), rot=(0, 0, 90))
    b.prism([(-0.28, 0.0), (0.28, 0.0), (0.3, -0.9), (0.12, -0.7), (0.02, -1.15), (-0.14, -0.8), (-0.3, -1.0)], -0.015, 0.015, M['banner'])
    b.reset()
    # capitel: ábaco quadrado com um canto quebrado e a fuligem da tocha
    b.lathe((0, 0, z), [(R * 0.86, 0.0), (R * 1.05, 0.22)], 16, M['stone'])
    b.box((0, 0, z + 0.4), (R * 2.3, R * 2.3, 0.36), M['stoneD'], top=(1.0, 1.0))
    b.ico((R * 1.05, R * 1.05, z + 0.4), (0.36, 0.36, 0.26), M['scar'], jit=0.25, seed=77)   # canto partido
    # suporte de tocha na frente (-Y), que o cliente vira para o centro do fosso
    ty = -R * 0.97
    b.seg((0, ty, 2.6), (0, ty - 0.42, 2.95), 0.07, M['iron'], d=0.07)
    b.seg((0, ty, 3.2), (0, ty - 0.42, 2.95), 0.06, M['iron'], d=0.06)
    _torch_head(b, M, (0, ty - 0.46, 2.95), s=1.3)
    b.box((0, ty - 0.03, 3.6), (0.5, 0.04, 0.9), M['scar'])
    return env_single(name, coll, b)


def tocha_arena(coll, name='TochaArena'):
    M = _arena_mats()
    b = B()
    b.lathe((0, 0, 0), [(0.18, 0.0), (0.16, 0.08), (0.08, 0.12)], 8, M['iron'])
    # haste torcida: segmentos que giram em volta do eixo
    pts = []
    for i in range(9):
        t = i / 8
        a = t * math.pi * 3
        pts.append((math.cos(a) * 0.02, math.sin(a) * 0.02, 0.1 + t * 1.6))
    for i in range(8):
        b.seg(pts[i], pts[i + 1], 0.07, M['iron'] if i % 2 else M['ironL'], d=0.07)
    b.lathe((0, 0, 1.0), [(0.06, 0.0), (0.075, 0.03), (0.06, 0.06)], 8, M['ironL'])
    _torch_head(b, M, (0, 0, 1.7), s=1.3)
    return env_single(name, coll, b)


def build_arena():
    """Monta a coluna e a tocha na coleção Environment, longe do resto, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        a = coluna_arena(c)
        a.location = (345, 0, 0)
        t = tocha_arena(c)
        t.location = (352, 0, 0)
        for r in (a, t):
            midpoly(r, level=0, sharp_deg=35)
        return [a.name, t.name]
    finally:
        ROUND = old
