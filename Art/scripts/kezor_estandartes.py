# Kezor — Direção 2.0: os três estandartes de aura do Comandante do Estandarte (Models.Banner, kind 1/2/3).
#   EstandarteFuria   — fúria (dano): pano carmim com a chama, gema acesa laranja-vermelha.
#   EstandarteMuralha — muralha (defesa): pano azul-aço com a torre, gema acesa azul.
#   EstandarteVento   — vento (velocidade): pano verde-musgo com o redemoinho, gema acesa verde.
# Mastro de 3,2 m fincado num pé de três garras, travessa com pontas, pano de 0,7 × 1,1 m com orla dourada, franja e barra
# em ponta, o emblema aceso no meio e a gema no topo. O anel do raio continua procedural (o raio vem do servidor).
# Requer o namespace do kezor_gotico.py. Origem no chão, frente -Y (o pano fica de frente para a câmera).
#
# Uso no Blender:
#   exec(open(D + 'kezor_estandartes.py', encoding='utf-8').read(), G)
#   G['build_estandartes']()
#   G['export_v2'](ESTANDARTES)   # Environment/
import math, random

ESTANDARTES = ['EstandarteFuria', 'EstandarteMuralha', 'EstandarteVento']


def _plate(b, pts, m, t=0.018):
    """Placa fechada com espessura t em +Y a partir de um contorno (as duas faces aparecem no Unity)."""
    n = len(pts)
    back = [(x, y + t, z) for (x, y, z) in pts]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, n + i, n + j, j))
    b.poly(list(pts) + back, faces, m)


def _emblem_flame(b, m, z, y):
    b.prism([(0, z + 0.2), (0.06, z + 0.06), (0.11, z + 0.1), (0.1, z - 0.06), (0.0, z - 0.16), (-0.1, z - 0.06), (-0.11, z + 0.1),
             (-0.06, z + 0.06)], y - 0.012, y, m)


def _emblem_tower(b, m, z, y):
    b.prism([(-0.1, z - 0.16), (0.1, z - 0.16), (0.1, z + 0.08), (0.13, z + 0.08), (0.13, z + 0.18), (0.07, z + 0.18), (0.07, z + 0.13),
             (0.025, z + 0.13), (0.025, z + 0.18), (-0.025, z + 0.18), (-0.025, z + 0.13), (-0.07, z + 0.13), (-0.07, z + 0.18),
             (-0.13, z + 0.18), (-0.13, z + 0.08), (-0.1, z + 0.08)], y - 0.012, y, m)


def _emblem_wind(b, m, z, y):
    for k in range(3):   # três arcos em espiral
        a0 = k * 120
        pts = []
        for i in range(6):
            a = math.radians(a0 + i * 40)
            r = 0.05 + 0.025 * i
            pts.append((math.cos(a) * r, y - 0.012, z + math.sin(a) * r))
        for p0, p1 in zip(pts[:-1], pts[1:]):
            b.seg(p0, p1, 0.035, m, d=0.012, up=(0, 1, 0))


def _estandarte(coll, name, cloth_hex, glow_hex, emblem):
    M = _got_mats(); b = B(); rnd = random.Random(len(name))
    cloth = mat(name + 'Cape', cloth_hex, rough=0.9)            # 'Cape': dobras do passe de forma
    clothD = mat(name + 'Dark', '#%02x%02x%02x' % tuple(int(int(cloth_hex[i:i + 2], 16) * 0.68) for i in (1, 3, 5)), rough=0.9)
    glow = mat(name + 'Glow', glow_hex, emit=2.2)
    gold = mat('BannerGold', '#c49a48', rough=0.4, metal=0.6)
    wood = mat('BannerWood', '#5a4030', rough=0.9)
    # pé de três garras de ferro fincado no chão, com cinta de bronze
    for k in range(3):
        a = math.radians(90 + k * 120)
        b.seg((0, 0, 0.32), (math.cos(a) * 0.32, math.sin(a) * 0.32, 0.0), 0.05, M['iron'], w2=0.025, d=0.04)
        b.gem((math.cos(a) * 0.33, math.sin(a) * 0.33, 0.02), 0.03, 0.08, M['iron'], n=4)
    b.cyl((0, 0, 0.0), 0.07, 0.06, 0.4, 6, M['iron'])
    b.cyl((0, 0, 0.36), 0.075, 0.075, 0.06, 6, gold)
    # mastro de madeira com anéis
    b.cyl((0, 0, 0.4), 0.045, 0.036, 2.7, 6, wood)
    for z in (1.2, 2.0):
        b.cyl((0, 0, z), 0.052, 0.052, 0.05, 6, gold)
    # topo: cálice de bronze e a gema acesa
    b.lathe((0, 0, 3.08), [(0.03, 0.0), (0.07, 0.06), (0.09, 0.1), (0.07, 0.12)], 6, gold, caps=False)
    b.gem((0, 0, 3.32), 0.08, 0.32, glow, n=5)
    # travessa com pontas
    b.seg((-0.42, -0.06, 2.98), (0.42, -0.06, 2.98), 0.04, M['iron'], d=0.04)
    for s in (-1, 1):
        b.gem((s * 0.47, -0.06, 2.98), 0.035, 0.1, gold, n=4)
    # pano: grade 4 × 6 com ondas, barra em ponta e franja
    top, bot, hw = 2.95, 1.85, 0.35

    def yv(x, z):
        return -0.1 - 0.03 * math.sin((x + hw) / (2 * hw) * math.pi * 2.2) - 0.018 * (top - z)
    rows, cols = 6, 4
    for i in range(rows):
        z0 = top - (top - bot) * i / rows
        z1 = top - (top - bot) * (i + 1) / rows
        for j in range(cols):
            x0 = -hw + 2 * hw * j / cols
            x1 = -hw + 2 * hw * (j + 1) / cols
            m = clothD if j in (0, cols - 1) else cloth
            _plate(b, [(x0, yv(x0, z0), z0), (x1, yv(x1, z0), z0), (x1, yv(x1, z1), z1), (x0, yv(x0, z1), z1)], m)
    tip = bot - 0.38
    _plate(b, [(-hw, yv(-hw, bot), bot), (hw, yv(hw, bot), bot), (0.0, yv(0.0, tip), tip)], cloth)
    # orla dourada (topo e laterais) e franja na ponta
    b.seg((-hw, -0.095, top - 0.03), (hw, -0.095, top - 0.03), 0.06, gold, d=0.025, up=(0, 1, 0))
    for s in (-1, 1):
        b.seg((s * hw, yv(s * hw, top) - 0.006, top), (s * hw, yv(s * hw, bot) - 0.006, bot), 0.035, gold, d=0.02, up=(1, 0, 0))
        b.seg((s * hw, yv(s * hw, bot) - 0.006, bot), (0.0, yv(0.0, tip) - 0.006, tip), 0.03, gold, d=0.02, up=(0, 1, 0))
    b.gem((0.0, yv(0.0, tip) - 0.01, tip - 0.07), 0.035, 0.12, gold, n=4)                       # pingente da ponta
    for k in range(7):   # franja
        x = -hw + 0.05 + k * (2 * hw - 0.1) / 6
        zt = bot + (tip - bot) * (1 - abs(x) / hw) - 0.01
        b.seg((x, yv(x, zt) - 0.008, zt), (x, yv(x, zt) - 0.008, zt - 0.08), 0.012, gold, d=0.008, up=(0, 1, 0))
    # emblema aceso sobre um medalhão escuro
    ze = 2.42
    ye = yv(0.0, ze) - 0.03
    b.tf(loc=(0, ye + 0.006, ze), rot=(90, 0, 0))
    b.cyl((0, 0, 0), 0.2, 0.2, 0.012, 10, clothD)
    b.reset()
    emblem(b, glow, ze, ye)
    return env_single(name, coll, b)


def estandarte_furia(coll):
    return _estandarte(coll, 'EstandarteFuria', '#8a2420', '#ff5a3a', _emblem_flame)


def estandarte_muralha(coll):
    return _estandarte(coll, 'EstandarteMuralha', '#2a4a7a', '#6ab0ff', _emblem_tower)


def estandarte_vento(coll):
    return _estandarte(coll, 'EstandarteVento', '#3a5a34', '#8fe08a', _emblem_wind)


def build_estandartes():
    """Monta os três estandartes na coleção Environment, enfileirados, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((estandarte_furia, estandarte_muralha, estandarte_vento)):
            r = fn(c)
            r.location = (480 + i * 3, 58, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
