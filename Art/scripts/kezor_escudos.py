# Kezor — Direção 2.0: os quatro escudos de faixa alta que repetiam o Pavês do Juramento (Gear.ExtraModels 122 a 125).
#   Escudo_PavesOssos     — Pavês de Ossos (122): pavês alto de tábuas de osso amarradas, costelas cruzadas e crânio no centro.
#   Escudo_SalRubro       — Escudo do Sal Rubro (123): escudo de bico em arenito rubro com cristais de sal crescendo na borda.
#   Escudo_PantanoLugubre — Escudo do Pântano Lúgubre (125): escudo redondo de madeira afogada, limo, algas e o olho fátuo aceso.
#   Escudo_BaluarteRachado — Baluarte Partido (124): escudo-torre de ferro negro rachado ao meio, brasa na fenda e canto perdido.
# Mesma montagem dos escudos do kezor_equip.py: peça única com pivô no ombro esquerdo (PV_ARM['L']), centro em
# (0,44, -0,02, 0,95) girado 60° em Z, face para -Y local. Requer o namespace do kezor_equip.py / kezor_heroes2.py.
#
# Uso no Blender:
#   exec(open(D + 'kezor_escudos.py', encoding='utf-8').read(), G)
#   G['build_escudos']()
#   G['export_v2'](ESCUDOS)   # Equip/
import math, random
from mathutils import Matrix, Vector, Euler

ESCUDOS = ['Escudo_PavesOssos', 'Escudo_SalRubro', 'Escudo_PantanoLugubre', 'Escudo_BaluarteRachado']
_C = (0.44, -0.02, 0.95)


def _frame(b):
    b.tf(loc=_C, rot=(0, 0, 60))


def _local(b, loc, rot=(0, 0, 0)):
    """Transformação local dentro do quadro do escudo (graus)."""
    F = Matrix.LocRotScale(Vector(_C), Euler((0, 0, math.radians(60)), 'XYZ'), None)
    b.M = F @ Matrix.LocRotScale(Vector(loc), Euler(tuple(math.radians(a) for a in rot), 'XYZ'), None)


def _paves_ossos(b):
    bone = mat('ShieldBone', '#d4c8a8'); boneD = mat('ShieldBoneDark', '#a89a78')
    cord = mat('ShieldCord', '#5a3e28'); socket = mat('ShieldSocket', '#2a221c')
    glow = mat('ShieldBoneGlow', '#9fe0ff', emit=2.5)
    _frame(b)
    # cinco tábuas de osso verticais, alturas um pouco diferentes, topo arredondado
    for i in range(5):
        x = -0.2 + i * 0.1
        top = 0.36 + (0.03 if i % 2 else 0.0)
        b.prism([(x - 0.046, -0.4), (x + 0.046, -0.4), (x + 0.046, top - 0.03), (x, top), (x - 0.046, top - 0.03)], -0.03, 0.01,
                bone if i % 2 == 0 else boneD)
    # amarras de couro em duas faixas
    for z in (-0.22, 0.2):
        b.box((0, -0.035, z), (0.54, 0.012, 0.05), cord)
        for i in range(5):
            b.box((-0.2 + i * 0.1, -0.044, z), (0.02, 0.008, 0.07), cord)
    # costelas cruzadas
    for s in (-1, 1):
        b.seg((s * 0.2, -0.045, -0.34), (-s * 0.2, -0.045, 0.3), 0.035, boneD, d=0.02, up=(0, 1, 0))
    # crânio no centro com olhos acesos
    b.prism([(-0.075, 0.08), (0.075, 0.08), (0.085, 0.0), (0.06, -0.06), (0.03, -0.1), (-0.03, -0.1), (-0.06, -0.06), (-0.085, 0.0)],
            -0.075, -0.045, bone)
    for s in (-1, 1):
        b.prism([(s * 0.035 - 0.022, 0.03), (s * 0.035 + 0.022, 0.03), (s * 0.035, -0.012)], -0.079, -0.074, socket)
        b.prism([(s * 0.035 - 0.009, 0.02), (s * 0.035 + 0.009, 0.02), (s * 0.035, 0.002)], -0.081, -0.079, glow)
    for k in range(4):
        b.box((-0.03 + k * 0.02, -0.077, -0.085), (0.012, 0.004, 0.02), socket)
    b.reset()


def _sal_rubro(b):
    sand = mat('ShieldRedSand', '#8a3a2e'); sandD = mat('ShieldRedSandDark', '#5e2620')
    salt = mat('ShieldSalt', '#f0dcd4', rough=0.3); saltR = mat('ShieldSaltRose', '#e8a8a0', rough=0.3)
    gold = mat('ShieldSaltGold', '#c49a48', rough=0.4, metal=0.6); glow = mat('ShieldSaltGlow', '#ffb0a0', emit=2.0)
    _frame(b)
    heater = [(-0.25, 0.32), (0.25, 0.32), (0.25, 0.06), (0.17, -0.18), (0.0, -0.38), (-0.17, -0.18), (-0.25, 0.06)]
    b.prism([(x * 1.07, z * 1.05 + 0.004) for x, z in heater], -0.02, 0.03, gold)
    b.prism(heater, -0.034, -0.018, sand)
    b.prism([(x * 0.62, z * 0.62 + 0.02) for x, z in heater], -0.04, -0.032, sandD)
    # cristais de sal crescendo na borda de cima e num lado, inclinados para fora
    rnd = random.Random(7)
    for i, (x, z, ang) in enumerate(((-0.2, 0.33, 20), (-0.1, 0.35, 8), (0.02, 0.34, -5), (0.15, 0.33, -18), (0.24, 0.2, -60), (0.22, 0.05, -80))):
        h = rnd.uniform(0.09, 0.16)
        _local(b, (x, -0.01, z), (0, ang, 0))
        b.lathe((0, 0, 0), [(0.025, 0.0), (0.03, h * 0.6), (0.0, h)], 5, salt if i % 2 else saltR)
    _frame(b)
    # o sol de sal no centro: losango aceso com raios de cristal
    b.prism([(0, 0.11), (0.07, 0.02), (0, -0.09), (-0.07, 0.02)], -0.05, -0.04, glow)
    for k in range(6):
        a = math.radians(k * 60 + 30)
        b.seg((math.cos(a) * 0.08, -0.045, 0.01 + math.sin(a) * 0.08), (math.cos(a) * 0.15, -0.045, 0.01 + math.sin(a) * 0.15),
              0.025, salt, w2=0.006, d=0.012, up=(0, 1, 0))
    b.reset()


def _pantano(b):
    wood = mat('ShieldDrownedWood', '#3e3428'); woodD = mat('ShieldDrownedWoodDark', '#2a231c')
    moss = mat('ShieldMoss', '#4a5a34'); algae = mat('ShieldAlgae', '#5a6a3a')
    rope = mat('ShieldRope', '#6a5434'); iron = mat('ShieldRustIron', '#5a4030', rough=0.7, metal=0.3)
    eye = mat('ShieldFatuaGlow', '#7fe0c0', emit=3.0); eyeD = mat('ShieldFatuaDim', '#2a5a4a')
    _frame(b)
    b.tf(loc=_C, rot=(90, 0, 60))
    # disco de tábuas (lathe em Z local = normal da face) com aro de ferro enferrujado e bossa
    b.lathe((0, 0, -0.03), [(0.3, 0.0), (0.31, 0.02), (0.29, 0.045)], 12, [iron, iron])
    b.lathe((0, 0, -0.02), [(0.0, 0.0), (0.285, 0.0), (0.285, 0.05), (0.0, 0.055)], 12, [woodD, wood, wood])
    b.lathe((0, 0, 0.05), [(0.1, 0.0), (0.085, 0.03), (0.0, 0.045)], 10, [eyeD, eyeD])
    b.lathe((0, 0, 0.08), [(0.045, 0.0), (0.03, 0.02), (0.0, 0.025)], 8, eye)
    b.reset(); _frame(b)
    # juntas das tábuas, corda enrolada, limo e algas penduradas
    for x in (-0.15, -0.05, 0.05, 0.15):
        b.box((x, -0.038, 0.0), (0.012, 0.006, 0.52 * math.sqrt(max(0.0, 1 - (x / 0.29) ** 2))), woodD)
    b.seg((-0.27, -0.05, 0.1), (0.27, -0.05, -0.08), 0.03, rope, d=0.03, up=(0, 1, 0))
    for (x, z) in ((-0.18, -0.2), (0.2, 0.15), (-0.05, 0.24)):
        b.ico((x, -0.042, z), (0.07, 0.02, 0.05), moss, jit=0.3, seed=int((x + z) * 100) % 97)
    for (x, L) in ((-0.16, 0.18), (0.02, 0.26), (0.18, 0.14)):
        z0 = -0.27 + abs(x) * 0.25
        b.seg((x, -0.04, z0), (x + 0.02, -0.05, z0 - L), 0.03, algae, w2=0.01, d=0.008, up=(0, 1, 0))
    b.reset()


def _baluarte(b):
    iron = mat('ShieldBlackIron', '#2e2c30', rough=0.5, metal=0.6); ironL = mat('ShieldBlackIronLight', '#4a4850', rough=0.45, metal=0.6)
    stone = mat('ShieldBulwarkStone', '#5a5458'); ember = mat('ShieldCrackEmber', '#ff6a2a', emit=3.0)
    coal = mat('ShieldCrackCoal', '#1c1a1a')
    _frame(b)
    # escudo-torre retangular de cantos chanfrados, o canto de cima à direita perdido
    left = [(-0.27, -0.42), (-0.01, -0.42), (0.02, -0.1), (-0.02, 0.12), (0.01, 0.4), (-0.22, 0.4), (-0.27, 0.35)]
    right = [(0.03, -0.42), (0.24, -0.42), (0.27, -0.37), (0.27, 0.18), (0.16, 0.24), (0.12, 0.33), (0.05, 0.36), (0.02, 0.12), (0.06, -0.1)]
    for poly, m in ((left, iron), (right, iron)):
        b.prism(poly, -0.035, 0.035, m)
        b.prism([(x * 0.86, z * 0.9) for x, z in poly], -0.045, -0.034, ironL)
    # brasa na fenda, entre as duas metades
    crack = [(-0.012, -0.42), (0.033, -0.42), (0.06, -0.1), (0.025, 0.12), (0.05, 0.36), (0.01, 0.4), (-0.02, 0.12), (0.02, -0.1)]
    b.prism(crack, -0.02, 0.02, ember)
    for (x, z) in ((0.04, -0.25), (0.03, 0.05), (0.03, 0.25)):
        b.seg((x, -0.048, z), (x + 0.08, -0.048, z + 0.05), 0.014, coal, d=0.006, up=(0, 1, 0))
    # rebites, faixa de pedra embutida e o emblema da torre partida
    for x in (-0.23, 0.22):
        for z in (-0.36, 0.0, 0.3 if x < 0 else 0.12):
            b.gem((x, -0.05, z), 0.02, 0.02, ironL, n=6)
    b.box((0, -0.04, -0.3), (0.5, 0.012, 0.07), stone)
    b.prism([(-0.09, -0.12), (-0.02, -0.12), (-0.02, 0.1), (-0.05, 0.13), (-0.09, 0.1)], -0.054, -0.046, stone)
    b.prism([(0.04, -0.12), (0.1, -0.12), (0.1, 0.04), (0.07, 0.07), (0.04, 0.02)], -0.054, -0.046, stone)
    b.reset()


def build_escudos():
    """Monta os quatro escudos na coleção Equip (como os outros escudos) e devolve os nomes."""
    out = []
    for i, (name, fn) in enumerate((('Escudo_PavesOssos', _paves_ossos), ('Escudo_SalRubro', _sal_rubro),
                                    ('Escudo_PantanoLugubre', _pantano), ('Escudo_BaluarteRachado', _baluarte))):
        r = piece(name, PV_ARM['L'], fn)
        r.location = (300 + i * 1.2, 12, 0)
        midpoly(r, level=0, sharp_deg=35)
        out.append(r.name)
    return out
