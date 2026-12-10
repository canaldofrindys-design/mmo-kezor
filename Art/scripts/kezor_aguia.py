# Kezor — Direção 2.0: águia-das-rochas para os céus da Escarpa, do Pico da Geada e das Dunas (CrowFlock.cs troca o
# corvo por ela nesses mapas). Voa mais alto, em círculos largos, quase sempre planando.
#   Aguia — ave de rapina em voo (~1,7 m de envergadura): corpo, cabeça clara com bico curvo, cauda em leque curto e
#           as duas asas largas como filhos (AsaE e AsaD), com o pivô no ombro e as primárias abertas como dedos.
# Origem no meio do corpo, frente -Y (bico). Asas montadas no espaço do modelo, como no kezor_corvo.py.
# Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_aguia.py', encoding='utf-8').read(), G)
#   G['build_aguia']()
#   G['export_v2'](AGUIA)   # Environment/
import math

AGUIA = ['Aguia']


def _eagle_wing(s, M):
    """Asa larga do lado s, com cinco primárias separadas na ponta (dedos) e faixa clara nas coberteiras."""
    b = B()
    pts = [(0.07, -0.1), (0.35, -0.15), (0.6, -0.13),
           (0.8, -0.1), (0.76, -0.06), (0.86, -0.05), (0.8, -0.01), (0.86, 0.02), (0.78, 0.04), (0.82, 0.08),
           (0.72, 0.09), (0.74, 0.13), (0.62, 0.14),
           (0.45, 0.2), (0.25, 0.22), (0.08, 0.16)]
    zc = lambda x: 0.02 + 0.06 * x   # diedro em V aberto
    top = [(s * x, y, zc(x) + 0.008) for (x, y) in pts]
    bot = [(s * x, y, zc(x) - 0.008) for (x, y) in pts]
    c_top = (s * 0.4, 0.03, zc(0.4) + 0.016); c_bot = (s * 0.4, 0.03, zc(0.4) - 0.016)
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
    b.poly(verts, faces, M['brown'])
    b.seg((s * 0.66, -0.1, zc(0.66) + 0.014), (s * 0.7, 0.12, zc(0.7) + 0.014), 0.14, M['dark'], w2=0.08, d=0.01)   # primárias escuras
    b.seg((s * 0.1, -0.09, zc(0.1) + 0.014), (s * 0.5, -0.11, zc(0.5) + 0.014), 0.07, M['tan'], w2=0.04, d=0.01)    # coberteiras claras
    return b


def aguia(coll, name='Aguia'):
    M = dict(
        brown=mat('EagleBrown', '#5a4232', rough=0.8),
        dark=mat('EagleDark', '#2a2018', rough=0.8),
        tan=mat('EagleTan', '#a08458', rough=0.8),
        head=mat('EagleHead', '#8a7250', rough=0.8),
        beak=mat('EagleBeak', '#c89a3a', rough=0.5),
        eye=mat('EagleEye', '#d8a020', rough=0.2),
    )
    global ROUND
    old, ROUND = ROUND, False
    try:
        b = B()
        b.ico((0, 0.02, 0.0), (0.09, 0.22, 0.09), M['brown'], jit=0.06, seed=71, sub=2, m2=M['dark'], share=0.3)   # corpo
        b.ico((0, -0.21, 0.035), (0.06, 0.075, 0.062), M['head'], jit=0.05, seed=72, sub=2)                        # cabeça clara
        b.seg((0, -0.27, 0.04), (0, -0.33, 0.01), 0.034, M['beak'], w2=0.008, d=0.034, d2=0.01)                     # bico
        b.seg((0, -0.33, 0.012), (0, -0.335, -0.012), 0.01, M['beak'], w2=0.003, d=0.01)                            # gancho
        for sx in (-1, 1):
            b.ico((sx * 0.042, -0.24, 0.055), (0.009, 0.009, 0.009), M['eye'], seed=73)
            b.seg((sx * 0.03, 0.1, -0.07), (sx * 0.03, 0.2, -0.08), 0.018, M['beak'], d=0.018)                     # garras recolhidas
        b.poly([(0, 0.18, 0.01), (-0.1, 0.4, 0.0), (-0.04, 0.42, 0.0), (0.04, 0.42, 0.0), (0.1, 0.4, 0.0)],
               [[0, 1, 2], [0, 2, 3], [0, 3, 4]], M['dark'])
        b.poly([(0, 0.18, 0.0), (-0.1, 0.4, -0.01), (-0.04, 0.42, -0.01), (0.04, 0.42, -0.01), (0.1, 0.4, -0.01)],
               [[2, 1, 0], [3, 2, 0], [4, 3, 0]], M['dark'])
        return env_single(name, coll, b, [('AsaE', _eagle_wing(-1, M), (-0.07, -0.04, 0.03)), ('AsaD', _eagle_wing(1, M), (0.07, -0.04, 0.03))])
    finally:
        ROUND = old


def build_aguia():
    """Monta a águia na coleção Environment e devolve o nome."""
    c = collection('Environment')
    r = aguia(c)
    r.location = (480, 232, 0)
    midpoly(r, level=0, sharp_deg=35)
    return [r.name]
