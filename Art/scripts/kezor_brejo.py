# Kezor — Direção 2.0: miudezas das poças do Pântano de Turfa e do Pântano Lúgubre (WorldBuilder.Maps.cs, BuildSwamp). As poças
# eram só o espelho escuro com um anel de brilho.
#   NenufaresBrejo — ilha de nenúfares (~1,6 m) para boiar na água: folhas redondas com o corte em V, duas dobradas, botões e
#                    duas flores de pétala clara.
#   RaizesBrejo    — raízes saindo da água (~1,8 m): joelhos de raiz nodosos de alturas diferentes, dois arcos baixos e musgo.
# Origem na linha d'água (z = 0), frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_brejo.py', encoding='utf-8').read(), G)
#   G['build_brejo']()
#   G['export_v2'](BREJO)   # Environment/
import math, random

BREJO = ['NenufaresBrejo', 'RaizesBrejo']


def _bj_mats():
    return dict(
        pad=mat('LilyPad', '#4a5a36', rough=0.6),
        padD=mat('LilyPadDark', '#33402a', rough=0.6),
        padL=mat('LilyPadLight', '#6b7550', rough=0.6),
        petal=mat('LilyPetal', '#c8beb0', rough=0.6),
        petalP=mat('LilyPetalPink', '#a88a8e', rough=0.6),
        heart=mat('LilyHeart', '#c8a24a', rough=0.6),
        stem=mat('LilyStem', '#3e4a2e', rough=0.8),
        root=mat('MangroveRoot', '#3a3028', rough=0.95),
        rootD=mat('MangroveRootDark', '#241e1a', rough=1.0),
        moss=mat('SwampMoss', '#4f5a3e', rough=1.0),
    )


def _pad(b, c, r, rot, m, fold=0.0, n=12):
    """Folha redonda com o corte em V (fatia de ~30° faltando); fold > 0 levanta a borda do lado oposto ao corte."""
    cx, cy, cz = c
    verts = [(cx, cy, cz + 0.01)]
    span = 2 * math.pi - math.radians(32)
    for i in range(n + 1):
        a = rot + math.radians(16) + span * i / n
        lift = fold * max(0.0, -math.cos(a - rot)) * r
        verts.append((cx + math.cos(a) * r, cy + math.sin(a) * r, cz + lift))
    faces = [[0, i + 1, i + 2] for i in range(n)]
    b.poly(verts, faces, m)
    b.poly([(x, y, z - 0.008) for (x, y, z) in verts], [f[::-1] for f in faces], m)


def _lily(b, c, r, M, pm):
    cx, cy, cz = c
    for ring, (rr, h, k, tilt) in enumerate(((r, 0.03, 8, 0.35), (r * 0.7, 0.07, 6, 0.75))):
        for i in range(k):
            a = i * 2 * math.pi / k + ring * 0.4
            p0 = (cx + math.cos(a) * rr * 0.15, cy + math.sin(a) * rr * 0.15, cz + 0.02)
            p1 = (cx + math.cos(a) * rr, cy + math.sin(a) * rr, cz + h + tilt * rr * 0.6)
            b.seg(p0, p1, rr * 0.42, pm, w2=rr * 0.12, d=0.01, up=(0, 0, 1))
    b.ico((cx, cy, cz + 0.07), (r * 0.22, r * 0.22, r * 0.14), M['heart'], seed=2)


def nenufares_brejo(coll, name='NenufaresBrejo'):
    M = _bj_mats(); b = B(); rnd = random.Random(9101)
    cols = (M['pad'], M['padD'], M['padL'])
    pads = [(0.0, 0.0, 0.34), (0.5, 0.15, 0.26), (-0.42, 0.28, 0.3), (0.1, -0.5, 0.28), (-0.35, -0.4, 0.22), (0.6, -0.35, 0.2),
            (0.25, 0.55, 0.22), (-0.7, -0.05, 0.18), (0.82, 0.1, 0.14)]
    for k, (x, y, r) in enumerate(pads):
        _pad(b, (x, y, 0.0 + k * 0.002), r, rnd.uniform(0, 2 * math.pi), cols[k % 3], fold=0.35 if k in (3, 7) else 0.0)
    _lily(b, (0.12, 0.08, 0.02), 0.13, M, M['petal'])
    _lily(b, (-0.38, -0.36, 0.02), 0.1, M, M['petalP'])
    for (x, y) in ((0.48, 0.22), (-0.6, 0.3)):   # botões fechados
        b.seg((x, y, 0.0), (x + 0.02, y, 0.12), 0.015, M['stem'], d=0.015)
        b.lathe((x + 0.02, y, 0.1), [(0.0, 0.0), (0.035, 0.03), (0.0, 0.1)], 5, M['petalP'])
    return env_single(name, coll, b)


def raizes_brejo(coll, name='RaizesBrejo'):
    M = _bj_mats(); b = B(); rnd = random.Random(9202)

    def arch(x0, y0, x1, y1, h, w, m):
        n = 7; prev = None
        for i in range(n + 1):
            t = i / n
            x = x0 + (x1 - x0) * t + math.sin(t * 7 + x0) * 0.05
            y = y0 + (y1 - y0) * t + math.cos(t * 5 + y0) * 0.05
            z = -0.25 + (h + 0.25) * math.sin(t * math.pi)
            p = (x, y, z)
            if prev is not None:
                b.seg(prev, p, w * (1.0 - 0.25 * abs(t - 0.5)), m, d=w * 0.85)
                b.ico(p, (w * 0.55, w * 0.55, w * 0.5), m, seed=i)
            prev = p

    # dois arcos baixos de raiz rasgando a água
    arch(-0.95, 0.15, 0.25, -0.15, 0.32, 0.09, M['root'])
    arch(-0.2, 0.55, 0.85, 0.2, 0.24, 0.075, M['rootD'])
    # joelhos de raiz: cones nodosos de alturas diferentes saindo da água
    knees = [(0.0, 0.0, 0.62, 0.17), (0.35, -0.3, 0.42, 0.13), (-0.4, -0.35, 0.34, 0.12), (0.55, 0.3, 0.3, 0.11),
             (-0.6, 0.45, 0.26, 0.1), (0.15, 0.55, 0.2, 0.09), (-0.15, -0.65, 0.18, 0.08)]
    for k, (x, y, h, r) in enumerate(knees):
        b.lathe((x, y, -0.25), [(r * 1.25, 0.0), (r, 0.25), (r * 0.8, 0.25 + h * 0.6), (r * 0.45, 0.25 + h * 0.92), (0.0, 0.25 + h)], 7,
                [M['root'], M['root'], M['rootD'], M['rootD']], rot0=k * 0.4)
        b.ico((x + r * 0.5, y, 0.25 * h), (r * 0.45, r * 0.4, r * 0.4), M['root'], jit=0.2, seed=40 + k)   # nó
    # musgo nos joelhos maiores e escorrendo de um arco
    for (x, y, z) in ((0.0, 0.0, 0.5), (0.35, -0.3, 0.32), (-0.35, 0.0, 0.3)):
        b.ico((x, y, z), (0.12, 0.1, 0.06), M['moss'], jit=0.3, seed=int(x * 10 + 20))
    b.seg((-0.35, 0.0, 0.3), (-0.33, 0.02, 0.05), 0.05, M['moss'], w2=0.01, d=0.03)
    return env_single(name, coll, b)


def build_brejo():
    """Monta as duas peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (nenufares_brejo, raizes_brejo)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 6, 176, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
