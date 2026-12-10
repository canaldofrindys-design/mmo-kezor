# Kezor — Direção 2.0: fauna mansa do Vale (AmbientFauna.cs). O Bosque Cinzento tinha corvos no céu e nada vivo no chão.
#   Cervo  — cervo macho (~1,6 m do focinho à cauda, 1 m na cernelha) com galhada; pescoço e cabeça num filho (Cabeca, pivô na
#            base do pescoço) para baixar a cabeça e pastar; as quatro patas como filhos (Pata0..Pata3, pivô no ombro e no
#            quadril; 0 = dianteira esq., 1 = dianteira dir., 2 = traseira esq., 3 = traseira dir.) para andar e correr.
#   Corca  — a fêmea: mais baixa, sem galhada, orelhas maiores. Mesma hierarquia.
#   Coelho — coelho-bravo agachado (~0,35 m), peça única: o jogo faz o pulo mexendo o corpo inteiro.
#   LebreNeve — o mesmo coelho com a pelagem clara de inverno (Pico da Geada).
#   CabraMontes — cabra-montesa da Escarpa: corpo do cervo mais baixo e cheio, chifres curvos para trás, barbicha; mesmos pivôs.
#   Rato — rato de masmorra (~0,25 m sem a cauda), peça única: corre em disparadas curtas como o lagarto.
#   Lagarto— lagarto das dunas (~0,5 m com a cauda), rente ao chão; peça única (o jogo faz a corrida e o rabear).
#   Sapo   — sapo do brejo (~0,22 m) sentado na margem das poças dos pântanos; peça única (o jogo faz o salto para a água).
# Origem no chão, entre as patas; frente -Y (focinho). Pelagem em tons de terra dessaturados (paleta sóbria da Direção 2.0).
# Requer o namespace do kezor_monsters2.py (B, mat, loft, env_single, midpoly, collection).
#
# Uso no Blender:
#   exec(open(D + 'kezor_fauna.py', encoding='utf-8').read(), G)
#   G['build_fauna']()
#   G['export_v2'](FAUNA)   # Environment/
import math
from mathutils import Matrix, Vector

FAUNA = ['Cervo', 'Corca', 'Coelho', 'Sapo', 'Lagarto', 'LebreNeve', 'CabraMontes', 'Rato']


def _fauna_mats():
    return dict(
        coat=mat('DeerCoat', '#6b5440', rough=0.9),
        coatD=mat('DeerCoatDark', '#4f3e30', rough=0.9),
        belly=mat('DeerBelly', '#a8977c', rough=0.9),
        rump=mat('DeerRump', '#d2c8b4', rough=0.9),
        antler=mat('DeerAntler', '#9c8a6c', rough=0.8),
        hoof=mat('DeerHoof', '#26201c', rough=0.6),
        nose=mat('DeerNose', '#1c1816', rough=0.4),
        eye=mat('DeerEye', '#110f0e', rough=0.2),
        hare=mat('HareFur', '#7a6a58', rough=0.9),
        hareD=mat('HareFurDark', '#5a4c40', rough=0.9),
        hareL=mat('HareBelly', '#c4b8a4', rough=0.9),
        hareTip=mat('HareEarTip', '#2a2420', rough=0.9),
        rat=mat('RatFur', '#4a423c', rough=0.9),
        ratD=mat('RatFurDark', '#302a26', rough=0.9),
        ratSkin=mat('RatSkin', '#8a6a62', rough=0.6),
        goat=mat('GoatFur', '#9a948a', rough=0.95),
        goatD=mat('GoatFurDark', '#5e5850', rough=0.95),
        goatL=mat('GoatFurLight', '#cfcbc2', rough=0.95),
        horn=mat('GoatHorn', '#3a342c', rough=0.7),
        snow=mat('SnowHareFur', '#d8d6d0', rough=0.9),
        snowD=mat('SnowHareFurDark', '#b4b0a8', rough=0.9),
        snowL=mat('SnowHareBelly', '#ecebe6', rough=0.9),
        liz=mat('LizardScale', '#a48a66', rough=0.7),
        lizD=mat('LizardBand', '#6e5a44', rough=0.7),
        lizL=mat('LizardBelly', '#cdbb98', rough=0.7),
        frog=mat('FrogSkin', '#4c5838', rough=0.5),
        frogD=mat('FrogSkinDark', '#333c28', rough=0.5),
        frogL=mat('FrogBelly', '#a09a6e', rough=0.6),
        frogEye=mat('FrogEye', '#b8902e', rough=0.2),
    )


def _leg(M, front, h):
    """Pata a partir do pivô (ombro/quadril, z = 0): coxa larga, canela fina, joelho (dianteira) ou jarrete (traseira) e casco."""
    global ROUND
    old, ROUND = ROUND, False                          # perna fina: facetada não aparece e poupa triângulos
    b = B()
    k = -0.03 if front else 0.06                       # traseira: jarrete para trás
    knee = (0, k, -h * 0.5)
    ank = (0, -0.01 if front else 0.02, -h * 0.88)
    b.seg((0, 0, 0.04), knee, 0.11 if front else 0.14, M['coat'], w2=0.06, d=0.13 if front else 0.17, d2=0.065)
    b.seg(knee, ank, 0.05, M['coatD'], w2=0.035, d=0.055, d2=0.04)
    b.seg(ank, (0, ank[1] - 0.025, -h + 0.035), 0.045, M['coatD'], w2=0.05, d=0.05)
    b.seg((0, ank[1] - 0.03, -h + 0.04), (0, ank[1] - 0.05, -h), 0.06, M['hoof'], w2=0.065, d=0.07, d2=0.075)
    ROUND = old
    return b


def _antlers(b, M, s):
    """Galhada de um lado (s = -1 esq., +1 dir.): haste que abre para trás e para fora, com três pontas para cima."""
    global ROUND
    old, ROUND = ROUND, False
    p0 = (s * 0.05, 0.02, 0.08)
    p1 = (s * 0.16, 0.07, 0.2)
    p2 = (s * 0.27, 0.13, 0.31)
    p3 = (s * 0.31, 0.22, 0.41)
    b.seg(p0, p1, 0.04, M['antler'], w2=0.032)
    b.seg(p1, p2, 0.032, M['antler'], w2=0.026)
    b.seg(p2, p3, 0.026, M['antler'], w2=0.01)
    b.seg(p1, (s * 0.17, -0.05, 0.3), 0.024, M['antler'], w2=0.008)          # ponta da frente
    b.seg(p2, (s * 0.37, 0.07, 0.42), 0.022, M['antler'], w2=0.008)          # ponta de fora
    b.seg((s * 0.29, 0.18, 0.36), (s * 0.24, 0.2, 0.47), 0.02, M['antler'], w2=0.007)
    ROUND = old


def _horns(b, M, s):
    """Chifre de cabra-montesa de um lado: sobe da testa e curva para trás e para fora, em gomos que afinam."""
    global ROUND
    old, ROUND = ROUND, False
    pts = [(s * 0.035, 0.0, 0.06), (s * 0.06, 0.05, 0.16), (s * 0.09, 0.14, 0.22), (s * 0.12, 0.24, 0.2), (s * 0.13, 0.3, 0.13)]
    ws = [0.042, 0.038, 0.032, 0.024, 0.012]
    for i in range(len(pts) - 1):
        b.seg(pts[i], pts[i + 1], ws[i], M['horn'], w2=ws[i + 1], d=ws[i] * 1.15)
    ROUND = old


def _head(M, buck, goat=False):
    """Pescoço e cabeça a partir da base do pescoço (pivô): sobe e vai para a frente; focinho afinado, orelhas, olhos."""
    b = B()
    # pescoço: loft inclinado (base larga no peito, garganta fina)
    b.tf(loc=(0, 0.02, 0.0), rot=(38, 0, 0))   # z local sobe inclinado para a frente (-Y)
    loft(b, [(0, 0.0, -0.05, 0.11, 0.14, 2.1), (0, 0.0, 0.14, 0.09, 0.12, 2.1), (0, 0.0, 0.36, 0.072, 0.092, 2.1),
             (0, 0.0, 0.5, 0.068, 0.082, 2.1)], [M['coat'], M['coat'], M['coatD']], n=10, caps=False)
    b.reset()
    hz, hy = 0.43, -0.33                          # centro do crânio
    # crânio e focinho ao longo de -Y
    b.tf(loc=(0, hy + 0.06, hz), rot=(90, 0, 0))
    loft(b, [(0, 0.0, 0.0, 0.0, 0.0), (0, 0.0, 0.02, 0.075, 0.08, 2.1), (0, 0.0, 0.1, 0.08, 0.085, 2.1),
             (0, -0.015, 0.2, 0.06, 0.06, 2.1), (0, -0.03, 0.28, 0.04, 0.045, 2.1), (0, -0.035, 0.31, 0.0, 0.0)],
         [M['coat'], M['coat'], M['coat'], M['coatD'], M['nose']], n=10)
    b.reset()
    b.seg((0, hy - 0.1, hz - 0.075), (0, hy - 0.22, hz - 0.075), 0.045, M['belly'], w2=0.03, d=0.025)    # queixo claro
    b.ico((0, hy - 0.255, hz - 0.035), (0.03, 0.02, 0.022), M['nose'], seed=5)                            # ponta do focinho
    for s in (-1, 1):
        b.ico((s * 0.062, hy - 0.01, hz + 0.025), (0.016, 0.016, 0.016), M['eye'], seed=6)
        # orelha em folha, dois lados
        L = 0.09 if goat else 0.13 if buck else 0.15
        base = (s * 0.06, hy + 0.06, hz + 0.06)
        tip = (s * (0.06 + L * 0.9), hy + 0.1, hz + 0.06 + L * 0.45)
        mid = ((base[0] + tip[0]) / 2, (base[1] + tip[1]) / 2, (base[2] + tip[2]) / 2)
        o = 0.006
        verts = [(base[0], base[1] - 0.03, base[2] - o), (mid[0], mid[1] - 0.04, mid[2] + 0.015 - o), (tip[0], tip[1], tip[2] - o),
                 (mid[0], mid[1] + 0.035, mid[2] - 0.02 - o), (base[0], base[1] + 0.025, base[2] - o),
                 (base[0], base[1] - 0.03, base[2] + o), (mid[0], mid[1] - 0.04, mid[2] + 0.015 + o), (tip[0], tip[1], tip[2] + o),
                 (mid[0], mid[1] + 0.035, mid[2] - 0.02 + o), (base[0], base[1] + 0.025, base[2] + o)]
        f_out = [[0, 1, 2, 3, 4]] if s > 0 else [[4, 3, 2, 1, 0]]
        f_in = [[9, 8, 7, 6, 5]] if s > 0 else [[5, 6, 7, 8, 9]]
        b.poly(verts, f_out + f_in, M['coat'])
    if goat:
        b.tf(loc=(0, hy + 0.02, hz + 0.04), rot=(0, 0, 0))
        for s in (-1, 1):
            _horns(b, M, s)
        b.reset()
        b.seg((0, hy - 0.16, hz - 0.09), (0, hy - 0.13, hz - 0.22), 0.05, M['belly'], w2=0.012, d=0.03)   # barbicha
    elif buck:
        b.tf(loc=(0, hy + 0.04, hz + 0.05), rot=(0, 0, 0))
        for s in (-1, 1):
            _antlers(b, M, s)
        b.reset()
    return b


def _deer(coll, name, buck, goat=False):
    M = _fauna_mats()
    if goat:   # cabra-montesa: pelagem cinza de pedra, ventre e espelho claros, patas escuras
        M = dict(M, coat=M['goat'], coatD=M['goatD'], belly=M['goatL'], rump=M['goatL'])
    sc = 0.8 if goat else 1.0 if buck else 0.88
    b = B()
    sh = (0.86 if goat else 0.98) * sc            # altura do dorso (a cabra tem perna curta e tronco cheio)
    # tronco deitado ao longo de -Y (z local → -Y; y local → +Z): do quadril ao peito
    b.tf(loc=(0, 0.42 * sc, sh - 0.2 * sc), rot=(90, 0, 0))
    loft(b, [(0, 0.0, 0.0, 0.0, 0.0), (0, 0.0, 0.04 * sc, 0.12 * sc, 0.14 * sc, 2.0), (0, 0.01, 0.16 * sc, 0.17 * sc, 0.2 * sc, 2.05),
             (0, -0.01, 0.42 * sc, 0.16 * sc, 0.19 * sc, 2.05), (0, 0.0, 0.64 * sc, 0.17 * sc, 0.21 * sc, 2.05),
             (0, 0.02, 0.8 * sc, 0.15 * sc, 0.19 * sc, 2.0), (0, 0.04, 0.9 * sc, 0.0, 0.0)],
         [M['coat'], M['coat'], M['coat'], M['coat'], M['coatD'], M['coatD']], n=12)
    # barriga clara por baixo
    loft(b, [(0, -0.12 * sc, 0.18 * sc, 0.0, 0.0), (0, -0.14 * sc, 0.24 * sc, 0.11 * sc, 0.06 * sc, 2.2),
             (0, -0.15 * sc, 0.56 * sc, 0.12 * sc, 0.07 * sc, 2.2), (0, -0.13 * sc, 0.72 * sc, 0.0, 0.0)], M['belly'], n=10)
    b.reset()
    # espelho branco da anca e rabinho
    b.ico((0, 0.47 * sc, sh - 0.2 * sc), (0.1 * sc, 0.035 * sc, 0.12 * sc), M['rump'], jit=0.05, seed=11)
    b.seg((0, 0.47 * sc, sh - 0.08 * sc), (0, 0.52 * sc, sh - 0.2 * sc), 0.06 * sc, M['coatD'], w2=0.04 * sc, d=0.04 * sc)
    # pernas: altura do pivô até o chão
    hip_z, sh_z = sh - 0.2 * sc, sh - 0.22 * sc
    legs = []
    for i, (front, s) in enumerate(((True, -1), (True, 1), (False, -1), (False, 1))):
        y = -0.33 * sc if front else 0.33 * sc
        z = sh_z if front else hip_z
        legs.append(('Pata%d' % i, _leg(M, front, z), (s * 0.1 * sc, y, z)))
    if goat:   # pelo comprido pendendo da barriga e do peito
        b.ico((0, 0.0, sh - 0.36 * sc), (0.15 * sc, 0.3 * sc, 0.07 * sc), M['coatD'], jit=0.12, seed=12)
        b.ico((0, -0.3 * sc, sh - 0.3 * sc), (0.11 * sc, 0.09 * sc, 0.1 * sc), M['coat'], jit=0.12, seed=13)
    head = ('Cabeca', _head(M, buck, goat), (0, -0.4 * sc, sh - 0.06 * sc))
    parts = [head] + legs
    r = env_single(name, coll, b, parts)
    # env_single trata a malha do filho como montada no espaço do modelo; estas foram montadas a partir do pivô
    pivots = {pname: pv for pname, _, pv in parts}
    for ch in r.children_recursive:
        pname = ch.name.split('.')[-1]
        if pname in pivots and ch.type == 'MESH':
            ch.data.transform(Matrix.Translation(Vector(pivots[pname])))
            if not buck and not goat and pname == 'Cabeca':
                ch.data.transform(Matrix.Scale(sc, 4))   # corça: cabeça um pouco menor, no mesmo pivô
            if goat and pname == 'Cabeca':
                ch.data.transform(Matrix.Scale(0.95, 4))
    return r


def cervo(coll, name='Cervo'):
    return _deer(coll, name, True)


def corca(coll, name='Corca'):
    return _deer(coll, name, False)


def cabra(coll, name='CabraMontes'):
    return _deer(coll, name, False, goat=True)


def coelho(coll, name='Coelho', snow=False):
    M = _fauna_mats()
    if snow:   # lebre da neve: mesma forma, pelagem de inverno clara; só a ponta das orelhas e os olhos continuam escuros
        M = dict(M, hare=M['snow'], hareD=M['snowD'], hareL=M['snowL'])
    b = B()
    b.ico((0, 0.03, 0.12), (0.085, 0.13, 0.1), M['hare'], jit=0.06, seed=21, sub=2, m2=M['hareD'], share=0.3)   # corpo agachado
    b.ico((0, 0.06, 0.07), (0.07, 0.09, 0.05), M['hareL'], jit=0.04, seed=22)                                      # barriga
    b.ico((0, -0.12, 0.2), (0.055, 0.07, 0.055), M['hare'], jit=0.05, seed=23, sub=2)                              # cabeça
    b.ico((0, -0.185, 0.19), (0.018, 0.014, 0.014), M['hareTip'], seed=24)                                         # focinho
    for s in (-1, 1):
        b.ico((s * 0.042, -0.14, 0.22), (0.012, 0.012, 0.012), M['hareTip'], seed=25)                              # olho
        b.seg((s * 0.022, -0.1, 0.24), (s * 0.05, -0.04, 0.38), 0.034, M['hare'], w2=0.02, d=0.012)                # orelha
        b.seg((s * 0.048, -0.045, 0.37), (s * 0.052, -0.035, 0.395), 0.02, M['hareTip'], w2=0.008, d=0.012)       # ponta escura
        b.seg((s * 0.06, 0.1, 0.03), (s * 0.06, -0.02, 0.01), 0.04, M['hareD'], w2=0.03, d=0.03)                   # pata traseira
        b.seg((s * 0.035, -0.08, 0.08), (s * 0.035, -0.11, 0.01), 0.022, M['hare'], w2=0.018, d=0.022)             # pata dianteira
    b.ico((0, 0.17, 0.12), (0.03, 0.025, 0.03), M['hareL'], seed=26)                                               # rabo branco
    return env_single(name, coll, b)


def lebre_neve(coll, name='LebreNeve'):
    return coelho(coll, name, snow=True)


def sapo(coll, name='Sapo'):
    M = _fauna_mats()
    global ROUND
    old, ROUND = ROUND, False
    try:
        b = B()
        b.ico((0, 0.02, 0.06), (0.07, 0.09, 0.045), M['frog'], jit=0.06, seed=31, sub=2, m2=M['frogD'], share=0.35)   # corpo
        b.ico((0, 0.02, 0.035), (0.06, 0.075, 0.03), M['frogL'], jit=0.04, seed=32)                                    # barriga
        b.ico((0, -0.07, 0.07), (0.06, 0.05, 0.032), M['frog'], jit=0.04, seed=33)                                      # cabeça larga
        for s in (-1, 1):
            b.ico((s * 0.035, -0.075, 0.1), (0.018, 0.018, 0.018), M['frogEye'], seed=34)                               # olho saltado
            b.ico((s * 0.035, -0.08, 0.108), (0.008, 0.008, 0.008), M['frogD'], seed=35)                                # pupila
            # coxa e pé traseiro dobrados ao lado do corpo
            b.seg((s * 0.05, 0.06, 0.05), (s * 0.085, -0.0, 0.03), 0.035, M['frog'], w2=0.025, d=0.03)
            b.seg((s * 0.085, 0.0, 0.025), (s * 0.075, 0.08, 0.008), 0.022, M['frogD'], w2=0.03, d=0.012)
            # braço da frente
            b.seg((s * 0.035, -0.06, 0.045), (s * 0.045, -0.09, 0.005), 0.018, M['frog'], w2=0.022, d=0.012)
        return env_single(name, coll, b)
    finally:
        ROUND = old


def lagarto(coll, name='Lagarto'):
    M = _fauna_mats()
    global ROUND
    old, ROUND = ROUND, False
    try:
        b = B()
        # corpo achatado em três gomos, faixas escuras no dorso, e a cauda afinando em curva leve
        pts = [(0, -0.2, 0.028), (0, -0.12, 0.032), (0, -0.02, 0.034), (0, 0.08, 0.03), (0.015, 0.16, 0.022), (0.035, 0.24, 0.015), (0.03, 0.31, 0.01)]
        ws = [0.05, 0.065, 0.07, 0.055, 0.035, 0.022, 0.01]
        for i in range(len(pts) - 1):
            m = M['lizD'] if i in (1, 3, 5) else M['liz']
            b.seg(pts[i], pts[i + 1], ws[i], m, w2=ws[i + 1], d=0.035 if i < 4 else 0.022, d2=0.03 if i < 3 else 0.015)
        b.seg((0, -0.16, 0.012), (0, 0.06, 0.012), 0.05, M['lizL'], w2=0.04, d=0.012)                       # barriga clara
        b.ico((0, -0.24, 0.03), (0.03, 0.045, 0.022), M['liz'], jit=0.05, seed=41)                            # cabeça
        for s in (-1, 1):
            b.ico((s * 0.022, -0.25, 0.042), (0.008, 0.008, 0.008), M['frogD'], seed=42)                      # olho
            # patas abertas para os lados, cotovelo para cima
            for y, back in ((-0.1, False), (0.06, True)):
                kx, ky = s * 0.07, y + (0.02 if back else -0.02)
                b.seg((s * 0.025, y, 0.025), (kx, ky, 0.035), 0.016, M['liz'], d=0.014)
                b.seg((kx, ky, 0.035), (s * 0.09, ky + (0.03 if back else -0.03), 0.004), 0.013, M['lizD'], w2=0.02, d=0.008)
        return env_single(name, coll, b)
    finally:
        ROUND = old


def rato(coll, name='Rato'):
    M = _fauna_mats()
    global ROUND
    old, ROUND = ROUND, False
    try:
        b = B()
        b.ico((0, 0.02, 0.045), (0.045, 0.085, 0.042), M['rat'], jit=0.08, seed=51, sub=2, m2=M['ratD'], share=0.35)   # corpo em gota
        b.ico((0, -0.075, 0.04), (0.03, 0.04, 0.028), M['rat'], jit=0.05, seed=52)                                      # cabeça
        b.seg((0, -0.1, 0.036), (0, -0.135, 0.028), 0.03, M['rat'], w2=0.008, d=0.024, d2=0.008)                        # focinho
        b.ico((0, -0.138, 0.028), (0.006, 0.006, 0.006), M['ratSkin'], seed=53)                                          # nariz
        for s in (-1, 1):
            b.ico((s * 0.016, -0.1, 0.048), (0.005, 0.005, 0.005), M['frogD'], seed=54)                                   # olho
            b.ico((s * 0.022, -0.07, 0.068), (0.016, 0.006, 0.016), M['ratSkin'], seed=55)                               # orelha redonda
            b.seg((s * 0.03, -0.045, 0.025), (s * 0.034, -0.06, 0.0), 0.012, M['ratD'], d=0.012)                         # pata da frente
            b.seg((s * 0.035, 0.06, 0.03), (s * 0.04, 0.05, 0.0), 0.018, M['ratD'], w2=0.012, d=0.02)                    # pata de trás
        # cauda longa e fina, em curva no chão
        pts = [(0, 0.1, 0.03), (0.02, 0.16, 0.012), (0.05, 0.22, 0.006), (0.06, 0.28, 0.004), (0.045, 0.33, 0.004)]
        for i in range(len(pts) - 1):
            b.seg(pts[i], pts[i + 1], 0.012 - i * 0.002, M['ratSkin'], w2=0.01 - i * 0.002, d=0.01 - i * 0.0018)
        return env_single(name, coll, b)
    finally:
        ROUND = old


def build_fauna():
    """Monta o cervo, a corça, o coelho, o sapo, o lagarto, a lebre da neve, a cabra-montesa e o rato na coleção Environment, enfileirados, e devolve os nomes."""
    c = collection('Environment')
    out = []
    for i, fn in enumerate((cervo, corca, coelho, sapo, lagarto, lebre_neve, cabra, rato)):
        global BIG_SIZE
        old, BIG_SIZE = BIG_SIZE, 0.9             # caixas com 1 segmento por canto: fauna aparece em bando
        try:
            r = fn(c)
        finally:
            BIG_SIZE = old
        r.location = (480 + i * 4, 236, 0)
        midpoly(r, level=0, sharp_deg=40)
        out.append(r.name)
    return out
