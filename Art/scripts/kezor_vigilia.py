# Kezor — Direção 2.0: peças do Santuário da Vigília (mapa 11; design/gdd/event-vigil.md §3.1 e §3.6).
# Requer o mesmo namespace do kezor_monsters2.py (lib, humans, env, ..., midpoly, monsters2): usa B, mat, env_single,
# midpoly e _ember_crack. Origem no chão, centro da peça em (0, 0). Cores da paleta KezorPalette.SantuarioVigilia.
#
#   PiraVigilia  — a Pira do centro (raio de colisão 2,5 m; degraus até ~3,7 m): degraus de blocos de pedra queimada, bacia
#                  de ferro sobre seis pés de garra, cama de brasas, toras carbonizadas em fogueira cruzada e as línguas de
#                  fogo (emissivas). Substitui os cilindros e cones procedurais de WorldBuilder.Vigil.
#   ArcoVigilia  — arco dos portões das ondas (vão ao longo de X, 8,8 m): pilares de blocos com plinto e capitel, frisos de
#                  brasa nas juntas, viga com pedra-chave e um braseiro de ferro aceso em cima, correntes penduradas.
#
# Uso no Blender:
#   exec(open(D + 'kezor_vigilia.py', encoding='utf-8').read(), G)
#   G['build_vigilia']()                              # monta as duas peças e devolve os nomes
#   G['export_v2'](['PiraVigilia', 'ArcoVigilia'])    # FBX em Assets/Resources/Models/Environment/
import math, random


def _vig_mats():
    return dict(
        stone=mat('VigilStone', '#3a3230', rough=0.95),
        stone2=mat('VigilStoneLight', '#4a403b', rough=0.95),
        soot=mat('VigilSoot', '#24201e', rough=1.0),
        ash=mat('VigilAsh', '#5c5450', rough=1.0),
        iron=mat('VigilIron', '#2a2624', rough=0.6, metal=0.5),
        ironL=mat('VigilIronWorn', '#4a4440', rough=0.5, metal=0.55),
        char=mat('VigilCharcoal', '#1e1a18', rough=1.0),
        bone=mat('VigilBone', '#b8ae9c'),
        flame=mat('VigilFlame', '#ff7a24', emit=2.2),
        core=mat('VigilFlameCore', '#ffc07a', emit=3.0),
        ember=mat('VigilEmber', '#ff5a14', emit=1.6),
    )


def _block_ring(b, M, r, z, h, n, depth, seed, gap=0.04):
    """Anel de blocos de pedra (degrau): cada bloco um pouco mais alto ou mais baixo, alternando os dois tons, com
    lascas de fuligem em alguns."""
    rnd = random.Random(seed)
    ang = 2 * math.pi / n
    for i in range(n):
        a = i * ang + rnd.uniform(-0.02, 0.02)
        hh = h * rnd.uniform(0.9, 1.08)
        ca, sa = math.cos(a), math.sin(a)
        w = 2 * r * math.tan(ang / 2) - gap
        b.tf(loc=(ca * (r - depth / 2), sa * (r - depth / 2), z + hh / 2), rot=(0, 0, math.degrees(a) + 90))
        b.box((0, 0, 0), (w, depth, hh), M['stone2'] if (i + seed) % 3 == 0 else M['stone'], top=(0.96, 0.92))
        if rnd.random() < 0.35:   # mancha de fuligem na face de fora
            b.box((rnd.uniform(-w * 0.25, w * 0.25), depth / 2 + 0.004, hh * 0.1), (w * 0.4, 0.01, hh * 0.5), M['soot'])
        b.reset()


def _flame(b, M, c, r, h, seed, lean=(0.0, 0.0)):
    """Língua de fogo: perfil que incha e afina, com a ponta torcida para o lado (lean) e o núcleo claro por dentro."""
    rnd = random.Random(seed)
    lx, ly = lean
    rings = []
    prof = ((1.0, 0.0), (1.12, 0.18), (0.95, 0.4), (0.62, 0.62), (0.34, 0.82), (0.0, 1.0))
    for k, (rr, t) in enumerate(prof):
        jx = rnd.uniform(-0.08, 0.08) * r
        rings.append((c[0] + lx * t * t * h + jx, c[1] + ly * t * t * h, c[2] + t * h, rr * r, rr * r * 0.86, 2.0))
    loft(b, rings, M['flame'], n=7)
    core = [(x, y, z * 0.0 + c[2] + (z - c[2]) * 0.62, rx * 0.55, ry * 0.55, p) for (x, y, z, rx, ry, p) in rings]
    loft(b, core, M['core'], n=6)


def pira_vigilia(coll, name='PiraVigilia'):
    M = _vig_mats()
    b = B()
    # degraus: dois anéis de blocos e o piso de cima em lajes
    _block_ring(b, M, 3.7, 0.0, 0.36, 22, 0.75, seed=11)
    _block_ring(b, M, 3.05, 0.34, 0.36, 18, 0.7, seed=12)
    b.lathe((0, 0, 0.0), [(2.4, 0.0), (2.4, 0.7)], 16, M['stone'])                       # miolo sob a bacia
    b.lathe((0, 0, 0.0), [(2.45, 0.7), (0.0, 0.7)], 16, M['ash'], caps=False)             # piso de cinza
    # bacia de ferro: parede que abre para cima, lábio grosso, borda virada e a cama de brasas por dentro
    b.lathe((0, 0, 0.72), [(1.5, 0.0), (2.15, 0.25), (2.5, 0.62), (2.62, 0.92), (2.72, 1.0), (2.72, 1.08),
                           (2.5, 1.08), (2.38, 0.86)], 20, [M['iron'], M['iron'], M['iron'], M['ironL'], M['ironL'], M['ironL'], M['iron']],
            caps=False)
    b.lathe((0, 0, 0.72), [(2.38, 0.86), (1.6, 0.92), (0.0, 0.98)], 20, [M['ember'], M['core']], caps=False)
    rnd = random.Random(31)
    for i in range(26):   # torrões de carvão sobre as brasas
        a = rnd.uniform(0, 2 * math.pi); rr = rnd.uniform(0.3, 2.1)
        b.ico((math.cos(a) * rr, math.sin(a) * rr, 1.7), (0.16, 0.14, 0.08), M['char'], jit=0.3, seed=400 + i)
    # costelas de ferro por fora da bacia e seis pés de garra apoiados no degrau
    for i in range(12):
        a = i * math.pi / 6 + math.pi / 12
        ca, sa = math.cos(a), math.sin(a)
        b.seg((ca * 2.02, sa * 2.02, 0.92), (ca * 2.66, sa * 2.66, 1.66), 0.12, M['ironL'], w2=0.09, d=0.06, up=(0, 0, 1))
    for i in range(6):
        a = i * math.pi / 3
        ca, sa = math.cos(a), math.sin(a)
        b.seg((ca * 1.7, sa * 1.7, 0.95), (ca * 2.15, sa * 2.15, 0.72), 0.22, M['iron'], w2=0.18)
        b.seg((ca * 2.15, sa * 2.15, 0.72), (ca * 2.55, sa * 2.55, 0.7), 0.18, M['iron'], w2=0.06, d=0.1)   # garra
    # fogueira cruzada: quatro camadas de toras carbonizadas, cada uma girada, com rachaduras acesas
    for layer in range(4):
        z = 1.78 + layer * 0.24
        L = 3.7 - layer * 0.55
        rot = layer * 90 + (layer % 2) * 8
        for k in (-1, 1):
            off = (0.85 - layer * 0.14) * k
            ca, sa = math.cos(math.radians(rot)), math.sin(math.radians(rot))
            p0 = (ca * -L / 2 - sa * off, sa * -L / 2 + ca * off, z)
            p1 = (ca * L / 2 - sa * off, sa * L / 2 + ca * off, z + 0.05 * k)
            b.seg(p0, p1, 0.26, M['char'], d=0.24, up=(0, 0, 1))
            mid = tuple((p0[i] + p1[i]) / 2 for i in range(3))
            b.seg((mid[0] - ca * L * 0.3, mid[1] - sa * L * 0.3, z + 0.125), (mid[0] + ca * L * 0.2, mid[1] + sa * L * 0.2, z + 0.125),
                  0.05, M['ember'], d=0.02)
    # fogo: a língua grande do meio (~4,2 m) e uma coroa de línguas menores que se inclinam para fora
    _flame(b, M, (0, 0, 1.85), 0.75, 4.4, seed=1, lean=(0.06, -0.04))
    for i in range(6):
        a = i * 2 * math.pi / 6 + math.radians(45)   # entre as toras
        rr = 0.75 + (i % 2) * 0.25
        _flame(b, M, (math.cos(a) * rr, math.sin(a) * rr, 1.8), 0.3 + (i % 3) * 0.06, 1.5 + (i * 37 % 10) * 0.14, seed=10 + i,
               lean=(math.cos(a) * 0.12, math.sin(a) * 0.12))
    # cinza e ossos de oferenda no pé dos degraus
    for i in range(14):
        a = rnd.uniform(0, 2 * math.pi); rr = rnd.uniform(3.8, 4.4)
        b.ico((math.cos(a) * rr, math.sin(a) * rr, 0.03), (0.32, 0.26, 0.06), M['ash'], jit=0.3, seed=500 + i, zmin=0.0)
    for i in range(5):
        a = rnd.uniform(0, 2 * math.pi); rr = rnd.uniform(3.9, 4.3)
        p = (math.cos(a) * rr, math.sin(a) * rr, 0.05)
        b.seg(p, (p[0] + rnd.uniform(-0.3, 0.3), p[1] + rnd.uniform(-0.3, 0.3), 0.06), 0.05, M['bone'])
    return env_single(name, coll, b)


def arco_vigilia(coll, name='ArcoVigilia'):
    M = _vig_mats()
    b = B()
    rnd = random.Random(77)
    for sx in (-1, 1):
        x = sx * 3.6
        b.box((x, 0, 0.25), (1.9, 1.9, 0.5), M['stone2'], top=(0.9, 0.9))                 # plinto
        z = 0.5
        for k in range(5):                                                                  # blocos do pilar
            h = 0.86 + rnd.uniform(-0.08, 0.08)
            w = 1.42 - k * 0.02
            b.box((x + rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.03), z + h / 2), (w, w, h - 0.05),
                  M['stone'] if k % 2 else M['stone2'], top=(0.97, 0.97))
            # friso de brasa na junta (só nas duas faces que olham para o vão de passagem, frente e trás)
            for fy in (-1, 1):
                b.box((x, fy * (w / 2 + 0.006), z + h - 0.03), (w * 0.7, 0.012, 0.035), M['ember'])
            z += h
        # rachadura acesa subindo por um dos pilares
        if sx > 0:
            _ember_crack(b, (x - 0.3, -0.72, 1.0), (x + 0.15, -0.72, 3.6), M['ember'], w=0.05, seed=5, n=6)
        b.box((x, 0, z + 0.18), (1.8, 1.8, 0.36), M['stone2'], top=(1.0, 1.0))             # capitel
        b.box((x, 0, z - 0.02), (1.55, 1.55, 0.1), M['soot'])
    # viga com pedra-chave mais alta e fuligem por baixo (o fogo de cima)
    zt = 5.25
    b.box((0, 0, zt + 0.45), (9.0, 1.5, 0.9), M['stone'], top=(0.98, 0.95))
    b.box((0, 0, zt + 0.01), (5.6, 1.3, 0.04), M['soot'])
    b.box((0, 0, zt + 0.5), (1.2, 1.62, 1.2), M['stone2'], top=(0.85, 0.9))
    for sx in (-1, 1):
        b.box((sx * 2.4, 0, zt + 0.95), (0.9, 1.3, 0.12), M['stone2'])
    # braseiro de ferro aceso em cima da pedra-chave
    b.lathe((0, 0, zt + 1.1), [(0.18, 0.0), (0.12, 0.25), (0.3, 0.4), (0.55, 0.62), (0.6, 0.7), (0.5, 0.7), (0.45, 0.6)], 10,
            M['iron'], caps=False)
    b.lathe((0, 0, zt + 1.1), [(0.45, 0.6), (0.0, 0.64)], 10, M['ember'], caps=False)
    _flame(b, M, (0, 0, zt + 1.7), 0.32, 1.1, seed=3, lean=(0.05, 0.0))
    for i in range(3):
        a = i * 2 * math.pi / 3
        _flame(b, M, (math.cos(a) * 0.24, math.sin(a) * 0.24, zt + 1.7), 0.16, 0.6, seed=20 + i, lean=(math.cos(a) * 0.1, math.sin(a) * 0.1))
    # correntes penduradas da viga, de elos alternados
    for sx in (-1, 1):
        x = sx * 2.2
        for k in range(7):
            zz = zt - 0.1 - k * 0.16
            if k % 2:
                b.seg((x - 0.05, -0.62, zz), (x + 0.05, -0.62, zz - 0.14), 0.035, M['iron'], d=0.03)
            else:
                b.seg((x, -0.66, zz), (x, -0.58, zz - 0.14), 0.035, M['ironL'], d=0.03)
        b.cone((x, -0.62, zt - 1.3), 0.08, -0.22, 6, M['iron'])                          # peso na ponta
    return env_single(name, coll, b)


def build_vigilia():
    """Monta a Pira e o arco na coleção Environment, longe do resto da cena, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        p = pira_vigilia(c)
        p.location = (230, 0, 0)
        a = arco_vigilia(c)
        a.location = (245, 0, 0)
        for r in (p, a):
            midpoly(r, level=0, sharp_deg=40)
        return [p.name, a.name]
    finally:
        ROUND = old
