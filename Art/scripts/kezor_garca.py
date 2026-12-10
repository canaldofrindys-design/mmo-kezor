# Kezor — Direção 2.0: garça-cinzenta para as poças do Pântano de Turfa e do Lúgubre (AmbientFauna.cs). Fica parada na
# margem pescando e levanta voo, pesada, quando alguém chega perto; pousa em outra poça.
#   Garca     — garça de pé (~0,95 m): corpo, pernas longas e finas; pescoço e cabeça como filho (Cabeca), com o pivô na
#               base do pescoço, para o jogo dar a bicada de pesca.
#   GarcaVoo  — a mesma garça em voo: pescoço recolhido em S, pernas esticadas para trás e as duas asas largas como filhos
#               (AsaE e AsaD), com o pivô no ombro, para o jogo bater as asas.
# Origem no chão entre os pés (Garca) ou no meio do corpo (GarcaVoo); frente -Y (bico). Filhos montados no espaço do
# modelo, como no kezor_corvo.py. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_garca.py', encoding='utf-8').read(), G)
#   G['build_garca']()
#   G['export_v2'](GARCA)   # Environment/
import math

GARCA = ['Garca', 'GarcaVoo']


def _heron_mats():
    return dict(
        grey=mat('HeronGrey', '#7c848a', rough=0.8),
        greyD=mat('HeronGreyDark', '#525a60', rough=0.8),
        white=mat('HeronWhite', '#d4d2ca', rough=0.8),
        black=mat('HeronBlack', '#1e1e20', rough=0.7),
        beak=mat('HeronBeak', '#b89a4a', rough=0.5),
        leg=mat('HeronLeg', '#6a5a3a', rough=0.6),
        eye=mat('HeronEye', '#c8a830', rough=0.2),
    )


def _head_and_neck(b, M, base, top, s=1.0):
    """Pescoço em S de base até top (cabeça), cabeça com listra preta, penacho e bico de punhal para a frente (-Y)."""
    bx, by, bz = base
    tx, ty, tz = top
    mid1 = (0, by - 0.05 * s, bz + (tz - bz) * 0.35)
    mid2 = (0, ty + 0.06 * s, bz + (tz - bz) * 0.7)
    b.seg(base, mid1, 0.05 * s, M['white'], w2=0.035 * s, d=0.055 * s)
    b.seg(mid1, mid2, 0.035 * s, M['white'], w2=0.03 * s, d=0.035 * s)
    b.seg(mid2, top, 0.03 * s, M['white'], w2=0.03 * s, d=0.032 * s)
    b.ico(top, (0.03 * s, 0.045 * s, 0.032 * s), M['white'], jit=0.05, seed=61)                                    # cabeça
    b.seg((0, ty - 0.02 * s, tz + 0.025 * s), (0, ty + 0.1 * s, tz + 0.01 * s), 0.02 * s, M['black'], w2=0.004, d=0.01 * s)   # penacho
    b.seg((0, ty - 0.035 * s, tz - 0.005 * s), (0, ty - 0.16 * s, tz - 0.02 * s), 0.022 * s, M['beak'], w2=0.003, d=0.016 * s, d2=0.003)
    for e in (-1, 1):
        b.ico((e * 0.022 * s, ty - 0.025 * s, tz + 0.008 * s), (0.006 * s, 0.006 * s, 0.006 * s), M['eye'], seed=62)
        b.seg((e * 0.024 * s, ty - 0.01 * s, tz + 0.012 * s), (e * 0.026 * s, ty + 0.05 * s, tz + 0.016 * s), 0.008 * s, M['black'], d=0.006 * s)   # listra


def garca(coll, name='Garca'):
    M = _heron_mats()
    global ROUND
    old, ROUND = ROUND, False
    try:
        b = B()
        b.ico((0, 0.02, 0.58), (0.075, 0.17, 0.085), M['grey'], jit=0.06, seed=63, sub=2, m2=M['greyD'], share=0.3)   # corpo
        b.ico((0, -0.08, 0.55), (0.06, 0.06, 0.07), M['white'], jit=0.05, seed=64)                                      # peito claro
        # asas fechadas e pontas das primárias pretas caindo sobre a cauda
        for e in (-1, 1):
            b.seg((e * 0.06, -0.06, 0.62), (e * 0.055, 0.2, 0.55), 0.06, M['greyD'], w2=0.04, d=0.05, d2=0.03)
            b.seg((e * 0.045, 0.18, 0.55), (e * 0.03, 0.28, 0.5), 0.04, M['black'], w2=0.01, d=0.02)
            # pernas finas, joelho para trás, dedos abertos
            b.seg((e * 0.035, 0.04, 0.52), (e * 0.04, 0.07, 0.28), 0.018, M['leg'], w2=0.012, d=0.016)
            b.seg((e * 0.04, 0.07, 0.28), (e * 0.04, 0.03, 0.01), 0.012, M['leg'], w2=0.01, d=0.012)
            for dx, dy in ((0.0, -0.08), (0.04 * e, -0.05), (-0.03 * e, -0.05), (0.0, 0.04)):
                b.seg((e * 0.04, 0.03, 0.01), (e * 0.04 + dx, 0.03 + dy, 0.004), 0.008, M['leg'], w2=0.004, d=0.006)
        h = B()
        _head_and_neck(h, M, (0, -0.1, 0.63), (0, -0.16, 0.95))
        return env_single(name, coll, b, [('Cabeca', h, (0, -0.1, 0.63))])
    finally:
        ROUND = old


def _heron_wing(s, M):
    """Asa larga do lado s (-1 esq., +1 dir.), aberta na horizontal: cinza com as primárias pretas em dente na ponta."""
    b = B()
    pts = [(0.06, -0.08), (0.3, -0.13), (0.52, -0.12), (0.7, -0.06), (0.76, 0.0), (0.7, 0.05), (0.73, 0.1), (0.62, 0.13),
           (0.62, 0.18), (0.48, 0.2), (0.3, 0.22), (0.14, 0.2), (0.06, 0.14)]
    zc = lambda x: 0.02 + 0.03 * x
    top = [(s * x, y, zc(x) + 0.008) for (x, y) in pts]
    bot = [(s * x, y, zc(x) - 0.008) for (x, y) in pts]
    c_top = (s * 0.35, 0.04, zc(0.35) + 0.016); c_bot = (s * 0.35, 0.04, zc(0.35) - 0.016)
    verts = top + bot + [c_top, c_bot]
    n = len(pts); ct, cb = 2 * n, 2 * n + 1
    faces = []
    for i in range(n):
        j = (i + 1) % n
        if s > 0:
            faces.append([i, j, ct]); faces.append([n + j, n + i, cb])
        else:
            faces.append([j, i, ct]); faces.append([n + i, n + j, cb])
        faces.append([i, n + i, n + j, j] if s > 0 else [j, n + j, n + i, i])
    b.poly(verts, faces, M['grey'])
    b.seg((s * 0.56, -0.08, zc(0.56) + 0.014), (s * 0.66, 0.15, zc(0.66) + 0.014), 0.12, M['black'], w2=0.05, d=0.01)   # primárias
    b.seg((s * 0.08, -0.07, zc(0.08) + 0.014), (s * 0.45, -0.1, zc(0.45) + 0.014), 0.05, M['greyD'], w2=0.03, d=0.01)   # bordo
    return b


def garca_voo(coll, name='GarcaVoo'):
    M = _heron_mats()
    global ROUND
    old, ROUND = ROUND, False
    try:
        b = B()
        b.ico((0, 0.02, 0.0), (0.075, 0.18, 0.08), M['grey'], jit=0.06, seed=65, sub=2, m2=M['greyD'], share=0.3)
        _head_and_neck(b, M, (0, -0.12, 0.02), (0, -0.2, 0.06))                       # pescoço recolhido: cabeça junto do peito
        for e in (-1, 1):
            b.seg((e * 0.03, 0.12, -0.03), (e * 0.03, 0.55, -0.06), 0.014, M['leg'], w2=0.01, d=0.012)   # pernas esticadas
        return env_single(name, coll, b, [('AsaE', _heron_wing(-1, M), (-0.06, -0.06, 0.02)), ('AsaD', _heron_wing(1, M), (0.06, -0.06, 0.02))])
    finally:
        ROUND = old


def build_garca():
    """Monta a garça de pé e em voo na coleção Environment e devolve os nomes."""
    c = collection('Environment')
    out = []
    for i, fn in enumerate((garca, garca_voo)):
        r = fn(c)
        r.location = (480 + i * 3, 240, 0)
        midpoly(r, level=0, sharp_deg=35)
        out.append(r.name)
    return out
