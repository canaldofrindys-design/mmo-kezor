# Kezor — Direção 2.0: grade de ferro dos cemitérios (WorldBuilder.GothicKit.cs, IronFence).
#   GradeFerro  — lance de grade de 2 m (ao longo de Y, de -1 a +1; no Unity, ao longo de Z) sobre mureta de pedra:
#                 barras de ferro batido com ponta de lança e farpas, duas travessas, volutas no alto e barras curtas no pé.
#                 Altura das barras 1,5 m (o cliente estica na altura pedida e no comprimento do trecho).
#   PilarGrade  — pilar de pedra que fecha os lances: base, fuste com painel rebaixado, capitel e pinha de bronze.
# Medidas do kit procedural (mureta 0,32 × 0,3 m; barras de 0,25 a 1,75 m). Requer o namespace do kezor_gotico.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_grade.py', encoding='utf-8').read(), G)
#   G['build_grade']()
#   G['export_v2'](GRADE)   # Environment/
import math, random

GRADE = ['GradeFerro', 'PilarGrade']


def _spear(b, M, x, y, z, s=1.0):
    """Ponta de lança de ferro batido com duas farpas laterais."""
    b.gem((x, y, z + 0.09 * s), 0.035 * s, 0.18 * s, M['iron'], n=4)
    for d in (-1, 1):
        b.seg((x, y, z + 0.02 * s), (x, y + d * 0.045 * s, z + 0.07 * s), 0.014 * s, M['iron'], w2=0.004, d=0.01, up=(1, 0, 0))
    b.cyl((x, y, z - 0.015), 0.022, 0.022, 0.03, 6, M['ironL'])


def _curl(b, M, x, yc, zc, r, a0, a1, n=6):
    """Voluta: arco de barra fina no plano YZ."""
    pts = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        rr = r * (1 - 0.35 * i / n)
        pts.append((x, yc + math.cos(a) * rr, zc + math.sin(a) * rr))
    for p0, p1 in zip(pts[:-1], pts[1:]):
        b.seg(p0, p1, 0.014, M['iron'], d=0.014)


def grade_ferro(coll, name='GradeFerro'):
    """A grade se repete muito nos cemitérios: barras facetadas (sem o arredondamento do mid poly) para caber no orçamento."""
    global ROUND
    old, ROUND = ROUND, False
    try:
        return _grade_ferro(coll, name)
    finally:
        ROUND = old


def _grade_ferro(coll, name):
    M = _got_mats(); b = B(); rnd = random.Random(5)
    L, H = 2.0, 1.5
    # mureta de pedra em dois blocos, com capa chanfrada
    for i, (y0, y1) in enumerate(((-1.0, -0.02), (0.02, 1.0))):
        b.box((rnd.uniform(-0.01, 0.01), (y0 + y1) / 2, 0.11), (0.32, y1 - y0 - 0.02, 0.24), _stone_tone(M, rnd))
    b.box((0, 0, 0.255), (0.36, L, 0.05), M['stoneL'], top=(0.8, 1.0))
    # barras: altura alternada, ponta de lança em cima
    n = 6
    for i in range(n + 1):
        y = -L / 2 + L * i / n
        if i in (0, n):
            continue   # as pontas ficam sob os pilares
        hh = H + (0.12 if i % 2 == 0 else 0.0)
        b.box((0, y, 0.28 + hh / 2), (0.032, 0.032, hh), M['iron'])
        _spear(b, M, 0, y, 0.28 + hh, 1.0 if i % 2 == 0 else 0.8)
    # travessas
    for z in (0.47, 0.28 + H - 0.24):
        b.box((0, 0, z), (0.04, L, 0.04), M['iron'])
        for i in range(1, n):
            y = -L / 2 + L * i / n
            b.box((0, y, z), (0.05, 0.05, 0.05), M['ironL'])
    # volutas entre a travessa de cima e o topo das barras baixas
    zt = 0.28 + H - 0.24
    for i in range(n):
        yc = -L / 2 + L * (i + 0.5) / n
        _curl(b, M, 0, yc, zt + 0.1, 0.07, -90, 200, n=4)
    # barras curtas no pé (entre a mureta e a travessa de baixo), alternadas
    for i in range(n):
        y = -L / 2 + L * (i + 0.5) / n
        b.box((0, y, 0.375), (0.024, 0.024, 0.19), M['iron'])
        b.gem((0, y, 0.48 + 0.04), 0.018, 0.06, M['iron'], n=4)
    # ferrugem e musgo
    for k in range(3):
        b.ico((rnd.choice((-1, 1)) * 0.17, rnd.uniform(-0.9, 0.9), 0.04), (0.06, 0.18, 0.05), M['moss'], jit=0.3, seed=10 + k)
    return env_single(name, coll, b)


def pilar_grade(coll, name='PilarGrade'):
    M = _got_mats(); b = B(); rnd = random.Random(9)
    H = 1.5 + 0.3
    b.box((0, 0, 0.12), (0.34, 0.34, 0.24), M['stoneD'], top=(0.92, 0.92))
    z = 0.24
    while z < H - 0.02:   # fuste em três pedras
        h = min(0.52, H - z)
        b.box((rnd.uniform(-0.005, 0.005), rnd.uniform(-0.005, 0.005), z + h / 2), (0.24, 0.24, h - 0.02), _stone_tone(M, rnd))
        z += 0.52
    for s in (-1, 1):   # painel rebaixado nas faces da frente e de trás
        b.box((0, s * 0.121, 0.95), (0.13, 0.008, 0.6), M['stoneM'])
        b.box((0, s * 0.124, 1.22), (0.05, 0.006, 0.05), M['bronze'])
    b.box((0, 0, H + 0.03), (0.3, 0.3, 0.06), M['stoneL'])
    b.box((0, 0, H + 0.1), (0.24, 0.24, 0.08), M['stone'], top=(0.7, 0.7))
    # pinha de bronze sobre o capitel
    b.cyl((0, 0, H + 0.14), 0.05, 0.035, 0.05, 8, M['bronze'])
    b.lathe((0, 0, H + 0.19), [(0.0, 0.0), (0.07, 0.04), (0.075, 0.1), (0.05, 0.17), (0.0, 0.24)], 8, M['bronze'])
    b.gem((0, 0, H + 0.47), 0.02, 0.06, M['bronze'], n=4)
    b.ico((0.13, -0.08, 0.05), (0.08, 0.1, 0.05), M['moss'], jit=0.3, seed=3)
    return env_single(name, coll, b)


def build_grade():
    """Monta as duas peças na coleção Environment, enfileiradas, e devolve os nomes."""
    c = collection('Environment')
    out = []
    for i, fn in enumerate((grade_ferro, pilar_grade)):
        r = fn(c)
        r.location = (480 + i * 4, 52, 0)
        if fn is pilar_grade:   # a grade se repete muito: fica facetada, sem o arredondamento do mid poly
            midpoly(r, level=0, sharp_deg=35)
        out.append(r.name)
    return out
