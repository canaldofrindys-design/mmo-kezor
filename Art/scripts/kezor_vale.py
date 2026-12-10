# Kezor — Direção 2.0: marcos de estrada e de mata do Vale de Brasalume (WorldBuilder.cs, BuildValeLandmarks). Para o Vale ler
# como mundo aberto e não só como arredores da vila: quem anda pelas estradas encontra marcos, placas e altares, e na mata, restos
# de acampamento.
#   MarcoEstrada         — marco de pedra de beira de estrada (~1,5 m), topo arredondado, seta entalhada com brasa, musgo e
#                          capim no pé.
#   PlacaEncruzilhada    — poste de madeira (~2,6 m) com três tábuas em seta apontando para lados diferentes (sem letras: só
#                          símbolos queimados), lanterna apagada e pedras de apoio.
#   SantuarioBeira       — altarzinho de beira de estrada (~2,3 m): nicho de pedra com telhadinho de ardósia, a vela de brasa
#                          acesa, flores secas e oferendas.
#   AcampamentoAbandonado — fogueira apagada num anel de pedras, dois troncos de assento, uma tenda de lona caída sobre varas,
#                          um caldeirão tombado e um saco (~5 m de lado).
# Origem no chão, frente -Y. Requer o namespace do kezor_monsters2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_vale.py', encoding='utf-8').read(), G)
#   G['build_vale']()
#   G['export_v2'](VALE)   # Environment/
import math, random

VALE = ['MarcoEstrada', 'PlacaEncruzilhada', 'SantuarioBeira', 'AcampamentoAbandonado']


def _vl_mats():
    return dict(
        stone=mat('ValeStone', '#7a756c', rough=0.95),
        stoneD=mat('ValeStoneDark', '#5c5852', rough=0.95),
        stoneL=mat('ValeStoneLight', '#948e84', rough=0.9),
        slate=mat('ValeSlate', '#3e4450', rough=0.9),
        moss=mat('ValeMoss', '#4e6a34', rough=0.95),
        grass=mat('ValeGrass', '#5b7d34', rough=0.95),
        wood=mat('ValeWood', '#6a4e34', rough=0.9),
        woodD=mat('ValeWoodDark', '#4a3626', rough=0.95),
        burnt=mat('ValeBurnt', '#2a2420', rough=1.0),
        canvas=mat('ValeCanvas', '#a89a7a', rough=0.95),
        canvasD=mat('ValeCanvasDark', '#7e7258', rough=0.95),
        iron=mat('ValeIron', '#3a3a3e', rough=0.6, metal=0.6),
        dirt=mat('ValeDirt', '#5a4a36', rough=1.0),
        flower=mat('ValeDryFlower', '#b0704a', rough=0.9),
        ember=mat('ValeEmber', '#ff8a3a', emit=1.6),
        carve=mat('ValeCarvedEmber', '#c86a30', emit=0.6),
        wax=mat('ValeWax', '#e8dcc0', rough=0.7),
    )


def _tufts(b, M, c, r, n, rnd, h=0.3):
    for k in range(n):
        a = rnd.uniform(0, 2 * math.pi); rr = rnd.uniform(r * 0.4, r)
        p = (c[0] + math.cos(a) * rr, c[1] + math.sin(a) * rr, c[2])
        for j in range(3):
            aa = a + j * 2.1
            b.seg(p, (p[0] + math.cos(aa) * 0.08, p[1] + math.sin(aa) * 0.08, p[2] + h * rnd.uniform(0.7, 1.2)), 0.05, M['grass'], w2=0.01, d=0.02, d2=0.01)


def _sheet(b, pts, m, off=0.025):
    """Lona de duas faces: o poly não aceita a mesma face ao contrário, então o verso fica um pouco abaixo."""
    b.poly(pts, [(0, 1, 2, 3)], m)
    b.poly([(x, y, z - off) for (x, y, z) in pts], [(3, 2, 1, 0)], m)


def marco_estrada(coll, name='MarcoEstrada'):
    M = _vl_mats(); b = B(); rnd = random.Random(4101)
    b.tf(rot=(4, -3, 0))
    b.lathe((0, 0, 0), [(0.0, -0.2), (0.36, -0.2), (0.34, 0.6), (0.3, 1.1), (0.22, 1.35), (0.0, 1.45)], 7, M['stone'], sx=1.0, sy=0.62)
    b.ico((0.1, -0.05, 1.32), (0.18, 0.12, 0.08), M['stoneL'], jit=0.2, seed=2)   # lasca clara no topo
    # seta entalhada (brasa fraca) e um sulco embaixo
    for (p0, p1) in (((0.0, 1.05), (0.0, 0.55)), ((0.0, 1.05), (0.13, 0.88)), ((0.0, 1.05), (-0.13, 0.88))):
        b.seg((p0[0], -0.22, p0[1]), (p1[0], -0.22, p1[1]), 0.05, M['carve'], d=0.03, up=(0, 1, 0))
    b.seg((-0.18, -0.21, 0.42), (0.18, -0.21, 0.42), 0.035, M['stoneD'], d=0.03, up=(0, 1, 0))
    b.reset()
    b.ico((0.2, 0.12, 0.35), (0.16, 0.14, 0.3), M['moss'], jit=0.2, seed=3)
    b.ico((0.0, 0.0, 0.0), (0.6, 0.45, 0.08), M['dirt'], jit=0.25, seed=4)
    for k in range(2):
        a = rnd.uniform(0, 2 * math.pi)
        b.ico((math.cos(a) * 0.55, math.sin(a) * 0.45, 0.06), (0.14, 0.12, 0.1), M['stoneD'], jit=0.3, seed=5 + k)
    _tufts(b, M, (0, 0, 0), 0.55, 6, rnd)
    return env_single(name, coll, b)


def placa_encruzilhada(coll, name='PlacaEncruzilhada'):
    M = _vl_mats(); b = B(); rnd = random.Random(4202)
    b.seg((0, 0, -0.2), (0.03, 0.02, 2.55), 0.16, M['wood'], w2=0.13, d=0.16, d2=0.13)
    b.cone((0.03, 0.02, 2.55), 0.1, 0.14, 4, M['woodD'])
    # três tábuas em seta, em alturas e direções diferentes
    for k, (z, ang, L) in enumerate(((2.15, -20, 0.95), (1.8, 140, 0.85), (1.45, 60, 0.8))):
        b.tf(loc=(0.02, 0.01, z), rot=(rnd.uniform(-4, 4), 0, ang))
        b.prism([(0.08, -0.11), (L - 0.12, -0.11), (L, 0.0), (L - 0.12, 0.11), (0.08, 0.11)], -0.025, 0.025, M['wood'] if k % 2 else M['woodD'])
        for j in range(2):   # símbolo queimado: dois traços
            x = 0.3 + j * 0.2
            b.seg((x, -0.03, -0.05), (x + 0.07, -0.03, 0.05), 0.03, M['burnt'], d=0.01, up=(0, 1, 0))
        b.box((0.12, 0.0, 0.0), (0.05, 0.07, 0.24), M['iron'])   # abraçadeira
        b.reset()
    # lanterna apagada pendurada num braço
    b.seg((0.03, 0.02, 2.35), (0.03, -0.45, 2.4), 0.06, M['woodD'], d=0.06)
    b.seg((0.03, -0.42, 2.38), (0.03, -0.42, 2.22), 0.012, M['iron'], d=0.012)
    b.lathe((0.03, -0.42, 1.98), [(0.0, 0.0), (0.08, 0.0), (0.09, 0.15), (0.05, 0.24), (0.0, 0.26)], 6, M['iron'])
    # pedras de apoio e capim
    for k in range(4):
        a = k * 1.57 + rnd.uniform(-0.3, 0.3)
        b.ico((math.cos(a) * 0.25, math.sin(a) * 0.25, 0.08), (0.16, 0.14, 0.12), M['stone'] if k % 2 else M['stoneD'], jit=0.3, seed=10 + k)
    b.ico((0, 0, 0), (0.55, 0.5, 0.06), M['dirt'], jit=0.25, seed=20)
    _tufts(b, M, (0, 0, 0), 0.6, 5, rnd)
    return env_single(name, coll, b)


def santuario_beira(coll, name='SantuarioBeira'):
    M = _vl_mats(); b = B(); rnd = random.Random(4303)
    # base em dois degraus, coluna com o nicho virado para a frente (-Y) e telhadinho de ardósia
    b.box((0, 0, 0.12), (1.1, 0.9, 0.24), M['stoneD'])
    b.box((0, 0.05, 0.32), (0.85, 0.7, 0.18), M['stone'])
    b.box((0, 0.12, 1.05), (0.62, 0.5, 1.3), M['stone'])
    b.box((0, -0.12, 1.15), (0.4, 0.06, 0.55), M['burnt'])                        # fundo do nicho (escuro)
    b.box((0, -0.15, 0.86), (0.48, 0.12, 0.06), M['stoneL'])                      # parapeito do nicho
    b.box((0, -0.15, 1.45), (0.48, 0.12, 0.06), M['stoneL'])
    for s in (-1, 1):
        b.tf(loc=(s * 0.24, 0.12, 1.86), rot=(0, s * 38, 0))
        b.box((0, 0, 0), (0.5, 0.78, 0.05), M['slate'])
        b.reset()
    b.box((0, 0.12, 2.0), (0.06, 0.82, 0.06), M['woodD'])                         # cumeeira
    b.cone((0, 0.12, 2.02), 0.05, 0.22, 4, M['stoneL'])
    # vela de brasa acesa no nicho, flores secas e oferendas
    b.cyl((0, -0.16, 0.89), 0.035, 0.03, 0.14, 6, M['wax'])
    b.gem((0, -0.16, 1.06), 0.025, 0.07, M['ember'], n=4)
    for k in range(3):
        x = -0.15 + k * 0.15
        b.seg((x, -0.32, 0.38), (x + rnd.uniform(-0.04, 0.04), -0.34, 0.62), 0.012, M['grass'], d=0.012)
        b.ico((x, -0.34, 0.64), (0.04, 0.04, 0.03), M['flower'], jit=0.2, seed=30 + k)
    b.ico((0.3, -0.33, 0.45), (0.07, 0.07, 0.05), M['stoneL'], jit=0.3, seed=40)
    b.cyl((-0.33, -0.3, 0.41), 0.05, 0.06, 0.08, 6, M['iron'])                     # tigelinha de oferenda
    b.ico((0.25, 0.3, 0.6), (0.18, 0.1, 0.22), M['moss'], jit=0.25, seed=41)
    b.ico((0, 0, 0), (0.9, 0.75, 0.06), M['dirt'], jit=0.25, seed=42)
    _tufts(b, M, (0, 0, 0), 0.8, 7, rnd)
    return env_single(name, coll, b)


def acampamento_abandonado(coll, name='AcampamentoAbandonado'):
    M = _vl_mats(); b = B(); rnd = random.Random(4404)
    # fogueira apagada: anel de pedras, lenha queimada e cinza
    b.ico((0, 0, 0.0), (0.55, 0.55, 0.06), M['burnt'], jit=0.2, seed=1)
    for k in range(9):
        a = k * 2 * math.pi / 9 + rnd.uniform(-0.1, 0.1)
        b.ico((math.cos(a) * 0.6, math.sin(a) * 0.6, 0.1), (0.15, 0.13, 0.12), M['stone'] if k % 2 else M['stoneD'], jit=0.3, seed=2 + k)
    for k in range(4):
        a = k * 1.6 + rnd.uniform(-0.3, 0.3)
        b.seg((math.cos(a) * 0.35, math.sin(a) * 0.35, 0.05), (-math.cos(a) * 0.1, -math.sin(a) * 0.1, 0.22), 0.08, M['burnt'], d=0.08)
    b.gem((0.05, 0.0, 0.08), 0.06, 0.05, M['ember'], n=4)   # uma última brasa
    # dois troncos de assento
    for (cx, cy, ang) in ((-1.4, 0.4, 70), (0.9, 1.3, -20)):
        b.tf(loc=(cx, cy, 0.18), rot=(0, 90, ang))
        b.lathe((0, 0, -0.55), [(0.0, 0.0), (0.2, 0.0), (0.21, 0.55), (0.19, 1.1), (0.0, 1.1)], 7, [M['wood'], M['woodD'], M['woodD'], M['wood']])
        b.reset()
    # tenda de lona caída: duas varas em X, uma deitada, a lona escorregando de um lado
    tx, ty = 1.2, -1.4
    b.seg((tx - 0.8, ty - 0.6, 0.0), (tx, ty, 1.5), 0.06, M['woodD'], d=0.06)
    b.seg((tx + 0.8, ty - 0.6, 0.0), (tx, ty, 1.5), 0.06, M['woodD'], d=0.06)
    b.seg((tx - 0.5, ty + 1.4, 0.04), (tx + 0.4, ty + 0.3, 0.05), 0.06, M['woodD'], d=0.06)   # a vara caída
    _sheet(b, [(tx - 0.85, ty - 0.55, 0.05), (tx, ty, 1.5), (tx + 0.1, ty + 1.2, 0.72), (tx - 0.9, ty + 1.1, 0.06)], M['canvas'])
    _sheet(b, [(tx, ty, 1.5), (tx + 0.82, ty - 0.55, 0.05), (tx + 1.2, ty + 0.6, 0.05), (tx + 0.1, ty + 1.2, 0.72)], M['canvasD'])
    # caldeirão tombado, saco e uma pilha de lenha
    b.tf(loc=(-0.9, -0.9, 0.22), rot=(0, 75, 30))
    b.lathe((0, 0, -0.2), [(0.0, 0.0), (0.12, 0.0), (0.22, 0.12), (0.22, 0.3), (0.19, 0.38)], 8, M['iron'], caps=False)
    b.reset()
    b.ico((-1.6, -0.6, 0.2), (0.25, 0.2, 0.22), M['canvasD'], jit=0.25, seed=50)
    b.ico((-1.6, -0.6, 0.44), (0.08, 0.08, 0.06), M['canvasD'], jit=0.2, seed=51)
    for k in range(5):
        b.tf(loc=(1.9, 0.2 + (k % 3) * 0.16, 0.08 + (k // 3) * 0.15), rot=(90, 0, rnd.uniform(-8, 8)))
        b.cyl((0, 0, -0.4), 0.07, 0.07, 0.8, 5, M['wood'] if k % 2 else M['woodD'])
        b.reset()
    b.ico((0.0, 0.0, -0.02), (2.4, 2.2, 0.05), M['dirt'], jit=0.2, seed=60)
    _tufts(b, M, (0, 0, 0), 2.4, 12, rnd)
    return env_single(name, coll, b)


def build_vale():
    """Monta as quatro peças na coleção Environment, enfileiradas, e devolve os nomes."""
    # Facetado (sem arredondar): mantém o prop dentro do orçamento de triângulos.
    global ROUND
    old, ROUND = ROUND, False
    try:
        c = collection('Environment')
        fns = (marco_estrada, placa_encruzilhada, santuario_beira, acampamento_abandonado)
        out = []
        for i, fn in enumerate(fns):
            r = fn(c)
            r.location = (480 + i * 8, 112, 0)
            midpoly(r, level=0, sharp_deg=35)
            out.append(r.name)
        return out
    finally:
        ROUND = old
