# Kezor — Direção 2.0: tronos e pilares das três masmorras (WorldBuilder.Maps, BuildDungeon), no lugar das caixas procedurais.
#   TronoCripta    — Cripta de Vidro Negro: trono de lâminas de vidro negro com veios azul-frios, gema flutuando no encosto.
#   TronoOssario   — Catacumbas de Ossário: trono de ossos amarrados, encosto de costelas e crânios, velas derretidas.
#   TronoCidadela  — Cidadela Partida: trono de basalto rachado ao meio com brasa viva na fenda e o encosto tombado.
#   PilarOssos     — pilar das Catacumbas (raio 1,2 m, 3,4 m): ossos longos empilhados em feixes e crânios nas faixas.
#   ColunaPartida  — coluna da Cidadela (raio 1,2 m, ~3,5 m, o cliente varia a altura): tambores partidos e racha de brasa.
# Requer o mesmo namespace do kezor_monsters2.py (B, mat, loft, blob, env_single, midpoly, _ember_crack, _crystal_cluster).
# Tronos: frente -Y, encosto em +Y (~1,1 m), 4 m em X × 2,6 m em Y, origem no chão no centro do degrau. O cliente vira a frente
# para o oeste (WorldBuilder.PlaceThrone).
#
# Uso no Blender:
#   exec(open(D + 'kezor_tronos2.py', encoding='utf-8').read(), G)
#   G['build_tronos2']()
#   G['export_v2'](['TronoCripta', 'TronoOssario', 'TronoCidadela', 'PilarOssos', 'ColunaPartida'])   # Environment/
import math, random


def _blade(b, base, h, w, d, m, lean=(0.0, 0.0)):
    """Lâmina de vidro: placa fina que afina até a ponta, inclinada por lean (largura em X, espessura em Y)."""
    lx, ly = lean
    top = (base[0] + lx * h, base[1] + ly * h, base[2] + h)
    mid = (base[0] + lx * h * 0.6, base[1] + ly * h * 0.6, base[2] + h * 0.6)
    b.seg(base, mid, w, m, w2=w * 0.8, d=d, d2=d * 0.8, up=(0, 1, 0))
    b.seg(mid, top, w * 0.8, m, w2=0.01, d=d * 0.8, d2=0.01, up=(0, 1, 0))


# ================================================================ Cripta de Vidro Negro
def trono_cripta(coll, name='TronoCripta'):
    glass = mat('CryptGlass', '#1c1c22', rough=0.15, metal=0.3)
    glassL = mat('CryptGlassLight', '#2a2c36', rough=0.15, metal=0.3)
    stone = mat('CryptThroneStone', '#3a3744', rough=0.9)
    glow = mat('CryptThroneGlow', '#7f9cc0', emit=1.6)
    b = B()
    # degraus de pedra escura com veio frio
    b.box((0, 0, 0.15), (4.0, 2.6, 0.3), stone, top=(0.97, 0.96))
    b.box((0, 0.15, 0.42), (3.2, 2.2, 0.24), glassL, top=(0.97, 0.96))
    b.box((0, -1.31, 0.12), (3.0, 0.012, 0.04), glow)
    # assento: bloco de vidro com a borda chanfrada e a fresta acesa
    b.box((0, 0.1, 0.8), (2.2, 1.6, 0.52), glass, top=(0.94, 0.92))
    b.box((0, -0.71, 0.8), (1.9, 0.012, 0.04), glow)
    # braços: lâminas deitadas que apontam para a frente
    for sx in (-1, 1):
        b.seg((sx * 1.05, 0.8, 1.1), (sx * 1.15, -0.85, 1.25), 0.24, glassL, w2=0.08, d=0.3, d2=0.14)
        b.seg((sx * 1.05, 0.8, 0.6), (sx * 1.05, 0.8, 1.15), 0.3, glass, d=0.3)
    # encosto: placa central alta e lâminas em leque, desencontradas, com veios acesos subindo
    b.box((0, 1.0, 2.2), (1.9, 0.36, 2.6), glass, top=(0.7, 0.9))
    for i, (x, h, lean) in enumerate(((-1.05, 2.2, -0.18), (-0.6, 3.0, -0.08), (0.0, 3.6, 0.0), (0.55, 2.8, 0.09), (1.0, 2.0, 0.2))):
        _blade(b, (x, 1.08, 0.9), h, 0.42 - abs(x) * 0.1, 0.12, glassL if i % 2 else glass, lean=(lean, 0.04))
    for x in (-0.5, 0.0, 0.5):
        b.seg((x, 0.8, 1.2), (x * 0.7, 0.86, 3.2), 0.04, glow, d=0.02)
    # gema que flutua acima do encosto e lascas de vidro brotando do degrau (mais de um lado)
    b.gem((0, 1.0, 4.35), 0.32, 0.8, glow, n=6)
    _crystal_cluster(b, (-1.7, 0.9, 0.3), 3, 0.7, glass, seed=211, up=(-0.3, 0.2, 1.0))
    _crystal_cluster(b, (1.75, -0.8, 0.3), 2, 0.5, glassL, seed=212, up=(0.3, -0.2, 1.0))
    return env_single(name, coll, b)


# ================================================================ Catacumbas de Ossário
def _bone(b, p0, p1, w, m, lo=False):
    """Osso longo: haste com as duas cabeças em nós. lo=True: nós mais simples, para feixes repetidos."""
    b.seg(p0, p1, w, m, d=w)
    for p in (p0, p1):
        blob(b, p, w * 0.9, m, n=4 if lo else 6, rings=3, sq=(1.2, 1.0, 0.9))


def _skull(b, c, s, m, md, face=(0, -1), lo=False):
    """Crânio pequeno virado para face (x, y): calota, maxilar e órbitas escuras. lo=True: versão leve para faixas repetidas."""
    fx, fy = face
    blob(b, c, 0.12 * s, m, n=6 if lo else 8, rings=4 if lo else 5, sq=(0.9, 1.0, 0.9))
    blob(b, (c[0] + fx * 0.07 * s, c[1] + fy * 0.07 * s, c[2] - 0.06 * s), 0.07 * s, m, n=5 if lo else 6, rings=3, sq=(0.9, 0.8, 0.6))
    for e in (-1, 1):
        ex, ey = -fy * e * 0.045 * s, fx * e * 0.045 * s
        blob(b, (c[0] + fx * 0.1 * s + ex, c[1] + fy * 0.1 * s + ey, c[2] + 0.0), 0.028 * s, md, n=4 if lo else 6, rings=3)


def trono_ossario(coll, name='TronoOssario'):
    bone = mat('OssuaryBone', '#9a907a')
    boneL = mat('OssuaryBoneLight', '#c2b89e')
    boneD = mat('OssuaryBoneDark', '#6b6250')
    socket = mat('OssuarySocket', '#2b2620')
    rope = mat('OssuaryRope', '#4a4136')
    wax = mat('OssuaryWax', '#d8cdb0')
    flame = mat('OssuaryCandle', '#b8925a', emit=2.2)
    stone = mat('OssuaryStone', '#4a4136', rough=0.95)
    b = B()
    rnd = random.Random(301)
    b.box((0, 0, 0.18), (4.0, 2.6, 0.36), stone, top=(0.97, 0.96))
    # assento: feixe de ossos deitados amarrados com corda
    for i in range(7):
        y = -0.6 + i * 0.2
        _bone(b, (-1.0, y, 0.72 + rnd.uniform(-0.02, 0.02)), (1.0, y + rnd.uniform(-0.05, 0.05), 0.72), 0.13, bone if i % 2 else boneL)
    b.box((0, 0.0, 0.52), (2.0, 1.4, 0.3), boneD)
    for x in (-0.6, 0.6):
        loft(b, [(x, 0, 0.62, 0.06, 0.75, 2.2), (x, 0, 0.84, 0.06, 0.75, 2.2)], rope, n=8, caps=False)
    # braços: fêmures cruzados com um crânio na ponta
    for sx in (-1, 1):
        _bone(b, (sx * 1.1, 0.7, 0.4), (sx * 1.15, -0.7, 1.15), 0.12, boneL)
        _bone(b, (sx * 1.1, -0.7, 0.4), (sx * 1.15, 0.7, 1.15), 0.12, bone)
        _skull(b, (sx * 1.15, -0.78, 1.28), 1.1, boneL, socket)
    # encosto: costelas que sobem em arco, espinha no meio e uma fileira de crânios no topo
    for i in range(6):
        x = -0.9 + i * 0.36
        h = 2.6 - abs(x) * 0.6
        b.seg((x, 0.95, 0.8), (x * 1.15, 1.05, 0.8 + h), 0.2, boneL if i % 2 else bone, w2=0.12, d=0.14)
    for k, z in enumerate((1.45, 2.15, 2.8)):   # ossos atravessados amarrando as costelas
        half = 1.05 - k * 0.12
        _bone(b, (-half, 0.86, z), (half, 0.86, z + (0.04 if k % 2 else -0.04)), 0.11, boneD if k % 2 else bone)
        for x in (-half * 0.6, half * 0.6):
            loft(b, [(x, 0.86, z - 0.07, 0.07, 0.07, 2.0), (x, 0.86, z + 0.07, 0.07, 0.07, 2.0)], rope, n=6, caps=False)
    for k in range(9):
        blob(b, (0, 1.0, 0.95 + k * 0.28), 0.1, boneD if k % 2 else bone, n=8, rings=4, sq=(1.3, 1.0, 0.7))
    for i, x in enumerate((-0.75, -0.25, 0.25, 0.75)):
        _skull(b, (x, 0.95, 3.25 - abs(x) * 0.35), 1.25, boneL if i % 2 else bone, socket)
    _skull(b, (0, 0.95, 3.5), 1.6, boneL, socket)
    # velas derretidas no degrau, com cera escorrida
    for i, (x, y, h) in enumerate(((-1.7, -0.9, 0.45), (-1.55, -0.6, 0.3), (1.7, -1.0, 0.38), (1.6, 0.9, 0.5), (-1.7, 0.95, 0.35))):
        b.cyl((x, y, 0.36), 0.07, 0.06, h, 8, wax)
        b.cyl((x, y, 0.36), 0.12, 0.09, 0.05, 8, wax)
        b.cone((x, y, 0.36 + h), 0.035, 0.12, 5, flame)
    # ossos soltos e crânios junto do degrau
    for i in range(6):
        x, y = rnd.uniform(-1.9, 1.9), rnd.choice((-1.25, 1.25)) * rnd.uniform(0.9, 1.0)
        _bone(b, (x, y, 0.4), (x + rnd.uniform(-0.4, 0.4), y + rnd.uniform(-0.15, 0.15), 0.42), 0.08, boneD)
    return env_single(name, coll, b)


# ================================================================ Cidadela Partida
def trono_cidadela(coll, name='TronoCidadela'):
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    stone = mat('CitadelThroneStone', '#3c3a3a', rough=0.95)
    stoneL = mat('CitadelThroneStoneLight', '#4e4b49', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    cloth = mat('CitadelThroneCloth', '#2a1a14')
    b = B()
    # degraus partidos: a metade da esquerda afundou um pouco
    b.box((-1.0, 0, 0.16), (2.0, 2.6, 0.32), stone, top=(0.96, 0.95))
    b.box((1.02, 0, 0.2), (1.96, 2.6, 0.4), stoneL, top=(0.96, 0.95))
    b.box((0.0, -1.31, 0.18), (0.08, 0.02, 0.3), ember)
    # assento de basalto rachado ao meio, a brasa viva na fenda
    b.box((-0.58, 0.1, 0.78), (1.1, 1.6, 0.56), basalt, top=(0.95, 0.93))
    b.box((0.6, 0.1, 0.82), (1.1, 1.6, 0.6), basalt, top=(0.95, 0.93))
    b.box((0.0, 0.1, 0.72), (0.08, 1.5, 0.5), core)
    b.box((0.25, 0.25, 1.13), (1.4, 1.1, 0.06), cloth, top=(0.95, 0.95))                # manta queimada
    # braços: blocos com volutas quebradas
    for sx in (-1, 1):
        b.box((sx * 1.15, 0.2, 1.05), (0.42, 1.7, 0.6), stoneL if sx > 0 else stone, top=(0.9, 0.95))
        b.ico((sx * 1.15, -0.62, 1.4), (0.24, 0.24, 0.2), basalt, jit=0.2, seed=400 + sx)
    # encosto: laje alta de basalto partida, a metade direita inclinada para fora, brasa nas bordas da quebra
    b.box((-0.48, 1.0, 2.3), (0.95, 0.4, 2.8), basalt, top=(0.85, 0.9))
    b.tf(loc=(0.5, 1.05, 0.9), rot=(0, 9, 0))
    b.box((0, 0, 1.2), (0.95, 0.38, 2.4), basalt, top=(0.8, 0.9))
    b.box((-0.48, -0.2, 1.2), (0.05, 0.02, 2.2), ember)
    b.reset()
    _ember_crack(b, (-0.02, 0.79, 0.95), (0.06, 0.79, 3.4), ember, w=0.06, seed=411, n=7)
    # pináculos: um inteiro (esquerda) e um quebrado (direita), e as lascas caídas
    b.cone((-0.85, 1.0, 3.7), 0.18, 0.8, 6, stone)
    b.cyl((0.95, 1.05, 3.1), 0.16, 0.12, 0.3, 6, stone)
    for i, (x, y) in enumerate(((1.6, 1.1), (1.75, 0.4), (-1.75, -0.9))):
        b.ico((x, y, 0.42), (0.3, 0.25, 0.18), basalt if i % 2 else stone, jit=0.25, seed=420 + i)
    return env_single(name, coll, b)


# ================================================================ pilares
def pilar_ossos(coll, name='PilarOssos'):
    bone = mat('OssuaryBone', '#9a907a')
    boneL = mat('OssuaryBoneLight', '#c2b89e')
    boneD = mat('OssuaryBoneDark', '#6b6250')
    socket = mat('OssuarySocket', '#2b2620')
    stone = mat('OssuaryStone', '#4a4136', rough=0.95)
    b = B()
    R = 1.2
    b.cyl((0, 0, 0), R * 1.05, R, 0.3, 10, stone)
    b.cyl((0, 0, 0.3), R * 0.8, R * 0.75, 3.0, 10, boneD)                                 # miolo de ossos velhos
    # feixes de ossos longos de pé em volta, em três andares desencontrados
    for tier in range(3):
        z0 = 0.3 + tier * 1.0
        for i in range(12):
            a = i * 2 * math.pi / 12 + tier * 0.26
            p0 = (math.cos(a) * R * 0.85, math.sin(a) * R * 0.85, z0 + 0.06)
            p1 = (math.cos(a) * R * 0.82, math.sin(a) * R * 0.82, z0 + 0.88)
            _bone(b, p0, p1, 0.12, bone if (i + tier) % 2 else boneL, lo=True)
        # faixa de crânios entre os andares
        for i in range(10):
            a = i * 2 * math.pi / 10 + tier * 0.3
            c = (math.cos(a) * R * 0.92, math.sin(a) * R * 0.92, z0 + 0.98)
            _skull(b, c, 1.15, boneL if i % 2 else bone, socket, face=(math.cos(a), math.sin(a)), lo=True)
    b.cyl((0, 0, 3.3), R * 0.95, R * 1.05, 0.22, 10, stone)
    return env_single(name, coll, b)


def coluna_partida(coll, name='ColunaPartida'):
    stone = mat('CitadelThroneStone', '#3c3a3a', rough=0.95)
    stoneL = mat('CitadelThroneStoneLight', '#4e4b49', rough=0.95)
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    b = B()
    R = 1.2
    b.box((0, 0, 0.18), (R * 2.3, R * 2.3, 0.36), basalt, top=(0.96, 0.96))
    z = 0.36
    rnd = random.Random(505)
    for k in range(3):
        h = 0.95
        r0, r1 = R * (0.95 - k * 0.03), R * (0.92 - k * 0.03)
        b.lathe((rnd.uniform(-0.04, 0.04), rnd.uniform(-0.04, 0.04), z), [(r0, 0.0), (r1, h - 0.03)], 12, stoneL if k % 2 else stone)
        z += h
    # topo partido: tampa irregular inclinada e lascas
    b.ico((0.1, 0.0, z + 0.05), (R * 0.95, R * 0.95, 0.35), stone, jit=0.3, seed=7, sub=1)
    b.ico((R * 0.6, -R * 0.4, z + 0.3), (0.35, 0.3, 0.45), stoneL, jit=0.3, seed=8)
    # racha de brasa descendo pela coluna e o pedaço caído no pé
    _ember_crack(b, (R * 0.6, -R * 0.62, z), (R * 0.75, -R * 0.55, 0.5), ember, w=0.06, seed=9, n=6)
    b.ico((R * 1.4, R * 0.6, 0.25), (0.55, 0.45, 0.3), stone, jit=0.25, seed=10, zmin=0.0)
    return env_single(name, coll, b)


def build_tronos2():
    """Monta os três tronos e os dois pilares na coleção Environment, enfileirados, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((trono_cripta, trono_ossario, trono_cidadela, pilar_ossos, coluna_partida)):
            r = fn(c)
            r.location = (370 + i * 9, 0, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
