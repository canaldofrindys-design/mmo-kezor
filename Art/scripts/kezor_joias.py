# Kezor — Direção 2.0: anéis e amuletos (ItemDatabase 600 a 610) para o chão e para os ícones da mochila.
# Antes eram desenhados em 2D no ícone e caíam como gema procedural. Cada joia tem forma e pedra próprias:
#   Joia_AnelBasalto (600), Joia_AnelPulsoVivo (601), Joia_AnelMareArcana (602), Joia_AnelBrasaAfiada (603),
#   Joia_AmuletoLume (604), Joia_AmuletoCinzaRunica (605), Joia_AnelGeadaRubra (606), Joia_AmuletoColosso (607),
#   Joia_AnelOssario (608), Joia_AmuletoMiragemSal (609), Joia_SeloReiPartido (610).
# Peças pequenas (anel ~0,12 m, amuleto ~0,3 m), em pé e um pouco inclinadas para a câmera, origem no chão, frente -Y.
# Exportadas para Assets/Resources/Models/Loot/ (o cliente amplia no chão). Requer o namespace do kezor_loot.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_joias.py', encoding='utf-8').read(), G)
#   G['build_joias']()
#   G['export_v2'](JOIAS)   # Loot/
import math, random

JOIAS = ['Joia_AnelBasalto', 'Joia_AnelPulsoVivo', 'Joia_AnelMareArcana', 'Joia_AnelBrasaAfiada', 'Joia_AmuletoLume',
         'Joia_AmuletoCinzaRunica', 'Joia_AnelGeadaRubra', 'Joia_AmuletoColosso', 'Joia_AnelOssario', 'Joia_AmuletoMiragemSal',
         'Joia_SeloReiPartido']


def _jm():
    return dict(
        gold=mat('JewelGold', '#c8a04a', rough=0.3, metal=0.8), goldD=mat('JewelGoldDark', '#8a6a2a', rough=0.35, metal=0.8),
        silver=mat('JewelSilver', '#c8ccd4', rough=0.25, metal=0.85), iron=mat('JewelIron', '#4a4850', rough=0.4, metal=0.7),
        basalt=mat('JewelBasalt', '#3a3634', rough=0.8), basaltL=mat('JewelBasaltLight', '#5a5450', rough=0.8),
        bone=mat('JewelBone', '#d4c8a8', rough=0.7), boneD=mat('JewelBoneDark', '#a89a78', rough=0.7),
        cord=mat('JewelCord', '#4a3424', rough=0.9),
        ruby=mat('JewelRuby', '#e0303a', emit=1.6), sapph=mat('JewelSapphire', '#3a7aff', emit=1.6),
        ember=mat('JewelEmber', '#ff8a2a', emit=2.0), frost=mat('JewelRedFrost', '#ff6a7a', emit=1.4),
        lume=mat('JewelLume', '#ffd36a', emit=2.2), rune=mat('JewelRuneCyan', '#7af0ff', emit=1.8),
        salt=mat('JewelSalt', '#f0dcd4', rough=0.3), saltG=mat('JewelSaltGlow', '#ffb0a0', emit=1.6),
        stone=mat('JewelStone', '#6a6260', rough=0.8), ghost=mat('JewelGhostBlue', '#9fe0ff', emit=1.8),
        ash=mat('JewelAsh', '#4a4440', rough=1.0),
    )


def _jewel(name, coll, b):
    wipe(name)
    r = root(name, coll, 'Loot')
    b.obj(name + '.Mesh', coll, r, (0, 0, 0), name)
    return r


def _band(b, m, r=0.05, t=0.012, n=14, k=6):
    """Aro de anel em pé (no plano XZ, de frente para -Y): toro de raio r e espessura t, base no chão."""
    b.tf(loc=(0, 0, r + t), rot=(90, 0, 0))
    prof = [(r + t * math.cos(2 * math.pi * i / k), t * 1.3 * math.sin(2 * math.pi * i / k)) for i in range(k + 1)]
    b.lathe((0, 0, 0), prof, n, m, caps=False)
    b.reset()


def _setting(b, m, gem, z, r=0.022, h=0.03, claws=4):
    """Engaste no topo do aro: copinha com garras e a pedra lapidada."""
    b.lathe((0, 0, z), [(0.006, 0.0), (r * 0.9, h * 0.4), (r, h * 0.6)], 8, m, caps=False)
    for i in range(claws):
        a = 2 * math.pi * i / claws + math.pi / 4
        b.seg((math.cos(a) * r * 0.9, math.sin(a) * r * 0.9, z + h * 0.5), (math.cos(a) * r * 0.7, math.sin(a) * r * 0.7, z + h * 1.05),
              0.006, m, d=0.006)
    b.gem((0, 0, z + h * 0.8), r * 0.85, h * 1.1, gem, n=6)


def _ring(coll, name, band, gem=None, deco=None, r=0.05, t=0.012):
    M = _jm(); b = B()
    _band(b, M[band], r, t)
    top = 2 * (r + t) - 0.004
    if gem:
        _setting(b, M['gold'] if band != 'silver' else M['silver'], M[gem], top)
    if deco:
        deco(b, M, r, t, top)
    return _jewel(name, coll, b)


def _deco_basalto(b, M, r, t, top):
    b.ico((0, 0, top + 0.012), (0.024, 0.02, 0.016), M['basaltL'], jit=0.3, seed=4)
    for s in (-1, 1):
        b.box((s * 0.028, 0, top - 0.004), (0.014, 0.022, 0.014), M['basalt'])


def _deco_mare(b, M, r, t, top):
    for s in (-1, 1):   # ondas de prata subindo dos lados do engaste
        b.seg((s * 0.022, -0.004, top - 0.015), (s * 0.034, -0.004, top + 0.006), 0.01, M['silver'], d=0.008)
        b.seg((s * 0.034, -0.004, top + 0.006), (s * 0.024, -0.004, top + 0.018), 0.008, M['silver'], d=0.006)


def _deco_brasa(b, M, r, t, top):
    for i in range(5):   # coroa de espinhos de brasa
        a = math.radians(-60 + i * 30)
        b.tf(loc=(math.sin(a) * 0.012, 0, top + 0.005), rot=(0, math.degrees(a), 0))
        b.cone((0, 0, 0), 0.007, 0.035 if i == 2 else 0.024, 4, M['ember'] if i == 2 else M['iron'])
        b.reset()


def _deco_geada(b, M, r, t, top):
    for i in range(3):
        a = math.radians(-25 + i * 25)
        b.tf(loc=(math.sin(a) * 0.01, 0, top), rot=(0, math.degrees(a), 0))
        b.lathe((0, 0, 0), [(0.008, 0.0), (0.01, 0.025), (0.0, 0.045 if i == 1 else 0.032)], 5, M['frost'])
        b.reset()


def _deco_ossario(b, M, r, t, top):
    # minúsculo crânio de osso no lugar da pedra, olhos acesos
    blob(b, (0, 0, top + 0.016), 0.02, M['bone'], n=8, rings=5, sq=(1, 0.9, 0.95))
    b.box((0, -0.004, top + 0.0), (0.022, 0.016, 0.012), M['boneD'])
    for s in (-1, 1):
        b.gem((s * 0.008, -0.018, top + 0.018), 0.004, 0.006, M['ghost'], n=4)


def _deco_selo(b, M, r, t, top):
    # selo: placa larga com a coroa partida em relevo e brasa na rachadura
    b.tf(loc=(0, 0, top + 0.006), rot=(90, 0, 0))
    b.cyl((0, 0, -0.01), 0.03, 0.03, 0.02, 8, M['goldD'])
    b.reset()
    crown = [(-0.016, -0.008), (0.016, -0.008), (0.016, 0.008), (0.008, 0.002), (0.003, 0.012), (-0.003, 0.004), (-0.008, 0.012), (-0.016, 0.004)]
    b.prism([(x, z + top + 0.03) for x, z in crown], -0.016, -0.01, M['gold'])
    b.seg((0.0, -0.017, top + 0.045), (0.004, -0.017, top + 0.016), 0.004, M['ember'], d=0.003, up=(0, 1, 0))


# ================================================================ amuletos
def _chain(b, M, mat_key='gold', w=0.085, h=0.2, zb=0.13):
    """Corrente fechada em gota (elos alternados) que nasce e termina na argola do pingente (z = zb)."""
    n = 24
    def pt(t):
        k = (1 - math.cos(t)) / 2
        return (w * math.sin(t) * math.sqrt(k), 0.0, zb + h * k)
    for i in range(n):
        p0 = pt(2 * math.pi * i / n); p1 = pt(2 * math.pi * (i + 1) / n)
        b.seg(p0, p1, 0.007 if i % 2 else 0.009, M[mat_key], d=0.009 if i % 2 else 0.006)


def _amulet(coll, name, build, chain='gold', zb=0.13):
    M = _jm(); b = B()
    _chain(b, M, chain, zb=zb)
    build(b, M)
    return _jewel(name, coll, b)


def _am_lume(b, M):
    # lanterninha de ouro com o lume aceso
    b.cyl((0, 0, 0.04), 0.02, 0.02, 0.06, 6, M['lume'])
    b.lathe((0, 0, 0.1), [(0.026, 0.0), (0.018, 0.015), (0.0, 0.025)], 6, M['gold'])
    b.lathe((0, 0, 0.025), [(0.0, 0.0), (0.026, 0.0), (0.024, 0.015)], 6, M['gold'])
    for i in range(6):
        a = 2 * math.pi * i / 6
        b.seg((math.cos(a) * 0.022, math.sin(a) * 0.022, 0.04), (math.cos(a) * 0.022, math.sin(a) * 0.022, 0.1), 0.005, M['gold'], d=0.005)
    b.seg((0, 0, 0.125), (0, 0, 0.135), 0.006, M['gold'], d=0.006)


def _am_cinza(b, M):
    # pedra de cinza com a runa ciano gravada
    b.tf(loc=(0, 0, 0.07), rot=(90, 0, 0))
    b.cyl((0, 0, -0.008), 0.045, 0.042, 0.016, 6, M['ash'])
    b.reset()
    for (p0, p1) in (((0, 0.105), (0, 0.035)), ((0, 0.085), (0.02, 0.065)), ((0, 0.075), (-0.02, 0.055)), ((-0.014, 0.045), (0.014, 0.045))):
        b.seg((p0[0], -0.01, p0[1]), (p1[0], -0.01, p1[1]), 0.007, M['rune'], d=0.004, up=(0, 1, 0))
    b.box((0, 0, 0.12), (0.012, 0.01, 0.014), M['goldD'])


def _am_colosso(b, M):
    # coração de pedra rachado com brasa por dentro, preso numa garra de ferro
    blob(b, (-0.012, 0, 0.07), 0.03, M['stone'], n=8, rings=5)
    blob(b, (0.012, 0, 0.07), 0.03, M['stone'], n=8, rings=5)
    b.lathe((0, 0, 0.015), [(0.0, 0.0), (0.03, 0.04), (0.04, 0.06)], 6, M['stone'])
    b.seg((0.0, -0.032, 0.09), (0.006, -0.032, 0.03), 0.006, M['ember'], d=0.004, up=(0, 1, 0))
    for s in (-1, 1):
        b.seg((s * 0.03, 0, 0.11), (s * 0.044, -0.006, 0.07), 0.008, M['iron'], d=0.008)
    b.box((0, 0, 0.115), (0.03, 0.012, 0.012), M['iron'])


def _am_miragem(b, M):
    # sol de sal: disco de ouro com raios de cristal e o centro aceso
    b.tf(loc=(0, 0, 0.07), rot=(90, 0, 0))
    b.cyl((0, 0, -0.006), 0.03, 0.03, 0.012, 10, M['gold'])
    b.reset()
    b.gem((0, -0.01, 0.07), 0.016, 0.02, M['saltG'], n=6)
    for i in range(8):
        a = 2 * math.pi * i / 8
        L = 0.03 if i % 2 else 0.042
        b.seg((math.cos(a) * 0.028, -0.002, 0.07 + math.sin(a) * 0.028), (math.cos(a) * (0.028 + L), -0.002, 0.07 + math.sin(a) * (0.028 + L)),
              0.012, M['salt'], w2=0.002, d=0.008, up=(0, 1, 0))


def build_joias():
    """Monta as onze joias na coleção Loot, enfileiradas, e devolve os nomes."""
    c = collection('Loot')
    fns = [
        lambda c: _ring(c, 'Joia_AnelBasalto', 'basalt', None, _deco_basalto, t=0.014),
        lambda c: _ring(c, 'Joia_AnelPulsoVivo', 'gold', 'ruby'),
        lambda c: _ring(c, 'Joia_AnelMareArcana', 'silver', 'sapph', _deco_mare),
        lambda c: _ring(c, 'Joia_AnelBrasaAfiada', 'iron', None, _deco_brasa),
        lambda c: _amulet(c, 'Joia_AmuletoLume', _am_lume, zb=0.133),
        lambda c: _amulet(c, 'Joia_AmuletoCinzaRunica', _am_cinza, chain='iron', zb=0.125),
        lambda c: _ring(c, 'Joia_AnelGeadaRubra', 'silver', None, _deco_geada),
        lambda c: _amulet(c, 'Joia_AmuletoColosso', _am_colosso, chain='iron', zb=0.12),
        lambda c: _ring(c, 'Joia_AnelOssario', 'bone', None, _deco_ossario, t=0.013),
        lambda c: _amulet(c, 'Joia_AmuletoMiragemSal', _am_miragem, zb=0.14),
        lambda c: _ring(c, 'Joia_SeloReiPartido', 'gold', None, _deco_selo, t=0.014),
    ]
    out = []
    for i, fn in enumerate(fns):
        r = fn(c)
        r.location = (480 + (i % 6) * 0.5, 64 + (i // 6) * 0.5, 0)
        midpoly(r, level=0, sharp_deg=35)
        out.append(r.name)
    return out
