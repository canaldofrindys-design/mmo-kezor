# Kezor — Direção 2.0: marcos e miudezas das Dunas de Sal Rubro (WorldBuilder.Dunes.cs). O mapa só tinha poços, colunas de sal
# e o templo; o resto era pedra e tronco de pântano tingidos de areia.
#   CostelasGigante — ossada de uma fera colossal deitada de bruços, meio enterrada: espinha de ~9 m em arco, costelas que
#                     descem dos dois lados até a areia (algumas partidas) e dunas acumuladas no pé. Dá para passar por baixo.
#   CranioGigante   — crânio da mesma fera (~3,6 m), afundado de lado, com o focinho de dentes à mostra, órbitas fundas e um
#                     chifre curvo inteiro e outro quebrado.
#   MarcoArenito    — marco de arenito comido pelo vento (~3,3 m): cintura fina, chapéu largo, inclinado, crosta de sal no pé e
#                     uma runa de sal que ainda brilha fraco.
#   ArbustoSeco     — arbusto morto de galhos retorcidos e espinhos (~1,3 m).
#   OssosEspalhados — costelas soltas, vértebras e um chifre pequeno na areia (~2,4 m de lado).
# Organicamente assimétricos (sem metal trabalhado). Origem no chão, frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_dunas.py', encoding='utf-8').read(), G)
#   G['build_dunas']()
#   G['export_v2'](DUNAS)   # Environment/
import math, random

DUNAS = ['CostelasGigante', 'CranioGigante', 'MarcoArenito', 'ArbustoSeco', 'OssosEspalhados']


def _dn_mats():
    return dict(
        bone=mat('DuneBone', '#d6c4a2', rough=0.85),
        boneL=mat('DuneBoneLight', '#ece0c6', rough=0.8),
        boneD=mat('DuneBoneDark', '#a08c6c', rough=0.9),
        hole=mat('DuneBoneHole', '#2a1a14', rough=1.0),
        sand=mat('DuneSand', '#c8805e', rough=1.0),
        sandD=mat('DuneSandDark', '#b0664a', rough=1.0),
        salt=mat('DuneSalt', '#f0dcd4', rough=0.6),
        sstone=mat('DuneSandstone', '#a87458', rough=0.95),
        sstoneD=mat('DuneSandstoneDark', '#8a5a44', rough=0.95),
        sstoneL=mat('DuneSandstoneLight', '#c49072', rough=0.9),
        wood=mat('DuneDeadWood', '#6a4a36', rough=0.95),
        woodL=mat('DuneDryWood', '#8e6c4e', rough=0.9),
        glow=mat('DuneSaltGlow', '#f0a090', emit=1.0),
    )


def _curve(b, pts, w0, w1, m, m2=None, joints=False):
    """Osso/galho contínuo pelos pontos, afinando de w0 a w1 (m2 alterna em segmentos ímpares, para o desgaste). joints fecha
    as emendas das peças grossas com um nó em cada dobra."""
    n = len(pts) - 1
    for i in range(n):
        wa = w0 + (w1 - w0) * i / n; wb = w0 + (w1 - w0) * (i + 1) / n
        b.seg(pts[i], pts[i + 1], wa, m2 if (m2 is not None and i % 2) else m, w2=wb, d=wa, d2=wb)
        if joints and i > 0:
            b.ico(pts[i], (wa * 0.58, wa * 0.58, wa * 0.58), m, jit=0.05, seed=i)


def _drift(b, M, c, sx, sy, seed, h=0.35):
    """Duna acumulada: monte achatado de areia com uma lasca de sal por cima."""
    b.ico(c, (sx, sy, h), M['sand'], jit=0.25, seed=seed, m2=M['sandD'], share=0.4)
    if seed % 3 == 0:
        b.ico((c[0] + sx * 0.2, c[1] - sy * 0.1, c[2] + h * 0.6), (sx * 0.4, sy * 0.35, h * 0.25), M['salt'], jit=0.2, seed=seed + 1)


def _vertebra(b, M, c, r, spur, rnd, seed):
    b.ico(c, (r * 1.1, r * 0.9, r * 0.8), M['bone'], jit=0.25, seed=seed, m2=M['boneD'], share=0.3)
    if spur > 0:   # espinho dorsal
        b.tf(loc=(c[0], c[1], c[2] + r * 0.5), rot=(rnd.uniform(-10, 10), rnd.uniform(-25, -5), 0))
        b.cone((0, 0, 0), r * 0.45, spur, 5, M['boneL'])
        b.reset()


def costelas_gigante(coll, name='CostelasGigante'):
    M = _dn_mats(); b = B(); rnd = random.Random(808)
    # espinha: arco de -4,6 a +4,6 em X, alto no peito (x ~ -1) e afundando na areia nas pontas (cauda em +X)
    spine = []
    for i in range(15):
        t = i / 14
        x = -4.6 + t * 9.2
        z = 3.9 * math.sin(math.pi * min(1.0, t * 1.15)) - 0.4 + rnd.uniform(-0.06, 0.06)
        y = 0.25 * math.sin(t * 5.0)
        spine.append((x, y, z))
    for i, c in enumerate(spine):
        if c[2] < -0.1:
            continue
        _vertebra(b, M, c, 0.36 - abs(i - 5) * 0.012, (0.75 - abs(i - 4) * 0.06) if 1 <= i <= 10 else 0, rnd, 10 + i)
    # costelas: pares saindo da espinha, abrindo para fora e descendo até a areia; as de trás menores; três partidas
    broken = {(2, 1), (5, -1), (7, 1)}
    for k in range(8):
        si = 2 + k
        sx, sy, sz = spine[si]
        if sz < 0.8:
            break
        span = 2.7 - k * 0.12
        for s in (-1, 1):
            pts = []
            nseg = 7
            for j in range(nseg + 1):
                u = j / nseg
                ang = u * math.pi * 0.62
                y = sy + s * span * math.sin(ang) * (1.0 + 0.08 * math.sin(u * 3 + k))
                z = sz - (sz + 0.35) * (1 - math.cos(ang)) / (1 - math.cos(math.pi * 0.62))
                x = sx + 0.35 * u + rnd.uniform(-0.04, 0.04)
                pts.append((x, y, z))
            if (k, s) in broken:
                cut = 3 + rnd.randint(0, 2)
                pts = pts[:cut + 1]
                tip = pts[-1]
                b.tf(loc=tip, rot=(rnd.uniform(-30, 30), rnd.uniform(-30, 30), rnd.uniform(0, 360)))
                b.cone((0, 0, 0), 0.13, 0.25, 4, M['boneD'])   # lasca da quebra
                b.reset()
                # o pedaço caído ao pé
                fx, fy = sx + 0.4, sy + s * (span + 0.3)
                _curve(b, [(fx, fy, 0.08), (fx + 0.5, fy + s * 0.25, 0.12), (fx + 1.1, fy + s * 0.2, 0.05)], 0.16, 0.1, M['boneD'], M['bone'])
            _curve(b, pts, 0.24 - k * 0.008, 0.12, M['bone'], M['boneL'])
            if (k, s) not in broken:
                _drift(b, M, (pts[-1][0], pts[-1][1] + s * 0.15, 0.0), 0.75, 0.6, 30 + k * 2 + (s > 0), h=0.4)
    # ombro e bacia afundados: blocos de osso largos nas pontas da espinha
    b.ico((-4.0, 0.0, 0.5), (1.0, 1.4, 0.7), M['boneD'], jit=0.3, seed=71, m2=M['bone'], share=0.35)
    b.ico((3.6, 0.1, 0.25), (0.9, 1.2, 0.5), M['boneD'], jit=0.3, seed=72, m2=M['bone'], share=0.35)
    # areia cobrindo as duas pontas e um rasgo de sal no meio
    _drift(b, M, (-4.6, 0.0, 0.0), 2.0, 2.2, 81, h=0.7)
    _drift(b, M, (4.4, 0.0, 0.0), 1.8, 1.9, 84, h=0.6)
    _drift(b, M, (0.3, 0.3, 0.0), 1.4, 1.0, 87, h=0.25)
    return env_single(name, coll, b)


def _horn(b, M, base, s, length, broken, rnd):
    pts = []
    n = 10
    for j in range(n + 1):
        u = j / n
        pts.append((base[0] + s * (0.35 * u + 0.5 * u * u), base[1] + 0.9 * u * length, base[2] + length * (0.75 * u - 0.35 * u * u * u)))
    if broken:
        pts = pts[:6]
    _curve(b, pts, 0.36, 0.06 if not broken else 0.2, M['boneL'], M['boneL'], joints=True)
    if broken:
        b.tf(loc=pts[-1], rot=(rnd.uniform(-20, 20), 40, 0))
        b.cone((0, 0, 0), 0.17, 0.2, 5, M['boneD'])
        b.reset()


def cranio_gigante(coll, name='CranioGigante'):
    M = _dn_mats(); b = B(); rnd = random.Random(909)
    # afundado na areia até a maxila; o lado +X fica mais coberto
    b.reset()
    b.ico((0.0, 0.3, 0.9), (1.25, 1.35, 1.0), M['bone'], jit=0.2, seed=1, m2=M['boneD'], share=0.25)    # caixa craniana
    b.ico((0.0, 0.9, 1.25), (0.95, 0.7, 0.55), M['boneL'], jit=0.2, seed=2)                              # testa/crista
    b.ico((0.0, -0.75, 0.75), (0.75, 1.05, 0.55), M['bone'], jit=0.22, seed=3, m2=M['boneD'])            # focinho
    b.ico((0.0, -1.65, 0.62), (0.52, 0.55, 0.38), M['boneD'], jit=0.22, seed=4, m2=M['bone'])           # ponta do focinho
    for s in (-1, 1):
        b.ico((s * 0.62, -0.25, 1.15), (0.34, 0.3, 0.3), M['hole'], jit=0.15, seed=5 + (s > 0))          # órbitas
        b.ico((s * 0.78, -0.3, 1.32), (0.32, 0.36, 0.14), M['boneL'], jit=0.15, seed=7 + (s > 0))        # arco da órbita
        b.ico((s * 0.2, -1.95, 0.72), (0.1, 0.08, 0.12), M['hole'], jit=0.1, seed=9 + (s > 0))           # narinas
    # dentes: fileira irregular na maxila (alguns caídos)
    for i in range(9):
        if i in (3, 6):
            continue
        u = i / 8
        x = math.sin((u - 0.5) * 2.4) * 0.62
        y = -1.95 + abs(u - 0.5) * 1.6
        b.tf(loc=(x, y, 0.42), rot=(180 + rnd.uniform(-10, 10), rnd.uniform(-8, 8), 0))
        b.cone((0, 0, 0), 0.07 + (0.04 if i in (1, 7) else 0), 0.22 + (0.18 if i in (1, 7) else 0), 4, M['boneL'])
        b.reset()
    b.reset()
    _horn(b, M, (-0.8, 0.6, 1.5), -1, 2.3, False, rnd)
    _horn(b, M, (0.8, 0.6, 1.5), 1, 2.1, True, rnd)
    b.reset()
    # mandíbula caída ao lado, meio coberta
    _curve(b, [(1.6, -1.6, 0.1), (1.9, -0.6, 0.18), (1.7, 0.3, 0.12)], 0.22, 0.16, M['boneD'], M['bone'])
    # areia escorrendo pelo lado afundado e na frente
    _drift(b, M, (1.2, 0.4, 0.0), 1.5, 1.8, 21, h=0.7)
    _drift(b, M, (-0.9, -0.9, 0.0), 1.1, 0.9, 24, h=0.35)
    _drift(b, M, (0.2, 1.5, 0.0), 1.3, 0.9, 27, h=0.45)
    return env_single(name, coll, b)


def marco_arenito(coll, name='MarcoArenito'):
    M = _dn_mats(); b = B(); rnd = random.Random(1001)
    b.tf(rot=(6, -5, 20))   # inclinado pelo vento
    # base larga, cintura comida, corpo e chapéu largo (camadas desencontradas)
    layers = ((0.25, 0.85, 0.35, 'sstoneD'), (0.75, 0.62, 0.32, 'sstone'), (1.25, 0.42, 0.3, 'sstoneD'),
              (1.7, 0.36, 0.28, 'sstone'), (2.15, 0.5, 0.3, 'sstoneL'), (2.6, 0.72, 0.28, 'sstone'), (2.98, 0.95, 0.22, 'sstoneL'))
    for i, (z, r, h, m) in enumerate(layers):
        b.ico((rnd.uniform(-0.06, 0.06), rnd.uniform(-0.06, 0.06), z), (r * rnd.uniform(0.9, 1.1), r * rnd.uniform(0.85, 1.0), h),
              M[m], jit=0.22, seed=i + 1, m2=M['sstoneD'], share=0.25)
    # estrias do vento: faixas escuras na cintura
    for k in range(3):
        a = k * 2.1 + 0.3
        b.seg((math.cos(a) * 0.4, math.sin(a) * 0.4, 1.05), (math.cos(a + 0.5) * 0.36, math.sin(a + 0.5) * 0.36, 1.45), 0.05, M['sstoneD'], d=0.04)
    # runa de sal na face da frente, ainda acesa
    for (p0, p1) in (((0.0, 1.95), (0.0, 1.45)), ((0.0, 1.85), (0.16, 1.68)), ((0.0, 1.85), (-0.16, 1.68)), ((-0.1, 1.52), (0.1, 1.52))):
        b.seg((p0[0], -0.41, p0[1]), (p1[0], -0.41, p1[1]), 0.045, M['glow'], d=0.03, up=(0, 1, 0))
    b.reset()
    # crosta de sal e pedras caídas do chapéu
    b.ico((0.25, 0.1, -0.04), (0.9, 0.75, 0.12), M['salt'], jit=0.25, seed=40)
    for k in range(3):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(1.0, 1.5)
        b.ico((math.cos(a) * r, math.sin(a) * r, 0.12), (0.3, 0.25, 0.2), M['sstoneL'], jit=0.3, seed=50 + k, m2=M['sstone'])
    _drift(b, M, (0.6, 0.5, 0.0), 1.1, 0.8, 63, h=0.3)
    return env_single(name, coll, b)


def arbusto_seco(coll, name='ArbustoSeco'):
    # galhos facetados (sem o arredondado do kezor_midpoly): é peça espalhada às dezenas, então fica leve
    global ROUND
    old, ROUND = ROUND, False
    try:
        return _arbusto(coll, name)
    finally:
        ROUND = old


def _arbusto(coll, name):
    M = _dn_mats(); b = B(); rnd = random.Random(1111)

    def branch(p, ang, tilt, length, w, depth):
        a = math.radians(ang); t = math.radians(tilt)
        q = (p[0] + math.cos(a) * math.sin(t) * length, p[1] + math.sin(a) * math.sin(t) * length, p[2] + math.cos(t) * length)
        mid = ((p[0] + q[0]) / 2 + rnd.uniform(-0.05, 0.05), (p[1] + q[1]) / 2 + rnd.uniform(-0.05, 0.05), (p[2] + q[2]) / 2)
        _curve(b, [p, mid, q], w, w * 0.6, M['wood'] if depth < 2 else M['woodL'])
        if depth >= 2:
            for k in range(2):   # espinhos
                b.tf(loc=mid, rot=(rnd.uniform(40, 80), 0, rnd.uniform(0, 360)))
                b.cone((0, 0, 0), 0.012, 0.07, 3, M['woodL'])
                b.reset()
            return
        for k in range(2 + (depth == 0)):
            branch(q, ang + rnd.uniform(-70, 70), tilt + rnd.uniform(10, 30), length * rnd.uniform(0.55, 0.75), w * 0.6, depth + 1)

    for k in range(4):
        branch((rnd.uniform(-0.05, 0.05), rnd.uniform(-0.05, 0.05), 0.0), k * 90 + rnd.uniform(-30, 30), rnd.uniform(15, 35), rnd.uniform(0.45, 0.6), 0.05, 0)
    b.ico((0, 0, 0.0), (0.35, 0.3, 0.1), M['sandD'], jit=0.3, seed=3)
    return env_single(name, coll, b)


def ossos_espalhados(coll, name='OssosEspalhados'):
    M = _dn_mats(); b = B(); rnd = random.Random(1212)
    # três costelas soltas meio enterradas, apontando para cima
    for k in range(3):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.3, 0.9)
        x0, y0 = math.cos(a) * r, math.sin(a) * r
        d = rnd.uniform(0, 2 * math.pi)
        L = rnd.uniform(0.9, 1.3)
        pts = [(x0 + math.cos(d) * L * u, y0 + math.sin(d) * L * u, 0.02 + 0.55 * math.sin(u * math.pi * 0.8) * (k % 2 + 0.6)) for u in (0, 0.3, 0.6, 0.9)]
        _curve(b, pts, 0.09, 0.05, M['bone'], M['boneL'])
    # vértebras rolando
    for k in range(4):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.4, 1.1)
        b.ico((math.cos(a) * r, math.sin(a) * r, 0.1), (0.16, 0.13, 0.12), M['bone'], jit=0.25, seed=20 + k, m2=M['boneD'])
    # chifre pequeno
    _curve(b, [(-0.9, 0.5, 0.05), (-0.6, 0.75, 0.18), (-0.25, 0.8, 0.38), (0.0, 0.7, 0.5)], 0.11, 0.025, M['boneL'], M['bone'])
    _drift(b, M, (0.2, -0.3, 0.0), 0.8, 0.6, 33, h=0.18)
    return env_single(name, coll, b)


def build_dunas():
    """Monta as cinco peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (costelas_gigante, cranio_gigante, marco_arenito, arbusto_seco, ossos_espalhados)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 12, 70, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
