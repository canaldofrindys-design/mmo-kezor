# Kezor — Direção 2.0: miudezas dos salões da Cripta de Vidro Negro (WorldBuilder.Maps.cs, BuildCrypt). Os salões só tinham
# os pilares e os cristais encostados nas paredes.
#   EstatuaVigia     — vigia encapuzado de vidro negro (~2,7 m) sobre um pedestal de pedra, de mãos no pomo de uma espada de
#                      vidro fincada; rachaduras de brilho frio, um ombro lascado e cacos no pé.
#   EstilhacosVidro  — monte de cacos de vidro negro (~1,3 m) caídos do teto, com lascas espetadas e um brilho frio por dentro.
# Origem no chão, frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_cripta.py', encoding='utf-8').read(), G)
#   G['build_cripta']()
#   G['export_v2'](CRIPTA)   # Environment/
import math, random

CRIPTA = ['EstatuaVigia', 'EstilhacosVidro']


def _cr_mats():
    return dict(
        glass=mat('CryptGlass', '#1c1a26', rough=0.15),
        glassM=mat('CryptGlassMid', '#2c2a3c', rough=0.15),
        glassL=mat('CryptGlassLight', '#4a4860', rough=0.2),
        stone=mat('CryptStone', '#3a3842', rough=0.9),
        stoneD=mat('CryptStoneDark', '#2a2830', rough=0.95),
        stoneL=mat('CryptStoneLight', '#55525e', rough=0.9),
        glow=mat('CryptColdGlow', '#7fd8ff', emit=1.4),
    )


def _shard(b, base, ang, tilt, r, h, m, n=4):
    b.tf(loc=base, rot=(tilt * math.cos(math.radians(ang + 90)), tilt * math.sin(math.radians(ang + 90)), ang))
    b.lathe((0, 0, 0), [(r, 0.0), (r * 0.8, h * 0.6), (0.0, h)], n, m)
    b.reset()


def estatua_vigia(coll, name='EstatuaVigia'):
    M = _cr_mats(); b = B(); rnd = random.Random(5101)
    # pedestal em dois blocos com moldura
    b.box((0, -0.05, 0.2), (1.25, 1.2, 0.4), M['stoneD'])
    b.box((0, -0.05, 0.5), (1.05, 1.0, 0.2), M['stone'])
    b.box((0, -0.66, 0.25), (0.6, 0.04, 0.18), M['stoneL'])   # placa sem nome
    # corpo: manto em sino, capuz e o rosto escuro
    b.lathe((0, 0, 0.6), [(0.48, 0.0), (0.44, 0.5), (0.34, 1.1), (0.3, 1.45), (0.0, 1.5)], 8, [M['glass'], M['glassM'], M['glass'], M['glassM']])
    b.lathe((0, 0.03, 2.0), [(0.26, 0.0), (0.27, 0.22), (0.2, 0.42), (0.0, 0.55)], 7, M['glassM'])
    b.ico((0, -0.16, 2.17), (0.15, 0.08, 0.17), M['stoneD'], jit=0.1, seed=1)
    for s in (-1, 1):   # ombros e braços dobrados para a frente
        b.ico((s * 0.32, 0.0, 1.95), (0.18, 0.2, 0.14), M['glassM'], jit=0.15, seed=2 + (s > 0))
        b.seg((s * 0.34, -0.02, 1.9), (s * 0.1, -0.5, 1.5), 0.13, M['glass'], w2=0.1, d=0.13, d2=0.1)
    # ombro direito lascado
    b.ico((0.38, 0.0, 2.0), (0.1, 0.12, 0.08), M['glassL'], jit=0.35, seed=5)
    # espada de vidro fincada à frente, mãos no pomo
    b.seg((0, -0.6, 0.6), (0, -0.6, 1.38), 0.1, M['glassL'], w2=0.03, d=0.03, d2=0.02)
    b.box((0, -0.6, 1.4), (0.42, 0.06, 0.06), M['glassM'])
    b.seg((0, -0.6, 1.42), (0, -0.6, 1.55), 0.05, M['glassM'], d=0.05)
    b.ico((0, -0.56, 1.52), (0.15, 0.1, 0.09), M['glass'], jit=0.1, seed=6)   # mãos
    # rachaduras de brilho frio pelo manto
    for k in range(4):
        a = rnd.uniform(-1.4, 1.4) - math.pi / 2
        z = rnd.uniform(0.8, 1.8)
        r0 = 0.46 - (z - 0.6) * 0.12
        p0 = (math.cos(a) * r0, math.sin(a) * r0, z)
        p1 = (math.cos(a + 0.2) * (r0 - 0.02), math.sin(a + 0.2) * (r0 - 0.02), z - rnd.uniform(0.25, 0.45))
        b.seg(p0, p1, 0.035, M['glow'], d=0.03)
    b.gem((0, -0.6, 1.0), 0.02, 0.25, M['glow'], n=4)   # veio na lâmina
    # cacos no pé do pedestal
    for k in range(4):
        a = rnd.uniform(0, 2 * math.pi)
        _shard(b, (math.cos(a) * 0.8, math.sin(a) * 0.7, 0.0), math.degrees(a), rnd.uniform(50, 80), 0.05, rnd.uniform(0.2, 0.35), M['glassM'])
    return env_single(name, coll, b)


def estilhacos_vidro(coll, name='EstilhacosVidro'):
    M = _cr_mats(); b = B(); rnd = random.Random(5202)
    b.ico((0, 0, 0.05), (0.75, 0.6, 0.14), M['stoneD'], jit=0.3, seed=1)   # poeira e pedra embaixo
    # lascas grandes espetadas em ângulos diferentes
    for k in range(7):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.0, 0.45)
        _shard(b, (math.cos(a) * r, math.sin(a) * r, 0.05), math.degrees(a), rnd.uniform(10, 55), rnd.uniform(0.06, 0.12), rnd.uniform(0.4, 1.2),
               [M['glass'], M['glassM'], M['glassL']][k % 3], n=rnd.choice((3, 4)))
    # cacos miúdos deitados
    for k in range(10):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.3, 0.95)
        b.tf(loc=(math.cos(a) * r, math.sin(a) * r, 0.03), rot=(rnd.uniform(70, 100), 0, rnd.uniform(0, 360)))
        b.gem((0, 0, 0), rnd.uniform(0.03, 0.06), rnd.uniform(0.1, 0.2), M['glassM'] if k % 2 else M['glass'], n=3)
        b.reset()
    b.gem((0.05, 0.0, 0.35), 0.06, 0.4, M['glow'], n=4)   # brilho preso dentro do monte
    return env_single(name, coll, b)


def build_cripta():
    """Monta as duas peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (estatua_vigia, estilhacos_vidro)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 6, 126, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
