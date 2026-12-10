# Kezor — Direção 2.0: obstáculos pequenos dos mapas de gelo e de sal, no lugar dos cones procedurais.
#   AgulhaGelo — agulha de gelo da Escarpa e do Pico (obstáculo de raio 1,2 m): feixe de cristais de gelo inclinados de alturas
#                diferentes (até ~5,5 m), base de rocha com neve e lascas no chão.
#   ColunaSal  — coluna de sal das Dunas (raio 1,2 m): cristais de sal branco-rosados em feixe, crosta de sal e areia na base.
#   PilarSal   — pilar das passagens do Templo de Sal: arenito em tambores gastos com capitel de sal e crosta escorrida.
# Requer o mesmo namespace do kezor_monsters2.py (B, mat, loft, env_single, midpoly, _crystal_cluster).
# O cliente gira cada peça em Y (e varia um pouco a escala) para os obstáculos não ficarem iguais.
#
# Uso no Blender:
#   exec(open(D + 'kezor_cristais.py', encoding='utf-8').read(), G)
#   G['build_cristais']()
#   G['export_v2'](['AgulhaGelo', 'ColunaSal', 'PilarSal'])   # Environment/
import math, random


def _prism_shard(b, base, h, r, m, tilt, az, n=6):
    """Cristal de n lados: corpo reto até 75% e a ponta facetada, inclinado tilt graus na direção az."""
    t, a = math.radians(tilt), math.radians(az)
    d = (math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), math.cos(t))
    p = lambda k: (base[0] + d[0] * h * k, base[1] + d[1] * h * k, base[2] + d[2] * h * k)
    p0, p1, p2 = p(0.0), p(0.75), p(1.0)
    loft(b, [(p0[0], p0[1], p0[2], r, r, 2.0), (p1[0], p1[1], p1[2], r * 0.9, r * 0.9, 2.0), (p2[0], p2[1], p2[2], 0.0, 0.0)], m, n=n)


def agulha_gelo(coll, name='AgulhaGelo'):
    ice = mat('NeedleIce', '#b8c8d6', rough=0.25)
    iceB = mat('NeedleIceBlue', '#8fc0e0', rough=0.25)
    iceD = mat('NeedleIceDeep', '#4a7aa0', rough=0.3)
    rock = mat('NeedleRock', '#4a5260', rough=0.95)
    snow = mat('NeedleSnow', '#e8eef2', rough=1.0)
    b = B()
    b.ico((0, 0, 0.15), (1.25, 1.1, 0.45), rock, jit=0.2, seed=1, zmin=0.0)
    b.ico((0.3, -0.2, 0.42), (0.8, 0.7, 0.2), snow, jit=0.2, seed=2, zmin=0.3)
    rnd = random.Random(5)
    spec = ((0.0, 0.0, 5.4, 0.5, 6, ice), (0.45, 0.25, 3.8, 0.36, 18, iceB), (-0.4, 0.3, 3.2, 0.32, 22, ice),
            (0.15, -0.5, 2.6, 0.28, 25, iceD), (-0.35, -0.35, 2.0, 0.24, 32, iceB), (0.6, -0.15, 1.5, 0.2, 40, ice))
    for (x, y, h, r, tilt, m) in spec:
        az = math.degrees(math.atan2(y, x)) if (x or y) else rnd.uniform(0, 360)
        _prism_shard(b, (x, y, 0.2), h, r, m, tilt, az)
    for i in range(5):   # lascas caídas
        a = rnd.uniform(0, 2 * math.pi); rr = rnd.uniform(1.2, 1.7)
        _prism_shard(b, (math.cos(a) * rr, math.sin(a) * rr, 0.0), rnd.uniform(0.3, 0.6), 0.08, ice, 70, math.degrees(a), n=5)
    return env_single(name, coll, b)


def coluna_sal(coll, name='ColunaSal'):
    salt = mat('ThroneSalt', '#f0dcd4', rough=0.6)
    saltR = mat('ThroneSaltRed', '#d4968a', rough=0.6)
    crust = mat('ThroneSaltCrust', '#c8805e', rough=1.0)
    sand = mat('DuneSand', '#b0664a', rough=1.0)
    b = B()
    b.ico((0, 0, 0.1), (1.35, 1.2, 0.3), sand, jit=0.2, seed=11, zmin=0.0)
    b.ico((0, 0, 0.3), (0.95, 0.9, 0.35), crust, jit=0.25, seed=12, zmin=0.1)
    rnd = random.Random(15)
    spec = ((0.0, 0.0, 4.4, 0.55, 5, salt), (0.45, 0.2, 3.2, 0.4, 14, saltR), (-0.4, 0.3, 2.8, 0.36, 18, salt),
            (0.1, -0.5, 2.2, 0.3, 22, salt), (-0.35, -0.3, 1.6, 0.26, 28, saltR))
    for (x, y, h, r, tilt, m) in spec:
        az = math.degrees(math.atan2(y, x)) if (x or y) else rnd.uniform(0, 360)
        _prism_shard(b, (x, y, 0.3), h, r, m, tilt, az, n=6)
    for i in range(4):
        a = rnd.uniform(0, 2 * math.pi); rr = rnd.uniform(1.2, 1.6)
        b.ico((math.cos(a) * rr, math.sin(a) * rr, 0.05), (0.25, 0.2, 0.08), crust, jit=0.3, seed=20 + i, zmin=0.0)
    return env_single(name, coll, b)


def pilar_sal(coll, name='PilarSal'):
    sand = mat('ThroneSandstone', '#8a5a44', rough=0.95)
    sandL = mat('ThroneSandstoneLight', '#a87458', rough=0.95)
    salt = mat('ThroneSalt', '#f0dcd4', rough=0.6)
    crust = mat('ThroneSaltCrust', '#c8805e', rough=1.0)
    b = B()
    rnd = random.Random(31)
    b.box((0, 0, 0.18), (1.7, 1.7, 0.36), sand, top=(0.92, 0.92))
    z = 0.36
    for k in range(4):   # tambores gastos, um pouco tortos, com bordas comidas pelo vento
        h = 1.12
        r0, r1 = 0.74 - k * 0.025, 0.7 - k * 0.025
        ox, oy = rnd.uniform(-0.04, 0.04), rnd.uniform(-0.04, 0.04)
        b.lathe((ox, oy, z), [(r0 * 0.94, 0.0), (r0, 0.1), (r1, h - 0.1), (r1 * 0.93, h)], 10, sandL if k % 2 else sand)
        z += h
    b.lathe((0, 0, z), [(0.62, 0.0), (0.82, 0.24)], 10, salt)
    b.box((0, 0, z + 0.38), (1.6, 1.6, 0.28), salt, top=(0.96, 0.96))
    # crosta de sal escorrendo do capitel por um lado
    for i in range(4):
        a = -0.6 + i * 0.4
        x, y = math.cos(a) * 0.7, math.sin(a) * 0.7
        b.seg((x, y, z + 0.05), (x * 1.02, y * 1.02, z - 0.5 - (i % 2) * 0.4), 0.14, crust, w2=0.04, d=0.05, up=(x, y, 0))
    return env_single(name, coll, b)


def build_cristais():
    """Monta as três peças na coleção Environment, longe do resto, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((agulha_gelo, coluna_sal, pilar_sal)):
            r = fn(c)
            r.location = (420 + i * 6, 0, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
