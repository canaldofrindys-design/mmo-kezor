# Kezor — Direção 2.0: moradores da vila (NPCs "deco" do mapa 0, MapDefinition ids 9 a 13).
# Requer o mesmo namespace da Mestra Oriel (kezor_oficios.py): lib, humans, monsters, env, equip, classes2, export,
# heroes2, midpoly e heroes3. Frente -Y, origem nos pés, Body -> Head, ArmL, ArmR, LegL, LegR com pivô na articulação.
#
# Até aqui os moradores usavam o corpo base de uma classe de herói escolhido pelo nome. Agora cada um tem o seu:
#   IrmaVesna      — Irmã Vesna, da capela: hábito cinza-cinza de lã, véu, cordão na cintura, lume da capela na mão.
#   CavalaricoDoran — Cavalariço Doran: camisa de linho, colete de couro, chapéu de palha, balde e escova de lagarto.
#   VelhaMoira     — Velha Moira: xale de tricô, saia longa, avental, coque grisalho, curvada sobre a bengala.
#   MestreTalo     — Mestre Talo, o Escriba: túnica longa azul-ardósia gorro, óculos redondos,
#                    pena atrás da orelha, livro aberto na mão e porta-rolos nas costas.
#   PequenoBento   — Pequeno Bento: túnica curta, bermuda, sacola, espada de pau; o cliente reduz para tamanho de criança.
#
# Uso no Blender:
#   exec(open(D + 'kezor_moradores.py', encoding='utf-8').read(), G)
#   G['build_moradores']()   # monta os cinco, aplica o passe de forma e o mid poly e devolve os nomes
#   G['export_v2'](['IrmaVesna', 'CavalaricoDoran', 'VelhaMoira', 'MestreTalo', 'PequenoBento'])
import math

MORADORES = ['IrmaVesna', 'CavalaricoDoran', 'VelhaMoira', 'MestreTalo', 'PequenoBento']


def _mor_mats():
    return dict(
        habit=mat('VesnaRobe', '#6c6862'),          # 'Robe' no nome: o passe de forma dá as dobras
        habitD=mat('VesnaRobeDark', '#4e4a46'),
        veil=mat('VesnaVeil', '#d6cfc0'),
        veilD=mat('VesnaVeilDark', '#a8a092'),
        cord=mat('VesnaCord', '#8a6a40'),
        brass=mat('MoradorBrass', '#a0783e', rough=0.45, metal=0.5),
        iron=mat('MoradorIron', '#3c3a38', rough=0.55, metal=0.45),
        glass=mat('MoradorLanternGlass', '#ffb460', emit=2.2),   # lume (emissivo)
        skin=mat('MoradorSkin', '#c09a7c'),
        skinD=mat('MoradorSkinTan', '#a37a5a'),
        skinO=mat('MoradorSkinOld', '#c4a28a'),
        linen=mat('DoranLinen', '#b8a888'),
        linenD=mat('DoranLinenDark', '#8e8068'),
        vest=mat('DoranVest', '#5a3e28'),
        pantsB=mat('DoranPants', '#4a4436'),
        boot=mat('MoradorBoot', '#3a2a1e'),
        straw=mat('DoranStraw', '#c8a860'),
        strawD=mat('DoranStrawDark', '#9c7e40'),
        wood=mat('MoradorWood', '#6a4a2e'),
        woodD=mat('MoradorWoodDark', '#4a3220'),
        bristle=mat('DoranBristle', '#2e2620'),
        hairB=mat('DoranHair', '#4a3020'),
        shawl=mat('MoiraShawlCape', '#7a4a3c'),    # 'Cape': dobras no xale
        shawlL=mat('MoiraShawlStitch', '#a06a4e'),
        skirt=mat('MoiraSkirtRobe', '#3e3a44'),
        apron=mat('MoiraApron', '#9a9280'),
        blouse=mat('MoiraBlouse', '#8a7e6a'),
        hairG=mat('MoiraHairGrey', '#bdb6ac'),
        robe=mat('TaloRobe', '#3e4a5a'),
        robeD=mat('TaloRobeDark', '#2c3542'),
        ink=mat('TaloInk', '#1c1e26'),
        parch=mat('TaloParchment', '#d8c8a0'),
        parchD=mat('TaloParchmentDark', '#b0a078'),
        leather=mat('MoradorLeather', '#4a3424'),
        leatherL=mat('MoradorLeatherLight', '#6a4c34'),
        feather=mat('TaloQuill', '#e8e0d0'),
        cap=mat('TaloCap', '#5a2a2a'),
        lens=mat('TaloLens', '#a8c0c8', rough=0.1, metal=0.2),
        hairT=mat('TaloHair', '#5a5048'),
        kid=mat('BentoTunic', '#5a7046'),
        kidD=mat('BentoTunicDark', '#40523a'),
        shorts=mat('BentoShorts', '#6a5238'),
        hairK=mat('BentoHairDark', '#5a3a22'),
        satchel=mat('BentoSatchel', '#7a5434'),
    )


def _pivs(ax, lx):
    piv = dict(PIV)
    piv['ArmL'] = (ax, 0, 1.40); piv['ArmR'] = (-ax, 0, 1.40)
    piv['LegL'] = (lx, 0, 0.92); piv['LegR'] = (-lx, 0, 0.92)
    return piv


def _long_robe(b, m, mD, hem=0.1, flare=1.0, front_open=False):
    """Túnica até os pés por cima do corpo: alarga da cintura para a barra (as pernas ficam dentro)."""
    rings = [(0, 0.01, hem, 0.27 * flare, 0.22 * flare, 2.4), (0, 0.008, hem + 0.06, 0.262 * flare, 0.214 * flare, 2.4),
             (0, 0.006, 0.4, 0.236 * flare, 0.19 * flare, 2.4), (0, 0.004, 0.7, 0.212, 0.16, 2.5),
             (0, 0.0, 0.96, 0.19, 0.13, 2.6), (0, 0.0, 1.06, 0.176, 0.118, 2.5)]
    if front_open:
        loft(b, rings, [mD, m, m, m, m], arc=(-150, 150))
    else:
        loft(b, rings, [mD, m, m, m, m])


# ================================================================ Irmã Vesna
def _lanterna(a, M, x):
    """Lume da capela: lanterna de latão com vidro aceso, pendurada da mão por uma alça."""
    c = (x, -0.06, 0.52)
    a.seg((x, -0.02, 0.72), (x, -0.05, 0.66), 0.012, M['iron'], d=0.012)                     # alça
    loft(a, [(c[0], c[1], 0.66, 0.0, 0.0), (c[0], c[1], 0.64, 0.05, 0.05, 2.0), (c[0], c[1], 0.62, 0.06, 0.06, 2.0)],
         M['brass'], n=8)                                                                    # tampa
    loft(a, [(c[0], c[1], 0.46, 0.05, 0.05, 2.0), (c[0], c[1], 0.62, 0.05, 0.05, 2.0)], M['glass'], n=8)
    for k in range(4):                                                                       # grades
        ang = math.pi / 4 + k * math.pi / 2
        px, py = c[0] + math.cos(ang) * 0.052, c[1] + math.sin(ang) * 0.052
        a.seg((px, py, 0.455), (px, py, 0.625), 0.01, M['brass'], d=0.01)
    loft(a, [(c[0], c[1], 0.43, 0.064, 0.064, 2.0), (c[0], c[1], 0.46, 0.06, 0.06, 2.0)], M['brass'], n=8)   # base


def irma_vesna(coll, name='IrmaVesna', cat='Npcs'):
    M = _mor_mats()
    P = hparts(1.0)
    W, ax = 0.92, 0.29
    b = P['Body']
    body3(b, M['habit'], M['cord'], M['habit'], M['brass'], w=W)
    _long_robe(b, M['habit'], M['habitD'], flare=0.95)
    # escapulário: faixa mais escura na frente e nas costas, até o joelho
    for y, s in ((-0.13, -1), (0.13, 1)):
        b.seg((0, y + s * 0.0, 1.38), (0, y * 1.5, 0.55), 0.17, M['habitD'], w2=0.2, d=0.012, up=(0, 1, 0))
    # cordão de três nós caindo do lado esquerdo
    loft(b, [(0, 0, 1.03, 0.186, 0.124, 2.5), (0, 0, 1.05, 0.19, 0.128, 2.5)], M['cord'])
    for k in range(3):
        blob(b, (0.08, -0.13, 0.96 - k * 0.11), 0.016, M['cord'], n=6, rings=3)
    b.seg((0.08, -0.13, 1.03), (0.08, -0.13, 0.7), 0.012, M['cord'], d=0.012)
    # pingente da chama no peito
    b.seg((0, -0.135, 1.27), (0, -0.14, 1.19), 0.034, M['brass'], w2=0.004, d=0.008, up=(0, 1, 0))
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = ax * side
        arm3(a, x, M['habit'], M['habit'], M['skin'], w=W)
        # manga larga em sino
        loft(a, [(x, -0.004, 0.84, 0.07, 0.074, 2.2), (x, -0.004, 0.9, 0.064, 0.068, 2.2), (x, -0.002, 1.02, 0.056, 0.06, 2.3)],
             M['habitD'], caps=False)
    _lanterna(P['ArmL'], M, ax)
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        leg3(P[part], 0.11 * side, M['habitD'], M['habitD'], M['boot'])
    h = P['Head']
    head3(h, M['skin'], hair=None)
    # véu: touca branca rente ao rosto e manto cinza-claro caindo nos ombros
    loft(h, [(0, 0.004, 1.55, 0.118, 0.13, 2.3), (0, 0.0, 1.62, 0.122, 0.132, 2.3), (0, 0.004, 1.7, 0.116, 0.126, 2.2),
             (0, 0.008, 1.76, 0.08, 0.092, 2.1), (0, 0.01, 1.79, 0.0, 0.0)], M['veil'], arc=(64, 296))
    loft(h, [(0, 0.04, 1.3, 0.2, 0.15, 2.4), (0, 0.03, 1.42, 0.17, 0.14, 2.4), (0, 0.02, 1.56, 0.132, 0.142, 2.3),
             (0, 0.014, 1.7, 0.126, 0.136, 2.2), (0, 0.012, 1.8, 0.07, 0.08, 2.1), (0, 0.012, 1.81, 0.0, 0.0)],
         M['veilD'], arc=(40, 320))
    return finish(name, cat, coll, P, piv=_pivs(ax, 0.11))


# ================================================================ Cavalariço Doran
def _balde(a, M, x):
    """Balde de madeira com aros de ferro, na mão direita."""
    c = (x, -0.02, 0.46)
    a.seg((x, -0.02, 0.72), (x, -0.02, 0.6), 0.01, M['iron'], d=0.01)
    loft(a, [(c[0], c[1], 0.36, 0.09, 0.09, 2.0), (c[0], c[1], 0.56, 0.11, 0.11, 2.0)], M['wood'], n=10)
    for z, r in ((0.39, 0.096), (0.53, 0.108)):
        loft(a, [(c[0], c[1], z, r, r, 2.0), (c[0], c[1], z + 0.018, r + 0.002, r + 0.002, 2.0)], M['iron'], n=10, caps=False)
    a.seg((x - 0.11, -0.02, 0.56), (x, -0.02, 0.62), 0.008, M['iron'], d=0.008)
    a.seg((x + 0.11, -0.02, 0.56), (x, -0.02, 0.62), 0.008, M['iron'], d=0.008)


def _escova(a, M, x):
    """Escova de cerdas duras para as escamas dos lagartos, na mão esquerda."""
    a.tf(loc=(x, -0.06, 0.7), rot=(0, 0, 0))
    a.box((0, 0, 0), (0.07, 0.15, 0.035), M['woodD'])
    a.box((0, 0, -0.03), (0.06, 0.14, 0.03), M['bristle'], top=(0.85, 0.9))
    a.reset()


def cavalarico_doran(coll, name='CavalaricoDoran', cat='Npcs'):
    M = _mor_mats()
    P = hparts(1.0)
    W, ax = 1.04, 0.315
    b = P['Body']
    body3(b, M['linen'], M['leather'], M['pantsB'], M['iron'], w=W)
    # colete de couro aberto na frente
    loft(b, [(0, 0, 1.04, 0.19 * W, 0.124, 2.5), (0, -0.004, 1.18, 0.182 * W, 0.12, 2.4), (0, -0.01, 1.27, 0.208 * W, 0.132, 2.5),
             (0, -0.006, 1.34, 0.214 * W, 0.126, 2.7), (0, 0.0, 1.395, 0.196 * W, 0.11, 3.0)], M['vest'], arc=(24, 336))
    for xs in (-1, 1):   # bolsos com tampa
        cbox(b, (xs * 0.1, -0.13, 1.12), (0.07, 0.014, 0.06), M['leatherL'], bev=0.006)
    # corda enrolada no ombro esquerdo, cruzando o peito
    b.tf(loc=(0.02, 0.0, 1.22), rot=(0, -38, 0))
    loft(b, [(0, 0, -0.035, 0.232, 0.15, 2.0), (0, 0, -0.02, 0.252, 0.17, 2.0), (0, 0, 0.02, 0.252, 0.17, 2.0),
             (0, 0, 0.035, 0.232, 0.15, 2.0)], M['cord'], n=18)
    b.reset()
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = ax * side
        arm3(a, x, M['linen'], M['skinD'], M['skinD'], w=1.05)
        loft(a, [(x + 0.004, 0.0, 1.1, 0.058, 0.062, 2.2), (x + 0.004, 0.0, 1.12, 0.066, 0.07, 2.2),
                 (x + 0.004, 0.0, 1.15, 0.064, 0.068, 2.2)], M['linenD'])                     # manga arregaçada
    _escova(P['ArmL'], M, ax)
    _balde(P['ArmR'], M, -ax)
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        lg = P[part]
        x = 0.12 * side
        leg3(lg, x, M['pantsB'], M['pantsB'], M['boot'], M['leather'])
        blob(lg, (x + side * 0.02, -0.06, 0.6), 0.03, M['linenD'], n=6, rings=3, sq=(1.2, 0.5, 1))   # remendo
    h = P['Head']
    head3(h, M['skinD'], hair=M['hairB'], style='short', beard=True)
    # chapéu de palha de aba larga, um pouco caído para trás
    h.tf(loc=(0, 0.02, 1.72), rot=(-8, 0, 0))
    loft(h, [(0, 0, -0.02, 0.27, 0.27, 2.0), (0, 0, 0.0, 0.28, 0.28, 2.0), (0, 0, 0.012, 0.25, 0.25, 2.0),
             (0, 0, 0.02, 0.12, 0.124, 2.1), (0, 0, 0.1, 0.11, 0.114, 2.2), (0, 0, 0.13, 0.09, 0.094, 2.1), (0, 0, 0.14, 0.0, 0.0)],
         [M['strawD'], M['straw'], M['straw'], M['straw'], M['straw'], M['strawD']], n=18)
    loft(h, [(0, 0, 0.025, 0.121, 0.125, 2.1), (0, 0, 0.05, 0.119, 0.123, 2.1)], M['leather'], caps=False)   # fita
    h.reset()
    blob(h, (-0.11, -0.02, 1.62), 0.014, M['straw'], n=6, rings=3, sq=(0.4, 2.4, 0.4))       # palha no canto da boca
    return finish(name, cat, coll, P, piv=_pivs(ax, 0.12))


# ================================================================ Velha Moira
def velha_moira(coll, name='VelhaMoira', cat='Npcs'):
    M = _mor_mats()
    P = hparts(1.0)
    W, ax = 0.9, 0.285
    b = P['Body']
    body3(b, M['blouse'], M['cord'], M['skirt'], M['brass'], w=W)
    _long_robe(b, M['skirt'], tone(M['skirt'], 0.75), hem=0.08, flare=1.02)
    # avental de linho com barra
    loft(b, [(0, -0.01, 0.3, 0.22, 0.2, 2.4), (0, -0.01, 0.6, 0.2, 0.17, 2.5), (0, -0.004, 0.95, 0.194, 0.136, 2.6),
             (0, 0, 1.06, 0.182, 0.124, 2.5)], [M['apron'], M['apron'], M['apron']], arc=(-55, 55))
    # xale de tricô: triângulo nas costas, pontas cruzadas na frente e presas por um broche
    loft(b, [(0, 0.03, 0.98, 0.1, 0.08, 2.2), (0, 0.02, 1.12, 0.17, 0.14, 2.3), (0, 0.01, 1.26, 0.22, 0.15, 2.5),
             (0, 0.0, 1.36, 0.23, 0.14, 2.7), (0, 0.006, 1.43, 0.15, 0.1, 2.4)], M['shawl'], arc=(-200, 20))
    loft(b, [(0, 0.03, 0.98, 0.1, 0.08, 2.2), (0, 0.02, 1.12, 0.17, 0.14, 2.3), (0, 0.01, 1.26, 0.22, 0.15, 2.5),
             (0, 0.0, 1.36, 0.23, 0.14, 2.7), (0, 0.006, 1.43, 0.15, 0.1, 2.4)], M['shawl'], arc=(-20, 200))
    for k in range(6):   # franja na barra do xale (costas)
        a = math.radians(120 + k * 24)
        b.seg((math.sin(a) * 0.12, -math.cos(a) * 0.1 + 0.02, 1.0), (math.sin(a) * 0.12, -math.cos(a) * 0.1 + 0.03, 0.93),
              0.012, M['shawlL'], d=0.008)
    loft(b, [(0, 0.004, 1.3, 0.226, 0.152, 2.6), (0, 0.004, 1.315, 0.23, 0.156, 2.6)], M['shawlL'], caps=False)   # ponto
    blob(b, (0, -0.15, 1.24), 0.024, M['brass'], n=8, rings=4, sq=(1, 0.5, 1))
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = ax * side
        arm3(a, x, M['blouse'], M['blouse'], M['skinO'], w=0.92)
    # bengala torta de raiz na mão direita, apoiada um pouco à frente
    a = P['ArmR']
    x = -ax
    a.seg((x, -0.04, 0.74), (x - 0.02, -0.12, 0.0), 0.034, M['woodD'], w2=0.026, d=0.034, d2=0.026)
    blob(a, (x, -0.035, 0.77), 0.04, M['wood'], n=8, rings=4, sq=(1.3, 1, 0.8))              # castão nodoso
    for z in (0.3, 0.52):
        blob(a, (x - 0.01, -0.08 - (0.74 - z) * 0.05, z), 0.022, M['woodD'], n=6, rings=3)
    # cesto pequeno de ervas no braço esquerdo
    a = P['ArmL']
    loft(a, [(ax + 0.03, -0.04, 0.86, 0.07, 0.06, 2.4), (ax + 0.03, -0.04, 0.96, 0.09, 0.07, 2.4)], M['strawD'], n=10)
    for k in range(4):
        blob(a, (ax + 0.0 + k * 0.02, -0.04, 0.98), 0.025, mat('MoiraHerbs', '#5a7040'), n=6, rings=3)
    a.seg((ax - 0.05, -0.04, 0.96), (ax + 0.1, -0.04, 0.96), 0.012, M['wood'], d=0.06, up=(0, 0, 1))
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        leg3(P[part], 0.105 * side, M['skirt'], M['skirt'], M['boot'])
    h = P['Head']
    head3(h, M['skinO'], hair=M['hairG'], style='short')
    # coque no alto da nuca, preso por um grampo
    blob(h, (0, 0.1, 1.72), 0.058, M['hairG'], n=10, rings=6, sq=(1, 0.9, 0.85))
    h.seg((-0.07, 0.11, 1.74), (0.07, 0.1, 1.71), 0.008, M['woodD'], d=0.008)
    for xs in (-1, 1):   # rugas: bolsas sob os olhos e maçãs caídas
        blob(h, (xs * 0.05, -0.11, 1.6), 0.016, tone(M['skinO'], 0.9), n=8, rings=3, sq=(1.3, 0.35, 0.4))
    return finish(name, cat, coll, P, piv=_pivs(ax, 0.105))


# ================================================================ Mestre Talo, o Escriba
def _livro(a, M, x):
    """Livro aberto apoiado no antebraço esquerdo, páginas para cima."""
    a.tf(loc=(x - 0.06, -0.12, 0.86), rot=(-28, 0, 0))
    for s in (-1, 1):
        a.box((s * 0.075, 0, 0), (0.15, 0.2, 0.012), M['leather'])
        a.box((s * 0.07, 0, 0.012), (0.135, 0.185, 0.018), M['parch'], top=(0.95, 0.97))
        for k in range(4):
            a.box((s * 0.07, -0.06 + k * 0.035, 0.022), (0.1, 0.006, 0.002), M['ink'])
    a.box((0, 0, 0.0), (0.02, 0.2, 0.02), M['leatherL'])
    a.reset()


def mestre_talo(coll, name='MestreTalo', cat='Npcs'):
    M = _mor_mats()
    P = hparts(1.0)
    W, ax = 0.96, 0.3
    b = P['Body']
    body3(b, M['robe'], M['leather'], M['robe'], M['brass'], w=W)
    _long_robe(b, M['robe'], M['robeD'], hem=0.09, flare=0.92)
    # gola alta e faixa central bordada
    loft(b, [(0, 0.006, 1.4, 0.1, 0.08, 2.2), (0, 0.006, 1.46, 0.094, 0.074, 2.2)], M['robeD'], caps=False)
    b.seg((0, -0.135, 1.38), (0, -0.2, 0.12), 0.07, M['robeD'], w2=0.11, d=0.01, up=(0, 1, 0))
    for k in range(5):
        cbox(b, (0, -0.142 - k * 0.012, 1.3 - k * 0.24), (0.03, 0.006, 0.03), M['brass'], bev=0.004)
    # porta-rolos de couro nas costas, com rolos aparecendo
    b.seg((0.12, 0.16, 0.9), (-0.12, 0.17, 1.42), 0.09, M['leather'], d=0.09)
    for k, (dx, dz) in enumerate(((0.0, 0.0), (0.03, 0.02), (-0.025, 0.03))):
        b.seg((-0.12 + dx, 0.17, 1.42 + dz), (-0.15 + dx, 0.175, 1.52 + dz), 0.03, M['parch'], d=0.03)
    b.seg((0.1, -0.12, 1.36), (0.14, 0.14, 0.92), 0.018, M['leatherL'], d=0.008)              # alça
    # tinteiro e penas presos ao cinto
    loft(b, [(0.14, -0.1, 0.98, 0.028, 0.028, 2.0), (0.14, -0.1, 1.03, 0.028, 0.028, 2.0), (0.14, -0.1, 1.045, 0.014, 0.014, 2.0)],
         M['ink'], n=8)
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = ax * side
        arm3(a, x, M['robe'], M['robe'], M['skin'], w=0.96)
        loft(a, [(x, -0.004, 0.82, 0.068, 0.072, 2.2), (x, -0.004, 0.9, 0.062, 0.066, 2.2)], M['robeD'], caps=False)
    _livro(P['ArmL'], M, ax)
    # pena na mão direita
    P['ArmR'].seg((-ax, -0.05, 0.72), (-ax + 0.02, -0.1, 0.92), 0.03, M['feather'], w2=0.004, d=0.006, up=(1, 0, 0))
    blob(P['ArmR'], (-ax, -0.03, 0.72), 0.012, M['ink'], n=6, rings=3)
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        leg3(P[part], 0.11 * side, M['robeD'], M['robeD'], M['boot'])
    h = P['Head']
    head3(h, M['skin'], hair=M['hairT'], style='short', beard=True)
    # gorro de feltro vinho, óculos redondos de latão e pena atrás da orelha
    loft(h, [(0, 0.008, 1.69, 0.116, 0.126, 2.2), (0, 0.01, 1.73, 0.11, 0.12, 2.2), (0, 0.012, 1.77, 0.08, 0.09, 2.1),
             (0, 0.012, 1.79, 0.0, 0.0)], M['cap'], n=14)
    for xs in (-1, 1):
        cx = xs * 0.05
        for k in range(8):
            a0, a1 = 2 * math.pi * k / 8, 2 * math.pi * (k + 1) / 8
            h.seg((cx + math.cos(a0) * 0.026, -0.13, 1.622 + math.sin(a0) * 0.022),
                  (cx + math.cos(a1) * 0.026, -0.13, 1.622 + math.sin(a1) * 0.022), 0.006, M['brass'], d=0.006)
        blob(h, (cx, -0.128, 1.622), 0.022, M['lens'], n=8, rings=3, sq=(1.1, 0.12, 0.95))
        h.seg((xs * 0.078, -0.128, 1.626), (xs * 0.11, -0.02, 1.63), 0.005, M['brass'], d=0.005)
    h.seg((-0.003, -0.13, 1.625), (0.003, -0.13, 1.625), 0.006, M['brass'], d=0.012)
    h.seg((0.11, 0.02, 1.58), (0.1, 0.06, 1.74), 0.024, M['feather'], w2=0.004, d=0.004, up=(1, 0, 0))
    return finish(name, cat, coll, P, piv=_pivs(ax, 0.11))


# ================================================================ Pequeno Bento
def pequeno_bento(coll, name='PequenoBento', cat='Npcs'):
    """Feito no tamanho de adulto (o mesmo esqueleto): o cliente reduz o modelo para 0,68. A cabeça já sai um pouco maior."""
    M = _mor_mats()
    P = hparts(1.0)
    W, ax = 0.95, 0.3
    b = P['Body']
    body3(b, M['kid'], M['leather'], M['shorts'], M['brass'], w=W)
    # barra da túnica curta, solta sobre o cinto
    loft(b, [(0, 0, 0.86, 0.19, 0.14, 2.4), (0, 0, 0.92, 0.186, 0.13, 2.4), (0, 0, 1.0, 0.18, 0.12, 2.5)], M['kidD'], caps=False)
    # sacola de lado com a alça cruzada e uma maçã aparecendo
    b.seg((0.1, -0.13, 1.37), (-0.16, -0.1, 1.0), 0.03, M['leather'], d=0.01, up=(0, 1, 0))
    b.seg((-0.1, 0.12, 1.37), (-0.16, 0.06, 1.0), 0.03, M['leather'], d=0.01, up=(0, 1, 0))
    cbox(b, (-0.2, -0.02, 0.95), (0.06, 0.16, 0.13), M['satchel'], bev=0.02)
    blob(b, (-0.2, -0.04, 1.04), 0.03, mat('BentoApple', '#a0402a'), n=8, rings=4)
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = ax * side
        arm3(a, x, M['kid'], M['skin'], M['skin'], w=0.94)
    # espada de pau: dois sarrafos amarrados, erguida na mão direita
    a = P['ArmR']
    x = -ax
    a.seg((x, -0.03, 0.74), (x, -0.08, 1.22), 0.04, M['wood'], w2=0.032, d=0.018, up=(1, 0, 0))
    a.seg((x - 0.09, -0.04, 0.82), (x + 0.09, -0.04, 0.82), 0.028, M['woodD'], d=0.024)
    for z in (0.81, 0.83):
        loft(a, [(x, -0.04, z, 0.024, 0.02, 2), (x, -0.04, z + 0.008, 0.024, 0.02, 2)], M['cord'], n=6)
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        lg = P[part]
        x = 0.11 * side
        leg3(lg, x, M['shorts'], M['skin'], M['boot'], M['linenD'])
        blob(lg, (x, -0.06, 0.55), 0.022, tone(M['skin'], 0.8, '_Ralado'), n=6, rings=3, sq=(1, 0.4, 1))   # joelho ralado
    h = P['Head']
    head3(h, M['skin'], hair=M['hairK'], style='spiky')
    for xs in (-1, 1):   # sardas
        for k in range(3):
            blob(h, (xs * (0.045 + k * 0.012), -0.112, 1.585 + (k % 2) * 0.01), 0.005, tone(M['skin'], 0.78, '_Sarda'),
                 n=6, rings=3, sq=(1, 0.3, 1))
    r = finish(name, cat, coll, P, piv=_pivs(ax, 0.11))
    hd = bpy.data.objects.get(name + '.Head')
    if hd is not None:
        hd.scale = (1.14, 1.14, 1.14)
    return r


def build_moradores():
    """Monta os cinco moradores lado a lado na coleção Npcs, aplica o passe de forma e o mid poly e devolve os nomes."""
    c = collection('Npcs')
    out = []
    for i, fn in enumerate((irma_vesna, cavalarico_doran, velha_moira, mestre_talo, pequeno_bento)):
        r = fn(c)
        r.location = (230 + i * 2.0, 10, 0)
        shape_pass(r)
        midpoly(r, level=0, sharp_deg=70)
        out.append(r.name)
    return out
