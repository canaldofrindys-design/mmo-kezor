# Kezor — Direção 2.0: Mestra Oriel, dos Ofícios (NPC de crafting do Vale).
# Requer, no mesmo namespace: kezor_lib, kezor_humans, kezor_monsters, kezor_env, kezor_equip, kezor_classes2,
# kezor_export (sem a última linha), kezor_heroes2, kezor_midpoly e kezor_heroes3.
# Convenções iguais às dos outros NPCs: frente -Y, origem nos pés, Body -> Head, ArmL, ArmR, LegL, LegR com pivô na
# articulação. Anatomia orgânica do v3 (body3/arm3/leg3/head3) e paleta sóbria (tons terrosos, pouco brilho).
#
# Uso no Blender:
#   exec(open(D + 'kezor_oficios.py', encoding='utf-8').read(), G)
#   G['build_oficios']()            # monta, aplica o passe mid poly e devolve o nome do modelo
#   G['export_v2'](['MestraOficios'])   # AO + FBX em Assets/Resources/Models/Npcs/MestraOficios.fbx
import math


def _oficios_mats():
    return dict(
        tunic=mat('OrielTunic', '#3b4746'),           # verde-acinzentado escuro
        tunicD=mat('OrielTunicDark', '#2b3433'),
        pants=mat('OrielPants', '#34302c'),
        apron=mat('OrielLeatherApron', '#6b4a33'),     # avental de couro grosso
        apronD=mat('OrielLeatherApronDark', '#4a3324'),
        belt=mat('OrielLeatherBelt', '#3c2a1e'),
        brass=mat('OrielBrass', '#a88446', rough=0.45, metal=0.65),
        iron=mat('OrielIron', '#555a60', rough=0.5, metal=0.6),
        skin=mat('OrielSkin', '#c39a7a'),
        hair=mat('OrielHair', '#5b3b2f'),               # castanho avermelhado com fios grisalhos (mechas claras)
        hairG=mat('OrielHairGrey', '#9a918a'),
        cape=mat('OrielCape', '#4a2e2c'),               # meia-capa vinho escuro
        glove=mat('OrielLeatherGlove', '#4f3a2c'),
        book=mat('OrielBookCover', '#3d2b26'),
        pages=mat('OrielPages', '#d9cdb2'),
        wood=mat('OrielWoodShaft', '#5a4030'),
        lens=mat('OrielLensGlow', '#f0a24a', emit=2.0),  # lentes de forja com brasa refletida
        vial=mat('OrielVialGlow', '#7fc6b5', emit=1.6),  # essência destilada
        rune=mat('OrielRuneGlow', '#ffb85c', emit=3.0),
    )


def _apron(b, M):
    """Avental de couro: superfície aberta na frente do tronco até o joelho, peitilho e alças."""
    rings = [   # de baixo para cima (cx, cy, z, rx, ry, p)
        (0, -0.01, 0.50, 0.215, 0.135, 2.4),
        (0, -0.008, 0.70, 0.205, 0.130, 2.4),
        (0, -0.004, 0.90, 0.192, 0.126, 2.5),
        (0, 0.000, 1.04, 0.186, 0.124, 2.5),
        (0, 0.000, 1.10, 0.170, 0.116, 2.4),
    ]
    loft(b, rings, [M['apronD'], M['apron'], M['apron'], M['apron']], arc=(-70, 70))
    # peitilho (sobe da cintura até o peito)
    loft(b, [(0, -0.004, 1.10, 0.172, 0.118, 2.4), (0, -0.012, 1.20, 0.184, 0.124, 2.4),
             (0, -0.018, 1.28, 0.204, 0.132, 2.5), (0, -0.012, 1.33, 0.208, 0.128, 2.6)], M['apron'], arc=(-38, 38))
    # alças até os ombros
    for xs in (-1, 1):
        b.seg((xs * 0.09, -0.118, 1.33), (xs * 0.13, -0.02, 1.43), 0.03, M['apronD'], d=0.012)
        b.seg((xs * 0.13, -0.02, 1.43), (xs * 0.11, 0.1, 1.30), 0.03, M['apronD'], d=0.012)
        cbox(b, (xs * 0.09, -0.124, 1.325), (0.03, 0.012, 0.03), M['brass'], bev=0.005)       # rebites
    # bolso grande com cinzel rúnico e régua
    cbox(b, (-0.06, -0.152, 0.86), (0.17, 0.03, 0.13), M['apronD'], bev=0.012)
    b.seg((-0.1, -0.16, 0.9), (-0.11, -0.165, 1.0), 0.012, M['iron'])
    b.seg((-0.11, -0.165, 1.0), (-0.112, -0.166, 1.02), 0.016, M['rune'])
    b.seg((-0.03, -0.16, 0.9), (-0.02, -0.163, 1.03), 0.018, M['wood'], d=0.006)
    for i in range(5):                                                                    # costura do bolso
        cbox(b, (-0.135 + i * 0.037, -0.168, 0.925), (0.012, 0.006, 0.004), M['brass'], bev=0.001)


def _tool_belt(b, M):
    """Cinto de ferramentas: bolsas, frascos de essência, martelinho e o livro de ofícios preso por corrente."""
    loft(b, [(0, 0, 1.035, 0.190, 0.130, 2.5), (0, 0, 1.04, 0.198, 0.136, 2.5),
             (0, 0, 1.075, 0.196, 0.134, 2.5), (0, 0, 1.08, 0.188, 0.128, 2.5)], M['belt'])
    cbox(b, (0, -0.14, 1.058), (0.07, 0.018, 0.05), M['brass'], bev=0.008)
    # bolsas nas costas e no quadril direito
    for x, y in ((-0.17, -0.03), (-0.12, 0.1), (0.05, 0.13)):
        cbox(b, (x, y, 1.0), (0.075, 0.06, 0.09), M['apronD'], bev=0.018, top=(0.95, 0.9))
        cbox(b, (x, y - 0.03 if y < 0.05 else y + 0.03, 1.035), (0.07, 0.015, 0.03), M['belt'], bev=0.006)
    # frascos de essência no quadril direito (líquido com brilho fraco)
    for i, (x, y) in enumerate(((-0.205, 0.04), (-0.2, 0.0))):
        loft(b, [(x, y, 0.93, 0.0, 0.0), (x, y, 0.932, 0.022, 0.022, 2), (x, y, 0.975, 0.024, 0.024, 2),
                 (x, y, 0.99, 0.012, 0.012, 2), (x, y, 1.01, 0.0, 0.0)], [M['vial'], M['vial'], M['vial'], M['brass']], n=8)
        cbox(b, (x, y, 1.012), (0.016, 0.016, 0.014), M['wood'], bev=0.003)
    # martelinho pendurado no quadril esquerdo
    b.seg((0.205, -0.03, 1.03), (0.215, -0.03, 0.84), 0.022, M['wood'], d=0.022)
    cbox(b, (0.215, -0.03, 0.83), (0.05, 0.1, 0.045), M['iron'], bev=0.01)
    # livro de ofícios: capa, páginas, cantoneiras e corrente até o cinto
    bx, by, bz = 0.19, 0.07, 0.86
    cbox(b, (bx, by, bz), (0.05, 0.16, 0.2), M['book'], bev=0.01)
    cbox(b, (bx + 0.002, by, bz), (0.042, 0.15, 0.19), M['pages'], bev=0.004)
    for dy in (-0.075, 0.075):
        for dz in (-0.095, 0.095):
            cbox(b, (bx, by + dy, bz + dz), (0.056, 0.022, 0.022), M['brass'], bev=0.004)
    cbox(b, (bx + 0.027, by, bz + 0.02), (0.006, 0.05, 0.05), M['rune'], bev=0.002)          # selo do ofício
    for i in range(5):
        t = i / 4
        p = (bx + 0.01, by - 0.05 + t * 0.01, 1.035 - t * 0.075 + math.sin(t * math.pi) * -0.02)
        loft(b, [(p[0], p[1], p[2] - 0.008, 0.0, 0.0), (p[0], p[1], p[2], 0.01, 0.006, 2), (p[0], p[1], p[2] + 0.008, 0.0, 0.0)],
             M['iron'], n=6)


def _half_cape(b, M):
    """Meia-capa sobre o ombro esquerdo, presa por um broche: o passe de forma dá as dobras."""
    loft(b, [(0.08, 0.04, 0.78, 0.14, 0.12, 2.6), (0.09, 0.03, 1.0, 0.15, 0.13, 2.6),
             (0.1, 0.02, 1.2, 0.16, 0.135, 2.6), (0.12, 0.01, 1.36, 0.14, 0.13, 2.6),
             (0.13, 0.0, 1.43, 0.09, 0.1, 2.4)], M['cape'], arc=(60, 200))
    blob(b, (0.06, -0.12, 1.39), 0.026, M['brass'], n=8, rings=4, sq=(1, 0.5, 1))
    blob(b, (0.06, -0.13, 1.39), 0.012, M['rune'], n=6, rings=3, sq=(1, 0.5, 1))


def _goggles(b, M):
    """Óculos de forja erguidos na testa: tira de couro em volta da cabeça e duas lentes de latão."""
    loft(b, [(0, 0.006, 1.685, 0.118, 0.128, 2.3), (0, 0.006, 1.705, 0.12, 0.13, 2.3)], M['belt'], caps=False)
    for xs in (-1, 1):
        b.tf(loc=(xs * 0.05, -0.118, 1.715), rot=(80, 0, 0))
        loft(b, [(0, 0, -0.012, 0.0, 0.0), (0, 0, -0.01, 0.032, 0.032, 2), (0, 0, 0.016, 0.034, 0.034, 2),
                 (0, 0, 0.02, 0.026, 0.026, 2)], M['brass'], n=10, caps=False)
        loft(b, [(0, 0, 0.012, 0.027, 0.027, 2), (0, 0, 0.018, 0.0, 0.0)], M['lens'], n=10)
        b.reset()
    cbox(b, (0, -0.128, 1.715), (0.03, 0.014, 0.012), M['brass'], bev=0.003)


def _braid(b, M):
    """Trança grossa caindo pelas costas, com fios grisalhos e argola de latão."""
    b.tf(loc=(0, 0.12, 1.6), rot=(-172, 0, 0))
    segs = 6
    for i in range(segs):
        z0 = i * 0.07
        r = 0.034 - i * 0.003
        loft(b, [(0, 0.0, z0, r * 0.7, r * 0.7, 2), (0, 0.004, z0 + 0.035, r, r * 0.9, 2),
                 (0, 0.0, z0 + 0.07, r * 0.7, r * 0.7, 2)], M['hairG'] if i % 3 == 1 else M['hair'], n=10)
    loft(b, [(0, 0, segs * 0.07 - 0.01, 0.022, 0.022, 2), (0, 0, segs * 0.07 + 0.01, 0.024, 0.024, 2)], M['brass'], n=8)
    loft(b, [(0, 0, segs * 0.07 + 0.01, 0.018, 0.018, 2), (0, 0.01, segs * 0.07 + 0.06, 0.0, 0.0)], M['hair'], n=8)
    b.reset()


def _hammer(b, M, x):
    """Martelo rúnico de bancada na mão direita, cabeça para cima, com a runa do ofício acesa."""
    b.seg((x, -0.03, 0.58), (x, -0.03, 1.0), 0.03, M['wood'], d=0.03)
    for z in (0.7, 0.74):
        loft(b, [(x, -0.03, z, 0.02, 0.02, 2), (x, -0.03, z + 0.02, 0.02, 0.02, 2)], M['glove'], n=8)
    cbox(b, (x, -0.03, 1.03), (0.07, 0.2, 0.08), M['iron'], bev=0.014)
    cbox(b, (x, -0.135, 1.03), (0.08, 0.025, 0.09), M['iron'], bev=0.01)                  # face de bater
    cbox(b, (x, 0.11, 1.03), (0.04, 0.06, 0.03), M['iron'], bev=0.01, top=(0.5, 0.4))     # pena (cinzel)
    cbox(b, (x - 0.036, -0.03, 1.03), (0.006, 0.12, 0.018), M['rune'], bev=0.002)
    cbox(b, (x + 0.036, -0.03, 1.03), (0.006, 0.12, 0.018), M['rune'], bev=0.002)
    cbox(b, (x, -0.03, 0.985), (0.05, 0.05, 0.02), M['brass'], bev=0.005)


def mestra_oficios(coll, name='MestraOficios', cat='Npcs'):
    M = _oficios_mats()
    P = hparts(1.0)
    W = 0.94
    ax = 0.30
    b = P['Body']
    body3(b, M['tunic'], M['belt'], M['pants'], M['brass'], w=W)
    _apron(b, M)
    _tool_belt(b, M)
    _half_cape(b, M)
    # braços: esquerdo com luva de forja até o cotovelo, direito com manga arregaçada e braçadeira
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = ax * side
        if side > 0:
            arm3(a, x, M['tunic'], M['glove'], M['glove'], w=W, bracer=M['apronD'])
        else:
            arm3(a, x, M['tunic'], M['skin'], M['skin'], w=W, bracer=M['belt'])
            # manga arregaçada: rolo de tecido acima do cotovelo
            loft(a, [(x + 0.006, 0.0, 1.10, 0.058, 0.062, 2.2), (x + 0.006, 0.0, 1.115, 0.066, 0.07, 2.2),
                     (x + 0.006, 0.0, 1.14, 0.066, 0.07, 2.2), (x + 0.006, 0.0, 1.155, 0.058, 0.062, 2.2)], M['tunicD'])
        # ombreira de couro leve só no lado sem capa
        if side < 0:
            loft(a, [(x + 0.01, 0, 1.33, 0.08, 0.085, 2.4), (x + 0.01, 0, 1.38, 0.088, 0.09, 2.4),
                     (x + 0.006, 0, 1.43, 0.06, 0.066, 2.3), (x, 0, 1.455, 0.0, 0.0)], M['apron'])
    _hammer(P['ArmR'], M, -ax)
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        leg3(P[part], 0.11 * side, M['pants'], M['pants'], M['belt'], M['apronD'])
    h = P['Head']
    head3(h, M['skin'], hair=M['hair'], style='tail')
    _goggles(h, M)
    _braid(h, M)
    blob(h, (-0.118, 0.012, 1.565), 0.008, M['brass'], n=6, rings=3)                     # brinco
    piv = dict(PIV)
    piv['ArmL'] = (ax, 0, 1.40); piv['ArmR'] = (-ax, 0, 1.40)
    piv['LegL'] = (0.11, 0, 0.92); piv['LegR'] = (-0.11, 0, 0.92)
    return finish(name, cat, coll, P, piv=piv)


def build_oficios():
    """Monta a Mestra Oriel na coleção Npcs, aplica o passe de forma e o mid poly e devolve o nome."""
    c = collection('Npcs')
    r = mestra_oficios(c)
    r.location = (44, 10, 0)
    shape_pass(r)
    midpoly(r, level=0, sharp_deg=70)
    return r.name
