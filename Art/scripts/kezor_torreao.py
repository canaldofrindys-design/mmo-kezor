# Kezor — Direção 2.0: torreão de canto das muralhas da Fortaleza de Cinzarrubra (WorldBuilder.Fortress.cs), no lugar do
# cilindro com cone. Raio 1,7 m (WallHalfThickness + 0,2), corpo de 8 m em fiadas de pedra cinza-avermelhada com
# embasamento em talude, seteiras, cordão de pedra, balcão de mata-cães com ameias, telhado cônico de ferro escurecido com
# a flâmula e brasa nas seteiras de cima. Frente -Y (Unity +Z), origem no chão.
# Requer o namespace do kezor_monsters2.py (B, mat, blob, env_single, midpoly, _ember_crack).
#
# Uso no Blender:
#   exec(open(D + 'kezor_torreao.py', encoding='utf-8').read(), G)
#   G['build_torreao']()
#   G['export_v2'](['TorreaoFortaleza'])   # Environment/
import math, random


def torreao_fortaleza(coll, name='TorreaoFortaleza'):
    wallA = mat('TurretWallA', '#5a4440', rough=0.95)
    wallB = mat('TurretWallB', '#4c3a36', rough=0.95)
    wallC = mat('TurretWallC', '#3a2c2a', rough=0.95)
    iron = mat('TurretIron', '#2c2a2a', rough=0.6, metal=0.5)
    ironL = mat('TurretIronLight', '#4a4646', rough=0.5, metal=0.6)
    ember = mat('TurretEmber', '#e8682a', emit=1.6)
    slit = mat('TurretSlit', '#141010', rough=1.0)
    crimson = mat('TurretBanner', '#6e2a26', rough=0.9)
    rnd = random.Random(73)
    b = B()
    R, H, N = 1.7, 8.0, 12
    # embasamento em talude
    b.cyl((0, 0, 0), R * 1.18, R * 1.02, 1.1, N, wallC)
    b.lathe((0, 0, 1.1), [(R * 1.04, 0.0), (R * 1.04, 0.12)], N, wallB, caps=False)
    # corpo em fiadas: anéis com blocos alternando tom e um pequeno recuo
    NB = 9
    z, row = 1.22, 0
    while z < H - 0.3:
        h = 0.8
        for k in range(NB):
            a0 = 2 * math.pi * (k + (0.5 if row % 2 else 0)) / NB
            a1 = a0 + 2 * math.pi / NB
            am = (a0 + a1) / 2
            m = wallA if rnd.random() < 0.55 else (wallB if rnd.random() < 0.8 else wallC)
            r = R + rnd.uniform(-0.015, 0.015)
            p0 = (math.cos(a0) * r, math.sin(a0) * r)
            p1 = (math.cos(a1) * r, math.sin(a1) * r)
            # bloco: placa curva aproximada por um segmento com profundidade
            b.seg((p0[0] * 0.985, p0[1] * 0.985, z + h / 2), (p1[0] * 0.985, p1[1] * 0.985, z + h / 2), 0.3, m, d=h - 0.04,
                  up=(0, 0, 1))
        z += h
        row += 1
    b.cyl((0, 0, 1.2), R * 0.95, R * 0.95, H - 1.3, N, wallC)                 # miolo (juntas)
    # cordão de pedra a meia altura
    b.lathe((0, 0, 4.4), [(R + 0.02, 0.0), (R + 0.12, 0.08), (R + 0.12, 0.16), (R + 0.02, 0.22)], N, wallB, caps=False)
    # seteiras em duas alturas; as de cima com brasa por dentro
    for (zz, glow) in ((2.6, False), (5.6, True)):
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2 + (0.3 if zz > 4 else 0.0)
            c, s = math.cos(a), math.sin(a)
            b.tf(loc=(c * (R + 0.07), s * (R + 0.07), zz), rot=(0, 0, math.degrees(a) + 90))
            b.box((0, 0, 0), (0.12, 0.06, 0.9), ember if glow else slit)
            b.box((0, 0, 0.0), (0.36, 0.04, 0.12), ember if glow else slit)
            b.box((0, -0.03, 0.5), (0.3, 0.06, 0.08), wallB)
            b.box((0, -0.03, -0.5), (0.3, 0.06, 0.08), wallB)
            b.reset()
    # balcão de mata-cães: mísulas, parapeito saliente com ameias
    for k in range(N):
        a = 2 * math.pi * (k + 0.5) / N
        c, s = math.cos(a), math.sin(a)
        b.seg((c * (R - 0.05), s * (R - 0.05), H - 0.6), (c * (R + 0.32), s * (R + 0.32), H - 0.1), 0.24, wallB, w2=0.24, d=0.26, d2=0.1,
              up=(-s, c, 0))
    b.cyl((0, 0, H - 0.1), R + 0.38, R + 0.38, 0.18, N, wallB)
    b.lathe((0, 0, H + 0.08), [(R + 0.38, 0.0), (R + 0.38, 0.6), (R + 0.16, 0.6), (R + 0.16, 0.0)], N, wallA, caps=False)
    for k in range(N):
        if k % 2:
            continue
        a = 2 * math.pi * k / N
        c, s = math.cos(a), math.sin(a)
        b.tf(loc=(c * (R + 0.27), s * (R + 0.27), H + 0.95), rot=(0, 0, math.degrees(a) + 90))
        b.box((0, 0, 0), (0.62, 0.24, 0.7), wallA if k % 4 else wallB, top=(0.94, 0.94))
        b.reset()
    # telhado cônico de ferro escurecido com nervuras, anel e flâmula
    b.cone((0, 0, H + 0.5), R * 1.15, 2.2 + 0.5, N, iron)
    for k in range(6):
        a = 2 * math.pi * k / 6
        c, s = math.cos(a), math.sin(a)
        b.seg((c * R * 1.13, s * R * 1.13, H + 0.52), (c * 0.06, s * 0.06, H + 3.15), 0.06, ironL, d=0.04, up=(c, s, 0.6))
    b.lathe((0, 0, H + 0.48), [(R * 1.17, 0.0), (R * 1.17, 0.08)], N, ironL, caps=False)
    b.cyl((0, 0, H + 3.1), 0.03, 0.03, 1.2, 6, iron)
    blob(b, (0, 0, H + 4.32), 0.06, ironL, n=8, rings=4)
    b.prism([(0.03, H + 4.2), (0.9, H + 4.0), (0.6, H + 3.85), (0.9, H + 3.7), (0.03, H + 3.6)], -0.01, 0.01, crimson)
    # fuligem e brasa nas juntas do embasamento
    for k in range(3):
        a = rnd.uniform(0, 2 * math.pi)
        _ember_crack(b, (math.cos(a) * R * 1.12, math.sin(a) * R * 1.12, 0.1), (math.cos(a) * R * 1.05, math.sin(a) * R * 1.05, 0.95),
                     ember, w=0.03, seed=k, n=3)
    return env_single(name, coll, b)


def build_torreao():
    """Monta o torreão na coleção Environment e devolve o nome."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        r = torreao_fortaleza(c)
        r.location = (500, 36, 0)
        midpoly(r, level=0, sharp_deg=35)
        return r.name
    finally:
        ROUND = old
