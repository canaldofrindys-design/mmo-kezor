# Kezor — Direção 2.0: os três sentinelas da vila que ainda usavam o modelo do Sentinela Orvo (MapDefinition ids 6 a 8).
# Mesma guarda (sobreveste cinza com a chama âmbar, ferro escurecido), cada um com corpo, rosto e arma próprios.
#   SentinelaBrena  — portão norte: mulher alta de rabo de cavalo, gibão acolchoado, glaive de lâmina curva e trompa no cinto.
#   SentinelaCaio   — portão leste: rapaz de cabelo curto, cota de malha curta, espada embainhada e escudo-pipa com a chama.
#   SentinelaMirian — portão oeste: veterana de cabelo longo preso, tapa-olho, arco longo na mão e aljava nas costas.
# Requer o namespace do kezor_moradores.py (heroes3: body3/arm3/leg3/head3, loft, blob, cbox, hparts, finish, PIV).
#
# Uso no Blender:
#   exec(open(D + 'kezor_sentinelas.py', encoding='utf-8').read(), G)
#   G['build_sentinelas']()
#   G['export_v2'](SENTINELAS)   # Npcs/
import math

SENTINELAS = ['SentinelaBrena', 'SentinelaCaio', 'SentinelaMirian']


def _st_mats():
    return dict(
        tabard=mat('WatchTabard', '#6b6b70'),
        tabardD=mat('WatchTabardDark', '#4c4c52'),
        amber=mat('WatchAmber', '#e0962e'),
        flame=mat('WatchFlame', '#ff7a2a', emit=2.0),
        steel=mat('WatchSteel', '#8a9098', rough=0.35, metal=0.8),
        steelD=mat('WatchSteelDark', '#4a4e56', rough=0.45, metal=0.7),
        mail=mat('WatchMail', '#6a7078', rough=0.5, metal=0.7),
        gamb=mat('WatchGambeson', '#8a7a5e'),
        gambD=mat('WatchGambesonDark', '#6a5c44'),
        leather=mat('WatchLeather', '#4a3424'),
        leatherL=mat('WatchLeatherLight', '#6a4c34'),
        pants=mat('WardenPants', '#2b2f3a'),
        boot=mat('WatchBoot', '#2e241c'),
        wood=mat('WatchWood', '#6a4a2e'),
        woodD=mat('WatchWoodDark', '#4a3220'),
        horn=mat('WatchHorn', '#d8c8a0'),
        brass=mat('WatchBrass', '#a0783e', rough=0.45, metal=0.5),
        feather=mat('WatchFletch', '#c8c0b0'),
        skinA=mat('WatchSkinFair', '#d0a888'),
        skinB=mat('WatchSkinWarm', '#b08262'),
        skinC=mat('WatchSkinDeep', '#8a5e44'),
        hairR=mat('WatchHairAuburn', '#7a3a22'),
        hairK=mat('WatchHairBlack', '#1e1a18'),
        hairG=mat('WatchHairSteel', '#8a8580'),
        patch=mat('WatchPatch', '#1c1a18'),
    )


def _st_pivs(ax, lx):
    piv = dict(PIV)
    piv['ArmL'] = (ax, 0, 1.40); piv['ArmR'] = (-ax, 0, 1.40)
    piv['LegL'] = (lx, 0, 0.92); piv['LegR'] = (-lx, 0, 0.92)
    return piv


def _tabard(b, M, W, length=0.62):
    """Sobreveste da guarda: painel da frente e de trás até o joelho, faixa âmbar e a chama acesa no peito."""
    bot = 1.38 - length - 0.3
    for y, s in ((-0.128, -1), (0.128, 1)):
        b.seg((0, y, 1.38), (0, y * 1.18, bot), 0.27 * W, M['tabard'], w2=0.31 * W, d=0.014, up=(0, 1, 0))
        b.seg((0, y * 1.0 + s * 0.008, 1.37), (0, y * 1.18 + s * 0.008, bot + 0.02), 0.045, M['amber'], d=0.006, up=(0, 1, 0))
        b.seg((0, y * 1.18 + s * 0.006, bot + 0.03), (0, y * 1.18 + s * 0.006, bot + 0.005), 0.31 * W, M['tabardD'], d=0.008, up=(0, 1, 0))
    fz, fy = 1.24, -0.128 * (1 + 0.18 * (1.38 - 1.24) / (1.38 - bot)) - 0.016
    b.prism([(0, fz + 0.075), (0.05, fz - 0.005), (0, fz - 0.08), (-0.05, fz - 0.005)], fy - 0.006, fy + 0.004, M['tabardD'])
    b.prism([(0, fz + 0.055), (0.035, fz), (0, fz - 0.06), (-0.035, fz)], fy - 0.012, fy - 0.006, M['flame'])
    # cinto largo com fivela
    loft(b, [(0, 0, 1.0, 0.19 * W, 0.128, 2.5), (0, 0, 1.06, 0.192 * W, 0.13, 2.5)], M['leather'], caps=False)
    cbox(b, (0, -0.135, 1.03), (0.06, 0.016, 0.05), M['brass'], bev=0.006)


def _pauldron(a, M, x, side, z=1.38, big=1.0):
    loft(a, [(x + side * 0.01, 0, z - 0.06, 0.09 * big, 0.1 * big, 2.2), (x + side * 0.015, 0, z, 0.1 * big, 0.11 * big, 2.2),
             (x + side * 0.005, 0, z + 0.05, 0.07 * big, 0.08 * big, 2.0), (x, 0, z + 0.07, 0.0, 0.0)], M['steelD'], n=10)
    loft(a, [(x + side * 0.012, 0, z - 0.075, 0.094 * big, 0.104 * big, 2.2), (x + side * 0.012, 0, z - 0.06, 0.095 * big, 0.105 * big, 2.2)],
         M['amber'], n=10, caps=False)


# ================================================================ Brena: glaive e trompa
def sentinela_brena(coll, name='SentinelaBrena', cat='Npcs'):
    M = _st_mats()
    P = hparts(1.04)
    W, ax = 0.92, 0.29
    b = P['Body']
    body3(b, M['gamb'], M['leather'], M['pants'], M['brass'], w=W)
    for k in range(5):   # costuras do gibão acolchoado
        z = 1.1 + k * 0.06
        loft(b, [(0, 0, z, 0.176 * W + k * 0.004, 0.122, 2.5), (0, 0, z + 0.008, 0.178 * W + k * 0.004, 0.124, 2.5)], M['gambD'], caps=False)
    _tabard(b, M, W, 0.4)
    # trompa de chifre presa ao cinto, do lado esquerdo
    b.tf(loc=(0.17, -0.07, 0.93), rot=(0, 20, -30))
    loft(b, [(0, 0, 0.0, 0.012, 0.012, 2.0), (0.02, 0, 0.06, 0.02, 0.02, 2.0), (0.06, 0, 0.11, 0.03, 0.03, 2.0), (0.12, 0, 0.13, 0.045, 0.045, 2.0)],
         M['horn'], n=8)
    loft(b, [(0.06, 0, 0.105, 0.032, 0.032, 2.0), (0.065, 0, 0.115, 0.033, 0.033, 2.0)], M['brass'], n=8, caps=False)
    b.reset()
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = ax * side
        arm3(a, x, M['gamb'], M['gambD'], M['skinA'], w=W, bracer=M['leatherL'])
        _pauldron(a, M, x, side, big=0.9)
    # glaive na mão direita: haste longa, lâmina curva de um gume, anel âmbar e ponteira
    a = P['ArmR']; cx, cy = -ax, -0.07
    a.cyl((cx, cy, 0.04), 0.02, 0.02, 2.0, 6, M['wood'])
    for z in (0.9, 1.6):
        a.cyl((cx, cy, z), 0.025, 0.025, 0.05, 6, M['leather'])
    a.cyl((cx, cy, 2.02), 0.03, 0.03, 0.05, 6, M['amber'])
    a.prism([(cx - 0.02, 2.06), (cx + 0.035, 2.08), (cx + 0.07, 2.25), (cx + 0.05, 2.42), (cx, 2.55), (cx - 0.025, 2.4), (cx - 0.02, 2.2)],
            cy - 0.008, cy + 0.008, M['steel'])
    a.prism([(cx - 0.028, 2.1), (cx - 0.02, 2.06), (cx - 0.02, 2.2), (cx - 0.03, 2.3), (cx - 0.06, 2.24)], cy - 0.006, cy + 0.006, M['steelD'])
    a.cone((cx, cy, 0.0), 0.024, 0.06, 6, M['steelD'])
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        leg3(P[part], 0.11 * side, M['pants'], M['pants'], M['boot'], M['leather'])
    h = P['Head']
    head3(h, M['skinA'], hair=M['hairR'], style='tail')
    # gorjal de ferro e tiara de couro com a chama
    loft(h, [(0, 0.005, 1.4, 0.075, 0.07, 2.2), (0, 0.004, 1.47, 0.068, 0.064, 2.2), (0, 0.002, 1.5, 0.07, 0.066, 2.2)], M['steelD'], caps=False)
    return finish(name, cat, coll, P, piv=_st_pivs(ax, 0.11))


# ================================================================ Caio: espada e escudo-pipa
def sentinela_caio(coll, name='SentinelaCaio', cat='Npcs'):
    M = _st_mats()
    P = hparts(1.0)
    W, ax = 1.0, 0.31
    b = P['Body']
    body3(b, M['mail'], M['leather'], M['pants'], M['brass'], w=W)
    # barra da cota de malha aparecendo abaixo da sobreveste
    loft(b, [(0, 0, 0.8, 0.2, 0.15, 2.4), (0, 0, 0.9, 0.195, 0.14, 2.5), (0, 0, 0.98, 0.19, 0.13, 2.5)], M['mail'], caps=False)
    _tabard(b, M, W, 0.38)
    # espada embainhada no lado esquerdo
    b.tf(loc=(0.2, 0.02, 0.98), rot=(0, 14, 0))
    b.cyl((0, 0, -0.72), 0.03, 0.035, 0.72, 6, M['leather'])
    b.cyl((0, 0, -0.74), 0.034, 0.03, 0.04, 6, M['brass'])
    b.box((0, 0, 0.02), (0.18, 0.03, 0.03), M['steelD'])
    b.cyl((0, 0, 0.035), 0.016, 0.016, 0.13, 6, M['leatherL'])
    blob(b, (0, 0, 0.18), 0.026, M['brass'], n=8, rings=4)
    b.reset()
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = ax * side
        arm3(a, x, M['mail'], M['mail'], M['skinB'], w=W, bracer=M['steelD'])
        _pauldron(a, M, x, side)
    # escudo-pipa no braço esquerdo, de frente, com a chama da guarda
    a = P['ArmL']
    a.tf(loc=(ax + 0.11, -0.06, 0.95), rot=(0, 0, 8))
    shield = [(0.0, 0.32), (0.2, 0.26), (0.21, 0.05), (0.14, -0.2), (0.0, -0.38), (-0.14, -0.2), (-0.21, 0.05), (-0.2, 0.26)]
    a.prism(shield, -0.02, 0.02, M['woodD'])
    rim = [(x * 1.06, z * 1.05 + 0.005) for (x, z) in shield]
    a.prism(rim, -0.028, -0.02, M['steelD'])
    a.prism([(x * 0.9, z * 0.9) for (x, z) in shield], -0.034, -0.026, M['tabard'])
    a.prism([(0, 0.15), (0.08, -0.02), (0, -0.18), (-0.08, -0.02)], -0.04, -0.033, M['flame'])
    a.prism([(0, 0.07), (0.035, -0.01), (0, -0.09), (-0.035, -0.01)], -0.045, -0.039, M['amber'])
    blob(a, (0, -0.05, 0.02), 0.04, M['steel'], n=8, rings=4, sq=(1, 0.5, 1))
    a.reset()
    # mão direita apoiada no cinto: segura uma lança curta de pé (o posto do portão)
    a = P['ArmR']; cx, cy = -ax, -0.07
    a.cyl((cx, cy, 0.02), 0.019, 0.019, 1.85, 6, M['wood'])
    a.gem((cx, cy, 1.98), 0.035, 0.26, M['steel'], n=4)
    a.cyl((cx, cy, 1.84), 0.026, 0.022, 0.04, 6, M['amber'])
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        leg3(P[part], 0.12 * side, M['pants'], M['steelD'], M['boot'], M['leather'])
    h = P['Head']
    head3(h, M['skinB'], hair=M['hairK'], style='crop')
    # elmo aberto de nasal com a crista âmbar
    loft(h, [(0, 0.006, 1.6, 0.128, 0.138, 2.2), (0, 0.004, 1.67, 0.13, 0.14, 2.2), (0, 0.006, 1.74, 0.11, 0.12, 2.1),
             (0, 0.008, 1.79, 0.06, 0.066, 2.0), (0, 0.01, 1.805, 0.0, 0.0)], M['steel'], arc=(30, 330))
    h.box((0, -0.135, 1.6), (0.026, 0.012, 0.12), M['steelD'], top=(0.7, 1))
    loft(h, [(0, 0.006, 1.595, 0.131, 0.141, 2.2), (0, 0.006, 1.615, 0.132, 0.142, 2.2)], M['steelD'], caps=False)
    h.seg((0, -0.11, 1.75), (0, 0.13, 1.74), 0.02, M['amber'], d=0.05, up=(0, 0, 1))
    return finish(name, cat, coll, P, piv=_st_pivs(ax, 0.12))


# ================================================================ Mírian: arco longo e aljava
def sentinela_mirian(coll, name='SentinelaMirian', cat='Npcs'):
    M = _st_mats()
    P = hparts(0.98)
    W, ax = 0.9, 0.285
    b = P['Body']
    body3(b, M['gambD'], M['leather'], M['pants'], M['brass'], w=W)
    _tabard(b, M, W, 0.36)
    # boldrié cruzando o peito e a aljava nas costas
    b.tf(loc=(0, 0, 1.2), rot=(0, 35, 0))
    loft(b, [(0, 0, -0.02, 0.21, 0.145, 2.2), (0, 0, 0.02, 0.21, 0.145, 2.2)], M['leatherL'], n=16, caps=False)
    b.reset()
    b.tf(loc=(-0.06, 0.17, 1.15), rot=(0, -18, 0))
    loft(b, [(0, 0, -0.25, 0.05, 0.04, 2.0), (0, 0, 0.18, 0.06, 0.05, 2.0), (0, 0, 0.2, 0.063, 0.052, 2.0)], M['leather'], n=8)
    for k in range(5):
        px = -0.03 + 0.015 * k; py = (-1) ** k * 0.012
        b.cyl((px, py, 0.18), 0.005, 0.005, 0.12, 4, M['wood'])
        b.prism([(px - 0.012, 0.28), (px + 0.012, 0.28), (px, 0.33)], py - 0.004, py + 0.004, M['feather'])
    b.reset()
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = ax * side
        arm3(a, x, M['gambD'], M['gamb'], M['skinC'], w=W, bracer=M['leatherL'])
        _pauldron(a, M, x, side, big=0.85)
    # arco longo na mão esquerda, de pé ao lado do corpo (corda reta)
    a = P['ArmL']; cx, cy = ax + 0.03, -0.06
    pts = []
    for i in range(9):
        t = i / 8
        z = 0.15 + t * 1.6
        bulge = math.sin(t * math.pi) * 0.12
        pts.append((cx + bulge, cy, z))
    for p0, p1 in zip(pts[:-1], pts[1:]):
        a.seg(p0, p1, 0.026 if abs(p0[2] - 0.95) < 0.25 else 0.02, M['woodD'], d=0.024)
    a.seg((cx, cy, 0.86), (cx + 0.12, cy, 0.86), 0.03, M['leatherL'], d=0.03)
    a.seg((cx + 0.115, cy, 0.86), (cx + 0.12, cy, 1.05), 0.034, M['leather'], d=0.034)   # empunhadura
    a.seg(pts[0], pts[-1], 0.004, M['horn'], d=0.004)                                    # corda
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        leg3(P[part], 0.11 * side, M['pants'], M['pants'], M['boot'], M['leather'])
    h = P['Head']
    head3(h, M['skinC'], hair=M['hairG'], style='long')
    # tapa-olho no olho direito e a tira atravessando a cabeça
    blob(h, (-0.05, -0.115, 1.625), 0.026, M['patch'], n=8, rings=4, sq=(1.1, 0.4, 0.9))
    loft(h, [(0, 0.008, 1.64, 0.122, 0.132, 2.2), (0, 0.008, 1.652, 0.122, 0.132, 2.2)], M['patch'], caps=False)
    # cicatriz no queixo
    h.seg((0.03, -0.11, 1.53), (0.05, -0.1, 1.5), 0.006, tone(M['skinC'], 0.7), d=0.004, up=(0, 1, 0))
    return finish(name, cat, coll, P, piv=_st_pivs(ax, 0.11))


def build_sentinelas():
    """Monta os três sentinelas na coleção Npcs, aplica o passe de forma e o mid poly e devolve os nomes."""
    c = collection('Npcs')
    out = []
    for i, fn in enumerate((sentinela_brena, sentinela_caio, sentinela_mirian)):
        r = fn(c)
        r.location = (242 + i * 2.0, 10, 0)
        shape_pass(r)
        midpoly(r, level=0, sharp_deg=70)
        out.append(r.name)
    return out
