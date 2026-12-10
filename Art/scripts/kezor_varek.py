# Kezor — Direção 2.0: Capitão Varek, da Fortaleza (NPC do cerco, castle-siege.md §3.1, MapDefinition id 14 "siege").
# Requer o mesmo namespace da Mestra Oriel (kezor_oficios.py): lib, humans, monsters, env, equip, classes2, export,
# heroes2, midpoly e heroes3. Frente -Y, origem nos pés, Body -> Head, ArmL, ArmR, LegL, LegR com pivô na articulação.
#
# Veterano de Cinzarrubra: couraça de aço escurecido sobre gibão carmim, tabardo carmim com friso cor de brasa e a torre
# da Fortaleza no peito, ombreira pesada em lâminas só do lado do escudo, meia-capa no ombro da espada, elmo pendurado no
# cinto (fala com o rosto à mostra), cabelo grisalho curto, barba rente e uma cicatriz na face. Espada longa apontada para
# o chão na direita e escudo de pipa na esquerda.
#
# Uso no Blender:
#   exec(open(D + 'kezor_varek.py', encoding='utf-8').read(), G)
#   G['build_varek']()                  # monta, aplica o passe de forma e o mid poly e devolve o nome
#   G['export_v2'](['CapitaoVarek'])    # FBX em Assets/Resources/Models/Npcs/CapitaoVarek.fbx
import math


def _varek_mats():
    return dict(
        steel=mat('VarekSteel', '#4a4e54', rough=0.45, metal=0.6),        # aço escurecido (fosco, sem espelho)
        steelL=mat('VarekSteelLight', '#6e747a', rough=0.35, metal=0.7),  # gume e arestas gastas
        steelD=mat('VarekSteelDark', '#33363b', rough=0.5, metal=0.55),
        crimson=mat('VarekCrimson', '#6e2a26'),                           # carmim de Cinzarrubra
        crimsonD=mat('VarekCrimsonDark', '#4e1e1c'),
        trim=mat('VarekEmberTrim', '#c4783a', rough=0.5, metal=0.3),      # friso cor de brasa (bordado, não brilha)
        gambeson=mat('VarekGambeson', '#5a3a30'),
        leather=mat('VarekLeather', '#3c2a1e'),
        leatherL=mat('VarekLeatherLight', '#5a4030'),
        cape=mat('VarekCape', '#4a1c1a'),                                 # 'Cape' no nome: o passe de forma dá as dobras
        skin=mat('VarekSkin', '#b88c6c'),
        scar=mat('VarekScar', '#c9a088'),
        hair=mat('VarekHairGrey', '#7a7470'),
        wood=mat('VarekGrip', '#3a2a20'),
    )


def _couraca(b, M, W):
    """Couraça sobre o gibão: peito e costas num volume só, gola de placas e faldas em lâminas nos quadris."""
    loft(b, [(0, 0.0, 1.07, 0.182 * W, 0.122, 2.6), (0, -0.006, 1.16, 0.186 * W, 0.124, 2.5),
             (0, -0.016, 1.26, 0.212 * W, 0.136, 2.5), (0, -0.01, 1.34, 0.218 * W, 0.13, 2.7),
             (0, 0.0, 1.395, 0.2 * W, 0.112, 3.0), (0, 0.006, 1.425, 0.13 * W, 0.086, 2.4)],
         [M['steel'], M['steel'], M['steel'], M['steelD'], M['steelD']])
    # quilha do peito: aresta vertical mais clara (aço gasto)
    b.seg((0, -0.15, 1.12), (0, -0.155, 1.33), 0.016, M['steelL'], w2=0.01, d=0.01, up=(0, 1, 0))
    # gola de placas (gorjal) em dois anéis
    for k, z in enumerate((1.425, 1.452)):
        loft(b, [(0, 0.008, z, 0.1 - k * 0.012, 0.084 - k * 0.01, 2.2), (0, 0.008, z + 0.03, 0.092 - k * 0.014, 0.076 - k * 0.012, 2.2)],
             M['steelD'] if k else M['steel'], caps=False)
    # faldas: três lâminas de cada lado, sobrepostas, abrindo para baixo
    for k in range(3):
        z = 1.05 - k * 0.055
        r = 0.19 + k * 0.012
        for arc in ((35, 145), (-145, -35)):
            loft(b, [(0, 0, z - 0.06, (r + 0.01) * W, r * 0.72, 2.5), (0, 0, z, r * W, r * 0.68, 2.5)],
                 M['steelD'] if k % 2 else M['steel'], arc=arc)
    # cinto com fivela de latão escuro e a bainha vazia no quadril esquerdo
    loft(b, [(0, 0, 1.055, 0.19 * W, 0.128, 2.5), (0, 0, 1.06, 0.196 * W, 0.134, 2.5),
             (0, 0, 1.095, 0.194 * W, 0.132, 2.5), (0, 0, 1.1, 0.186 * W, 0.126, 2.5)], M['leather'])
    cbox(b, (0, -0.14, 1.078), (0.07, 0.018, 0.05), M['trim'], bev=0.008)
    b.seg((0.17, -0.02, 1.04), (0.23, 0.06, 0.42), 0.05, M['leather'], w2=0.04, d=0.03, up=(1, 0, 0))
    cbox(b, (0.232, 0.062, 0.41), (0.05, 0.035, 0.04), M['steelD'], bev=0.01)


def _tabardo(b, M):
    """Tabardo carmim por cima da couraça: painel da frente e de trás até o joelho, friso de brasa e a torre no peito."""
    front = [(0, -0.02, 0.56, 0.17, 0.15, 2.4), (0, -0.02, 0.75, 0.175, 0.15, 2.4), (0, -0.016, 0.95, 0.19, 0.14, 2.5),
             (0, -0.016, 1.1, 0.196, 0.136, 2.5), (0, -0.02, 1.26, 0.222, 0.146, 2.5), (0, -0.012, 1.36, 0.222, 0.138, 2.7)]
    loft(b, front, [M['crimsonD'], M['crimson'], M['crimson'], M['crimson'], M['crimson']], arc=(-32, 32))
    back = [(0, 0.02, 0.58, 0.17, 0.15, 2.4), (0, 0.02, 0.8, 0.178, 0.15, 2.4), (0, 0.016, 1.0, 0.19, 0.142, 2.5),
            (0, 0.012, 1.2, 0.21, 0.14, 2.5), (0, 0.006, 1.38, 0.212, 0.124, 2.8)]
    loft(b, back, [M['crimsonD'], M['crimson'], M['crimson'], M['crimson']], arc=(148, 212))
    # friso de brasa: barra e laterais do painel da frente
    cbox(b, (0, -0.172, 0.585), (0.2, 0.012, 0.03), M['trim'], bev=0.004)
    for xs in (-1, 1):
        for z0, z1, y0, y1 in ((0.585, 0.96, -0.17, -0.158), (0.96, 1.26, -0.158, -0.168)):
            b.seg((xs * 0.098, y0, z0), (xs * 0.104 if z1 > 1.0 else xs * 0.1, y1, z1), 0.012, M['trim'], d=0.006, up=(0, 1, 0))
    # torre da Fortaleza: corpo, ameias, porta acesa por baixo (brasa) e o friso
    cbox(b, (0, -0.176, 1.2), (0.07, 0.01, 0.09), M['trim'], bev=0.004)
    for x in (-0.026, 0.0, 0.026):
        cbox(b, (x, -0.176, 1.255), (0.016, 0.01, 0.022), M['trim'], bev=0.003)
    cbox(b, (0, -0.18, 1.18), (0.022, 0.006, 0.036), M['crimsonD'], bev=0.003)
    # cinta presa ao cinto por cima do tabardo
    loft(b, [(0, 0, 1.06, 0.2, 0.15, 2.5), (0, 0, 1.065, 0.206, 0.156, 2.5), (0, 0, 1.09, 0.204, 0.154, 2.5),
             (0, 0, 1.095, 0.198, 0.148, 2.5)], M['leather'])


def _elmo_cinto(b, M):
    """Elmo de viseira pendurado no quadril direito, preso ao cinto por uma tira."""
    c = (-0.215, -0.03, 0.92)
    blob(b, c, 0.1, M['steel'], n=12, rings=7, sq=(0.85, 0.95, 1.1))
    cbox(b, (c[0] - 0.005, c[1] - 0.09, c[2] + 0.01), (0.12, 0.02, 0.016), M['steelD'], bev=0.004)   # fenda da viseira
    b.seg((c[0], c[1] - 0.08, c[2] + 0.1), (c[0], c[1] + 0.06, c[2] + 0.11), 0.03, M['steelL'], d=0.016)  # crista
    b.seg((-0.19, -0.05, 1.06), (c[0], c[1], c[2] + 0.1), 0.02, M['leather'], d=0.006)


def _ombreira_escudo(a, M, x):
    """Ombreira pesada do braço do escudo: cúpula e três lâminas que descem para fora, com friso de brasa na borda."""
    loft(a, [(x + 0.01, 0, 1.25, 0.1, 0.105, 2.4), (x + 0.012, 0, 1.33, 0.118, 0.118, 2.4),
             (x + 0.006, 0, 1.41, 0.094, 0.098, 2.3), (x - 0.004, 0, 1.465, 0.0, 0.0)], M['steel'])
    for k in range(3):
        z = 1.27 - k * 0.05
        loft(a, [(x + 0.03 + k * 0.012, 0, z - 0.05, 0.11 + k * 0.006, 0.112 + k * 0.006, 2.4),
                 (x + 0.024 + k * 0.012, 0, z, 0.112 + k * 0.006, 0.114 + k * 0.006, 2.4)],
             M['steelD'] if k % 2 else M['steel'], arc=(15, 175))
    loft(a, [(x + 0.06, 0, 1.115, 0.124, 0.124, 2.4), (x + 0.06, 0, 1.125, 0.126, 0.126, 2.4)], M['trim'], arc=(20, 170))
    blob(a, (x + 0.07, -0.06, 1.36), 0.016, M['steelL'], n=6, rings=3)       # rebite grande


def _escudo(a, M, x):
    """Escudo de pipa no antebraço esquerdo, virado para fora e um pouco para a frente: borda de aço, campo carmim, torre."""
    a.tf(loc=(x + 0.085, -0.03, 0.0), rot=(0, 0, 76))
    out = [(-0.2, 1.24), (0.2, 1.24), (0.225, 1.06), (0.12, 0.8), (0.0, 0.6), (-0.12, 0.8), (-0.225, 1.06)]
    a.prism(out, -0.012, 0.014, M['steelD'])
    inn = [(-0.175, 1.215), (0.175, 1.215), (0.198, 1.06), (0.105, 0.82), (0.0, 0.65), (-0.105, 0.82), (-0.198, 1.06)]
    a.prism(inn, -0.02, -0.01, M['crimson'])
    a.prism([(-0.015, 1.215), (0.015, 1.215), (0.015, 0.66), (-0.015, 0.66)], -0.026, -0.018, M['trim'])   # faixa vertical
    a.prism([(-0.06, 1.12), (0.06, 1.12), (0.06, 0.98), (-0.06, 0.98)], -0.03, -0.022, M['trim'])        # torre
    for xx in (-0.045, 0.0, 0.045):
        a.prism([(xx - 0.014, 1.15), (xx + 0.014, 1.15), (xx + 0.014, 1.12), (xx - 0.014, 1.12)], -0.03, -0.022, M['trim'])
    a.prism([(-0.02, 1.02), (0.02, 1.02), (0.02, 0.98), (-0.02, 0.98)], -0.034, -0.028, M['crimsonD'])
    for zz in (1.18, 0.86):                                                   # amassados de batalha (rebites mais claros)
        a.prism([(-0.13 if zz > 1 else -0.06, zz), (-0.11 if zz > 1 else -0.04, zz), (-0.11 if zz > 1 else -0.04, zz - 0.02),
                 (-0.13 if zz > 1 else -0.06, zz - 0.02)], -0.024, -0.016, M['steelL'])
    a.reset()
    # alça de couro presa ao antebraço
    for z in (0.9, 1.02):
        loft(a, [(x, -0.004, z, 0.056, 0.06, 2.4), (x, -0.004, z + 0.025, 0.058, 0.062, 2.4)], M['leather'])


def _espada(a, M, x):
    """Espada longa na direita, ponta para o chão (de prontidão, sem ameaçar): punho, guarda reta, lâmina com sulco."""
    y = -0.02
    a.seg((x, y, 0.84), (x, y, 0.64), 0.03, M['wood'], d=0.03)                                   # cabo com tiras
    for z in (0.7, 0.76):
        loft(a, [(x, y, z, 0.019, 0.019, 2), (x, y, z + 0.015, 0.019, 0.019, 2)], M['leather'], n=8)
    blob(a, (x, y, 0.865), 0.026, M['steelL'], n=8, rings=4, sq=(1, 1, 0.8))                     # pomo
    cbox(a, (x, y, 0.63), (0.2, 0.034, 0.03), M['steel'], bev=0.008)                             # guarda
    for xs in (-1, 1):
        blob(a, (x + xs * 0.1, y, 0.63), 0.018, M['steelD'], n=6, rings=3)
    a.seg((x, y, 0.615), (x, y, 0.16), 0.052, M['steelL'], w2=0.044, d=0.014, d2=0.01, up=(0, 1, 0))   # lâmina
    a.seg((x, y, 0.16), (x, y, 0.07), 0.044, M['steelL'], w2=0.004, d=0.01, d2=0.004, up=(0, 1, 0))    # ponta
    a.seg((x, y - 0.008, 0.6), (x, y - 0.008, 0.25), 0.012, M['steelD'], d=0.003, up=(0, 1, 0))         # sulco


def _meia_capa(b, M):
    """Meia-capa carmim-escura sobre o ombro direito (o da espada), presa por um broche de aço."""
    loft(b, [(-0.08, 0.04, 0.72, 0.15, 0.13, 2.6), (-0.09, 0.03, 0.95, 0.16, 0.14, 2.6),
             (-0.1, 0.02, 1.18, 0.17, 0.145, 2.6), (-0.12, 0.01, 1.36, 0.15, 0.14, 2.6),
             (-0.13, 0.0, 1.44, 0.095, 0.105, 2.4)], M['cape'], arc=(160, 300))
    blob(b, (-0.07, -0.13, 1.4), 0.026, M['steel'], n=8, rings=4, sq=(1, 0.5, 1))
    blob(b, (-0.07, -0.14, 1.4), 0.012, M['trim'], n=6, rings=3, sq=(1, 0.5, 1))


def capitao_varek(coll, name='CapitaoVarek', cat='Npcs'):
    M = _varek_mats()
    P = hparts(1.0)
    W = 1.06
    ax = 0.32
    b = P['Body']
    body3(b, M['gambeson'], M['leather'], M['crimsonD'], M['trim'], w=W)
    _couraca(b, M, W)
    _tabardo(b, M)
    _elmo_cinto(b, M)
    _meia_capa(b, M)
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = ax * side
        arm3(a, x, M['gambeson'], M['steel'], M['steelD'], w=1.06, bracer=M['steelL'])
        # cotoveleira
        blob(a, (x + side * 0.01, 0.03, 1.075), 0.04, M['steel'], n=8, rings=4, sq=(1, 0.9, 1.1))
        if side > 0:
            _ombreira_escudo(a, M, x)
            _escudo(a, M, x)
        else:   # ombro da espada: espaldar de couro curto, para o golpe sair livre
            loft(a, [(x - 0.004, 0, 1.3, 0.086, 0.09, 2.4), (x - 0.006, 0, 1.37, 0.094, 0.096, 2.4),
                     (x - 0.004, 0, 1.43, 0.064, 0.068, 2.3), (x, 0, 1.455, 0.0, 0.0)], M['leatherL'])
            _espada(a, M, x)
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        lg = P[part]
        x = 0.115 * side
        leg3(lg, x, M['crimsonD'], M['steel'], M['leather'], M['steelD'])
        blob(lg, (x, -0.07, 0.55), 0.042, M['steelL'], n=8, rings=5, sq=(1.1, 0.7, 1.0))   # joelheira
        loft(lg, [(x, -0.012, 0.33, 0.068, 0.074, 2.6), (x, -0.012, 0.42, 0.07, 0.078, 2.6),
                  (x, -0.01, 0.5, 0.064, 0.072, 2.6)], M['steel'], arc=(-80, 80))           # grevas na canela
    h = P['Head']
    head3(h, M['skin'], hair=M['hair'], style='crop', beard=True)
    # cicatriz na face esquerda, da maçã até o queixo
    h.seg((0.072, -0.1, 1.6), (0.06, -0.098, 1.52), 0.008, M['scar'], d=0.004, up=(0.6, -1, 0))
    piv = dict(PIV)
    piv['ArmL'] = (ax, 0, 1.40); piv['ArmR'] = (-ax, 0, 1.40)
    piv['LegL'] = (0.115, 0, 0.92); piv['LegR'] = (-0.115, 0, 0.92)
    return finish(name, cat, coll, P, piv=piv)


def build_varek():
    """Monta o Capitão Varek na coleção Npcs, aplica o passe de forma e o mid poly e devolve o nome."""
    c = collection('Npcs')
    r = capitao_varek(c)
    r.location = (46, 10, 0)
    shape_pass(r)
    midpoly(r, level=0, sharp_deg=70)
    return r.name
