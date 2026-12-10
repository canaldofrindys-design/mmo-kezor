# Kezor — Direção 2.0: morcego para as revoadas das masmorras (Cripta e Catacumbas, BatSwarm.cs). Os corredores fechados
# não tinham nada vivo além dos monstros.
#   Morcego — morcego em voo (~0,55 m de envergadura): corpo peludo, cabeça com orelhas grandes e focinho curto, e as duas
#             asas de membrana como filhos separados (AsaE e AsaD), com o pivô no ombro, para o jogo bater as asas.
# Origem no meio do corpo, frente -Y (focinho). Asas montadas no espaço do modelo, como no kezor_corvo.py.
# Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_morcego.py', encoding='utf-8').read(), G)
#   G['build_morcego']()
#   G['export_v2'](MORCEGO)   # Environment/
import math

MORCEGO = ['Morcego']


def _bat_wing(s, M):
    """Asa do lado s (-1 esquerda, +1 direita): membrana entre os dedos, com bordo de fuga recortado em arcos, e os
    ossos dos dedos em relevo por cima. Dois lados (a membrana é fina)."""
    b = B()
    # contorno (x para fora, y para trás): antebraço no bordo de ataque, ponta do dedo maior, arcos entre os dedos
    pts = [(0.03, -0.02), (0.12, -0.05), (0.2, -0.04), (0.27, -0.06),      # antebraço até o polegar e o dedo maior
           (0.24, 0.0), (0.25, 0.05),                                    # arco entre o 2º e o 3º dedo
           (0.19, 0.04), (0.17, 0.1),                                    # arco entre o 3º e o 4º
           (0.12, 0.07), (0.07, 0.11),                                   # arco até a perna
           (0.04, 0.06)]
    zc = lambda x: 0.01 + 0.05 * x   # diedro leve
    top = [(s * x, y, zc(x) + 0.004) for (x, y) in pts]
    bot = [(s * x, y, zc(x) - 0.004) for (x, y) in pts]
    c_top = (s * 0.13, 0.01, zc(0.13) + 0.008); c_bot = (s * 0.13, 0.01, zc(0.13) - 0.008)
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
    b.poly(verts, faces, M['membrane'])
    # ossos: antebraço e três dedos saindo do pulso
    wrist = (s * 0.2, -0.04, zc(0.2) + 0.008)
    b.seg((s * 0.03, -0.02, zc(0.03) + 0.008), wrist, 0.014, M['bone'], w2=0.01, d=0.01)
    for (x, y) in ((0.27, -0.06), (0.25, 0.05), (0.17, 0.1)):
        b.seg(wrist, (s * x, y, zc(x) + 0.006), 0.008, M['bone'], w2=0.004, d=0.006)
    b.seg(wrist, (s * 0.21, -0.07, zc(0.21) + 0.012), 0.008, M['bone'], w2=0.003, d=0.006)   # polegar com garrinha
    return b


def morcego(coll, name='Morcego'):
    M = dict(
        fur=mat('BatFur', '#3a2e28', rough=0.9),
        furD=mat('BatFurDark', '#241c18', rough=0.9),
        membrane=mat('BatMembrane', '#2c2220', rough=0.6),
        bone=mat('BatFinger', '#4a3a32', rough=0.6),
        ear=mat('BatEar', '#5a4038', rough=0.6),
        eye=mat('BatEye', '#b06a3a', rough=0.2),
    )
    global ROUND
    old, ROUND = ROUND, False
    try:
        b = B()
        b.ico((0, 0.01, 0.0), (0.04, 0.075, 0.04), M['fur'], jit=0.08, seed=1, sub=2, m2=M['furD'], share=0.3)    # corpo
        b.ico((0, -0.07, 0.012), (0.032, 0.035, 0.032), M['fur'], jit=0.06, seed=2, sub=2)                        # cabeça
        b.seg((0, -0.095, 0.006), (0, -0.115, 0.0), 0.022, M['furD'], w2=0.012, d=0.018)                          # focinho
        for sx in (-1, 1):
            b.ico((sx * 0.016, -0.098, 0.02), (0.006, 0.006, 0.006), M['eye'], seed=3)
            # orelha grande, pontuda, aberta para fora
            b.seg((sx * 0.016, -0.07, 0.035), (sx * 0.04, -0.075, 0.085), 0.028, M['ear'], w2=0.004, d=0.008)
            # pernas para trás, com a membrana da cauda entre elas
            b.seg((sx * 0.018, 0.06, -0.01), (sx * 0.03, 0.12, -0.015), 0.01, M['bone'], d=0.01)
        b.poly([(-0.03, 0.12, -0.015), (0.03, 0.12, -0.015), (0.0, 0.16, -0.012), (0.0, 0.07, -0.005)],
               [[3, 1, 2, 0], [0, 2, 1, 3]], M['membrane'])                                                          # cauda
        return env_single(name, coll, b, [('AsaE', _bat_wing(-1, M), (-0.03, -0.02, 0.01)), ('AsaD', _bat_wing(1, M), (0.03, -0.02, 0.01))])
    finally:
        ROUND = old


def build_morcego():
    """Monta o morcego na coleção Environment e devolve o nome."""
    c = collection('Environment')
    r = morcego(c)
    r.location = (480, 228, 0)
    midpoly(r, level=0, sharp_deg=35)
    return [r.name]
