# Kezor — Direção 2.0: camada gótica dos mapas, parte 3 (ruínas e adereços pequenos de WorldBuilder.GothicKit.cs).
#   ArcoOgival          — arco ogival de cantaria entre dois pilares (vão 3,4 m, pilares de 3,4 m), aduelas, fecho com runa.
#   ArcoOgivalQuebrado  — o mesmo arco caído de um lado: pilar direito partido, metade das aduelas e entulho no chão.
#   MuroRuina           — muro em ruína de 5,5 × 4,2 m com janela de lanceta e grade, topo quebrado e entulho no pé.
#   ColunaRuina         — coluna partida: plinto, dois tambores, topo lascado e tambores caídos ao lado.
#   ColunaInteira       — coluna inteira de seis tambores com capitel e ábaco.
#   Caixao              — caixão de seis lados fechado, madeira escura com cruz de bronze.
#   PilhaCranios        — monte de crânios e ossos.
#   VelasChao           — laje com velas de alturas diferentes acesas e cera escorrida.
# Medidas iguais às do kit procedural; o cliente estica vão, altura e comprimento pela matriz. Frente -Y (Unity +Z).
# Requer o namespace do kezor_gotico.py e do kezor_gotico2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_gotico3.py', encoding='utf-8').read(), G)
#   G['build_gotico3']()
#   G['export_v2'](GOTICO3)   # Environment/
import math, random

GOTICO3 = ['ArcoOgival', 'ArcoOgivalQuebrado', 'MuroRuina', 'ColunaRuina', 'ColunaInteira', 'Caixao', 'PilhaCranios', 'VelasChao']


def _rubble(b, M, at, n, rnd):
    for i in range(n):
        p = (at[0] + rnd.uniform(-1.2, 1.2), at[1] + rnd.uniform(-0.6, 0.6), 0.0)
        if rnd.random() < 0.5:
            b.tf(loc=p, rot=(rnd.uniform(-12, 12), rnd.uniform(-12, 12), rnd.uniform(0, 360)))
            b.box((0, 0, 0.14), (rnd.uniform(0.4, 0.8), rnd.uniform(0.3, 0.6), 0.28), _stone_tone(M, rnd))
            b.reset()
        else:
            b.ico((p[0], p[1], 0.08), (rnd.uniform(0.2, 0.4), rnd.uniform(0.2, 0.35), 0.15), _stone_tone(M, rnd), jit=0.3, seed=rnd.randint(0, 999))


def _arco(b, M, rnd, broken):
    span, ph = 3.4, 3.4
    hw = span / 2
    for s in (-1, 1):
        x = s * hw
        b.box((x, 0, 0.22), (1.05, 1.05, 0.44), M['stoneD'], top=(0.95, 0.95))
        top = ph * 0.62 if (broken and s > 0) else ph
        z = 0.44
        while z < top - 0.05:
            h = min(0.48, top - z)
            b.box((x + rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.03), z + h / 2), (0.78, 0.78, h - 0.03), _stone_tone(M, rnd))
            z += 0.48
        if not (broken and s > 0):
            b.box((x, 0, ph + 0.1), (0.98, 0.98, 0.2), M['stone'])
            b.box((x, 0, ph - 0.05), (0.86, 0.86, 0.1), M['stoneL'])
        else:
            b.ico((x, 0, top), (0.4, 0.4, 0.18), M['stone'], jit=0.4, seed=17)
    # aduelas: arco ogival equilátero, cada lado com centro no pé oposto
    base = ph + 0.2
    segs = 7
    for s in (-1, 1):
        if broken and s > 0:
            continue
        cx = -s * hw
        a0, a1 = (math.pi, math.radians(120)) if s < 0 else (0.0, math.radians(60))
        keep = 4 if broken else segs
        for i in range(keep):
            u0 = a0 + (a1 - a0) * i / segs
            u1 = a0 + (a1 - a0) * (i + 1) / segs
            um = (u0 + u1) / 2
            p0 = (cx + math.cos(u0) * span, base + math.sin(u0) * span)
            p1 = (cx + math.cos(u1) * span, base + math.sin(u1) * span)
            n = (math.cos(um), math.sin(um))
            m0 = (p0[0] + n[0] * 0.02, p0[1] + n[1] * 0.02)
            m1 = (p1[0] + n[0] * 0.02, p1[1] + n[1] * 0.02)
            o0 = (p0[0] + n[0] * 0.56, p0[1] + n[1] * 0.56)
            o1 = (p1[0] + n[0] * 0.56, p1[1] + n[1] * 0.56)
            b.prism([m0, m1, o1, o0], -0.36, 0.36, _stone_tone(M, rnd))
            # moldura saliente por dentro (intradorso)
            b.prism([m0, m1, (p1[0] + n[0] * 0.12, p1[1] + n[1] * 0.12), (p0[0] + n[0] * 0.12, p0[1] + n[1] * 0.12)], -0.4, -0.36, M['stoneL'])
    if not broken:
        apex = base + span * 0.866
        b.box((0, 0, apex + 0.2), (0.42, 0.8, 0.7), M['stoneL'], top=(0.85, 1))
        b.box((0, -0.41, apex + 0.15), (0.05, 0.02, 0.3), M['ember'])
        b.box((0, -0.41, apex + 0.2), (0.18, 0.02, 0.04), M['ember'])
        b.seg((0, -0.41, apex + 0.05), (0.07, -0.41, apex - 0.02), 0.03, M['ember'], d=0.02, up=(0, 1, 0))
    else:
        _rubble(b, M, (hw * 0.6, -0.6), 7, rnd)
        b.tf(loc=(hw + 0.6, 0.9, 0.3), rot=(0, 90, 30))
        b.box((0, 0, 0), (0.78, 0.78, 0.46), _stone_tone(M, rnd))
        b.reset()
    for i in range(3):   # musgo nos pés
        b.ico((rnd.choice((-hw, hw)) + rnd.uniform(-0.4, 0.4), rnd.uniform(-0.5, 0.5), 0.45), (0.22, 0.18, 0.05), M['moss'], jit=0.3, seed=500 + i)


def arco_ogival(coll, name='ArcoOgival'):
    M = _g2_mats(); b = B()
    _arco(b, M, random.Random(301), False)
    return env_single(name, coll, b)


def arco_ogival_quebrado(coll, name='ArcoOgivalQuebrado'):
    M = _g2_mats(); b = B()
    _arco(b, M, random.Random(302), True)
    return env_single(name, coll, b)


def muro_ruina(coll, name='MuroRuina'):
    M = _g2_mats()
    rnd = random.Random(311)
    b = B()
    L, H = 5.5, 4.2
    wx, wh, wz0, wz1 = 0.4, 0.5, 1.3, 2.9

    def top(x):
        return H * (0.62 + 0.38 * (0.5 + 0.5 * math.sin(x * 1.7 + 0.6) * math.cos(x * 0.9))) - abs(x) / L * H * 0.45
    row, z = 0, 0.0
    while z < H:
        x = -L / 2 + (0.0 if row % 2 == 0 else -0.35)
        while x < L / 2:
            bl = rnd.uniform(0.55, 1.15)
            xa, xb = max(x, -L / 2), min(x + bl, L / 2)
            x += bl
            if xb - xa < 0.15:
                continue
            cx = (xa + xb) / 2
            if z > top(cx):
                continue
            if abs(cx - wx) < wh + (xb - xa) * 0.3 and z + 0.44 > wz0 and z < wz1:
                continue
            b.box((cx, rnd.uniform(-0.02, 0.02), z + 0.22), (xb - xa - 0.03, 0.7, 0.41), _stone_tone(M, rnd))
        z += 0.44
        row += 1
    # lanceta: arco de duas pedras, grade e brilho de brasa vindo de dentro
    fr = arch_pts(1.02, 1.6, 2.15, 6)[2:]          # contorno sem a base: ombreiras e o arco
    for (x0, z0), (x1, z1) in zip(fr[:-1], fr[1:]):
        b.seg((wx + x0, -0.37, wz0 - 0.1 + z0), (wx + x1, -0.37, wz0 - 0.1 + z1), 0.16, M['stoneL'], d=0.12, up=(0, 1, 0))
    b.seg((wx - 0.51, -0.37, wz0 - 0.1), (wx - 0.51, -0.37, wz0 + 1.5), 0.16, M['stoneL'], d=0.12, up=(0, 1, 0))
    b.seg((wx + 0.51, -0.37, wz0 - 0.1), (wx + 0.51, -0.37, wz0 + 1.5), 0.16, M['stoneL'], d=0.12, up=(0, 1, 0))
    b.tf(loc=(wx, 0, wz0 - 0.1))
    b.prism(arch_pts(0.9, 1.6, 2.1, 5), -0.3, 0.3, M['coal'])
    b.prism(arch_pts(0.7, 1.4, 1.8, 4), 0.28, 0.3, M['ember'])
    b.reset()
    b.seg((wx, -0.05, wz0), (wx, -0.05, wz1 + 0.5), 0.06, M['iron'], d=0.06)
    b.seg((wx - 0.45, -0.05, wz0 + 0.6), (wx + 0.45, -0.05, wz0 + 0.6), 0.05, M['iron'], d=0.05)
    b.box((wx, -0.02, wz0 - 0.08), (1.2, 0.8, 0.14), M['stoneL'])                           # peitoril
    _rubble(b, M, (-1.2, -0.9), 6, rnd)
    for i in range(5):   # hera e musgo escorrendo
        x = rnd.uniform(-L / 2 + 0.3, L / 2 - 0.3)
        b.ico((x, -0.37, rnd.uniform(0.3, 1.2)), (rnd.uniform(0.25, 0.5), 0.05, rnd.uniform(0.3, 0.7)), M['moss'], jit=0.3, seed=520 + i)
    return env_single(name, coll, b)


def _coluna(b, M, rnd, intact):
    b.box((0, 0, 0.2), (1.15, 1.15, 0.4), M['stoneD'], top=(0.95, 0.95))
    b.lathe((0, 0, 0.4), [(0.5, 0.0), (0.5, 0.06), (0.44, 0.12), (0.44, 0.16), (0.4, 0.2)], 12, M['stone'])
    n = 6 if intact else 2
    z = 0.6
    for i in range(n):
        jx, jy = rnd.uniform(-0.02, 0.02), rnd.uniform(-0.02, 0.02)
        b.cyl((jx, jy, z), 0.38, 0.36, 0.68, 12, _stone_tone(M, rnd), rot0=rnd.uniform(0, 0.3))
        for k in range(6):   # caneluras
            a = 2 * math.pi * k / 6 + 0.2
            b.seg((jx + math.cos(a) * 0.37, jy + math.sin(a) * 0.37, z + 0.05), (jx + math.cos(a) * 0.355, jy + math.sin(a) * 0.355, z + 0.63),
                  0.05, M['stoneD'], d=0.02, up=(math.cos(a), math.sin(a), 0))
        z += 0.7
    if intact:
        b.lathe((0, 0, z), [(0.37, 0.0), (0.44, 0.1), (0.56, 0.22), (0.58, 0.3)], 12, M['stoneL'])
        b.box((0, 0, z + 0.42), (1.25, 1.25, 0.24), M['stone'])
        for s in (-1, 1):   # volutas do capitel
            blob(b, (s * 0.5, -0.5, z + 0.22), 0.1, M['stoneL'], n=8, rings=4, sq=(0.6, 1, 1))
    else:
        b.ico((0, 0, z + 0.02), (0.37, 0.37, 0.18), M['stone'], jit=0.45, seed=33)
        for (x, y, ang) in ((1.2, 0.3, 25), (-1.0, -0.7, 110)):
            b.tf(loc=(x, y, 0.36), rot=(0, 90, ang))
            b.cyl((0, 0, -0.34), 0.37, 0.36, 0.68, 12, _stone_tone(M, rnd))
            b.reset()
        _rubble(b, M, (0.4, -0.8), 3, rnd)
    b.ico((0.45, 0.4, 0.42), (0.2, 0.16, 0.05), M['moss'], jit=0.3, seed=540)


def coluna_ruina(coll, name='ColunaRuina'):
    M = _g2_mats(); b = B()
    _coluna(b, M, random.Random(321), False)
    return env_single(name, coll, b)


def coluna_inteira(coll, name='ColunaInteira'):
    M = _g2_mats(); b = B()
    _coluna(b, M, random.Random(322), True)
    return env_single(name, coll, b)


def caixao(coll, name='Caixao'):
    M = _g2_mats()
    b = B()
    poly = [(-0.24, -0.95), (0.24, -0.95), (0.36, 0.42), (0.22, 0.95), (-0.22, 0.95), (-0.36, 0.42)]
    # prism trabalha em XZ extrudado em Y: deita o caixão girando 90° em X (comprimento ao longo de Y, altura em Z)
    b.tf(rot=(-90, 0, 0))
    b.prism(poly, 0.0, -0.34, M['wood'], mside=M['woodD'])
    b.prism([(x * 1.03, z * 1.02) for (x, z) in poly], -0.34, -0.41, M['wood'])
    b.reset()
    for y in (-0.6, 0.0, 0.6):   # tábuas
        b.box((0, y, 0.415), (0.62 if y < 0.4 else 0.55, 0.02, 0.01), M['woodD'])
    b.box((0, -0.2, 0.43), (0.06, 0.9, 0.025), M['bronze'])
    b.box((0, -0.38, 0.43), (0.36, 0.06, 0.025), M['bronze'])
    for s in (-1, 1):   # alças
        for y in (-0.4, 0.4):
            b.seg((s * 0.37, y - 0.1, 0.2), (s * 0.37, y + 0.1, 0.2), 0.03, M['iron'], d=0.03)
    return env_single(name, coll, b)


def _cranio(b, M, c, rot, rnd):
    b.tf(loc=c, rot=rot)
    blob(b, (0, 0, 0.07), 0.08, M['bone'], n=10, rings=6, sq=(0.85, 1.05, 0.9))
    b.box((0, -0.06, 0.0), (0.1, 0.07, 0.06), M['bone'], top=(0.9, 0.9))
    for s in (-1, 1):
        blob(b, (s * 0.032, -0.07, 0.06), 0.024, M['coal'], n=6, rings=3, sq=(1, 0.5, 1))
    blob(b, (0, -0.09, 0.025), 0.012, M['coal'], n=6, rings=3, sq=(1, 0.5, 1.2))
    b.reset()


def pilha_cranios(coll, name='PilhaCranios'):
    M = _g2_mats()
    rnd = random.Random(331)
    b = B()
    b.ico((0, 0, 0.0), (0.6, 0.5, 0.08), M['dirt'], jit=0.2, seed=1, zmin=0.0)
    spots = [(-0.3, -0.15, 0.04), (0.05, -0.25, 0.04), (0.35, -0.05, 0.04), (-0.15, 0.2, 0.04), (0.2, 0.25, 0.04), (-0.4, 0.15, 0.04),
             (-0.1, -0.02, 0.18), (0.18, 0.05, 0.18), (0.02, 0.12, 0.3)]
    for i, (x, y, z) in enumerate(spots):
        _cranio(b, M, (x, y, z), (rnd.uniform(-20, 20), rnd.uniform(-15, 15), rnd.uniform(-60, 60) + (180 if i % 4 == 3 else 0)), rnd)
    for i in range(5):   # ossos longos
        a = rnd.uniform(0, math.pi)
        x, y = rnd.uniform(-0.5, 0.5), rnd.uniform(-0.4, 0.4)
        p0 = (x - math.cos(a) * 0.3, y - math.sin(a) * 0.3, 0.05)
        p1 = (x + math.cos(a) * 0.3, y + math.sin(a) * 0.3, 0.05 + rnd.uniform(0, 0.12))
        b.seg(p0, p1, 0.035, M['bone'], d=0.035)
        blob(b, p0, 0.035, M['bone'], n=6, rings=3)
        blob(b, p1, 0.035, M['bone'], n=6, rings=3)
    return env_single(name, coll, b)


def velas_chao(coll, name='VelasChao'):
    M = _g2_mats()
    rnd = random.Random(341)
    b = B()
    b.box((0, 0, 0.08), (1.0, 0.7, 0.16), M['stoneD'], top=(0.96, 0.95))
    b.ico((0, 0, 0.16), (0.42, 0.28, 0.02), M['wax'], jit=0.2, seed=3)                         # poça de cera
    for i in range(8):
        x, y = rnd.uniform(-0.4, 0.4), rnd.uniform(-0.27, 0.27)
        h, r = rnd.uniform(0.12, 0.55), rnd.uniform(0.035, 0.055)
        b.cyl((x, y, 0.16), r * 1.6, r * 1.2, 0.04, 6, M['wax'])
        b.cyl((x, y, 0.16), r, r * 0.92, h, 6, M['wax'])
        a = rnd.uniform(0, 2 * math.pi)
        b.seg((x + math.cos(a) * r, y + math.sin(a) * r, 0.16 + h), (x + math.cos(a) * r * 1.1, y + math.sin(a) * r * 1.1, 0.16 + h * 0.5),
              0.014, M['wax'], w2=0.008, d=0.01)
        b.box((x, y, 0.16 + h + 0.015), (0.008, 0.008, 0.03), M['iron'])
        b.gem((x, y, 0.16 + h + 0.08), r * 0.6, 0.07, M['flame'])
    return env_single(name, coll, b)


def build_gotico3():
    """Monta as oito peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        fns = (arco_ogival, arco_ogival_quebrado, muro_ruina, coluna_ruina, coluna_inteira, caixao, pilha_cranios, velas_chao)
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 7, 24, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
