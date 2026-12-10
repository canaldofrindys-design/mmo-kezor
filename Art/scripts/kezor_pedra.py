# Kezor — Direção 2.0: refaz a pedra genérica (Environment/Pedra), usada nas dunas, na Escarpa, no Pico, nos pântanos e no
# entulho da Cidadela Partida, sempre tingida pela cor do mapa. A antiga era um bloco de 40 triângulos com um seixo.
#   Pedra — rochedo baixo (~1,7 × 1,15 m, 0,9 m de altura): bloco principal facetado com uma rachadura funda que o parte em
#           dois, a lasca que se soltou encostada, uma pedra média e seixos no pé; topo um tom mais claro (lê a luz de cima).
# Cinzas neutros, para o tingimento de cada mapa funcionar. Mesmo tamanho e pivô (no chão) da antiga.
# Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_pedra.py', encoding='utf-8').read(), G)
#   G['build_pedra']()
#   G['export_v2'](PEDRA)   # Environment/
import math, random

PEDRA = ['Pedra']


def pedra(coll, name='Pedra'):
    stone = mat('RockGrey', '#7a756f', rough=0.95)
    stoneL = mat('RockGreyLight', '#948e86', rough=0.95)
    stoneD = mat('RockGreyDark', '#55504b', rough=1.0)
    b = B(); rnd = random.Random(11101)
    # bloco principal em duas metades separadas por uma rachadura (cada metade com o topo claro)
    b.ico((-0.28, 0.0, 0.0), (0.66, 0.55, 0.8), stone, jit=0.32, seed=1, sub=2, m2=stoneL, zmin=0.0, share=0.45)
    b.ico((0.32, 0.05, 0.0), (0.5, 0.5, 0.68), stone, jit=0.32, seed=2, sub=2, m2=stoneL, zmin=0.0, share=0.45)
    b.ico((0.03, 0.02, 0.0), (0.14, 0.42, 0.55), stoneD, jit=0.1, seed=3, zmin=0.0)   # fundo escuro da rachadura
    # lasca solta encostada
    b.tf(loc=(0.72, -0.35, 0.0), rot=(0, -28, 35))
    b.ico((0, 0, 0), (0.22, 0.15, 0.32), stone, jit=0.2, seed=4, m2=stoneL, zmin=0.0)
    b.reset()
    # pedra média atrás e seixos no pé
    b.ico((-0.75, 0.38, 0.0), (0.3, 0.26, 0.28), stoneD, jit=0.2, seed=5, m2=stone, zmin=0.0)
    for k in range(5):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.75, 0.95)
        s = rnd.uniform(0.06, 0.11)
        b.ico((math.cos(a) * r, math.sin(a) * r * 0.75, s * 0.4), (s, s * 0.85, s * 0.7), stoneD if k % 2 else stone, jit=0.25, seed=10 + k)
    return env_single(name, coll, b)


def build_pedra():
    """Monta a pedra na coleção Environment e devolve o nome."""
    c = collection('Environment')
    r = pedra(c)
    r.location = (480, 200, 0)
    midpoly(r, level=0, sharp_deg=30)
    return [r.name]
