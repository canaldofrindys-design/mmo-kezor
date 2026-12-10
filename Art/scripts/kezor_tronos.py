# Kezor — Direção 2.0: tronos dos chefes de mapa aberto, no lugar das caixas procedurais.
#   TronoGelo — trono da Rainha no cume do Pico da Geada Eterna (mapa 7; map-frost-peak.md §3.3, WorldBuilder.Frost).
#   TronoSal  — trono do Tirano de Sal Rubro no Templo de Sal das Dunas (mapa 8; map-salt-dunes.md §3.3, WorldBuilder.Dunes).
# Requer o mesmo namespace do kezor_monsters2.py (B, mat, loft, blob, env_single, midpoly, _crystal_cluster).
# Convenção: frente -Y (onde se senta olhando), encosto em +Y, origem no chão no centro do degrau (5,5 m em X × 4,2 m em Y,
# o mesmo pé das caixas antigas). O cliente vira a frente para o oeste (LookRotation(Vector3.left)).
#
# Uso no Blender:
#   exec(open(D + 'kezor_tronos.py', encoding='utf-8').read(), G)
#   G['build_tronos']()                            # monta os dois e devolve os nomes
#   G['export_v2'](['TronoGelo', 'TronoSal'])      # FBX em Assets/Resources/Models/Environment/
import math, random


def _shard(b, base, h, r, m, lean=(0.0, 0.0), n=5, seed=0, twist=0.0):
    """Lasca de cristal: prisma de n lados que afina até a ponta, inclinado por lean."""
    rnd = random.Random(seed)
    lx, ly = lean
    rr = r * rnd.uniform(0.9, 1.1)
    rings = [(base[0], base[1], base[2], rr, rr * 0.8, 2.0),
             (base[0] + lx * h * 0.55, base[1] + ly * h * 0.55, base[2] + h * 0.55, rr * 0.82, rr * 0.66, 2.0),
             (base[0] + lx * h, base[1] + ly * h, base[2] + h, 0.0, 0.0)]
    loft(b, rings, m, n=n)


# ================================================================ Rainha da Geada Eterna
def trono_gelo(coll, name='TronoGelo'):
    ice = mat('ThroneIce', '#cfe8f5', rough=0.25)
    iceD = mat('ThroneIceDeep', '#8fb4cc', rough=0.3)
    rock = mat('ThroneRock', '#4a5260', rough=0.95)
    rockL = mat('ThroneRockLight', '#6a7686', rough=0.95)
    snow = mat('ThroneSnow', '#e8eef2', rough=1.0)
    glow = mat('ThroneFrostGlow', '#8fd0f0', emit=1.6)
    b = B()
    # base: plataforma de rocha em dois degraus, quebrada nas bordas, com neve acumulada
    b.ico((0, 0, 0.18), (3.0, 2.35, 0.32), rock, jit=0.12, seed=3, zmin=0.0)
    b.box((0, 0.1, 0.42), (5.0, 3.8, 0.42), rockL, top=(0.94, 0.92))
    b.box((0, 0.3, 0.8), (3.6, 3.0, 0.36), rock, top=(0.95, 0.94))
    for i, (x, y, s) in enumerate(((-2.3, -1.7, 0.7), (2.1, -1.8, 0.6), (-2.5, 1.2, 0.5), (2.4, 1.4, 0.65), (0.4, -2.0, 0.45))):
        b.ico((x, y, 0.32), (s, s * 0.8, s * 0.3), snow, jit=0.2, seed=20 + i, zmin=0.0)
    # degraus da frente: três blocos de gelo velho com veio azul aceso
    for k in range(3):
        y = -1.55 + k * 0.32
        b.box((0, y, 0.12 + k * 0.2), (2.4 - k * 0.2, 0.42, 0.24), ice if k % 2 else iceD, top=(0.97, 0.9))
        b.box((0, y - 0.215, 0.1 + k * 0.2), (1.6 - k * 0.2, 0.012, 0.04), glow)
    # assento: bloco de gelo com almofada de neve dura e a borda lascada
    b.box((0, 0.35, 1.25), (2.6, 2.2, 0.55), ice, top=(0.96, 0.95))
    b.box((0, 0.3, 1.56), (2.2, 1.7, 0.08), snow, top=(0.95, 0.95))
    b.box((0, -0.76, 1.25), (2.4, 0.012, 0.05), glow)
    # braços: lascas deitadas que crescem para a frente, com pingentes de gelo por baixo
    for sx in (-1, 1):
        x = sx * 1.32
        b.seg((x, 1.25, 1.55), (x + sx * 0.12, -0.8, 1.95), 0.42, ice, w2=0.22, d=0.5, d2=0.26)
        _shard(b, (x + sx * 0.1, -0.7, 1.8), 0.9, 0.14, iceD, lean=(sx * 0.25, -0.6), seed=40 + sx)
        for j in range(4):
            yy = -0.5 + j * 0.45
            b.cone((x + sx * 0.04, yy, 1.55 - j * 0.02), 0.07 + (j % 2) * 0.03, -(0.35 + (j * 37 % 5) * 0.06), 5, ice)
    # encosto: leque de lascas altas, a do meio a mais alta (~6 m), com veios acesos subindo pelo meio
    back_y = 1.3
    b.box((0, back_y, 2.6), (2.7, 0.6, 2.4), iceD, top=(0.86, 0.9))
    fan = [(-1.25, 3.4, -0.32), (-0.85, 4.3, -0.2), (-0.42, 5.0, -0.1), (0.0, 5.8, 0.0), (0.42, 5.0, 0.1), (0.85, 4.3, 0.2),
           (1.25, 3.4, 0.32)]
    for i, (x, h, lean) in enumerate(fan):
        _shard(b, (x, back_y + 0.08, 1.5), h, 0.34 - abs(x) * 0.08, ice if i % 2 else iceD, lean=(lean, 0.08), n=6, seed=60 + i)
    for i, (x, h, lean) in enumerate(fan[1:-1]):
        b.seg((x * 0.9, back_y - 0.3, 1.9), (x * 0.9 + lean * h * 0.5, back_y - 0.26, 1.5 + h * 0.5), 0.05, glow, d=0.02)
    # lascas menores que brotam do degrau em volta (assimétrico: mais do lado esquerdo, onde o vento bate)
    _crystal_cluster(b, (-2.1, 0.9, 0.6), 4, 1.1, ice, seed=81, up=(-0.4, 0.2, 1.0))
    _crystal_cluster(b, (2.2, 1.3, 0.6), 3, 0.8, iceD, seed=82, up=(0.4, 0.3, 1.0))
    _crystal_cluster(b, (-1.9, -1.4, 0.4), 2, 0.6, ice, seed=83, up=(-0.3, -0.3, 1.0))
    return env_single(name, coll, b)


# ================================================================ Tirano de Sal Rubro
def trono_sal(coll, name='TronoSal'):
    sand = mat('ThroneSandstone', '#8a5a44', rough=0.95)
    sandL = mat('ThroneSandstoneLight', '#a87458', rough=0.95)
    salt = mat('ThroneSalt', '#f0dcd4', rough=0.6)
    saltR = mat('ThroneSaltRed', '#d4968a', rough=0.6)
    crust = mat('ThroneSaltCrust', '#c8805e', rough=1.0)
    bone = mat('ThroneBone', '#d8ccb8')
    cloth = mat('ThroneClothFaded', '#7a3a30')
    glow = mat('ThroneSaltGlow', '#f0a090', emit=1.4)
    b = B()
    # estrado de arenito em dois degraus de blocos gastos, com crosta de sal nas juntas
    for k, (w, d, z, h) in enumerate(((5.5, 4.2, 0.0, 0.36), (4.4, 3.4, 0.36, 0.34))):
        nx = 5 if k == 0 else 4
        for i in range(nx):
            x = -w / 2 + w / nx * (i + 0.5)
            hh = h * (1.0 - 0.08 * ((i * 7 + k) % 3))
            b.box((x, 0.1 * k, z + hh / 2), (w / nx - 0.04, d, hh), sandL if (i + k) % 2 else sand, top=(0.97, 0.98))
        b.box((0, -d / 2 + 0.1 * k - 0.006, z + h * 0.15), (w * 0.92, 0.012, h * 0.2), crust)
    # degraus da frente
    for k in range(2):
        b.box((0, -1.95 + k * 0.32 + 0.1, 0.15 + k * 0.18), (2.0 - k * 0.2, 0.36, 0.2), sand if k else sandL, top=(0.97, 0.92))
    # assento de sal: bloco cristalino com faces cortadas e veio rosado aceso
    b.box((0, 0.45, 1.0), (2.6, 2.0, 0.6), salt, top=(0.94, 0.94))
    b.box((0, -0.56, 1.0), (2.3, 0.012, 0.05), glow)
    b.box((0, 0.4, 1.33), (2.0, 1.5, 0.08), cloth, top=(0.96, 0.96))                       # manta desbotada
    b.box((0, -0.36, 1.18), (1.4, 0.04, 0.32), cloth)                                       # ponta caída da manta
    # braços: pilaretes de arenito com capitel de sal e um crânio de chacal do deserto (original) em cima
    for sx in (-1, 1):
        x = sx * 1.4
        b.box((x, 0.3, 1.25), (0.5, 1.9, 1.1), sandL, top=(0.9, 0.95))
        b.box((x, 0.2, 1.86), (0.62, 2.0, 0.14), salt, top=(0.95, 0.95))
        c = (x, -0.62, 2.05)
        blob(b, c, 0.15, bone, n=8, rings=5, sq=(0.9, 1.3, 0.8))
        b.seg((c[0], c[1] - 0.12, c[2] - 0.03), (c[0], c[1] - 0.36, c[2] - 0.06), 0.1, bone, w2=0.05, d=0.08, d2=0.04)
        for ex in (-1, 1):
            blob(b, (c[0] + ex * 0.06, c[1] - 0.14, c[2] + 0.03), 0.028, crust, n=6, rings=3)
    # encosto: laje de arenito alta com o topo quebrado, cravejada de colunas de sal que rasgaram a pedra
    back_y = 1.35
    b.box((0, back_y, 2.7), (2.9, 0.62, 3.4), sand, top=(0.92, 0.95))
    b.box((-0.55, back_y, 4.6), (1.8, 0.58, 0.6), sand, top=(0.7, 0.9), shift=(-0.2, 0))      # topo quebrado (pende à esquerda)
    b.box((0.85, back_y, 4.5), (0.9, 0.56, 0.36), sandL, top=(0.5, 0.8), shift=(0.1, 0))
    for i, (x, h, lean) in enumerate(((-1.25, 2.6, -0.25), (-0.8, 3.3, -0.12), (0.8, 3.0, 0.12), (1.25, 2.2, 0.28))):   # o meio fica livre para o sol
        _shard(b, (x, back_y - 0.36, 2.2), h, 0.28, salt if i % 2 else saltR, lean=(lean, -0.1), n=6, seed=110 + i)
    # baixo-relevo do encosto: sol rachado (anel e raios curtos), aceso pelo veio de sal
    cx, cz = 0.0, 3.3
    for k in range(10):
        a = k * math.pi / 5
        b.seg((cx + math.cos(a) * 0.42, back_y - 0.33, cz + math.sin(a) * 0.42), (cx + math.cos(a) * 0.62, back_y - 0.33, cz + math.sin(a) * 0.62),
              0.07, crust, d=0.04, up=(0, 1, 0))
    b.tf(loc=(cx, back_y - 0.31, cz), rot=(90, 0, 0))   # disco de frente (eixo local z vira -Y)
    loft(b, [(0, 0, 0.0, 0.34, 0.34, 2.0), (0, 0, 0.03, 0.34, 0.34, 2.0), (0, 0, 0.05, 0.22, 0.22, 2.0)], [crust, glow], n=12)
    b.reset()
    # sal que cresceu no estrado e ossos meio enterrados
    _crystal_cluster(b, (2.3, 1.2, 0.36), 4, 0.9, salt, seed=131, up=(0.4, 0.2, 1.0))
    _crystal_cluster(b, (-2.4, -1.3, 0.2), 3, 0.7, saltR, seed=132, up=(-0.3, -0.3, 1.0))
    rnd = random.Random(140)
    for i in range(4):
        x, y = rnd.uniform(-2.6, 2.6), rnd.uniform(-2.0, -1.7)
        b.seg((x, y, 0.05), (x + rnd.uniform(-0.4, 0.4), y - rnd.uniform(0.1, 0.4), 0.08), 0.06, bone)
    # estandarte rasgado preso ao encosto, à direita
    b.seg((1.55, back_y + 0.2, 0.7), (1.62, back_y + 0.2, 5.2), 0.08, sand, d=0.08)
    b.prism([(1.62, 5.0), (2.4, 4.9), (2.32, 3.6), (2.1, 3.9), (1.95, 3.3), (1.62, 3.5)], back_y + 0.17, back_y + 0.21, cloth)
    return env_single(name, coll, b)


def build_tronos():
    """Monta os dois tronos na coleção Environment, longe do resto, aplica o mid poly e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        g = trono_gelo(c)
        g.location = (260, 0, 0)
        s = trono_sal(c)
        s.location = (272, 0, 0)
        for r in (g, s):
            midpoly(r, level=0, sharp_deg=35)
        return [g.name, s.name]
    finally:
        ROUND = old
