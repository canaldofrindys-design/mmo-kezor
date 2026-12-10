# Kezor — Direção 2.0: árvores e marcos dos pântanos (Pântano de Turfa Negra e Pântano Lúgubre; WorldBuilder.Maps.cs).
#   ArvoreMangue   — árvore do brejo (~5,5 m) em pé sobre raízes em arco, tronco torto, copa rala e barba de musgo pendurada.
#   BarcoAfundado  — barco de pesca de tábuas (~4,6 m) meio afundado na lama, quebrado na popa, com o remo e uma rede podre.
#   PalafitaRuina  — cabana de palafita desabando (~4 m): estacas tortas, assoalho com tábuas faltando, meia parede, telhado de
#                    junco afundado e uma lanterna de fungo aceso pendurada.
# Organicamente assimétricos. Origem no chão, frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_pantano.py', encoding='utf-8').read(), G)
#   G['build_pantano']()
#   G['export_v2'](PANTANO)   # Environment/
import math, random

PANTANO = ['ArvoreMangue', 'BarcoAfundado', 'PalafitaRuina']


def _pt_mats():
    return dict(
        bark=mat('SwampBark', '#3e3428', rough=0.95),
        barkD=mat('SwampBarkDark', '#2a231b', rough=0.95),
        moss=mat('SwampMoss', '#4e6a3a', rough=0.95),
        mossD=mat('SwampMossDark', '#3a5030', rough=0.95),
        leaf=mat('SwampLeaf', '#46603a', rough=0.9),
        plank=mat('SwampPlank', '#6a543c', rough=0.9),
        plankD=mat('SwampPlankDark', '#4a3a2a', rough=0.95),
        reed=mat('SwampThatch', '#6a5c3a', rough=0.95),
        reedD=mat('SwampThatchDark', '#4e4430', rough=0.95),
        mud=mat('SwampMud', '#2e2a20', rough=1.0),
        rope=mat('SwampRope', '#8a7a5a', rough=0.95),
        glow=mat('SwampFungusGlow', '#9fe07a', emit=1.3),
    )


def _strand(b, M, top, length, rnd):
    """Barba de musgo pendurada: fita estreita em três trechos que balançam."""
    p = top
    for k in range(3):
        q = (p[0] + rnd.uniform(-0.06, 0.06), p[1] + rnd.uniform(-0.06, 0.06), p[2] - length / 3)
        b.seg(p, q, 0.07 - k * 0.018, M['moss'] if k % 2 == 0 else M['mossD'], w2=0.05 - k * 0.015, d=0.02, d2=0.015)
        p = q


def arvore_mangue(coll, name='ArvoreMangue'):
    M = _pt_mats(); b = B(); rnd = random.Random(3101)
    base = (0.0, 0.0, 1.0)   # o tronco começa no alto das raízes
    # raízes em arco: saem do pé do tronco e mergulham na lama em volta
    for k in range(7):
        a = k * 2 * math.pi / 7 + rnd.uniform(-0.25, 0.25)
        r = rnd.uniform(1.1, 1.7)
        mid = (math.cos(a) * r * 0.5, math.sin(a) * r * 0.5, base[2] + rnd.uniform(0.0, 0.25))
        end = (math.cos(a) * r, math.sin(a) * r, -0.1)
        b.seg((0, 0, base[2] + 0.1), mid, 0.24, M['bark'], w2=0.18, d=0.22, d2=0.17)
        b.seg(mid, end, 0.18, M['barkD'], w2=0.1, d=0.17, d2=0.09)
        b.ico(mid, (0.13, 0.13, 0.13), M['bark'], jit=0.05, seed=k)
    # tronco torto em quatro trechos
    pts = [base, (0.15, -0.05, 2.2), (-0.05, 0.12, 3.3), (0.2, 0.05, 4.3)]
    for i in range(len(pts) - 1):
        b.seg(pts[i], pts[i + 1], 0.36 - i * 0.07, M['bark'] if i % 2 == 0 else M['barkD'], w2=0.36 - (i + 1) * 0.07, d=0.34 - i * 0.07, d2=0.34 - (i + 1) * 0.07)
        if i > 0:
            b.ico(pts[i], (0.2, 0.2, 0.2), M['bark'], jit=0.06, seed=10 + i)
    # galhos abertos com tufos de folha rala e a barba de musgo
    for k in range(5):
        a = k * 2 * math.pi / 5 + rnd.uniform(-0.3, 0.3)
        o = pts[2] if k < 3 else pts[3]
        L = rnd.uniform(1.1, 1.7)
        e = (o[0] + math.cos(a) * L, o[1] + math.sin(a) * L, o[2] + rnd.uniform(0.3, 0.8))
        b.seg(o, e, 0.12, M['barkD'], w2=0.05, d=0.11, d2=0.05)
        b.ico((e[0], e[1], e[2] + 0.15), (rnd.uniform(0.6, 0.85), rnd.uniform(0.5, 0.7), 0.32), M['leaf'] if k % 2 else M['mossD'], jit=0.3, seed=20 + k, m2=M['moss'])
        for j in range(2):
            u = 0.45 + j * 0.35
            top = (o[0] + (e[0] - o[0]) * u, o[1] + (e[1] - o[1]) * u, o[2] + (e[2] - o[2]) * u - 0.05)
            _strand(b, M, top, rnd.uniform(0.8, 1.5), rnd)
    b.ico((pts[3][0], pts[3][1], pts[3][2] + 0.35), (0.9, 0.8, 0.45), M['leaf'], jit=0.3, seed=30, m2=M['mossD'])
    # musgo no tronco e lama no pé
    b.ico((0.12, -0.2, 1.6), (0.3, 0.12, 0.45), M['moss'], jit=0.25, seed=31)
    b.ico((0.0, 0.0, -0.05), (1.6, 1.4, 0.12), M['mud'], jit=0.2, seed=32)
    return env_single(name, coll, b)


def barco_afundado(coll, name='BarcoAfundado'):
    M = _pt_mats(); b = B(); rnd = random.Random(3202)
    # casco de tábuas: costelas em U ao longo de Y, tábuas de bordo em cima; inclinado e afundado na proa (-Y)
    b.tf(rot=(-9, 7, 0), loc=(0, 0, -0.15))
    L = 4.6
    ribs = 7
    for i in range(ribs):
        y = -L / 2 + 0.3 + i * (L - 0.6) / (ribs - 1)
        w = 0.85 * math.sin(math.pi * (0.12 + 0.76 * i / (ribs - 1)))
        if i == ribs - 1:
            continue   # popa quebrada: falta a última costela
        for s in (-1, 1):
            b.seg((s * w * 0.35, y, 0.05), (s * w, y, 0.55), 0.08, M['plankD'], d=0.08)
        b.seg((-w * 0.35, y, 0.05), (w * 0.35, y, 0.05), 0.08, M['plankD'], d=0.08)
    # tábuas do costado: faixas ao longo do casco, uma de cada lado faltando
    for s in (-1, 1):
        for row, (zf, wf) in enumerate(((0.15, 0.5), (0.35, 0.78), (0.55, 1.0))):
            if (s, row) == (1, 1):
                continue
            prev = None
            for i in range(9):
                t = i / 8
                y = -L / 2 + t * L * (0.86 if s > 0 else 1.0)
                w = 0.85 * math.sin(math.pi * (0.06 + 0.88 * t)) * wf
                p = (s * (w + 0.03), y, zf + 0.06 * math.sin(math.pi * t))
                if prev is not None:
                    b.seg(prev, p, 0.2, M['plank'] if (i + row) % 3 else M['plankD'], d=0.04, up=(s, 0, 0))
                prev = p
    b.seg((0, -L / 2 - 0.1, 0.0), (0, -L / 2 + 0.2, 0.75), 0.1, M['plankD'], d=0.1)   # roda de proa
    b.box((0.0, -0.4, 0.42), (1.3, 0.25, 0.06), M['plank'])                          # banco
    b.reset()
    # remo caído, rede podre sobre a borda e a lama engolindo a proa
    b.seg((0.9, 1.5, 0.12), (2.1, 0.4, 0.06), 0.06, M['plank'], d=0.06)
    b.box((2.15, 0.33, 0.05), (0.18, 0.35, 0.04), M['plank'])
    for k in range(5):
        b.seg((-0.85, 0.3 + k * 0.25, 0.55), (-1.2, 0.2 + k * 0.28, 0.02), 0.03, M['rope'], d=0.02)
    b.seg((-0.85, 0.3, 0.55), (-0.85, 1.3, 0.5), 0.03, M['rope'], d=0.02)
    b.ico((0.0, -2.2, 0.0), (1.3, 1.0, 0.3), M['mud'], jit=0.25, seed=40, m2=M['mossD'])
    b.ico((0.6, 1.9, 0.0), (0.7, 0.6, 0.15), M['mud'], jit=0.25, seed=41)
    for k in range(3):   # musgo no costado
        b.ico((rnd.choice((-0.8, 0.8)), rnd.uniform(-1.5, 1.2), 0.25), (0.15, 0.4, 0.12), M['moss'], jit=0.25, seed=50 + k)
    return env_single(name, coll, b)


def palafita_ruina(coll, name='PalafitaRuina'):
    M = _pt_mats(); b = B(); rnd = random.Random(3303)
    W, D, H = 3.0, 2.6, 1.1   # assoalho a 1,1 m da lama
    # estacas tortas (uma quebrada, que faz o assoalho ceder no canto)
    posts = [(-W / 2, -D / 2), (W / 2, -D / 2), (-W / 2, D / 2), (W / 2, D / 2), (0, -D / 2), (0, D / 2)]
    for i, (x, y) in enumerate(posts):
        top = H if i != 3 else H * 0.55
        b.seg((x + rnd.uniform(-0.1, 0.1), y + rnd.uniform(-0.1, 0.1), -0.3), (x, y, top + (0.0 if i != 3 else 0)), 0.16, M['barkD'], w2=0.13, d=0.15, d2=0.12)
    # assoalho: tábuas ao longo de X, cedendo para o canto (+X, +Y), com buracos
    for k in range(9):
        y = -D / 2 + 0.15 + k * (D - 0.3) / 8
        if k in (3, 6):
            continue
        sag = max(0.0, (y / (D / 2))) * 0.45
        b.seg((-W / 2 - 0.1, y, H + 0.05), (W / 2 + 0.1, y, H + 0.05 - sag), 0.28, M['plank'] if k % 2 else M['plankD'], d=0.05, up=(0, 0, 1))
    # meia parede de tábuas no fundo e no lado esquerdo
    for k in range(6):
        x = -W / 2 + 0.2 + k * (W - 0.4) / 5
        h = rnd.uniform(0.7, 1.5) if k < 4 else rnd.uniform(0.3, 0.6)
        b.seg((x, D / 2 - 0.05, H + 0.05), (x + rnd.uniform(-0.04, 0.04), D / 2 - 0.05, H + 0.05 + h), 0.42, M['plankD'] if k % 2 else M['plank'], d=0.05, up=(0, 1, 0))
    for k in range(4):
        y = -D / 2 + 0.3 + k * (D - 0.6) / 3
        h = rnd.uniform(0.9, 1.6)
        b.seg((-W / 2 + 0.05, y, H + 0.05), (-W / 2 + 0.05, y, H + 0.05 + h), 0.55, M['plank'], d=0.05, up=(1, 0, 0))
    # esteio do telhado e o telhado de junco afundado de um lado
    b.seg((-W / 2, D / 2, H), (-W / 2 + 0.1, D / 2 - 0.1, H + 2.3), 0.12, M['barkD'], d=0.12)
    b.seg((-W / 2, -D / 2, H), (-W / 2 + 0.05, -D / 2 + 0.05, H + 2.1), 0.12, M['barkD'], d=0.12)
    # telhado de duas águas: a da esquerda inteira, a da direita afundando e rasgada
    b.tf(loc=(-0.95, 0.0, H + 2.05), rot=(0, -32, 0))
    b.box((0.0, 0.0, 0.0), (1.6, D + 0.5, 0.16), M['reed'])
    b.box((0.1, 0.2, 0.1), (1.2, D * 0.6, 0.08), M['reedD'])
    b.tf(loc=(0.35, 0.1, H + 1.95), rot=(rnd.uniform(-5, 5), 44, rnd.uniform(-4, 4)))
    b.box((0.0, -0.35, 0.0), (1.5, D * 0.7, 0.16), M['reed'])
    b.box((0.05, -0.2, 0.1), (1.0, D * 0.45, 0.08), M['reedD'])
    b.reset()
    b.seg((-0.3, -D / 2 - 0.25, H + 2.5), (-0.3, D / 2 + 0.25, H + 2.45), 0.1, M['barkD'], d=0.1)   # cumeeira
    for k in range(6):   # palha caindo da beirada
        y = -D / 2 + rnd.uniform(0, D)
        b.seg((0.85, y, H + 1.55), (0.95, y + rnd.uniform(-0.1, 0.1), H + 1.15), 0.05, M['reed'], d=0.03)
    # escada caída na lama e a lanterna de fungo pendurada na estaca da frente
    b.seg((1.9, -1.6, 0.05), (1.4, -0.9, 0.9), 0.08, M['plankD'], d=0.06)
    b.seg((2.2, -1.4, 0.05), (1.7, -0.7, 0.9), 0.08, M['plankD'], d=0.06)
    for k in range(3):
        t = 0.25 + k * 0.25
        b.seg((1.9 - 0.5 * t, -1.6 + 0.7 * t, 0.05 + 0.85 * t), (2.2 - 0.5 * t, -1.4 + 0.7 * t, 0.05 + 0.85 * t), 0.05, M['plank'], d=0.04)
    b.seg((W / 2, -D / 2, H + 0.6), (W / 2 + 0.35, -D / 2 - 0.05, H + 0.75), 0.05, M['barkD'], d=0.05)
    b.seg((W / 2 + 0.35, -D / 2 - 0.05, H + 0.75), (W / 2 + 0.35, -D / 2 - 0.05, H + 0.5), 0.015, M['rope'], d=0.015)
    b.ico((W / 2 + 0.35, -D / 2 - 0.05, H + 0.38), (0.13, 0.13, 0.16), M['glow'], jit=0.1, seed=60)
    b.ico((0.0, 0.0, -0.1), (2.3, 2.0, 0.15), M['mud'], jit=0.2, seed=61, m2=M['mossD'])
    return env_single(name, coll, b)


def build_pantano():
    """Monta as três peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (arvore_mangue, barco_afundado, palafita_ruina)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 10, 98, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
