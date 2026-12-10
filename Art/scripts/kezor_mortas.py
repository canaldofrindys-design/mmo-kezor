# Kezor — Direção 2.0: refaz duas peças antigas de cenário que aparecem em quase todo mapa (pântanos, Vale, Escarpa, Pico, dunas).
# Os modelos antigos eram um tronco reto com espetos e um toco cônico; estes ficam com o mesmo tamanho e o mesmo pivô (no chão,
# no pé do tronco), então entram no lugar sem mexer no código.
#   ArvoreMorta  — árvore morta retorcida (~3,5 m): tronco torto com raízes abertas, um oco, placas de casca soltas e galhos que
#                  se ramificam e quebram em pontas; um galho partido caído no pé.
#   TocoPantano  — toco de pântano quebrado (~1,3 m): topo lascado em pontas, raízes saindo da turfa, musgo de turfa subindo
#                  por um lado e orelhas-de-pau em prateleira.
# Cores próximas das antigas (K_DeadWood, K_SwampBark, K_PeatMoss): os mapas tingem por cima (geada, cinza do Lúgubre).
# Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_mortas.py', encoding='utf-8').read(), G)
#   G['build_mortas']()
#   G['export_v2'](MORTAS)   # Environment/
import math, random
from mathutils import Vector, Matrix

MORTAS = ['ArvoreMorta', 'TocoPantano']


def _mo_mats():
    return dict(
        wood=mat('DeadWood2', '#3d342e', rough=0.95),
        woodL=mat('DeadWoodLight', '#5a4e44', rough=0.95),
        woodD=mat('DeadWoodDark', '#26201c', rough=1.0),
        core=mat('DeadWoodCore', '#6e5e4e', rough=0.9),
        bark=mat('SwampBark2', '#4b3f30', rough=0.95),
        barkD=mat('SwampBarkDark', '#2e2620', rough=1.0),
        moss=mat('PeatMoss2', '#3e4a28', rough=1.0),
        mossL=mat('PeatMossLight', '#525e32', rough=1.0),
        fungus=mat('ShelfFungus', '#8a7458', rough=0.8),
        fungusD=mat('ShelfFungusDark', '#5a4632', rough=0.8),
    )


def _rot_towards(d, ang, axis_seed):
    """Gira a direção d por ang (graus) em volta de um eixo perpendicular sorteado."""
    d = Vector(d).normalized()
    ref = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
    p = d.cross(ref).normalized()
    p = Matrix.Rotation(axis_seed, 3, d) @ p
    return (Matrix.Rotation(math.radians(ang), 3, p) @ d).normalized()


def _tube(b, pts, radii, m, n=8, cap_top=True):
    """Tubo contínuo por uma polilinha (anéis perpendiculares à direção local): tronco sem emendas."""
    pts = [Vector(p) for p in pts]
    verts, faces = [], []
    prev_side = None
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        ref = Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))
        side = d.cross(ref).normalized() if prev_side is None else (prev_side - d * prev_side.dot(d)).normalized()
        prev_side = side
        up = d.cross(side).normalized()
        for k in range(n):
            a = 2 * math.pi * k / n
            r = radii[i] * (1.0 + 0.07 * math.sin(a * 3 + i))   # casca irregular
            verts.append(tuple(p + side * math.cos(a) * r + up * math.sin(a) * r))
    for i in range(len(pts) - 1):
        for k in range(n):
            a, c = i * n + k, i * n + (k + 1) % n
            faces.append([a, c, c + n, a + n])
    if cap_top:
        top = len(verts); verts.append(tuple(pts[-1] + (pts[-1] - pts[-2]).normalized() * radii[-1] * 0.3))
        base = (len(pts) - 1) * n
        for k in range(n):
            faces.append([base + k, base + (k + 1) % n, top])
    b.poly(verts, faces, m)


def _branch(b, rnd, p, d, L, w, depth, M, segs=3):
    """Galho em segmentos tortos; ramifica em dois no fim e afina até uma ponta quebrada."""
    cur = Vector(p); dirv = Vector(d).normalized()
    for i in range(segs):
        dirv = _rot_towards(dirv, rnd.uniform(6, 16), rnd.uniform(0, 6.28))
        dirv.z += 0.06 if depth > 0 else -0.04      # galho grosso sobe, ponta fina pende
        dirv.normalize()
        nxt = cur + dirv * (L / segs)
        w0 = w * (1 - 0.22 * i / segs); w1 = w * (1 - 0.22 * (i + 1) / segs)
        b.seg(tuple(cur), tuple(nxt), w0, M['wood'] if (i + depth) % 2 else M['woodL'], w2=w1, d=w0 * 0.9, d2=w1 * 0.9)
        if i < segs - 1:
            b.ico(tuple(nxt), (w1 * 0.55, w1 * 0.55, w1 * 0.55), M['wood'], seed=int(rnd.random() * 99))
        cur = nxt
    w_end = w * 0.78
    if depth <= 0 or w_end < 0.025:
        tip = cur + dirv * (L * 0.28)
        b.seg(tuple(cur), tuple(tip), w_end, M['woodD'], w2=0.006, d=w_end * 0.9, d2=0.006)   # ponta quebrada
        return
    b.ico(tuple(cur), (w_end * 0.6, w_end * 0.6, w_end * 0.6), M['wood'], seed=int(rnd.random() * 99))
    spread = rnd.uniform(26, 42)
    a0 = rnd.uniform(0, 6.28)
    for k in range(2):
        nd = _rot_towards(dirv, spread * (1.0 if k == 0 else 0.7), a0 + k * math.pi)
        _branch(b, rnd, cur, nd, L * rnd.uniform(0.62, 0.78), w_end * (0.95 if k == 0 else 0.75), depth - 1, M, segs=2)


def arvore_morta(coll, name='ArvoreMorta'):
    global ROUND
    M = _mo_mats(); b = B(); rnd = random.Random(10101)
    old, ROUND = ROUND, False
    try:
        # tronco: seis anéis tortos (lathe em pedaços, cada um inclinado um pouco mais)
        pts = [Vector((0, 0, 0))]
        lean = Vector((0.0, 0.0, 1.0))
        for i in range(5):
            lean = (lean + Vector((rnd.uniform(-0.14, 0.14), rnd.uniform(-0.14, 0.14), 0))).normalized()
            pts.append(pts[-1] + lean * 0.36)
        widths = [0.34, 0.27, 0.23, 0.2, 0.17, 0.14]
        _tube(b, [pts[0] - Vector((0, 0, 0.08))] + pts, [0.36] + widths, M['wood'], n=9)
        # raízes abertas no pé
        for k in range(5):
            a = k * 2 * math.pi / 5 + rnd.uniform(-0.3, 0.3)
            p0 = (math.cos(a) * 0.18, math.sin(a) * 0.18, 0.32)
            p1 = (math.cos(a) * 0.48, math.sin(a) * 0.48, 0.06)
            p2 = (math.cos(a + 0.2) * 0.78, math.sin(a + 0.2) * 0.78, -0.05)
            _tube(b, [p0, p1, p2], [0.1, 0.075, 0.025], M['wood'], n=6)
        # oco escuro na frente do tronco e placas de casca soltas
        b.ico((0.02, -0.25, 0.75), (0.1, 0.06, 0.17), M['woodD'], jit=0.15, seed=30)
        b.ico((0.02, -0.21, 0.75), (0.13, 0.05, 0.21), M['core'], jit=0.15, seed=31)
        for (z, a) in ((0.45, 2.2), (1.3, -0.6), (1.7, 1.1)):
            r = 0.27 - z * 0.06
            b.tf(loc=(math.cos(a) * r, math.sin(a) * r, z), rot=(0, 18, math.degrees(a)))
            b.box((0, 0, 0), (0.04, 0.16, 0.34), M['woodD'])
            b.reset()
        # galhos: dois grossos no alto e um baixo, cada um ramificando duas vezes
        top = pts[-1]
        _branch(b, rnd, tuple(top), (0.5, 0.2, 0.85), 0.92, 0.12, 2, M)
        _branch(b, rnd, tuple(top), (-0.55, -0.1, 0.8), 0.8, 0.11, 2, M)
        _branch(b, rnd, tuple(pts[3]), (0.2, -0.85, 0.45), 0.8, 0.09, 1, M)
        _branch(b, rnd, tuple(pts[2]), (-0.7, 0.55, 0.35), 0.6, 0.075, 1, M)
        # toco de galho quebrado no tronco e o pedaço caído no pé
        b.seg(tuple(pts[4]), tuple(pts[4] + Vector((0.3, 0.25, 0.05))), 0.1, M['woodD'], w2=0.06, d=0.09, d2=0.05)
        b.seg((0.55, -0.6, 0.05), (1.05, -0.2, 0.07), 0.09, M['wood'], w2=0.05, d=0.08, d2=0.04)
        b.seg((0.8, -0.4, 0.06), (0.9, -0.62, 0.1), 0.04, M['woodD'], w2=0.01, d=0.04, d2=0.01)
    finally:
        ROUND = old
    return env_single(name, coll, b)


def toco_pantano(coll, name='TocoPantano'):
    global ROUND
    M = _mo_mats(); b = B(); rnd = random.Random(10202)
    old, ROUND = ROUND, False
    try:
        R = 0.42
        b.lathe((0, 0, -0.1), [(R * 1.25, 0.0), (R * 1.05, 0.25), (R, 0.6), (R * 0.92, 0.9)], 11, [M['bark'], M['bark'], M['barkD']], caps=False)
        # topo lascado: pontas de alturas diferentes em volta da borda, miolo claro por dentro
        n = 9
        for i in range(n):
            a = i * 2 * math.pi / n
            h = rnd.uniform(0.1, 0.45) if i % 3 else rnd.uniform(0.35, 0.55)
            r0 = R * 0.92
            p0 = (math.cos(a) * r0 * 0.85, math.sin(a) * r0 * 0.85, 0.8)
            p1 = (math.cos(a) * r0 * 0.75, math.sin(a) * r0 * 0.75, 0.8 + h)
            b.seg(p0, p1, 0.2, M['barkD'] if i % 2 else M['bark'], w2=0.01, d=0.08, d2=0.01, up=(math.cos(a), math.sin(a), 0))
        b.lathe((0, 0, 0.8), [(R * 0.8, 0.0), (R * 0.4, 0.06), (0.0, 0.02)], 9, [M['core'], M['woodL']])
        b.ico((0, 0, 0.8), (R * 0.35, R * 0.35, 0.05), M['woodD'], jit=0.2, seed=3)   # podre no meio
        # raízes saindo da turfa
        for k in range(6):
            a = k * 2 * math.pi / 6 + rnd.uniform(-0.25, 0.25)
            p0 = (math.cos(a) * R * 0.85, math.sin(a) * R * 0.85, 0.36)
            p1 = (math.cos(a) * (R + 0.18), math.sin(a) * (R + 0.18), 0.1)
            p2 = (math.cos(a + 0.1) * (R + 0.42), math.sin(a + 0.1) * (R + 0.42), -0.1)
            _tube(b, [p0, p1, p2], [0.12, 0.1, 0.06], M['bark'], n=6)
    finally:
        ROUND = old
    # musgo de turfa subindo por um lado e no chão
    b.ico((-0.3, 0.22, 0.32), (0.2, 0.17, 0.38), M['moss'], jit=0.3, seed=20)
    b.ico((-0.48, 0.36, 0.02), (0.4, 0.32, 0.16), M['moss'], jit=0.3, seed=21)
    b.ico((0.42, -0.32, 0.02), (0.26, 0.22, 0.12), M['moss'], jit=0.3, seed=22)
    b.ico((-0.22, 0.28, 0.6), (0.1, 0.08, 0.12), M['mossL'], jit=0.3, seed=23)
    # orelhas-de-pau em prateleira
    for k, (a, z, r) in enumerate(((0.3, 0.55, 0.13), (0.1, 0.42, 0.1), (0.55, 0.38, 0.08), (2.6, 0.62, 0.09))):
        rr = R * 0.98
        b.tf(loc=(math.cos(a) * rr, math.sin(a) * rr, z), rot=(0, 0, math.degrees(a)))
        b.lathe((0, 0, 0), [(0.0, 0.0), (r, 0.0), (r * 0.9, 0.03), (0.0, 0.05)], 8, [M['fungusD'], M['fungus'], M['fungus']], sx=0.6, sy=1.0)
        b.reset()
    return env_single(name, coll, b)


def build_mortas():
    """Monta as duas peças na coleção Environment, enfileiradas, e devolve os nomes."""
    c = collection('Environment')
    fns = (arvore_morta, toco_pantano)
    out = []
    for i, fn in enumerate(fns):
        r = fn(c)
        r.location = (480 + i * 6, 188, 0)
        midpoly(r, level=0, sharp_deg=35)
        out.append(r.name)
    return out
