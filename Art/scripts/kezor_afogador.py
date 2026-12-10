# Kezor — Direção 2.0: Ilha do Afogador no Pântano Lúgubre (WorldBuilder.BuildGloomIsle), no lugar dos cilindros e caixas.
#   PilarAfogado  — pilar de pedra verde-acinzentada quebrado (raio ~0,7 m, 4,4 m de altura; o cliente encurta), tambores
#                   tortos, faixa de entalhe de ondas, limo escorrendo, cracas na base e algas penduradas no topo partido.
#   AltarAfogador — altar de duas lajes (3,2 × 2,2 m) com relevo de mãos subindo da água, correntes enferrujadas nos cantos,
#                   poça rasa em cima e o cristal fátuo verde-frio flutuando sobre ela.
# Frente -Y (Unity +Z), origem no chão. Requer o namespace do kezor_monsters2.py (B, mat, loft, blob, env_single, midpoly).
#
# Uso no Blender:
#   exec(open(D + 'kezor_afogador.py', encoding='utf-8').read(), G)
#   G['build_afogador']()
#   G['export_v2'](['PilarAfogado', 'AltarAfogador'])   # Environment/
import math, random


def _afo_mats():
    return dict(
        stone=mat('DrownStone', '#3a3f3c', rough=0.95),
        stoneL=mat('DrownStoneLight', '#525853', rough=0.95),
        stoneD=mat('DrownStoneDark', '#2a2e2c', rough=0.95),
        slime=mat('DrownSlime', '#2c3a2a', rough=0.6),
        slimeL=mat('DrownSlimeLight', '#38452f', rough=0.6),
        algae=mat('DrownAlgae', '#26402e', rough=0.8),
        barnacle=mat('DrownBarnacle', '#8a8a78', rough=0.9),
        rust=mat('DrownRust', '#5a3a26', rough=0.7, metal=0.3),
        water=mat('DrownPool', '#0e1618', rough=0.05),
        fatua=mat('DrownFatua', '#7fe0c0', emit=2.0),
        fatuaD=mat('DrownFatuaDim', '#4aa088', emit=1.0),
    )


def pilar_afogado(coll, name='PilarAfogado'):
    M = _afo_mats()
    rnd = random.Random(91)
    b = B()
    b.ico((0, 0, 0.0), (0.95, 0.9, 0.25), M['slime'], jit=0.25, seed=1, zmin=0.0, m2=M['stoneD'], share=0.3)
    b.cyl((0, 0, 0.0), 0.78, 0.72, 0.35, 9, M['stoneD'])
    z = 0.35
    for i in range(5):
        h = 0.78
        jx, jy = rnd.uniform(-0.04, 0.04), rnd.uniform(-0.04, 0.04)
        r0 = 0.66 - i * 0.02
        b.cyl((jx, jy, z), r0, r0 - 0.02, h - 0.03, 9, M['stone'] if i % 2 else M['stoneL'], rot0=rnd.uniform(0, 0.4))
        if i == 1:   # faixa de entalhe de ondas
            for k in range(9):
                a = 2 * math.pi * k / 9
                c = (jx + math.cos(a) * (r0 + 0.005), jy + math.sin(a) * (r0 + 0.005), z + 0.4)
                b.seg((c[0], c[1], c[2] - 0.08), (c[0], c[1], c[2] + 0.08), 0.12, M['stoneD'], w2=0.04, d=0.02,
                      up=(math.cos(a), math.sin(a), 0))
        z += h
    # topo partido em lascas e algas penduradas
    b.ico((0, 0, z), (0.6, 0.6, 0.28), M['stone'], jit=0.45, seed=5)
    for k in range(7):
        a = rnd.uniform(0, 2 * math.pi)
        x, y = math.cos(a) * 0.6, math.sin(a) * 0.6
        L = rnd.uniform(0.5, 1.4)
        b.seg((x, y, z + 0.05), (x * 1.05, y * 1.05, z - L), 0.1, M['algae'], w2=0.03, d=0.02, up=(x, y, 0))
    # limo escorrendo e cracas na base
    for k in range(10):
        a = rnd.uniform(0, 2 * math.pi)
        x, y = math.cos(a) * 0.67, math.sin(a) * 0.67
        top = rnd.uniform(0.8, 2.6)
        b.seg((x, y, top), (x * 1.02, y * 1.02, 0.3), rnd.uniform(0.08, 0.16), M['slimeL'] if k % 3 else M['slime'],
              w2=0.18, d=0.02, up=(x, y, 0))
    for k in range(18):
        a = rnd.uniform(0, 2 * math.pi)
        r = 0.7 + rnd.uniform(-0.02, 0.05)
        zz = rnd.uniform(0.25, 1.0)
        b.cyl((math.cos(a) * r, math.sin(a) * r, zz), 0.04, 0.015, 0.04, 5, M['barnacle'])
    return env_single(name, coll, b)


def _mao(b, M, base, ang, lean, scale=1.0):
    """Mão de pedra subindo do relevo (antebraço e dedos abertos)."""
    b.tf(loc=base, rot=(lean, 0, ang), scl=(scale, scale, scale))
    loft(b, [(0, 0, 0.0, 0.07, 0.06, 2.2), (0, 0, 0.28, 0.055, 0.05, 2.2), (0, 0, 0.36, 0.065, 0.035, 2.6)], M['stoneL'], n=8)
    for i in range(4):
        x = -0.045 + i * 0.03
        b.seg((x, 0, 0.36), (x * 1.6, -0.02, 0.48 + (0.02 if i in (1, 2) else 0)), 0.022, M['stoneL'], w2=0.014, d=0.02)
    b.seg((0.06, 0, 0.32), (0.11, -0.03, 0.4), 0.024, M['stoneL'], w2=0.016, d=0.02)
    b.reset()


def altar_afogador(coll, name='AltarAfogador'):
    M = _afo_mats()
    rnd = random.Random(93)
    b = B()
    b.box((0, 0, 0.35), (3.2, 2.2, 0.7), M['stone'], top=(0.97, 0.96))
    b.box((0, 0, 0.72), (3.3, 2.3, 0.06), M['stoneL'])
    b.box((0, 0, 0.95), (2.2, 1.4, 0.5), M['stoneL'], top=(0.95, 0.94))
    b.box((0, 0, 1.21), (2.3, 1.5, 0.05), M['stone'])
    # poça rasa no tampo com o brilho fátuo
    b.box((0, 0, 1.235), (1.9, 1.1, 0.02), M['water'])
    b.lathe((0, 0, 1.24), [(0.32, 0.0), (0.38, 0.01)], 16, M['fatuaD'], caps=False)
    # cristal fátuo flutuando e lascas em órbita
    b.gem((0, 0, 1.75), 0.3, 0.9, M['fatua'], n=6)
    for k in range(5):
        a = 2 * math.pi * k / 5
        b.gem((math.cos(a) * 0.55, math.sin(a) * 0.55, 1.6 + 0.12 * math.sin(a * 2)), 0.06, 0.18, M['fatuaD'])
    # relevo de mãos subindo da água na frente e atrás
    for s, yy in ((-1, -1.105), (1, 1.105)):
        b.box((0, yy, 0.2), (2.8, 0.03, 0.12), M['stoneD'])               # linha d'água entalhada
        for i in range(5):
            x = -1.1 + i * 0.55 + rnd.uniform(-0.05, 0.05)
            _mao(b, M, (x, yy + s * 0.01, 0.12), 0 if s < 0 else 180, s * rnd.uniform(-12, -4) if s < 0 else rnd.uniform(4, 12),
                 rnd.uniform(0.85, 1.15))
    # correntes enferrujadas presas aos cantos e caindo na água
    for sx in (-1, 1):
        for sy in (-1, 1):
            c = (sx * 1.55, sy * 1.05, 0.62)
            blob(b, c, 0.06, M['rust'], n=8, rings=4)
            for k in range(5):
                p = (c[0] + sx * k * 0.08, c[1] + sy * k * 0.06, c[2] - k * 0.13)
                b.tf(loc=p, rot=(0, 0, 90 * (k % 2) + 30))
                b.lathe((0, 0, 0), [(0.045, -0.06), (0.045, 0.06)], 6, M['rust'], caps=False)
                b.reset()
    # limo e algas na base e escorrendo pelas lajes
    for k in range(12):
        a = rnd.uniform(0, 2 * math.pi)
        x, y = math.cos(a) * 1.65, math.sin(a) * 1.15
        b.ico((x, y, 0.05), (rnd.uniform(0.25, 0.45), rnd.uniform(0.2, 0.35), 0.1), M['slime'], jit=0.3, seed=600 + k, m2=M['algae'], share=0.4)
    for k in range(6):
        x = rnd.uniform(-1.4, 1.4)
        side = rnd.choice((-1, 1))
        b.seg((x, side * 1.11, 0.68), (x + rnd.uniform(-0.05, 0.05), side * 1.115, 0.15), 0.14, M['slimeL'], w2=0.22, d=0.02, up=(0, side, 0))
    return env_single(name, coll, b)


def build_afogador():
    """Monta o pilar e o altar na coleção Environment e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((pilar_afogado, altar_afogador)):
            r = fn(c)
            r.location = (480 + i * 6, 36, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
