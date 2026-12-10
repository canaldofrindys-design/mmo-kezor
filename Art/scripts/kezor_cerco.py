# Kezor — Direção 2.0: estruturas do cerco da Fortaleza de Cinzarrubra (castle-siege.md §3.3; Models.Structure).
# Trocam as caixas procedurais das quatro estruturas, que chegam como entidades (+;S) e podem ser derrubadas:
#   CercoPortao   (0) — portão de 8 m que fecha o vão da muralha: duas folhas de tábuas escuras com cintas e cravos de ferro,
#                       argolas, dentes de ferro embaixo, a torre da Fortaleza em brasa no meio e a verga de pedra.
#   CercoEstatua  (1) — estátua guardiã de 4,2 m: guerreiro de pedra de capa e elmo fechado com olhos de brasa, as duas mãos
#                       sobre o pomo da espada cravada no pedestal, rachaduras acesas.
#   CercoTorre    (2) — torre de guarda redonda (raio 1,6 m, 7 m): fiadas de pedra, seteiras acesas, porta, ameias e braseiro.
#   CercoPedraVida(3) — Pedra da Vida: menir baixo de pedra com veios de brasa e entalhes, pedras de apoio na base.
# Requer o mesmo namespace do kezor_monsters2.py (B, mat, loft, blob, env_single, midpoly, _ember_crack).
# Orientação: o lado da frente fica em +Y no Blender (no Unity, -Z), igual às caixas procedurais que estas peças substituem.
#
# Uso no Blender:
#   exec(open(D + 'kezor_cerco.py', encoding='utf-8').read(), G)
#   G['build_cerco']()
#   G['export_v2'](['CercoPortao', 'CercoEstatua', 'CercoTorre', 'CercoPedraVida'])   # Environment/
import math, random


def _cerco_mats():
    return dict(
        stone=mat('SiegeStone', '#665a54', rough=0.95),
        stoneM=mat('SiegeStoneMid', '#524844', rough=0.95),
        stoneD=mat('SiegeStoneDark', '#3e3634', rough=0.95),
        iron=mat('SiegeIron', '#262220', rough=0.6, metal=0.5),
        ironL=mat('SiegeIronWorn', '#4a4440', rough=0.5, metal=0.55),
        wood=mat('SiegeTimber', '#3a2a22', rough=0.9),
        woodL=mat('SiegeTimberLight', '#4e3a2c', rough=0.9),
        ember=mat('SiegeEmber', '#e8682a', emit=1.6),
        core=mat('SiegeEmberCore', '#ffb070', emit=2.4),
        banner=mat('SiegeBanner', '#5a1c18'),
    )


# ================================================================ portão (0)
def cerco_portao(coll, name='CercoPortao'):
    M = _cerco_mats()
    b = B()
    # duas folhas de tábuas verticais (8 m × 5,2 m × 0,9 m), com a fresta do meio
    for sx in (-1, 1):
        for i in range(6):
            x = sx * (0.34 + i * 0.66)
            b.box((x, 0, 2.6), (0.64, 0.9, 5.2), M['wood'] if i % 2 else M['woodL'])
        # cintas de ferro de cada folha, nas duas faces, com cravos
        for z in (0.7, 2.0, 3.4, 4.6):
            for fy in (-1, 1):
                b.box((sx * 2.0, fy * 0.47, z), (3.9, 0.06, 0.24), M['iron'])
                for k in range(6):
                    blob(b, (sx * (0.35 + k * 0.66), fy * 0.51, z), 0.05, M['ironL'], n=6, rings=3)
        # diagonal de ferro (escora) na face de fora
        b.seg((sx * 0.3, 0.48, 0.9), (sx * 3.7, 0.48, 4.4), 0.2, M['iron'], d=0.05, up=(0, 1, 0))
        # argola grande
        for k in range(10):   # aro de dez gomos no plano da folha
            t0, t1 = 2 * math.pi * k / 10, 2 * math.pi * (k + 1) / 10
            b.seg((sx * 0.55 + math.cos(t0) * 0.2, 0.58, 2.3 + math.sin(t0) * 0.2),
                  (sx * 0.55 + math.cos(t1) * 0.2, 0.58, 2.3 + math.sin(t1) * 0.2), 0.05, M['ironL'], d=0.05)
        blob(b, (sx * 0.55, 0.52, 2.5), 0.07, M['iron'], n=6, rings=3)
    # dentes de ferro na base (mordem o chão) e o fecho do meio
    for i in range(12):
        x = -3.7 + i * 0.67
        b.cone((x, 0, 0.05), 0.09, -0.25, 4, M['iron'])
    b.box((0, 0.5, 2.6), (0.24, 0.12, 0.9), M['iron'])
    # torre da Fortaleza em brasa no centro da face de fora: corpo, ameias e porta
    b.box((0, 0.56, 3.35), (0.7, 0.04, 0.9), M['ember'])
    for x in (-0.26, 0.0, 0.26):
        b.box((x, 0.56, 3.9), (0.16, 0.04, 0.2), M['ember'])
    b.box((0, 0.585, 3.15), (0.22, 0.03, 0.4), M['iron'])
    # verga de pedra com pedra-chave e o batente lateral
    b.box((0, 0, 5.45), (8.4, 1.4, 0.5), M['stone'], top=(0.99, 0.96))
    b.box((0, 0, 5.55), (1.0, 1.5, 0.7), M['stoneM'], top=(0.85, 0.9))
    for sx in (-1, 1):
        b.box((sx * 4.12, 0, 2.6), (0.32, 1.3, 5.2), M['stoneD'])
    return env_single(name, coll, b)


# ================================================================ estátua guardiã (1)
def cerco_estatua(coll, name='CercoEstatua'):
    M = _cerco_mats()
    s, sm, sd = M['stone'], M['stoneM'], M['stoneD']
    b = B()
    # pedestal em dois blocos com friso e a placa da frente (+Y)
    b.box((0, 0, 0.25), (2.2, 2.2, 0.5), sd, top=(0.96, 0.96))
    b.box((0, 0, 0.62), (1.9, 1.9, 0.24), sm, top=(0.97, 0.97))
    b.box((0, 0.96, 0.3), (1.0, 0.04, 0.26), M['ember'])
    # pernas e saia de placas
    for sx in (-1, 1):
        loft(b, [(sx * 0.2, 0, 0.74, 0.17, 0.2, 2.4), (sx * 0.2, 0.02, 1.25, 0.18, 0.2, 2.4), (sx * 0.2, 0.0, 1.6, 0.2, 0.22, 2.4)], s)
        b.box((sx * 0.2, 0.06, 0.82), (0.3, 0.46, 0.16), sm)                                # pé
    loft(b, [(0, 0, 1.45, 0.42, 0.32, 2.6), (0, 0, 1.75, 0.38, 0.28, 2.6), (0, 0, 1.95, 0.36, 0.26, 2.6)], sm)
    # tronco de couraça e ombreiras largas
    loft(b, [(0, 0, 1.9, 0.36, 0.26, 2.6), (0, 0.02, 2.3, 0.44, 0.3, 2.6), (0, 0.0, 2.75, 0.5, 0.3, 2.8), (0, -0.02, 2.95, 0.36, 0.24, 2.6),
             (0, -0.02, 3.05, 0.16, 0.14, 2.2)], s)
    for sx in (-1, 1):
        loft(b, [(sx * 0.52, 0, 2.62, 0.24, 0.3, 2.4), (sx * 0.56, 0, 2.84, 0.26, 0.32, 2.4), (sx * 0.5, 0, 3.0, 0.16, 0.22, 2.3),
                 (sx * 0.46, 0, 3.06, 0.0, 0.0)], sm)
    # capa de pedra caindo pelas costas (-Y) até o pedestal
    loft(b, [(0, -0.12, 0.76, 0.6, 0.28, 2.6), (0, -0.1, 1.6, 0.56, 0.26, 2.6), (0, -0.08, 2.5, 0.54, 0.26, 2.6), (0, -0.06, 2.98, 0.42, 0.24, 2.6)],
         sd, arc=(110, 250))
    # braços dobrados para a frente, as duas mãos sobre o pomo da espada
    for sx in (-1, 1):
        b.seg((sx * 0.55, 0.0, 2.7), (sx * 0.5, 0.12, 2.2), 0.2, s, w2=0.17)
        b.seg((sx * 0.5, 0.12, 2.2), (sx * 0.12, 0.42, 2.05), 0.17, s, w2=0.15)
        blob(b, (sx * 0.09, 0.45, 2.08), 0.1, sm, n=8, rings=4)
    # espada cravada no pedestal: pomo, punho, guarda e lâmina larga até a pedra
    sy = 0.48
    blob(b, (0, sy, 2.2), 0.08, sm, n=8, rings=4)
    b.seg((0, sy, 2.15), (0, sy, 1.85), 0.08, sd)
    b.box((0, sy, 1.82), (0.7, 0.12, 0.1), sm)
    b.seg((0, sy, 1.78), (0, sy, 0.78), 0.2, s, w2=0.16, d=0.06, up=(0, 1, 0))
    b.seg((0, sy + 0.032, 1.7), (0, sy + 0.032, 0.95), 0.04, M['ember'], d=0.01, up=(0, 1, 0))   # sulco aceso
    # cabeça: elmo fechado de crista baixa e a fenda dos olhos em brasa
    loft(b, [(0, 0, 3.02, 0.16, 0.16, 2.2), (0, 0.01, 3.12, 0.2, 0.21, 2.3), (0, 0.01, 3.3, 0.21, 0.22, 2.3), (0, 0.0, 3.45, 0.18, 0.19, 2.2),
             (0, 0.0, 3.53, 0.0, 0.0)], s)
    b.box((0, 0.215, 3.28), (0.24, 0.03, 0.045), M['core'])
    b.seg((0, -0.18, 3.42), (0, 0.18, 3.5), 0.06, sm, d=0.1)
    # rachaduras acesas (a estátua já levou golpes) e lascas no pedestal
    _ember_crack(b, (0.3, 0.29, 2.9), (0.12, 0.31, 2.1), M['ember'], w=0.03, seed=7, n=5)
    _ember_crack(b, (-0.4, 0.92, 0.6), (-0.1, 0.96, 0.15), M['ember'], w=0.025, seed=8, n=3)
    b.ico((0.95, 0.85, 0.05), (0.22, 0.18, 0.12), sd, jit=0.3, seed=9, zmin=0.0)
    b.ico((-1.0, -0.7, 0.05), (0.18, 0.2, 0.1), sm, jit=0.3, seed=10, zmin=0.0)
    return env_single(name, coll, b)


# ================================================================ torre de guarda (2)
def cerco_torre(coll, name='CercoTorre'):
    M = _cerco_mats()
    b = B()
    rnd = random.Random(21)
    n = 10
    z = 0.0
    r = 1.62
    for course in range(9):   # fiadas de blocos desencontrados, afinando um pouco para cima
        h = 0.66
        off = (course % 2) * math.pi / n
        rr = r - course * 0.02
        for i in range(n):
            a = off + i * 2 * math.pi / n
            w = 2 * rr * math.tan(math.pi / n) - 0.03
            b.tf(loc=(math.cos(a) * (rr - 0.2), math.sin(a) * (rr - 0.2), z + h / 2), rot=(0, 0, math.degrees(a) + 90))
            m = M['stone'] if rnd.random() < 0.55 else (M['stoneM'] if rnd.random() < 0.7 else M['stoneD'])
            b.box((0, 0, 0), (w, 0.4, h - 0.03), m, top=(0.98, 0.98))
            b.reset()
        z += h
    b.cyl((0, 0, 0), r - 0.35, r - 0.5, z, 10, M['stoneD'])                               # miolo
    # cinta de pedra saliente e mísulas embaixo do parapeito
    b.lathe((0, 0, 2.2), [(r + 0.06, 0.0), (r + 0.08, 0.25)], 16, M['stoneD'])
    for i in range(10):
        a = i * 2 * math.pi / 10
        b.tf(loc=(math.cos(a) * (r + 0.02), math.sin(a) * (r + 0.02), z - 0.25), rot=(0, 0, math.degrees(a) + 90))
        b.box((0, 0, 0), (0.3, 0.35, 0.4), M['stoneM'], top=(1.0, 1.6), shift=(0, 0.1))
        b.reset()
    # parapeito e ameias
    b.lathe((0, 0, z), [(r + 0.22, 0.0), (r + 0.22, 0.45), (r - 0.1, 0.45), (r - 0.1, 0.0)], 16, M['stone'])
    for i in range(8):
        a = i * 2 * math.pi / 8 + 0.2
        b.tf(loc=(math.cos(a) * (r + 0.06), math.sin(a) * (r + 0.06), z + 0.75), rot=(0, 0, math.degrees(a) + 90))
        b.box((0, 0, 0), (0.62, 0.32, 0.6), M['stoneM'] if i % 2 else M['stone'], top=(0.95, 0.95))
        b.reset()
    # seteiras acesas (três alturas, desencontradas) e a porta reforçada na frente (+Y)
    for k, (zz, a0) in enumerate(((2.9, 0.4), (4.3, 1.6), (5.3, -0.9))):
        for j in range(3):
            a = a0 + j * 2 * math.pi / 3
            b.tf(loc=(math.cos(a) * (r - 0.0), math.sin(a) * (r - 0.0), zz), rot=(0, 0, math.degrees(a) + 90))
            b.box((0, 0.02, 0), (0.12, 0.06, 0.6), M['ember'])
            b.box((0, 0.0, 0.34), (0.3, 0.08, 0.08), M['stoneD'])
            b.reset()
    b.box((0, r - 0.05, 1.0), (0.95, 0.2, 2.0), M['wood'])
    loft(b, [(0, r - 0.04, 2.0, 0.48, 0.1, 2.0), (0, r - 0.04, 2.25, 0.36, 0.1, 2.0), (0, r - 0.04, 2.42, 0.0, 0.0)], M['stoneD'], n=10)
    for zz in (0.5, 1.5):
        b.box((0, r + 0.06, zz), (0.98, 0.04, 0.12), M['iron'])
    # braseiro no alto
    b.lathe((0, 0, z + 0.05), [(0.4, 0.0), (0.3, 0.3), (0.6, 0.55), (0.66, 0.7), (0.56, 0.7), (0.5, 0.6)], 10, M['iron'], caps=False)
    b.lathe((0, 0, z + 0.05), [(0.5, 0.6), (0.0, 0.66)], 10, M['ember'], caps=False)
    for i in range(4):
        a = i * math.pi / 2 + 0.4
        b.cone((math.cos(a) * 0.2, math.sin(a) * 0.2, z + 0.7), 0.16, 0.5 + (i % 2) * 0.25, 5, M['core'] if i % 2 else M['ember'])
    return env_single(name, coll, b)


# ================================================================ Pedra da Vida (3)
def cerco_pedra_vida(coll, name='CercoPedraVida'):
    M = _cerco_mats()
    b = B()
    # pedras de apoio em volta da base
    for i in range(6):
        a = i * math.pi / 3 + 0.25
        b.ico((math.cos(a) * 0.72, math.sin(a) * 0.62, 0.1), (0.28, 0.22, 0.16), M['stoneD'] if i % 2 else M['stoneM'], jit=0.25, seed=30 + i, zmin=0.0)
    # menir: loft facetado que afina e entorta um pouco para trás
    loft(b, [(0, 0, 0.0, 0.42, 0.32, 2.2), (0.02, 0.0, 0.5, 0.44, 0.33, 2.2), (0.03, -0.02, 1.1, 0.38, 0.29, 2.2),
             (0.02, -0.05, 1.6, 0.3, 0.23, 2.1), (0.0, -0.07, 1.9, 0.18, 0.15, 2.0), (-0.02, -0.08, 2.05, 0.0, 0.0)],
         [M['stoneM'], M['stone'], M['stone'], M['stoneM'], M['stone']], n=7)
    # veios de brasa que sobem pela frente (+Y) e se abrem perto do topo
    _ember_crack(b, (0.0, 0.34, 0.15), (0.02, 0.27, 1.6), M['ember'], w=0.05, seed=41, n=6)
    _ember_crack(b, (0.02, 0.29, 1.1), (0.22, 0.22, 1.55), M['ember'], w=0.035, seed=42, n=3)
    _ember_crack(b, (0.0, 0.3, 0.9), (-0.22, 0.24, 1.35), M['ember'], w=0.035, seed=43, n=3)
    # entalhes: três anéis em volta (faixas mais escuras)
    for z, rx, ry in ((0.35, 0.445, 0.335), (0.75, 0.43, 0.325)):
        loft(b, [(0.02, 0.0, z, rx, ry, 2.2), (0.02, 0.0, z + 0.06, rx, ry, 2.2)], M['stoneD'], n=7, caps=False)
    # brasa viva no topo: gema de núcleo claro
    b.gem((-0.02, -0.08, 2.15), 0.14, 0.32, M['core'], n=6)
    return env_single(name, coll, b)


def build_cerco():
    """Monta as quatro estruturas na coleção Environment, enfileiradas longe do resto, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((cerco_portao, cerco_estatua, cerco_torre, cerco_pedra_vida)):
            r = fn(c)
            r.location = (290 + i * 12, 0, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
