# Kezor — Direção 2.0: traços de raça na cabeça do herói (design/gdd/racas-e-profissoes.md, "Traço visual da raça").
# Requer a mesma cadeia do kezor_monsters2.py no mesmo namespace (lib → humans → monsters → ... → midpoly → monsters2).
# Cada traço é uma peça "Piece" presa ao osso Head (pivô (0, 0, 1,47)), exportada para Equip/Raca_<Raça>.fbx, como um elmo.
# O cliente só põe o traço quando o herói está sem elmo (Models.Player), então nada atravessa capacete.
# Referência da cabeça dos corpos base (kezor_sets6.py, elmo): centro (0; 0,016; 1,655), raios 0,12 × 0,136 × 0,152.
import math, random
import bpy
from mathutils import Vector

HEAD_C = (0.0, 0.016, 1.655)
HEAD_R = (0.12, 0.136, 0.152)
HEAD_PIVOT = (0, 0, 1.47)


def _head_proxy(coll, name='__HeadProxy'):
    """Cabeça de referência (não exporta): elipsoide do tamanho da cabeça dos corpos base, só para conferir o encaixe."""
    o = bpy.data.objects.get(name)
    if o:
        bpy.data.objects.remove(o, do_unlink=True)
    b = B()
    blob(b, HEAD_C, 1.0, mat('HeadProxySkin', '#c8a080'), n=16, rings=10, sq=HEAD_R)
    b.seg((0, 0.02, 1.47), (0, 0.02, 1.52), 0.1, mat('HeadProxySkin', '#c8a080'))
    o = b.obj(name, coll)
    o['kezor_proxy'] = True
    return o


def _on_head(az, el, out=0.0):
    """Ponto na superfície da cabeça: az em graus (0 = frente, 90 = +X), el em graus (0 = equador, 90 = topo)."""
    a, e = math.radians(az), math.radians(el)
    return (HEAD_C[0] + (HEAD_R[0] + out) * math.cos(e) * math.sin(a),
            HEAD_C[1] - (HEAD_R[1] + out) * math.cos(e) * math.cos(a),
            HEAD_C[2] + (HEAD_R[2] + out) * math.sin(e))


def _flat_chain(b, pts, ws, m, d=0.012, mats=None):
    """Lâmina achatada ao longo de pts (orelhas): a largura fica no plano vertical que contém o eixo, a espessura d para fora."""
    for k in range(len(pts) - 1):
        ax = Vector(pts[k + 1]) - Vector(pts[k])
        up = ax.cross(Vector((0, 0, 1)))
        if up.length < 1e-5:
            up = Vector((1, 0, 0))
        b.seg(pts[k], pts[k + 1], ws[k], mats[k] if mats else m, w2=ws[k + 1], d=d, d2=d * 0.8, up=tuple(up))


def _trait(name, coll, b, loc):
    """Raiz Equip com uma única peça Piece no pivô da cabeça."""
    wipe(name)
    r = root(name, coll, 'Equip')
    b.obj(name + '.Piece', coll, r, HEAD_PIVOT, 'Piece')
    r.location = loc
    return r


def silvano(coll, name='Raca_Silvano'):
    """Silvano: orelhas longas em forma de folha, varridas para trás e para cima, com a borda mais escura, e um diadema fino
    de ramo trançado com três folhas pequenas na testa."""
    ear = mat('SylvanEar', '#c9a585')
    earD = mat('SylvanEarDark', '#9a7a62')
    twig = mat('SylvanTwig', '#4a3a2a')
    leaf = mat('SylvanLeaf', '#5a7a4a')
    leafL = mat('SylvanLeafLight', '#7a9a5a')
    b = B()
    for xs in (-1, 1):
        # folha da orelha: sai da lateral, varre para trás e para cima; borda de trás mais escura
        raw = [(xs * 0.112, 0.03, 1.64), (xs * 0.15, 0.06, 1.675), (xs * 0.19, 0.095, 1.72), (xs * 0.22, 0.125, 1.77), (xs * 0.235, 0.145, 1.805)]
        o = raw[0]   # 85% do comprimento original: mais elegante, menos antena
        pts = [tuple(o[i] + (q[i] - o[i]) * 0.85 for i in range(3)) for q in raw]
        _flat_chain(b, pts, [0.06, 0.055, 0.042, 0.022, 0.002], ear, d=0.014, mats=[ear, ear, ear, earD])
        _flat_chain(b, [(p[0] * 1.01, p[1] + 0.012, p[2] - 0.004) for p in pts[:4]], [0.02, 0.02, 0.016, 0.004], earD, d=0.016)
    # diadema de ramo: anel na altura da testa, folhas na frente
    ring = []
    for k in range(25):
        az = -150 + k * 12.5
        ring.append(_on_head(az, 22, 0.006))
    for k in range(len(ring) - 1):
        b.seg(ring[k], ring[k + 1], 0.012, twig, d=0.01)
        if k % 3 == 1:
            b.seg(ring[k], _on_head(-150 + k * 12.5 + 6, 26, 0.012), 0.006, twig, d=0.005)
    for k, az in enumerate((-16, 0, 16)):
        p = _on_head(az, 25, 0.01)
        b.tf(loc=p, rot=(70 - abs(az) * 0.4, 0, -az * 1.2))
        loft(b, [(0, 0, 0.0, 0.0, 0.0), (0, 0, 0.012, 0.016, 0.004, 2.0), (0, 0, 0.032, 0.012, 0.003, 2.0), (0, 0, 0.05, 0.0, 0.0)],
             leafL if k == 1 else leaf, n=6)
        b.reset()
    return _trait(name, coll, b, (200, 14, 0))


def umbral(coll, name='Raca_Umbral'):
    """Umbral: dois chifres de pedra-sombra que nascem acima das têmporas e curvam para trás rente ao crânio (o esquerdo um
    pouco maior), pontas mais claras, e orelhas curtas pontudas."""
    horn = mat('UmbralHorn', '#2a2a30')
    hornL = mat('UmbralHornTip', '#6a6a72')
    ear = mat('UmbralEar', '#a89890')
    b = B()
    for xs, s in ((1, 1.0), (-1, 0.9)):
        pts = [_on_head(xs * 38, 48, -0.01), _on_head(xs * 48, 62, 0.02 * s), _on_head(xs * 70, 72, 0.045 * s),
               _on_head(xs * 110, 66, 0.06 * s), _on_head(xs * 140, 52, 0.07 * s)]
        ws = [0.04 * s, 0.034 * s, 0.026 * s, 0.017 * s, 0.006]
        for k in range(len(pts) - 1):
            b.seg(pts[k], pts[k + 1], ws[k], horn if k < 3 else hornL, w2=ws[k + 1], d=ws[k] * 0.9, d2=ws[k + 1] * 0.9)
        for k in range(3):   # anéis de crescimento
            p = tuple(pts[1][i] + (pts[2][i] - pts[1][i]) * (k / 3) for i in range(3))
            blob(b, p, 0.019 * s, hornL, n=8, rings=3, sq=(1.0, 1.0, 0.6))
        pts = [(xs * 0.112, 0.03, 1.64), (xs * 0.145, 0.055, 1.665), (xs * 0.17, 0.08, 1.69)]
        _flat_chain(b, pts, [0.05, 0.03, 0.002], ear, d=0.012)
    return _trait(name, coll, b, (200, 14.6, 0))


def cinzano(coll, name='Raca_Cinzano'):
    """Cinzano: crista de basalto no alto da cabeça (placas desencontradas da testa à nuca) com brasa entre elas, arcada de
    pedra sobre os olhos e argolas de pedra nas orelhas. Linha de brasa descendo da crista pela têmpora direita."""
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    stone = mat('CitadelStone', '#4a4a50', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    b = B()
    for k, el in enumerate((62, 74, 86, 98, 110, 122)):
        az = 0 if el <= 90 else 180
        e2 = el if el <= 90 else 180 - el
        p = _on_head(az, e2, 0.0)
        h = 0.05 + 0.02 * math.sin(k * 1.7)
        nrm = Vector(p) - Vector(HEAD_C)
        nrm.normalize()
        tip = tuple(p[i] + nrm[i] * h for i in range(3))
        b.seg(p, tip, 0.05 - k * 0.004, basalt if k % 2 else stone, w2=0.012, d=0.016, d2=0.006)
        if k < 5:
            blob(b, _on_head(az, (e2 + 6) if el < 90 else (e2 - 6), 0.004), 0.012, core, n=6, rings=3)
    # arcada de pedra sobre os olhos
    # duas cristas que seguem a curva da testa, mais grossas perto do nariz e afinando para as têmporas
    for xs in (-1, 1):
        brow = [_on_head(xs * az, 14 + az * 0.06, 0.014 - az * 0.0002) for az in (5, 17, 29, 41, 52)]
        for k in range(4):
            b.seg(brow[k], brow[k + 1], 0.028 - k * 0.004, stone, w2=0.024 - k * 0.004, d=0.022 - k * 0.003)
    # linha de brasa pela têmpora direita
    path = [_on_head(-20, 60, 0.004), _on_head(-45, 45, 0.004), _on_head(-62, 30, 0.004), _on_head(-75, 16, 0.004)]
    for k in range(3):
        b.seg(path[k], path[k + 1], 0.01, ember, d=0.006)
    # argolas de pedra nas orelhas
    for xs in (-1, 1):
        c = _on_head(xs * 94, -6, 0.008)
        for k in range(8):
            t0, t1 = 2 * math.pi * k / 8, 2 * math.pi * (k + 1) / 8
            p0 = (c[0], c[1] + math.cos(t0) * 0.018, c[2] - 0.022 + math.sin(t0) * 0.018)
            p1 = (c[0], c[1] + math.cos(t1) * 0.018, c[2] - 0.022 + math.sin(t1) * 0.018)
            b.seg(p0, p1, 0.007, stone, d=0.007)
    return _trait(name, coll, b, (200, 15.2, 0))


def rochano(coll, name='Raca_Rochano'):
    """Rochano: barba larga trançada em três cordas com contas de pedra nas pontas e bigode caído, mais dois cristais de
    quartzo fosco brotando atrás das orelhas, como quem nasceu da montanha."""
    hair = mat('RochanBeard', '#5a4232')
    hairD = mat('RochanBeardDark', '#3e2c22')
    bead = mat('RochanBead', '#7a7a80', rough=0.9)
    quartz = mat('RochanQuartz', '#c8c4bc', rough=0.4)
    b = B()
    # barba em tufos ao longo da mandíbula, de orelha a orelha: mais baixos e cheios na frente, cada tufo uma gota para baixo
    for k, az in enumerate(range(-90, 91, 15)):
        c = math.cos(math.radians(az))
        el = -18 - 30 * c
        p = _on_head(az, el, -0.012)
        r = 0.026 + 0.022 * c
        blob(b, (p[0], p[1] - 0.006 * c, p[2] - 0.022 * c), r, hairD if k % 2 else hair, n=8, rings=5, sq=(0.95, 0.85, 1.55))
    # queixo: massa central que liga os tufos às tranças
    chin = _on_head(0, -52, -0.01)
    blob(b, (0, chin[1] - 0.012, chin[2] - 0.035), 0.05, hair, n=10, rings=6, sq=(1.1, 0.8, 1.3))
    # três tranças com contas, saindo de baixo do queixo
    for k, x in enumerate((-0.035, 0.0, 0.035)):
        top = (x, chin[1] - 0.008, chin[2] - 0.085)
        L = 0.1 if k == 1 else 0.075
        pts = [(top[0], top[1] + 0.01 * t, top[2] - L * t) for t in (0.0, 0.33, 0.66, 1.0)]
        for j in range(3):
            blob(b, (pts[j][0] + (0.005 if j % 2 else -0.005), pts[j][1], pts[j][2] - 0.01), 0.017 - j * 0.002, hair if j % 2 else hairD,
                 n=8, rings=4, sq=(0.9, 0.8, 1.2))
        loft(b, [(pts[3][0], pts[3][1], pts[3][2] - 0.012, 0.014, 0.014, 2.0), (pts[3][0], pts[3][1], pts[3][2] + 0.012, 0.014, 0.014, 2.0)],
             bead, n=8)
    # bigode caído
    for xs in (-1, 1):
        for k, (a, el) in enumerate(((7, -14), (16, -19), (25, -27), (30, -37))):
            blob(b, _on_head(xs * a, el, 0.004), 0.019 - k * 0.003, hairD, n=8, rings=4, sq=(1.3, 0.7, 0.8))
    # cristais de quartzo atrás das orelhas
    for xs, n in ((1, 3), (-1, 2)):
        _crystal_cluster(b, _on_head(xs * 125, 18, -0.01), n, 0.07, quartz, seed=980 + xs, up=(xs * 0.6, 0.5, 0.6))
    return _trait(name, coll, b, (200, 15.8, 0))


def build_racas():
    """Monta os quatro traços (o humano não tem peça) e a cabeça de referência; devolve os nomes."""
    c = collection('Equip')
    names = []
    for fn in (silvano, umbral, cinzano, rochano):
        r = fn(c)
        midpoly(r, level=0, sharp_deg=50)
        px = _head_proxy(c, '__HeadProxy_' + r.name)
        px.location = r.location
        names.append(r.name)
    return names
