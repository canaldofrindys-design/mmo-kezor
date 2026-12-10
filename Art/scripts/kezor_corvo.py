# Kezor — Direção 2.0: corvo para os bandos que rodeiam os cemitérios góticos do Vale, os pântanos e a Fortaleza
# (CrowFlock.cs). O céu dos mapas abertos não tinha nada vivo.
#   Corvo — corvo em voo (~0,9 m de envergadura): corpo, cabeça com bico grosso, cauda em leque e as duas asas como filhos
#           separados (AsaE e AsaD), com o pivô no ombro, para o jogo bater as asas.
# Origem no meio do corpo, frente -Y (bico). Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_corvo.py', encoding='utf-8').read(), G)
#   G['build_corvo']()
#   G['export_v2'](CORVO)   # Environment/
import math

CORVO = ['Corvo']


def _wing(s, M):
    """Asa do lado s (-1 esquerda, +1 direita): placa com penas primárias abertas na ponta, dois lados."""
    b = B()
    # contorno (x para fora, y para trás): bordo de ataque reto, bordo de fuga com penas em dente
    lead = [(0.05, -0.05), (0.18, -0.08), (0.3, -0.07), (0.4, -0.03)]
    tips = [(0.47, 0.02), (0.42, 0.05), (0.46, 0.08), (0.39, 0.1), (0.42, 0.13), (0.33, 0.13), (0.34, 0.16), (0.24, 0.14)]
    trail = [(0.16, 0.15), (0.1, 0.13), (0.05, 0.1)]
    pts = lead + tips + trail
    zc = lambda x: 0.03 + 0.04 * x   # leve diedro para cima
    top = [(s * x, y, zc(x) + 0.006) for (x, y) in pts]
    bot = [(s * x, y, zc(x) - 0.006) for (x, y) in pts]
    c_top = (s * 0.2, 0.04, zc(0.2) + 0.012); c_bot = (s * 0.2, 0.04, zc(0.2) - 0.012)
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
    b.poly(verts, faces, M['feather'])
    # coberteiras: faixa mais clara de brilho azulado perto do ombro
    b.seg((s * 0.05, -0.04, zc(0.05) + 0.012), (s * 0.28, -0.05, zc(0.28) + 0.012), 0.06, M['sheen'], w2=0.03, d=0.01)
    return b


def corvo(coll, name='Corvo'):
    M = dict(
        feather=mat('CrowFeather', '#1c1a1a', rough=0.6),
        sheen=mat('CrowSheen', '#24262c', rough=0.5),
        beak=mat('CrowBeak', '#3a3632', rough=0.5),
        eye=mat('CrowEye', '#8a7a5a', rough=0.3),
    )
    b = B()
    b.ico((0, 0.0, 0.0), (0.075, 0.19, 0.08), M['feather'], jit=0.05, seed=1, sub=2, m2=M['sheen'], share=0.25)   # corpo
    b.ico((0, -0.19, 0.035), (0.058, 0.07, 0.06), M['feather'], jit=0.05, seed=2, sub=2)                         # cabeça
    b.seg((0, -0.235, 0.035), (0, -0.33, 0.015), 0.035, M['beak'], w2=0.004, d=0.04, d2=0.004)                    # bico
    for sx in (-1, 1):
        b.ico((sx * 0.04, -0.215, 0.05), (0.008, 0.008, 0.008), M['eye'], seed=3)
    # cauda em leque
    b.poly([(0, 0.14, 0.01), (-0.07, 0.34, 0.0), (-0.03, 0.36, 0.0), (0.0, 0.34, 0.0), (0.03, 0.36, 0.0), (0.07, 0.34, 0.0)],
           [[0, 1, 2], [0, 2, 3], [0, 3, 4], [0, 4, 5]], M['feather'])
    b.poly([(0, 0.14, 0.0), (-0.07, 0.34, -0.01), (-0.03, 0.36, -0.01), (0.0, 0.34, -0.01), (0.03, 0.36, -0.01), (0.07, 0.34, -0.01)],
           [[2, 1, 0], [3, 2, 0], [4, 3, 0], [5, 4, 0]], M['feather'])
    # patas recolhidas
    for sx in (-1, 1):
        b.seg((sx * 0.025, 0.08, -0.06), (sx * 0.025, 0.17, -0.07), 0.012, M['beak'], d=0.012)
    return env_single(name, coll, b, [('AsaE', _wing(-1, M), (-0.05, -0.03, 0.03)), ('AsaD', _wing(1, M), (0.05, -0.03, 0.03))])


def build_corvo():
    """Monta o corvo na coleção Environment e devolve o nome."""
    c = collection('Environment')
    r = corvo(c)
    r.location = (480, 224, 0)
    midpoly(r, level=0, sharp_deg=35)
    return [r.name]
