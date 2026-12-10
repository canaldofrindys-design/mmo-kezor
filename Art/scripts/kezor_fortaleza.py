# Kezor — Direção 2.0: peças da Fortaleza de Cinzarrubra (mapas 5 e 105; castle-siege.md §3.3; WorldBuilder.Fortress).
#   BraseiroMuralha — braseiro de ferro no alto da muralha, junto do vão de cada portão: tripé de garras, bacia com grades e brasa.
#   EstandarteMuralha — estandarte carmim pendurado para fora da muralha (1,4 × 3,6 m): barra de ferro, pano com a torre da
#                       Fortaleza bordada cor de brasa, franja e a ponta rasgada. A face com o bordado fica em -Y (a frente).
#   PedestalSelo    — pedestal do Selo no centro da Torre do Selo (raio 1,2 m): tambor de pedra com quatro garras de ferro
#                     segurando o Selo, um disco de basalto com a torre entalhada e brasa no anel.
# Requer o mesmo namespace do kezor_monsters2.py (B, mat, loft, blob, env_single, midpoly).
#
# Uso no Blender:
#   exec(open(D + 'kezor_fortaleza.py', encoding='utf-8').read(), G)
#   G['build_fortaleza']()
#   G['export_v2'](['BraseiroMuralha', 'EstandarteMuralha', 'PedestalSelo'])   # Environment/
import math


def _fort_mats():
    return dict(
        stone=mat('SiegeStone', '#665a54', rough=0.95),
        stoneM=mat('SiegeStoneMid', '#524844', rough=0.95),
        stoneD=mat('SiegeStoneDark', '#3e3634', rough=0.95),
        basalt=mat('CitadelBasalt', '#1f1f23', rough=0.95),
        iron=mat('SiegeIron', '#262220', rough=0.6, metal=0.5),
        ironL=mat('SiegeIronWorn', '#4a4440', rough=0.5, metal=0.55),
        banner=mat('SiegeBanner', '#5a1c18'),
        bannerD=mat('SiegeBannerDark', '#3e1412'),
        trim=mat('VarekEmberTrim', '#c4783a', rough=0.5, metal=0.3),
        ember=mat('SiegeEmber', '#e8682a', emit=1.6),
        core=mat('SiegeEmberCore', '#ffb070', emit=2.4),
    )


def braseiro_muralha(coll, name='BraseiroMuralha'):
    M = _fort_mats()
    b = B()
    # tripé de pernas curvas com pés de garra
    for i in range(3):
        a = i * 2 * math.pi / 3
        ca, sa = math.cos(a), math.sin(a)
        b.seg((ca * 0.55, sa * 0.55, 0.02), (ca * 0.42, sa * 0.42, 0.35), 0.09, M['iron'], w2=0.07)
        b.seg((ca * 0.42, sa * 0.42, 0.35), (ca * 0.3, sa * 0.3, 0.62), 0.07, M['iron'], w2=0.06)
        b.seg((ca * 0.55, sa * 0.55, 0.02), (ca * 0.72, sa * 0.72, 0.0), 0.08, M['ironL'], w2=0.02, d=0.05)
    b.lathe((0, 0, 0.3), [(0.32, 0.0), (0.34, 0.05), (0.3, 0.1)], 10, M['ironL'])            # anel que trava as pernas
    # bacia com borda virada e grades
    b.lathe((0, 0, 0.6), [(0.16, 0.0), (0.42, 0.14), (0.62, 0.36), (0.68, 0.44), (0.6, 0.44), (0.52, 0.36)], 12, M['iron'], caps=False)
    b.lathe((0, 0, 0.6), [(0.52, 0.36), (0.0, 0.4)], 12, M['ember'], caps=False)
    for i in range(8):
        a = i * math.pi / 4
        b.seg((math.cos(a) * 0.45, math.sin(a) * 0.45, 0.76), (math.cos(a) * 0.7, math.sin(a) * 0.7, 1.08), 0.04, M['ironL'], d=0.04)
    # brasas e chamas
    for i in range(5):
        a = i * 2 * math.pi / 5 + 0.3
        rr = 0.18 if i else 0.0
        h = 0.55 + (i % 3) * 0.18
        loft(b, [(math.cos(a) * rr, math.sin(a) * rr, 0.98, 0.14, 0.12, 2.0), (math.cos(a) * rr * 1.2, math.sin(a) * rr * 1.2, 0.98 + h * 0.5, 0.1, 0.08, 2.0),
                 (math.cos(a) * rr * 1.5, math.sin(a) * rr * 1.5, 0.98 + h, 0.0, 0.0)], M['core'] if i == 0 else M['ember'], n=6)
    return env_single(name, coll, b)


def estandarte_muralha(coll, name='EstandarteMuralha'):
    """Pano no plano XZ (largura em X), pendurado de uma barra no topo (z = 0); desce até -3,6 m."""
    M = _fort_mats()
    b = B()
    b.seg((-0.85, 0.06, 0.0), (0.85, 0.06, 0.0), 0.07, M['iron'], d=0.07)
    for sx in (-1, 1):
        blob(b, (sx * 0.88, 0.06, 0.0), 0.06, M['ironL'], n=6, rings=3)
        b.seg((sx * 0.6, 0.06, 0.0), (sx * 0.6, 0.06, 0.25), 0.04, M['iron'])                  # argolas da parede
    # pano: duas camadas (frente carmim, costas escuras) com a ponta rasgada em três línguas
    out = [(-0.7, -0.05), (0.7, -0.05), (0.7, -3.0), (0.42, -3.6), (0.2, -3.1), (0.0, -3.45), (-0.25, -3.05), (-0.48, -3.55), (-0.7, -3.0)]
    b.prism(out, 0.03, 0.05, M['banner'], mside=M['bannerD'])
    b.prism(out, 0.05, 0.07, M['bannerD'])
    # franja de brasa no alto e faixas laterais
    b.prism([(-0.7, -0.05), (0.7, -0.05), (0.7, -0.22), (-0.7, -0.22)], 0.018, 0.03, M['trim'])
    for sx in (-1, 1):
        b.prism([(sx * 0.62, -0.22), (sx * 0.7, -0.22), (sx * 0.7, -2.95), (sx * 0.62, -2.95)], 0.018, 0.03, M['trim'])
    # torre da Fortaleza bordada: corpo, ameias, porta
    b.prism([(-0.28, -1.0), (0.28, -1.0), (0.28, -1.85), (-0.28, -1.85)], 0.016, 0.03, M['trim'])
    for xx in (-0.21, 0.0, 0.21):
        b.prism([(xx - 0.07, -0.86), (xx + 0.07, -0.86), (xx + 0.07, -1.0), (xx - 0.07, -1.0)], 0.016, 0.03, M['trim'])
    b.prism([(-0.09, -1.5), (0.09, -1.5), (0.09, -1.85), (-0.09, -1.85)], 0.01, 0.016, M['bannerD'])
    return env_single(name, coll, b)


def pedestal_selo(coll, name='PedestalSelo'):
    M = _fort_mats()
    b = B()
    R = 1.2
    b.lathe((0, 0, 0), [(R, 0.0), (R, 0.12), (R * 0.9, 0.18), (R * 0.85, 0.55), (R * 0.95, 0.62), (R * 0.95, 0.72), (R * 0.8, 0.75)], 12,
            [M['stoneD'], M['stoneD'], M['stone'], M['stoneM'], M['stoneM'], M['stone']])
    # anel de brasa no topo e quatro garras de ferro segurando o Selo
    b.lathe((0, 0, 0.74), [(R * 0.82, 0.0), (R * 0.82, 0.03), (R * 0.72, 0.03)], 16, M['ember'], caps=False)
    for i in range(4):
        a = i * math.pi / 2 + math.pi / 4
        ca, sa = math.cos(a), math.sin(a)
        b.seg((ca * R * 0.8, sa * R * 0.8, 0.72), (ca * R * 0.62, sa * R * 0.62, 1.25), 0.12, M['iron'], w2=0.08)
        b.seg((ca * R * 0.62, sa * R * 0.62, 1.25), (ca * R * 0.42, sa * R * 0.42, 1.4), 0.08, M['ironL'], w2=0.02, d=0.06)
    # o Selo: disco de basalto em pé, com a torre entalhada em brasa nas duas faces e o aro de ferro
    b.tf(loc=(0, 0, 1.25), rot=(90, 0, 0))
    loft(b, [(0, 0, -0.06, 0.5, 0.5, 2.0), (0, 0, 0.06, 0.5, 0.5, 2.0)], M['basalt'], n=16)
    loft(b, [(0, 0, -0.07, 0.54, 0.54, 2.0), (0, 0, 0.07, 0.54, 0.54, 2.0)], M['ironL'], n=16, caps=False)
    b.reset()
    for fy in (-1, 1):
        y = fy * 0.065
        b.box((0, y, 1.2), (0.26, 0.012, 0.3), M['core'])
        for xx in (-0.09, 0.0, 0.09):
            b.box((xx, y, 1.39), (0.06, 0.012, 0.07), M['core'])
        b.box((0, y * 1.1, 1.13), (0.08, 0.012, 0.14), M['basalt'])
    return env_single(name, coll, b)


def build_fortaleza():
    """Monta as três peças na coleção Environment, longe do resto, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((braseiro_muralha, estandarte_muralha, pedestal_selo)):
            r = fn(c)
            r.location = (445 + i * 5, 0, 4 if fn is estandarte_muralha else 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
