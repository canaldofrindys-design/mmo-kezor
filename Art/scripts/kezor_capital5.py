# Kezor — Capital de Brasalume v5 (mundo aberto): as três construções grandes da cidade nova (arte original do Kezor).
#   Castelo5 — torreão do Castelo de Brasalume, no fundo do pátio murado da avenida norte.
#   Templo5  — Templo do Lume, no noroeste, de frente para a avenida norte.
#   Ponte5   — ponte de pedra em três arcos sobre o Rio Cinzento (as três pontes do Vale usam o mesmo modelo).
#
# Usa o kit da cidade v4 (kezor_city4.py: Kit, stone_face, gothic_window, cone_roof, merlons, gable_roof, banner, brazier,
# finish, export_fbx) e as mesmas convenções: Blender Z para cima, frente = -Y (Unity +Z), origem no chão, cor no vértice
# 'Col' com oclusão assada, 2ª UV 'MatId'. Fachadas com blocos grandes (cantaria de 1,6 a 2,8 m) para caber no orçamento.
#
# As plantas batem com MapDefinition.HouseFootprint ("Castelo5", "Templo5") e com a ponte do MapDefinition (tabuleiro de
# 24 × 6,8 m com o topo em 0,4 m; BridgeHalfLength 12, BridgeHalfWidth 3,4). Mudou a planta aqui = mude lá também.
#
# Uso no Blender (com o kezor_city4.py e o kezor_palette.py na mesma pasta):
#   ns = {'__name__': 'kezor_city4', '__file__': D + 'kezor_city4.py'}
#   exec(open(D + 'kezor_city4.py', encoding='utf-8').read(), ns)
#   exec(open(D + 'kezor_capital5.py', encoding='utf-8').read(), ns)
#   ns['build_capital5'](out=r'C:\MuProtoUnity\Assets\Resources\Models')
# Ou sozinho: blender -b -P kezor_capital5.py -- --out <pasta Models>
import math, os, sys

if 'Kit' not in globals():   # rodando sozinho: carrega o kit da cidade v4
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from kezor_city4 import *   # noqa: F401,F403


def _big_face(k, x0, x1, z0, z1, openings=(), m='stone', alt='stone2'):
    """Parede de cantaria de blocos grandes (prédios monumentais)."""
    stone_face(k, x0, x1, z0, z1, m=m, alt=alt, openings=openings, ch=(0.85, 1.15), bw=(1.6, 2.8), depth=0.45, bev=0.05)


def _facetado(k):
    """Caixas sem chanfro (cenário facetado, guia de arte): corta ~70% dos triângulos de cunhais, ameias e aduelas."""
    raw = k.box
    def box(c, size, m, bev=0.02, **kw):
        return raw(c, size, m, bev=0.0, **kw)
    k.box = box
    return k


def _round_tower(k, cx, cy, r, z0, z1, roof_h, glow=True):
    """Torre redonda: fiadas, cordão, balcão com ameias, seteiras acesas e telhado cônico de lousa com agulha dourada."""
    stone_course_ring(k, cx, cy, r, z0, z1, m='stone', alt='stone2', n=10 if r > 2.5 else 7, ch=(1.0, 1.3), thick=0.16)
    k.lathe((cx, cy, z1 - 0.1), [(r + 0.02, 0), (r + 0.45, 0.35), (r + 0.45, 0.55)], 'stone_lt', n=20)
    for i in range(10):
        a = i * 36
        k.push((cx, cy, 0), rz=a)
        k.box((r + 0.25, 0, z1 + 0.95), (0.42, 0.9, 0.85), 'stone', bev=0.04, var=k.tone(0.06))
        k.pop()
    if glow:
        for i in range(4):
            k.push((cx, cy, 0), rz=45 + i * 90)
            for zz in (z0 + (z1 - z0) * 0.4, z0 + (z1 - z0) * 0.75):
                k.box((r + 0.04, 0, zz), (0.1, 0.22, 1.0), 'glass_dim', bev=0)
            k.pop()
    cone_roof(k, cx, cy, z1 + 0.45, r + 0.6, roof_h, rows=8, n=16)
    k.cyl((cx, cy, z1 + 0.45 + roof_h - 0.2), 0.06, 1.8, 'gold', n=6)
    k.box((cx, cy, z1 + 0.45 + roof_h + 1.1), (0.08, 0.9, 0.5), 'cloth_r', bev=0)


def castelo5():
    """Torreão do Castelo de Brasalume: corpo de cantaria de 24 × 13 m e 14 m de altura com janelões ogivais acesos, portal
    fortificado na frente com escadaria, ameias no topo, a torre de menagem no meio subindo a 30 m com telhado de lousa, duas
    torres redondas atrás e duas mais finas na frente. Frente = -Y."""
    k = _facetado(Kit('Castelo5', 5101))
    W, D, H = 24.0, 13.0, 14.0
    k.box((0, 0, 0.4), (W + 2.0, D + 1.6, 0.8), 'stone_dk', bev=0.06)
    z0 = 0.8
    # corpo
    k.box((0, 0, z0 + H / 2), (W - 0.6, D - 0.6, H), 'mortar', bev=0)
    for side in range(4):
        L = _face(k, W, D, side)
        holes = []
        if side == 0:
            holes = [(x - 0.8, x + 0.8, z0 + 5.2, z0 + 10.0) for x in (-9.0, -6.0, 6.0, 9.0)]
        elif side == 2:
            holes = [(x - 0.7, x + 0.7, z0 + 6.0, z0 + 10.0) for x in (-4.0, 0.0, 4.0)]
        else:
            holes = [(y - 0.7, y + 0.7, z0 + 6.0, z0 + 10.0) for y in (-2.5, 2.5)]
        _big_face(k, -L / 2, L / 2, z0, z0 + H, openings=holes)
        for (a, b, c, d) in holes:
            gothic_window(k, (a + b) / 2, c + 0.2, b - a - 0.2, d - c - 0.5)
        # cordão de pedra e mísulas do adarve
        k.box((0, -0.25, z0 + 4.4), (L + 0.2, 0.3, 0.3), 'stone_lt', bev=0.03)
        n = int(L / 1.6)
        for i in range(n):
            x = -L / 2 + (i + 0.5) * L / n
            k.box((x, -0.3, z0 + H - 0.5), (0.4, 0.6, 0.7), 'stone_lt', bev=0.03, top=(1, 0.5), shift=(0, 0.15))
        k.box((0, -0.45, z0 + H + 0.1), (L + 0.8, 0.9, 0.4), 'stone_lt', bev=0.04)
        merlons(k, -L / 2, L / 2, z0 + H + 0.3, -0.55, m='stone', mw=1.1, mh=1.1, gap=0.8, depth=0.6)
        k.pop()
    quoins(k, W, D, z0, z0 + H)
    k.box((0, 0, z0 + H + 0.05), (W - 0.4, D - 0.4, 0.3), 'slab', bev=0)          # piso do adarve
    # portal fortificado na frente (avança 2,2 m) com o arco do portão, a porta de ferro e o brasão
    gy = -D / 2 - 1.1
    k.push((0, gy, 0))
    k.box((0, 0, z0 + 5.6), (8.0, 2.2, 11.2), 'mortar', bev=0)
    k.push((0, -1.1, 0))
    _big_face(k, -4.0, 4.0, z0, z0 + 11.2, openings=[(-1.8, 1.8, z0, z0 + 5.2)], m='stone_lt', alt='stone')
    for j, rr in enumerate((1.9, 2.2)):
        for i in range(9):
            a = math.pi * (i + 0.5) / 9
            k.push((math.cos(a) * rr, -0.12 - j * 0.14, z0 + 4.0 + math.sin(a) * rr * 0.8), ry=90 - math.degrees(a))
            k.box((0, 0, 0), (0.34, 0.36, rr * math.pi / 9 * 0.92), 'stone_lt', bev=0.03, var=k.tone(0.05))
            k.pop()
    k.box((0, 0.12, z0 + 2.4), (3.6, 0.12, 4.9), 'plank', bev=0.02)
    for zz in (0.8, 2.0, 3.2, 4.2):
        k.box((0, 0.02, z0 + zz), (3.5, 0.06, 0.14), 'iron', bev=0.01)
    for x in (-1.1, 0.0, 1.1):
        k.box((x, 0.02, z0 + 2.4), (0.12, 0.06, 4.8), 'iron', bev=0.01)
    # brasão: escudo carmim com a brasa dourada
    k.prism([(-1.0, z0 + 8.8), (1.0, z0 + 8.8), (1.0, z0 + 7.6), (0.0, z0 + 6.6), (-1.0, z0 + 7.6)], -0.18, -0.05, 'cloth_r')
    k.prism([(0, z0 + 8.4), (0.38, z0 + 7.75), (0, z0 + 7.1), (-0.38, z0 + 7.75)], -0.22, -0.18, 'gold')
    k.pop()
    merlons(k, -4.0, 4.0, z0 + 11.2, -1.1, m='stone', mw=0.9, mh=1.0, gap=0.6, depth=0.6)
    k.pop()
    # escadaria larga até o portal
    for i in range(4):
        k.box((0, -D / 2 - 2.2 - 0.35 - i * 0.55, 0.8 - (i + 1) * 0.2), (8.4 + i * 0.6, 0.8 + i * 0.0, 0.2 + 0.0), 'stone_lt', bev=0.03)
    for s in (-1, 1):
        brazier(k, s * 5.2, -D / 2 - 3.1, s=1.2)
        banner(k, s * 2.9, -D / 2 - 2.25, z0 + 9.8, w=1.3, h=4.2, cloth='cloth_r')
    # torre de menagem no meio do telhado
    tw, td, th = 9.0, 7.6, 10.0
    tz = z0 + H + 0.2
    k.push((0, 1.0, tz))
    k.box((0, 0, th / 2), (tw - 0.5, td - 0.5, th), 'mortar', bev=0)
    for side in range(4):
        L = _face(k, tw, td, side)
        holes = [(-0.7, 0.7, 4.0, 7.6)] if side in (0, 2) else [(-0.6, 0.6, 4.4, 7.4)]
        _big_face(k, -L / 2, L / 2, 0, th, openings=holes, m='stone', alt='stone2')
        gothic_window(k, 0, holes[0][2] + 0.2, holes[0][1] - holes[0][0] - 0.2, holes[0][3] - holes[0][2] - 0.5)
        k.box((0, -0.4, th + 0.1), (L + 0.7, 0.8, 0.35), 'stone_lt', bev=0.04)
        merlons(k, -L / 2, L / 2, th + 0.28, -0.5, m='stone', mw=0.9, mh=0.9, gap=0.65, depth=0.55)
        k.pop()
    quoins(k, tw, td, 0, th)
    # telhado em pirâmide de lousa com agulha e estandarte
    k.push((0, 0, th + 0.3))
    for i in range(10):
        f0, f1 = i / 10, (i + 1.3) / 10
        w0, w1 = (tw - 1.6) * (1 - f0), max((tw - 1.6) * (1 - min(f1, 1)), 0.05)
        d0, d1 = (td - 1.6) * (1 - f0), max((td - 1.6) * (1 - min(f1, 1)), 0.05)
        k.box((0, 0, 6.2 * f0 + 0.35), (w0, d0, 6.2 / 10 * 1.3), 'slate' if i % 2 else 'slate2', bev=0.02, top=(w1 / w0, d1 / d0), var=k.tone(0.06))
    k.cyl((0, 0, 6.3), 0.08, 2.6, 'gold', n=6)
    k.box((0.55, 0, 8.3), (1.1, 0.06, 0.7), 'cloth_r', bev=0)
    k.pop()
    k.pop()
    # torres: duas redondas grandes atrás (Unity z -5 → Blender y +5) e duas finas na frente
    for s in (-1, 1):
        _round_tower(k, s * 12.5, 5.0, 3.0, 0.8, 18.5, 6.0)
        _round_tower(k, s * 11.2, -5.0, 1.75, 0.8, 16.0, 4.2)
    k.meta_size = (W, D)
    return k


def templo5():
    """Templo do Lume: nave alta de 13 × 20 m com contrafortes e janelas ogivais acesas, telhado de lousa de duas águas,
    fachada com rosácea grande, pórtico de seis colunas com frontão e escadaria, e a torre do sino atrás com agulha de pedra
    (a construção mais alta da cidade depois do castelo). Frente = -Y."""
    k = _facetado(Kit('Templo5', 5201))
    W, D, H = 13.0, 20.0, 10.0
    cy = 1.5                                         # o corpo vai de y = -8,5 a 11,5 (frente em -Y)
    k.box((0, cy, 0.5), (W + 3.0, D + 2.0, 1.0), 'stone_dk', bev=0.06)
    z0 = 1.0
    k.push((0, cy, 0))
    k.box((0, 0, z0 + H / 2), (W - 0.6, D - 0.6, H), 'mortar', bev=0)
    for side in range(4):
        L = _face(k, W, D, side)
        holes = []
        if side in (1, 3):
            holes = [(y - 0.8, y + 0.8, z0 + 2.4, z0 + 8.2) for y in (-6.0, -2.0, 2.0, 6.0)]
        elif side == 0:
            holes = [(-1.6, 1.6, z0, z0 + 5.0)]
        elif side == 2:
            holes = [(-1.0, 1.0, z0 + 3.0, z0 + 8.0)]
        _big_face(k, -L / 2, L / 2, z0, z0 + H, openings=holes, m='stone_lt', alt='stone')
        if side in (1, 3):
            for (a, b, c, d) in holes:
                gothic_window(k, (a + b) / 2, c + 0.2, b - a - 0.2, d - c - 0.5)
            for y in (-8.0, -4.0, 0.0, 4.0, 8.0):
                buttress(k, y, z0, H + 0.4)
        if side == 2:
            gothic_window(k, 0, z0 + 3.2, 1.8, 4.6)
        if side == 0:
            # portal em degraus de arquivoltas e a porta de madeira
            k.box((0, 0.05, z0 + 2.4), (3.2, 0.1, 4.9), 'plank', bev=0.02)
            for j, rr in enumerate((1.75, 2.05, 2.35)):
                for i in range(11):
                    a = math.pi * (i + 0.5) / 11
                    k.push((math.cos(a) * rr, -0.1 - j * 0.14, z0 + 3.9 + math.sin(a) * rr * 0.8), ry=90 - math.degrees(a))
                    k.box((0, 0, 0), (0.28, 0.34, rr * math.pi / 11 * 0.9), 'stone_lt', bev=0.03, var=k.tone(0.05))
                    k.pop()
            # rosácea grande
            k.push((0, -0.06, z0 + 8.4))
            k.cyl((0, 0.08, 0), 1.9, 0.1, 'rose', n=24, rx=90)
            for i in range(24):
                k.push((0, 0, 0), ry=i * 15)
                k.box((2.05, -0.06, 0), (0.34, 0.36, 0.55), 'stone_lt', bev=0.02)
                k.pop()
            for i in range(8):
                k.push((0, 0, 0), ry=i * 22.5)
                k.box((0, -0.07, 0), (3.6, 0.1, 0.1), 'stone_lt', bev=0.01)
                k.pop()
            k.cyl((0, 0.0, 0), 0.38, 0.25, 'stone_lt', n=10, rx=90)
            k.pop()
        k.pop()
    quoins(k, W, D, z0, z0 + H)
    k.box((0, 0, z0 + H + 0.12), (W + 0.4, D + 0.4, 0.25), 'stone_lt', bev=0.03)
    k.push((0, 0, 0), rz=90)
    zr = gable_roof(k, D, W, z0 + H + 0.25, 6.2, over=0.6, gable_over=0.25, kind='slate', end_m='stone_lt', timber_gable=False)
    k.pop()
    k.cyl((0, -D / 2 - 0.1, zr), 0.07, 1.6, 'gold', n=6)
    k.box((0, -D / 2 - 0.1, zr + 1.15), (0.8, 0.07, 0.09), 'gold', bev=0)
    # torre do sino nos fundos, saindo do telhado, com agulha de pedra
    tw = 5.0
    k.push((0, D / 2 - 2.6, 0))
    k.box((0, 0, z0 + 9.5), (tw - 0.4, tw - 0.4, 19.0), 'mortar', bev=0)
    for side in range(4):
        L = _face(k, tw, tw, side)
        _big_face(k, -L / 2, L / 2, z0 + H + 0.2, z0 + 19.0, openings=[(-0.8, 0.8, z0 + 14.0, z0 + 18.0)], m='stone_lt', alt='stone')
        gothic_window(k, 0, z0 + 14.2, 1.4, 3.3, glow='glass_dim', sill=False)
        k.pop()
    k.box((0, 0, z0 + 19.2), (tw + 0.6, tw + 0.6, 0.4), 'stone_lt', bev=0.04)
    for (sx, sy) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        k.box((sx * (tw / 2 + 0.05), sy * (tw / 2 + 0.05), z0 + 20.2), (0.6, 0.6, 1.6), 'stone_lt', bev=0.04, top=(0.2, 0.2))
    k.lathe((0, 0, z0 + 15.0), [(0.0, 0.0), (0.7, 0.08), (0.6, 0.6), (0.4, 1.1), (0.0, 1.2)], 'bronze', n=12)
    for i in range(12):
        f0, f1 = i / 12, (i + 1.3) / 12
        w0, w1 = (tw - 0.4) * (1 - f0), max((tw - 0.4) * (1 - min(f1, 1)), 0.04)
        k.box((0, 0, z0 + 19.4 + 9.0 * f0 + 0.4), (w0, w0, 9.0 / 12 * 1.3), 'stone' if i % 2 else 'stone2', bev=0.02, top=(w1 / w0, w1 / w0), var=k.tone(0.05))
    k.lathe((0, 0, z0 + 28.6), [(0.22, 0), (0.12, 0.4), (0.0, 0.8)], 'fire', n=8)
    k.pop()
    k.pop()
    # pórtico: seis colunas, entablamento e frontão, à frente da fachada (y de -8,5 a -11,5)
    py = cy - D / 2 - 1.6
    for x in (-5.0, -3.0, -1.0, 1.0, 3.0, 5.0):
        k.box((x, py, z0 + 0.15), (0.8, 0.8, 0.3), 'stone_lt', bev=0.04)
        k.lathe((x, py, z0 + 0.3), [(0.34, 0), (0.31, 0.25), (0.29, 5.6), (0.38, 5.8), (0.38, 6.0)], 'stone_lt', n=12)
        k.box((x, py, z0 + 6.15), (0.86, 0.86, 0.25), 'stone_lt', bev=0.03)
    k.box((0, py + 0.6, z0 + 6.6), (11.6, 2.2, 0.6), 'stone_lt', bev=0.04)
    k.push((0, py - 0.45, 0))
    k.prism([(-5.9, z0 + 6.9), (5.9, z0 + 6.9), (0, z0 + 9.0)], -0.05, 2.2, 'stone_lt')
    k.prism([(-5.0, z0 + 7.1), (5.0, z0 + 7.1), (0, z0 + 8.6)], -0.1, -0.05, 'stone2')
    k.prism([(0, z0 + 8.4), (0.4, z0 + 7.8), (0, z0 + 7.3), (-0.4, z0 + 7.8)], -0.15, -0.1, 'ember')
    k.pop()
    # escadaria do pódio até o chão (y de -11,5 a -13,5)
    for i in range(5):
        k.box((0, py - 1.0 - i * 0.42, 1.0 - (i + 1) * 0.2 + 0.1), (12.4 + i * 0.4, 0.5, 0.2), 'stone_lt', bev=0.03)
    for s in (-1, 1):
        brazier(k, s * 5.6, py - 1.6, s=1.1)
    k.meta_size = (W, D)
    return k


def ponte5():
    """Ponte de pedra em três arcos: tabuleiro de 24 × 6,8 m com o topo a 0,4 m, parapeitos com capa, pilares com quebra-mar
    e quatro lampiões nas cabeceiras. O comprimento corre em X (o rio corre em Y). Origem no chão da margem."""
    k = Kit('Ponte5', 5301)
    L, Wd = 24.0, 6.8
    # tabuleiro (calçamento por cima, viga de pedra por baixo)
    k.box((0, 0, 0.1), (L, Wd + 0.6, 0.6), 'stone2', bev=0.04)
    n = 12
    for i in range(n):
        x = -L / 2 + (i + 0.5) * L / n
        k.box((x, 0, 0.42), (L / n - 0.06, Wd - 0.1, 0.06), 'cobble' if i % 2 else 'slab2', bev=0.02, var=k.tone(0.06))
    # vãos: arco central maior e dois menores; pilares com quebra-mar triangular nas duas pontas
    spans = [(-8.0, -5.3), (-3.7, 3.7), (5.3, 8.0)]
    for (a, b) in spans:
        cx, half = (a + b) / 2, (b - a) / 2
        rise = min(1.4, half * 0.5)
        for s in (-1, 1):
            nv = 9
            for i in range(nv):
                t0, t1 = i / nv, (i + 1) / nv
                ang0, ang1 = math.pi * t0, math.pi * t1
                x0, x1 = cx - math.cos(ang0) * half, cx - math.cos(ang1) * half
                z0, z1 = -0.2 - rise + math.sin(ang0) * rise, -0.2 - rise + math.sin(ang1) * rise
                k.seg((x0, s * (Wd / 2 + 0.2), z0), (x1, s * (Wd / 2 + 0.2), z1), 0.5, 0.4, 'stone_lt', bev=0.03)
        # tímpano: parede entre o arco e o tabuleiro
        for s in (-1, 1):
            k.box((cx - half * 0.75, s * (Wd / 2 + 0.05), -0.45), (half * 0.5, 0.3, 0.7), 'stone', bev=0.02)
            k.box((cx + half * 0.75, s * (Wd / 2 + 0.05), -0.45), (half * 0.5, 0.3, 0.7), 'stone', bev=0.02)
    for px in (-4.5, 4.5):
        k.box((px, 0, -1.6), (1.6, Wd + 0.6, 3.4), 'stone', bev=0.05)
        for s in (-1, 1):
            k.box((px, s * (Wd / 2 + 0.8), -1.7), (1.13, 1.13, 3.2), 'stone2', bev=0.04, rz=45, top=(1, 1))
            k.box((px, s * (Wd / 2 + 0.8), -0.05), (1.2, 1.2, 0.2), 'stone_lt', bev=0.03, rz=45)
    # cabeceiras: encontros que descem até o leito e se abrem em muros de ala
    for s in (-1, 1):
        k.box((s * (L / 2 - 1.8), 0, -1.5), (3.6, Wd + 0.8, 3.6), 'stone', bev=0.05)
        for t in (-1, 1):
            k.box((s * (L / 2 - 0.4), t * (Wd / 2 + 0.9), -0.6), (2.8, 0.6, 2.2), 'stone2', bev=0.04, rz=t * s * -18)
    # parapeitos: muretas com capa e mísulas por fora
    for t in (-1, 1):
        y = t * (Wd / 2 + 0.15)
        nb = 10
        for i in range(nb):
            x = -L / 2 + 0.5 + (i + 0.5) * (L - 1.0) / nb
            k.box((x, y, 0.85), ((L - 1.0) / nb - 0.05, 0.45, 0.9), 'stone' if i % 3 else 'stone2', bev=0.03, var=k.tone(0.06))
        k.box((0, y, 1.38), (L - 0.8, 0.6, 0.16), 'stone_lt', bev=0.03)
        for i in range(8):
            x = -9.0 + i * (18.0 / 7)
            k.box((x, y + t * 0.35, 0.25), (0.35, 0.3, 0.5), 'stone_lt', bev=0.02, top=(1, 0.4), shift=(0, -t * 0.08))
        for s in (-1, 1):   # pilaretes e lampiões nas cabeceiras
            k.box((s * (L / 2 - 0.8), y, 1.2), (0.8, 0.8, 1.7), 'stone_lt', bev=0.04)
            k.cyl((s * (L / 2 - 0.8), y, 2.05), 0.07, 0.5, 'iron', n=6)
            k.box((s * (L / 2 - 0.8), y, 2.6), (0.34, 0.34, 0.5), 'fire', bev=0.02)
            k.box((s * (L / 2 - 0.8), y, 2.9), (0.46, 0.46, 0.1), 'iron', bev=0.01, top=(0.3, 0.3))
    k.meta_size = (L, Wd)
    return k


CAPITAL5 = [castelo5, templo5, ponte5]


def build_capital5(out=None, only=None, ao=True, coll_name='Capital5'):
    """Monta (e exporta, com out) os modelos da capital v5. Retorna [(nome, triângulos, medidas)]."""
    coll = bpy.data.collections.get(coll_name)
    if coll is None:
        coll = bpy.data.collections.new(coll_name)
        bpy.context.scene.collection.children.link(coll)
    report = []
    x = 0.0
    for fn in CAPITAL5:
        if only and fn.__name__ not in only:
            continue
        old = bpy.data.objects.get(fn.__name__.capitalize())
        if old is not None:
            bpy.data.objects.remove(old, do_unlink=True)
        ob = build_object(fn, coll, ao=ao)
        if out:
            export_fbx(ob, os.path.join(out, 'Environment', ob.name + '.fbx'))
        ob.location = (x, 60.0, 0.0)
        x += ob.dimensions.x + 6
        report.append((ob.name, tri_count(ob), tuple(round(v, 2) for v in ob.dimensions)))
        print(f'[capital5] {report[-1]}', flush=True)
    return report


if __name__ == '__main__' and '--out' in sys.argv:
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    build_capital5(out=argv[argv.index('--out') + 1])
