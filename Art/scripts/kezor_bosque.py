# Kezor — Direção 2.0: chão do Bosque Cinzento (o mato em volta da vila no Vale; WorldBuilder.BuildValeLandmarks). Entre as
# árvores só havia pedras e arbustos: faltava o miúdo do chão de floresta.
#   Samambaia     — touceira de samambaia (~1 m): frondes arqueadas em leque, folíolos em dente de serra.
#   FloresCampo   — moita de flores do campo (~0,9 m): capim fino e flores miúdas em ocre, lilás apagado e branco-osso.
#   TocoMusgo     — toco de árvore cortada (~0,9 m) com raízes, anéis no corte, musgo e um cogumelo de orelha.
#   TroncoMusgo   — tronco caído (~3,8 m), oco numa ponta, galhos partidos, musgo por cima e samambaia nova nascendo.
# Cores dessaturadas da paleta Mundo (Vegetacao, Madeira, MusgoCinza). Origem no chão, frente -Y.
# Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_bosque.py', encoding='utf-8').read(), G)
#   G['build_bosque']()
#   G['export_v2'](BOSQUE)   # Environment/
import math, random

BOSQUE = ['Samambaia', 'FloresCampo', 'TocoMusgo', 'TroncoMusgo']


def _bq_mats():
    return dict(
        fern=mat('ForestFern', '#4f5a3e', rough=0.9),
        fernD=mat('ForestFernDark', '#33402a', rough=0.9),
        fernL=mat('ForestFernLight', '#6b7550', rough=0.9),
        grass=mat('ForestGrass', '#5c6544', rough=0.95),
        ochre=mat('FlowerOchre', '#b08a3e', rough=0.8),
        lilac=mat('FlowerLilac', '#8a7a9a', rough=0.8),
        bone=mat('FlowerBone', '#c2b89e', rough=0.8),
        heart=mat('FlowerHeart', '#6b4a32', rough=0.8),
        bark=mat('ForestBark', '#4a3324', rough=0.95),
        barkD=mat('ForestBarkDark', '#2a1d14', rough=1.0),
        wood=mat('ForestCutWood', '#8a6a48', rough=0.9),
        woodD=mat('ForestCutWoodDark', '#6b4a32', rough=0.9),
        moss=mat('ForestMoss', '#4f5a3e', rough=1.0),
        mossL=mat('ForestMossLight', '#6b7550', rough=1.0),
        shroom=mat('ForestShroom', '#9a8466', rough=0.7),
    )


def _frond(b, base, ang, L, lift, m, n=6, w=0.07):
    """Fronde arqueada: raque curva saindo de base na direção ang, com folíolos alternados em dente de serra (dois lados)."""
    ca, sa = math.cos(ang), math.sin(ang)
    pts = []
    for i in range(n + 1):
        t = i / n
        r = L * t
        z = lift * math.sin(t * math.pi * 0.85) + 0.02
        pts.append((base[0] + ca * r, base[1] + sa * r, base[2] + z))
    verts = []; faces = []
    # lâmina em zigue-zague: a cada passo, um ponto da raque e as pontas dos folíolos dos dois lados
    for i, (x, y, z) in enumerate(pts):
        t = i / n
        ww = w * math.sin(min(1.0, t * 1.1 + 0.12) * math.pi) * (1.25 if i % 2 == 0 else 0.35)
        px, py = -sa, ca
        verts += [(x + px * ww, y + py * ww, z - 0.01), (x, y, z + 0.012), (x - px * ww, y - py * ww, z - 0.01)]
    for i in range(n):
        a = i * 3; c = a + 3
        faces += [[a, a + 1, c + 1, c], [a + 1, a + 2, c + 2, c + 1]]
    b.poly(verts, faces, m)
    verts2 = [(x, y, z - 0.006) for (x, y, z) in verts]   # verso (a folha é vista dos dois lados)
    b.poly(verts2, [f[::-1] for f in faces], m)


def samambaia(coll, name='Samambaia'):
    M = _bq_mats(); b = B(); rnd = random.Random(8101)
    cols = (M['fern'], M['fernD'], M['fernL'])
    for k in range(11):
        ang = k * 2 * math.pi / 11 + rnd.uniform(-0.2, 0.2)
        L = rnd.uniform(0.6, 0.95); lift = rnd.uniform(0.35, 0.6)
        _frond(b, (math.cos(ang) * 0.04, math.sin(ang) * 0.04, 0.0), ang, L, lift, cols[k % 3], n=10, w=rnd.uniform(0.09, 0.12))
    # brotos enrolados no meio
    for k in range(3):
        a = k * 2.1
        b.ico((math.cos(a) * 0.06, math.sin(a) * 0.06, 0.18 + k * 0.03), (0.035, 0.035, 0.035), M['fernL'], seed=k)
        b.seg((math.cos(a) * 0.05, math.sin(a) * 0.05, 0.0), (math.cos(a) * 0.06, math.sin(a) * 0.06, 0.17 + k * 0.03), 0.02, M['fernD'], d=0.02)
    return env_single(name, coll, b)


def _flower(b, c, r, m, mh, petals=5):
    cx, cy, cz = c
    verts = [(cx, cy, cz + 0.01)]; faces = []
    for i in range(petals * 2):
        a = i * math.pi / petals
        rr = r if i % 2 == 0 else r * 0.4
        verts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr, cz + (0.012 if i % 2 == 0 else 0.0)))
    nn = petals * 2
    for i in range(nn):
        faces.append([0, 1 + i, 1 + (i + 1) % nn])
    b.poly(verts, faces, m)
    b.poly([(x, y, z - 0.004) for (x, y, z) in verts], [f[::-1] for f in faces], m)
    b.ico((cx, cy, cz + 0.015), (r * 0.3, r * 0.3, r * 0.22), mh, seed=1)


def flores_campo(coll, name='FloresCampo'):
    M = _bq_mats(); b = B(); rnd = random.Random(8202)
    # capim: lâminas finas em tufos
    for k in range(20):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.0, 0.42)
        x, y = math.cos(a) * r, math.sin(a) * r
        h = rnd.uniform(0.14, 0.32); lean = rnd.uniform(0.06, 0.16); la = a + rnd.uniform(-0.5, 0.5)
        b.seg((x, y, 0.0), (x + math.cos(la) * lean, y + math.sin(la) * lean, h), 0.03, M['grass'] if k % 3 else M['fernD'], w2=0.0, d=0.008)
    # flores em hastes
    cols = (M['ochre'], M['lilac'], M['bone'])
    for k in range(13):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.05, 0.45)
        x, y = math.cos(a) * r, math.sin(a) * r
        h = rnd.uniform(0.2, 0.4)
        tx, ty = x + rnd.uniform(-0.06, 0.06), y + rnd.uniform(-0.06, 0.06)
        b.seg((x, y, 0.0), (tx, ty, h), 0.014, M['fernD'], d=0.014)
        _flower(b, (tx, ty, h), rnd.uniform(0.055, 0.08), cols[k % 3], M['heart'] if k % 3 != 1 else M['ochre'])
        b.seg((x * 0.7 + tx * 0.3, y * 0.7 + ty * 0.3, h * 0.35), (x * 0.5 + tx * 0.5 + 0.05, y * 0.5 + ty * 0.5, h * 0.45), 0.04,
              M['grass'], w2=0.0, d=0.006)   # folhinha na haste
    return env_single(name, coll, b)


def toco_musgo(coll, name='TocoMusgo'):
    M = _bq_mats(); b = B(); rnd = random.Random(8303)
    # tronco cortado em leve tronco de cone, corte inclinado
    b.lathe((0, 0, 0), [(0.36, 0.0), (0.32, 0.25), (0.29, 0.55)], 9, [M['bark'], M['barkD']])
    b.tf(loc=(0, 0, 0.55), rot=(6, 0, 0))
    b.lathe((0, 0, 0), [(0.3, 0.0), (0.22, 0.02), (0.12, 0.025), (0.0, 0.03)], 9, [M['wood'], M['woodD'], M['wood']])
    b.reset()
    # uma lasca de casca levantada na borda do corte
    b.seg((0.0, 0.29, 0.5), (0.02, 0.33, 0.66), 0.12, M['barkD'], w2=0.05, d=0.03)
    # raízes
    for k in range(5):
        a = k * 2 * math.pi / 5 + rnd.uniform(-0.3, 0.3)
        p0 = (math.cos(a) * 0.26, math.sin(a) * 0.26, 0.2)
        p1 = (math.cos(a) * 0.45, math.sin(a) * 0.45, 0.06)
        p2 = (math.cos(a + 0.15) * 0.62, math.sin(a + 0.15) * 0.62, -0.06)
        b.seg(p0, p1, 0.17, M['bark'], w2=0.13, d=0.14, d2=0.1)
        b.seg(p1, p2, 0.13, M['bark'], w2=0.08, d=0.1, d2=0.06)
        b.ico(p1, (0.075, 0.075, 0.06), M['bark'], seed=10 + k)
    # musgo numa face e no pé
    b.ico((-0.24, 0.2, 0.22), (0.17, 0.14, 0.24), M['mossL'], jit=0.3, seed=20)
    b.ico((-0.38, 0.32, 0.03), (0.3, 0.22, 0.08), M['mossL'], jit=0.3, seed=21)
    b.ico((0.0, 0.0, 0.59), (0.14, 0.12, 0.03), M['moss'], jit=0.3, seed=22)   # musgo começando no corte
    # cogumelos de orelha na casca
    for k, z in enumerate((0.3, 0.38)):
        b.tf(loc=(0.3, -0.12 + k * 0.08, z), rot=(0, -12, -20))
        b.lathe((0, 0, 0), [(0.0, 0.0), (0.09, 0.0), (0.08, 0.025), (0.0, 0.03)], 7, M['shroom'], sx=1.0, sy=0.6)
        b.reset()
    return env_single(name, coll, b)


def tronco_musgo(coll, name='TroncoMusgo'):
    M = _bq_mats(); b = B(); rnd = random.Random(8404)
    L = 3.6; R = 0.3
    # tronco deitado ao longo de X, um pouco enterrado (eixo do lathe girado para X)
    b.tf(loc=(-L / 2, 0, R * 0.85), rot=(0, 90, 0))
    b.lathe((0, 0, 0), [(R * 0.62, 0.0), (R, 0.02), (R * 1.05, L * 0.3), (R * 0.95, L * 0.7), (R * 0.85, L)], 10,
            [M['barkD'], M['bark'], M['bark'], M['barkD']], caps=False)
    b.lathe((0, 0, L), [(R * 0.85, 0.0), (R * 0.5, 0.01), (0.0, 0.02)], 10, [M['wood'], M['woodD']])   # ponta serrada
    b.lathe((0, 0, 0.02), [(R * 0.62, 0.0), (R * 0.55, 0.4), (0.0, 0.6)], 10, M['barkD'], caps=False)     # boca oca escura
    b.reset()
    # galhos partidos
    for (x, a, l) in ((-0.6, 40, 0.6), (0.5, -60, 0.45), (1.1, 120, 0.35)):
        ra = math.radians(a)
        p0 = (x, math.cos(ra) * R * 0.8, R * 0.85 + math.sin(ra) * R * 0.8)
        p1 = (x + 0.15, math.cos(ra) * (R + l), R * 0.85 + math.sin(ra) * (R + l))
        b.seg(p0, p1, 0.1, M['bark'], w2=0.04, d=0.1, d2=0.04)
    # musgo por cima em placas
    for k in range(5):
        x = -1.5 + k * 0.7 + rnd.uniform(-0.15, 0.15)
        b.ico((x, rnd.uniform(-0.08, 0.08), R * 1.7), (rnd.uniform(0.25, 0.4), 0.22, 0.07), M['moss'] if k % 2 else M['mossL'], jit=0.3, seed=30 + k)
    # samambaia nova nascendo encostada
    for k in range(5):
        ang = math.radians(-90 + rnd.uniform(-50, 50))
        _frond(b, (0.4 + k * 0.12, -0.32, 0.0), ang, rnd.uniform(0.35, 0.5), rnd.uniform(0.2, 0.32), M['fernL'] if k % 2 else M['fern'], n=5, w=0.07)
    # cogumelos no pé
    for k in range(3):
        x = -1.2 + k * 0.18
        b.cyl((x, -0.3, 0.0), 0.02, 0.018, 0.08, 5, M['bone'])
        b.lathe((x, -0.3, 0.07), [(0.0, 0.0), (0.05, 0.0), (0.04, 0.03), (0.0, 0.045)], 7, M['shroom'])
    return env_single(name, coll, b)


def build_bosque():
    """Monta as quatro peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (samambaia, flores_campo, toco_musgo, tronco_musgo)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 6, 164, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
