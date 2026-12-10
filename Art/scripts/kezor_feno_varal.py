# Kezor — Direção 2.0: refaz o feno e o varal da vila (os antigos tinham amarelo e cores de bandeira saturados, fora da paleta
# sóbria) e os põe na rua: o feno ao lado do Estábulo do Doran, os varais nos quintais dos cantos.
#   Feno   — monte de feno solto (~2 m) com dois fardos amarrados encostados, um forcado espetado e palha caída em volta.
#   Varal  — varal de quintal (~3,3 m): dois postes com travessa e escora, corda que cede no meio, lençol, camisa e pano
#            pendurados, prendedores e um cesto de vime no pé.
# Cores da paleta Mundo (Terra, Madeira, TecidoMundo). Origem no chão, frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_feno_varal.py', encoding='utf-8').read(), G)
#   G['build_feno_varal']()
#   G['export_v2'](FENO_VARAL)   # Environment/
import math, random

FENO_VARAL = ['Feno', 'Varal']


def _fv_mats():
    return dict(
        hay=mat('HayMuted', '#8a7656', rough=1.0),
        hayL=mat('HayMutedLight', '#a08a62', rough=1.0),
        hayD=mat('HayMutedDark', '#6b5a42', rough=1.0),
        wood=mat('VillageWood', '#6b4a32', rough=0.9),
        woodD=mat('VillageWoodDark', '#4a3324', rough=0.9),
        iron=mat('VillageIron', '#3a3430', rough=0.6, metal=0.6),
        rope=mat('VillageRope', '#8a7458', rough=1.0),
        linen=mat('ClothLinen', '#9a8466', rough=1.0),
        clothR=mat('ClothRust', '#5a3a30', rough=1.0),
        clothB=mat('ClothSlate', '#3a3f4a', rough=1.0),
        clothO=mat('ClothOchre', '#7a5a44', rough=1.0),
        wicker=mat('Wicker', '#7a6040', rough=1.0),
    )


def feno(coll, name='Feno'):
    M = _fv_mats(); b = B(); rnd = random.Random(12101)
    # monte solto: dois montes sobrepostos, base mais larga
    b.ico((0.0, 0.1, 0.0), (1.0, 0.85, 0.95), M['hay'], jit=0.18, seed=1, sub=2, m2=M['hayL'], zmin=0.0, share=0.4)
    b.ico((0.45, 0.35, 0.0), (0.6, 0.55, 0.62), M['hayL'], jit=0.2, seed=2, sub=1, m2=M['hay'], zmin=0.0, share=0.4)
    # fios de palha espetados no topo e na borda
    for k in range(14):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.2, 0.85)
        z = 0.95 * math.sqrt(max(0.0, 1 - (r / 1.0) ** 2)) - 0.04
        p0 = (math.cos(a) * r, 0.1 + math.sin(a) * r * 0.85, z)
        p1 = (p0[0] + math.cos(a) * 0.18, p0[1] + math.sin(a) * 0.18, z + rnd.uniform(0.05, 0.2))
        b.seg(p0, p1, 0.025, M['hayL'] if k % 2 else M['hayD'], w2=0.005, d=0.01)
    # dois fardos amarrados encostados na frente
    for k, (x, rz) in enumerate(((-0.75, 12), (0.1, -8))):
        b.tf(loc=(x, -0.85, 0.24), rot=(0, 0, rz))
        b.box((0, 0, 0), (0.8, 0.45, 0.45), M['hay'] if k else M['hayD'])
        for dx in (-0.22, 0.22):
            b.box((dx, 0, 0), (0.04, 0.47, 0.47), M['rope'])
        b.reset()
    # forcado espetado no monte
    b.seg((0.55, 0.2, 2.0), (0.25, 0.0, 0.7), 0.05, M['wood'], d=0.05)
    b.tf(loc=(0.25, 0.0, 0.7), rot=(0, -13, -35))
    b.box((0, 0, 0.0), (0.26, 0.03, 0.04), M['iron'])
    for dx in (-0.11, 0.0, 0.11):
        b.seg((dx, 0, 0.0), (dx, 0, -0.32), 0.022, M['iron'], w2=0.006, d=0.02)
    b.reset()
    # palha caída no chão
    for k in range(10):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(1.0, 1.45)
        x, y = math.cos(a) * r, 0.1 + math.sin(a) * r * 0.85
        la = rnd.uniform(0, 2 * math.pi)
        b.seg((x, y, 0.01), (x + math.cos(la) * 0.22, y + math.sin(la) * 0.22, 0.015), 0.03, M['hayL'], w2=0.01, d=0.008)
    return env_single(name, coll, b)


def _cloth(b, x0, x1, top, drop, sag, m, y=0.0, wave=0.04):
    """Pano pendurado entre x0 e x1, preso na corda em top (com a curva da corda), caindo drop; dois lados."""
    n = 4; verts = []; faces = []
    for i in range(n + 1):
        t = i / n; x = x0 + (x1 - x0) * t
        zt = top - sag(x)
        dz = drop * (1.0 - 0.08 * math.sin(t * math.pi))
        yy = y + wave * math.sin(t * math.pi * 2)
        verts += [(x, yy, zt), (x, yy + wave * 0.5, zt - dz)]
    for i in range(n):
        a = i * 2; faces.append([a, a + 2, a + 3, a + 1])
    b.poly(verts, faces, m)
    b.poly([(vx, vy + 0.01, vz) for (vx, vy, vz) in verts], [f[::-1] for f in faces], m)


def varal(coll, name='Varal'):
    M = _fv_mats(); b = B()
    H, X = 2.0, 1.6
    for s in (-1, 1):   # postes com travessa no alto e escora
        b.seg((s * X, 0, 0.0), (s * X, 0, H), 0.1, M['wood'], d=0.1)
        b.seg((s * X, -0.3, H - 0.05), (s * X, 0.3, H - 0.05), 0.07, M['woodD'], d=0.07)
        b.seg((s * X, 0, H - 0.6), (s * (X - 0.45), 0, 0.0), 0.06, M['woodD'], d=0.06)
        b.box((s * X, 0, 0.03), (0.22, 0.22, 0.06), M['woodD'])
    def sag(x):
        return 0.16 * (1 - (x / X) ** 2)
    pts = [(-X + 2 * X * i / 8, 0.0, H - 0.08 - sag(-X + 2 * X * i / 8)) for i in range(9)]
    for i in range(8):
        b.seg(pts[i], pts[i + 1], 0.018, M['rope'], d=0.018)
    top = H - 0.08
    # lençol, camisa (com mangas) e pano
    _cloth(b, -1.4, -0.35, top, 1.05, sag, M['linen'], wave=0.05)
    _cloth(b, -0.15, 0.45, top, 0.55, sag, M['clothB'], wave=0.03)
    for sx in (-0.15, 0.45):   # mangas da camisa
        z = top - sag(sx) - 0.05
        b.seg((sx, 0.0, z), (sx + (0.18 if sx > 0 else -0.18), 0.02, z - 0.3), 0.12, M['clothB'], w2=0.1, d=0.012)
    _cloth(b, 0.65, 1.2, top, 0.45, sag, M['clothR'], wave=0.03)
    _cloth(b, 1.25, 1.45, top, 0.3, sag, M['clothO'], wave=0.02)
    for x in (-1.35, -0.4, -0.1, 0.4, 0.7, 1.15, 1.3, 1.42):   # prendedores
        b.box((x, 0.0, top - sag(x) + 0.01), (0.025, 0.035, 0.07), M['woodD'])
    # cesto de vime no pé do poste
    b.lathe((-1.1, -0.45, 0.0), [(0.22, 0.0), (0.3, 0.28), (0.27, 0.3), (0.19, 0.03), (0.0, 0.03)], 9, M['wicker'], caps=False)
    _cloth(b, -1.3, -0.95, 0.42, 0.1, lambda x: 0.0, M['linen'], y=-0.45, wave=0.06)   # roupa dobrada saindo do cesto
    return env_single(name, coll, b)


def build_feno_varal():
    """Monta as duas peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        out = []
        for i, fn in enumerate((feno, varal)):
            r = fn(c)
            r.location = (480 + i * 6, 212, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
