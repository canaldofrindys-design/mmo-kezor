# Kezor — Direção 2.0: muretas, degraus e estandartes dos mapas de evento (WorldBuilder.Arena/Vigil/Dunes.cs).
#   BlocoMureta         — bloco da mureta do fosso da Arena: 0,9 (X, espessura) × 3,3 (Y, comprimento) × 1,2 m (Z),
#                         três pedras em fiada, capa chanfrada saliente e a lua do crepúsculo entalhada nas duas faces.
#   BlocoMuretaRachado  — o mesmo bloco lascado num canto, com rachadura, musgo e lasca caída.
#   DegrauArena         — assento da arquibancada: 1,5 (X) × 2,3 (Y) × 1,0 m (Z), corpo em fiadas, laje com borda gasta.
#   EstandarteArena     — mastro de ferro de 5 m sobre base de pedra, travessa, pano carmim com a lua de bronze e barra
#                         rasgada em V; o pano fica de frente para -Y (Unity +Z).
#   BlocoMuroBaixo      — bloco da muralha baixa (Vigília, ruínas das Dunas): 2,0 (X) × 1,2 (Y) × 2,0 m (Z), fiadas
#                         desencontradas e o topo quebrado. O cliente estica a altura pela matriz e tinge por mapa.
# Pedra cinza neutra: o cliente multiplica pela cor do mapa (StaticBatch). Requer o namespace do kezor_gotico.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_muretas.py', encoding='utf-8').read(), G)
#   G['build_muretas']()
#   G['export_v2'](MURETAS)   # Environment/
import math, random

MURETAS = ['BlocoMureta', 'BlocoMuretaRachado', 'DegrauArena', 'EstandarteArena', 'BlocoMuroBaixo']


def _mu_mats():
    M = _got_mats()
    M.update(
        cloth=mat('ArenaBannerCape', '#6a2020', rough=0.9),     # 'Cape': dobras do passe de forma
        clothD=mat('ArenaBannerDark', '#4a1616', rough=0.9),
        gold=mat('ArenaBannerGold', '#b8893a', rough=0.45, metal=0.6),
        dusk=mat('ArenaDuskGlow', '#f07a30', emit=0.9),
    )
    return M


def _crescent(b, m, cx, cz, r, y, face):
    """Lua crescente entalhada (prisma fino) no plano XZ em y; face = -1 olha para -Y, +1 para +Y."""
    pts = []
    for i in range(9):
        a = math.radians(-120 + 240 * i / 8)
        pts.append((cx + math.cos(a) * r, cz + math.sin(a) * r))
    for i in range(8, -1, -1):
        a = math.radians(-100 + 200 * i / 8)
        pts.append((cx + math.cos(a) * r * 0.72 + r * 0.32, cz + math.sin(a) * r * 0.78))
    y0, y1 = (y - 0.012, y + 0.006) if face < 0 else (y - 0.006, y + 0.012)
    b.prism(pts, y0, y1, m)


def _mureta_luas(b, M, cracked):
    """As luas ficam nas faces ±X (dentro e fora do fosso): prisma no plano YZ."""
    m = M['dusk'] if not cracked else M['ember']
    for s in (-1, 1):
        b.tf(loc=(s * 0.455, 0.0, 0.0), rot=(0, 0, 90 * s))
        _crescent(b, m, 0.0, 0.56, 0.26, 0.0, -1)
        b.reset()


def bloco_mureta(coll, name='BlocoMureta', cracked=False):
    M = _mu_mats(); b = B(); rnd = random.Random(11 if not cracked else 12)
    T, L = 0.9, 3.3
    n = 3
    for i in range(n):
        y = -L / 2 + (i + 0.5) * L / n
        ln = L / n - 0.04
        if cracked and i == 2:
            b.box((0, y - 0.08, 0.5), (T - 0.02, ln - 0.16, 1.0), _stone_tone(M, rnd), top=(0.96, 0.86))
            b.ico((0.24, y + 0.4, 0.86), (0.2, 0.18, 0.2), M['stoneM'], jit=0.35, seed=7)
            continue
        b.box((rnd.uniform(-0.015, 0.015), y, 0.5), (T, ln, 1.0), _stone_tone(M, rnd), top=(0.97, 0.99))
    cap_len = L - (0.62 if cracked else 0.0)
    cy = -0.31 if cracked else 0.0
    b.box((0, cy, 1.04), (T + 0.16, cap_len, 0.1), M['stoneL'])
    b.box((0, cy, 1.13), (T + 0.04, cap_len - 0.06, 0.1), M['stone'], top=(0.82, 0.98))
    _mureta_luas(b, M, cracked)
    if cracked:
        b.seg((T / 2 + 0.01, -0.1, 0.95), (T / 2 + 0.01, 0.12, 0.55), 0.035, M['coal'], d=0.012, up=(1, 0, 0))
        b.seg((T / 2 + 0.01, 0.12, 0.55), (T / 2 + 0.01, 0.02, 0.2), 0.03, M['coal'], d=0.012, up=(1, 0, 0))
        for k in range(4):
            b.ico(((-1) ** k * (T / 2), rnd.uniform(-1.4, 1.0), 0.06), (0.14, 0.24, 0.09), M['moss'], jit=0.3, seed=20 + k)
        b.tf(loc=(0.78, 1.25, 0.0), rot=(10, 8, 30))
        b.box((0, 0, 0.12), (0.34, 0.42, 0.24), M['stoneM'])
        b.reset()
    else:
        for k in range(2):
            b.ico(((-1) ** k * (T / 2), rnd.uniform(-1.4, 1.4), 0.05), (0.1, 0.2, 0.06), M['moss'], jit=0.3, seed=40 + k)
    return env_single(name, coll, b)


def bloco_mureta_rachado(coll):
    return bloco_mureta(coll, 'BlocoMuretaRachado', cracked=True)


def degrau_arena(coll, name='DegrauArena'):
    M = _mu_mats(); b = B(); rnd = random.Random(21)
    W, L, H = 1.5, 2.3, 1.0
    # corpo em duas fiadas desencontradas
    for row, (z0, z1) in enumerate(((0.0, 0.46), (0.46, 0.88))):
        cuts = [-L / 2, -0.25 + row * 0.5, L / 2] if row == 0 else [-L / 2, 0.45 - row * 0.2, L / 2]
        for a, c in zip(cuts[:-1], cuts[1:]):
            b.box((rnd.uniform(-0.01, 0.01), (a + c) / 2, (z0 + z1) / 2), (W - row * 0.02, c - a - 0.03, z1 - z0 - 0.02), _stone_tone(M, rnd))
    # laje do assento: borda da frente (-X, para o fosso) gasta e arredondada
    b.box((0.03, 0, 0.93), (W + 0.06, L - 0.02, 0.1), M['stoneL'], top=(0.98, 0.99))
    b.tf(loc=(-W / 2, 0, 0.93), rot=(90, 0, 0))
    b.cyl((0, 0, -L / 2 + 0.01), 0.055, 0.055, L - 0.02, 6, M['stoneL'])
    b.reset()
    # desgaste: marcas de assento e um número entalhado em brasa fraca
    for y in (-0.6, 0.55):
        b.box((0.05, y, 0.985), (0.7, 0.5, 0.012), M['stoneM'])
    b.box((-W / 2 - 0.005, 0.0, 0.62), (0.012, 0.05, 0.2), M['ember'])
    b.box((-W / 2 - 0.005, 0.08, 0.62), (0.012, 0.05, 0.2), M['ember'])
    b.ico((W / 2 - 0.1, L / 2 - 0.2, 0.05), (0.14, 0.2, 0.07), M['moss'], jit=0.3, seed=3)
    return env_single(name, coll, b)


def _slab(b, pts, m, t=0.02):
    """Placa fechada (pano com espessura t em +Y) a partir de um contorno de 3 ou 4 pontos: as duas faces aparecem no Unity."""
    n = len(pts)
    back = [(x, y + t, z) for (x, y, z) in pts]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, n + i, n + j, j))
    b.poly(list(pts) + back, faces, m)


def estandarte_arena(coll, name='EstandarteArena'):
    M = _mu_mats(); b = B(); rnd = random.Random(31)
    # base de pedra em dois degraus
    b.box((0, 0, 0.12), (0.8, 0.8, 0.24), M['stoneD'], top=(0.92, 0.92))
    b.box((0, 0, 0.32), (0.52, 0.52, 0.18), M['stone'], top=(0.9, 0.9))
    # mastro de ferro com anéis e ponta
    b.cyl((0, 0, 0.4), 0.075, 0.06, 4.7, 8, M['iron'])
    for z in (0.5, 2.1, 4.2):
        b.cyl((0, 0, z), 0.095, 0.095, 0.07, 8, M['ironL'])
    b.gem((0, 0, 5.22), 0.09, 0.32, M['gold'], n=6)
    b.cyl((0, 0, 5.06), 0.1, 0.06, 0.06, 8, M['gold'])
    # travessa com pontas
    b.seg((-0.78, -0.07, 4.85), (0.78, -0.07, 4.85), 0.06, M['iron'], d=0.06)
    for s in (-1, 1):
        b.gem((s * 0.84, -0.07, 4.85), 0.05, 0.14, M['gold'], n=6)
    # pano: plano XZ na frente do mastro, com dobras (loft vertical), barra rasgada em V
    top, bot, hw = 4.8, 2.4, 0.65
    rows = 7
    for i in range(rows):
        z0 = top - (top - bot) * i / rows
        z1 = top - (top - bot) * (i + 1) / rows
        cols = 6
        for j in range(cols):
            x0 = -hw + 2 * hw * j / cols
            x1 = -hw + 2 * hw * (j + 1) / cols
            def yv(x, z):
                return -0.12 - 0.035 * math.sin((x + hw) / (2 * hw) * math.pi * 3) - 0.02 * (top - z)
            pts = [(x0, yv(x0, z0), z0), (x1, yv(x1, z0), z0), (x1, yv(x1, z1), z1), (x0, yv(x0, z1), z1)]
            mm = M['clothD'] if j in (0, cols - 1) else M['cloth']
            _slab(b, pts, mm)
    # barra em V: duas pontas
    zb = bot
    def yb(x, z):
        return -0.12 - 0.035 * math.sin((x + hw) / (2 * hw) * math.pi * 3) - 0.02 * (top - z)
    for (xa, xb, xt) in ((-hw, 0.0, -hw * 0.55), (0.0, hw, hw * 0.5)):
        zt = zb - 0.55 + rnd.uniform(-0.05, 0.05)
        pts = [(xa, yb(xa, zb), zb), (xb, yb(xb, zb), zb), (xt, yb(xt, zt), zt)]
        _slab(b, pts, M['cloth'])
    # orla dourada no alto e a lua de bronze no meio do pano
    b.seg((-hw, -0.1, top - 0.04), (hw, -0.1, top - 0.04), 0.08, M['gold'], d=0.03, up=(0, 1, 0))
    for s in (-1, 1):
        b.seg((s * hw, -0.12, top), (s * hw, yb(s * hw, bot) - 0.005, bot), 0.05, M['gold'], d=0.02, up=(1, 0, 0))
    _crescent(b, M['gold'], 0.0, 3.8, 0.3, -0.2, -1)
    b.box((0.0, -0.195, 3.8), (0.5, 0.012, 0.5), M['clothD'])   # fundo escuro atrás da lua
    b.gem((0.0, -0.21, 3.15), 0.07, 0.14, M['dusk'], n=6)
    return env_single(name, coll, b)


def bloco_muro_baixo(coll, name='BlocoMuroBaixo'):
    M = _mu_mats(); b = B(); rnd = random.Random(41)
    L, T, H = 2.0, 1.2, 2.0
    z = 0.0
    heights = (0.42, 0.4, 0.38, 0.4)
    for row, h in enumerate(heights + (0.4,)):
        last = row == len(heights)
        off = 0.33 if row % 2 else 0.0
        xs = [-L / 2] + [x for x in (-L / 2 + 0.66 + off, -L / 2 + 1.33 + off) if x < L / 2 - 0.1] + [L / 2]
        for a, c in zip(xs[:-1], xs[1:]):
            hh = h if not last else h * rnd.uniform(0.35, 1.0)
            if last and rnd.random() < 0.3:
                continue
            b.box(((a + c) / 2, rnd.uniform(-0.02, 0.02), z + hh / 2), (c - a - 0.03, T - row * 0.015, hh - 0.025), _stone_tone(M, rnd),
                  top=(0.97, 0.97) if not last else (0.88, 0.9))
        if not last:
            z += h
    # pedras soltas no topo e no pé, musgo nas juntas baixas
    for k in range(3):
        b.ico((rnd.uniform(-0.8, 0.8), rnd.uniform(-0.3, 0.3), z + 0.06), (0.16, 0.14, 0.1), _stone_tone(M, rnd), jit=0.35, seed=60 + k)
    for k in range(3):
        b.ico((rnd.uniform(-0.9, 0.9), (-1) ** k * (T / 2 + 0.12), 0.07), (0.2, 0.16, 0.1), M['stoneM'], jit=0.35, seed=70 + k)
    for k in range(3):
        b.ico((rnd.uniform(-0.9, 0.9), (-1) ** k * (T / 2), 0.05), (0.18, 0.08, 0.07), M['moss'], jit=0.3, seed=80 + k)
    return env_single(name, coll, b)


def build_muretas():
    """Monta as cinco peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (bloco_mureta, bloco_mureta_rachado, degrau_arena, estandarte_arena, bloco_muro_baixo)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 5, 36, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
