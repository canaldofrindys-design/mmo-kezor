# Kezor — Direção 2.0: itens no chão (Models.Drop) que não são equipamento: poções, runas, orbe e pergaminho de skill,
# materiais de ofício (Direção 2.0, crafting.md) e os itens do cerco. Antes eram caixas e gemas procedurais.
#   Pocao_Vida, Pocao_Mana           — frasco bojudo de vidro com líquido aceso, rolha e lacre de cera.
#   Runa_Aurora/Eclipse/Vital/Vortice — tábua de pedra com o glifo aceso na cor da runa (Models.RuneColor).
#   Orbe_Skill, Pergaminho_Skill      — orbe em suporte de bronze; rolo de pergaminho com fita e selo aceso.
#   Mat_PenaBrasa, Mat_CouroCurtido, Mat_MinerioFerroNegro, Mat_FioVeu, Mat_CinzaArdente, Mat_EssenciaSombria,
#   Mat_LingoteAcoRunico, Mat_TecidoEncantado, Mat_RunaMuralha, Mat_PedraVida, Mat_Insignia — um por material.
# Peças pequenas (até ~0,5 m), origem no chão, frente -Y. Exportadas para Assets/Resources/Models/Loot/.
# Requer o namespace do kezor_monsters2.py (B, mat, loft, blob, root, midpoly, collection, _ember_crack).
#
# Uso no Blender:
#   exec(open(D + 'kezor_loot.py', encoding='utf-8').read(), G)
#   G['build_loot']()
#   G['export_v2'](LOOT)   # Loot/
import math, random

LOOT = ['Pocao_Vida', 'Pocao_Mana', 'Runa_Aurora', 'Runa_Eclipse', 'Runa_Vital', 'Runa_Vortice', 'Orbe_Skill',
        'Pergaminho_Skill', 'Mat_PenaBrasa', 'Mat_CouroCurtido', 'Mat_MinerioFerroNegro', 'Mat_FioVeu', 'Mat_CinzaArdente',
        'Mat_EssenciaSombria', 'Mat_LingoteAcoRunico', 'Mat_TecidoEncantado', 'Mat_RunaMuralha', 'Mat_PedraVida', 'Mat_Insignia']


def loot_single(name, coll, b):
    wipe(name)
    r = root(name, coll, 'Loot')
    b.obj(name + '.Mesh', coll, r, (0, 0, 0), name)
    return r


def _lm():
    return dict(
        glass=mat('LootGlass', '#c8d4d8', rough=0.1),
        cork=mat('LootCork', '#8a6a44', rough=0.9),
        wax=mat('LootSealWax', '#8a2a24', rough=0.6),
        red=mat('LootHealth', '#d0262e', emit=1.2),
        blue=mat('LootMana', '#2c56c9', emit=1.2),
        stone=mat('LootStone', '#5a5a60', rough=0.9),
        stoneD=mat('LootStoneDark', '#3e3e44', rough=0.9),
        bronze=mat('LootBronze', '#8a6a3a', rough=0.5, metal=0.5),
        parch=mat('LootParchment', '#e8d9a8', rough=0.8),
        parchD=mat('LootParchmentDark', '#c4b080', rough=0.8),
        ribbon=mat('LootRibbon', '#7a2a2a', rough=0.8),
        ember=mat('LootEmber', '#ff8a3a', emit=1.6),
        emberD=mat('LootEmberDim', '#c4421a', emit=0.8),
        leather=mat('LootLeather', '#7a5434', rough=0.8),
        leatherD=mat('LootLeatherDark', '#5a3c24', rough=0.8),
        cord=mat('LootCord', '#a0804a', rough=0.9),
        ore=mat('LootOre', '#2a2a30', rough=0.7, metal=0.3),
        oreV=mat('LootOreVein', '#7a8aa0', rough=0.3, metal=0.8),
        wood=mat('LootWood', '#6a4a2e', rough=0.9),
        thread=mat('LootVeilThread', '#b8c8ff', emit=0.5),
        ash=mat('LootAsh', '#4a4440', rough=1.0),
        shadow=mat('LootShadow', '#3a1a5a', emit=0.9),
        shadowL=mat('LootShadowLight', '#9a5aff', emit=1.6),
        steel=mat('LootRuneSteel', '#8a96a4', rough=0.35, metal=0.8),
        rune=mat('LootRuneCyan', '#7af0ff', emit=1.6),
        cloth=mat('LootClothCape', '#5a3a7a', rough=0.8),
        clothL=mat('LootClothGold', '#d4a94a', emit=0.6),
        wall=mat('LootWallBlue', '#6ab0ff', emit=1.4),
        life=mat('LootLifeGreen', '#5cff8a', emit=1.6),
        crimson=mat('LootCrimson', '#6e2a26', rough=0.8),
    )


# ================================================================ poções
def _pocao(coll, name, liquid):
    M = _lm(); b = B()
    # vidro sem transparência no pipeline de cor por vértice: o bojo leva a cor do líquido aceso e o gargalo, o vidro claro
    b.lathe((0, 0, 0), [(0.0, 0.0), (0.09, 0.0), (0.13, 0.05), (0.14, 0.12), (0.12, 0.17)], 10, [M[liquid], M[liquid], M[liquid], M[liquid]])
    b.lathe((0, 0, 0.17), [(0.12, 0.0), (0.05, 0.07), (0.04, 0.13), (0.05, 0.15)], 10, M['glass'], caps=False)
    blob(b, (-0.06, -0.09, 0.12), 0.025, M['glass'], n=6, rings=3, sq=(0.6, 0.4, 1.2))          # reflexo
    b.cyl((0, 0, 0.3), 0.036, 0.042, 0.07, 8, M['cork'])
    b.lathe((0, 0, 0.27), [(0.05, 0.0), (0.055, 0.03), (0.045, 0.06)], 8, M['wax'], caps=False)
    for k in range(3):   # pingos de lacre
        a = k * 2.1
        b.seg((math.cos(a) * 0.05, math.sin(a) * 0.05, 0.28), (math.cos(a) * 0.06, math.sin(a) * 0.06, 0.23), 0.016, M['wax'], w2=0.008, d=0.01)
    b.seg((0.0, -0.13, 0.08), (0.0, -0.141, 0.14), 0.07, M['parch'], d=0.004, up=(0, 1, 0))       # etiqueta
    return loot_single(name, coll, b)


def pocao_vida(coll): return _pocao(coll, 'Pocao_Vida', 'red')
def pocao_mana(coll): return _pocao(coll, 'Pocao_Mana', 'blue')


# ================================================================ runas
def _runa(coll, name, hexc, glyph):
    M = _lm(); b = B()
    g = mat('LootRune_' + name, hexc, emit=1.8)
    b.tf(loc=(0, 0, 0.06), rot=(25, 0, 0))   # tábua quase deitada, o glifo virado para cima e um pouco para a câmera
    b.box((0, 0, 0.04), (0.26, 0.34, 0.06), M['stone'], top=(0.92, 0.94))
    b.box((0, 0, 0.075), (0.2, 0.28, 0.01), M['stoneD'])
    for (p0, p1) in glyph:
        b.seg((p0[0], p0[1], 0.083), (p1[0], p1[1], 0.083), 0.022, g, d=0.01)
    b.reset()
    b.ico((0.12, 0.05, 0.02), (0.04, 0.03, 0.02), M['stoneD'], jit=0.3, seed=3)
    return loot_single(name, coll, b)


def runa_aurora(coll):   # sol nascente: arco e raios
    gl = [((-0.07, -0.05), (0.07, -0.05))] + [((0, -0.04), (math.cos(a) * 0.1, -0.04 + math.sin(a) * 0.1)) for a in (0.5, 1.05, 1.57, 2.1, 2.65)]
    return _runa(coll, 'Runa_Aurora', '#ffd36a', gl)


def runa_eclipse(coll):  # lua cortada
    pts = [(math.cos(a) * 0.08, math.sin(a) * 0.08) for a in [math.radians(d) for d in range(40, 330, 36)]]
    gl = list(zip(pts[:-1], pts[1:])) + [((0.03, -0.09), (0.03, 0.09))]
    return _runa(coll, 'Runa_Eclipse', '#a77bff', gl)


def runa_vital(coll):    # folha com nervura
    gl = [((0, -0.1), (0, 0.1)), ((0, -0.02), (0.06, 0.04)), ((0, -0.02), (-0.06, 0.04)), ((0, 0.04), (0.045, 0.085)), ((0, 0.04), (-0.045, 0.085))]
    return _runa(coll, 'Runa_Vital', '#5cff8a', gl)


def runa_vortice(coll):  # espiral
    pts = [(math.cos(t * 1.2) * 0.012 * t, math.sin(t * 1.2) * 0.012 * t) for t in range(1, 9)]
    return _runa(coll, 'Runa_Vortice', '#4fe3ff', list(zip(pts[:-1], pts[1:])))


# ================================================================ skill
def orbe_skill(coll, name='Orbe_Skill'):
    M = _lm(); b = B()
    for k in range(3):
        a = 2 * math.pi * k / 3
        b.seg((math.cos(a) * 0.1, math.sin(a) * 0.1, 0.0), (math.cos(a) * 0.06, math.sin(a) * 0.06, 0.12), 0.025, M['bronze'], d=0.025)
    b.lathe((0, 0, 0.1), [(0.07, 0.0), (0.09, 0.03), (0.08, 0.05)], 10, M['bronze'], caps=False)
    blob(b, (0, 0, 0.2), 0.11, mat('LootOrbAmber', '#ffb347', emit=1.6), n=12, rings=8)
    blob(b, (0, 0, 0.2), 0.05, M['ember'], n=8, rings=5)
    return loot_single(name, coll, b)


def pergaminho_skill(coll, name='Pergaminho_Skill'):
    M = _lm(); b = B()
    b.tf(loc=(0, 0, 0.06), rot=(0, 90, 15))
    b.cyl((0, 0, -0.21), 0.055, 0.055, 0.42, 10, M['parch'])
    for z in (-0.23, 0.21):
        b.cyl((0, 0, z), 0.065, 0.065, 0.02, 10, M['parchD'])
    b.lathe((0, 0, -0.02), [(0.058, 0.0), (0.058, 0.04)], 10, M['ribbon'], caps=False)
    b.reset()
    blob(b, (0, -0.06, 0.06), 0.028, M['ember'], n=8, rings=4, sq=(1, 0.5, 1))                  # selo aceso
    b.seg((0.01, -0.05, 0.03), (0.04, -0.12, 0.0), 0.02, M['ribbon'], d=0.004)
    b.seg((-0.01, -0.05, 0.03), (-0.05, -0.11, 0.0), 0.02, M['ribbon'], d=0.004)
    return loot_single(name, coll, b)


# ================================================================ materiais
def mat_pena_brasa(coll, name='Mat_PenaBrasa'):
    M = _lm(); b = B()
    b.tf(loc=(0, 0, 0.03), rot=(0, 80, 20))
    b.seg((0, 0, -0.25), (0, 0, 0.25), 0.012, M['wood'], w2=0.006, d=0.012)
    for i in range(9):
        z = -0.12 + i * 0.045
        w = 0.07 * math.sin(math.pi * (i + 1) / 10)
        for s in (-1, 1):
            b.seg((0, 0, z), (s * w, 0, z + 0.06), 0.035, M['ember'] if i % 2 else M['emberD'], w2=0.01, d=0.006, up=(0, 1, 0))
    b.reset()
    return loot_single(name, coll, b)


def mat_couro_curtido(coll, name='Mat_CouroCurtido'):
    M = _lm(); b = B()
    b.tf(loc=(0, 0, 0.09), rot=(0, 90, 0))
    b.cyl((0, 0, -0.18), 0.09, 0.09, 0.36, 10, M['leather'])
    b.lathe((0, 0, -0.185), [(0.0, 0.0), (0.06, 0.0), (0.03, 0.002)], 10, M['leatherD'])
    for z in (-0.1, 0.1):
        b.lathe((0, 0, z), [(0.093, 0.0), (0.093, 0.02)], 10, M['cord'], caps=False)
    b.reset()
    b.seg((0.1, -0.09, 0.02), (0.22, -0.18, 0.005), 0.12, M['leather'], w2=0.16, d=0.008, up=(0, 0, 1))    # aba solta
    return loot_single(name, coll, b)


def mat_minerio(coll, name='Mat_MinerioFerroNegro'):
    M = _lm(); b = B()
    b.ico((0, 0, 0.1), (0.17, 0.14, 0.11), M['ore'], jit=0.3, seed=21, m2=M['oreV'], share=0.25)
    b.ico((0.14, 0.08, 0.05), (0.08, 0.07, 0.05), M['ore'], jit=0.3, seed=22, m2=M['oreV'], share=0.3)
    for k in range(4):
        a = k * 1.6
        b.gem((math.cos(a) * 0.09, math.sin(a) * 0.07, 0.17), 0.025, 0.06, M['oreV'])
    return loot_single(name, coll, b)


def mat_fio_veu(coll, name='Mat_FioVeu'):
    M = _lm(); b = B()
    b.lathe((0, 0, 0), [(0.08, 0.0), (0.08, 0.025), (0.035, 0.03), (0.035, 0.17), (0.08, 0.175), (0.08, 0.2)], 10, M['wood'])
    b.lathe((0, 0, 0.03), [(0.065, 0.0), (0.072, 0.07), (0.065, 0.14)], 10, M['thread'], caps=False)
    b.seg((0.068, 0, 0.1), (0.2, -0.1, 0.005), 0.008, M['thread'], d=0.004)
    return loot_single(name, coll, b)


def mat_cinza_ardente(coll, name='Mat_CinzaArdente'):
    M = _lm(); b = B()
    b.lathe((0, 0, 0), [(0.0, 0.0), (0.12, 0.0), (0.14, 0.08), (0.11, 0.15), (0.06, 0.18), (0.08, 0.21)], 10, M['leather'], caps=False)
    b.lathe((0, 0, 0.17), [(0.065, 0.0), (0.065, 0.02)], 10, M['cord'], caps=False)
    b.ico((0.0, 0.0, 0.2), (0.07, 0.07, 0.03), M['ash'], jit=0.3, seed=31, m2=M['ember'], share=0.4)
    b.ico((0.16, -0.08, 0.01), (0.07, 0.06, 0.02), M['ash'], jit=0.3, seed=32, m2=M['ember'], share=0.5)   # cinza derramada
    return loot_single(name, coll, b)


def mat_essencia_sombria(coll, name='Mat_EssenciaSombria'):
    M = _lm(); b = B()
    b.lathe((0, 0, 0), [(0.0, 0.0), (0.06, 0.0), (0.08, 0.06), (0.06, 0.18)], 8, M['shadow'])
    b.lathe((0, 0, 0.18), [(0.06, 0.0), (0.03, 0.06), (0.035, 0.09)], 8, M['glass'], caps=False)
    for k in range(4):   # fiapos de sombra em espiral
        a = k * math.pi / 2
        b.seg((math.cos(a) * 0.07, math.sin(a) * 0.07, 0.03 + k * 0.03), (math.cos(a + 1) * 0.072, math.sin(a + 1) * 0.072, 0.08 + k * 0.03),
              0.014, M['shadowL'], d=0.008)
    b.cyl((0, 0, 0.26), 0.03, 0.025, 0.05, 6, M['stoneD'])
    return loot_single(name, coll, b)


def mat_lingote(coll, name='Mat_LingoteAcoRunico'):
    M = _lm(); b = B()
    b.box((0, 0, 0.04), (0.32, 0.12, 0.08), M['steel'], top=(0.85, 0.75))
    b.box((0.05, 0.13, 0.04), (0.32, 0.12, 0.08), M['steel'], top=(0.85, 0.75))
    for (x0, x1) in ((-0.08, -0.02), (0.0, 0.06), (0.08, 0.1)):
        b.seg((x0, -0.04, 0.081), (x1, 0.03, 0.081), 0.012, M['rune'], d=0.004)
    return loot_single(name, coll, b)


def mat_tecido(coll, name='Mat_TecidoEncantado'):
    M = _lm(); b = B()
    for i in range(3):
        b.box((0, 0, 0.02 + i * 0.035), (0.32 - i * 0.02, 0.24 - i * 0.015, 0.03), M['cloth'], top=(0.98, 0.98))
        b.box((0, -0.12 + i * 0.008, 0.02 + i * 0.035), (0.32 - i * 0.02, 0.012, 0.012), M['clothL'])
    b.seg((-0.12, -0.12, 0.12), (0.18, -0.2, 0.005), 0.08, M['cloth'], w2=0.11, d=0.006, up=(0, 0, 1))
    return loot_single(name, coll, b)


def mat_runa_muralha(coll, name='Mat_RunaMuralha'):
    M = _lm(); b = B()
    b.ico((0, 0, 0.1), (0.13, 0.11, 0.12), M['stone'], jit=0.15, seed=41)
    b.tf(loc=(0, -0.105, 0.11))
    for (p0, p1) in (((-0.05, -0.04), (0.05, -0.04)), ((-0.05, -0.04), (-0.05, 0.05)), ((0.05, -0.04), (0.05, 0.05)),
                     ((-0.05, 0.05), (0.05, 0.05)), ((0, -0.04), (0, 0.05))):
        b.seg((p0[0], 0, p0[1]), (p1[0], 0, p1[1]), 0.02, M['wall'], d=0.01, up=(0, 1, 0))
    b.reset()
    return loot_single(name, coll, b)


def mat_pedra_vida(coll, name='Mat_PedraVida'):
    M = _lm(); b = B()
    b.lathe((0, 0, 0), [(0.1, 0.0), (0.1, 0.03), (0.07, 0.05)], 8, M['bronze'])
    b.gem((0, 0, 0.2), 0.09, 0.32, M['life'], n=6)
    for k in range(3):
        a = 2 * math.pi * k / 3
        b.seg((math.cos(a) * 0.08, math.sin(a) * 0.08, 0.04), (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.17), 0.02, M['bronze'], d=0.015)
    return loot_single(name, coll, b)


def mat_insignia(coll, name='Mat_Insignia'):
    M = _lm(); b = B()
    b.tf(loc=(0, 0, 0.02), rot=(-80, 0, 0))
    out = [(-0.14, 0.17), (0.14, 0.17), (0.15, 0.04), (0.08, -0.1), (0.0, -0.17), (-0.08, -0.1), (-0.15, 0.04)]
    b.prism(out, -0.015, 0.015, M['bronze'])
    inn = [(x * 0.8, z * 0.8 + 0.005) for (x, z) in out]
    b.prism(inn, -0.022, -0.012, M['crimson'])
    b.prism([(-0.04, 0.09), (0.04, 0.09), (0.04, -0.02), (-0.04, -0.02)], -0.028, -0.02, M['bronze'])   # torre
    for x in (-0.03, 0.0, 0.03):
        b.prism([(x - 0.01, 0.11), (x + 0.01, 0.11), (x + 0.01, 0.09), (x - 0.01, 0.09)], -0.028, -0.02, M['bronze'])
    b.reset()
    b.gem((0, -0.03, 0.04), 0.03, 0.05, M['ember'])
    return loot_single(name, coll, b)


def build_loot():
    """Monta os itens na coleção Loot, enfileirados, e devolve os nomes."""
    c = collection('Loot')
    fns = (pocao_vida, pocao_mana, runa_aurora, runa_eclipse, runa_vital, runa_vortice, orbe_skill, pergaminho_skill,
           mat_pena_brasa, mat_couro_curtido, mat_minerio, mat_fio_veu, mat_cinza_ardente, mat_essencia_sombria, mat_lingote,
           mat_tecido, mat_runa_muralha, mat_pedra_vida, mat_insignia)
    out = []
    for i, fn in enumerate(fns):
        r = fn(c)
        r.location = (480 + (i % 10) * 0.8, 48 + (i // 10) * 0.8, 0)
        midpoly(r, level=0, sharp_deg=35)
        out.append(r.name)
    return out
