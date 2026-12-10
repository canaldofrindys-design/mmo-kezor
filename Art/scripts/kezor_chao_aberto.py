# Kezor — Direção 2.0: miúdo do chão dos planaltos abertos, que ficam fora do GroundScatter (grama da vila): a Escarpa da Geada
# Rubra e o Pico da Geada Eterna (WorldBuilder.Frost.cs) e as Dunas de Sal Rubro (WorldBuilder.Dunes.cs). O chão era liso.
#   CapimGelado — tufo de capim duro coberto de geada (~0,6 m): lâminas claras na ponta, neve acumulada no pé.
#   MonteNeve   — monte de neve soprada (~1,6 m) com duas pedras meio enterradas e uma crista de vento.
#   CapimDuna   — touceira de capim seco de duna (~0,7 m) com hastes de semente, areia acumulada no pé e um seixo de sal.
# Origem no chão. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_chao_aberto.py', encoding='utf-8').read(), G)
#   G['build_chao_aberto']()
#   G['export_v2'](CHAO_ABERTO)   # Environment/
import math, random

CHAO_ABERTO = ['CapimGelado', 'MonteNeve', 'CapimDuna']


def _tuft(b, rnd, n, h0, h1, spread, mats, w=0.035):
    global ROUND
    old, ROUND = ROUND, False
    try:
        _tuft_in(b, rnd, n, h0, h1, spread, mats, w)
    finally:
        ROUND = old


def _tuft_in(b, rnd, n, h0, h1, spread, mats, w):
    for k in range(n):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.0, spread)
        x, y = math.cos(a) * r, math.sin(a) * r
        h = rnd.uniform(h0, h1); lean = rnd.uniform(0.3, 0.6) * h * (0.4 + r / spread)
        la = a + rnd.uniform(-0.4, 0.4)
        mid = (x + math.cos(la) * lean * 0.3, y + math.sin(la) * lean * 0.3, h * 0.6)
        tip = (x + math.cos(la) * lean, y + math.sin(la) * lean, h)
        m0, m1 = mats[k % len(mats)]
        b.seg((x, y, 0.0), mid, w, m0, w2=w * 0.7, d=0.008)
        b.seg(mid, tip, w * 0.7, m1, w2=0.0, d=0.006)


def capim_gelado(coll, name='CapimGelado'):
    grass = mat('FrostGrass', '#7f838a', rough=0.9)
    grassD = mat('FrostGrassDark', '#5c6068', rough=0.9)
    frost = mat('FrostTip', '#c8d4dc', rough=0.6)
    snow = mat('FrostSnowTuft', '#dfe8ee', rough=0.8)
    b = B(); rnd = random.Random(13101)
    _tuft(b, rnd, 16, 0.3, 0.6, 0.2, [(grass, frost), (grassD, frost), (grass, grass)])
    b.ico((0, 0, 0.0), (0.3, 0.26, 0.09), snow, jit=0.25, seed=1, zmin=0.0)   # neve acumulada no pé
    return env_single(name, coll, b)


def monte_neve(coll, name='MonteNeve'):
    snow = mat('SnowDrift', '#dfe8ee', rough=0.8)
    snowS = mat('SnowDriftShade', '#b8c8d6', rough=0.8)
    rock = mat('SnowRock', '#5c6068', rough=0.95)
    rockL = mat('SnowRockLight', '#7f838a', rough=0.95)
    b = B()
    b.ico((0, 0, 0.0), (0.85, 0.6, 0.32), snow, jit=0.18, seed=1, sub=2, m2=snowS, zmin=0.0, share=0.3)
    b.ico((0.35, 0.12, 0.0), (0.45, 0.35, 0.42), snow, jit=0.18, seed=2, sub=1, m2=snowS, zmin=0.0, share=0.3)
    # crista de vento: lâmina de neve inclinada do lado do vento
    b.tf(loc=(0.45, 0.1, 0.32), rot=(0, -28, 12))
    b.ico((0, 0, 0), (0.35, 0.22, 0.06), snow, jit=0.15, seed=3)
    b.reset()
    b.ico((-0.55, -0.25, 0.05), (0.26, 0.2, 0.22), rock, jit=0.25, seed=4, m2=rockL, zmin=0.0)
    b.ico((0.65, -0.38, 0.0), (0.16, 0.14, 0.12), rockL, jit=0.25, seed=5, m2=rock, zmin=0.0)
    b.ico((-0.55, -0.25, 0.22), (0.18, 0.14, 0.05), snow, jit=0.2, seed=6)   # capa de neve na pedra
    return env_single(name, coll, b)


def capim_duna(coll, name='CapimDuna'):
    dry = mat('DuneGrass', '#a08a62', rough=1.0)
    dryD = mat('DuneGrassDark', '#7a6444', rough=1.0)
    seed = mat('DuneSeed', '#c8b08a', rough=1.0)
    sand = mat('DuneSandTuft', '#c8805e', rough=1.0)
    salt = mat('DuneSaltPebble', '#f0dcd4', rough=0.6)
    b = B(); rnd = random.Random(13303)
    _tuft(b, rnd, 18, 0.35, 0.7, 0.22, [(dry, dry), (dryD, dry), (dry, dryD)], w=0.03)
    for k in range(4):   # hastes de semente
        a = rnd.uniform(0, 2 * math.pi)
        x, y = math.cos(a) * 0.08, math.sin(a) * 0.08
        tip = (x + math.cos(a) * 0.12, y + math.sin(a) * 0.12, rnd.uniform(0.6, 0.8))
        b.seg((x, y, 0.0), tip, 0.012, dryD, d=0.012)
        b.lathe(tip, [(0.0, -0.12), (0.025, -0.06), (0.0, 0.02)], 5, seed)
    b.ico((0, 0, 0.0), (0.34, 0.3, 0.1), sand, jit=0.2, seed=1, zmin=0.0)   # areia acumulada no pé
    b.ico((0.32, -0.2, 0.03), (0.06, 0.05, 0.04), salt, jit=0.2, seed=2)
    return env_single(name, coll, b)


def build_chao_aberto():
    """Monta as três peças na coleção Environment, enfileiradas, e devolve os nomes."""
    c = collection('Environment')
    out = []
    for i, fn in enumerate((capim_gelado, monte_neve, capim_duna)):
        r = fn(c)
        r.location = (480 + i * 5, 236, 0)
        midpoly(r, level=0, sharp_deg=35)
        out.append(r.name)
    return out
