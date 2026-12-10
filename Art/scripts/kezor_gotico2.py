# Kezor — Direção 2.0: camada gótica dos mapas, parte 2 (WorldBuilder.GothicKit.cs) no Blender.
#   Lapide1..Lapide5  — lápides dos cemitérios: arredondada com cruz entalhada, ogival com inscrição, cruz de anel, quebrada
#                       com o pedaço caído e obelisco pequeno; laje de base e monte de terra na frente (com ou sem musgo).
#   ObeliscoRunico    — obelisco de três troncos afinando, runas de brasa nas quatro faces e o rubi.
#   Forca             — forca de madeira com a gaiola de ferro pendurada e a ossada dentro.
#   Candelabro        — candelabro alto de ferro com três pés, três velas acesas e o anel de bronze.
#   EstandarteRasgado — poste de ferro, travessa e pano carmim rasgado com o emblema da brasa (4,2 m; o cliente encurta).
#   BraseiroGotico    — tripé de ferro, bacia com espinhos na borda e carvão em brasa.
# Medidas iguais às do kit procedural (o cliente mantém luzes e fagulhas). Frente -Y (Unity +Z), origem no chão.
# Requer o namespace do kezor_gotico.py (arch_pts, _got_mats, _candles) e do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_gotico2.py', encoding='utf-8').read(), G)
#   G['build_gotico2']()
#   G['export_v2'](GOTICO2)   # Environment/
import math, random

GOTICO2 = ['Lapide1', 'Lapide2', 'Lapide3', 'Lapide4', 'Lapide5', 'ObeliscoRunico', 'Forca', 'Candelabro',
           'EstandarteRasgado', 'BraseiroGotico']


def _g2_mats():
    M = _got_mats()
    M.update(
        dirt=mat('GothDirt', '#3e3428', rough=1.0),
        wood=mat('GothWood', '#4a3626', rough=0.95),
        woodD=mat('GothWoodDark', '#33261c', rough=0.95),
        bone=mat('GothBone', '#c8bca0', rough=0.8),
        cloth=mat('GothBannerCape', '#5a1c1c', rough=0.9),     # 'Cape': dobras do passe de forma
        clothD=mat('GothBannerDark', '#3e1414', rough=0.9),
    )
    return M


def _mound(b, M, seed, moss):
    b.box((0, 0, 0.07), (0.95, 0.42, 0.18), M['stoneD'], top=(0.96, 0.92))
    b.ico((0, -0.85, 0.02), (0.42, 0.78, 0.13), M['dirt'], jit=0.25, seed=seed, m2=M['moss'] if moss else None, share=0.35)


def _lapide(coll, name, kind):
    M = _g2_mats()
    rnd = random.Random(100 + kind)
    b = B()
    _mound(b, M, 200 + kind, kind % 2 == 0)
    c, cd = (M['stoneL'] if kind in (0, 2) else M['stone']), M['stoneD']
    if kind == 0:     # arredondada com cruz entalhada
        b.box((0, 0, 0.6), (0.7, 0.16, 0.9), c, top=(0.97, 0.95))
        b.tf(loc=(0, 0.08, 1.05), rot=(90, 0, 0))
        b.lathe((0, 0, 0), [(0.35, 0.0), (0.35, 0.16)], 12, c)
        b.reset()
        b.box((0, -0.085, 0.95), (0.06, 0.02, 0.34), cd)
        b.box((0, -0.085, 1.0), (0.22, 0.02, 0.06), cd)
        b.box((0, -0.085, 0.42), (0.4, 0.02, 0.03), cd)
    elif kind == 1:   # ogival com inscrição em três linhas
        b.prism(arch_pts(0.66, 0.85, 1.22, 5), -0.075, 0.075, c)
        for i, w in enumerate((0.4, 0.32, 0.36)):
            b.box((0, -0.082, 0.75 - i * 0.1), (w, 0.02, 0.03), cd)
        b.prism(arch_pts(0.5, 0.86, 1.1, 4), -0.085, -0.075, cd)
        b.prism(arch_pts(0.42, 0.88, 1.06, 4), -0.09, -0.08, c)
    elif kind == 2:   # cruz com anel
        b.box((0, 0, 0.8), (0.17, 0.15, 1.45), c, top=(0.92, 0.92))
        b.box((0, 0, 1.12), (0.72, 0.15, 0.16), c)
        b.tf(loc=(0, 0.075, 1.12), rot=(90, 0, 0))
        for k in range(12):
            a0, a1 = 2 * math.pi * k / 12, 2 * math.pi * (k + 1) / 12
            b.seg((math.cos(a0) * 0.24, math.sin(a0) * 0.24, 0.075), (math.cos(a1) * 0.24, math.sin(a1) * 0.24, 0.075), 0.08, c, d=0.13)
        b.reset()
        blob(b, (0, -0.08, 1.12), 0.05, cd, n=8, rings=4, sq=(1, 0.4, 1))
        for z in (0.5, 0.7):   # entrelaçado entalhado
            b.box((0, -0.078, z), (0.1, 0.01, 0.025), cd)
    elif kind == 3:   # quebrada, com o pedaço caído na frente
        pts = [(-0.36, 0.08), (0.36, 0.08), (0.36, 0.55), (0.24, 0.68), (0.12, 0.6), (0.02, 0.74), (-0.1, 0.62), (-0.36, 0.7)]
        b.prism(pts, -0.085, 0.085, c)
        b.box((0, -0.092, 0.4), (0.3, 0.02, 0.03), cd)
        b.tf(loc=(0.35, -0.75, 0.07), rot=(0, 84, 24))
        b.prism([(-0.22, -0.14), (0.24, -0.14), (0.2, 0.12), (0.04, 0.2), (-0.18, 0.1)], -0.085, 0.085, c)
        b.reset()
        for i in range(3):
            b.ico((rnd.uniform(-0.5, 0.5), rnd.uniform(-1.0, -0.4), 0.04), (0.05, 0.04, 0.03), c, jit=0.3, seed=300 + i)
    else:             # obelisco pequeno
        b.box((0, 0, 0.22), (0.42, 0.42, 0.14), c)
        b.cyl((0, 0, 0.29), 0.2, 0.12, 1.16, 4, c, rot0=math.pi / 4)
        b.cone((0, 0, 1.45), 0.13, 0.3, 4, M['stoneL'], rot0=math.pi / 4)
        b.box((0, -0.12, 0.7), (0.12, 0.02, 0.18), M['bronze'])
    return env_single(name, coll, b)


def lapide1(coll): return _lapide(coll, 'Lapide1', 0)
def lapide2(coll): return _lapide(coll, 'Lapide2', 1)
def lapide3(coll): return _lapide(coll, 'Lapide3', 2)
def lapide4(coll): return _lapide(coll, 'Lapide4', 3)
def lapide5(coll): return _lapide(coll, 'Lapide5', 4)


# ================================================================ obelisco rúnico
def obelisco_runico(coll, name='ObeliscoRunico'):
    M = _g2_mats()
    rnd = random.Random(55)
    b = B()
    b.box((0, 0, 0.15), (2.1, 2.1, 0.3), M['stoneD'], top=(0.97, 0.97))
    b.box((0, 0, 0.4), (1.55, 1.55, 0.22), M['stone'], top=(0.96, 0.96))
    q = math.pi / 4
    b.cyl((0, 0, 0.5), 0.62, 0.55, 1.45, 4, M['stone'], rot0=q)
    b.box((0, 0, 2.0), (0.9, 0.9, 0.12), M['stoneD'])
    b.cyl((0, 0, 2.06), 0.52, 0.4, 1.6, 4, M['stoneM'], rot0=q)
    b.box((0, 0, 3.66), (0.62, 0.62, 0.08), M['stoneD'])
    b.cyl((0, 0, 3.7), 0.4, 0.28, 0.91, 4, M['stoneL'], rot0=q)
    b.cone((0, 0, 4.61), 0.28, 0.6, 4, M['stoneL'], rot0=q)
    # runas de brasa: traço vertical e travessas, em quatro grupos por face
    for f in range(4):
        b.tf(rot=(0, 0, f * 90))
        for g in range(4):
            z = 0.85 + g * 0.75
            r = 0.58 if z < 2.0 else (0.47 - (z - 2.0) * 0.07 if z < 3.6 else 0.34)
            d = -(r * 0.707 + 0.012)
            b.box((0, d, z), (0.045, 0.02, 0.34), M['ember'])
            b.box((rnd.uniform(-0.08, 0.08), d, z + rnd.uniform(-0.1, 0.1)), (0.16, 0.02, 0.04), M['ember'])
            if rnd.random() < 0.6:
                b.seg((0.0, d, z + 0.17), (0.08, d, z + 0.06), 0.035, M['ember'], d=0.02, up=(0, 1, 0))
        b.reset()
    b.gem((0, -0.37, 2.9), 0.09, 0.14, M['ruby'])
    # rachas e musgo na base
    _ember_crack(b, (0.55, -0.6, 0.55), (0.4, -0.55, 1.6), M['ember'], w=0.02, seed=3, n=4)
    for i in range(4):
        a = rnd.uniform(0, 2 * math.pi)
        b.ico((math.cos(a) * 0.9, math.sin(a) * 0.9, 0.32), (0.2, 0.18, 0.05), M['moss'], jit=0.3, seed=60 + i)
    return env_single(name, coll, b)


# ================================================================ forca
def forca(coll, name='Forca'):
    M = _g2_mats()
    b = B()
    b.ico((0, 0, 0.05), (0.6, 0.6, 0.2), M['stoneD'], jit=0.3, seed=9, zmin=0.0)
    b.box((0, 0, 2.0), (0.24, 0.24, 4.0), M['wood'], top=(0.9, 0.9))
    for z in (0.6, 1.8, 3.0):   # rachas da madeira
        b.box((0.122, 0, z), (0.01, 0.04, 0.5), M['woodD'])
    b.box((0, -0.75, 3.8), (0.2, 1.75, 0.2), M['wood'])
    b.seg((0, -0.04, 3.0), (0, -0.7, 3.72), 0.14, M['wood'], d=0.14)               # mão-francesa
    for (y, z) in ((-0.06, 3.0), (-0.68, 3.72)):
        blob(b, (0.11, y, z), 0.03, M['iron'], n=6, rings=3)
    # corrente e gaiola
    for i in range(5):
        z = 3.7 - i * 0.12
        b.tf(loc=(0, -1.45, z), rot=(0, 0, 90 * (i % 2)))
        b.lathe((0, 0, 0), [(0.035, -0.05), (0.035, 0.05)], 6, M['iron'], caps=False)
        b.reset()
    cy, cz = 2.4, -1.45
    b.cone((0, cz, cy + 0.6), 0.4, 0.3, 8, M['iron'])
    for z in (cy + 0.6, cy, cy - 0.66):
        b.lathe((0, cz, z), [(0.4, -0.03), (0.4, 0.03)], 8, M['iron'], caps=False)
    b.cyl((0, cz, cy - 0.69), 0.4, 0.4, 0.03, 8, M['iron'])
    for i in range(8):
        a = i / 8 * 2 * math.pi
        b.seg((math.cos(a) * 0.38, cz + math.sin(a) * 0.38, cy - 0.66), (math.cos(a) * 0.38, cz + math.sin(a) * 0.38, cy + 0.62),
              0.035, M['iron'], d=0.035)
    # ossada sentada e encolhida dentro
    blob(b, (0.05, cz, cy + 0.25), 0.12, M['bone'], n=10, rings=6, sq=(0.9, 1.0, 1.05))
    blob(b, (0.05, cz - 0.1, cy + 0.22), 0.03, M['coal'], n=6, rings=3)
    blob(b, (0.0, cz - 0.1, cy + 0.22), 0.03, M['coal'], n=6, rings=3)
    b.seg((0.05, cz, cy + 0.12), (0.05, cz + 0.04, cy - 0.35), 0.04, M['bone'], d=0.04)   # coluna
    for i in range(4):
        b.lathe((0.05, cz, cy - 0.02 - i * 0.1), [(0.13 - i * 0.015, 0.0), (0.12 - i * 0.015, 0.025)], 8, M['bone'], caps=False)
    for s in (-1, 1):
        b.seg((0.05 + s * 0.12, cz, cy + 0.05), (0.05 + s * 0.2, cz - 0.15, cy - 0.3), 0.03, M['bone'], d=0.03)
        b.seg((0.05 + s * 0.08, cz + 0.02, cy - 0.38), (0.05 + s * 0.15, cz - 0.25, cy - 0.5), 0.035, M['bone'], d=0.035)
        b.seg((0.05 + s * 0.15, cz - 0.25, cy - 0.5), (0.05 + s * 0.1, cz - 0.05, cy - 0.64), 0.03, M['bone'], d=0.03)
    return env_single(name, coll, b)


# ================================================================ candelabro
def candelabro(coll, name='Candelabro'):
    M = _g2_mats()
    rnd = random.Random(23)
    b = B()
    for i in range(3):   # três pés em garra
        a = math.radians(90 + i * 120)
        b.seg((0, 0, 0.14), (math.cos(a) * 0.42, math.sin(a) * 0.42, 0.04), 0.05, M['iron'], d=0.05)
        b.cone((math.cos(a) * 0.44, math.sin(a) * 0.44, 0.0), 0.05, 0.1, 4, M['iron'])
    b.lathe((0, 0, 0.05), [(0.08, 0.0), (0.05, 0.12), (0.045, 0.7), (0.09, 0.75), (0.09, 0.83), (0.045, 0.88), (0.04, 1.6),
                           (0.06, 1.65), (0.0, 1.7)], 8, M['iron'])
    b.cyl((0, 0, 0.8), 0.1, 0.1, 0.06, 8, M['bronze'])
    # travessa com volutas e os três copos
    b.seg((-0.45, 0, 1.62), (0.45, 0, 1.62), 0.05, M['iron'], d=0.05)
    for s in (-1, 1):
        pts = []
        for i in range(8):
            t = i / 7
            a = math.pi + s * t * math.pi * 1.4
            pts.append((s * 0.22 + math.cos(a) * 0.12 * (1 - 0.4 * t) * s, 0, 1.5 + math.sin(a) * 0.1 * (1 - 0.4 * t)))
        for p0, p1 in zip(pts[:-1], pts[1:]):
            b.seg(p0, p1, 0.025, M['iron'], d=0.025)
    b.seg((0, 0, 1.62), (0, 0, 1.75), 0.04, M['iron'], d=0.04)
    for (x, z) in ((-0.42, 1.62), (0.0, 1.75), (0.42, 1.62)):
        b.cyl((x, 0, z), 0.07, 0.1, 0.06, 8, M['bronze'])
        h = rnd.uniform(0.18, 0.32)
        b.cyl((x, 0, z + 0.06), 0.04, 0.037, h, 6, M['wax'])
        for k in range(2):   # cera escorrida
            a = rnd.uniform(0, 2 * math.pi)
            b.seg((x + math.cos(a) * 0.04, math.sin(a) * 0.04, z + 0.06 + h), (x + math.cos(a) * 0.042, math.sin(a) * 0.042, z + 0.06 + h * 0.4),
                  0.015, M['wax'], w2=0.008, d=0.01)
        b.gem((x, 0, z + 0.06 + h + 0.07), 0.025, 0.07, M['flame'])
    return env_single(name, coll, b)


# ================================================================ estandarte rasgado
def estandarte_rasgado(coll, name='EstandarteRasgado'):
    M = _g2_mats()
    rnd = random.Random(41)
    H = 4.2
    b = B()
    b.box((0, 0, 0.12), (0.5, 0.5, 0.24), M['stoneD'], top=(0.9, 0.9))
    b.cyl((0, 0, 0.2), 0.06, 0.05, H, 6, M['iron'])
    b.gem((0, 0, H + 0.38), 0.09, 0.22, M['bronze'])
    top = H - 0.25
    b.seg((-0.74, -0.08, top), (0.74, -0.08, top), 0.07, M['iron'], d=0.07)
    for x in (-0.74, 0.74):
        b.gem((x, -0.08, top), 0.05, 0.09, M['bronze'])
    # pano em seis tiras com a barra rasgada em alturas diferentes (a do meio mais longa), ondulando de leve
    w, cols = 1.25, 6
    bottoms = [top - rnd.uniform(1.6, 2.5) - (0.35 if i in (2, 3) else 0.0) for i in range(cols + 1)]
    for i in range(cols):
        x0, x1 = -w / 2 + w * i / cols, -w / 2 + w * (i + 1) / cols
        y0 = -0.13 - math.sin(i * 1.3) * 0.04
        y1 = -0.13 - math.sin((i + 1) * 1.3) * 0.04
        b.poly([(x0, y0, top), (x1, y1, top), (x1, y1 - 0.05, bottoms[i + 1]), (x0, y0 - 0.05, bottoms[i])],
               [(0, 1, 2, 3)], M['cloth'])
        b.poly([(x0, y0 + 0.012, top), (x1, y1 + 0.012, top), (x1, y1 - 0.038, bottoms[i + 1]), (x0, y0 - 0.038, bottoms[i])],
               [(3, 2, 1, 0)], M['clothD'])
        # fiapos na ponta
        for k in range(2):
            xx = x0 + (x1 - x0) * (0.3 + 0.4 * k)
            zz = bottoms[i] + (bottoms[i + 1] - bottoms[i]) * (0.3 + 0.4 * k)
            b.seg((xx, y0 - 0.05, zz), (xx + rnd.uniform(-0.03, 0.03), y0 - 0.06, zz - rnd.uniform(0.08, 0.18)), 0.02, M['clothD'], d=0.008)
    b.box((0, -0.14, top - 0.09), (w, 0.02, 0.07), M['bronze'])
    # emblema da brasa: anel aceso e rubi
    b.tf(loc=(0, -0.17, top - 0.75), rot=(90, 0, 0))
    for k in range(12):
        a0, a1 = 2 * math.pi * k / 12, 2 * math.pi * (k + 1) / 12
        b.seg((math.cos(a0) * 0.235, math.sin(a0) * 0.235, 0), (math.cos(a1) * 0.235, math.sin(a1) * 0.235, 0), 0.07, M['ember'], d=0.02)
    b.reset()
    b.gem((0, -0.18, top - 0.75), 0.08, 0.13, M['ruby'])
    return env_single(name, coll, b)


# ================================================================ braseiro gótico
def braseiro_gotico(coll, name='BraseiroGotico'):
    M = _g2_mats()
    b = B()
    for i in range(3):
        a = math.radians(90 + i * 120)
        ca, sa = math.cos(a), math.sin(a)
        b.box((ca * 0.42, sa * 0.42, 0.03), (0.1, 0.1, 0.06), M['iron'])
        b.seg((ca * 0.4, sa * 0.4, 0.04), (ca * 0.16, sa * 0.16, 1.0), 0.07, M['iron'], d=0.07)
        b.cone((ca * 0.4, sa * 0.4, 0.06), 0.06, 0.12, 4, M['iron'])
    b.lathe((0, 0, 0.98), [(0.22, 0.0), (0.45, 0.14), (0.58, 0.3), (0.6, 0.36)], 10, M['iron'])
    b.lathe((0, 0, 1.3), [(0.62, 0.0), (0.62, 0.06)], 10, M['ironL'], caps=False)
    for i in range(8):
        a = (i + 0.5) / 8 * 2 * math.pi
        b.cone((math.cos(a) * 0.6, math.sin(a) * 0.6, 1.34), 0.045, 0.3, 4, M['iron'])
    b.ico((0, 0, 1.32), (0.46, 0.46, 0.14), M['ember'], jit=0.3, seed=7, m2=M['coal'], share=0.4)
    b.gem((0, 0, 1.5), 0.18, 0.28, M['flame'])
    for i in range(5):
        a = i / 5 * 2 * math.pi
        b.gem((math.cos(a) * 0.22, math.sin(a) * 0.22, 1.44), 0.08, 0.18, M['ember'])
    return env_single(name, coll, b)


def build_gotico2():
    """Monta as dez peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        fns = (lapide1, lapide2, lapide3, lapide4, lapide5, obelisco_runico, forca, candelabro, estandarte_rasgado, braseiro_gotico)
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 4, 12, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
