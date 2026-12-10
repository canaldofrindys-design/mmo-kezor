# Kezor — Direção 2.0: miudezas de batalha para os mapas de evento e a Fortaleza (WorldBuilder.Arena.cs, WorldBuilder.Vigil.cs,
# WorldBuilder.Fortress.cs). A arquibancada da Arena, o pátio da Vigília e o pátio do defensor não tinham nada além das peças de
# colisão.
#   SuporteArmas  — suporte de armas de madeira (~2,1 × 1,7 m): cavaletes com pés, duas travessas, três lanças encostadas,
#                   duas espadas nos encaixes, um machado e um escudo redondo pendurado na ponta.
#   ArmasCaidas   — restos de luta (~1,6 m): escudo redondo partido, espada fincada no chão, elmo caído de lado, hastes de
#                   lança quebradas e um pano rasgado.
# Origem no chão, frente -Y (o lado das armas). Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_armas.py', encoding='utf-8').read(), G)
#   G['build_armas']()
#   G['export_v2'](ARMAS)   # Environment/
import math, random

ARMAS = ['SuporteArmas', 'ArmasCaidas']


def _ar_mats():
    return dict(
        wood=mat('RackWood', '#6a4e36', rough=0.85),
        woodD=mat('RackWoodDark', '#46321f', rough=0.9),
        iron=mat('RackIron', '#2e2a28', rough=0.6, metal=0.6),
        steel=mat('RackSteel', '#8e9294', rough=0.35, metal=0.8),
        steelD=mat('RackSteelDark', '#5c6064', rough=0.4, metal=0.8),
        leather=mat('RackLeather', '#4a2e1e', rough=0.8),
        brass=mat('RackBrass', '#a07c3a', rough=0.4, metal=0.8),
        cloth=mat('RackCloth', '#6a1e1a', rough=1.0),
        dirt=mat('RackDirt', '#3a3028', rough=1.0),
    )


def _sword(b, base, tip_dir, L, M, rot_z=0.0):
    """Espada de pé com a ponta em base e o cabo para tip_dir (vetor unitário)."""
    bx, by, bz = base; dx, dy, dz = tip_dir
    g = (bx + dx * L * 0.72, by + dy * L * 0.72, bz + dz * L * 0.72)
    b.seg(base, g, 0.085, M['steel'], w2=0.07, d=0.018, up=(-math.sin(rot_z), math.cos(rot_z), 0))
    b.seg((g[0] - 0.13 * math.cos(rot_z), g[1] - 0.13 * math.sin(rot_z), g[2]),
          (g[0] + 0.13 * math.cos(rot_z), g[1] + 0.13 * math.sin(rot_z), g[2]), 0.035, M['iron'], d=0.035)   # guarda
    h = (bx + dx * L * 0.94, by + dy * L * 0.94, bz + dz * L * 0.94)
    b.seg(g, h, 0.035, M['leather'], d=0.035)
    b.ico((bx + dx * L, by + dy * L, bz + dz * L), (0.035, 0.035, 0.035), M['brass'], seed=3)   # pomo


def _spear(b, p0, p1, M, broken=False):
    b.seg(p0, p1, 0.04, M['wood'], d=0.04)
    if broken:
        return
    dx, dy, dz = (p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]); n = math.sqrt(dx * dx + dy * dy + dz * dz)
    ux, uy, uz = dx / n, dy / n, dz / n
    t0 = p1; t1 = (p1[0] + ux * 0.3, p1[1] + uy * 0.3, p1[2] + uz * 0.3)
    b.seg(t0, t1, 0.09, M['steel'], w2=0.0, d=0.02)
    b.seg((p1[0] - ux * 0.06, p1[1] - uy * 0.06, p1[2] - uz * 0.06), p1, 0.055, M['iron'], d=0.055)   # alvado


def _shield(b, loc, rot, R, M, broken=False):
    b.tf(loc=loc, rot=rot)
    if broken:   # dois terços do disco: fatia faltando
        n = 9; pts = [(0, 0)]
        for i in range(n + 1):
            a = math.radians(-60 + 240 * i / n)
            pts.append((math.cos(a) * R, math.sin(a) * R))
        verts = [(x, y, 0.0) for x, y in pts] + [(x, y, 0.05) for x, y in pts]
        m = len(pts); faces = []
        faces.append(list(range(m))[::-1]); faces.append([m + i for i in range(m)])
        for i in range(m):
            j = (i + 1) % m
            faces.append([i, j, m + j, m + i])
        b.poly(verts, faces, M['wood'])
        b.cyl((0, 0, 0.04), 0.1, 0.07, 0.07, 8, M['steelD'])
    else:
        b.lathe((0, 0, 0), [(0.0, 0.0), (R, 0.0), (R, 0.05), (R * 0.9, 0.07), (0.0, 0.08)], 12, [M['wood'], M['iron'], M['wood'], M['wood']])
        b.lathe((0, 0, 0.07), [(0.12, 0.0), (0.1, 0.06), (0.0, 0.08)], 8, M['steelD'])
        b.box((0, 0, 0.075), (R * 1.7, 0.08, 0.012), M['cloth'])   # faixa pintada
    b.reset()


def suporte_armas(coll, name='SuporteArmas'):
    M = _ar_mats(); b = B()
    W = 1.0
    for s in (-1, 1):   # cavaletes em A
        b.seg((s * W, -0.32, 0.0), (s * W, 0.0, 1.6), 0.09, M['wood'], d=0.09)
        b.seg((s * W, 0.32, 0.0), (s * W, 0.0, 1.6), 0.09, M['woodD'], d=0.09)
        b.seg((s * W, -0.22, 0.5), (s * W, 0.22, 0.5), 0.06, M['woodD'], d=0.06)
        b.box((s * W, 0.0, 1.62), (0.14, 0.14, 0.08), M['iron'])
    b.seg((-W - 0.08, 0.0, 1.5), (W + 0.08, 0.0, 1.5), 0.08, M['wood'], d=0.08)       # travessa de cima
    b.seg((-W, -0.22, 0.5), (W, -0.22, 0.5), 0.07, M['woodD'], d=0.07)                 # travessa dos encaixes
    for x in (-0.55, -0.15, 0.25):   # lanças encostadas na travessa de cima
        _spear(b, (x - 0.05, -0.42, 0.0), (x + 0.03, 0.06, 1.95), M)
    for x in (0.55, 0.78):   # espadas de ponta para baixo, apoiadas nos encaixes
        _sword(b, (x, -0.3, 0.05), (0.0, 0.13, 0.99), 1.05, M, rot_z=0.0)
    # machado de cabo longo encostado na ponta direita
    b.seg((0.98, -0.45, 0.0), (0.92, -0.08, 1.35), 0.05, M['woodD'], d=0.05)
    b.tf(loc=(0.93, -0.12, 1.22), rot=(0, 0, 0))
    b.prism([(0.0, -0.08), (0.28, -0.16), (0.32, 0.0), (0.28, 0.16), (0.0, 0.08)], -0.015, 0.015, M['steelD'])
    b.reset()
    _shield(b, (-W + 0.02, -0.24, 1.02), (90, 0, 0), 0.42, M)   # escudo pendurado na frente do cavalete esquerdo
    b.box((-W + 0.02, -0.17, 1.44), (0.04, 0.12, 0.04), M['leather'])   # alça
    return env_single(name, coll, b)


def armas_caidas(coll, name='ArmasCaidas'):
    M = _ar_mats(); b = B(); rnd = random.Random(7202)
    b.lathe((0, 0, 0), [(0.0, 0.0), (0.85, 0.0), (0.7, 0.025), (0.0, 0.03)], 9, M['dirt'], sy=0.75)   # terra batida e revirada
    _shield(b, (-0.35, 0.15, 0.06), (8, -12, 30), 0.45, M, broken=True)   # escudo partido deitado
    _sword(b, (0.35, -0.05, -0.15), (0.12, 0.05, 0.99), 1.0, M, rot_z=0.6)  # espada fincada, meio torta
    # elmo caído de lado
    b.tf(loc=(0.15, 0.45, 0.17), rot=(80, 10, 140))
    b.lathe((0, 0, 0), [(0.17, 0.0), (0.18, 0.12), (0.15, 0.22), (0.0, 0.28)], 10, M['steelD'])
    b.box((0, -0.15, 0.08), (0.05, 0.06, 0.16), M['steelD'])   # nasal
    b.reset()
    # hastes de lança quebradas
    _spear(b, (-0.9, -0.4, 0.04), (0.1, -0.6, 0.06), M)
    _spear(b, (-0.5, 0.65, 0.04), (-0.05, 0.85, 0.05), M, broken=True)
    b.seg((-0.05, 0.85, 0.05), (0.05, 0.88, 0.09), 0.03, M['woodD'], w2=0.01, d=0.03, d2=0.01)   # ponta lascada
    # pano rasgado enroscado na espada e caído no chão
    pts = [(0.37, -0.12, 0.62), (0.5, -0.2, 0.4), (0.62, -0.32, 0.1), (0.8, -0.5, 0.02)]
    verts = []; faces = []
    for i, (x, y, z) in enumerate(pts):
        w = 0.15 - i * 0.02
        verts += [(x - w * 0.8, y - w * 0.6, z), (x + w * 0.8, y + w * 0.6 + 0.01, z + 0.005)]
    for i in range(len(pts) - 1):
        a = i * 2; faces.append([a, a + 1, a + 3, a + 2])
    b.poly(verts, faces, M['cloth'])
    verts2 = [(x, y, z + 0.012) for (x, y, z) in verts]
    b.poly(verts2, [f[::-1] for f in faces], M['cloth'])
    # pedrinhas
    for k in range(4):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.6, 0.9)
        b.ico((math.cos(a) * r, math.sin(a) * r * 0.8, 0.04), (0.07, 0.06, 0.05), M['dirt'], jit=0.3, seed=10 + k)
    return env_single(name, coll, b)


def build_armas():
    """Monta as duas peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (suporte_armas, armas_caidas)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 6, 152, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
