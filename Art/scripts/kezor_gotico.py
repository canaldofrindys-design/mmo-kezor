# Kezor — Direção 2.0: peças da camada gótica dos mapas (WorldBuilder.GothicKit.cs) feitas no Blender.
#   Mausoleu          — mausoléu do cemitério: cantaria em fiadas, contrafortes com pináculos, telhado de ardósia, porta
#                       ogival com grade e brasa por dentro, rosácea acesa, cruz de ferro, degraus e velas.
#   EstatuaCarpideira — estátua encapuzada segurando a espada de ponta para baixo, sobre pedestal com placa de bronze.
#   AnjoCemiterio     — a mesma figura com asas de pedra recolhidas (anjo do cemitério).
#   LampiaoFerro      — lampião de ferro das estradas e portais: base de pedra, poste com anéis, braço com voluta e a
#                       lanterna de seis lados acesa.
#   Sarcofago         — sarcófago das masmorras com a efígie deitada (mãos sobre a espada) e arcadas entalhadas.
# Medidas iguais às do kit procedural (o cliente mantém as luzes nos mesmos pontos). Frente -Y (Unity +Z), origem no chão.
# Requer o mesmo namespace do kezor_monsters2.py (B, mat, loft, blob, env_single, midpoly, _ember_crack).
#
# Uso no Blender:
#   exec(open(D + 'kezor_gotico.py', encoding='utf-8').read(), G)
#   G['build_gotico']()
#   G['export_v2'](GOTICO)   # Environment/
import math, random

GOTICO = ['Mausoleu', 'EstatuaCarpideira', 'AnjoCemiterio', 'LampiaoFerro', 'Sarcofago']


def _got_mats():
    return dict(
        stoneD=mat('GothStoneDark', '#4a4a50', rough=0.95),
        stone=mat('GothStone', '#6a6a70', rough=0.95),
        stoneM=mat('GothStoneMid', '#5c5c62', rough=0.95),
        stoneL=mat('GothStoneLight', '#8a8a8e', rough=0.9),
        moss=mat('GothMoss', '#4a5a3a', rough=1.0),
        slate=mat('GothSlate', '#34343c', rough=0.8),
        slateL=mat('GothSlateLight', '#44444e', rough=0.8),
        iron=mat('GothIron', '#2a2a2e', rough=0.6, metal=0.5),
        ironL=mat('GothIronLight', '#4a4a50', rough=0.5, metal=0.6),
        bronze=mat('GothBronze', '#7a5a34', rough=0.5, metal=0.5),
        coal=mat('GothCoal', '#1c1a1a', rough=1.0),
        ember=mat('GothEmber', '#e8682a', emit=1.6),
        flame=mat('GothFlame', '#ffb060', emit=2.4),
        wax=mat('GothWax', '#d8ccb0', rough=0.7),
        ruby=mat('GothRuby', '#a02a2a', emit=0.6),
        glass=mat('GothLampGlass', '#ffb460', emit=2.0),
    )


def arch_pts(w, spring, apex, n=6):
    """Contorno de arco ogival (XZ) de largura w: pés no chão, começa a curva em spring e fecha em apex."""
    r = w            # dois arcos de raio w centrados nas ombreiras opostas
    pts = [(-w / 2, 0.0), (w / 2, 0.0)]
    a_end = math.acos((w / 2) / r)          # ângulo onde os dois arcos se cruzam
    right = []
    for i in range(n + 1):
        a = a_end * i / n
        x = -w / 2 + r * math.cos(a)
        z = spring + (apex - spring) * math.sin(a) / math.sin(a_end)
        right.append((x, z))
    left = [(-x, z) for (x, z) in reversed(right[:-1])]
    return pts + right + left


def _stone_tone(M, rnd):
    r = rnd.random()
    return M['moss'] if r < 0.07 else M['stoneD'] if r < 0.3 else M['stoneM'] if r < 0.6 else M['stone']


def _candles(b, M, c, rnd, n=4):
    for i in range(n):
        a = rnd.uniform(0, 2 * math.pi); rr = rnd.uniform(0.0, 0.16)
        x, y = c[0] + math.cos(a) * rr, c[1] + math.sin(a) * rr
        h = rnd.uniform(0.12, 0.3)
        b.cyl((x, y, c[2]), 0.035, 0.032, h, 6, M['wax'])
        b.gem((x, y, c[2] + h + 0.04), 0.022, 0.07, M['flame'])
    b.cyl((c[0], c[1], c[2]), 0.2, 0.17, 0.02, 8, M['wax'])   # cera derretida


# ================================================================ mausoléu
def mausoleu(coll, name='Mausoleu'):
    M = _got_mats()
    rnd = random.Random(31)
    b = B()
    W, D = 4.0, 5.0
    b.box((0, -0.3, 0.15), (5.4, 6.8, 0.3), M['stoneD'])
    b.box((0, -0.1, 0.4), (4.8, 6.0, 0.22), M['stoneM'])
    # corpo em fiadas de cantaria: blocos de comprimentos variados, juntas desencontradas
    z = 0.51
    course = 0
    while z < 3.45:
        h = 0.58
        for (axis, L, fixed) in (('x', W, -D / 2), ('x', W, D / 2), ('y', D, -W / 2), ('y', D, W / 2)):
            t = -L / 2
            first = True
            while t < L / 2 - 0.05:
                bl = 0.45 if (first and course % 2) else rnd.uniform(0.95, 1.5)
                bl = min(bl, L / 2 - t)
                first = False
                c = t + bl / 2
                t += bl
                inset = rnd.uniform(-0.012, 0.012)
                if axis == 'x':
                    b.box((c, fixed + (inset if fixed > 0 else -inset), z + h / 2), (bl - 0.025, 0.12, h - 0.025), _stone_tone(M, rnd))
                else:
                    b.box((fixed + (inset if fixed > 0 else -inset), c, z + h / 2), (0.12, bl - 0.025, h - 0.025), _stone_tone(M, rnd))
        z += 0.6
        course += 1
    b.box((0, 0, 1.98), (W - 0.1, D - 0.1, 2.95), M['stoneD'])                     # miolo (juntas escuras)
    # cornija
    b.box((0, 0, 3.52), (W + 0.3, D + 0.3, 0.16), M['stoneL'], top=(1.0, 1.0))
    b.box((0, 0, 3.4), (W + 0.18, D + 0.18, 0.1), M['stone'])
    # contrafortes com pináculos nos quatro cantos
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx * 2.05, sy * 2.55
            b.box((px, py, 1.0), (0.66, 0.66, 1.6), M['stoneD'], top=(0.92, 0.92))
            b.box((px, py, 2.6), (0.58, 0.58, 1.6), M['stoneM'], top=(0.9, 0.9))
            b.box((px, py, 3.62), (0.66, 0.66, 0.2), M['stoneL'])
            b.cyl((px, py, 3.72), 0.3, 0.24, 0.5, 4, M['stone'], rot0=math.pi / 4)
            b.cone((px, py, 4.22), 0.22, 0.9, 4, M['stoneL'], rot0=math.pi / 4)
            for k in range(4):   # crochês do pináculo
                a = math.pi / 4 + k * math.pi / 2
                b.seg((px + math.cos(a) * 0.12, py + math.sin(a) * 0.12, 4.45), (px + math.cos(a) * 0.2, py + math.sin(a) * 0.2, 4.6),
                      0.05, M['stoneL'], w2=0.02)
            b.gem((px, py, 5.18), 0.06, 0.16, M['iron'])
    # telhado de ardósia: duas águas com cumeeira ao longo de Y e fiadas de telhas
    b.tf(loc=(0, 0, 3.6), rot=(0, 0, 90))
    b.roof((0, 0, 0), 5.6, 4.6, 2.5, M['slate'], mg=M['stone'])
    for k in range(6):
        zz = 0.3 + k * 0.38
        dd = 2.3 * (1 - zz / 2.5)
        for s in (-1, 1):
            b.seg((-2.8, s * dd, zz), (2.8, s * dd, zz), 0.03, M['slateL'], d=0.05, up=(0, s * 0.6, 1))
    b.reset()
    b.box((0, 0, 6.12), (0.16, 5.7, 0.08), M['iron'])
    for i in range(-4, 5):
        b.cone((0, i * 0.62, 6.15), 0.04, 0.26, 4, M['iron'])
    # frontão: gablete de pedra na frente com a cruz de ferro
    b.tf(loc=(0, -2.5, 0))
    b.prism([(-2.15, 3.6), (2.15, 3.6), (0, 6.15)], -0.12, 0.0, M['stone'])
    b.prism([(-2.3, 3.55), (-2.15, 3.55), (0, 6.25), (0, 6.42)], -0.18, 0.02, M['stoneL'])
    b.prism([(2.3, 3.55), (2.15, 3.55), (0, 6.25), (0, 6.42)], -0.18, 0.02, M['stoneL'])
    b.reset()
    b.box((0, -2.55, 6.85), (0.1, 0.1, 1.1), M['iron'])
    b.box((0, -2.55, 7.05), (0.62, 0.1, 0.1), M['iron'])
    blob(b, (0, -2.55, 7.05), 0.08, M['iron'], n=8, rings=4)
    # rosácea acesa no frontão
    b.tf(loc=(0, -2.64, 4.55), rot=(90, 0, 0))
    b.cyl((0, 0, 0), 0.55, 0.55, 0.06, 14, M['stoneL'])
    b.cyl((0, 0, -0.02), 0.42, 0.42, 0.04, 14, M['ember'])
    for k in range(8):
        a = 2 * math.pi * k / 8
        b.seg((0, 0, -0.04), (math.cos(a) * 0.42, math.sin(a) * 0.42, -0.04), 0.035, M['iron'], d=0.03)
    b.reset()
    b.gem((0, -2.74, 4.55), 0.08, 0.14, M['ruby'])
    # porta ogival: moldura em aduelas, fundo escuro, brasa por dentro e a grade
    b.tf(loc=(0, -2.5, 0.51))
    outer = arch_pts(1.7, 1.75, 2.75, 6)
    b.prism(outer, -0.16, 0.0, M['stoneL'])
    inner = arch_pts(1.25, 1.55, 2.35, 6)
    b.prism(inner, -0.17, -0.1, M['coal'])
    glow = arch_pts(0.95, 1.2, 1.9, 5)
    b.prism(glow, -0.175, -0.165, M['ember'])
    for i in range(6):
        x = -0.5 + i * 0.2
        top = 2.2 - abs(x) * 0.9
        b.seg((x, -0.2, 0.0), (x, -0.2, top), 0.035, M['iron'], d=0.035)
        b.cone((x, -0.2, top), 0.035, 0.12, 4, M['iron'])
    for zz in (0.5, 1.35):
        b.seg((-0.6, -0.2, zz), (0.6, -0.2, zz), 0.05, M['iron'], d=0.04)
    blob(b, (0.28, -0.24, 1.0), 0.05, M['bronze'], n=8, rings=4)   # cadeado
    b.reset()
    # degraus gastos e as velas na entrada
    b.box((0, -3.0, 0.32), (2.0, 0.5, 0.18), M['stone'], top=(0.98, 0.96))
    b.box((0, -3.35, 0.12), (2.2, 0.7, 0.24), M['stoneM'], top=(0.98, 0.96))
    for s in (-1, 1):
        _candles(b, M, (s * 1.4, -3.4, 0.24), rnd, 5)
    # musgo e manchas escorridas nas paredes
    for i in range(10):
        side = rnd.choice((-1, 1))
        if rnd.random() < 0.5:
            b.ico((side * (W / 2 + 0.06), rnd.uniform(-2, 2), rnd.uniform(0.6, 1.4)), (0.04, rnd.uniform(0.2, 0.5), rnd.uniform(0.1, 0.3)),
                  M['moss'], jit=0.3, seed=i)
        else:
            b.ico((rnd.uniform(-1.6, 1.6), side * (D / 2 + 0.06), rnd.uniform(0.6, 1.2)), (rnd.uniform(0.2, 0.5), 0.04, rnd.uniform(0.1, 0.3)),
                  M['moss'], jit=0.3, seed=i + 20)
    return env_single(name, coll, b)


# ================================================================ estátuas
def _carpideira(b, M, wings):
    """Figura encapuzada sobre o pedestal (frente -Y), mãos no pomo da espada de ponta para baixo."""
    c, cd, cdd = M['stoneL'], M['stone'], M['stoneD']
    b.box((0, 0, 0.3), (1.4, 1.4, 0.6), M['stoneD'], top=(0.96, 0.96))
    b.box((0, 0, 0.66), (1.5, 1.5, 0.12), M['stoneM'])
    b.box((0, 0, 0.83), (1.1, 1.1, 0.22), cd, top=(0.96, 0.96))
    b.box((0, -0.705, 0.36), (0.7, 0.02, 0.14), M['bronze'])                  # placa
    b.box((0, -0.716, 0.36), (0.5, 0.01, 0.02), M['coal'])
    # manto: do chão do pedestal aos ombros, alargando na barra
    loft(b, [(0, 0.02, 0.94, 0.5, 0.44, 2.4), (0, 0.02, 1.02, 0.47, 0.41, 2.4), (0, 0.02, 1.5, 0.36, 0.3, 2.5),
             (0, 0.03, 2.05, 0.3, 0.24, 2.6), (0, 0.04, 2.38, 0.3, 0.2, 2.8), (0, 0.05, 2.5, 0.2, 0.16, 2.4)],
         [cd, c, c, c, c], n=16)
    for k in range(7):   # pregas fundas do manto
        a = math.radians(-70 + k * 23)
        x0, y0 = math.sin(a) * 0.46, -math.cos(a) * 0.4 + 0.02
        x1, y1 = math.sin(a) * 0.31, -math.cos(a) * 0.25 + 0.03
        b.seg((x0, y0, 0.96), (x1, y1, 2.0), 0.07, cd, w2=0.035, d=0.04, up=(math.sin(a), -math.cos(a), 0))
    # capuz: cúpula com a abertura do rosto na frente e o rosto em sombra
    hood = [(0, 0.04, 2.36, 0.25, 0.25, 2.3), (0, 0.02, 2.55, 0.24, 0.25, 2.3), (0, 0.03, 2.72, 0.2, 0.22, 2.2),
            (0, 0.06, 2.84, 0.12, 0.14, 2.1), (0, 0.09, 2.9, 0.0, 0.0)]
    loft(b, hood, c, n=14, arc=(32, 328))
    loft(b, [(0, 0.05, 2.36, 0.23, 0.23, 2.3), (0, 0.035, 2.55, 0.22, 0.23, 2.3), (0, 0.045, 2.72, 0.18, 0.2, 2.2),
             (0, 0.07, 2.83, 0.1, 0.12, 2.1), (0, 0.09, 2.88, 0.0, 0.0)], M['coal'], n=14, arc=(-40, 40))   # fundo do capuz
    blob(b, (0, -0.12, 2.56), 0.1, cdd, n=10, rings=5, sq=(0.85, 0.5, 1.1))         # rosto apagado pelo tempo
    blob(b, (0, -0.15, 2.5), 0.05, cdd, n=8, rings=4, sq=(1, 0.6, 0.8))              # queixo
    # braços dobrados até o pomo (mangas largas) e as mãos sobrepostas
    for s in (-1, 1):
        b.seg((s * 0.3, -0.02, 2.3), (s * 0.18, -0.24, 1.96), 0.16, c, w2=0.14, d=0.18, up=(0, -1, 0))
        b.seg((s * 0.18, -0.24, 1.96), (s * 0.06, -0.38, 2.06), 0.14, c, w2=0.16, d=0.17, up=(0, -1, 0))
    blob(b, (0, -0.43, 2.12), 0.08, cd, n=10, rings=5, sq=(1.3, 0.8, 0.7))
    # espada: pomo com rubi, guarda, lâmina até o pedestal
    b.gem((0, -0.43, 2.26), 0.05, 0.12, M['ruby'])
    b.seg((0, -0.43, 2.18), (0, -0.43, 2.0), 0.05, M['iron'], d=0.05)
    b.box((0, -0.43, 1.98), (0.56, 0.08, 0.07), M['iron'], top=(0.85, 1))
    b.seg((0, -0.43, 1.95), (0, -0.43, 1.05), 0.1, M['ironL'], w2=0.06, d=0.03, d2=0.02, up=(0, 1, 0))
    b.seg((0, -0.43, 1.05), (0, -0.43, 0.95), 0.06, M['ironL'], w2=0.01, d=0.02, d2=0.01, up=(0, 1, 0))
    # musgo na base e lascas
    for i, (x, y) in enumerate(((0.4, -0.45), (-0.45, 0.3), (0.2, 0.5))):
        b.ico((x, y, 0.96), (0.14, 0.12, 0.05), M['moss'], jit=0.3, seed=40 + i)
    if not wings:
        return
    # asas recolhidas: placas de pedra em três camadas (rêmiges, coberteiras e escápulas), viradas para trás, com as pontas
    # das penas recortadas na borda de baixo e sulcos entre as penas
    wing = [(0.0, 0.0), (0.18, 0.42), (0.42, 0.66), (0.62, 0.6), (0.74, 0.36), (0.72, -0.2), (0.66, -0.75), (0.56, -1.32),
            (0.47, -1.05), (0.4, -1.24), (0.31, -0.96), (0.23, -1.1), (0.14, -0.84), (0.06, -0.92), (0.0, -0.5)]
    for s in (-1, 1):
        b.tf(loc=(s * 0.15, 0.24, 2.3), rot=(0, 0, s * 32))
        for layer, (k, dz, y0, m) in enumerate(((1.0, 0.0, 0.0, cd), (0.72, 0.2, -0.05, c), (0.45, 0.38, -0.1, c))):
            pts = [(s * x * k, z * k + dz) for (x, z) in wing]
            if s < 0:
                pts = list(reversed(pts))
            b.prism(pts, y0, y0 + 0.07, m, mside=cdd if layer == 0 else cd)
        for i in range(6):   # sulcos das rêmiges
            x = 0.12 + i * 0.1
            b.seg((s * x, -0.004, 0.25 - i * 0.02), (s * (x + 0.02), -0.004, -0.75 - (0.25 if i % 2 else 0.0)), 0.016, cdd, d=0.01)
        b.reset()


def estatua_carpideira(coll, name='EstatuaCarpideira'):
    M = _got_mats()
    b = B()
    _carpideira(b, M, wings=False)
    return env_single(name, coll, b)


def anjo_cemiterio(coll, name='AnjoCemiterio'):
    M = _got_mats()
    b = B()
    _carpideira(b, M, wings=True)
    return env_single(name, coll, b)


# ================================================================ lampião
def lampiao_ferro(coll, name='LampiaoFerro'):
    M = _got_mats()
    b = B()
    b.box((0, 0, 0.15), (0.62, 0.62, 0.3), M['stoneD'], top=(0.94, 0.94))
    b.box((0, 0, 0.38), (0.44, 0.44, 0.18), M['stone'], top=(0.9, 0.9))
    # poste torneado
    b.lathe((0, 0, 0.46), [(0.11, 0.0), (0.11, 0.08), (0.07, 0.14), (0.06, 0.6), (0.075, 0.64), (0.075, 0.7), (0.055, 0.74),
                           (0.05, 2.4), (0.065, 2.44), (0.065, 2.5), (0.048, 2.54), (0.045, 3.2), (0.0, 3.2)], 8, M['iron'])
    for zz in (1.1, 2.96):
        b.cyl((0, 0, zz), 0.1, 0.1, 0.1, 8, M['bronze'])
    b.cyl((0, 0, 3.66), 0.08, 0.08, 0.06, 8, M['ironL'])
    b.cone((0, 0, 3.7), 0.06, 0.4, 6, M['iron'])
    blob(b, (0, 0, 3.78), 0.06, M['iron'], n=8, rings=4)
    # braço para a frente (-Y) com voluta por baixo e o gancho
    b.seg((0, 0.0, 3.45), (0, -0.98, 3.45), 0.055, M['iron'], d=0.055)
    blob(b, (0, -0.98, 3.45), 0.05, M['iron'], n=8, rings=4)
    pts = []
    for i in range(10):
        t = i / 9
        a = math.pi * 0.5 + t * math.pi * 1.6
        r = 0.32 * (1 - t * 0.6)
        pts.append((0, -0.36 + math.cos(a) * r, 3.2 + math.sin(a) * r * 0.75))
    for p0, p1 in zip(pts[:-1], pts[1:]):
        b.seg(p0, p1, 0.03, M['iron'], d=0.03)
    b.seg((0, -0.04, 3.05), (0, -0.62, 3.43), 0.035, M['iron'], d=0.035)          # mão-francesa
    b.seg((0, -0.88, 3.45), (0, -0.88, 3.1), 0.025, M['iron'], d=0.025)           # haste
    # lanterna de seis lados: teto em cone, gaiola, vidro aceso, chama
    lz, ly = 2.78, -0.88
    b.cone((0, ly, lz + 0.25), 0.26, 0.26, 6, M['iron'])
    b.cyl((0, ly, lz + 0.22), 0.27, 0.27, 0.04, 6, M['ironL'])
    b.gem((0, ly, lz + 0.56), 0.05, 0.12, M['iron'])
    blob(b, (0, ly, lz + 0.62), 0.035, M['iron'], n=6, rings=3)
    b.cyl((0, ly, lz - 0.2), 0.17, 0.17, 0.4, 6, M['glass'])
    for k in range(6):
        a = math.pi / 6 + k * math.pi / 3
        px, py = math.cos(a) * 0.19, ly + math.sin(a) * 0.19
        b.seg((px, py, lz - 0.24), (px, py, lz + 0.23), 0.03, M['iron'], d=0.03)
    b.cyl((0, ly, lz - 0.28), 0.22, 0.2, 0.08, 6, M['iron'])
    b.cone((0, ly, lz - 0.36), 0.1, -0.12, 6, M['iron'])
    b.gem((0, ly, lz - 0.02), 0.06, 0.16, M['flame'])
    return env_single(name, coll, b)


# ================================================================ sarcófago
def sarcofago(coll, name='Sarcofago'):
    M = _got_mats()
    rnd = random.Random(77)
    b = B()
    b.box((0, 0, 0.1), (1.3, 2.5, 0.2), M['stoneD'], top=(0.97, 0.98))
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((sx * 0.5, sy * 1.06, 0.3), (0.18, 0.18, 0.22), M['stoneM'])      # pés em garra
            blob(b, (sx * 0.52, sy * 1.08, 0.26), 0.08, M['stoneD'], n=8, rings=4, sq=(1, 1, 0.6))
    b.box((0, 0, 0.6), (1.05, 2.2, 0.7), M['stone'], top=(1.02, 1.01))
    # arcadas entalhadas nas laterais (ogivas rasas) e nas cabeceiras
    for s in (-1, 1):
        for i in range(-2, 3):
            b.tf(loc=(s * 0.53, i * 0.42, 0.32), rot=(0, 0, 90))
            b.prism(arch_pts(0.3, 0.26, 0.44, 4), -0.012 * s, 0.006 * s, M['stoneD'])
            b.reset()
            b.box((s * 0.535, i * 0.42 + 0.21, 0.6), (0.03, 0.05, 0.5), M['stoneL'])
    for s in (-1, 1):
        b.tf(loc=(0, s * 1.11, 0.32))
        b.prism(arch_pts(0.5, 0.25, 0.46, 4), -0.006, 0.012, M['stoneD'])
        b.reset()
    # tampa com moldura
    b.box((0, 0, 0.99), (1.18, 2.34, 0.12), M['stoneL'], top=(0.97, 0.98))
    b.box((0, 0, 1.07), (1.06, 2.2, 0.06), M['stone'])
    # efígie deitada: cabeça para a frente (-Y), travesseiro, manto, mãos sobre a espada
    b.box((0, -0.82, 1.15), (0.5, 0.32, 0.1), M['stoneL'], top=(0.9, 0.9))
    blob(b, (0, -0.8, 1.27), 0.13, M['stoneL'], n=10, rings=6, sq=(0.9, 1.05, 0.85))
    loft(b, [(0, -0.83, 1.33, 0.12, 0.13, 2.2), (0, -0.83, 1.38, 0.09, 0.1, 2.2), (0, -0.8, 1.4, 0.0, 0.0)], M['stone'], n=10)   # capuz
    b.tf(loc=(0, -0.62, 1.12), rot=(-90, 0, 0))
    loft(b, [(0, 0, 0.0, 0.2, 0.08, 2.4), (0, 0, 0.3, 0.24, 0.1, 2.5), (0, 0, 0.75, 0.2, 0.09, 2.4), (0, 0, 1.2, 0.16, 0.075, 2.4),
             (0, 0, 1.45, 0.14, 0.06, 2.3)], M['stoneL'], n=12)
    b.reset()
    for s in (-1, 1):   # pés
        blob(b, (s * 0.07, 0.86, 1.18), 0.06, M['stoneL'], n=8, rings=4, sq=(0.8, 0.6, 1.2))
    for s in (-1, 1):   # braços e mãos cruzados
        b.seg((s * 0.2, -0.5, 1.22), (s * 0.06, -0.25, 1.28), 0.07, M['stoneL'], d=0.06)
    blob(b, (0, -0.25, 1.3), 0.06, M['stoneL'], n=8, rings=4, sq=(1.3, 1, 0.6))
    b.seg((0, -0.32, 1.31), (0, 0.55, 1.26), 0.06, M['bronze'], w2=0.03, d=0.02, up=(0, 0, 1))      # espada de bronze
    b.box((0, -0.24, 1.31), (0.22, 0.04, 0.03), M['bronze'])
    # rachas e musgo
    b.seg((0.53, 0.6, 0.85), (0.535, 0.9, 0.5), 0.02, M['coal'], d=0.01, up=(1, 0, 0))
    for i in range(3):
        b.ico((rnd.uniform(-0.5, 0.5), rnd.choice((-1.1, 1.1)), 0.22), (0.15, 0.1, 0.05), M['moss'], jit=0.3, seed=80 + i)
    return env_single(name, coll, b)


def build_gotico():
    """Monta as cinco peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((mausoleu, estatua_carpideira, anjo_cemiterio, lampiao_ferro, sarcofago)):
            r = fn(c)
            r.location = (480 + i * 8, 0, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
