# Kezor — Direção 2.0: cume do Pico da Geada Eterna e a Fenda da Escarpa (WorldBuilder.Frost.cs).
#   PenhascoGelado — rocha do anel do cume: penhasco de ~6,5 m e raio ~3,4 m (PeakRockRadius 3,5) em lascas de pedra
#                    azulada empilhadas, capa de gelo facetada, pingentes no beiral e neve acumulada no pé.
#   CristalPico    — grupo de cristais de gelo claro (~1,9 m) sobre uma pedra com neve: o anel de seis em volta do trono.
#   CristalFenda   — grupo de cristais de gelo rubro (~1,9 m) com brilho interno: o anel de sete em volta da Fenda.
# Organicamente assimétricos (sem metal trabalhado). Origem no chão, frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_pico.py', encoding='utf-8').read(), G)
#   G['build_pico']()
#   G['export_v2'](PICO)   # Environment/
import math, random

PICO = ['PenhascoGelado', 'CristalPico', 'CristalFenda']


def _pk_mats():
    return dict(
        rock=mat('PeakRock', '#4a5260', rough=0.95),
        rockL=mat('PeakRockLight', '#6a7686', rough=0.9),
        rockD=mat('PeakRockDark', '#363c48', rough=0.95),
        ice=mat('PeakIce', '#cfe8f5', rough=0.25),
        iceM=mat('PeakIceMid', '#9fc4dc', rough=0.25),
        iceD=mat('PeakIceDeep', '#6a9cc0', rough=0.3),
        snow=mat('PeakSnow', '#eef4f8', rough=0.9),
        glow=mat('PeakIceGlow', '#8fd0f0', emit=1.2),
        red=mat('RiftIce', '#c84050', rough=0.25),
        redL=mat('RiftIceLight', '#f08a90', rough=0.25),
        redG=mat('RiftIceGlow', '#ff4a5a', emit=1.4),
    )


def _shard(b, base, ang, tilt, r, h, m, n=5):
    """Lasca de cristal: gema alongada inclinada a partir de base (graus: ang em Z, tilt para fora)."""
    b.tf(loc=base, rot=(tilt * math.cos(math.radians(ang + 90)), tilt * math.sin(math.radians(ang + 90)), ang))
    b.lathe((0, 0, 0), [(r * 0.7, 0.0), (r, h * 0.55), (r * 0.55, h * 0.82), (0.0, h)], n, m)
    b.reset()


def penhasco_gelado(coll, name='PenhascoGelado'):
    M = _pk_mats(); b = B(); rnd = random.Random(7)
    # corpo: blocos de pedra angulosos em camadas desencontradas, mais largos embaixo, com agulhas de rocha subindo
    layers = ((0.0, 3.3, 1.6), (1.2, 3.0, 1.5), (2.4, 2.7, 1.4), (3.5, 2.3, 1.3), (4.4, 1.9, 1.1))
    for li, (z, r, h) in enumerate(layers):
        n = 6 if li < 3 else 5
        for k in range(n):
            a = k * 2 * math.pi / n + rnd.uniform(-0.35, 0.35) + li * 0.7
            rr = r * rnd.uniform(0.45, 0.7)
            c = (math.cos(a) * rr, math.sin(a) * rr, z + h * rnd.uniform(0.35, 0.65))
            m = M['rock'] if (li + k) % 3 else M['rockL']
            sx = r * rnd.uniform(0.38, 0.55); sy = r * rnd.uniform(0.32, 0.5)
            b.ico(c, (sx, sy, h * rnd.uniform(0.55, 0.95)), m, jit=0.38, seed=li * 10 + k, m2=M['rockD'], share=0.3)
    for k in range(3):   # agulhas de rocha que furam a capa de gelo
        a = k * 2.2 + 0.4
        b.tf(loc=(math.cos(a) * 1.1, math.sin(a) * 1.1, 4.6), rot=(rnd.uniform(-12, 12), rnd.uniform(-12, 12), rnd.uniform(0, 360)))
        b.lathe((0, 0, 0), [(0.55, 0.0), (0.42, 0.9), (0.2, 1.7), (0.0, 2.1 + k * 0.3)], 5, M['rockD'] if k else M['rock'])
        b.reset()
    # degraus de rocha saindo para os lados (silhueta irregular)
    for k in range(3):
        a = rnd.uniform(0, 2 * math.pi)
        b.ico((math.cos(a) * 2.9, math.sin(a) * 2.9, rnd.uniform(0.5, 2.2)), (0.9, 0.8, 0.7), M['rockD'], jit=0.3, seed=50 + k, m2=M['rock'])
    # capa de gelo facetada no alto, escorrendo por um lado
    b.ico((0.2, -0.1, 5.7), (2.2, 2.0, 0.7), M['ice'], jit=0.22, seed=91, m2=M['iceM'], share=0.35)
    b.ico((-0.9, 0.6, 5.2), (1.2, 1.0, 0.7), M['iceM'], jit=0.25, seed=92, m2=M['ice'])
    b.ico((1.3, -0.9, 4.8), (0.8, 0.9, 0.9), M['ice'], jit=0.25, seed=93, m2=M['iceD'])
    # pingentes no beiral da capa
    for k in range(9):
        a = k * 2 * math.pi / 9 + rnd.uniform(-0.15, 0.15)
        rr = rnd.uniform(1.95, 2.25)
        top = 5.45 + rnd.uniform(-0.3, 0.1)
        L = rnd.uniform(0.5, 1.2)
        b.tf(loc=(math.cos(a) * rr, math.sin(a) * rr, top), rot=(180, 0, 0))
        b.cone((0, 0, 0), rnd.uniform(0.09, 0.15), L, 5, M['iceM'] if k % 2 else M['ice'])
        b.reset()
    # veios de gelo brilhante nas frestas
    for k in range(4):
        a = rnd.uniform(0, 2 * math.pi); z = rnd.uniform(1.2, 4.0)
        p0 = (math.cos(a) * 2.35, math.sin(a) * 2.35, z)
        p1 = (math.cos(a + 0.25) * 2.2, math.sin(a + 0.25) * 2.2, z - rnd.uniform(0.6, 1.1))
        b.seg(p0, p1, 0.07, M['glow'], d=0.05)
    # cristais pequenos e neve acumulada no pé
    for k in range(4):
        a = rnd.uniform(0, 2 * math.pi)
        _shard(b, (math.cos(a) * 3.1, math.sin(a) * 3.1, 0.0), math.degrees(a), rnd.uniform(15, 30), 0.14, rnd.uniform(0.6, 1.1), M['iceM'])
    for k in range(6):
        a = k * math.pi / 3 + rnd.uniform(-0.3, 0.3)
        b.ico((math.cos(a) * 3.2, math.sin(a) * 3.2, 0.05), (rnd.uniform(0.8, 1.2), 0.6, 0.25), M['snow'], jit=0.2, seed=70 + k)
    return env_single(name, coll, b)


def _cluster(coll, name, cols, glow, seed):
    M = _pk_mats(); b = B(); rnd = random.Random(seed)
    # pedra de base com neve
    b.ico((0, 0, 0.12), (0.6, 0.5, 0.28), M['rockD'], jit=0.3, seed=seed, m2=M['rock'])
    b.ico((0.1, -0.05, 0.3), (0.45, 0.4, 0.12), M['snow'], jit=0.2, seed=seed + 1)
    # cristal principal e satélites inclinados para fora
    _shard(b, (0.0, 0.0, 0.15), 0, 6, 0.2, 1.75, cols[0], n=6)
    for k in range(5):
        a = k * 72 + rnd.uniform(-20, 20)
        r = rnd.uniform(0.18, 0.32)
        base = (math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r, 0.12)
        _shard(b, base, a, rnd.uniform(18, 38), rnd.uniform(0.08, 0.13), rnd.uniform(0.55, 1.15), cols[k % len(cols)])
    # núcleo aceso dentro do cristal principal
    b.gem((0.0, 0.0, 0.85), 0.09, 0.9, glow, n=5)
    for k in range(3):   # lascas soltas no chão
        a = rnd.uniform(0, 2 * math.pi)
        b.tf(loc=(math.cos(a) * 0.7, math.sin(a) * 0.7, 0.03), rot=(rnd.uniform(70, 90), 0, math.degrees(a)))
        b.gem((0, 0, 0), 0.05, 0.22, cols[1], n=4)
        b.reset()
    return env_single(name, coll, b)


def cristal_pico(coll):
    M = _pk_mats()
    return _cluster(coll, 'CristalPico', [M['iceM'], M['ice'], M['iceD']], M['glow'], 21)


def cristal_fenda(coll):
    M = _pk_mats()
    return _cluster(coll, 'CristalFenda', [M['red'], M['redL'], M['red']], M['redG'], 31)


def build_pico():
    """Monta as três peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (penhasco_gelado, cristal_pico, cristal_fenda)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 8, 44, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
