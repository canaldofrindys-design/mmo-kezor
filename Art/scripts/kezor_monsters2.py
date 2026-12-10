# Kezor — Direção 2.0: monstros com modelo próprio para os mapas que ainda usavam outro modelo com outra cor.
# Requer a mesma cadeia do kezor_oficios.py (lib → humans → monsters → env → equip → classes2 → export → heroes2 → midpoly
# → heroes3) no mesmo namespace. Anatomia por loft (formas orgânicas) e passe mid poly.
# Hierarquia igual à do lobo: Body → Head, Leg0..Leg3 (0 = dianteira esq., 1 = dianteira dir., 2 = traseira esq., 3 = traseira dir.).
import math, random
import bpy
from mathutils import Vector


# ================================================================ Lince da Geada (id 13, Pico da Geada Eterna)
def lince(coll, name='LinceGeada', cat='Monsters'):
    """Felino grande do pico: pelagem branco-azulada com rosetas cinza, colar de pelos no rosto, orelhas com tufos pretos,
    patas largas de neve e cristais de geada brotando da espinha. ~1,9 m do focinho à cauda."""
    fur = mat('LynxFur', '#b8c2c7')
    furD = mat('LynxFurDark', '#8d99a1')
    belly = mat('LynxBelly', '#dde2e1')
    spot = mat('LynxSpot', '#7a858d')
    tuft = mat('LynxTuft', '#22262a')
    nose = mat('LynxNose', '#3a3236')
    fang = mat('Fang', '#e8e2d0')
    eye = mat('LynxEyeGlow', '#86e6ff', emit=3.5)
    frost = mat('LynxFrostGlow', '#bfeeff', emit=1.8)
    claw = mat('LynxClaw', '#cfd2cc')

    b = B()
    # tronco deitado ao longo de -Y: local z = do quadril ao peito (tf com rot 90° em X: z local → -Y, y local → +Z)
    b.tf(loc=(0, 0.6, 0.7), rot=(90, 0, 0))
    loft(b, [(0, 0.00, 0.00, 0.0, 0.0), (0, 0.00, 0.05, 0.13, 0.15, 2.05), (0, 0.01, 0.18, 0.19, 0.21, 2.1),
             (0, -0.01, 0.42, 0.17, 0.19, 2.1), (0, 0.00, 0.68, 0.205, 0.235, 2.1), (0, 0.02, 0.88, 0.195, 0.225, 2.1),
             (0, 0.05, 1.02, 0.13, 0.15, 2.05), (0, 0.07, 1.08, 0.0, 0.0)], [fur, fur, fur, fur, fur, furD, furD], n=16)
    # barriga clara
    loft(b, [(0, -0.12, 0.2, 0.0, 0.0), (0, -0.14, 0.26, 0.12, 0.07, 2.2), (0, -0.155, 0.6, 0.14, 0.08, 2.2),
             (0, -0.15, 0.86, 0.13, 0.07, 2.2), (0, -0.13, 0.95, 0.0, 0.0)], belly, n=12)
    b.reset()
    # rosetas nos flancos (manchas achatadas)
    rnd = random.Random(13)
    for i in range(10):
        side = 1 if i % 2 else -1
        y = -0.35 + rnd.random() * 0.8
        z = 0.64 + rnd.random() * 0.16
        blob(b, (side * (0.172 + 0.012 * rnd.random()), y, z), 0.026 + rnd.random() * 0.014, spot, n=8, rings=4, sq=(0.35, 1.2, 0.8))
    # cristais de geada na espinha (brilho fraco, frio)
    for i, (y, h) in enumerate(((-0.28, 0.16), (-0.12, 0.22), (0.04, 0.2), (0.2, 0.15), (0.34, 0.1))):
        b.tf(loc=(0, y, 0.9 - abs(y) * 0.08), rot=(-12 + i * 6, (i % 2 * 2 - 1) * 10, 0))
        loft(b, [(0, 0, 0, 0.035, 0.03, 2), (0, 0, h * 0.55, 0.03, 0.026, 2), (0, 0, h, 0.0, 0.0)], frost, n=6)
        b.reset()
    # cauda curta e grossa, ponta preta
    b.seg((0, 0.6, 0.76), (0, 0.76, 0.68), 0.09, fur, w2=0.08)
    b.seg((0, 0.76, 0.68), (0, 0.84, 0.6), 0.08, tuft, w2=0.03)

    # cabeça (pivô no pescoço)
    h = B()
    h.tf(loc=(0, -0.47, 0.88), rot=(90, 0, 0))
    loft(h, [(0, 0.00, 0.00, 0.0, 0.0), (0, 0.00, 0.03, 0.11, 0.1, 2.3), (0, 0.01, 0.12, 0.15, 0.13, 2.4),
             (0, -0.005, 0.21, 0.125, 0.105, 2.4), (0, -0.03, 0.28, 0.075, 0.065, 2.3), (0, -0.035, 0.32, 0.05, 0.045, 2.2),
             (0, -0.035, 0.335, 0.0, 0.0)], [fur, fur, fur, belly, belly, belly], n=14)
    h.reset()
    # colar de pelos (barbas de lince) caindo dos lados do rosto
    for xs in (-1, 1):
        h.tf(loc=(xs * 0.13, -0.6, 0.83), rot=(0, xs * 25, 0))
        loft(h, [(0, 0, 0.06, 0.0, 0.0), (0, 0, 0.03, 0.04, 0.05, 2.2), (0, 0.0, -0.06, 0.05, 0.06, 2.2),
                 (0, 0.0, -0.14, 0.0, 0.0)], [belly, belly, furD], n=10)
        h.reset()
        # orelhas triangulares com tufo preto
        h.seg((xs * 0.08, -0.53, 0.96), (xs * 0.1, -0.52, 1.1), 0.07, fur, w2=0.01, d=0.03, d2=0.008)
        h.seg((xs * 0.1, -0.52, 1.1), (xs * 0.105, -0.52, 1.19), 0.012, tuft, w2=0.002)
        h.seg((xs * 0.085, -0.545, 0.98), (xs * 0.098, -0.54, 1.07), 0.035, tuft, w2=0.005, d=0.008)   # interior escuro
        # olhos e sobrancelha
        blob(h, (xs * 0.06, -0.69, 0.91), 0.02, eye, n=8, rings=4, sq=(1.3, 0.5, 0.8))
        blob(h, (xs * 0.06, -0.685, 0.935), 0.022, furD, n=8, rings=4, sq=(1.4, 0.45, 0.3))
        # presas
        h.seg((xs * 0.022, -0.765, 0.83), (xs * 0.02, -0.77, 0.785), 0.012, fang, w2=0.002)
    blob(h, (0, -0.8, 0.865), 0.022, nose, n=8, rings=4, sq=(1.3, 0.8, 0.8))
    h.box((0, -0.74, 0.81), (0.07, 0.08, 0.03), furD)   # queixo

    # pernas: loft orgânico (coxa, joelho, canela) e patas largas de neve
    legs = []
    spots_xy = [(0.13, -0.3), (-0.13, -0.3), (0.13, 0.4), (-0.13, 0.4)]
    for i, (x, y) in enumerate(spots_xy):
        l = B()
        front = y < 0
        top = (x, y, 0.64)
        if front:
            rings = [(x, y - 0.03, 0.06, 0.05, 0.06, 2.0), (x, y - 0.03, 0.14, 0.045, 0.052, 2.0), (x, y - 0.025, 0.3, 0.05, 0.058, 2.0),
                     (x, y - 0.015, 0.42, 0.065, 0.08, 2.0), (x, y, 0.56, 0.085, 0.11, 2.0), (x, y + 0.01, 0.7, 0.09, 0.12, 2.0)]
        else:
            rings = [(x, y + 0.02, 0.06, 0.05, 0.06, 2.0), (x, y + 0.04, 0.16, 0.042, 0.05, 2.0), (x, y + 0.1, 0.3, 0.05, 0.06, 2.0),
                     (x, y + 0.08, 0.42, 0.08, 0.11, 2.0), (x, y + 0.02, 0.56, 0.1, 0.14, 2.0), (x, y, 0.7, 0.1, 0.14, 2.0)]
        loft(l, rings, [furD, furD, fur, fur, fur], n=12)
        blob(l, (x, y - 0.035 if front else y + 0.0, 0.045), 0.07, belly, n=10, rings=5, sq=(1.0, 1.3, 0.62))
        py = (y - 0.035 if front else y) - 0.085
        for k in (-1, 0, 1):
            l.seg((x + k * 0.028, py, 0.035), (x + k * 0.031, py - 0.03, 0.008), 0.01, claw, w2=0.002)
        legs.append(('Leg%d' % i, l, top))
    return finish_custom(name, cat, coll, b, [('Head', h, (0, -0.47, 0.88))] + legs)


def build_lince():
    """Monta o Lince da Geada na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto e sem subdivisão
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = lince(c)
    finally:
        BIG_SIZE = old
    r.location = (50, 10, 0)
    midpoly(r, level=0, sharp_deg=70)
    return r.name


# ================================================================ Escorpião de Sal (id 25, Dunas de Sal Rubro)
def escorpiao(coll, name='EscorpiaoSal', cat='Monsters'):
    """Escorpião do tamanho de um cavalo, carapaça vermelho-sal com crostas de sal branco, pinças pesadas e a cauda em arco
    com o ferrão aceso. Hierarquia da aranha: Body → Leg0..Leg7 (0–3 lado esquerdo +X, 4–7 direito, da frente para trás)."""
    shell = mat('ScorpShell', '#9a5246')
    shellD = mat('ScorpShellDark', '#6a3630')
    shellL = mat('ScorpShellLight', '#b8705f')
    salt = mat('ScorpSaltCrust', '#e4dacd')
    eye = mat('ScorpEyeGlow', '#ffcf8a', emit=3.0)
    sting = mat('ScorpStingGlow', '#ffb070', emit=3.5)
    claw = mat('ScorpClawTip', '#2e2220')

    b = B()
    # cefalotórax + abdômen em placas (loft deitado: z local = de trás para a frente)
    b.tf(loc=(0, 0.5, 0.42), rot=(90, 0, 0))
    plates = [(0, 0.0, 0.0, 0.0, 0.0), (0, 0.0, 0.03, 0.16, 0.1, 2.2)]
    for k in range(6):   # seis anéis do abdômen, cada um com uma "aba"
        z = 0.08 + k * 0.12
        r = 0.2 + k * 0.025
        plates += [(0, 0.0, z, r, 0.12 + k * 0.006, 2.4), (0, 0.01, z + 0.07, r + 0.02, 0.13 + k * 0.006, 2.4)]
    plates += [(0, 0.01, 0.86, 0.33, 0.15, 2.5), (0, 0.0, 1.0, 0.3, 0.14, 2.5), (0, -0.01, 1.08, 0.22, 0.1, 2.3), (0, -0.02, 1.12, 0.0, 0.0)]
    mats = []
    for k in range(len(plates) - 1):
        mats.append(shellD if k in (1, 3, 5, 7, 9, 11) else shell)
    loft(b, plates, mats, n=14)
    b.reset()
    # crostas de sal sobre as placas e o escudo da cabeça
    rnd = random.Random(25)
    for i in range(16):
        x = (rnd.random() - 0.5) * 0.36
        y = -0.55 + rnd.random() * 0.95
        b.ico((x, y, 0.54 + rnd.random() * 0.03), (0.04 + rnd.random() * 0.03, 0.04 + rnd.random() * 0.03, 0.025), salt, jit=0.3, seed=i)
    # olhos (dois no alto, quatro nos lados)
    for x in (-0.04, 0.04):
        blob(b, (x, -0.5, 0.56), 0.02, eye, n=8, rings=4)
    for x in (-0.16, -0.13, 0.13, 0.16):
        blob(b, (x, -0.58, 0.5), 0.012, eye, n=6, rings=3)
    # quelíceras
    for xs in (-1, 1):
        b.seg((xs * 0.05, -0.62, 0.42), (xs * 0.04, -0.7, 0.38), 0.04, shellD, w2=0.02)
    # pinças: braço em três partes e garra dupla
    for xs in (-1, 1):
        p0 = (xs * 0.22, -0.48, 0.42)
        p1 = (xs * 0.48, -0.66, 0.46)
        p2 = (xs * 0.4, -0.98, 0.42)
        b.seg(p0, p1, 0.09, shell, w2=0.07)
        b.seg(p1, p2, 0.08, shell, w2=0.07)
        loft(b, [(p2[0], p2[1], p2[2] - 0.08, 0.0, 0.0), (p2[0], p2[1] - 0.02, p2[2] - 0.06, 0.1, 0.075, 2.2),
                 (p2[0], p2[1] - 0.06, p2[2], 0.16, 0.1, 2.2), (p2[0], p2[1] - 0.1, p2[2] + 0.05, 0.1, 0.07, 2.2),
                 (p2[0], p2[1] - 0.12, p2[2] + 0.08, 0.0, 0.0)], [shellL, shell, shell, shellD], n=12)
        tip = (p2[0] + xs * 0.04, p2[1] - 0.32, p2[2] + 0.02)
        b.seg((p2[0] + xs * 0.05, p2[1] - 0.12, p2[2]), tip, 0.06, shell, w2=0.01, d=0.05, d2=0.01)
        b.seg((p2[0] - xs * 0.05, p2[1] - 0.12, p2[2]), (tip[0] - xs * 0.07, tip[1] + 0.03, tip[2]), 0.045, shellD, w2=0.01, d=0.04, d2=0.01)
        b.seg((tip[0], tip[1] + 0.02, tip[2]), (tip[0], tip[1] - 0.02, tip[2]), 0.012, claw)
    # cauda em arco: cinco segmentos subindo e curvando para a frente, ferrão aceso
    pts = []
    for i in range(7):
        t = i / 6
        a = math.radians(-10 + t * 200)
        pts.append((0, 0.58 + math.sin(a) * 0.22 - t * 0.38, 0.5 + (1 - math.cos(a)) * 0.42))
    for i in range(6):
        w = 0.13 - i * 0.012
        b.seg(pts[i], pts[i + 1], w, shell if i % 2 == 0 else shellD, w2=w * 0.85, d=w * 0.9)
        blob(b, pts[i + 1], w * 0.55, shellD, n=8, rings=4)
    tail = pts[-1]
    blob(b, tail, 0.09, shellL, n=10, rings=5, sq=(0.8, 1.0, 1.2))
    b.seg(tail, (0, tail[1] - 0.16, tail[2] - 0.12), 0.05, sting, w2=0.004)
    # pernas: quatro de cada lado, finas e articuladas
    parts = []
    yaw = [-40, -10, 18, 45]
    for i in range(8):
        side = 1 if i < 4 else -1
        k = i % 4
        a = math.radians(yaw[k])
        p = Vector((side * 0.2, -0.3 + 0.15 * k, 0.4))
        o = Vector((side * math.cos(a), math.sin(a), 0))
        knee = p + o * 0.26 + Vector((0, 0, 0.16))
        ankle = p + o * 0.48 + Vector((0, 0, -0.1))
        foot = p + o * 0.56 + Vector((0, 0, -0.38))
        l = B()
        l.seg(p, knee, 0.06, shell, w2=0.05)
        blob(l, tuple(knee), 0.035, shellD, n=8, rings=4)
        l.seg(knee, ankle, 0.05, shellL, w2=0.04)
        l.seg(ankle, foot, 0.04, shellD, w2=0.008)
        parts.append(('Leg%d' % i, l, tuple(p)))
    return finish_custom(name, cat, coll, b, parts)


def build_escorpiao():
    """Monta o Escorpião de Sal na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto e sem subdivisão
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = escorpiao(c)
    finally:
        BIG_SIZE = old
    r.location = (53, 10, 0)
    midpoly(r, level=0, sharp_deg=70, skip=tuple('Leg%d' % i for i in range(8)))
    return r.name


# ================================================================ Harpia da Nevasca (id 21, Pico da Geada Eterna)
def harpia(coll, name='HarpiaNevasca', cat='Monsters'):
    """Ave de rapina do tamanho de um homem que paira no vento do pico: penas branco-gelo com dorso cinza-azulado, cabeça de
    coruja com disco facial e bico em gancho, crista de penas de gelo, garras penduradas e asas largas em leque.
    Hierarquia da mariposa: Body → Head, WingL, WingR (o cliente bate as asas e faz pairar)."""
    white = mat('HarpyFeather', '#d6dee4')
    blue = mat('HarpyFeatherBlue', '#8796a4')
    blueD = mat('HarpyFeatherDark', '#55626f')
    face = mat('HarpyFaceDisc', '#eef1f2')
    beak = mat('HarpyBeak', '#3b3a3c')
    talon = mat('HarpyTalon', '#2a2a2e')
    leg = mat('HarpyLeg', '#a8a39a')
    eye = mat('HarpyEyeGlow', '#9fe8ff', emit=3.5)
    frost = mat('HarpyFrostGlow', '#c8f0ff', emit=1.6)

    b = B()
    # tronco em gota (peito estufado), dorso mais escuro
    loft(b, [(0, 0.05, 0.98, 0.0, 0.0), (0, 0.05, 1.02, 0.07, 0.07, 2.0), (0, 0.02, 1.14, 0.15, 0.14, 2.1),
             (0, -0.02, 1.3, 0.2, 0.19, 2.1), (0, -0.03, 1.45, 0.19, 0.18, 2.1), (0, 0.0, 1.58, 0.13, 0.13, 2.0),
             (0, 0.0, 1.64, 0.08, 0.08, 2.0)], [white, white, white, white, white, blue], n=16)
    loft(b, [(0, 0.08, 1.05, 0.12, 0.1, 2.1), (0, 0.12, 1.25, 0.18, 0.12, 2.1), (0, 0.11, 1.45, 0.17, 0.11, 2.1),
             (0, 0.06, 1.6, 0.1, 0.07, 2.0)], blue, arc=(110, 250))                     # manto de penas do dorso
    # escamas de penas no peito
    for row in range(3):
        for k in range(5 - row % 2):
            x = (k - (4 - row % 2) / 2) * 0.07
            blob(b, (x, -0.19 + abs(x) * 0.3, 1.42 - row * 0.09), 0.038, white if row % 2 else face, n=8, rings=4, sq=(1.15, 0.22, 1.2))
    # cauda em leque
    for i in range(7):
        a = math.radians(-36 + i * 12)
        p0 = (0, 0.12, 1.02)
        p1 = (math.sin(a) * 0.22, 0.38, 0.72 - abs(math.sin(a)) * 0.06)
        b.seg(p0, p1, 0.06, blue if i % 2 else blueD, w2=0.035, d=0.012)
    # pernas emplumadas e garras penduradas
    for xs in (-1, 1):
        loft(b, [(xs * 0.08, 0.0, 0.92, 0.04, 0.04, 2.0), (xs * 0.08, 0.0, 1.0, 0.06, 0.06, 2.0), (xs * 0.08, 0.02, 1.1, 0.07, 0.07, 2.0)], white, n=10)
        b.seg((xs * 0.08, 0.0, 0.92), (xs * 0.085, -0.01, 0.74), 0.03, leg)
        for k in (-1, 0, 1):
            tip = (xs * 0.085 + k * 0.035, -0.08, 0.66)
            b.seg((xs * 0.085, -0.01, 0.74), (xs * 0.085 + k * 0.03, -0.06, 0.7), 0.018, leg, w2=0.014)
            b.seg((xs * 0.085 + k * 0.03, -0.06, 0.7), tip, 0.014, talon, w2=0.002)
        b.seg((xs * 0.085, -0.01, 0.74), (xs * 0.085, 0.06, 0.69), 0.014, talon, w2=0.002)

    # cabeça de coruja
    h = B()
    loft(h, [(0, 0.0, 1.6, 0.08, 0.08, 2.0), (0, -0.01, 1.66, 0.13, 0.12, 2.1), (0, -0.01, 1.76, 0.14, 0.13, 2.1),
             (0, 0.0, 1.84, 0.12, 0.11, 2.1), (0, 0.01, 1.89, 0.0, 0.0)], [white, white, blue, blue], n=14)
    for xs in (-1, 1):
        blob(h, (xs * 0.055, -0.1, 1.75), 0.06, face, n=10, rings=5, sq=(1.0, 0.35, 1.1))   # disco facial
        blob(h, (xs * 0.05, -0.125, 1.76), 0.022, eye, n=8, rings=4, sq=(1.0, 0.5, 1.0))
        blob(h, (xs * 0.05, -0.13, 1.785), 0.03, blueD, n=8, rings=4, sq=(1.3, 0.35, 0.35))  # sobrancelha zangada
    h.seg((0, -0.13, 1.72), (0, -0.19, 1.67), 0.045, beak, w2=0.006, d=0.035, d2=0.006)
    h.seg((0, -0.19, 1.67), (0, -0.175, 1.635), 0.012, beak, w2=0.003)
    # crista de penas de gelo
    for i, (x, tilt, ln) in enumerate(((-0.06, -18, 0.18), (-0.02, -6, 0.24), (0.02, 6, 0.24), (0.06, 18, 0.18), (0.0, 0, 0.2))):
        h.tf(loc=(x, 0.02 + (0.04 if i == 4 else 0), 1.85), rot=(-35, tilt, 0))
        loft(h, [(0, 0, 0, 0.018, 0.012, 2), (0, 0, ln * 0.6, 0.014, 0.01, 2), (0, 0, ln, 0.0, 0.0)], frost if i != 4 else blue, n=6)
        h.reset()

    # asas: braço ósseo + leque de penas primárias e camada de coberteiras
    parts = []
    for side, pname in ((1, 'WingL'), (-1, 'WingR')):
        w = B()
        sh = (0.16 * side, 0.04, 1.52)
        el = (0.62 * side, 0.08, 1.72)
        wr = (1.12 * side, 0.02, 1.62)
        w.seg(sh, el, 0.08, blue, w2=0.06, d=0.06)
        w.seg(el, wr, 0.06, blue, w2=0.04, d=0.04)
        # primárias (as compridas, na ponta) e secundárias (ao longo do braço)
        for i in range(7):
            t = i / 6
            base = (wr[0] + (el[0] - wr[0]) * t * 0.9, wr[1] + (el[1] - wr[1]) * t, wr[2] + (el[2] - wr[2]) * t)
            ln = 0.62 - t * 0.2
            ang = math.radians(10 + t * 60)
            tip = (base[0] + side * math.cos(ang) * ln * 0.55, base[1] + math.sin(ang) * ln * 0.75, base[2] - ln * 0.62)
            w.seg(base, tip, 0.09 - t * 0.02, white if i % 2 else blue, w2=0.03, d=0.012)
            if i % 2 == 0:
                w.seg((base[0], base[1] + 0.01, base[2] - 0.02), (tip[0], tip[1] + 0.02, tip[2] + 0.02), 0.012, blueD, w2=0.004, d=0.004)
        for i in range(5):
            t = i / 4
            base = (sh[0] + (el[0] - sh[0]) * t, sh[1] + 0.02, sh[2] + (el[2] - sh[2]) * t)
            tip = (base[0] + side * 0.05, base[1] + 0.12, base[2] - 0.42 + t * 0.06)
            w.seg(base, tip, 0.12, white, w2=0.05, d=0.014)
        # coberteiras: superfície fina por cima das penas
        pts = [sh, el, wr, (wr[0] - side * 0.15, 0.2, 1.3), (0.4 * side, 0.22, 1.2), (0.18 * side, 0.12, 1.3)]
        w.poly(pts, [(0, 1, 2, 3, 4, 5)], blue)
        w.poly(pts, [(5, 4, 3, 2, 1, 0)], white)
        # agulhas de gelo presas na borda
        for t in (0.3, 0.6, 0.9):
            q = (el[0] + (wr[0] - el[0]) * t, el[1], el[2] + (wr[2] - el[2]) * t + 0.03)
            w.gem(q, 0.025, 0.09, frost)
        parts.append((pname, w, sh))
    parts.insert(0, ('Head', h, (0, 0, 1.6)))
    return finish_custom(name, cat, coll, b, parts)


def build_harpia():
    """Monta a Harpia da Nevasca na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto e sem subdivisão
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = harpia(c)
    finally:
        BIG_SIZE = old
    r.location = (56, 10, 0)
    midpoly(r, level=0, sharp_deg=70, skip=('WingL', 'WingR'))
    return r.name


# ================================================================ Cavaleiro Hibernal (id 24, Pico da Geada Eterna)
def cavaleiro_hibernal(coll, name='CavaleiroHibernal', cat='Monsters'):
    """Cavaleiro morto que o gelo conservou: armadura de placas azul-aço com geada nas juntas, elmo fechado com a fresta acesa,
    manto rasgado congelado e montante de lâmina de gelo. Corpo humano do v3 por baixo (mesmos pivôs dos NPCs)."""
    plate = mat('HibernalPlate', '#6f8394', rough=0.35, metal=0.7)
    plateD = mat('HibernalPlateDark', '#46535f', rough=0.4, metal=0.65)
    trim = mat('HibernalTrim', '#a8b4bd', rough=0.3, metal=0.8)
    cloth = mat('HibernalCape', '#2e3a46')
    under = mat('HibernalUnder', '#2a2f35')
    rime = mat('HibernalRime', '#dbe7ee')
    glow = mat('HibernalEyeGlow', '#8fe2ff', emit=3.5)
    blade = mat('HibernalIceBlade', '#bfe6f5', emit=1.2)
    leather = mat('Leather', '#5a3d2a')
    P = hparts(1.06)
    W = 1.1
    b = P['Body']
    body3(b, under, leather, under, trim, w=W)
    # couraça: casca sobre o tronco
    loft(b, [(0, 0.0, 0.98, 0.2 * W, 0.135, 2.6), (0, 0.0, 1.06, 0.2 * W, 0.135, 2.6), (0, -0.006, 1.18, 0.205 * W, 0.14, 2.6),
             (0, -0.014, 1.27, 0.228 * W, 0.15, 2.7), (0, -0.01, 1.34, 0.232 * W, 0.145, 2.8), (0, 0.0, 1.39, 0.2 * W, 0.12, 3.0),
             (0, 0.006, 1.43, 0.1, 0.085, 2.4)], [plateD, plate, plate, plate, plate, plateD])
    cbox(b, (0, -0.16, 1.27), (0.03, 0.02, 0.18), trim, bev=0.008)                         # quilha do peito
    # saia de placas (tassets)
    for i, xs in enumerate((-1, -0.35, 0.35, 1)):
        cbox(b, (xs * 0.14, -0.1 if abs(xs) < 1 else -0.04, 0.86), (0.13, 0.04, 0.2), plate if i % 2 else plateD, bev=0.01, top=(1.05, 1))
    # gola alta e manto rasgado
    loft(b, [(0, 0.0, 1.38, 0.16, 0.12, 2.4), (0, 0.01, 1.46, 0.15, 0.12, 2.4), (0, 0.02, 1.52, 0.13, 0.11, 2.3)], plateD, arc=(70, 290))
    loft(b, [(0, 0.08, 0.5, 0.28, 0.16, 2.4), (0, 0.07, 0.8, 0.27, 0.16, 2.4), (0, 0.06, 1.1, 0.25, 0.15, 2.4),
             (0, 0.05, 1.38, 0.22, 0.13, 2.5)], cloth, arc=(115, 245))
    rnd = random.Random(24)
    for i in range(6):   # pingentes de gelo na barra do manto
        x = -0.2 + i * 0.08
        b.seg((x, 0.2, 0.52), (x + (rnd.random() - 0.5) * 0.02, 0.21, 0.4 - rnd.random() * 0.08), 0.03, rime, w2=0.003, d=0.02)
    # braços com ombreiras grandes e manoplas
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]
        x = 0.33 * side
        arm3(a, x, under, under, plateD, w=W, bracer=plate)
        loft(a, [(x + side * 0.01, 0, 1.29, 0.1, 0.11, 2.4), (x + side * 0.02, 0, 1.36, 0.13, 0.14, 2.5),
                 (x + side * 0.01, 0, 1.43, 0.12, 0.13, 2.6), (x, 0, 1.47, 0.07, 0.08, 2.4), (x, 0, 1.48, 0.0, 0.0)],
             [plateD, plate, plate, trim])
        for k in range(3):   # crosta de geada nas ombreiras
            a.ico((x + side * (0.04 + k * 0.03), -0.04 + k * 0.04, 1.47 - k * 0.01), (0.035, 0.035, 0.02), rime, jit=0.3, seed=k + (5 if side > 0 else 0))
        loft(a, [(x, 0, 1.0, 0.06, 0.065, 2.4), (x, -0.004, 0.92, 0.065, 0.07, 2.6), (x, -0.004, 0.84, 0.058, 0.062, 2.6)], plate)
        loft(a, [(x - side * 0.01, 0, 1.08, 0.062, 0.066, 2.5), (x - side * 0.012, 0, 1.18, 0.07, 0.074, 2.5),
                 (x - side * 0.016, 0, 1.28, 0.074, 0.078, 2.5)], plateD)                                     # braçal superior
    # montante de gelo na mão direita, ponta para baixo
    a = P['ArmR']
    xr = -0.33
    a.seg((xr, -0.04, 0.84), (xr, -0.04, 0.6), 0.04, leather)
    cbox(a, (xr, -0.04, 0.88), (0.05, 0.05, 0.05), trim, bev=0.01)
    cbox(a, (xr, -0.04, 0.58), (0.3, 0.06, 0.04), trim, bev=0.01)
    a.seg((xr, -0.04, 0.56), (xr, -0.05, 0.06), 0.09, blade, w2=0.02, d=0.025, d2=0.008)   # ponta logo acima do chão
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]
        x = 0.12 * side
        leg3(l, x, under, plateD, plateD, plate)
        loft(l, [(x, -0.01, 0.62, 0.075, 0.085, 2.6), (x, -0.012, 0.75, 0.09, 0.1, 2.6), (x, -0.008, 0.9, 0.095, 0.105, 2.6)], plate)   # coxote
        blob(l, (x, -0.07, 0.55), 0.05, trim, n=10, rings=5, sq=(1.0, 0.7, 1.0))                                                       # joelheira
        loft(l, [(x, 0.0, 0.18, 0.065, 0.07, 2.6), (x, -0.006, 0.32, 0.068, 0.075, 2.6), (x, -0.01, 0.46, 0.066, 0.075, 2.6)], plate)  # grevas
    # elmo fechado: casca sobre a cabeça, fresta acesa e crista de gelo
    h = P['Head']
    head3(h, under, hair=None)
    loft(h, [(0, 0.0, 1.44, 0.1, 0.1, 2.4), (0, -0.01, 1.5, 0.13, 0.135, 2.6), (0, -0.01, 1.6, 0.14, 0.15, 2.7),
             (0, 0.0, 1.7, 0.135, 0.145, 2.6), (0, 0.005, 1.77, 0.1, 0.11, 2.4), (0, 0.01, 1.81, 0.0, 0.0)],
         [plateD, plate, plate, plate, plate], n=16)
    cbox(h, (0, -0.152, 1.62), (0.16, 0.012, 0.022), glow, bev=0.004)                    # fresta da viseira
    cbox(h, (0, -0.15, 1.56), (0.025, 0.02, 0.1), trim, bev=0.006)                       # nasal
    for i in range(5):
        h.gem((0, -0.06 + i * 0.05, 1.8 - abs(i - 1.5) * 0.008), 0.025, 0.08 + (0.04 if i in (1, 2) else 0), rime)
    piv = dict(PIV)
    piv['ArmL'] = (0.33, 0, 1.40); piv['ArmR'] = (-0.33, 0, 1.40)
    return finish(name, cat, coll, P, piv=piv)


def build_cavaleiro():
    """Monta o Cavaleiro Hibernal na coleção Monsters, aplica o passe de forma e o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = cavaleiro_hibernal(c)
    finally:
        BIG_SIZE = old
    r.location = (59, 10, 0)
    shape_pass(r)
    midpoly(r, level=0, sharp_deg=70)
    return r.name


# ================================================================ Gigante de Sal (id 26, Dunas de Sal Rubro)
def _crystal_cluster(b, c, n, size, m, seed, up=(0, 0, 1)):
    """Feixe de cristais de sal (prismas hexagonais pontudos) saindo de um ponto, abertos em leque."""
    rnd = random.Random(seed)
    for i in range(n):
        tx = (rnd.random() - 0.5) * 50 + up[0] * 40
        ty = (rnd.random() - 0.5) * 50 + up[1] * 40
        h = size * (0.6 + rnd.random() * 0.8)
        r = size * (0.16 + rnd.random() * 0.08)
        b.tf(loc=(c[0] + (rnd.random() - 0.5) * size * 0.4, c[1] + (rnd.random() - 0.5) * size * 0.4, c[2]), rot=(ty, -tx, rnd.random() * 60))
        loft(b, [(0, 0, -0.02, r, r, 2), (0, 0, h * 0.75, r, r, 2), (0, 0, h, 0.0, 0.0)], m, n=6)
        b.reset()


def gigante_sal(coll, name='GiganteSal', cat='Monsters'):
    """Gigante curvado de arenito vermelho com crostas e feixes de cristal de sal nas costas e nos ombros; braços longos que
    quase arrastam no chão, rosto de pedra entalhada com olhos de sal aceso. Pivôs do golem (Head, ArmL, ArmR, LegL, LegR)."""
    stone = mat('SaltGiantStone', '#8a4c40', rough=0.95)
    stoneD = mat('SaltGiantStoneDark', '#5e3129', rough=0.95)
    stoneL = mat('SaltGiantStoneLight', '#a8685a', rough=0.95)
    salt = mat('SaltCrystal', '#efe6df', rough=0.35)
    saltP = mat('SaltCrystalPink', '#e9bfb4', rough=0.35)
    glow = mat('SaltGlow', '#fff0e0', emit=3.0)
    b = B()
    # tronco corcunda: inclinado para a frente
    loft(b, [(0, 0.05, 0.85, 0.34, 0.26, 2.2), (0, 0.04, 1.05, 0.42, 0.32, 2.2), (0, 0.0, 1.3, 0.55, 0.4, 2.3),
             (0, -0.06, 1.6, 0.66, 0.45, 2.3), (0, -0.1, 1.85, 0.62, 0.42, 2.3), (0, -0.12, 2.02, 0.44, 0.34, 2.2),
             (0, -0.12, 2.1, 0.0, 0.0)], [stoneD, stone, stone, stone, stoneL, stoneL], n=16)
    blob(b, (0, -0.33, 1.55), 0.32, stone, n=12, rings=6, sq=(1.4, 0.45, 0.9))             # peitoral
    blob(b, (0, 0.28, 1.75), 0.38, stone, n=12, rings=6, sq=(1.3, 0.7, 0.9))              # corcunda
    for i, (x, y, z) in enumerate(((0.0, 0.42, 1.9), (-0.32, 0.3, 1.95), (0.3, 0.32, 2.0), (0.1, 0.38, 1.55), (-0.15, 0.4, 1.4))):
        _crystal_cluster(b, (x, y, z), 5, 0.45 if i < 3 else 0.3, salt if i % 2 == 0 else saltP, seed=26 + i, up=(0, 0.6, 1))
    for k in range(10):   # crostas de sal no tronco
        rnd = random.Random(260 + k)
        b.ico(((rnd.random() - 0.5) * 0.9, -0.3 + rnd.random() * 0.5, 1.0 + rnd.random() * 0.8), (0.09, 0.07, 0.06), salt, jit=0.3, seed=k)
    loft(b, [(0, 0, 0.8, 0.38, 0.28, 2.2), (0, 0, 0.88, 0.4, 0.3, 2.2), (0, 0, 0.98, 0.38, 0.28, 2.2)], stoneD)   # cintura

    h = B()
    loft(h, [(0, -0.12, 1.98, 0.16, 0.16, 2.2), (0, -0.36, 2.12, 0.24, 0.22, 2.4), (0, -0.38, 2.26, 0.25, 0.22, 2.5),
             (0, -0.36, 2.38, 0.2, 0.18, 2.4), (0, -0.34, 2.44, 0.0, 0.0)], [stone, stone, stoneL, stoneL], n=14)
    cbox(h, (0, -0.58, 2.32), (0.42, 0.12, 0.08), stoneD, bev=0.03)                        # sobrancelha pesada
    for xs in (-1, 1):
        blob(h, (xs * 0.09, -0.58, 2.24), 0.035, glow, n=8, rings=4, sq=(1.3, 0.5, 0.8))
    cbox(h, (0, -0.56, 2.1), (0.26, 0.1, 0.08), stoneD, bev=0.03)                         # mandíbula
    for x in (-0.08, 0.0, 0.08):
        h.gem((x, -0.61, 2.14), 0.02, 0.05, salt)                                           # dentes de sal
    _crystal_cluster(h, (0, -0.31, 2.42), 4, 0.25, saltP, seed=40)

    parts = [('Head', h, (0, -0.2, 2.1))]   # pescoço projetado para a frente (corcunda)
    for side, pn in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.88 * side
        loft(a, [(x + side * 0.04, -0.06, 0.32, 0.0, 0.0), (x + side * 0.04, -0.06, 0.36, 0.26, 0.26, 2.3),
                 (x + side * 0.03, -0.05, 0.6, 0.3, 0.3, 2.3), (x + side * 0.02, -0.03, 0.8, 0.2, 0.2, 2.2),
                 (x, -0.02, 1.1, 0.22, 0.22, 2.2), (x, 0.0, 1.35, 0.18, 0.18, 2.2), (x, 0.0, 1.6, 0.26, 0.26, 2.2),
                 (x, 0.0, 1.85, 0.3, 0.3, 2.3), (x, 0.0, 2.0, 0.22, 0.22, 2.2), (x, 0.0, 2.06, 0.0, 0.0)],
             [stoneD, stoneD, stone, stone, stone, stone, stoneL, stoneL, stoneL], n=14)
        _crystal_cluster(a, (x + side * 0.05, 0.02, 2.0), 6, 0.4, salt, seed=50 + side, up=(side * 0.4, 0.2, 1))
        for k in range(3):
            blob(a, (x + side * 0.04 + (k - 1) * 0.12, -0.3, 0.42), 0.07, stoneL, n=8, rings=4)   # nós dos dedos
        parts.append((pn, a, (x, 0, 1.9)))
    for side, pn in ((1, 'LegL'), (-1, 'LegR')):
        l = B(); x = 0.32 * side
        loft(l, [(x, -0.04, 0.0, 0.22, 0.3, 2.4), (x, -0.04, 0.16, 0.22, 0.3, 2.4), (x, 0.0, 0.3, 0.2, 0.22, 2.2),
                 (x, 0.0, 0.5, 0.26, 0.26, 2.2), (x, 0.02, 0.72, 0.3, 0.3, 2.2), (x, 0.03, 0.9, 0.28, 0.28, 2.2)],
             [stoneD, stoneD, stone, stone, stone], n=12)
        for k in range(3):
            blob(l, (x + (k - 1) * 0.12, -0.3, 0.07), 0.06, stoneL, n=8, rings=4)
        _crystal_cluster(l, (x + side * 0.15, 0.05, 0.6), 3, 0.18, saltP, seed=70 + side, up=(side * 0.6, 0, 0.6))
        parts.append((pn, l, (x, 0, 0.8)))
    return finish_custom(name, cat, coll, b, parts)


def build_gigante():
    """Monta o Gigante de Sal na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = gigante_sal(c)
    r.location = (63, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


# ================================================================ Serpe de Geada (id 16, Pico da Geada Eterna)
def serpe(coll, name='SerpeGeada', cat='Monsters'):
    """Serpe que paira no vento gelado: corpo longo em S de escamas verde-gelo e ventre claro, cabeça de dragão pequena com
    chifres de gelo, asas curtas de membrana azulada (batem no cliente), espinhos de geada na crista e barbatana de gelo
    na cauda. Hierarquia: Body → Head, WingL, WingR."""
    scale = mat('WyrmScale', '#9fbcc3')
    scaleD = mat('WyrmScaleDark', '#4f6b78')
    belly = mat('WyrmBelly', '#dfeaec')
    memb = mat('WyrmMembrane', '#86b2c6')
    horn = mat('WyrmHorn', '#e8eef0')
    eye = mat('WyrmEyeGlow', '#b8f2ff', emit=3.5)
    frost = mat('WyrmFrostGlow', '#c8f0ff', emit=1.6)
    b = B()
    # espinha em S: do pescoço (frente, alto) até a ponta da cauda (atrás, baixo)
    pts = []
    for i in range(15):
        t = i / 14
        y = -0.35 + t * 2.1
        x = math.sin(t * math.pi * 1.6) * 0.32 * t
        z = 1.55 - t * 0.75 + math.sin(t * math.pi * 2.2) * 0.12
        pts.append((x, y, z))
    for i in range(len(pts) - 1):
        t = i / (len(pts) - 1)
        r0 = 0.17 * (1 - t) ** 0.8 + 0.02
        r1 = 0.17 * (1 - (i + 1) / (len(pts) - 1)) ** 0.8 + 0.02
        b.seg(pts[i], pts[i + 1], r0 * 2, scaleD if i % 3 == 2 else scale, w2=r1 * 2, d=r0 * 1.9, d2=r1 * 1.9)
        blob(b, pts[i + 1], r1 * 1.02, scale, n=10, rings=5)
        blob(b, (pts[i][0], pts[i][1], pts[i][2] - r0 * 0.55), r0 * 0.75, belly, n=10, rings=5, sq=(1.0, 1.2, 0.45))   # ventre
        if i % 2 == 0 and i < 12:
            sp = (pts[i][0], pts[i][1], pts[i][2] + r0 * 0.9)
            b.tf(loc=sp, rot=(25, 0, 0))
            loft(b, [(0, 0, 0, r0 * 0.35, r0 * 0.18, 2), (0, 0, r0 * 1.1, 0.0, 0.0)], frost, n=6)
            b.reset()
    # barbatana de gelo na cauda
    tip = pts[-1]
    b.poly([(tip[0], tip[1] - 0.1, tip[2]), (tip[0], tip[1] + 0.28, tip[2] + 0.2), (tip[0], tip[1] + 0.32, tip[2] - 0.12)], [(0, 1, 2)], frost)
    b.poly([(tip[0], tip[1] - 0.1, tip[2]), (tip[0], tip[1] + 0.28, tip[2] + 0.2), (tip[0], tip[1] + 0.32, tip[2] - 0.12)], [(2, 1, 0)], frost)
    # pescoço subindo para a cabeça
    b.seg((0, -0.35, 1.55), (0, -0.55, 1.78), 0.3, scale, w2=0.22, d=0.28, d2=0.2)
    blob(b, (0, -0.55, 1.78), 0.11, scale, n=10, rings=5)

    h = B()
    h.tf(loc=(0, -0.55, 1.8), rot=(80, 0, 0))   # focinho para a frente (-Y), levemente para baixo
    loft(h, [(0, 0.0, -0.06, 0.0, 0.0), (0, 0.0, -0.03, 0.11, 0.1, 2.2), (0, 0.0, 0.08, 0.13, 0.11, 2.3),
             (0, -0.01, 0.2, 0.1, 0.08, 2.3), (0, -0.02, 0.32, 0.07, 0.055, 2.3), (0, -0.02, 0.38, 0.0, 0.0)],
         [scale, scale, scale, belly, belly], n=14)
    h.reset()
    for xs in (-1, 1):
        blob(h, (xs * 0.075, -0.66, 1.86), 0.022, eye, n=8, rings=4, sq=(1.3, 0.6, 0.7))
        blob(h, (xs * 0.08, -0.65, 1.885), 0.028, scaleD, n=8, rings=4, sq=(1.3, 0.5, 0.35))
        h.tf(loc=(xs * 0.07, -0.56, 1.9), rot=(-55, xs * 20, 0))
        loft(h, [(0, 0, 0, 0.028, 0.028, 2), (0, 0.0, 0.12, 0.018, 0.018, 2), (0, 0.03, 0.24, 0.0, 0.0)], horn, n=8)
        h.reset()
        h.seg((xs * 0.04, -0.86, 1.73), (xs * 0.035, -0.87, 1.69), 0.012, horn, w2=0.002)   # presas
    # asas curtas: braço + três dedos e membrana
    parts = [('Head', h, (0, -0.55, 1.78))]
    for side, pname in ((1, 'WingL'), (-1, 'WingR')):
        w = B()
        sh = (0.12 * side, -0.2, 1.5)
        el = (0.55 * side, -0.05, 1.8)
        fingers = [(1.05 * side, 0.1, 1.65), (0.95 * side, 0.35, 1.35), (0.65 * side, 0.45, 1.25)]
        w.seg(sh, el, 0.06, scaleD, w2=0.045)
        for f in fingers:
            w.seg(el, f, 0.035, scaleD, w2=0.01)
        poly = [sh, el] + fingers + [(0.2 * side, 0.2, 1.3)]
        w.poly(poly, [tuple(range(len(poly)))], memb)
        w.poly(poly, [tuple(reversed(range(len(poly))))], memb)
        w.gem((el[0], el[1], el[2] + 0.04), 0.03, 0.1, frost)
        parts.append((pname, w, sh))
    return finish_custom(name, cat, coll, b, parts)


def build_serpe():
    """Monta a Serpe de Geada na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto e sem subdivisão
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = serpe(c)
    finally:
        BIG_SIZE = old
    r.location = (67, 10, 0)
    midpoly(r, level=0, sharp_deg=60, skip=('WingL', 'WingR'))
    return r.name


# ================================================================ Vigia de Gelo Rubro (id 14, Pico da Geada Eterna)
def vigia_gelo(coll, name='VigiaGeloRubro', cat='Monsters'):
    """Sentinela de gelo antigo com um coração rubro preso no peito: blocos facetados de gelo azul-branco, veios vermelhos
    por dentro, ombros de pedra com neve e punhos como marretas. Pivôs do golem (Head, ArmL, ArmR, LegL, LegR)."""
    ice = mat('RimeIce', '#a9c7d6', rough=0.3)
    iceD = mat('RimeIceDeep', '#6f93a8', rough=0.3)
    snow = mat('RimeSnow', '#eef2f4')
    rock = mat('RimeRock', '#4c4f57', rough=0.95)
    core = mat('RimeCoreGlow', '#ff4a4a', emit=4.0)
    vein = mat('RimeVeinGlow', '#d8394a', emit=1.6)
    b = B()
    b.ico((0, 0.0, 1.55), (0.7, 0.5, 0.6), ice, jit=0.14, seed=141, m2=iceD, share=0.35)       # peito
    b.ico((0, 0.05, 1.0), (0.48, 0.38, 0.36), iceD, jit=0.14, seed=142)                        # ventre
    b.gem((0, -0.42, 1.6), 0.16, 0.34, core)                                                   # coração rubro
    for k in range(7):   # veios saindo do coração
        a = math.radians(k * 51)
        b.seg((math.cos(a) * 0.12, -0.4, 1.6 + math.sin(a) * 0.12),
              (math.cos(a) * 0.42, -0.3, 1.6 + math.sin(a) * 0.38), 0.025, vein, w2=0.008, d=0.02)
    for xs in (-1, 1):   # ombros de pedra com neve
        b.ico((xs * 0.62, 0.0, 2.0), (0.32, 0.32, 0.2), rock, jit=0.15, seed=143 + xs)
        b.ico((xs * 0.62, 0.02, 2.14), (0.3, 0.28, 0.08), snow, jit=0.2, seed=145 + xs)
    _crystal_cluster(b, (0, 0.35, 1.9), 6, 0.5, ice, seed=146, up=(0, 0.5, 1))
    _crystal_cluster(b, (0.3, 0.3, 1.6), 3, 0.3, iceD, seed=147, up=(0.4, 0.5, 0.8))
    _crystal_cluster(b, (-0.3, 0.3, 1.6), 3, 0.3, iceD, seed=148, up=(-0.4, 0.5, 0.8))
    h = B()
    h.ico((0, -0.16, 2.22), (0.26, 0.24, 0.22), ice, jit=0.12, seed=149, m2=iceD)
    h.box((0, -0.36, 2.28), (0.34, 0.1, 0.07), rock, top=(0.9, 1))
    for x in (-0.09, 0.09):
        h.box((x, -0.39, 2.2), (0.08, 0.03, 0.04), core)
    _crystal_cluster(h, (0, -0.1, 2.36), 5, 0.3, ice, seed=150, up=(0, 0.3, 1))
    parts = [('Head', h, (0, -0.12, 2.1))]
    for side, pn in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.88 * side
        a.ico((x, 0, 1.6), (0.28, 0.28, 0.4), ice, jit=0.15, seed=151 + side, m2=iceD)
        a.ico((x + side * 0.03, -0.03, 1.02), (0.3, 0.3, 0.34), iceD, jit=0.15, seed=153 + side)
        a.ico((x + side * 0.04, -0.06, 0.55), (0.38, 0.38, 0.32), ice, jit=0.18, seed=155 + side, m2=snow)   # punho
        a.seg((x + side * 0.2, -0.2, 1.3), (x + side * 0.1, -0.25, 0.9), 0.03, vein, d=0.03)
        _crystal_cluster(a, (x + side * 0.15, 0.05, 0.75), 3, 0.25, ice, seed=157 + side, up=(side * 0.6, 0.2, 0.4))
        parts.append((pn, a, (x, 0, 1.9)))
    for side, pn in ((1, 'LegL'), (-1, 'LegR')):
        l = B(); x = 0.32 * side
        l.ico((x, 0, 0.55), (0.25, 0.27, 0.32), iceD, jit=0.15, seed=160 + side)
        l.box((x, -0.06, 0.13), (0.4, 0.5, 0.26), rock, top=(0.8, 0.75))
        l.ico((x, -0.06, 0.28), (0.24, 0.28, 0.06), snow, jit=0.2, seed=162 + side)
        parts.append((pn, l, (x, 0, 0.8)))
    return finish_custom(name, cat, coll, b, parts)


def build_vigia():
    """Monta o Vigia de Gelo Rubro (facetado de propósito: gelo lascado) e devolve o nome."""
    c = collection('Monsters')
    r = vigia_gelo(c)
    r.location = (71, 10, 0)
    midpoly(r, level=0, sharp_deg=35)
    return r.name


# ================================================================ Ossada Congelada (id 15)
def ossada_congelada(coll, name='OssadaCongelada', cat='Monsters'):
    """Esqueleto de um explorador que morreu no gelo: ossos amarelados com crosta de gelo, costelas presas numa couraça de
    gelo, trapos de pele congelados, olhos de luz fria e uma picareta de gelo velha. Pivôs humanos (Head, braços, pernas)."""
    bone = mat('FrozenBone', '#d6ccb4')
    boneD = mat('FrozenBoneDark', '#a89c84')
    ice = mat('FrozenCrust', '#bcd9e6', rough=0.3)
    rag = mat('FrozenRag', '#5a5450')
    fur = mat('FrozenFurCape', '#8a8079')
    eye = mat('FrozenEyeGlow', '#9fe8ff', emit=4.0)
    iron = mat('FrozenPickIron', '#5e646b', rough=0.5, metal=0.6)
    wood = mat('Wood', '#6b4a2e')
    P = hparts(1.0)
    b = P['Body']
    # coluna, pelve e costelas
    for k in range(7):
        z = 0.98 + k * 0.065
        blob(b, (0, 0.06, z), 0.032, boneD if k % 2 else bone, n=8, rings=4, sq=(1.0, 0.9, 0.7))
    loft(b, [(0, 0.0, 0.88, 0.0, 0.0), (0, 0.0, 0.9, 0.15, 0.1, 2.2), (0, 0.01, 0.98, 0.17, 0.1, 2.3), (0, 0.02, 1.02, 0.1, 0.07, 2.1)], bone, n=12)
    for k in range(5):
        z = 1.12 + k * 0.06
        r = 0.15 + 0.03 * math.sin(k / 4 * math.pi)
        loft(b, [(0, 0.0, z - 0.012, r, r * 0.68, 2.1), (0, 0.0, z + 0.012, r, r * 0.68, 2.1)], bone, n=14, arc=(-150, 150))
    loft(b, [(0, -0.02, 1.38, 0.2, 0.1, 2.4), (0, -0.01, 1.41, 0.2, 0.1, 2.4)], boneD, n=12)              # clavículas
    # couraça de gelo presa nas costelas
    b.ico((0.05, -0.08, 1.22), (0.12, 0.06, 0.14), ice, jit=0.25, seed=151)
    b.ico((-0.07, -0.07, 1.3), (0.08, 0.05, 0.08), ice, jit=0.25, seed=152)
    # manto de pele rasgado nos ombros
    loft(b, [(0, 0.1, 0.78, 0.3, 0.2, 2.2), (0, 0.07, 1.0, 0.25, 0.17, 2.3), (0, 0.04, 1.22, 0.22, 0.15, 2.4), (0, 0.02, 1.42, 0.2, 0.13, 2.5)], fur, arc=(130, 230))
    for k in range(6):   # tiras rasgadas na barra do manto, com gelo na ponta
        t = (k - 2.5) / 2.5
        x, y = 0.26 * t, 0.1 + 0.2 * (1 - t * t) ** 0.5
        z1 = 0.62 - 0.08 * ((k * 7) % 3) / 2
        b.seg((x, y, 0.82), (x * 1.08, y + 0.03, z1), 0.05, fur, w2=0.015, d=0.02)
        b.seg((x * 1.08, y + 0.03, z1 + 0.02), (x * 1.08, y + 0.035, z1 - 0.07), 0.012, ice, w2=0.002)
    loft(b, [(0, 0.0, 1.38, 0.18, 0.12, 2.3), (0, 0.0, 1.44, 0.16, 0.11, 2.3), (0, 0.0, 1.48, 0.1, 0.08, 2.2)], fur, arc=(60, 300))
    # trapo na cintura
    loft(b, [(0, 0.0, 0.7, 0.2, 0.15, 2.4), (0, 0.0, 0.84, 0.18, 0.13, 2.4), (0, 0.0, 0.94, 0.16, 0.11, 2.4)], rag, arc=(-80, 80))
    rnd = random.Random(15)
    for k in range(5):   # pingentes de gelo nos trapos
        x = -0.14 + k * 0.07
        b.seg((x, -0.14, 0.72), (x, -0.145, 0.6 - rnd.random() * 0.06), 0.02, ice, w2=0.003)
    # braços: osso, articulação e mão em garra
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.29 * side
        blob(a, (x, 0, 1.38), 0.05, bone, n=10, rings=5)
        a.seg((x, 0, 1.36), (x, 0.0, 1.07), 0.04, bone, w2=0.03)
        blob(a, (x, 0, 1.06), 0.035, boneD, n=8, rings=4)
        a.seg((x, 0, 1.05), (x, -0.02, 0.8), 0.032, bone, w2=0.025)
        a.seg((x - side * 0.012, 0, 1.05), (x - side * 0.014, -0.02, 0.8), 0.02, boneD, w2=0.016)
        blob(a, (x, -0.02, 0.78), 0.03, bone, n=8, rings=4)
        for k in (-1, 0, 1):
            a.seg((x + k * 0.016, -0.02, 0.77), (x + k * 0.02, -0.05, 0.68), 0.012, bone, w2=0.006)
        a.ico((x + side * 0.03, 0.0, 1.22), (0.05, 0.05, 0.08), ice, jit=0.3, seed=153 + side)
        a.ico((x + side * 0.02, 0.01, 1.43), (0.08, 0.07, 0.05), ice, jit=0.3, seed=161 + side)   # ombreira de gelo
        for k in range(3):
            a.seg((x + side * (0.01 + k * 0.03), 0.01 - k * 0.015, 1.45), (x + side * (0.05 + k * 0.06), 0.02, 1.56 - k * 0.025), 0.022, ice, w2=0.003)
    # picareta de gelo na mão direita
    a = P['ArmR']
    a.seg((-0.29, -0.04, 0.9), (-0.29, -0.06, 0.4), 0.03, wood, d=0.03)
    a.seg((-0.29, -0.06, 0.92), (-0.29, -0.3, 0.86), 0.04, iron, w2=0.008, d=0.03)
    a.seg((-0.29, -0.06, 0.92), (-0.29, 0.14, 0.9), 0.035, iron, w2=0.02, d=0.03)
    # pernas
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.11 * side
        blob(l, (x, 0, 0.9), 0.05, bone, n=10, rings=5)
        l.seg((x, 0, 0.88), (x, -0.01, 0.52), 0.045, bone, w2=0.035)
        blob(l, (x, -0.03, 0.5), 0.04, boneD, n=8, rings=4)
        l.seg((x, -0.01, 0.48), (x, 0.0, 0.1), 0.035, bone, w2=0.028)
        l.seg((x - side * 0.015, 0.0, 0.48), (x - side * 0.015, 0.0, 0.1), 0.02, boneD, w2=0.016)
        loft(l, [(x, 0.0, 0.02, 0.05, 0.06, 2.4), (x, 0.0, 0.2, 0.06, 0.07, 2.4), (x, 0.0, 0.26, 0.055, 0.065, 2.4)], fur, n=10)   # bota de pele
        l.box((x, -0.06, 0.03), (0.1, 0.18, 0.06), fur)
        l.ico((x, 0.0, 0.27), (0.06, 0.06, 0.03), ice, jit=0.3, seed=157 + side)
    # crânio
    h = P['Head']
    h.seg((0, 0.02, 1.42), (0, 0.02, 1.5), 0.03, boneD)
    loft(h, [(0, 0.0, 1.5, 0.0, 0.0), (0, -0.02, 1.51, 0.06, 0.06, 2.2), (0, -0.03, 1.56, 0.09, 0.1, 2.2),
             (0, 0.0, 1.66, 0.11, 0.12, 2.2), (0, 0.01, 1.74, 0.09, 0.1, 2.2), (0, 0.01, 1.78, 0.0, 0.0)], bone, n=14)
    for xs in (-1, 1):
        blob(h, (xs * 0.045, -0.1, 1.635), 0.028, rag, n=8, rings=4, sq=(1.0, 0.5, 1.0))   # órbitas
        blob(h, (xs * 0.045, -0.11, 1.635), 0.013, eye, n=8, rings=4)
    for xs in (-1, 1):
        blob(h, (xs * 0.075, -0.06, 1.6), 0.03, bone, n=8, rings=4, sq=(1.0, 1.2, 0.8))      # maçãs do rosto
    loft(h, [(0, -0.04, 1.49, 0.06, 0.05, 2.2), (0, -0.05, 1.52, 0.075, 0.06, 2.3), (0, -0.04, 1.55, 0.08, 0.06, 2.3)], boneD, n=12, arc=(-110, 110))   # mandíbula caída
    blob(h, (0, -0.105, 1.6), 0.016, rag, n=6, rings=3, sq=(1.0, 0.6, 1.3))              # nariz vazio
    for k in range(5):
        h.box((-0.04 + k * 0.02, -0.095, 1.545), (0.014, 0.012, 0.024), bone)              # dentes
    h.ico((0.02, 0.02, 1.76), (0.09, 0.09, 0.04), ice, jit=0.3, seed=159)
    for k in range(3):
        h.seg((-0.05 + k * 0.05, 0.02, 1.77), (-0.06 + k * 0.06, 0.04, 1.86), 0.02, ice, w2=0.003)
    return finish(name, cat, coll, P)


def build_ossada_congelada():
    """Monta a Ossada Congelada na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = ossada_congelada(c)
    finally:
        BIG_SIZE = old
    r.location = (75, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


# ================================================================ Eremita da Geada (id 23, Pico da Geada Eterna)
def eremita_geada(coll, name='EremitaGeada', cat='Monsters'):
    """Velho que se recolheu no pico e foi tomado pela geada: corcunda num manto de lã grossa com pele branca nos ombros,
    capuz fundo com franja de pingentes, barba longa que virou gelo, pele azul-pálida, olhos de luz fria, um orbe de geada
    na mão esquerda e um cajado torto com cristal preso por raízes na direita. Pivôs humanos (corcunda: cabeça baixa)."""
    robe = mat('HermitRobe', '#3f4a5a')
    robeD = mat('HermitRobeDark', '#2c3441')
    pelt = mat('HermitPelt', '#d9dcd6')
    peltD = mat('HermitPeltShade', '#aeb2ad')
    skin = mat('HermitSkin', '#9fb4c4')
    hair = mat('HermitBeard', '#e6eef2')
    ice = mat('HermitIce', '#bfe0ee', rough=0.3)
    rope = mat('HermitRope', '#8a7457')
    wood = mat('HermitStaff', '#4e3a2a')
    eye = mat('HermitEyeGlow', '#a6f0ff', emit=4.0)
    orb = mat('HermitOrbGlow', '#7fdcff', emit=5.0)
    P = hparts(1.0)
    b = P['Body']
    # manto até o chão, com corcunda (o peito avança, as costas sobem)
    loft(b, [(0, 0.02, 0.0, 0.36, 0.32, 2.3), (0, 0.02, 0.3, 0.32, 0.28, 2.3), (0, 0.01, 0.62, 0.26, 0.22, 2.3),
             (0, 0.0, 0.86, 0.22, 0.19, 2.3), (0, 0.02, 1.08, 0.24, 0.21, 2.3), (0, 0.06, 1.24, 0.24, 0.22, 2.3),
             (0, 0.04, 1.34, 0.19, 0.17, 2.3), (0, 0.0, 1.38, 0.08, 0.07, 2.2)],
         [robeD, robe, robe, robe, robe, robe, robe], n=16)
    rnd = random.Random(23)
    for k in range(9):   # barra rasgada e congelada, com pingentes
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 9
        x, y = math.cos(a) * 0.36, 0.02 + math.sin(a) * 0.32
        b.ico((x, y, 0.06), (0.07, 0.07, 0.05), ice, jit=0.35, seed=230 + k)
        b.seg((x * 1.02, y * 1.02, 0.1), (x * 1.04, y * 1.04, 0.0), 0.02, ice, w2=0.004)
        b.seg((x * 0.96, y * 0.96, 0.32), (x * 1.0, y * 1.0, 0.12 + rnd.random() * 0.06), 0.03, robeD, w2=0.012, d=0.012)
    # pele branca sobre os ombros, com a corcunda marcada e a barra caindo mais nas costas
    loft(b, [(0, 0.08, 1.0, 0.27, 0.27, 2.0), (0, 0.07, 1.12, 0.3, 0.28, 2.0), (0, 0.07, 1.25, 0.3, 0.27, 2.0),
             (0, 0.05, 1.34, 0.25, 0.21, 2.0), (0, 0.02, 1.4, 0.15, 0.12, 2.0), (0, 0.01, 1.42, 0.0, 0.0)],
         [peltD, pelt, pelt, pelt, pelt], n=18)
    for k in range(14):  # mechas da pele, mais longas atrás
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 14
        ca, sa = math.cos(a), math.sin(a)
        z0 = 1.08 - 0.08 * max(0.0, sa)
        r0x, r0y = 0.28, 0.27
        b.seg((ca * r0x, 0.08 + sa * r0y, z0 + 0.04), (ca * (r0x + 0.03), 0.08 + sa * (r0y + 0.03), z0 - 0.1 - 0.04 * (k % 3)),
              0.07, pelt if k % 2 else peltD, w2=0.012, d=0.03)
    # corda na cintura com amuletos e bolsa
    loft(b, [(0, 0.0, 0.83, 0.225, 0.195, 2.3), (0, 0.0, 0.87, 0.225, 0.195, 2.3)], rope, n=16)
    b.seg((0.05, -0.19, 0.84), (0.07, -0.2, 0.62), 0.012, rope)
    b.gem((0.07, -0.21, 0.6), 0.03, 0.05, ice)
    b.seg((-0.06, -0.19, 0.84), (-0.08, -0.2, 0.7), 0.012, rope)
    blob(b, (-0.08, -0.2, 0.68), 0.025, peltD, n=8, rings=4, sq=(1.0, 0.7, 1.2))
    loft(b, [(0.2, -0.04, 0.62, 0.0, 0.0), (0.2, -0.04, 0.64, 0.07, 0.05, 2.6), (0.21, -0.04, 0.78, 0.08, 0.055, 2.6),
             (0.2, -0.04, 0.82, 0.05, 0.035, 2.6)], rope, n=10)                                     # bolsa
    # braços em mangas largas, mãos azuladas de dedos longos
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.27 * side
        loft(a, [(x, 0.0, 1.38, 0.08, 0.08, 2.0), (x * 1.04, -0.03, 1.12, 0.09, 0.09, 2.0), (x * 1.06, -0.07, 0.9, 0.12, 0.11, 2.0),
                 (x * 1.07, -0.09, 0.82, 0.13, 0.12, 2.0)], robe, n=14, caps=False)
        loft(a, [(x * 1.07, -0.09, 0.82, 0.13, 0.12, 2.2), (x * 1.07, -0.09, 0.81, 0.11, 0.1, 2.2),
                 (x * 1.07, -0.09, 0.86, 0.05, 0.05, 2.2)], robeD, n=12, caps=False)                   # forro da manga
        a.seg((x * 1.07, -0.09, 0.86), (x * 1.07, -0.11, 0.74), 0.035, skin, w2=0.03)
        blob(a, (x * 1.07, -0.12, 0.72), 0.035, skin, n=8, rings=4, sq=(0.8, 1.0, 1.1))
        for f in (-1, 0, 1):
            a.seg((x * 1.07 + f * 0.017, -0.13, 0.7), (x * 1.07 + f * 0.022, -0.16, 0.6), 0.011, skin, w2=0.005)
        a.ico((x * 1.0, 0.02, 1.38), (0.08, 0.07, 0.04), ice, jit=0.3, seed=240 + side)      # geada nos ombros
    # orbe de geada na mão esquerda, com lascas em volta
    a = P['ArmL']
    blob(a, (0.29, -0.2, 0.66), 0.065, orb, n=10, rings=6)
    for k in range(5):
        t = 2 * math.pi * k / 5
        a.gem((0.29 + math.cos(t) * 0.1, -0.2 + math.sin(t) * 0.1, 0.66 + 0.03 * math.sin(3 * t)), 0.018, 0.04, ice)
    # cajado torto com cristal preso por raízes
    a = P['ArmR']
    pts = [(-0.3, -0.16, 0.0), (-0.29, -0.15, 0.5), (-0.3, -0.13, 0.98), (-0.27, -0.14, 1.42), (-0.31, -0.15, 1.78)]
    for k in range(len(pts) - 1):
        a.seg(pts[k], pts[k + 1], 0.04 - k * 0.004, wood)
    for k in range(4):
        t = 2 * math.pi * k / 4 + 0.4
        a.seg((-0.31, -0.15, 1.76), (-0.31 + math.cos(t) * 0.09, -0.15 + math.sin(t) * 0.09, 1.92), 0.018, wood, w2=0.006)
    a.gem((-0.31, -0.15, 1.92), 0.075, 0.16, orb)
    for k in range(4):
        a.seg((-0.31 + 0.03 * (k - 1.5), -0.15, 1.72), (-0.31 + 0.035 * (k - 1.5), -0.15, 1.6 - 0.03 * (k % 2)), 0.014, ice, w2=0.003)
    # pés: botas de pele aparecendo sob o manto
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.11 * side
        loft(l, [(x, -0.06, 0.0, 0.07, 0.11, 2.4), (x, -0.06, 0.06, 0.07, 0.11, 2.4), (x, -0.03, 0.14, 0.06, 0.08, 2.4),
                 (x, 0.0, 0.3, 0.06, 0.07, 2.4)], peltD, n=10)
    # cabeça baixa e projetada: rosto azulado, nariz longo, barba de gelo
    h = P['Head']
    blob(h, (0, -0.1, 1.42), 0.1, skin, n=12, rings=7, sq=(0.9, 1.0, 1.15))
    h.seg((0, -0.19, 1.45), (0, -0.25, 1.38), 0.03, skin, w2=0.012)                         # nariz
    for xs in (-1, 1):
        blob(h, (xs * 0.04, -0.185, 1.465), 0.014, eye, n=8, rings=4)
        h.seg((xs * 0.02, -0.19, 1.49), (xs * 0.075, -0.18, 1.5), 0.016, hair, w2=0.008)     # sobrancelhas
    loft(h, [(0, -0.16, 1.4, 0.08, 0.05, 2.2), (0, -0.2, 1.3, 0.09, 0.05, 2.2), (0, -0.22, 1.12, 0.06, 0.04, 2.2),
             (0, -0.23, 0.98, 0.0, 0.0)], hair, n=12)                                         # barba
    for k in range(5):
        x = -0.06 + k * 0.03
        h.seg((x, -0.22, 1.2), (x * 1.2, -0.25, 0.92 - 0.06 * (k % 2)), 0.016, ice, w2=0.003)
    # capuz fundo, aberto na frente, com pingentes na borda e geada no topo
    loft(h, [(0, -0.02, 1.26, 0.17, 0.17, 2.3), (0, -0.07, 1.42, 0.16, 0.17, 2.3), (0, -0.06, 1.56, 0.14, 0.15, 2.2),
             (0, 0.0, 1.64, 0.08, 0.1, 2.2), (0, 0.06, 1.66, 0.0, 0.0)], robe, n=16, arc=(38, 322))
    loft(h, [(0, -0.03, 1.26, 0.155, 0.155, 2.3), (0, -0.08, 1.42, 0.145, 0.155, 2.3), (0, -0.07, 1.55, 0.125, 0.135, 2.2)],
         robeD, n=16, arc=(40, 320))
    for k in range(7):
        t = (k - 3) / 3
        x = 0.15 * math.sin(t * 1.1)
        z = 1.58 - 0.28 * abs(t) ** 1.4
        h.seg((x, -0.2 + 0.05 * abs(t), z), (x * 1.05, -0.21 + 0.05 * abs(t), z - 0.07 - 0.03 * (k % 2)), 0.014, ice, w2=0.003)
    h.ico((0, -0.02, 1.62), (0.11, 0.12, 0.05), ice, jit=0.3, seed=250)
    return finish(name, cat, coll, P, piv={'Head': (0, -0.06, 1.38), 'ArmL': (0.27, 0, 1.36), 'ArmR': (-0.27, 0, 1.36),
                                         'LegL': (0.11, 0, 0.3), 'LegR': (-0.11, 0, 0.3)})


def build_eremita():
    """Monta o Eremita da Geada na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = eremita_geada(c)
    finally:
        BIG_SIZE = old
    r.location = (78, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


# ================================================================ Brutamontes do Pico (id 22, Pico da Geada Eterna)
def _shag(b, c, r, z, n, length, m1, m2, seed, y0=0.0, arc=(0, 360), w=0.09):
    """Coroa de mechas de pelo caindo de um anel elíptico (cx, cy+y0, z) com raios r = (rx, ry)."""
    rnd = random.Random(seed)
    for k in range(n):
        a = math.radians(arc[0] + (arc[1] - arc[0]) * (k + 0.5) / n) - math.pi / 2
        ca, sa = math.cos(a), math.sin(a)
        x0, y1 = c[0] + ca * r[0], c[1] + y0 + sa * r[1]
        L = length * (0.75 + 0.5 * rnd.random())
        b.seg((x0, y1, z + 0.05), (x0 + ca * 0.05, y1 + sa * 0.05, z - L), w, m1 if k % 2 else m2, w2=w * 0.2, d=w * 0.55)


def brutamontes(coll, name='BrutamontesPico', cat='Monsters'):
    """Bruto peludo das encostas: corcunda enorme de pelo cinza-neve emaranhado, peito e rosto de pele cinza-azulada, chifres
    curvos de carneiro com gelo, presas, braços longos que quase tocam o chão e um tronco congelado como clava, amarrado
    com corda. Colar de dentes. Pivôs do golem (Head, ArmL, ArmR, LegL, LegR)."""
    fur = mat('BruteFur', '#a8a49a')
    furD = mat('BruteFurDark', '#787469')
    skin = mat('BruteSkin', '#5a6774')
    skinD = mat('BruteSkinDark', '#434d58')
    horn = mat('BruteHorn', '#cbbf9f')
    ice = mat('BruteIce', '#c4e2ee', rough=0.3)
    fang = mat('Fang', '#e8e2d0')
    eye = mat('BruteEyeGlow', '#ffd36a', emit=3.5)
    wood = mat('BruteClubWood', '#5a4632')
    rope = mat('BruteRope', '#8a7457')
    b = B()
    # tronco: quadril estreito, barriga, ombros largos e corcunda alta
    loft(b, [(0, 0.04, 0.72, 0.0, 0.0), (0, 0.04, 0.75, 0.4, 0.34, 2.1), (0, 0.02, 1.05, 0.5, 0.42, 2.1),
             (0, 0.0, 1.38, 0.6, 0.48, 2.1), (0, 0.06, 1.72, 0.74, 0.56, 2.1), (0, 0.14, 2.0, 0.62, 0.5, 2.1),
             (0, 0.2, 2.22, 0.36, 0.34, 2.1), (0, 0.18, 2.3, 0.0, 0.0)], [furD, furD, fur, fur, fur, fur, fur], n=18)
    # peito e barriga de pele à mostra
    loft(b, [(0, -0.3, 0.98, 0.0, 0.0), (0, -0.33, 1.02, 0.3, 0.14, 2.0), (0, -0.4, 1.3, 0.4, 0.16, 2.0), (0, -0.42, 1.6, 0.48, 0.18, 2.0),
             (0, -0.4, 1.86, 0.42, 0.16, 2.0), (0, -0.36, 1.96, 0.0, 0.0)], [skinD, skinD, skin, skin, skin], n=16)
    # mechas: barra do quadril, cintura e a corcunda
    _shag(b, (0, 0.04), (0.42, 0.36), 0.86, 16, 0.3, fur, furD, 221)
    _shag(b, (0, 0.06), (0.62, 0.5), 1.5, 14, 0.36, fur, furD, 222, arc=(55, 305), w=0.11)
    _shag(b, (0, 0.14), (0.6, 0.48), 2.02, 12, 0.42, fur, furD, 223, arc=(70, 290), w=0.12)
    for k, (x, z) in enumerate(((-0.25, 2.15), (0.05, 2.25), (0.3, 2.1), (-0.05, 1.95))):   # gelo preso no pelo das costas
        b.ico((x, 0.45, z), (0.12, 0.1, 0.09), ice, jit=0.3, seed=224 + k)
    # colar de dentes
    loft(b, [(0, -0.02, 1.98, 0.42, 0.36, 2.1), (0, -0.02, 2.02, 0.42, 0.36, 2.1)], rope, n=16)
    for k in range(7):
        a = math.radians(-60 + k * 20) - math.pi / 2
        b.seg((math.cos(a) * 0.42, -0.02 + math.sin(a) * 0.36, 1.98), (math.cos(a) * 0.43, -0.02 + math.sin(a) * 0.38, 1.88),
              0.03, fang, w2=0.006)
    # cabeça baixa à frente dos ombros
    h = B()
    blob(h, (0, -0.4, 2.14), 0.25, skin, n=14, rings=8, sq=(1.0, 1.0, 0.9))
    loft(h, [(0, -0.46, 1.9, 0.16, 0.1, 2.3), (0, -0.56, 1.94, 0.2, 0.12, 2.3), (0, -0.6, 2.02, 0.19, 0.11, 2.3),
             (0, -0.54, 2.08, 0.15, 0.1, 2.3)], skinD, n=14)                                        # mandíbula larga
    for xs in (-1, 1):
        h.seg((xs * 0.11, -0.63, 1.98), (xs * 0.13, -0.65, 2.14), 0.04, fang, w2=0.008)          # presas para cima
        blob(h, (xs * 0.09, -0.6, 2.22), 0.032, eye, n=8, rings=4)
        h.seg((xs * 0.03, -0.6, 2.28), (xs * 0.17, -0.57, 2.26), 0.05, skinD, w2=0.025)            # sobrolho
        # chifre curvo de carneiro: espiral para trás e para baixo
        pts = []
        for i in range(9):
            t = i / 8.0
            ang = t * 1.7 * math.pi
            rr = 0.24 * (1 - 0.35 * t)
            pts.append((xs * (0.2 + 0.16 * t), -0.36 + rr * math.sin(ang) * 0.9, 2.28 + rr * math.cos(ang) - 0.12 * t))
        for i in range(8):
            h.seg(pts[i], pts[i + 1], 0.1 * (1 - i / 9) + 0.02, horn)
        h.ico((pts[3][0], pts[3][1], pts[3][2] + 0.04), (0.06, 0.05, 0.03), ice, jit=0.3, seed=230 + xs)
    _shag(h, (0, -0.32), (0.22, 0.2), 2.36, 9, 0.22, fur, furD, 232, arc=(90, 270), w=0.08)          # juba atrás da cabeça
    parts = [('Head', h, (0, -0.12, 2.1))]
    # braços longos de pelo, antebraço e mão de pele, nós dos dedos no chão
    for side, pn in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.86 * side
        blob(a, (x * 0.97, 0.02, 1.98), 0.3, fur, n=14, rings=8, sq=(1.0, 1.0, 0.85))                  # ombro de pelo
        loft(a, [(x, 0, 2.0, 0.0, 0.0), (x, 0, 1.96, 0.24, 0.24, 2.0), (x * 1.02, -0.02, 1.62, 0.22, 0.22, 2.0),
                 (x * 1.04, -0.05, 1.32, 0.15, 0.15, 2.0), (x * 1.05, -0.07, 1.14, 0.18, 0.18, 2.0)], fur, n=14)
        _shag(a, (x * 1.04, -0.06), (0.2, 0.2), 1.25, 10, 0.2, fur, furD, 240 + side, w=0.07)
        loft(a, [(x * 1.05, -0.07, 1.15, 0.15, 0.15, 2.0), (x * 1.06, -0.1, 0.85, 0.2, 0.19, 2.0), (x * 1.06, -0.12, 0.55, 0.13, 0.13, 2.0),
                 (x * 1.06, -0.13, 0.5, 0.0, 0.0)], skin, n=12)
        blob(a, (x * 1.06, -0.15, 0.4), 0.17, skinD, n=12, rings=7, sq=(1.0, 1.15, 0.85))           # mão fechada
        for f in range(4):
            a.seg((x * 1.06 + (f - 1.5) * 0.07, -0.27, 0.36), (x * 1.06 + (f - 1.5) * 0.075, -0.3, 0.28), 0.045, skinD, w2=0.03)
        parts.append((pn, a, (x, 0, 1.9)))
    # clava: tronco congelado amarrado na mão direita, apoiado no ombro
    a = parts[-1][1]
    loft(a, [(-0.92, -0.3, 0.35, 0.07, 0.07, 2.1), (-0.92, -0.32, 0.25, 0.06, 0.06, 2.1)], wood, n=10)
    tr = [(-0.92, -0.3, 0.4), (-0.95, -0.25, 0.9), (-1.02, -0.15, 1.5), (-1.08, -0.05, 2.05)]
    for i in range(3):
        a.seg(tr[i], tr[i + 1], 0.08 + i * 0.035, wood)
    a.ico((-1.08, -0.05, 2.1), (0.2, 0.2, 0.18), wood, jit=0.2, seed=245)
    for k in range(5):
        t = 2 * math.pi * k / 5
        a.ico((-1.08 + math.cos(t) * 0.16, -0.05 + math.sin(t) * 0.16, 2.0 + 0.08 * (k % 2)), (0.08, 0.08, 0.12), ice, jit=0.3,
              seed=246 + k)
    loft(a, [(-0.93, -0.27, 0.58, 0.1, 0.1, 2.1), (-0.93, -0.27, 0.64, 0.1, 0.1, 2.1)], rope, n=10)
    # pernas curtas e grossas, pés largos de pele
    for side, pn in ((1, 'LegL'), (-1, 'LegR')):
        l = B(); x = 0.32 * side
        loft(l, [(x, 0, 0.92, 0.0, 0.0), (x, 0, 0.88, 0.24, 0.24, 2.1), (x, -0.02, 0.55, 0.22, 0.22, 2.1), (x, -0.02, 0.3, 0.17, 0.17, 2.1)],
             fur, n=14)
        _shag(l, (x, -0.02), (0.2, 0.2), 0.42, 9, 0.16, fur, furD, 250 + side, w=0.07)
        loft(l, [(x, -0.08, 0.0, 0.2, 0.28, 2.4), (x, -0.08, 0.1, 0.2, 0.28, 2.4), (x, -0.03, 0.24, 0.16, 0.18, 2.2),
                 (x, -0.02, 0.32, 0.0, 0.0)], skinD, n=12)
        for f in (-1, 0, 1):
            l.seg((x + f * 0.08, -0.32, 0.06), (x + f * 0.09, -0.4, 0.03), 0.04, horn, w2=0.015)
        parts.append((pn, l, (x, 0, 0.8)))
    return finish_custom(name, cat, coll, b, parts)


def build_brutamontes():
    """Monta o Brutamontes do Pico na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = brutamontes(c)
    finally:
        BIG_SIZE = old
    r.location = (82, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


# ================================================================ Rainha da Geada Eterna (id 56, chefe do Pico da Geada Eterna)
def rainha_geada(coll, name='RainhaGeada', cat='Monsters'):
    """Chefe que flutua: vestido de gelo azul-escuro que se desfaz em lascas na barra, corpete justo, gola alta de cristal
    aberta em leque atrás da cabeça, cabelo branco congelado caindo para trás, olhos de luz fria e a peça marcante: uma coroa
    alta de gelo com uma ponta partida. Garras de gelo nas mãos e três lascas que orbitam (Orb0..2). Rig do espectro (Hover)."""
    gown = mat('QueenGown', '#2f3b58')
    gownL = mat('QueenGownLight', '#4f6890')
    skin = mat('QueenSkin', '#c6d7e3')
    hair = mat('QueenHair', '#e8f2f8')
    ice = mat('QueenIce', '#bfe4f3', rough=0.25)
    iceD = mat('QueenIceDeep', '#7fb2cc', rough=0.25)
    glow = mat('QueenGlow', '#8fe9ff', emit=4.5)
    eye = mat('QueenEyeGlow', '#d8fbff', emit=5.0)
    b = B()
    # vestido: da barra (que flutua acima do chão) até a cintura
    loft(b, [(0, 0.04, 0.4, 0.52, 0.48, 2.0), (0, 0.03, 0.62, 0.44, 0.4, 2.0), (0, 0.02, 0.92, 0.3, 0.27, 2.0),
             (0, 0.0, 1.2, 0.18, 0.15, 2.0), (0, 0.0, 1.26, 0.16, 0.13, 2.0)], [gownL, gown, gown, gown], n=20, caps=False)
    loft(b, [(0, 0.04, 0.4, 0.52, 0.48, 2.0), (0, 0.04, 0.42, 0.3, 0.28, 2.0), (0, 0.04, 0.5, 0.0, 0.0)], iceD, n=20, caps=False)
    rnd = random.Random(56)
    for k in range(16):  # a barra vira lascas de gelo penduradas
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 16
        ca, sa = math.cos(a), math.sin(a)
        L = 0.18 + 0.2 * rnd.random() + (0.12 if sa > 0.3 else 0.0)
        b.seg((ca * 0.5, 0.04 + sa * 0.46, 0.46), (ca * 0.56, 0.04 + sa * 0.52, 0.4 - L), 0.07, ice if k % 2 else iceD, w2=0.006, d=0.035)
    for k in range(6):   # faixas claras descendo do corpete
        a = -math.pi / 2 + math.radians(-50 + k * 20)
        b.seg((math.cos(a) * 0.17, math.sin(a) * 0.14, 1.2), (math.cos(a) * 0.47, 0.04 + math.sin(a) * 0.43, 0.48), 0.035, gownL, w2=0.05, d=0.012)
    # corpete e ombros
    loft(b, [(0, 0.0, 1.24, 0.16, 0.13, 2.0), (0, 0.0, 1.4, 0.15, 0.12, 2.0), (0, -0.01, 1.56, 0.2, 0.14, 2.0),
             (0, 0.0, 1.7, 0.22, 0.13, 2.0), (0, 0.0, 1.76, 0.12, 0.09, 2.0), (0, 0.0, 1.8, 0.0, 0.0)], [gown, gown, gownL, skin, skin], n=18)
    b.gem((0, -0.15, 1.5), 0.045, 0.12, glow)                                                   # joia no peito
    for xs in (-1, 1):
        b.seg((xs * 0.04, -0.14, 1.46), (xs * 0.14, -0.1, 1.62), 0.02, ice, w2=0.008)
    # gola alta de cristal aberta atrás da cabeça (leque)
    for k in range(9):
        t = (k - 4) / 4.0
        ang = t * 1.35
        x0, y0 = math.sin(ang) * 0.16, 0.06 + math.cos(ang) * 0.08
        L = 0.42 - 0.16 * abs(t)
        b.seg((x0, y0, 1.72), (x0 * 2.4, y0 + 0.12 + 0.05 * (1 - abs(t)), 1.72 + L), 0.06 - 0.015 * abs(t), ice if k % 2 else iceD, w2=0.008, d=0.03)
    # ombreiras de gelo
    for xs in (-1, 1):
        b.ico((xs * 0.22, 0.0, 1.72), (0.09, 0.08, 0.05), ice, jit=0.3, seed=560 + xs)
        for k in range(3):
            b.seg((xs * (0.18 + k * 0.03), 0.0, 1.74), (xs * (0.26 + k * 0.07), 0.03, 1.86 - k * 0.04), 0.03, iceD, w2=0.004)
    # pescoço e cabeça
    b.seg((0, 0.0, 1.76), (0, -0.01, 1.88), 0.045, skin)
    blob(b, (0, -0.02, 1.98), 0.1, skin, n=12, rings=7, sq=(0.85, 0.95, 1.15))
    for xs in (-1, 1):
        blob(b, (xs * 0.035, -0.105, 2.0), 0.014, eye, n=8, rings=4, sq=(1.3, 0.6, 0.8))
    loft(b, [(0, 0.02, 1.96, 0.105, 0.1, 2.0), (0, 0.04, 2.04, 0.11, 0.1, 2.0), (0, 0.05, 2.1, 0.09, 0.08, 2.0),
             (0, 0.06, 2.13, 0.0, 0.0)], hair, n=14, arc=(70, 290))
    for k in range(7):   # cabelo congelado caindo para trás
        x = -0.09 + k * 0.03
        b.seg((x, 0.06, 2.04), (x * 1.6, 0.22 + 0.03 * (k % 2), 1.45 + 0.08 * (k % 3)), 0.04, hair, w2=0.008, d=0.03)
    # coroa: aro de gelo, sete pontas, a do lado esquerdo partida, núcleo aceso
    loft(b, [(0, 0.0, 2.06, 0.1, 0.095, 2.0), (0, 0.0, 2.1, 0.105, 0.1, 2.0)], iceD, n=14)
    for k in range(7):
        t = (k - 3) / 3.0
        a = -math.pi / 2 + t * 1.25
        x0, y0 = math.cos(a) * 0.1, math.sin(a) * 0.095
        H = 0.42 - 0.26 * abs(t) ** 0.8
        if k == 1:
            H *= 0.45                                                                            # ponta partida
        b.seg((x0, y0, 2.08), (x0 * 1.5, y0 * 1.2, 2.1 + H), 0.04 - 0.01 * abs(t), ice, w2=0.004 if k != 1 else 0.022)
    b.gem((0, -0.1, 2.14), 0.03, 0.09, glow)
    parts = []
    # braços em mangas finas que abrem no punho, mãos com garras de gelo
    for side, pname in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.22 * side
        loft(a, [(x, 0.0, 1.7, 0.06, 0.06, 2.0), (x * 1.4, -0.08, 1.48, 0.05, 0.05, 2.0), (x * 1.8, -0.18, 1.3, 0.06, 0.06, 2.0),
                 (x * 1.9, -0.21, 1.25, 0.1, 0.1, 2.0)], gown, n=12, caps=False)
        _shag(a, (x * 1.9, -0.21), (0.09, 0.09), 1.27, 8, 0.12, ice, iceD, 565 + side, w=0.03)
        blob(a, (x * 1.92, -0.24, 1.2), 0.035, skin, n=8, rings=5)
        for f in (-1, 0, 1):
            a.seg((x * 1.92 + f * 0.018, -0.25, 1.18), (x * 1.95 + f * 0.03, -0.32, 1.04), 0.012, ice, w2=0.003)
        parts.append((pname, a, (x, 0, 1.7)))
    # lascas que orbitam: cristal com núcleo aceso
    for i in range(3):
        o = B()
        o.gem((1.0, 0, 1.6), 0.1, 0.3, ice)
        o.gem((1.0, 0, 1.6), 0.05, 0.16, glow)
        for k in range(3):
            t = 2 * math.pi * k / 3 + i
            o.gem((1.0 + math.cos(t) * 0.12, math.sin(t) * 0.12, 1.55), 0.03, 0.09, iceD)
        parts.append(('Orb%d' % i, o, (1.0, 0, 1.6)))
    return finish_custom(name, cat, coll, b, parts)


def build_rainha():
    """Monta a Rainha da Geada Eterna na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = rainha_geada(c)
    r.location = (86, 10, 0)
    midpoly(r, level=0, sharp_deg=50)
    return r.name


# ================================================================ Catacumbas de Ossário
def _skeleton(P, bone, boneD, legs=True, arms=True, w=1.0):
    """Esqueleto base em pivôs humanos: coluna, pelve, costelas, clavículas, braços com garra e pernas. w engrossa os ossos."""
    b = P['Body']
    for k in range(7):
        blob(b, (0, 0.06, 0.98 + k * 0.065), 0.032 * w, boneD if k % 2 else bone, n=8, rings=4, sq=(1.0, 0.9, 0.7))
    loft(b, [(0, 0.0, 0.88, 0.0, 0.0), (0, 0.0, 0.9, 0.15, 0.1, 2.2), (0, 0.01, 0.98, 0.17, 0.1, 2.3), (0, 0.02, 1.02, 0.1, 0.07, 2.1)], bone, n=12)
    for k in range(5):
        z = 1.12 + k * 0.06
        r = 0.15 + 0.03 * math.sin(k / 4 * math.pi)
        loft(b, [(0, 0.0, z - 0.012 * w, r, r * 0.68, 2.1), (0, 0.0, z + 0.012 * w, r, r * 0.68, 2.1)], bone, n=14, arc=(-150, 150))
    loft(b, [(0, -0.02, 1.38, 0.2, 0.1, 2.4), (0, -0.01, 1.41, 0.2, 0.1, 2.4)], boneD, n=12)
    if arms:
        for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
            a = P[part]; x = 0.29 * side
            blob(a, (x, 0, 1.38), 0.05 * w, bone, n=10, rings=5)
            a.seg((x, 0, 1.36), (x, 0.0, 1.07), 0.04 * w, bone, w2=0.03 * w)
            blob(a, (x, 0, 1.06), 0.035 * w, boneD, n=8, rings=4)
            a.seg((x, 0, 1.05), (x, -0.02, 0.8), 0.032 * w, bone, w2=0.025 * w)
            blob(a, (x, -0.02, 0.78), 0.03 * w, bone, n=8, rings=4)
            for k in (-1, 0, 1):
                a.seg((x + k * 0.016, -0.02, 0.77), (x + k * 0.02, -0.05, 0.68), 0.012 * w, bone, w2=0.006)
    if legs:
        for side, part in ((1, 'LegL'), (-1, 'LegR')):
            l = P[part]; x = 0.11 * side
            blob(l, (x, 0, 0.9), 0.05 * w, bone, n=10, rings=5)
            l.seg((x, 0, 0.88), (x, -0.01, 0.52), 0.045 * w, bone, w2=0.035 * w)
            blob(l, (x, -0.03, 0.5), 0.04 * w, boneD, n=8, rings=4)
            l.seg((x, -0.01, 0.48), (x, 0.0, 0.1), 0.035 * w, bone, w2=0.028 * w)
            loft(l, [(x, -0.05, 0.0, 0.05, 0.1, 2.3), (x, -0.05, 0.04, 0.05, 0.1, 2.3), (x, -0.01, 0.1, 0.035, 0.04, 2.3)], boneD, n=10)


def vigia_ossudo(coll, name='VigiaOssudo', cat='Monsters'):
    """Guarda morto das Catacumbas: esqueleto de osso velho sob uma mortalha de linho cinza presa com corda, elmo feito do
    crânio de uma fera com chifres, escudo de omoplata gigante no braço esquerdo, maça de fêmur com lâminas de osso na
    direita e uma vela acesa presa no ombro (a cera escorre). Pivôs humanos."""
    bone = mat('OldBone', '#cdbf9c')
    boneD = mat('OldBoneDark', '#9c8f72')
    cloth = mat('GraveCloth', '#6a6358')
    clothD = mat('GraveClothDark', '#4b453d')
    rope = mat('GraveRope', '#7e6a4e')
    wax = mat('CandleWax', '#e9dfc4')
    flame = mat('CandleFlame', '#ffc46a', emit=4.5)
    eye = mat('WardenEyeGlow', '#ffb85a', emit=4.0)
    P = hparts(1.0)
    _skeleton(P, bone, boneD, w=1.15)
    b = P['Body']
    # mortalha: capuz caído nas costas, tabardo rasgado na frente e atrás, corda na cintura
    loft(b, [(0, 0.0, 1.32, 0.2, 0.13, 2.2), (0, 0.0, 1.42, 0.22, 0.14, 2.2), (0, 0.02, 1.46, 0.12, 0.09, 2.2)], cloth, n=14, arc=(100, 260))
    for side in (-1, 1):
        y = -0.14 if side < 0 else 0.14
        b.seg((0, y, 1.4), (0, y * 1.15, 0.62), 0.24, cloth if side < 0 else clothD, w2=0.2, d=0.012)
        for k in range(4):   # franja rasgada
            x = -0.09 + k * 0.06
            b.seg((x, y * 1.15, 0.66), (x * 1.1, y * 1.18, 0.52 - 0.04 * (k % 2)), 0.05, clothD, w2=0.012, d=0.01)
    loft(b, [(0, 0.0, 0.92, 0.19, 0.15, 2.3), (0, 0.0, 0.96, 0.19, 0.15, 2.3)], rope, n=14)
    b.seg((0.08, -0.15, 0.93), (0.1, -0.17, 0.72), 0.014, rope)
    b.gem((0.1, -0.17, 0.7), 0.025, 0.05, boneD)
    # vela presa no ombro esquerdo, com cera escorrida
    b.seg((0.2, 0.04, 1.42), (0.2, 0.04, 1.6), 0.045, wax)
    for k in range(3):
        a = k * 2.1
        b.seg((0.2 + math.cos(a) * 0.045, 0.04 + math.sin(a) * 0.045, 1.58), (0.2 + math.cos(a) * 0.05, 0.04 + math.sin(a) * 0.05, 1.47 + 0.03 * k), 0.016, wax, w2=0.008)
    b.gem((0.2, 0.04, 1.66), 0.022, 0.08, flame)
    # escudo de omoplata no braço esquerdo
    a = P['ArmL']
    loft(a, [(0.36, -0.08, 0.72, 0.0, 0.0), (0.37, -0.08, 0.76, 0.12, 0.04, 2.0), (0.38, -0.07, 0.98, 0.2, 0.05, 2.0),
             (0.38, -0.06, 1.18, 0.15, 0.045, 2.0), (0.38, -0.06, 1.24, 0.0, 0.0)], bone, n=12)
    a.seg((0.38, -0.12, 0.8), (0.38, -0.12, 1.2), 0.03, boneD, w2=0.015)                         # crista da omoplata
    a.seg((0.38, -0.12, 1.0), (0.3, -0.12, 1.14), 0.02, boneD, w2=0.01)
    # maça de fêmur na direita
    a = P['ArmR']
    a.seg((-0.29, -0.06, 0.92), (-0.29, -0.1, 0.42), 0.045, bone, w2=0.04)
    blob(a, (-0.29, -0.1, 0.36), 0.1, boneD, n=10, rings=5, sq=(1.2, 1.0, 0.9))
    blob(a, (-0.29, -0.06, 0.95), 0.06, boneD, n=10, rings=5, sq=(1.1, 1.0, 0.9))
    for k in range(4):
        t = 2 * math.pi * k / 4
        a.seg((-0.29, -0.1, 0.38), (-0.29 + math.cos(t) * 0.2, -0.1 + math.sin(t) * 0.2, 0.3), 0.06, bone, w2=0.004, d=0.016)
    # elmo: crânio de fera com chifres sobre o crânio do vigia
    h = P['Head']
    h.seg((0, 0.02, 1.42), (0, 0.02, 1.5), 0.03, boneD)
    loft(h, [(0, 0.0, 1.5, 0.0, 0.0), (0, -0.02, 1.51, 0.06, 0.06, 2.2), (0, -0.03, 1.56, 0.09, 0.1, 2.2),
             (0, 0.0, 1.66, 0.11, 0.12, 2.2), (0, 0.01, 1.72, 0.09, 0.1, 2.2)], bone, n=14)
    for xs in (-1, 1):
        blob(h, (xs * 0.045, -0.1, 1.62), 0.026, clothD, n=8, rings=4, sq=(1.0, 0.5, 1.0))
        blob(h, (xs * 0.045, -0.11, 1.62), 0.012, eye, n=8, rings=4)
    for k in range(5):
        h.box((-0.04 + k * 0.02, -0.095, 1.53), (0.014, 0.012, 0.022), bone)
    loft(h, [(0, 0.02, 1.64, 0.13, 0.14, 2.2), (0, 0.0, 1.72, 0.13, 0.15, 2.2), (0, 0.01, 1.8, 0.1, 0.12, 2.2),
             (0, 0.03, 1.84, 0.0, 0.0)], boneD, n=14, arc=(30, 330))
    h.seg((0, -0.12, 1.8), (0, -0.2, 1.66), 0.05, boneD, w2=0.02)                                # focinho da fera sobre a testa
    for xs in (-1, 1):
        pts = [(xs * 0.11, 0.0, 1.78), (xs * 0.2, 0.04, 1.86), (xs * 0.27, 0.0, 1.97), (xs * 0.28, -0.07, 2.05)]
        for i in range(3):
            h.seg(pts[i], pts[i + 1], 0.04 - i * 0.012, bone, w2=0.028 - i * 0.012)
    return finish(name, cat, coll, P)


def build_vigia_ossudo():
    """Monta o Vigia Ossudo na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = vigia_ossudo(c)
    finally:
        BIG_SIZE = old
    r.location = (90, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


def mortalha(coll, name='MortalhaErrante', cat='Monsters'):
    """Mortalha que flutua sozinha: lençol de enterro amarelado, dobrado em capuz vazio com escuridão dentro e dois olhos de
    luz pálida, faixas de bandagem soltas que arrastam atrás, braços de bandagem com dedos de osso, um rosário de contas de
    osso no pescoço e três velas de cera que orbitam acesas (Orb0..2). Rig do espectro (Hover)."""
    linen = mat('ShroudLinen', '#b9ae98')
    linenD = mat('ShroudLinenDark', '#8a806e')
    void = mat('ShroudVoid', '#14110f')
    bone = mat('OldBone', '#cdbf9c')
    wax = mat('CandleWax', '#e9dfc4')
    flame = mat('CandleFlame', '#ffc46a', emit=4.5)
    eye = mat('ShroudEyeGlow', '#c8fff0', emit=5.0)
    b = B()
    # corpo: lençol caindo do capuz, sem pernas, a barra se abre em tiras
    loft(b, [(0, 0.06, 0.55, 0.32, 0.3, 2.0), (0, 0.04, 0.85, 0.3, 0.27, 2.0), (0, 0.02, 1.2, 0.25, 0.2, 2.0),
             (0, 0.0, 1.5, 0.24, 0.17, 2.0), (0, 0.0, 1.7, 0.2, 0.15, 2.0), (0, 0.0, 1.76, 0.0, 0.0)],
         [linenD, linen, linen, linen, linen], n=18, caps=False)
    rnd = random.Random(18)
    for k in range(12):  # tiras rasgadas na barra, mais longas atrás
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 12
        ca, sa = math.cos(a), math.sin(a)
        L = 0.25 + 0.2 * rnd.random() + 0.25 * max(0.0, sa)
        b.seg((ca * 0.3, 0.06 + sa * 0.28, 0.6), (ca * 0.36, 0.1 + sa * 0.4, 0.58 - L), 0.1, linen if k % 2 else linenD, w2=0.02, d=0.012)
    for k in range(3):   # bandagens que arrastam atrás
        x = -0.12 + k * 0.12
        b.seg((x, 0.16, 1.3 - k * 0.12), (x * 1.6, 0.6 + 0.05 * k, 0.35 + 0.08 * k), 0.06, linenD, w2=0.02, d=0.01)
    for k in range(4):   # dobras do tecido na frente
        x = -0.12 + k * 0.08
        b.seg((x, -0.19, 1.45), (x * 1.6, -0.3, 0.62), 0.025, linenD, w2=0.035, d=0.012)
    # rosário de contas de osso
    for k in range(11):
        t = math.radians(-80 + k * 16) - math.pi / 2
        blob(b, (math.cos(t) * 0.19, math.sin(t) * 0.15 - 0.01, 1.58 - 0.12 * math.cos(math.radians(-80 + k * 16)) ** 6), 0.022, bone, n=6, rings=3)
    b.gem((0, -0.17, 1.36), 0.03, 0.08, bone)
    # capuz vazio: tecido em arco aberto na frente, escuridão dentro e olhos
    loft(b, [(0, 0.0, 1.66, 0.17, 0.16, 2.1), (0, -0.04, 1.84, 0.17, 0.17, 2.1), (0, -0.02, 2.0, 0.14, 0.15, 2.1),
             (0, 0.05, 2.1, 0.07, 0.08, 2.1), (0, 0.12, 2.14, 0.0, 0.0)], linen, n=16, arc=(35, 325))
    blob(b, (0, -0.02, 1.86), 0.13, void, n=12, rings=6, sq=(1.0, 0.9, 1.2))
    for xs in (-1, 1):
        blob(b, (xs * 0.045, -0.135, 1.9), 0.018, eye, n=8, rings=4, sq=(1.3, 0.6, 0.8))
    loft(b, [(0, -0.16, 1.72, 0.16, 0.05, 2.0), (0, -0.19, 1.76, 0.17, 0.05, 2.0)], linenD, n=12, arc=(-80, 80))   # borda do capuz
    parts = []
    for side, pname in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.22 * side
        loft(a, [(x, 0.0, 1.66, 0.06, 0.06, 2.0), (x * 1.6, -0.12, 1.45, 0.05, 0.05, 2.0), (x * 2.0, -0.28, 1.3, 0.045, 0.045, 2.0)], linen, n=10)
        for k in range(3):   # voltas de bandagem soltas
            t = 0.25 + k * 0.3
            c = (x + (x * 2.0 - x) * t, -0.28 * t, 1.66 - 0.36 * t)
            a.seg(c, (c[0] + side * 0.03, c[1] + 0.12, c[2] - 0.14), 0.035, linenD, w2=0.01, d=0.008)
        for f in (-1, 0, 1):
            a.seg((x * 2.0 + f * 0.02, -0.29, 1.29), (x * 2.05 + f * 0.035, -0.4, 1.16), 0.014, bone, w2=0.005)
        parts.append((pname, a, (x, 0, 1.66)))
    for i in range(3):   # velas que orbitam
        o = B()
        o.seg((1.0, 0, 1.5), (1.0, 0, 1.66), 0.04, wax)
        o.seg((1.03, 0, 1.64), (1.035, 0, 1.55), 0.014, wax, w2=0.006)
        o.gem((1.0, 0, 1.72), 0.02, 0.07, flame)
        parts.append(('Orb%d' % i, o, (1.0, 0, 1.6)))
    return finish_custom(name, cat, coll, b, parts)


def build_mortalha():
    """Monta a Mortalha Errante na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = mortalha(c)
    r.location = (94, 10, 0)
    midpoly(r, level=0, sharp_deg=50)
    return r.name


def carniceiro(coll, name='CarniceiroOssos', cat='Monsters'):
    """Brutamontes de ossos costurados: tronco de barril feito de várias caixas torácicas fundidas com brasa âmbar dentro,
    avental de couro grosso com correias, corcunda de vértebras pontudas, cabeça pequena num saco de couro com um olho só,
    o braço direito termina num cutelo de mandíbula gigante e o esquerdo num gancho de osso. Pivôs do golem."""
    bone = mat('OldBone', '#cdbf9c')
    boneD = mat('OldBoneDark', '#9c8f72')
    leather = mat('ButcherLeather', '#5a3f2e')
    leatherD = mat('ButcherLeatherDark', '#3d2a1f')
    flesh = mat('ButcherFlesh', '#6e5a4e')
    stitch = mat('ButcherStitch', '#2a201a')
    ember = mat('ButcherEmber', '#ffab4a', emit=3.5)
    b = B()
    # massa do tronco (carne escura costurada) e brasa por dentro
    loft(b, [(0, 0.04, 0.78, 0.0, 0.0), (0, 0.04, 0.8, 0.42, 0.36, 2.0), (0, 0.0, 1.15, 0.6, 0.5, 2.0), (0, 0.02, 1.55, 0.66, 0.52, 2.0),
             (0, 0.08, 1.9, 0.56, 0.46, 2.0), (0, 0.12, 2.12, 0.3, 0.3, 2.0), (0, 0.12, 2.18, 0.0, 0.0)], flesh, n=18)
    blob(b, (0, -0.4, 1.45), 0.16, ember, n=10, rings=6, sq=(1.3, 0.5, 1.2))
    # costelas fundidas: arcos que saem da coluna e descem até o esterno, duas caixas desencontradas
    # costelas finas facetadas: 108 segmentos arredondados eram 2/3 dos triângulos do monstro
    global ROUND
    old_round, ROUND = ROUND, False
    try:
        for k in range(9):
            z0 = 1.12 + k * 0.095
            for side in (-1, 1):
                pts = []
                for i in range(7):
                    t = i / 6.0
                    ang = math.radians(175 - 160 * t)                                    # 175° (costas) → 15° (frente)
                    rx, ry = 0.64 + 0.04 * math.sin(k / 8 * math.pi), 0.52
                    pts.append((side * math.sin(ang) * rx * (1.04 if k % 2 else 1.0), -math.cos(ang) * ry * 1.04, z0 - 0.16 * t * t))
                for i in range(6):
                    b.seg(pts[i], pts[i + 1], 0.04 - 0.008 * (i / 5), bone if (k + side) % 3 else boneD, d=0.03)
    finally:
        ROUND = old_round
    b.seg((0, -0.5, 1.2), (0, -0.53, 1.9), 0.07, boneD, w2=0.05)                                 # esterno
    # costuras
    for k in range(6):
        z = 0.95 + k * 0.05
        b.seg((-0.08, -0.46 + 0.0 * k, z), (0.08, -0.46, z + 0.02), 0.012, stitch)
    # avental de couro com correias
    b.seg((0, -0.5, 1.3), (0, -0.56, 0.45), 0.62, leather, w2=0.7, d=0.03)
    for k in range(3):
        x = -0.22 + k * 0.22
        b.seg((x, -0.585, 0.46), (x * 1.05, -0.585, 0.56), 0.18, leatherD, w2=0.18, d=0.01)        # remendos
    loft(b, [(0, 0.0, 1.0, 0.56, 0.47, 2.0), (0, 0.0, 1.06, 0.56, 0.47, 2.0)], leatherD, n=18)
    for xs in (-1, 1):
        b.seg((xs * 0.28, -0.5, 1.3), (xs * 0.42, 0.0, 2.0), 0.06, leatherD, d=0.02)
    # corcunda de vértebras pontudas
    for k in range(6):
        z = 1.35 + k * 0.14
        y = 0.42 + 0.1 * math.sin(k / 5 * math.pi)
        blob(b, (0, y, z), 0.08, boneD, n=8, rings=4, sq=(1.2, 0.8, 0.7))
        b.seg((0, y + 0.02, z), (0, y + 0.34 - 0.02 * k, z + 0.16), 0.09, bone, w2=0.006, d=0.04)
    for xs in (-1, 1):   # ombros de osso
        b.ico((xs * 0.6, 0.02, 1.95), (0.24, 0.24, 0.16), boneD, jit=0.2, seed=190 + xs, m2=bone)
        b.seg((xs * 0.66, 0.0, 2.08), (xs * 0.8, 0.05, 2.3), 0.07, bone, w2=0.008)
    # cabeça pequena num saco de couro, um olho só
    h = B()
    loft(h, [(0, -0.3, 1.95, 0.0, 0.0), (0, -0.3, 1.97, 0.16, 0.15, 2.0), (0, -0.33, 2.12, 0.18, 0.17, 2.0), (0, -0.3, 2.3, 0.15, 0.14, 2.0),
             (0, -0.27, 2.38, 0.07, 0.07, 2.0), (0, -0.24, 2.44, 0.03, 0.03, 2.0)], leather, n=14)
    loft(h, [(0, -0.3, 2.36, 0.08, 0.08, 2.0), (0, -0.3, 2.39, 0.08, 0.08, 2.0)], stitch, n=10)           # amarra do saco
    blob(h, (0.05, -0.48, 2.17), 0.04, ember, n=8, rings=5)
    for k in range(4):
        h.seg((-0.1 + k * 0.04, -0.49, 2.2 - 0.03 * (k % 2)), (-0.1 + k * 0.04, -0.49, 2.12), 0.008, stitch)
    h.seg((-0.06, -0.48, 2.05), (0.08, -0.48, 2.04), 0.012, stitch)
    parts = [('Head', h, (0, -0.12, 2.1))]
    # braço direito: cutelo de mandíbula gigante
    for side, pn in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.88 * side
        loft(a, [(x, 0.0, 2.02, 0.0, 0.0), (x, 0.0, 1.98, 0.2, 0.2, 2.0), (x * 1.02, -0.02, 1.55, 0.2, 0.2, 2.0),
                 (x * 1.03, -0.04, 1.3, 0.16, 0.16, 2.0), (x * 1.04, -0.08, 0.92, 0.2, 0.19, 2.0), (x * 1.04, -0.1, 0.78, 0.14, 0.14, 2.0)],
             flesh, n=14)
        for k in range(3):
            a.seg((x * 1.03 - side * 0.12, -0.12, 1.5 - k * 0.12), (x * 1.03 + side * 0.04, -0.17, 1.48 - k * 0.12), 0.012, stitch)
        b2 = (x * 1.04, -0.1, 0.8)
        loft(a, [(b2[0], b2[1], 0.74, 0.17, 0.17, 2.0), (b2[0], b2[1], 0.86, 0.17, 0.17, 2.0)], leatherD, n=12)   # tira de couro no punho
        if side < 0:
            pts = [(b2[0], b2[1], 0.78), (b2[0] - 0.06, -0.26, 0.4), (b2[0] - 0.02, -0.5, 0.02)]
            a.seg(pts[0], pts[1], 0.14, bone, w2=0.2, d=0.06)
            a.seg(pts[1], pts[2], 0.2, bone, w2=0.36, d=0.05)
            for k in range(5):   # dentes da mandíbula no fio
                t = 0.2 + k * 0.17
                c = (pts[0][0] + (pts[2][0] - pts[0][0]) * t - 0.02, pts[0][1] + (pts[2][1] - pts[0][1]) * t - 0.07, pts[0][2] + (pts[2][2] - pts[0][2]) * t)
                a.seg(c, (c[0] - 0.01, c[1] - 0.14, c[2] - 0.05), 0.06, boneD, w2=0.008, d=0.035)
        else:
            a.seg((b2[0], b2[1], 0.78), (b2[0] + 0.02, -0.12, 0.5), 0.06, boneD, w2=0.05)
            hk = [(b2[0] + 0.02, -0.12, 0.5), (b2[0] + 0.02, -0.26, 0.28), (b2[0] + 0.02, -0.46, 0.34), (b2[0] + 0.02, -0.44, 0.52)]
            for i in range(3):
                a.seg(hk[i], hk[i + 1], 0.07 - i * 0.018, bone, w2=0.055 - i * 0.018)
        parts.append((pn, a, (x, 0, 1.9)))
    for side, pn in ((1, 'LegL'), (-1, 'LegR')):
        l = B(); x = 0.32 * side
        loft(l, [(x, 0, 0.92, 0.0, 0.0), (x, 0, 0.88, 0.24, 0.24, 2.0), (x, -0.02, 0.5, 0.2, 0.2, 2.0), (x, -0.02, 0.28, 0.17, 0.17, 2.0)], flesh, n=14)
        blob(l, (x, -0.1, 0.52), 0.1, boneD, n=8, rings=5, sq=(1.1, 0.8, 1.0))                     # joelheira de osso
        loft(l, [(x, -0.06, 0.0, 0.2, 0.28, 2.3), (x, -0.06, 0.12, 0.2, 0.28, 2.3), (x, -0.02, 0.28, 0.17, 0.18, 2.1),
                 (x, -0.02, 0.34, 0.0, 0.0)], leatherD, n=12)
        parts.append((pn, l, (x, 0, 0.8)))
    return finish_custom(name, cat, coll, b, parts)


def build_carniceiro():
    """Monta o Carniceiro de Ossos na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = carniceiro(c)
    finally:
        BIG_SIZE = old
    r.location = (98, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


# Desde 2026-12-10 o Monsters/SacerdoteOssario.fbx é o xamã convertido por kezor_cavaleiro.py --monstro (com esqueleto e
# texturas). Não reexporte este modelo por cima dele sem decidir trocar de volta.
def sacerdote(coll, name='SacerdoteOssario', cat='Monsters'):
    """Sacerdote morto da capela das Catacumbas: túnica cor de sangue seco com estola de placas de osso, coroa de velas acesas
    sobre o crânio, gola alta, cajado com relicário (crânio pequeno entre velas) e um incensário de crânio pendurado por um
    cordão de contas, com brasa dentro. Mãos de osso. Pivôs humanos."""
    robe = mat('PriestRobe', '#5a2e2a')
    robeD = mat('PriestRobeDark', '#3d1f1c')
    bone = mat('OldBone', '#cdbf9c')
    boneD = mat('OldBoneDark', '#9c8f72')
    wax = mat('CandleWax', '#e9dfc4')
    flame = mat('CandleFlame', '#ffc46a', emit=4.5)
    ember = mat('ButcherEmber', '#ffab4a', emit=3.5)
    wood = mat('PriestStaff', '#3e2c22')
    eye = mat('WardenEyeGlow', '#ffb85a', emit=4.0)
    P = hparts(1.0)
    b = P['Body']
    # túnica até o chão, levemente aberta embaixo
    loft(b, [(0, 0.02, 0.0, 0.34, 0.3, 2.2), (0, 0.01, 0.4, 0.29, 0.25, 2.2), (0, 0.0, 0.85, 0.22, 0.17, 2.2),
             (0, 0.0, 1.15, 0.22, 0.16, 2.2), (0, 0.0, 1.36, 0.21, 0.14, 2.2), (0, 0.0, 1.42, 0.1, 0.08, 2.2)],
         [robeD, robe, robe, robe, robe], n=16)
    for k in range(8):   # barra puída
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 8
        b.seg((math.cos(a) * 0.33, 0.02 + math.sin(a) * 0.29, 0.12), (math.cos(a) * 0.35, 0.02 + math.sin(a) * 0.31, 0.0), 0.12, robeD, w2=0.04, d=0.012)
    # estola de placas de osso descendo na frente
    for side in (-1, 1):
        for k in range(7):
            z = 1.32 - k * 0.12
            b.box((side * 0.07, -0.17 - 0.012 * k, z), (0.07, 0.016, 0.09), bone if k % 2 else boneD, top=(0.85, 1.0))
    b.gem((0, -0.18, 1.36), 0.035, 0.08, ember)
    loft(b, [(0, 0.0, 0.84, 0.225, 0.175, 2.2), (0, 0.0, 0.88, 0.225, 0.175, 2.2)], boneD, n=16)             # cinto de vértebras
    # gola alta atrás do crânio
    loft(b, [(0, 0.02, 1.36, 0.2, 0.15, 2.1), (0, 0.06, 1.55, 0.21, 0.13, 2.1), (0, 0.1, 1.72, 0.18, 0.08, 2.1)], robeD, n=14, arc=(110, 250))
    # braços em mangas, mãos de osso
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.27 * side
        loft(a, [(x, 0.0, 1.38, 0.08, 0.08, 2.0), (x * 1.04, -0.03, 1.1, 0.09, 0.09, 2.0), (x * 1.06, -0.07, 0.9, 0.11, 0.1, 2.0),
                 (x * 1.07, -0.08, 0.84, 0.12, 0.11, 2.0)], robe, n=14, caps=False)
        a.seg((x * 1.07, -0.08, 0.88), (x * 1.07, -0.1, 0.74), 0.022, bone, w2=0.018)
        blob(a, (x * 1.07, -0.11, 0.72), 0.03, bone, n=8, rings=4)
        for f in (-1, 0, 1):
            a.seg((x * 1.07 + f * 0.016, -0.12, 0.7), (x * 1.07 + f * 0.02, -0.15, 0.6), 0.011, bone, w2=0.005)
    # cajado com relicário na direita
    a = P['ArmR']
    a.seg((-0.29, -0.14, 0.0), (-0.29, -0.14, 1.72), 0.035, wood)
    loft(a, [(-0.29, -0.14, 1.7, 0.09, 0.09, 2.0), (-0.29, -0.14, 1.74, 0.09, 0.09, 2.0)], boneD, n=10)
    blob(a, (-0.29, -0.14, 1.82), 0.07, bone, n=10, rings=6, sq=(0.9, 1.0, 1.1))
    for xs in (-1, 1):
        blob(a, (-0.29 + xs * 0.025, -0.2, 1.83), 0.014, eye, n=6, rings=3)
    for k in range(3):
        t = 2 * math.pi * k / 3 + 0.5
        c = (-0.29 + math.cos(t) * 0.1, -0.14 + math.sin(t) * 0.1)
        a.seg((c[0], c[1], 1.74), (c[0], c[1], 1.86), 0.025, wax)
        a.gem((c[0], c[1], 1.9), 0.014, 0.05, flame)
    # incensário de crânio pendurado na esquerda, por um cordão de contas
    a = P['ArmL']
    for k in range(6):
        blob(a, (0.29, -0.15 - 0.01 * k, 0.66 - k * 0.04), 0.012, boneD, n=6, rings=3)
    blob(a, (0.29, -0.2, 0.36), 0.07, bone, n=10, rings=6)
    blob(a, (0.29, -0.26, 0.37), 0.022, ember, n=6, rings=3)
    blob(a, (0.29, -0.2, 0.32), 0.05, ember, n=8, rings=4, sq=(1.0, 1.0, 0.5))
    # pés de osso aparecendo sob a túnica
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.1 * side
        l.seg((x, 0.0, 0.3), (x, -0.02, 0.06), 0.03, bone, w2=0.025)
        loft(l, [(x, -0.1, 0.0, 0.045, 0.11, 2.3), (x, -0.1, 0.035, 0.045, 0.11, 2.3), (x, -0.04, 0.07, 0.03, 0.04, 2.3)], boneD, n=10)
    # crânio com coroa de velas
    h = P['Head']
    h.seg((0, 0.02, 1.42), (0, 0.02, 1.5), 0.03, boneD)
    loft(h, [(0, 0.0, 1.5, 0.0, 0.0), (0, -0.02, 1.51, 0.06, 0.06, 2.2), (0, -0.03, 1.56, 0.09, 0.1, 2.2),
             (0, 0.0, 1.66, 0.11, 0.12, 2.2), (0, 0.01, 1.74, 0.09, 0.1, 2.2), (0, 0.01, 1.78, 0.0, 0.0)], bone, n=14)
    for xs in (-1, 1):
        blob(h, (xs * 0.045, -0.1, 1.635), 0.028, robeD, n=8, rings=4, sq=(1.0, 0.5, 1.0))
        blob(h, (xs * 0.045, -0.11, 1.635), 0.013, eye, n=8, rings=4)
    for k in range(5):
        h.box((-0.04 + k * 0.02, -0.095, 1.53), (0.014, 0.012, 0.022), bone)
    loft(h, [(0, 0.0, 1.7, 0.115, 0.125, 2.0), (0, 0.0, 1.74, 0.115, 0.125, 2.0)], boneD, n=14)             # aro
    for k in range(7):
        t = -math.pi / 2 + 2 * math.pi * k / 7
        c = (math.cos(t) * 0.11, math.sin(t) * 0.12)
        H = 0.1 + 0.05 * ((k * 3) % 4) / 3
        h.seg((c[0], c[1], 1.72), (c[0], c[1], 1.72 + H), 0.026, wax)
        h.seg((c[0] * 1.1, c[1] * 1.1, 1.72 + H - 0.01), (c[0] * 1.12, c[1] * 1.12, 1.72 + H - 0.07), 0.01, wax, w2=0.005)
        h.gem((c[0], c[1], 1.72 + H + 0.035), 0.013, 0.05, flame)
    return finish(name, cat, coll, P)


def build_sacerdote():
    """Monta o Sacerdote Ossário na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = sacerdote(c)
    finally:
        BIG_SIZE = old
    r.location = (102, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


def arquiconde(coll, name='ArquicondeOssario', cat='Monsters'):
    """Chefe das Catacumbas: nobre morto alto, de casaca longa de veludo roxo-negro apodrecido com gola alta, ombreiras de
    crânios, mãos de osso e uma espada larga feita de uma lâmina de osso de gigante com punho de vértebras. A peça marcante:
    uma roda de ossário presa às costas, anel de crânios com velas acesas, como um lustre de capela. Pivôs humanos."""
    bone = mat('OldBone', '#cdbf9c')
    boneD = mat('OldBoneDark', '#9c8f72')
    coat = mat('CountVelvet', '#3a2838')
    coatD = mat('CountVelvetDark', '#241822')
    trim = mat('CountTrim', '#8a7a5a')
    wax = mat('CandleWax', '#e9dfc4')
    flame = mat('CandleFlame', '#ffc46a', emit=4.5)
    eye = mat('CountEyeGlow', '#ff8a3a', emit=5.0)
    P = hparts(1.0)
    _skeleton(P, bone, boneD, arms=False, w=1.3)
    b = P['Body']
    # casaca longa aberta na frente (mostra as costelas), abas até as canelas
    loft(b, [(0, 0.02, 0.32, 0.3, 0.26, 2.1), (0, 0.01, 0.7, 0.25, 0.2, 2.1), (0, 0.0, 0.95, 0.21, 0.16, 2.1),
             (0, 0.0, 1.2, 0.23, 0.17, 2.1), (0, 0.0, 1.38, 0.24, 0.16, 2.1), (0, 0.0, 1.44, 0.14, 0.1, 2.1)],
         [coatD, coat, coat, coat, coat], n=18, arc=(32, 328))
    for k in range(9):   # barra rasgada
        a = -math.pi / 2 + math.radians(40 + k * 35)
        b.seg((math.cos(a) * 0.3, 0.02 + math.sin(a) * 0.26, 0.36), (math.cos(a) * 0.32, 0.02 + math.sin(a) * 0.28, 0.2 - 0.04 * (k % 2)),
              0.1, coatD, w2=0.03, d=0.012)
    for xs in (-1, 1):   # debrum da abertura
        b.seg((xs * 0.12, -0.15, 1.4), (xs * 0.15, -0.24, 0.34), 0.03, trim, d=0.015)
    loft(b, [(0, 0.0, 0.9, 0.22, 0.17, 2.1), (0, 0.0, 0.95, 0.22, 0.17, 2.1)], trim, n=18, arc=(40, 320))     # faixa da cintura
    # gola alta
    loft(b, [(0, 0.02, 1.4, 0.22, 0.15, 2.1), (0, 0.05, 1.6, 0.24, 0.14, 2.1), (0, 0.1, 1.8, 0.22, 0.1, 2.1)], coatD, n=16, arc=(95, 265))
    # ombreiras de crânios
    for xs in (-1, 1):
        b.ico((xs * 0.3, 0.0, 1.42), (0.13, 0.12, 0.07), boneD, jit=0.2, seed=550 + xs)
        for k in range(2):
            c = (xs * (0.27 + k * 0.08), -0.04 + k * 0.06, 1.5 - k * 0.04)
            blob(b, c, 0.055, bone, n=8, rings=5, sq=(0.9, 1.0, 1.0))
            blob(b, (c[0] - xs * 0.015, c[1] - 0.045, c[2]), 0.012, coatD, n=6, rings=3)
            blob(b, (c[0] + xs * 0.015, c[1] - 0.045, c[2]), 0.012, coatD, n=6, rings=3)
    # roda de ossário nas costas: anel de crânios e velas, raios de osso
    hub = (0, 0.34, 1.7)
    R = 0.46
    b.seg((0, 0.2, 1.5), hub, 0.06, boneD)
    blob(b, hub, 0.08, boneD, n=10, rings=5, sq=(1.0, 0.6, 1.0))
    ring = []
    for k in range(12):
        t = 2 * math.pi * k / 12
        ring.append((math.cos(t) * R, hub[1] + 0.02, hub[2] + math.sin(t) * R))
    for k in range(12):
        b.seg(ring[k], ring[(k + 1) % 12], 0.035, bone, d=0.04)
        if k % 2 == 0:
            b.seg(hub, ring[k], 0.022, boneD, d=0.02)
    for k in range(12):
        c = ring[k]
        if k % 2 == 0:
            blob(b, (c[0], c[1] - 0.02, c[2]), 0.06, bone, n=8, rings=5)
            for xs in (-1, 1):
                blob(b, (c[0] + xs * 0.02, c[1] - 0.075, c[2] + 0.005), 0.012, eye if k in (0, 6) else coatD, n=6, rings=3)
        else:
            b.seg((c[0], c[1], c[2]), (c[0], c[1], c[2] + 0.1), 0.024, wax)
            b.gem((c[0], c[1], c[2] + 0.14), 0.014, 0.05, flame)
    # braços: osso grosso com braçadeiras de casaca, mãos grandes
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.31 * side
        loft(a, [(x, 0.0, 1.42, 0.08, 0.08, 2.0), (x * 1.02, 0.0, 1.12, 0.075, 0.075, 2.0), (x * 1.03, -0.02, 1.04, 0.1, 0.09, 2.0)], coat, n=12, caps=False)
        blob(a, (x * 1.03, -0.02, 1.04), 0.045, boneD, n=8, rings=4)
        a.seg((x * 1.03, -0.02, 1.02), (x * 1.04, -0.06, 0.78), 0.04, bone, w2=0.032)
        a.seg((x * 1.03 - side * 0.015, -0.02, 1.02), (x * 1.04 - side * 0.015, -0.06, 0.78), 0.025, boneD, w2=0.02)
        blob(a, (x * 1.04, -0.08, 0.74), 0.045, bone, n=8, rings=4)
        for k in (-1, 0, 1):
            a.seg((x * 1.04 + k * 0.022, -0.1, 0.72), (x * 1.04 + k * 0.026, -0.14, 0.62), 0.016, bone, w2=0.008)
    # espada larga de osso na direita, ponta para o chão
    a = P['ArmR']
    gx = -0.32
    for k in range(4):   # punho de vértebras
        blob(a, (gx, -0.1, 0.8 - k * 0.055), 0.03, boneD if k % 2 else bone, n=8, rings=4, sq=(1.0, 1.0, 0.7))
    a.seg((gx - 0.16, -0.1, 0.6), (gx + 0.16, -0.1, 0.6), 0.05, boneD, w2=0.03, d=0.06)                 # guarda
    a.seg((gx, -0.12, 0.58), (gx, -0.95, 0.12), 0.14, bone, w2=0.04, d=0.035)                             # lâmina, ponta à frente
    a.seg((gx, -0.16, 0.52), (gx, -0.6, 0.3), 0.03, boneD, w2=0.01, d=0.04)                               # sulco
    # crânio alongado com barba de vértebras e olhos em brasa
    h = P['Head']
    h.seg((0, 0.02, 1.42), (0, 0.02, 1.5), 0.035, boneD)
    loft(h, [(0, 0.0, 1.5, 0.0, 0.0), (0, -0.02, 1.51, 0.065, 0.06, 2.2), (0, -0.03, 1.57, 0.095, 0.105, 2.2),
             (0, 0.0, 1.68, 0.115, 0.125, 2.2), (0, 0.02, 1.78, 0.095, 0.11, 2.2), (0, 0.04, 1.84, 0.0, 0.0)], bone, n=14)
    for xs in (-1, 1):
        blob(h, (xs * 0.047, -0.105, 1.64), 0.03, coatD, n=8, rings=4, sq=(1.0, 0.5, 1.0))
        blob(h, (xs * 0.047, -0.115, 1.64), 0.015, eye, n=8, rings=4)
    for k in range(5):
        h.box((-0.04 + k * 0.02, -0.1, 1.535), (0.014, 0.012, 0.024), bone)
    for k in range(4):
        blob(h, (0, -0.08, 1.48 - k * 0.05), 0.022 - k * 0.003, boneD, n=6, rings=3)
    return finish(name, cat, coll, P)


def build_arquiconde():
    """Monta o Arquiconde de Ossário na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = arquiconde(c)
    r.location = (106, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


# ================================================================ Dunas de Sal Rubro
def nomade(coll, name='NomadeRessequido', cat='Monsters'):
    """Andarilho que o deserto secou: pele de couro esticada sobre os ossos, envolto em faixas de pano desbotado, turbante
    com véu e olhos rubros, faixa vermelha na cintura, cristais de sal rubro brotando dos ombros e das costas, e uma foice
    curva de cristal de sal amarrada com tendão num cabo de osso. Corcunda leve. Pivôs humanos."""
    skin = mat('NomadSkin', '#7a5a44')
    skinD = mat('NomadSkinDark', '#5a4232')
    wrap = mat('NomadWrap', '#c9b393')
    wrapD = mat('NomadWrapDark', '#9e8a6c')
    sash = mat('NomadSash', '#8a3a2e')
    salt = mat('RedSalt', '#e6c2b8', rough=0.35)
    saltR = mat('RedSaltDeep', '#c0605a', rough=0.35)
    glow = mat('RedSaltGlow', '#ff5a4a', emit=4.0)
    bone = mat('OldBone', '#cdbf9c')
    P = hparts(1.0)
    b = P['Body']
    # tronco magro com costelas marcadas sob a pele e faixas enroladas
    loft(b, [(0, 0.0, 0.86, 0.0, 0.0), (0, 0.0, 0.88, 0.15, 0.11, 2.1), (0, 0.0, 1.0, 0.14, 0.1, 2.1), (0, 0.02, 1.18, 0.17, 0.12, 2.1),
             (0, 0.05, 1.34, 0.2, 0.13, 2.1), (0, 0.04, 1.42, 0.12, 0.09, 2.1), (0, 0.03, 1.46, 0.0, 0.0)], skin, n=16)
    for k in range(4):
        z = 1.12 + k * 0.055
        loft(b, [(0, 0.0, z - 0.01, 0.165 + k * 0.008, 0.125, 2.1), (0, 0.0, z + 0.01, 0.17 + k * 0.008, 0.128, 2.1)], skinD, n=14, arc=(-60, 60))
    for xs in (-1, 1):   # faixas cruzadas no peito
        b.seg((xs * 0.17, -0.1, 1.38), (-xs * 0.13, -0.15, 0.92), 0.07, wrap if xs > 0 else wrapD, d=0.02)
        b.seg((xs * 0.17, 0.12, 1.38), (-xs * 0.13, 0.15, 0.92), 0.07, wrapD, d=0.02)
    loft(b, [(0, 0.0, 0.84, 0.17, 0.13, 2.1), (0, 0.0, 0.94, 0.165, 0.125, 2.1)], sash, n=16)
    b.seg((0.08, -0.12, 0.88), (0.12, -0.15, 0.56), 0.08, sash, w2=0.05, d=0.01)                  # ponta da faixa
    b.seg((0, 0.0, 0.88), (0, 0.0, 0.56), 0.3, wrapD, w2=0.34, d=0.24)                             # saiote de pano
    for k in range(6):
        x = -0.15 + k * 0.06
        b.seg((x, -0.13, 0.6), (x * 1.1, -0.14, 0.48 - 0.04 * (k % 2)), 0.05, wrapD, w2=0.012, d=0.01)
    # manto curto rasgado nos ombros
    loft(b, [(0, 0.05, 1.08, 0.25, 0.2, 2.2), (0, 0.06, 1.28, 0.25, 0.19, 2.2), (0, 0.04, 1.42, 0.2, 0.14, 2.2)], wrap, n=16, arc=(70, 290))
    # cristais de sal rubro brotando
    for (c, sc, up, sd) in (((0.16, 0.12, 1.38), 0.16, (0.4, 0.4, 1), 271), ((-0.08, 0.17, 1.28), 0.2, (-0.2, 0.6, 1), 272),
                            ((0.05, 0.16, 1.1), 0.12, (0.1, 0.8, 0.6), 273)):
        _crystal_cluster(b, c, 5, sc * 1.6, salt, seed=sd, up=up)
    b.gem((0.16, 0.06, 1.38), 0.03, 0.08, glow)
    # braços finos de pele com faixas nos pulsos
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.25 * side
        blob(a, (x, 0.0, 1.38), 0.055, skinD, n=10, rings=5)
        loft(a, [(x, 0.0, 1.36, 0.045, 0.045, 2.0), (x * 1.04, -0.01, 1.08, 0.04, 0.04, 2.0), (x * 1.06, -0.05, 0.84, 0.035, 0.035, 2.0)], skin, n=10)
        loft(a, [(x * 1.06, -0.05, 0.84, 0.045, 0.045, 2.0), (x * 1.06, -0.05, 0.98, 0.045, 0.045, 2.0)], wrap, n=10)
        blob(a, (x * 1.06, -0.07, 0.78), 0.035, skinD, n=8, rings=4)
        for f in (-1, 0, 1):
            a.seg((x * 1.06 + f * 0.016, -0.08, 0.76), (x * 1.06 + f * 0.02, -0.11, 0.66), 0.012, skinD, w2=0.006)
    # foice de cristal na direita
    a = P['ArmR']
    a.seg((-0.27, -0.08, 0.95), (-0.27, -0.12, 0.35), 0.03, bone)
    for k in range(3):
        loft(a, [(-0.27, -0.1, 0.84 - k * 0.07, 0.035, 0.035, 2.0), (-0.27, -0.1, 0.86 - k * 0.07, 0.035, 0.035, 2.0)], skinD, n=8)
    pts = [(-0.27, -0.08, 0.95), (-0.27, -0.3, 1.02), (-0.27, -0.5, 0.94), (-0.27, -0.6, 0.78)]
    for i in range(3):
        a.seg(pts[i], pts[i + 1], 0.09 - i * 0.025, saltR if i == 0 else salt, w2=0.06 - i * 0.025, d=0.025)
    # pernas de pele com faixas e sandálias de couro
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.1 * side
        loft(l, [(x, 0.0, 0.88, 0.06, 0.06, 2.0), (x, -0.01, 0.5, 0.045, 0.045, 2.0), (x, 0.0, 0.1, 0.035, 0.035, 2.0)], skin, n=10)
        for k in range(3):
            loft(l, [(x, 0.0, 0.16 + k * 0.08, 0.048, 0.048, 2.0), (x, 0.0, 0.2 + k * 0.08, 0.048, 0.048, 2.0)], wrapD, n=10)
        loft(l, [(x, -0.05, 0.0, 0.05, 0.11, 2.3), (x, -0.05, 0.03, 0.05, 0.11, 2.3), (x, -0.02, 0.07, 0.035, 0.05, 2.3)], skinD, n=10)
    # cabeça: crânio de pele seca, turbante e véu, olhos rubros
    h = P['Head']
    h.seg((0, 0.03, 1.42), (0, 0.0, 1.5), 0.035, skin)
    blob(h, (0, -0.03, 1.6), 0.095, skinD, n=12, rings=7, sq=(0.9, 1.0, 1.1))
    for xs in (-1, 1):
        blob(h, (xs * 0.036, -0.115, 1.62), 0.014, glow, n=8, rings=4)
    loft(h, [(0, -0.02, 1.64, 0.11, 0.115, 2.1), (0, -0.01, 1.7, 0.12, 0.125, 2.1), (0, 0.0, 1.76, 0.11, 0.115, 2.1),
             (0, 0.01, 1.8, 0.07, 0.07, 2.1), (0, 0.02, 1.82, 0.0, 0.0)], wrap, n=14)
    h.seg((0, -0.01, 1.68), (0.0, 0.12, 1.4), 0.08, wrapD, w2=0.05, d=0.012)                          # ponta do turbante nas costas
    loft(h, [(0, -0.07, 1.46, 0.08, 0.06, 2.0), (0, -0.09, 1.52, 0.1, 0.06, 2.0), (0, -0.09, 1.58, 0.1, 0.06, 2.0)], wrapD, n=12, arc=(-90, 90))   # véu
    return finish(name, cat, coll, P)


def build_nomade():
    """Monta o Nômade Ressequido na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = nomade(c)
    finally:
        BIG_SIZE = old
    r.location = (110, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


def vidente(coll, name='VidenteAreias', cat='Monsters'):
    """Vidente das Dunas: alta e magra em camadas de véus cor de areia e vermelho, máscara lisa de sal com um único rasgo de luz
    e um terceiro olho aceso na testa, colar de lascas de sal que tilintam, cabelos presos num coque alto de faixas e um
    cajado com uma ampulheta de areia rubra que brilha. Pivôs humanos."""
    veil = mat('SeerVeil', '#c9a27c')
    veilD = mat('SeerVeilDark', '#9a7458')
    red = mat('SeerRed', '#8a3a2e')
    skin = mat('NomadSkin', '#7a5a44')
    mask = mat('SeerMask', '#ece0d6')
    salt = mat('RedSalt', '#e6c2b8', rough=0.35)
    glow = mat('RedSaltGlow', '#ff5a4a', emit=4.0)
    sand = mat('SeerSandGlow', '#ff7a4a', emit=2.2)
    glass = mat('SeerGlass', '#f2e6dc', rough=0.15)
    wood = mat('SeerStaff', '#4a3426')
    P = hparts(1.04)
    b = P['Body']
    # três camadas de véu, a de baixo arrastando
    loft(b, [(0, 0.03, 0.0, 0.36, 0.33, 2.1), (0, 0.02, 0.35, 0.3, 0.27, 2.1), (0, 0.0, 0.8, 0.2, 0.16, 2.1), (0, 0.0, 0.96, 0.17, 0.13, 2.1)],
         [veilD, veil, veil], n=18, caps=False)
    loft(b, [(0, 0.02, 0.48, 0.3, 0.27, 2.1), (0, 0.01, 0.75, 0.23, 0.19, 2.1), (0, 0.0, 1.0, 0.18, 0.14, 2.1)], red, n=18, caps=False, arc=(40, 320))
    loft(b, [(0, 0.0, 0.95, 0.17, 0.13, 2.1), (0, 0.0, 1.2, 0.18, 0.13, 2.1), (0, 0.0, 1.38, 0.2, 0.13, 2.1), (0, 0.0, 1.44, 0.1, 0.08, 2.1)],
         veil, n=16)
    rnd = random.Random(28)
    for k in range(10):   # pontas do véu de baixo
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 10
        b.seg((math.cos(a) * 0.35, 0.03 + math.sin(a) * 0.32, 0.12), (math.cos(a) * 0.38, 0.03 + math.sin(a) * 0.36, 0.0), 0.12, veilD, w2=0.03, d=0.01)
    # colar de lascas de sal
    for k in range(9):
        t = math.radians(-70 + k * 17.5) - math.pi / 2
        x, y = math.cos(t) * 0.17, math.sin(t) * 0.12 - 0.01
        z = 1.36 - 0.1 * math.cos(math.radians(-70 + k * 17.5)) ** 4
        b.gem((x, y - 0.01, z - 0.04), 0.018, 0.07 + 0.03 * (k % 2), salt)
    b.gem((0, -0.15, 1.22), 0.03, 0.09, glow)
    # xale vermelho caindo pelas costas
    b.seg((0, 0.1, 1.42), (0, 0.24, 0.5), 0.34, red, w2=0.24, d=0.015)
    # braços longos em mangas largas, mãos de pele escura
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.26 * side
        loft(a, [(x, 0.0, 1.4, 0.07, 0.07, 2.0), (x * 1.05, -0.03, 1.12, 0.08, 0.08, 2.0), (x * 1.08, -0.08, 0.92, 0.12, 0.11, 2.0),
                 (x * 1.1, -0.1, 0.86, 0.13, 0.12, 2.0)], veil, n=14, caps=False)
        loft(a, [(x * 1.1, -0.1, 0.86, 0.13, 0.12, 2.0), (x * 1.1, -0.1, 0.85, 0.1, 0.1, 2.0), (x * 1.1, -0.1, 0.9, 0.04, 0.04, 2.0)], red, n=14, caps=False)
        a.seg((x * 1.1, -0.1, 0.9), (x * 1.1, -0.12, 0.76), 0.03, skin, w2=0.026)
        blob(a, (x * 1.1, -0.13, 0.74), 0.03, skin, n=8, rings=4)
        for f in (-1, 0, 1):
            a.seg((x * 1.1 + f * 0.015, -0.14, 0.72), (x * 1.1 + f * 0.02, -0.17, 0.63), 0.01, skin, w2=0.005)
        for k in range(3):   # pulseiras de sal
            loft(a, [(x * 1.1, -0.11, 0.8 + k * 0.03, 0.032, 0.032, 2.0), (x * 1.1, -0.11, 0.81 + k * 0.03, 0.032, 0.032, 2.0)], salt, n=8)
    # cajado com ampulheta de areia rubra
    a = P['ArmR']
    gx, gy = -0.29, -0.15
    a.seg((gx, gy, 0.0), (gx, gy, 1.62), 0.028, wood)
    for zz in (1.62, 1.98):
        loft(a, [(gx, gy, zz - 0.02, 0.08, 0.08, 2.0), (gx, gy, zz + 0.02, 0.08, 0.08, 2.0)], wood, n=10)
    for k in range(3):
        t = 2 * math.pi * k / 3
        a.seg((gx + math.cos(t) * 0.07, gy + math.sin(t) * 0.07, 1.62), (gx + math.cos(t) * 0.07, gy + math.sin(t) * 0.07, 1.98), 0.014, wood)
    # ampulheta sem vidro opaco: só a areia acesa, que é o que se lê de longe
    loft(a, [(gx, gy, 1.64, 0.055, 0.055, 2.0), (gx, gy, 1.75, 0.03, 0.03, 2.0), (gx, gy, 1.79, 0.012, 0.012, 2.0)], sand, n=10)
    loft(a, [(gx, gy, 1.81, 0.012, 0.012, 2.0), (gx, gy, 1.86, 0.02, 0.02, 2.0), (gx, gy, 1.88, 0.0, 0.0)], sand, n=10)
    a.seg((gx, gy, 1.79), (gx, gy, 1.81), 0.012, glass)
    a.gem((gx, gy, 2.06), 0.03, 0.1, glow)
    # pés descalços sob o véu
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.1 * side
        loft(l, [(x, -0.08, 0.0, 0.04, 0.09, 2.3), (x, -0.08, 0.03, 0.04, 0.09, 2.3), (x, -0.03, 0.07, 0.035, 0.045, 2.3), (x, 0.0, 0.3, 0.035, 0.035, 2.0)], skin, n=10)
    # cabeça: máscara lisa de sal com rasgo de luz, terceiro olho e coque alto de faixas
    h = P['Head']
    h.seg((0, 0.02, 1.43), (0, 0.0, 1.52), 0.035, skin)
    blob(h, (0, -0.02, 1.62), 0.1, veilD, n=12, rings=7, sq=(0.9, 1.0, 1.15))
    loft(h, [(0, -0.07, 1.5, 0.07, 0.05, 2.0), (0, -0.1, 1.58, 0.085, 0.05, 2.0), (0, -0.1, 1.68, 0.085, 0.05, 2.0),
             (0, -0.08, 1.74, 0.06, 0.04, 2.0)], mask, n=12, arc=(-85, 85))
    h.seg((-0.055, -0.15, 1.625), (0.055, -0.15, 1.625), 0.012, glow, d=0.01)                        # rasgo de luz
    h.gem((0, -0.14, 1.71), 0.018, 0.05, glow)                                                      # terceiro olho
    loft(h, [(0, 0.04, 1.7, 0.07, 0.07, 2.0), (0, 0.05, 1.8, 0.065, 0.065, 2.0), (0, 0.04, 1.92, 0.045, 0.045, 2.0),
             (0, 0.03, 1.96, 0.0, 0.0)], red, n=12)
    for k in range(3):
        loft(h, [(0, 0.045, 1.74 + k * 0.06, 0.072, 0.072, 2.0), (0, 0.045, 1.76 + k * 0.06, 0.072, 0.072, 2.0)], veil, n=12)
    loft(h, [(0, 0.04, 1.6, 0.13, 0.12, 2.0), (0, 0.06, 1.72, 0.12, 0.11, 2.0), (0, 0.08, 1.78, 0.06, 0.06, 2.0)], veil, n=14, arc=(70, 290))   # véu da cabeça
    return finish(name, cat, coll, P)


def build_vidente():
    """Monta a Vidente das Areias na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = vidente(c)
    r.location = (114, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


def tirano_sal(coll, name='TiranoSalRubro', cat='Monsters'):
    """Chefe das Dunas: rei esculpido em sal rubro e arenito, largo e pesado, com rachaduras acesas no peito, manto de arenito
    rasgado nas costas e barba de cristais. A peça marcante: uma coroa-espinha de cristal rubro gigante que brota das costas e
    sobe acima da cabeça, torta para um lado. Marreta de pedra com cristais na direita. Pivôs humanos."""
    salt = mat('RedSalt', '#e6c2b8', rough=0.35)
    saltR = mat('RedSaltDeep', '#c0605a', rough=0.35)
    stone = mat('TyrantSandstone', '#a8735a', rough=0.95)
    stoneD = mat('TyrantSandstoneDark', '#7a4e3e', rough=0.95)
    cloak = mat('TyrantCloak', '#6e2e28')
    glow = mat('RedSaltGlow', '#ff5a4a', emit=4.0)
    vein = mat('TyrantVein', '#ff7a4a', emit=2.0)
    P = hparts(1.0)
    b = P['Body']
    # tronco de blocos de arenito com sal
    b.ico((0, 0.0, 1.2), (0.3, 0.22, 0.26), stone, jit=0.12, seed=571, m2=stoneD)
    b.ico((0, -0.02, 0.96), (0.24, 0.19, 0.16), stoneD, jit=0.12, seed=572)
    b.ico((0, 0.02, 1.38), (0.34, 0.22, 0.1), saltR, jit=0.15, seed=573)
    for k in range(6):   # rachaduras acesas no peito
        a = math.radians(-60 + k * 24)
        b.seg((0, -0.2, 1.22), (math.sin(a) * 0.22, -0.2 + abs(math.sin(a)) * 0.05, 1.22 + math.cos(a) * 0.16), 0.02, vein, w2=0.006, d=0.02)
    b.gem((0, -0.22, 1.22), 0.05, 0.12, glow)
    # saiote de placas de arenito
    for k in range(7):
        a = -math.pi / 2 + math.radians(-75 + k * 25)
        b.seg((math.cos(a) * 0.2, math.sin(a) * 0.16, 0.92), (math.cos(a) * 0.3, math.sin(a) * 0.24, 0.6), 0.1, stone if k % 2 else stoneD, w2=0.12, d=0.03)
    # manto de arenito rasgado nas costas
    b.seg((0, 0.2, 1.42), (0, 0.34, 0.28), 0.6, cloak, w2=0.7, d=0.025)
    for k in range(6):
        x = -0.3 + k * 0.12
        b.seg((x, 0.335, 0.34), (x * 1.06, 0.35, 0.16 - 0.06 * (k % 2)), 0.09, cloak, w2=0.02, d=0.015)
    # coroa-espinha de cristal brotando das costas, torta para a esquerda
    _crystal_cluster(b, (0.06, 0.3, 1.36), 7, 0.62, saltR, seed=574, up=(0.3, 0.75, 1))
    _crystal_cluster(b, (-0.16, 0.28, 1.34), 4, 0.36, salt, seed=575, up=(-0.4, 0.7, 1))
    blob(b, (0.04, 0.27, 1.4), 0.07, glow, n=8, rings=5)
    # ombros de pedra com sal
    for xs in (-1, 1):
        b.ico((xs * 0.34, 0.0, 1.4), (0.16, 0.16, 0.11), stoneD, jit=0.2, seed=576 + xs)
        _crystal_cluster(b, (xs * 0.38, 0.02, 1.48), 3, 0.22, salt, seed=578 + xs, up=(xs * 0.5, 0.1, 1))
    # braços grossos de pedra
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.36 * side
        a.ico((x, 0.0, 1.2), (0.1, 0.1, 0.16), stone, jit=0.15, seed=580 + side)
        a.ico((x * 1.04, -0.03, 0.94), (0.11, 0.11, 0.14), stoneD, jit=0.15, seed=582 + side)
        a.ico((x * 1.05, -0.06, 0.74), (0.1, 0.1, 0.08), stone, jit=0.15, seed=584 + side)                 # punho
        a.seg((x * 1.04 + side * 0.06, -0.08, 1.05), (x * 1.04 + side * 0.07, -0.1, 0.86), 0.012, vein, d=0.012)
    # marreta de pedra com cristais na direita
    a = P['ArmR']
    a.seg((-0.38, -0.08, 0.95), (-0.38, -0.12, 0.1), 0.05, stoneD)
    a.ico((-0.38, -0.12, 0.12), (0.2, 0.16, 0.14), stone, jit=0.15, seed=586, m2=stoneD)
    _crystal_cluster(a, (-0.38, -0.12, 0.18), 5, 0.3, saltR, seed=587, up=(0, -0.4, 1))
    a.gem((-0.38, -0.28, 0.12), 0.04, 0.1, glow)
    # pernas de pedra
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.14 * side
        l.ico((x, 0.0, 0.72), (0.11, 0.11, 0.18), stone, jit=0.15, seed=590 + side)
        l.ico((x, -0.01, 0.4), (0.1, 0.1, 0.18), stoneD, jit=0.15, seed=592 + side)
        l.ico((x, -0.05, 0.08), (0.12, 0.17, 0.08), stone, jit=0.15, seed=594 + side)
    # cabeça: máscara de pedra, olhos acesos, barba de cristais
    h = P['Head']
    h.ico((0, -0.06, 1.64), (0.14, 0.14, 0.15), stoneD, jit=0.1, seed=596)
    h.ico((0, -0.15, 1.64), (0.12, 0.06, 0.13), salt, jit=0.12, seed=598)                       # máscara de sal
    h.box((0, -0.21, 1.7), (0.24, 0.05, 0.04), stoneD, top=(0.85, 1))                            # sobrolho
    for xs in (-1, 1):
        h.box((xs * 0.05, -0.215, 1.65), (0.055, 0.02, 0.026), glow)
    _crystal_cluster(h, (0, -0.15, 1.52), 5, 0.2, saltR, seed=597, up=(0, -0.4, -1))
    _crystal_cluster(h, (0, -0.04, 1.76), 3, 0.18, saltR, seed=599, up=(0, 0.2, 1))             # pontas da coroa na testa
    return finish(name, cat, coll, P)


def build_tirano():
    """Monta o Tirano de Sal Rubro na coleção Monsters (facetado: pedra e cristal) e devolve o nome."""
    c = collection('Monsters')
    r = tirano_sal(c)
    r.location = (118, 10, 0)
    midpoly(r, level=0, sharp_deg=35)
    return r.name


# ================================================================ Pântano Lúgubre
def sanguessuga(coll, name='SanguessugaLugubre', cat='Monsters'):
    """Sanguessuga do tamanho de um homem: corpo gordo em anéis, verde-oliva escuro por cima e ventre claro, pintas pálidas
    acesas ao longo das costas, bolhas de lodo, seis abas carnudas nas laterais (Leg0..5, ondulam) e a cabeça é uma ventosa
    redonda com anel de dentes. Corpo ao longo de -Y (frente)."""
    skin = mat('LeechSkin', '#3c4a32')
    skinD = mat('LeechSkinDark', '#2a3424')
    belly = mat('LeechBelly', '#8a8a62')
    spot = mat('LeechSpotGlow', '#d8f08a', emit=2.5)
    mouth = mat('LeechMouth', '#5a2a2a')
    fang = mat('Fang', '#e8e2d0')
    mud = mat('PeatMud', '#3e3326')
    b = B()
    # corpo em anéis, deitado ao longo de -Y (tf: z local → -Y)
    b.tf(loc=(0, 0.95, 0.3), rot=(90, 0, 0))
    rings = []
    N = 9
    for k in range(N + 1):
        t = k / N
        r = 0.08 + 0.3 * math.sin(math.pi * (0.12 + 0.8 * t)) ** 0.8
        rings.append((0, 0.03 * math.sin(t * 7), t * 1.75, r * 1.05, r * 0.82, 2.0))
    rings = [(0, 0, -0.04, 0.0, 0.0)] + rings
    loft(b, rings, skin, n=16)
    for k in range(1, N):   # sulcos entre os anéis
        t = k / N
        r = 0.08 + 0.3 * math.sin(math.pi * (0.12 + 0.8 * t)) ** 0.8
        loft(b, [(0, 0.03 * math.sin(t * 7), t * 1.75 - 0.012, r * 1.07, r * 0.84, 2.0), (0, 0.03 * math.sin(t * 7), t * 1.75 + 0.012, r * 1.07, r * 0.84, 2.0)],
             skinD, n=16)
    b.reset()
    # ventre claro achatado
    loft(b, [(0, 0.9, 0.04, 0.12, 0.05, 2.0), (0, 0.4, 0.03, 0.28, 0.06, 2.0), (0, -0.3, 0.03, 0.3, 0.06, 2.0), (0, -0.75, 0.06, 0.16, 0.05, 2.0)],
         belly, n=12)
    # pintas acesas e bolhas de lodo nas costas
    rnd = random.Random(29)
    for k in range(7):
        y = 0.7 - k * 0.22
        for xs in (-1, 1):
            blob(b, (xs * 0.1, y, 0.56 + 0.06 * math.sin(k)), 0.025, spot, n=6, rings=3, sq=(1.0, 1.4, 0.5))
    for k in range(5):
        blob(b, (0.15 * (rnd.random() - 0.5), 0.6 - k * 0.3, 0.6), 0.04 + 0.03 * rnd.random(), mud, n=8, rings=4)
    # cabeça: ventosa redonda com anel de dentes
    h = B()
    h.tf(loc=(0, -0.72, 0.3), rot=(90, 0, 0))                                             # z local → -Y (frente)
    loft(h, [(0, 0.0, 0.0, 0.0, 0.0), (0, 0.0, 0.02, 0.16, 0.15, 2.0), (0, 0.01, 0.16, 0.21, 0.19, 2.0), (0, 0.02, 0.27, 0.25, 0.22, 2.0),
             (0, 0.02, 0.31, 0.21, 0.18, 2.0)], skin, n=16, caps=False)
    loft(h, [(0, 0.02, 0.31, 0.21, 0.18, 2.0), (0, 0.02, 0.29, 0.11, 0.09, 2.0), (0, 0.02, 0.22, 0.0, 0.0)], mouth, n=16, caps=False)
    for k in range(12):
        t = 2 * math.pi * k / 12
        c = (math.cos(t) * 0.16, 0.02 + math.sin(t) * 0.14, 0.3)
        h.seg(c, (c[0] * 0.5, 0.02 + (c[1] - 0.02) * 0.5, 0.25), 0.03, fang, w2=0.004)
    h.reset()
    parts = [('Head', h, (0, -0.75, 0.3))]
    # abas carnudas laterais
    for i in range(6):
        side = 1 if i < 3 else -1
        y = -0.45 + (i % 3) * 0.45
        l = B()
        l.seg((side * 0.25, y, 0.22), (side * 0.48, y + 0.06, 0.06), 0.2, skinD, w2=0.08, d=0.03)
        parts.append(('Leg%d' % i, l, (side * 0.25, y, 0.22)))
    return finish_custom(name, cat, coll, b, parts)


def build_sanguessuga():
    """Monta a Sanguessuga Lúgubre na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto e sem subdivisão
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = sanguessuga(c)
    finally:
        BIG_SIZE = old
    r.location = (122, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


def ogro_lodo(coll, name='OgroLodo', cat='Monsters'):
    """Ogro gordo do pântano: pele cinza-esverdeada coberta de lodo que escorre, barriga enorme, cabeça pequena e baixa com
    presas e olhos amarelos, musgo e juncos crescendo nos ombros, folhas de nenúfar grudadas, tanga de juncos trançados e um
    machado de pedra chata amarrada num galho torto. Pivôs humanos."""
    skin = mat('OgreSkin', '#5e6650')
    skinD = mat('OgreSkinDark', '#454c3a')
    belly = mat('OgreBelly', '#7d8266')
    mud = mat('PeatMud', '#3e3326')
    moss = mat('PeatMoss', '#4a5a2a')
    reed = mat('Reed', '#8a8a4a')
    pad = mat('LilyPad', '#3f6a34')
    fang = mat('Fang', '#e8e2d0')
    eye = mat('OgreEyeGlow', '#ffe06a', emit=3.5)
    stone = mat('OgreStone', '#6a6a62', rough=0.95)
    wood = mat('Wood', '#6b4a2e')
    rope = mat('BruteRope', '#8a7457')
    P = hparts(1.0)
    b = P['Body']
    # tronco: barriga enorme, peito largo, ombros caídos
    loft(b, [(0, 0.0, 0.8, 0.0, 0.0), (0, 0.0, 0.82, 0.24, 0.2, 2.0), (0, -0.06, 0.98, 0.36, 0.34, 2.0), (0, -0.07, 1.12, 0.38, 0.35, 2.0),
             (0, -0.02, 1.3, 0.34, 0.26, 2.0), (0, 0.02, 1.42, 0.3, 0.2, 2.0), (0, 0.03, 1.48, 0.12, 0.1, 2.0)], skin, n=18)
    blob(b, (0, -0.28, 1.04), 0.2, belly, n=12, rings=7, sq=(1.3, 0.5, 1.1))
    blob(b, (0, -0.37, 1.02), 0.025, skinD, n=6, rings=3)                                          # umbigo
    # lodo escorrendo
    rnd = random.Random(30)
    for k in range(8):
        a = -math.pi / 2 + 2 * math.pi * k / 8 + 0.3
        x, y = math.cos(a) * 0.32, -0.04 + math.sin(a) * 0.28
        z = 1.3 - 0.1 * rnd.random()
        b.seg((x, y, z), (x * 1.05, y * 1.05, z - 0.2 - 0.12 * rnd.random()), 0.05, mud, w2=0.015, d=0.035)
    # tanga de juncos
    loft(b, [(0, 0.0, 0.82, 0.25, 0.21, 2.0), (0, 0.0, 0.88, 0.27, 0.23, 2.0)], rope, n=16)
    for k in range(14):
        a = -math.pi / 2 + 2 * math.pi * k / 14
        b.seg((math.cos(a) * 0.26, math.sin(a) * 0.22, 0.84), (math.cos(a) * 0.3, math.sin(a) * 0.26, 0.56 - 0.05 * (k % 2)), 0.035, reed, w2=0.012, d=0.012)
    # ombros de musgo com juncos e nenúfares
    for xs in (-1, 1):
        b.ico((xs * 0.28, 0.02, 1.44), (0.16, 0.14, 0.07), moss, jit=0.25, seed=300 + xs)
        for k in range(4):
            b.seg((xs * (0.24 + k * 0.03), 0.06, 1.46), (xs * (0.28 + k * 0.05), 0.1 + 0.02 * k, 1.68 + 0.05 * (k % 2)), 0.016, reed, w2=0.006)
        loft(b, [(xs * 0.2, -0.16, 1.36, 0.07, 0.06, 2.0), (xs * 0.2, -0.165, 1.37, 0.07, 0.06, 2.0)], pad, n=10, arc=(30, 330))
    # braços grossos, mãos enormes
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.36 * side
        blob(a, (x, 0.0, 1.38), 0.11, skin, n=10, rings=6)
        loft(a, [(x, 0.0, 1.36, 0.1, 0.1, 2.0), (x * 1.04, -0.02, 1.08, 0.085, 0.085, 2.0), (x * 1.06, -0.05, 0.86, 0.1, 0.1, 2.0),
                 (x * 1.07, -0.06, 0.74, 0.08, 0.08, 2.0)], skin, n=12)
        blob(a, (x * 1.07, -0.08, 0.68), 0.08, skinD, n=10, rings=6, sq=(1.0, 1.1, 0.9))
        for f in range(3):
            a.seg((x * 1.07 + (f - 1) * 0.04, -0.14, 0.66), (x * 1.07 + (f - 1) * 0.045, -0.17, 0.58), 0.03, skinD, w2=0.02)
        a.seg((x * 1.05, -0.04, 1.2), (x * 1.06, -0.06, 1.0), 0.035, mud, w2=0.012, d=0.03)
    # machado de pedra chata num galho torto
    a = P['ArmR']
    pts = [(-0.39, -0.08, 0.95), (-0.4, -0.1, 0.65), (-0.38, -0.14, 0.35), (-0.4, -0.16, 0.12)]
    for i in range(3):
        a.seg(pts[i], pts[i + 1], 0.045, wood)
    a.ico((-0.4, -0.3, 0.2), (0.05, 0.2, 0.17), stone, jit=0.15, seed=305)
    for k in range(2):
        loft(a, [(-0.4, -0.16, 0.16 + k * 0.08, 0.055, 0.055, 2.0), (-0.4, -0.16, 0.19 + k * 0.08, 0.055, 0.055, 2.0)], rope, n=8)
    # pernas curtas e grossas
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.15 * side
        loft(l, [(x, 0.0, 0.9, 0.0, 0.0), (x, 0.0, 0.86, 0.13, 0.13, 2.0), (x, -0.01, 0.5, 0.12, 0.12, 2.0), (x, 0.0, 0.14, 0.1, 0.1, 2.0)], skin, n=12)
        loft(l, [(x, -0.06, 0.0, 0.12, 0.17, 2.2), (x, -0.06, 0.08, 0.12, 0.17, 2.2), (x, -0.02, 0.16, 0.1, 0.11, 2.1), (x, 0.0, 0.2, 0.0, 0.0)], skinD, n=12)
        l.seg((x, 0.0, 0.42), (x * 1.1, -0.02, 0.22), 0.04, mud, w2=0.012, d=0.03)
    # cabeça pequena e baixa, presas, olhos amarelos, juba de musgo
    h = P['Head']
    blob(h, (0, -0.16, 1.5), 0.13, skin, n=12, rings=7, sq=(1.05, 1.0, 0.9))
    loft(h, [(0, -0.2, 1.38, 0.1, 0.07, 2.0), (0, -0.26, 1.42, 0.12, 0.08, 2.0), (0, -0.28, 1.48, 0.11, 0.07, 2.0)], skinD, n=12)    # queixada
    for xs in (-1, 1):
        h.seg((xs * 0.07, -0.32, 1.42), (xs * 0.085, -0.33, 1.53), 0.03, fang, w2=0.006)
        blob(h, (xs * 0.05, -0.28, 1.56), 0.02, eye, n=8, rings=4)
        h.seg((xs * 0.02, -0.29, 1.59), (xs * 0.1, -0.27, 1.58), 0.03, skinD, w2=0.015)
    h.ico((0, -0.08, 1.6), (0.13, 0.12, 0.05), moss, jit=0.3, seed=310)
    for k in range(3):
        h.seg((-0.05 + k * 0.05, -0.08, 1.62), (-0.07 + k * 0.07, -0.04, 1.78), 0.014, reed, w2=0.005)
    return finish(name, cat, coll, P)


def build_ogro():
    """Monta o Ogro do Lodo na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = ogro_lodo(c)
    finally:
        BIG_SIZE = old
    r.location = (126, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


def lamentadora(coll, name='Lamentadora', cat='Monsters'):
    """Afogada que voltou chorando: vestido pálido verde-água que afina em fiapos no lugar das pernas, cabelo negro e molhado
    caindo na frente do rosto, boca aberta num grito escuro com luz fria por dentro, algas enroscadas, braços longos esticados
    para a frente e três gotas de luz que orbitam (Orb0..2). Rig do espectro (Hover)."""
    gown = mat('WailGown', '#9fc2b4')
    gownD = mat('WailGownDark', '#5e7e74')
    skin = mat('WailSkin', '#c2d6cc')
    hair = mat('WailHair', '#1e2a26')
    weed = mat('Seaweed', '#2f5a3a')
    void = mat('ShroudVoid', '#14110f')
    glow = mat('WailGlow', '#c8fff0', emit=4.5)
    b = B()
    # vestido que afina em fiapos
    loft(b, [(0, 0.08, 0.3, 0.06, 0.06, 2.0), (0, 0.06, 0.55, 0.22, 0.2, 2.0), (0, 0.03, 0.9, 0.24, 0.2, 2.0), (0, 0.0, 1.22, 0.17, 0.13, 2.0),
             (0, 0.0, 1.45, 0.19, 0.12, 2.0), (0, 0.0, 1.58, 0.15, 0.1, 2.0), (0, 0.0, 1.64, 0.0, 0.0)],
         [gownD, gownD, gown, gown, gown, gown], n=16)
    rnd = random.Random(31)
    for k in range(9):   # fiapos
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 9
        ca, sa = math.cos(a), math.sin(a)
        b.seg((ca * 0.2, 0.06 + sa * 0.18, 0.62), (ca * 0.12, 0.15 + sa * 0.14 + 0.1, 0.08 + 0.12 * rnd.random()), 0.07, gownD, w2=0.01, d=0.01)
    for k in range(4):   # algas enroscadas
        z = 0.7 + k * 0.18
        b.seg((-0.2 + 0.1 * k, -0.18, z + 0.1), (0.2 - 0.08 * k, -0.16, z - 0.12), 0.025, weed, w2=0.012, d=0.008)
    # pescoço, cabeça baixa à frente, cabelo cobrindo o rosto
    b.seg((0, 0.0, 1.6), (0, -0.05, 1.72), 0.04, skin)
    blob(b, (0, -0.08, 1.82), 0.1, skin, n=12, rings=7, sq=(0.85, 0.95, 1.15))
    blob(b, (0, -0.17, 1.74), 0.04, void, n=10, rings=5, sq=(0.8, 0.5, 1.5))                      # boca no grito
    blob(b, (0, -0.18, 1.74), 0.022, glow, n=8, rings=4, sq=(0.8, 0.5, 1.4))
    loft(b, [(0, -0.07, 1.76, 0.115, 0.115, 2.0), (0, -0.07, 1.86, 0.12, 0.12, 2.0), (0, -0.06, 1.94, 0.09, 0.09, 2.0),
             (0, -0.05, 1.97, 0.0, 0.0)], hair, n=14, arc=(60, 300))
    for k in range(9):   # mechas molhadas caindo na frente e atrás
        t = (k - 4) / 4.0
        x = t * 0.1
        front = k % 3 != 1
        y0, y1 = (-0.17, -0.22) if front else (0.03, 0.14)
        if front and abs(t) < 0.3:
            continue                                                                             # abre a boca
        b.seg((x, y0 + 0.04, 1.92), (x * 1.4, y1, 1.45 - 0.08 * abs(t)), 0.035, hair, w2=0.008, d=0.02)
    for xs in (-1, 1):
        blob(b, (xs * 0.04, -0.17, 1.85), 0.012, glow, n=6, rings=3)                               # olhos por entre o cabelo
    parts = []
    for side, pname in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.17 * side
        loft(a, [(x, 0.0, 1.55, 0.05, 0.05, 2.0), (x * 1.5, -0.2, 1.48, 0.04, 0.04, 2.0), (x * 1.6, -0.45, 1.42, 0.032, 0.032, 2.0)], skin, n=10)
        loft(a, [(x, 0.0, 1.55, 0.07, 0.07, 2.0), (x * 1.3, -0.1, 1.5, 0.07, 0.07, 2.0), (x * 1.4, -0.2, 1.46, 0.09, 0.08, 2.0)], gown, n=12, caps=False)
        a.seg((x * 1.4, -0.2, 1.46), (x * 1.5, -0.12, 1.24), 0.08, gownD, w2=0.01, d=0.01)       # manga pingando
        for f in (-1, 0, 1):
            a.seg((x * 1.6 + f * 0.015, -0.46, 1.42), (x * 1.6 + f * 0.025, -0.58, 1.38), 0.01, skin, w2=0.004)
        parts.append((pname, a, (x, 0, 1.55)))
    for i in range(3):
        o = B()
        o.gem((1.0, 0, 1.62), 0.05, 0.14, glow)
        o.gem((1.0, 0, 1.52), 0.025, 0.06, gown)
        parts.append(('Orb%d' % i, o, (1.0, 0, 1.6)))
    return finish_custom(name, cat, coll, b, parts)


def build_lamentadora():
    """Monta a Lamentadora na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = lamentadora(c)
    r.location = (130, 10, 0)
    midpoly(r, level=0, sharp_deg=50)
    return r.name


def guardiao_afogado(coll, name='GuardiaoAfogado', cat='Monsters'):
    """Estátua-guardiã de um templo que o pântano engoliu e que voltou a andar: pedra cinza-esverdeada lisa de água, cracas e
    algas por todo lado, máscara de pedra com olhos ocos de luz verde-água, um escudo que é uma concha gigante no braço esquerdo
    e um tridente de madeira de deriva com pontas de osso de peixe na direita. Pivôs da sentinela (ombros largos)."""
    stone = mat('DrownStone', '#6a7468', rough=0.9)
    stoneD = mat('DrownStoneDark', '#4c564c', rough=0.9)
    algae = mat('Seaweed', '#2f5a3a')
    moss = mat('PeatMoss', '#4a5a2a')
    barn = mat('Barnacle', '#c8c4b0')
    shell = mat('ClamShell', '#b8a890')
    shellD = mat('ClamShellDark', '#8a7a66')
    wood = mat('Driftwood', '#8a8070')
    bone = mat('OldBone', '#cdbf9c')
    glow = mat('DrownGlow', '#7affd8', emit=4.0)
    P = hparts(1.0)
    b = P['Body']
    loft(b, [(0, 0.0, 0.8, 0.0, 0.0), (0, 0.0, 0.82, 0.2, 0.15, 2.4), (0, 0.0, 1.0, 0.22, 0.16, 2.4), (0, -0.01, 1.25, 0.3, 0.19, 2.4),
             (0, 0.0, 1.42, 0.34, 0.2, 2.4), (0, 0.0, 1.5, 0.16, 0.12, 2.3)], [stoneD, stone, stone, stone, stone], n=16)
    b.box((0, -0.18, 1.22), (0.34, 0.05, 0.3), stoneD, top=(0.8, 1.0))                          # placa do peito
    b.gem((0, -0.21, 1.24), 0.04, 0.1, glow)
    loft(b, [(0, 0.0, 0.8, 0.22, 0.17, 2.4), (0, 0.0, 0.62, 0.26, 0.2, 2.4)], stoneD, n=16, caps=False)   # saiote de pedra
    rnd = random.Random(32)
    for k in range(18):   # cracas
        a = rnd.random() * 2 * math.pi
        z = 0.75 + rnd.random() * 0.7
        rr = 0.24 + 0.08 * (z > 1.2)
        blob(b, (math.cos(a) * rr, math.sin(a) * rr * 0.65, z), 0.02 + 0.012 * rnd.random(), barn, n=6, rings=3, sq=(1.0, 1.0, 0.7))
    for k in range(7):    # algas penduradas
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 7
        b.seg((math.cos(a) * 0.32, math.sin(a) * 0.2, 1.42), (math.cos(a) * 0.3, math.sin(a) * 0.22, 1.0 - 0.1 * rnd.random()), 0.04, algae, w2=0.01, d=0.008)
    for xs in (-1, 1):    # ombreiras de pedra com musgo
        b.ico((xs * 0.38, 0.0, 1.46), (0.15, 0.14, 0.09), stoneD, jit=0.15, seed=320 + xs)
        b.ico((xs * 0.38, 0.02, 1.54), (0.13, 0.12, 0.04), moss, jit=0.25, seed=322 + xs)
    # braços de pedra
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.42 * side
        loft(a, [(x, 0.0, 1.42, 0.09, 0.09, 2.3), (x * 1.02, 0.0, 1.12, 0.08, 0.08, 2.3), (x * 1.03, -0.03, 0.88, 0.09, 0.09, 2.3),
                 (x * 1.04, -0.05, 0.76, 0.07, 0.07, 2.3)], stone, n=12)
        blob(a, (x * 1.04, -0.06, 0.7), 0.075, stoneD, n=10, rings=6)
        for k in range(3):
            blob(a, (x * 1.02 + side * 0.06, -0.04, 1.0 + k * 0.12), 0.018, barn, n=6, rings=3)
    # escudo de concha gigante na esquerda
    a = P['ArmL']
    loft(a, [(0.56, -0.12, 0.62, 0.0, 0.0), (0.56, -0.12, 0.66, 0.12, 0.05, 2.0), (0.57, -0.13, 0.88, 0.28, 0.09, 2.0),
             (0.57, -0.13, 1.1, 0.3, 0.08, 2.0), (0.57, -0.12, 1.2, 0.2, 0.05, 2.0)], shell, n=14)
    for k in range(7):    # estrias da concha
        t = (k - 3) / 3.0
        a.seg((0.56, -0.2, 0.66), (0.57 + t * 0.26, -0.21, 1.16 - 0.06 * abs(t)), 0.018, shellD, w2=0.026, d=0.02)
    # tridente de deriva com pontas de osso de peixe na direita
    a = P['ArmR']
    a.seg((-0.44, -0.1, 0.1), (-0.44, -0.1, 1.85), 0.035, wood)
    for k in (-1, 0, 1):
        a.seg((-0.44 + k * 0.07, -0.1, 1.82 if k else 1.84), (-0.44 + k * 0.09, -0.1, 2.05 if k else 2.12), 0.03, bone, w2=0.004)
    a.seg((-0.52, -0.1, 1.82), (-0.36, -0.1, 1.82), 0.035, wood)
    a.seg((-0.44, -0.12, 1.75), (-0.42, -0.14, 1.55), 0.025, algae, w2=0.008, d=0.008)
    # pernas de pedra
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.15 * side
        loft(l, [(x, 0.0, 0.84, 0.1, 0.1, 2.3), (x, -0.01, 0.48, 0.09, 0.09, 2.3), (x, 0.0, 0.14, 0.085, 0.085, 2.3)], stone, n=12)
        l.box((x, -0.05, 0.06), (0.17, 0.27, 0.12), stoneD, top=(0.85, 0.8))
        blob(l, (x + 0.06 * side, -0.05, 0.4), 0.02, barn, n=6, rings=3)
    # cabeça: máscara de pedra, olhos ocos acesos, crista de concha
    h = P['Head']
    h.seg((0, 0.0, 1.48), (0, 0.0, 1.56), 0.06, stoneD)
    loft(h, [(0, -0.01, 1.54, 0.1, 0.11, 2.4), (0, -0.02, 1.64, 0.12, 0.13, 2.4), (0, -0.01, 1.76, 0.11, 0.12, 2.4), (0, 0.0, 1.82, 0.0, 0.0)], stone, n=14)
    h.box((0, -0.13, 1.68), (0.2, 0.03, 0.04), stoneD, top=(0.85, 1))
    for xs in (-1, 1):
        h.box((xs * 0.045, -0.14, 1.64), (0.04, 0.02, 0.03), glow)
    loft(h, [(0, 0.0, 1.76, 0.02, 0.14, 2.0), (0, 0.04, 1.86, 0.02, 0.16, 2.0), (0, 0.08, 1.9, 0.015, 0.1, 2.0)], shell, n=10)   # crista
    h.seg((0.08, 0.0, 1.78), (0.1, 0.06, 1.52), 0.03, algae, w2=0.008, d=0.008)
    return finish(name, cat, coll, P, piv={'Head': (0, 0, 1.47), 'ArmL': (0.4, 0, 1.45), 'ArmR': (-0.4, 0, 1.45), 'LegL': (0.15, 0, 0.82), 'LegR': (-0.15, 0, 0.82)})


def build_guardiao():
    """Monta o Guardião Afogado na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = guardiao_afogado(c)
    r.location = (134, 10, 0)
    midpoly(r, level=0, sharp_deg=45)
    return r.name


def afogador(coll, name='AfogadorAncestral', cat='Monsters'):
    """Chefe do Pântano: coisa antiga que mora no fundo, corpo largo de carne preto-esverdeada lisa e brilhante, ventre pálido,
    manto de algas pendurado dos ombros, cabeça de peixe abissal com boca larga de dentes-agulha e olhos leitosos, mãos de
    membrana com garras. A peça marcante: uma antena-isca que sai da testa, faz uma curva por cima da cabeça e termina numa luz
    verde-água que pende na frente do rosto. Pivôs humanos."""
    skin = mat('DrownerSkin', '#26352e')
    skinD = mat('DrownerSkinDark', '#18221d')
    belly = mat('DrownerBelly', '#8a9a88')
    fin = mat('DrownerFin', '#3a5a4e')
    algae = mat('Seaweed', '#2f5a3a')
    fang = mat('Fang', '#e8e2d0')
    eye = mat('DrownerEye', '#d8e8e0', emit=1.2)
    lure = mat('DrownerLure', '#7affd8', emit=5.0)
    P = hparts(1.0)
    b = P['Body']
    loft(b, [(0, 0.04, 0.78, 0.0, 0.0), (0, 0.04, 0.8, 0.26, 0.22, 2.0), (0, 0.0, 1.0, 0.34, 0.3, 2.0), (0, 0.0, 1.22, 0.36, 0.28, 2.0),
             (0, 0.04, 1.42, 0.34, 0.24, 2.0), (0, 0.06, 1.5, 0.16, 0.12, 2.0)], skin, n=18)
    loft(b, [(0, -0.2, 0.86, 0.0, 0.0), (0, -0.22, 0.9, 0.18, 0.05, 2.0), (0, -0.28, 1.1, 0.24, 0.06, 2.0), (0, -0.25, 1.32, 0.2, 0.05, 2.0),
             (0, -0.22, 1.4, 0.0, 0.0)], belly, n=14)
    for k in range(5):   # pregas do ventre
        z = 0.96 + k * 0.08
        b.seg((-0.18 + 0.02 * k, -0.29, z), (0.18 - 0.02 * k, -0.29, z), 0.012, skinD, d=0.01)
    # barbatana dorsal ao longo das costas
    for k in range(6):
        z = 0.95 + k * 0.1
        b.seg((0, 0.26 + 0.02 * math.sin(k), z), (0, 0.44 - 0.02 * k, z + 0.12), 0.1, fin, w2=0.02, d=0.012)
    # manto de algas nos ombros
    rnd = random.Random(58)
    for k in range(16):
        a = -math.pi / 2 + math.radians(40 + k * 18)
        ca, sa = math.cos(a), math.sin(a)
        b.seg((ca * 0.34, 0.04 + sa * 0.24, 1.45), (ca * 0.4, 0.06 + sa * 0.3, 0.75 + 0.25 * rnd.random()), 0.06, algae, w2=0.012, d=0.008)
    loft(b, [(0, 0.04, 1.38, 0.38, 0.27, 2.0), (0, 0.04, 1.46, 0.36, 0.25, 2.0)], algae, n=18)
    # braços longos, mãos de membrana
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.36 * side
        blob(a, (x, 0.02, 1.4), 0.1, skin, n=10, rings=6)
        loft(a, [(x, 0.02, 1.38, 0.085, 0.085, 2.0), (x * 1.04, 0.0, 1.08, 0.075, 0.075, 2.0), (x * 1.06, -0.04, 0.82, 0.07, 0.07, 2.0),
                 (x * 1.07, -0.06, 0.7, 0.055, 0.055, 2.0)], skin, n=12)
        a.seg((x * 1.04 + side * 0.06, 0.02, 1.2), (x * 1.06 + side * 0.12, 0.04, 0.95), 0.12, fin, w2=0.02, d=0.01)   # barbatana do antebraço
        for f in range(4):
            t = (f - 1.5) / 1.5
            p0 = (x * 1.07 + t * 0.04, -0.07, 0.68)
            p1 = (x * 1.07 + t * 0.1, -0.12, 0.5)
            a.seg(p0, p1, 0.018, skinD, w2=0.01)
            a.seg((p1[0], p1[1], p1[2] + 0.01), (p1[0] + t * 0.01, p1[1] - 0.04, p1[2] - 0.06), 0.012, fang, w2=0.003)
        a.seg((x * 1.07 - 0.06, -0.1, 0.6), (x * 1.07 + 0.06, -0.1, 0.6), 0.1, fin, w2=0.14, d=0.008)                  # membrana
    # pernas grossas e curtas, pés de nadadeira
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.15 * side
        loft(l, [(x, 0.0, 0.88, 0.13, 0.13, 2.0), (x, -0.01, 0.5, 0.11, 0.11, 2.0), (x, 0.0, 0.14, 0.09, 0.09, 2.0)], skin, n=12)
        l.seg((x, -0.02, 0.05), (x * 1.1, -0.28, 0.02), 0.2, fin, w2=0.24, d=0.035)
    # cabeça de peixe abissal
    h = P['Head']
    loft(h, [(0, 0.04, 1.44, 0.16, 0.14, 2.0), (0, -0.06, 1.52, 0.2, 0.2, 2.0), (0, -0.12, 1.64, 0.18, 0.2, 2.0), (0, -0.08, 1.76, 0.12, 0.14, 2.0),
             (0, -0.02, 1.8, 0.0, 0.0)], skin, n=16)
    loft(h, [(0, -0.12, 1.44, 0.15, 0.1, 2.0), (0, -0.24, 1.5, 0.17, 0.1, 2.0), (0, -0.28, 1.56, 0.15, 0.06, 2.0)], skinD, n=14)   # mandíbula
    for k in range(9):   # dentes-agulha
        t = (k - 4) / 4.0
        x = t * 0.14
        y = -0.28 + 0.06 * t * t
        h.seg((x, y, 1.56), (x * 1.05, y - 0.03, 1.66 - 0.03 * abs(t)), 0.02, fang, w2=0.003)
        h.seg((x, y + 0.02, 1.6), (x * 1.05, y - 0.02, 1.52), 0.014, fang, w2=0.003)
    for xs in (-1, 1):
        blob(h, (xs * 0.15, -0.16, 1.68), 0.045, eye, n=10, rings=5)
        h.seg((xs * 0.12, -0.04, 1.62), (xs * 0.24, 0.06, 1.66), 0.08, fin, w2=0.015, d=0.01)                 # guelras
    # antena-isca: sai da testa, curva por cima e pende na frente
    pts = [(0, -0.12, 1.76), (0, -0.08, 1.95), (0, -0.2, 2.12), (0, -0.4, 2.14), (0, -0.55, 2.02), (0, -0.6, 1.86)]
    for i in range(len(pts) - 1):
        h.seg(pts[i], pts[i + 1], 0.04 - i * 0.005, skinD)
    blob(h, (0, -0.6, 1.8), 0.07, lure, n=12, rings=7, sq=(1.0, 1.0, 1.2))
    blob(h, (0, -0.6, 1.8), 0.1, fin, n=10, rings=6, sq=(1.0, 1.0, 0.25))
    return finish(name, cat, coll, P)


def build_afogador():
    """Monta o Afogador Ancestral na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = afogador(c)
    r.location = (138, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


# ================================================================ Cidadela Partida
def _ember_crack(b, p0, p1, m, w=0.025, seed=0, n=4):
    """Rachadura de brasa em zigue-zague de p0 a p1 (segmentos finos e acesos)."""
    rnd = random.Random(seed)
    pts = [p0]
    for i in range(1, n):
        t = i / n
        pts.append(tuple(p0[k] + (p1[k] - p0[k]) * t + (rnd.random() - 0.5) * 0.06 * (k != 1) for k in range(3)))
    pts.append(p1)
    for i in range(n):
        b.seg(pts[i], pts[i + 1], w, m, w2=w * 0.7, d=0.02)


def sentinela_partida(coll, name='SentinelaPartida', cat='Monsters'):
    """Vigia de pedra da Cidadela, montado com os restos de uma coluna partida e mantido de pé pela brasa: o fuste canelado
    racha em duas metades desencontradas (a esquerda mais alta e torta) com um núcleo de brasa entre elas e lascas soltas
    flutuando na fenda; um lintel quebrado pesa sobre o ombro esquerdo; o capitel partido em diagonal serve de cabeça, com
    uma fresta de brasa por olho e brasa vazando do topo quebrado. Juntas de brasa no pescoço, cotovelos e joelhos. Braço
    esquerdo termina num punho de rocha rachada; o direito segura um estilhaço de obelisco com veio aceso. Pivôs da sentinela."""
    stone = mat('CitadelStone', '#4a4a50', rough=0.95)
    stoneD = mat('CitadelStoneDark', '#34343a', rough=0.95)
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    soot = mat('CitadelSoot', '#2a2624', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    P = hparts(1.0)
    b = P['Body']
    # quadril: plinto de basalto chanfrado
    b.box((0, 0.0, 0.8), (0.4, 0.3, 0.14), basalt, top=(0.85, 0.82))
    b.box((0.02, 0.0, 0.89), (0.36, 0.27, 0.05), stoneD, top=(0.95, 0.95))
    # fuste em duas metades desencontradas (cada uma com caneluras), núcleo de brasa no meio
    for xs, rot, dz, top in ((1, (0, -6, 4), -0.03, 1.4), (-1, (3, 7, -3), 0.04, 1.5)):
        b.tf(loc=(xs * 0.035, 0.0, 0.9 + dz), rot=rot)
        loft(b, [(0, 0.0, 0.0, 0.23, 0.19, 2.0), (0, 0.0, 0.25, 0.235, 0.195, 2.0), (0, 0.0, top - 1.0, 0.25, 0.2, 2.0),
                 (0, 0.0, top - 0.93, 0.27, 0.22, 2.0)], [stone, stone, stoneD], n=20, arc=((0, 180) if xs > 0 else (180, 360)))
        for k in range(6):   # caneluras em relevo
            a = math.radians(15 + k * 27) if xs > 0 else math.radians(195 + k * 27)
            a -= math.pi / 2
            b.seg((math.cos(a) * 0.235, math.sin(a) * 0.195, 0.05), (math.cos(a) * 0.25, math.sin(a) * 0.205, top - 1.04), 0.024, stoneD, d=0.022)
        # tampa quebrada da metade: lascas irregulares em cima
        for k in range(3):
            b.ico((xs * (0.07 + k * 0.06), -0.05 + k * 0.05, top - 0.92 + (k % 2) * 0.03), (0.08, 0.07, 0.04), stoneD, jit=0.35, seed=350 + k + xs * 7)
        b.reset()
    loft(b, [(0, 0.0, 0.9, 0.0, 0.0), (0, 0.0, 0.94, 0.05, 0.13, 2.0), (0, 0.0, 1.2, 0.07, 0.16, 2.0), (0, 0.0, 1.42, 0.05, 0.12, 2.0),
             (0, 0.0, 1.46, 0.0, 0.0)], core, n=10)
    _ember_crack(b, (0.14, -0.2, 1.36), (0.2, -0.17, 1.02), ember, seed=330, n=5)
    _ember_crack(b, (-0.16, -0.19, 1.25), (-0.12, -0.2, 0.98), ember, w=0.018, seed=331, n=4)
    # lascas soltas flutuando na fenda, com a face de baixo acesa
    for k, (x, y, z) in enumerate(((0.0, -0.24, 1.3), (0.02, -0.27, 1.12), (-0.01, 0.22, 1.24))):
        b.ico((x, y, z), (0.045, 0.035, 0.05), stone, jit=0.35, seed=360 + k, m2=ember, share=0.2)
    # lintel quebrado sobre o ombro esquerdo (a peça pesada e torta)
    b.tf(loc=(0.3, 0.02, 1.5), rot=(4, -14, 8))
    b.box((0, 0, 0), (0.42, 0.3, 0.13), stoneD, top=(0.92, 0.9))
    b.box((0.02, 0, 0.085), (0.36, 0.26, 0.04), stone, top=(0.9, 0.9))
    b.seg((-0.18, -0.152, -0.02), (0.15, -0.152, 0.03), 0.012, ember, d=0.006)
    b.reset()
    b.ico((0.47, 0.03, 1.44), (0.08, 0.09, 0.07), stone, jit=0.3, seed=365)
    # ombro direito: monte de entulho menor
    b.ico((-0.33, 0.0, 1.44), (0.12, 0.12, 0.09), stoneD, jit=0.3, seed=366)
    b.ico((-0.4, 0.05, 1.52), (0.06, 0.06, 0.05), stone, jit=0.35, seed=367)
    b.ico((-0.27, -0.06, 1.5), (0.05, 0.05, 0.04), soot, jit=0.35, seed=368)
    # fuligem escorrendo das rachaduras nas costas
    for k in range(4):
        b.seg((-0.12 + k * 0.08, 0.205, 1.38 - k * 0.04), (-0.13 + k * 0.08, 0.215, 1.0 + k * 0.03), 0.04, soot, w2=0.015, d=0.012)
    # braço esquerdo: tambor, junta de brasa e punho de rocha rachada
    a = P['ArmL']
    a.ico((0.44, 0.0, 1.28), (0.09, 0.09, 0.15), stone, jit=0.18, seed=370)
    blob(a, (0.46, -0.01, 1.08), 0.045, core, n=8, rings=4)
    a.tf(loc=(0.47, -0.03, 0.93), rot=(8, -4, 0))
    loft(a, [(0, 0, -0.1, 0.075, 0.075, 2.2), (0, 0, 0.1, 0.085, 0.085, 2.2)], stoneD, n=10)
    a.reset()
    a.ico((0.48, -0.06, 0.74), (0.13, 0.12, 0.12), stone, jit=0.22, seed=371)
    _ember_crack(a, (0.4, -0.15, 0.8), (0.5, -0.17, 0.68), ember, w=0.016, seed=372, n=3)
    a.ico((0.55, -0.1, 0.82), (0.05, 0.05, 0.05), stoneD, jit=0.3, seed=373)
    # braço direito: mais fino, segura o estilhaço de obelisco
    a = P['ArmR']
    a.ico((-0.41, 0.0, 1.28), (0.075, 0.075, 0.14), stone, jit=0.18, seed=375)
    blob(a, (-0.42, -0.01, 1.1), 0.038, core, n=8, rings=4)
    a.ico((-0.43, -0.03, 0.95), (0.065, 0.065, 0.13), stoneD, jit=0.18, seed=376)
    a.ico((-0.44, -0.06, 0.79), (0.075, 0.08, 0.06), basalt, jit=0.2, seed=377)
    # estilhaço de obelisco: prisma afilado de quatro faces, ponta para baixo e para a frente, veio aceso numa face
    a.tf(loc=(-0.45, -0.09, 0.8), rot=(150, 0, -4))
    loft(a, [(0, 0, -0.12, 0.06, 0.045, 1.0), (0, 0, 0.05, 0.075, 0.05, 1.0), (0, 0, 0.55, 0.05, 0.035, 1.0), (0, 0, 0.72, 0.0, 0.0)],
         [basalt, stoneD, stoneD], n=4)
    a.seg((0, -0.04, 0.02), (0, -0.03, 0.58), 0.014, ember, w2=0.004, d=0.012)
    a.reset()
    # pernas: tambores de coluna lascados, joelho de brasa, pé de base de coluna quebrada
    for side, part, sd in ((1, 'LegL', 0), (-1, 'LegR', 1)):
        l = P[part]; x = 0.15 * side
        loft(l, [(x, 0.0, 0.5, 0.105, 0.1, 2.2), (x, 0.0, 0.74, 0.11, 0.105, 2.2)], stoneD, n=14)
        l.ico((x + side * 0.06, -0.06, 0.72), (0.05, 0.05, 0.035), stone, jit=0.3, seed=380 + sd)
        blob(l, (x, -0.02, 0.47), 0.05, core, n=8, rings=4)
        loft(l, [(x, 0.0, 0.17, 0.11, 0.105, 2.2), (x, 0.0, 0.44, 0.1, 0.1, 2.2)], stone, n=14)
        l.box((x + side * 0.01, -0.04, 0.08), (0.24, 0.32, 0.16), basalt, top=(0.82, 0.78))
        l.ico((x - side * 0.09, -0.16, 0.12), (0.05, 0.05, 0.05), stoneD, jit=0.3, seed=382 + sd)
    # cabeça: pescoço de brasa e capitel partido em diagonal
    h = P['Head']
    blob(h, (0, 0.0, 1.5), 0.06, core, n=8, rings=4)
    h.tf(loc=(0.0, -0.02, 1.54), rot=(-6, 9, 0))
    loft(h, [(0, 0.0, 0.0, 0.1, 0.1, 2.2), (0, 0.0, 0.1, 0.12, 0.12, 2.2), (0, 0.0, 0.17, 0.17, 0.16, 2.8), (0, 0.0, 0.22, 0.18, 0.17, 2.8)],
         [stoneD, stone, stone], n=16)
    h.box((-0.06, 0.0, 0.25), (0.22, 0.3, 0.07), stone, top=(0.7, 0.85), shift=(-0.03, 0))           # metade que sobrou do ábaco
    for k in range(3):
        h.ico((0.07 + k * 0.03, -0.06 + k * 0.06, 0.23), (0.045, 0.045, 0.03), core if k == 1 else stoneD, jit=0.3, seed=385 + k)
    h.box((0.0, -0.118, 0.08), (0.15, 0.02, 0.022), core)                                         # fresta dos olhos
    h.box((0.0, -0.112, 0.105), (0.19, 0.03, 0.02), basalt)                                       # aba sobre a fresta
    _ember_crack(h, (0.1, -0.13, 0.17), (0.05, -0.12, 0.0), ember, w=0.014, seed=388, n=3)
    h.reset()
    return finish(name, cat, coll, P, piv={'Head': (0, 0, 1.47), 'ArmL': (0.4, 0, 1.45), 'ArmR': (-0.4, 0, 1.45), 'LegL': (0.15, 0, 0.82), 'LegR': (-0.15, 0, 0.82)})


def build_sentinela_partida():
    """Monta a Sentinela Partida na coleção Monsters (facetada: pedra) e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = sentinela_partida(c)
    finally:
        BIG_SIZE = old
    r.location = (142, 10, 0)
    midpoly(r, level=0, sharp_deg=40)
    return r.name


def cao_brasa(coll, name='CaoBrasaNegra', cat='Monsters'):
    """Cão de caça da Cidadela feito de lava que esfriou por fora: couro preto de crosta de basalto rachada com brasa viva
    vazando pelas rachaduras, peito fundo e cintura recolhida de galgo, crina de espinhos de obsidiana no pescoço, cabeça
    comprida de crânio com a boca entreaberta acesa por dentro. Assimetria: o flanco direito perdeu a crosta e mostra as
    costelas contra a brasa, e a orelha direita quebrou. Cauda de pedaços de crosta terminando em brasa. Hierarquia do lobo."""
    hide = mat('EmberHoundHide', '#1c1a1a', rough=0.9)
    hideD = mat('EmberHoundHideDark', '#121010', rough=0.9)
    crust = mat('EmberHoundCrust', '#2e2a28', rough=0.95)
    obs = mat('EmberHoundObsidian', '#141414', rough=0.4)
    bone = mat('Fang', '#e8e2d0')
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    b = B()
    # tronco de galgo: local z = do quadril ao peito
    b.tf(loc=(0, 0.55, 0.62), rot=(90, 0, 0))
    loft(b, [(0, 0.0, 0.0, 0.0, 0.0), (0, 0.0, 0.04, 0.11, 0.12, 2.0), (0, 0.01, 0.15, 0.145, 0.15, 2.0), (0, 0.04, 0.38, 0.11, 0.1, 2.0),
             (0, -0.02, 0.62, 0.165, 0.2, 2.0), (0, 0.0, 0.84, 0.16, 0.19, 2.0), (0, 0.05, 0.97, 0.11, 0.12, 2.0), (0, 0.07, 1.03, 0.0, 0.0)],
         [hideD, hide, hide, hide, hide, hide, hideD], n=16)
    b.reset()
    # rachaduras de brasa nos flancos (mais no esquerdo, que ainda tem crosta)
    _ember_crack(b, (0.15, -0.2, 0.72), (0.16, -0.02, 0.5), ember, w=0.026, seed=340, n=4)
    _ember_crack(b, (0.13, 0.12, 0.7), (0.145, 0.3, 0.55), ember, w=0.024, seed=341, n=4)
    _ember_crack(b, (0.06, 0.38, 0.76), (0.12, 0.5, 0.62), ember, w=0.014, seed=342, n=3)
    _ember_crack(b, (0.15, -0.34, 0.78), (0.1, -0.42, 0.58), ember, w=0.02, seed=345, n=4)
    _ember_crack(b, (-0.1, -0.38, 0.82), (-0.13, -0.3, 0.6), ember, w=0.018, seed=346, n=4)
    _ember_crack(b, (0.03, -0.36, 0.42), (-0.03, -0.05, 0.4), ember, w=0.022, seed=347, n=5)
    _ember_crack(b, (-0.12, 0.3, 0.72), (-0.135, 0.45, 0.55), ember, w=0.016, seed=348, n=3)
    # flanco direito sem crosta: brasa por baixo e costelas escuras por cima, lascas de crosta soltas na borda
    blob(b, (-0.14, -0.08, 0.6), 0.13, core, n=10, rings=5, sq=(0.35, 1.1, 0.75))
    for k in range(4):
        y = -0.18 + k * 0.065
        b.seg((-0.13, y, 0.73), (-0.175, y + 0.015, 0.58), 0.022, hideD, w2=0.016, d=0.022)
        b.seg((-0.175, y + 0.015, 0.58), (-0.14, y + 0.02, 0.48), 0.018, hideD, w2=0.012, d=0.02)
    for k, (y, z) in enumerate(((-0.22, 0.7), (-0.2, 0.5), (0.05, 0.72), (0.07, 0.5))):
        b.ico((-0.165, y, z), (0.025, 0.05, 0.04), crust, jit=0.3, seed=343 + k)
    # placas de crosta ao longo da espinha
    for k in range(6):
        y = 0.45 - k * 0.15
        b.ico((0.02 * ((k % 2) * 2 - 1), y, 0.79 - 0.02 * math.sin(k)), (0.06, 0.07, 0.025), crust, jit=0.3, seed=350 + k)
    # crina de espinhos de obsidiana no pescoço e nos ombros (desencontrada)
    rnd = random.Random(355)
    for k, (x, y, z) in enumerate(((0.0, -0.36, 0.86), (0.07, -0.3, 0.83), (-0.06, -0.28, 0.84), (0.11, -0.22, 0.8), (-0.1, -0.18, 0.81),
                                   (0.03, -0.24, 0.87), (0.14, -0.12, 0.77))):
        L = 0.16 + rnd.random() * 0.1
        tip = (x * 1.5, y + 0.12 + rnd.random() * 0.05, z + L)
        b.seg((x, y, z - 0.02), tip, 0.05, obs, w2=0.004, d=0.035, d2=0.003)
        if k % 3 == 0:
            b.seg((x, y - 0.012, z), (tip[0], tip[1] - 0.01, tip[2] - 0.03), 0.01, ember, w2=0.002, d=0.038)
    # cauda: pedaços de crosta caindo, ponta de brasa
    pts = [(0, 0.58, 0.72), (0.02, 0.72, 0.7), (0.05, 0.86, 0.62), (0.06, 0.96, 0.5)]
    for k in range(3):
        b.seg(pts[k], pts[k + 1], 0.075 - k * 0.018, hide if k < 2 else hideD, w2=0.06 - k * 0.018)
        b.ico(pts[k + 1], (0.04 - k * 0.006, 0.04, 0.035), crust, jit=0.3, seed=360 + k)
    b.ico((0.065, 1.0, 0.44), (0.035, 0.04, 0.05), core, jit=0.3, seed=364)

    # cabeça (pivô no pescoço): crânio comprido, boca entreaberta acesa
    h = B()
    h.tf(loc=(0, -0.44, 0.84), rot=(80, 0, 0))
    loft(h, [(0, 0.0, 0.0, 0.0, 0.0), (0, 0.0, 0.03, 0.075, 0.08, 2.1), (0, 0.015, 0.1, 0.085, 0.085, 2.1), (0, 0.0, 0.18, 0.06, 0.06, 2.1),
             (0, -0.01, 0.3, 0.042, 0.045, 2.1), (0, -0.015, 0.4, 0.03, 0.032, 2.1), (0, -0.02, 0.43, 0.0, 0.0)],
         [hide, hide, hide, hideD, hideD, hideD], n=14)
    h.reset()
    h.seg((0, -0.5, 0.765), (0, -0.82, 0.7), 0.06, hideD, w2=0.03, d=0.04, d2=0.022)          # mandíbula caída
    h.seg((0, -0.52, 0.79), (0, -0.8, 0.745), 0.04, core, w2=0.02, d=0.02)            # brasa dentro da boca
    for xs in (-1, 1):
        for y, ln in ((-0.78, 0.05), (-0.7, 0.035), (-0.62, 0.03)):
            h.seg((xs * 0.022, y, 0.785), (xs * 0.02, y - 0.005, 0.785 - ln), 0.011, bone, w2=0.002)
            h.seg((xs * 0.018, y + 0.02, 0.735), (xs * 0.016, y + 0.02, 0.735 + ln * 0.7), 0.009, bone, w2=0.002)
        blob(h, (xs * 0.06, -0.58, 0.875), 0.018, core, n=8, rings=4, sq=(1.5, 0.6, 0.7))      # olhos
        h.seg((xs * 0.03, -0.54, 0.91), (xs * 0.085, -0.61, 0.89), 0.03, crust, w2=0.02, d=0.02)   # arcada
    # orelhas: a esquerda inteira, a direita quebrada com brasa na ponta
    h.seg((0.055, -0.47, 0.91), (0.09, -0.38, 1.06), 0.055, hide, w2=0.006, d=0.02, d2=0.006)
    h.seg((-0.055, -0.47, 0.91), (-0.075, -0.44, 0.97), 0.055, hide, w2=0.035, d=0.02)
    h.ico((-0.077, -0.44, 0.975), (0.022, 0.015, 0.012), core, jit=0.3, seed=366)
    # placas no alto do crânio
    for k in range(3):
        h.ico((0.015 * (k - 1), -0.5 - k * 0.07, 0.925 - k * 0.025), (0.045, 0.04, 0.018), crust, jit=0.3, seed=367 + k)

    # pernas: galgo, juntas acesas, patas pretas com garras de osso
    legs = []
    for i, (x, y) in enumerate(((0.12, -0.3), (-0.12, -0.3), (0.12, 0.4), (-0.12, 0.4))):
        l = B()
        front = y < 0
        if front:
            rings = [(x, y - 0.03, 0.05, 0.03, 0.036, 2.0), (x, y - 0.03, 0.14, 0.025, 0.03, 2.0), (x, y - 0.02, 0.3, 0.03, 0.036, 2.0),
                     (x, y - 0.01, 0.42, 0.048, 0.06, 2.0), (x, y, 0.56, 0.07, 0.095, 2.0), (x, y + 0.01, 0.66, 0.075, 0.105, 2.0)]
        else:
            rings = [(x, y + 0.02, 0.05, 0.03, 0.036, 2.0), (x, y + 0.05, 0.16, 0.025, 0.03, 2.0), (x, y + 0.11, 0.3, 0.032, 0.04, 2.0),
                     (x, y + 0.08, 0.42, 0.065, 0.095, 2.0), (x, y + 0.02, 0.56, 0.09, 0.13, 2.0), (x, y, 0.66, 0.09, 0.13, 2.0)]
        loft(l, rings, [hideD, hideD, hide, hide, hide], n=10)
        jz = 0.3 if front else 0.3
        jy = (y - 0.02) if front else (y + 0.11)
        blob(l, (x + (0.03 if x > 0 else -0.03), jy, jz), 0.022, core, n=8, rings=4, sq=(0.6, 1.0, 1.0))
        _ember_crack(l, (x * 1.5, y - 0.02, 0.6), (x * 1.45, y + 0.03, 0.44), ember, w=0.012, seed=370 + i, n=3)
        blob(l, (x, y - 0.03 if front else y + 0.01, 0.03), 0.042, hideD, n=10, rings=5, sq=(1.0, 1.35, 0.6))
        py = (y - 0.03 if front else y + 0.01) - 0.07
        for k in (-1, 0, 1):
            l.seg((x + k * 0.022, py, 0.03), (x + k * 0.025, py - 0.03, 0.006), 0.009, bone, w2=0.002)
        legs.append(('Leg%d' % i, l, (x, y, 0.62)))
    return finish_custom(name, cat, coll, b, [('Head', h, (0, -0.44, 0.84))] + legs)


def build_cao_brasa():
    """Monta o Cão de Brasa Negra na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto e sem subdivisão
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = cao_brasa(c)
    finally:
        BIG_SIZE = old
    r.location = (146, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


def _basalt_columns(b, c, n, size, m, seed, up=(0, 0, 1), cap=None):
    """Feixe de colunas de basalto (prismas hexagonais de topo chato, alturas desencontradas) saindo de um ponto; cap = material
    do topo (brasa) ou None."""
    rnd = random.Random(seed)
    for i in range(n):
        tx = (rnd.random() - 0.5) * 30 + up[0] * 40
        ty = (rnd.random() - 0.5) * 30 + up[1] * 40
        h = size * (0.5 + rnd.random() * 0.9)
        r = size * (0.14 + rnd.random() * 0.06)
        b.tf(loc=(c[0] + (rnd.random() - 0.5) * size * 0.45, c[1] + (rnd.random() - 0.5) * size * 0.45, c[2]), rot=(ty, -tx, rnd.random() * 60))
        tilt = (rnd.random() - 0.5) * r * 0.5
        loft(b, [(0, 0, -0.05, r, r, 2), (0, 0, h, r * 0.96, r * 0.96, 2), (0, tilt, h + r * 0.35, r * 0.6, r * 0.6, 2),
                 (0, tilt, h + r * 0.36, 0.0, 0.0)], [m, m, cap if (cap is not None and i % 2 == 0) else m], n=6)
        b.reset()


def colosso_rachado(coll, name='ColossoRachado', cat='Monsters'):
    """Colosso de basalto da Cidadela, rachado de cima a baixo: uma fenda em zigue-zague abre o peito e mostra o coração de
    brasa; colunas hexagonais de basalto brotam do ombro esquerdo e das costas, duas delas acesas como chaminés. Cabeça
    pequena afundada entre os ombros com uma fresta só. Braço direito enorme, um bloco fundido com punho de marreta; o
    esquerdo quebrou no antebraço e a mão é um punhado de pedras soltas presas pela brasa. Pivôs do golem."""
    stone = mat('CitadelStone', '#4a4a50', rough=0.95)
    stoneD = mat('CitadelStoneDark', '#34343a', rough=0.95)
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    soot = mat('CitadelSoot', '#2a2624', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    b = B()
    b.ico((0, 0.02, 1.58), (0.72, 0.52, 0.6), basalt, jit=0.12, seed=401, m2=stoneD, share=0.3)      # peito
    b.ico((0, 0.06, 1.02), (0.5, 0.4, 0.38), stoneD, jit=0.14, seed=402)                              # ventre
    # a grande fenda: bordas levantadas, coração de brasa e zigue-zague do pescoço ao ventre
    for xs, sd in ((1, 403), (-1, 404)):
        b.ico((xs * 0.21, -0.42, 1.76), (0.18, 0.11, 0.24), stone, jit=0.25, seed=sd)
        b.ico((xs * 0.19, -0.43, 1.33), (0.16, 0.1, 0.22), stone, jit=0.25, seed=sd + 20)
    blob(b, (0.0, -0.45, 1.55), 0.16, core, n=10, rings=5, sq=(0.8, 0.55, 1.4))
    _ember_crack(b, (0.06, -0.5, 2.0), (-0.04, -0.49, 1.15), ember, w=0.06, seed=405, n=6)
    _ember_crack(b, (-0.04, -0.42, 1.15), (0.08, -0.38, 0.78), ember, w=0.04, seed=406, n=4)
    _ember_crack(b, (0.38, -0.35, 1.9), (0.55, -0.2, 1.4), ember, w=0.025, seed=407, n=4)
    # ombro direito: rocha redonda e pesada; ombro esquerdo e costas: colunas de basalto, duas acesas
    b.ico((-0.66, 0.0, 2.02), (0.4, 0.38, 0.3), stoneD, jit=0.15, seed=408, m2=basalt)
    b.ico((-0.8, 0.1, 2.18), (0.14, 0.14, 0.1), stone, jit=0.3, seed=409)
    b.ico((0.62, 0.0, 1.98), (0.32, 0.32, 0.22), basalt, jit=0.15, seed=410)
    _basalt_columns(b, (0.62, 0.05, 2.0), 6, 0.55, stoneD, seed=411, up=(0.5, 0.3, 1), cap=basalt)
    _basalt_columns(b, (0.0, 0.38, 1.85), 5, 0.6, basalt, seed=412, up=(0, 0.6, 1), cap=core)
    _basalt_columns(b, (-0.35, 0.35, 1.65), 3, 0.35, stoneD, seed=413, up=(-0.5, 0.6, 0.8), cap=core)
    for k in range(5):   # fuligem escorrendo das chaminés
        x = -0.3 + k * 0.15
        b.seg((x, 0.52, 1.85 - 0.04 * k), (x + 0.02, 0.5, 1.3 + 0.05 * k), 0.07, soot, w2=0.02, d=0.02)
    # cabeça afundada entre os ombros
    h = B()
    h.ico((0, -0.42, 2.14), (0.22, 0.2, 0.18), basalt, jit=0.15, seed=420)
    h.box((0, -0.55, 2.23), (0.36, 0.16, 0.08), stoneD, top=(0.8, 0.9))          # testa saliente
    h.box((0, -0.615, 2.14), (0.18, 0.03, 0.035), core)                            # fresta única
    h.ico((0.1, -0.57, 2.04), (0.08, 0.06, 0.05), stone, jit=0.3, seed=421)        # maxilar torto
    _ember_crack(h, (-0.12, -0.6, 2.26), (-0.17, -0.54, 2.06), ember, w=0.018, seed=422, n=3)
    parts = [('Head', h, (0, -0.12, 2.1))]
    # braço direito: o bloco fundido com punho de marreta
    a = B(); x = -0.88
    a.ico((x, 0, 1.62), (0.3, 0.3, 0.42), stoneD, jit=0.15, seed=430, m2=basalt)
    blob(a, (x - 0.02, -0.08, 1.22), 0.09, core, n=8, rings=4)
    a.ico((x - 0.05, -0.05, 0.95), (0.38, 0.36, 0.42), stone, jit=0.15, seed=431, m2=stoneD)
    a.ico((x - 0.06, -0.1, 0.5), (0.44, 0.42, 0.3), basalt, jit=0.15, seed=432)
    _ember_crack(a, (x - 0.3, -0.2, 1.2), (x - 0.35, -0.25, 0.7), ember, w=0.03, seed=433, n=4)
    _ember_crack(a, (x + 0.1, -0.38, 1.1), (x + 0.05, -0.45, 0.6), ember, w=0.025, seed=434, n=4)
    _basalt_columns(a, (x - 0.1, -0.2, 0.42), 4, 0.25, stoneD, seed=435, up=(-0.3, -0.8, -0.2))
    parts.append(('ArmR', a, (x, 0, 1.9)))
    # braço esquerdo: quebrado no antebraço, mão de pedras soltas presas pela brasa
    a = B(); x = 0.88
    a.ico((x, 0, 1.62), (0.28, 0.28, 0.4), stone, jit=0.15, seed=440, m2=stoneD)
    a.ico((x + 0.02, -0.03, 1.08), (0.27, 0.27, 0.32), stoneD, jit=0.2, seed=441)
    blob(a, (x + 0.03, -0.05, 0.8), 0.12, core, n=8, rings=4, sq=(1.0, 1.0, 0.6))
    for k, (dx, dy, dz, s) in enumerate(((0.0, -0.06, 0.6, 0.22), (0.16, -0.14, 0.46, 0.13), (-0.13, -0.12, 0.44, 0.11), (0.04, -0.22, 0.33, 0.09))):
        a.ico((x + dx, dy, dz), (s, s * 0.9, s * 0.85), basalt if k % 2 else stone, jit=0.3, seed=442 + k, m2=ember, share=0.12)
    parts.append(('ArmL', a, (x, 0, 1.9)))
    # pernas: troncos de basalto, joelho aceso, pé de bloco com colunas curtas
    for side, pn in ((1, 'LegL'), (-1, 'LegR')):
        l = B(); x = 0.32 * side
        l.ico((x, 0, 0.56), (0.27, 0.29, 0.33), stoneD, jit=0.15, seed=450 + side, m2=basalt)
        blob(l, (x, -0.25, 0.58), 0.06, core, n=8, rings=4)
        l.box((x, -0.06, 0.13), (0.44, 0.54, 0.26), basalt, top=(0.8, 0.75))
        _basalt_columns(l, (x + side * 0.15, 0.1, 0.12), 3, 0.22, stoneD, seed=452 + side, up=(side * 0.6, 0.3, 0.6))
        parts.append((pn, l, (x, 0, 0.8)))
    return finish_custom(name, cat, coll, b, parts)


def build_colosso_rachado():
    """Monta o Colosso Rachado na coleção Monsters (facetado: basalto) e devolve o nome."""
    c = collection('Monsters')
    r = colosso_rachado(c)
    r.location = (150, 10, 0)
    midpoly(r, level=0, sharp_deg=35)
    return r.name


def juiz_sem_rosto(coll, name='JuizSemRosto', cat='Monsters'):
    """Juiz do tribunal da Cidadela que perdeu o rosto: túnica cinza de cinzas até o chão com faixas de pedra, manto de
    ombreiras de pedra em degraus (mais alto na esquerda), rosto que é só uma máscara oval lisa de pedra clara rachada por uma
    fresta de brasa, chapéu alto de lajes empilhadas. Na direita, o malho do veredito: cabo longo e cabeça de pedra com brasa
    nas rachaduras (golpe de 2,4 m). Na esquerda, uma balança partida pendurada, um prato só. Grilhões pendem do cinto. Pivôs humanos."""
    robe = mat('JudgeRobe', '#3a3a40', rough=0.95)
    robeD = mat('JudgeRobeDark', '#26262b', rough=0.95)
    mask = mat('JudgeMask', '#8a8a8e', rough=0.9)
    stone = mat('CitadelStone', '#4a4a50', rough=0.95)
    stoneD = mat('CitadelStoneDark', '#34343a', rough=0.95)
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    soot = mat('CitadelSoot', '#2a2624', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    P = hparts(1.0)
    b = P['Body']
    # túnica longa e estreita
    loft(b, [(0, 0.03, 0.0, 0.32, 0.28, 2.2), (0, 0.02, 0.35, 0.27, 0.23, 2.2), (0, 0.0, 0.82, 0.2, 0.16, 2.2),
             (0, 0.0, 1.12, 0.21, 0.15, 2.2), (0, 0.0, 1.36, 0.2, 0.14, 2.2), (0, 0.0, 1.43, 0.09, 0.08, 2.2)],
         [robeD, robe, robe, robe, robe], n=16)
    for k in range(9):   # barra rasgada e chamuscada
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 9
        b.seg((math.cos(a) * 0.31, 0.03 + math.sin(a) * 0.27, 0.14), (math.cos(a) * 0.335, 0.03 + math.sin(a) * 0.29, 0.0),
              0.1 + 0.03 * (k % 3), soot if k % 2 else robeD, w2=0.03, d=0.012)
    # faixa de pedra descendo na frente, com rachadura acesa
    for k in range(6):
        z = 1.3 - k * 0.17
        b.box((0.01 * (k % 2), -0.165 - 0.015 * k, z), (0.13 - 0.006 * k, 0.025, 0.15), stone if k % 2 else stoneD, top=(0.9, 1.0))
    _ember_crack(b, (0.02, -0.2, 1.1), (-0.02, -0.25, 0.55), ember, w=0.014, seed=460, n=5)
    loft(b, [(0, 0.0, 0.8, 0.215, 0.17, 2.2), (0, 0.0, 0.86, 0.215, 0.17, 2.2)], basalt, n=16)              # cinto
    # grilhões pendurados do cinto
    for xs, sd in ((1, 461), (-1, 462)):
        for k in range(4):
            blob(b, (xs * 0.2, -0.08, 0.76 - k * 0.06), 0.018, stoneD, n=6, rings=3, sq=(1.0, 0.5, 1.4))
        loft(b, [(xs * 0.2, -0.08, 0.5, 0.05, 0.05, 2.0), (xs * 0.2, -0.08, 0.53, 0.05, 0.05, 2.0)], basalt, n=10)
    # manto de ombreiras de pedra em degraus, mais alto na esquerda
    for xs, hgt in ((1, 3), (-1, 2)):
        for k in range(hgt):
            b.tf(loc=(xs * (0.2 + k * 0.035), 0.0, 1.38 + k * 0.07), rot=(0, xs * (18 + k * 6), 0))
            b.box((0, 0, 0), (0.24 - k * 0.04, 0.3 - k * 0.04, 0.05), stone if k % 2 else stoneD, top=(0.9, 0.9))
            b.reset()
    # gola alta de pedra atrás da máscara
    loft(b, [(0, 0.03, 1.38, 0.19, 0.14, 2.1), (0, 0.07, 1.6, 0.2, 0.12, 2.1), (0, 0.1, 1.78, 0.17, 0.07, 2.1)], stoneD, n=14, arc=(105, 255))
    # braços em mangas largas, mãos de fuligem
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.27 * side
        loft(a, [(x, 0.0, 1.38, 0.08, 0.08, 2.0), (x * 1.04, -0.03, 1.1, 0.09, 0.09, 2.0), (x * 1.06, -0.07, 0.9, 0.12, 0.11, 2.0),
                 (x * 1.07, -0.08, 0.82, 0.13, 0.12, 2.0)], robe, n=14, caps=False)
        loft(a, [(x * 1.07, -0.08, 0.86, 0.125, 0.115, 2.0), (x * 1.07, -0.08, 0.82, 0.13, 0.12, 2.0)], soot, n=14)
        blob(a, (x * 1.07, -0.11, 0.74), 0.04, soot, n=8, rings=4, sq=(0.8, 1.0, 1.2))
    # malho do veredito na direita
    a = P['ArmR']
    a.seg((-0.29, -0.13, 0.15), (-0.29, -0.14, 1.75), 0.04, basalt)
    for z in (0.7, 1.2):
        loft(a, [(-0.29, -0.135, z, 0.03, 0.03, 2.0), (-0.29, -0.135, z + 0.04, 0.03, 0.03, 2.0)], stone, n=8)
    a.tf(loc=(-0.29, -0.14, 1.82), rot=(0, 0, 8))
    a.box((0, 0, 0), (0.42, 0.2, 0.2), stoneD, top=(0.9, 0.9))
    a.box((0.23, 0, 0), (0.06, 0.22, 0.22), stone)
    a.box((-0.23, 0, 0), (0.06, 0.22, 0.22), stone)
    a.reset()
    _ember_crack(a, (-0.42, -0.245, 1.88), (-0.18, -0.245, 1.76), ember, w=0.016, seed=463, n=4)
    _ember_crack(a, (-0.3, -0.04, 1.92), (-0.25, -0.04, 1.72), ember, w=0.014, seed=464, n=3)
    # balança partida pendurada na esquerda: um prato só, o outro braço quebrado
    a = P['ArmL']
    a.seg((0.29, -0.12, 0.72), (0.29, -0.12, 0.6), 0.02, basalt)
    a.seg((0.15, -0.12, 0.6), (0.44, -0.12, 0.62), 0.03, stone, d=0.03)
    a.seg((0.44, -0.12, 0.62), (0.5, -0.12, 0.56), 0.025, stoneD, w2=0.01)          # ponta quebrada
    for k in range(3):
        a.seg((0.17 + (k - 1) * 0.035, -0.12 + (k - 1) * 0.02, 0.6), (0.17, -0.12, 0.38), 0.006, stoneD, d=0.006)
    loft(a, [(0.17, -0.12, 0.31, 0.0, 0.0), (0.17, -0.12, 0.33, 0.12, 0.12, 2.0), (0.17, -0.12, 0.38, 0.14, 0.14, 2.0)], stone, n=12)
    blob(a, (0.17, -0.12, 0.37), 0.08, core, n=8, rings=4, sq=(1.4, 1.4, 0.3))          # brasa no prato
    # pés de pedra sob a túnica
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.1 * side
        l.seg((x, 0.0, 0.3), (x, -0.02, 0.06), 0.05, robeD, w2=0.045)
        l.box((x, -0.06, 0.035), (0.11, 0.22, 0.07), basalt, top=(0.85, 0.7))
    # cabeça: máscara oval lisa sem feição, rachada por uma fresta de brasa, chapéu de lajes empilhadas
    h = P['Head']
    h.seg((0, 0.02, 1.42), (0, 0.02, 1.5), 0.05, robeD)
    loft(h, [(0, 0.0, 1.48, 0.0, 0.0), (0, -0.01, 1.5, 0.07, 0.07, 2.2), (0, -0.02, 1.58, 0.095, 0.1, 2.2),
             (0, 0.0, 1.7, 0.1, 0.11, 2.2), (0, 0.01, 1.78, 0.08, 0.09, 2.2), (0, 0.01, 1.8, 0.0, 0.0)], robeD, n=14)
    h.tf(loc=(0, -0.1, 1.65), rot=(90, 0, 0))
    loft(h, [(0, 0, -0.02, 0.085, 0.13, 2.0), (0, 0, 0.0, 0.095, 0.14, 2.0), (0, 0, 0.025, 0.08, 0.125, 2.0), (0, 0, 0.035, 0.0, 0.0)], mask, n=16)
    h.reset()
    _ember_crack(h, (0.02, -0.14, 1.77), (-0.015, -0.14, 1.54), core, w=0.012, seed=465, n=4)
    for k, (w, d, z) in enumerate(((0.26, 0.24, 1.8), (0.22, 0.2, 1.86), (0.24, 0.17, 1.93), (0.16, 0.15, 2.01), (0.18, 0.11, 2.07))):
        h.tf(loc=(0.01 * ((k % 2) * 2 - 1), 0.02, z), rot=(0, 0, (k % 3 - 1) * 7))
        h.box((0, 0, 0), (w, d, 0.06), stone if k % 2 else stoneD, top=(0.92, 0.92))
        h.reset()
    h.seg((0.0, -0.075, 1.88), (0.0, -0.065, 2.02), 0.012, ember, d=0.01)
    return finish(name, cat, coll, P)


def build_juiz():
    """Monta o Juiz Sem Rosto na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = juiz_sem_rosto(c)
    finally:
        BIG_SIZE = old
    r.location = (154, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


def arauto_ruptura(coll, name='ArautoRuptura', cat='Monsters'):
    """Arauto que anuncia a ruptura e flutua no santuário da Cidadela: tronco oco de pedra rachada com o peito aberto e um
    núcleo de brasa entre costelas de pedra, panos de fuligem rasgados no lugar das pernas e um rastro de pedras soltas que
    cai embaixo. No lugar do rosto, dentro de um capuz de pedra, uma trombeta curva cuja boca brilha. Uma coroa de lascas
    paira sobre o capuz. Braços longos com dedos de pedra lascada; três estilhaços com brasa dentro orbitam (Orb0..2).
    Ombros desencontrados: um chifre de pedra na esquerda, um monte de entulho na direita. Rig do espectro (Hover)."""
    stone = mat('CitadelStone', '#4a4a50', rough=0.95)
    stoneD = mat('CitadelStoneDark', '#34343a', rough=0.95)
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    soot = mat('CitadelSoot', '#2a2624', rough=0.95)
    ash = mat('HeraldAsh', '#5c5650', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    b = B()
    # tronco oco aberto na frente, núcleo de brasa dentro e costelas de pedra atravessando a abertura
    loft(b, [(0, 0.04, 0.92, 0.16, 0.13, 2.0), (0, 0.02, 1.15, 0.2, 0.15, 2.0), (0, 0.0, 1.45, 0.25, 0.17, 2.0),
             (0, 0.0, 1.66, 0.26, 0.16, 2.0), (0, 0.01, 1.74, 0.14, 0.1, 2.0)], [stoneD, stone, stone, stoneD], n=18, arc=(40, 320))
    loft(b, [(0, 0.06, 0.92, 0.12, 0.08, 2.0), (0, 0.08, 1.5, 0.18, 0.08, 2.0), (0, 0.06, 1.72, 0.1, 0.06, 2.0)], basalt, n=12)   # parede de trás
    blob(b, (0, -0.02, 1.4), 0.13, core, n=10, rings=6, sq=(1.0, 0.8, 1.3))
    for k, z in enumerate((1.58, 1.46, 1.34, 1.22)):
        w = 0.17 - abs(k - 1.5) * 0.02
        b.seg((-w, -0.12, z), (0.0, -0.18, z - 0.03), 0.03, stone, w2=0.022, d=0.03)
        b.seg((0.0, -0.18, z - 0.03), (w, -0.12, z + 0.01 * (k % 2)), 0.03, stoneD, w2=0.022, d=0.03)
    _ember_crack(b, (0.2, -0.08, 1.66), (0.15, -0.1, 1.0), ember, w=0.02, seed=470, n=5)
    _ember_crack(b, (-0.18, 0.1, 1.6), (-0.12, 0.12, 1.05), ember, w=0.018, seed=471, n=4)
    # panos de fuligem rasgados no lugar das pernas, mais longos atrás
    rnd = random.Random(472)
    for k in range(11):
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 11
        ca, sa = math.cos(a), math.sin(a)
        L = 0.3 + 0.2 * rnd.random() + 0.25 * max(0.0, sa)
        b.seg((ca * 0.15, 0.04 + sa * 0.12, 1.02), (ca * 0.24, 0.1 + sa * 0.3, 0.96 - L), 0.11, soot if k % 3 else ash, w2=0.02, d=0.012)
    # rastro de pedras soltas embaixo
    for k, (y, z, s) in enumerate(((0.06, 0.72, 0.09), (0.12, 0.54, 0.07), (0.17, 0.4, 0.05), (0.21, 0.29, 0.035))):
        b.ico((0.02 * (k % 2), y, z), (s, s, s * 1.1), stoneD if k % 2 else stone, jit=0.3, seed=473 + k, m2=ember, share=0.15)
    # ombros desencontrados: chifre de pedra na esquerda, entulho na direita
    b.ico((0.27, 0.0, 1.7), (0.1, 0.1, 0.08), stoneD, jit=0.25, seed=478)
    b.tf(loc=(0.3, 0.02, 1.74), rot=(-10, 35, 0))
    loft(b, [(0, 0, 0.0, 0.07, 0.06, 2.0), (0, 0.02, 0.18, 0.05, 0.045, 2.0), (0, 0.06, 0.34, 0.025, 0.022, 2.0), (0, 0.1, 0.44, 0.0, 0.0)],
         [stone, stone, stoneD], n=8)
    b.reset()
    b.ico((-0.27, 0.0, 1.7), (0.11, 0.1, 0.08), stone, jit=0.3, seed=479)
    b.ico((-0.35, 0.05, 1.76), (0.06, 0.06, 0.05), stoneD, jit=0.3, seed=480)
    b.ico((-0.22, -0.06, 1.78), (0.045, 0.045, 0.04), basalt, jit=0.3, seed=481)
    # capuz de pedra e a trombeta curva no lugar do rosto
    b.seg((0, 0.02, 1.72), (0, 0.0, 1.82), 0.08, basalt)
    loft(b, [(0, 0.02, 1.76, 0.15, 0.14, 2.1), (0, -0.01, 1.92, 0.16, 0.15, 2.1), (0, 0.02, 2.06, 0.12, 0.12, 2.1),
             (0, 0.08, 2.14, 0.05, 0.05, 2.1), (0, 0.14, 2.17, 0.0, 0.0)], stoneD, n=16, arc=(40, 320))
    blob(b, (0, 0.0, 1.92), 0.11, basalt, n=10, rings=5)
    b.tf(loc=(0, -0.06, 1.92), rot=(100, 0, 0))
    loft(b, [(0, 0.0, 0.0, 0.045, 0.045, 2.0), (0, 0.01, 0.1, 0.035, 0.035, 2.0), (0, 0.035, 0.2, 0.05, 0.05, 2.0),
             (0, 0.05, 0.27, 0.09, 0.09, 2.0), (0, 0.055, 0.3, 0.12, 0.12, 2.0)], [stone, stone, stoneD, stoneD], n=14, caps=False)
    loft(b, [(0, 0.055, 0.29, 0.11, 0.11, 2.0), (0, 0.055, 0.28, 0.0, 0.0)], core, n=14)
    b.reset()
    # coroa de lascas pairando sobre o capuz
    for k in range(6):
        t = 2 * math.pi * k / 6 + 0.3
        c = (math.cos(t) * 0.17, 0.04 + math.sin(t) * 0.15, 2.24 + 0.03 * (k % 2))
        b.tf(loc=c, rot=(math.sin(t) * -20, math.cos(t) * 20, 0))
        loft(b, [(0, 0, 0.0, 0.025, 0.02, 2.0), (0, 0, 0.1 + 0.04 * (k % 3), 0.0, 0.0)], stone if k % 2 else ember, n=5)
        b.reset()
    parts = []
    # braços longos de pedra, dedos de lasca
    for side, pname in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.25 * side
        loft(a, [(x, 0.0, 1.66, 0.06, 0.06, 2.0), (x * 1.5, -0.1, 1.44, 0.05, 0.05, 2.0), (x * 1.8, -0.2, 1.3, 0.045, 0.045, 2.0),
                 (x * 2.05, -0.3, 1.16, 0.05, 0.045, 2.0)], [stone, stoneD, stone], n=8)
        blob(a, (x * 1.5, -0.1, 1.44), 0.04, core, n=8, rings=4)
        a.ico((x * 2.1, -0.32, 1.12), (0.06, 0.05, 0.06), stoneD, jit=0.25, seed=485 + side)
        for f in (-1.5, -0.5, 0.5, 1.5):
            a.seg((x * 2.1 + f * 0.022, -0.34, 1.09), (x * 2.15 + f * 0.04, -0.44, 0.92 - abs(f) * 0.02), 0.022, stone, w2=0.006, d=0.02)
        _ember_crack(a, (x * 1.2, -0.04, 1.58), (x * 1.9, -0.24, 1.24), ember, w=0.012, seed=487 + side, n=3)
        parts.append((pname, a, (x, 0, 1.66)))
    for i in range(3):   # estilhaços com brasa que orbitam
        o = B()
        o.ico((1.0, 0, 1.6), (0.06, 0.05, 0.12), stoneD, jit=0.3, seed=490 + i, m2=ember, share=0.25)
        blob(o, (1.0, -0.035, 1.6), 0.03, core, n=8, rings=4)
        parts.append(('Orb%d' % i, o, (1.0, 0, 1.6)))
    return finish_custom(name, cat, coll, b, parts)


def build_arauto_ruptura():
    """Monta o Arauto da Ruptura na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = arauto_ruptura(c)
    finally:
        BIG_SIZE = old
    r.location = (158, 10, 0)
    midpoly(r, level=0, sharp_deg=50)
    return r.name


def rei_partido(coll, name='ReiPartido', cat='Monsters'):
    """Chefe da Cidadela: a estátua do rei que reinava ali, partida ao meio de alto a baixo. As duas metades não se encaixam
    mais (a direita subiu, recuou e entortou) e uma costura de brasa corre entre elas da coroa até a barra do manto. Manto
    real de pedra até o chão com a barra rachada e acesa, peitoral entalhado. Metade do rosto sumiu e mostra brasa dentro; o
    olho que sobrou é uma fresta acesa. A coroa partiu: a metade direita paira torta acima da cabeça. Na direita, o cetro-maça
    de pedra com uma esfera rachada; na esquerda, ele segura o pedaço do próprio rosto. A peça marcante: o espaldar do trono,
    uma laje enorme presa às costas, rachada e acesa, com um pináculo inteiro e outro quebrado. Pivôs humanos."""
    stone = mat('CitadelStone', '#4a4a50', rough=0.95)
    stoneD = mat('CitadelStoneDark', '#34343a', rough=0.95)
    stoneL = mat('KingStoneLight', '#6a6a70', rough=0.9)
    basalt = mat('CitadelBasalt', '#1f1f23', rough=0.95)
    soot = mat('CitadelSoot', '#2a2624', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    P = hparts(1.0)
    b = P['Body']
    # as duas metades do tronco e do manto: a esquerda no lugar, a direita deslocada e torta
    for xs, loc, rot in ((1, (0.0, 0.0, 0.0), (0, 0, 0)), (-1, (-0.045, 0.03, 0.05), (2, 3, -3))):
        b.tf(loc=loc, rot=rot)
        arc = (0, 180) if xs > 0 else (180, 360)
        loft(b, [(0, 0.02, 0.0, 0.42, 0.36, 2.2), (0, 0.02, 0.3, 0.36, 0.3, 2.2), (0, 0.0, 0.8, 0.27, 0.2, 2.2),
                 (0, 0.0, 1.1, 0.27, 0.19, 2.2), (0, 0.0, 1.34, 0.28, 0.18, 2.2), (0, 0.0, 1.44, 0.12, 0.1, 2.2)],
             [stoneD, stone, stone, stone, stoneD], n=20, arc=arc)
        # peitoral entalhado: placas em V
        for k in range(3):
            z = 1.3 - k * 0.12
            b.seg((xs * 0.02, -0.19, z), (xs * 0.22, -0.15, z + 0.06), 0.06, stoneL if k % 2 == 0 else stone, w2=0.04, d=0.03)
        # ombro de manto em degraus
        for k in range(2):
            b.tf(loc=(loc[0] + xs * (0.27 + k * 0.04), loc[1], 1.4 + loc[2] + k * 0.07), rot=(rot[0], xs * (20 + k * 8) + rot[1], rot[2]))
            b.box((0, 0, 0), (0.3 - k * 0.06, 0.38 - k * 0.06, 0.07), stoneL if k else stone, top=(0.88, 0.88))
            b.reset()
    # costura de brasa entre as metades, da barra ao pescoço
    loft(b, [(-0.02, 0.0, 0.0, 0.03, 0.34, 2.0), (-0.02, 0.0, 0.5, 0.03, 0.26, 2.0), (-0.022, 0.0, 1.0, 0.03, 0.18, 2.0),
             (-0.024, 0.0, 1.45, 0.025, 0.12, 2.0)], core, n=8)
    # barra do manto rachada e acesa
    for k in range(10):
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 10
        if k in (2, 7):
            _ember_crack(b, (math.cos(a) * 0.4, 0.02 + math.sin(a) * 0.34, 0.02), (math.cos(a) * 0.33, 0.02 + math.sin(a) * 0.28, 0.4),
                         ember, w=0.022, seed=500 + k, n=4)
    for k in range(6):
        a = -math.pi / 2 + 2 * math.pi * (k + 0.2) / 6
        b.ico((math.cos(a) * 0.42, 0.02 + math.sin(a) * 0.36, 0.03), (0.06, 0.06, 0.04), stoneD, jit=0.35, seed=510 + k)
    loft(b, [(0, 0.0, 0.84, 0.28, 0.21, 2.2), (0, 0.0, 0.9, 0.28, 0.21, 2.2)], basalt, n=20)              # cinto
    # espaldar do trono preso às costas: a peça marcante
    b.tf(loc=(0, 0.3, 1.5), rot=(-8, 0, 2))
    b.box((0, 0, 0), (0.95, 0.14, 1.5), stoneD, top=(0.86, 1.0))
    b.box((0, -0.075, 0.1), (0.7, 0.02, 1.0), stone, top=(0.8, 1.0))                                   # almofada entalhada
    b.box((0, -0.075, 0.1), (0.5, 0.025, 0.8), basalt, top=(0.75, 1.0))
    b.seg((0.0, -0.09, 0.55), (0.0, -0.09, -0.3), 0.04, ember, d=0.01)
    loft(b, [(0.38, 0.0, 0.74, 0.07, 0.07, 2.0), (0.38, 0.0, 1.05, 0.045, 0.045, 2.0), (0.38, 0.0, 1.25, 0.0, 0.0)], stone, n=6)   # pináculo inteiro
    loft(b, [(-0.38, 0.0, 0.74, 0.07, 0.07, 2.0), (-0.38, 0.0, 0.88, 0.06, 0.06, 2.0)], stone, n=6)                             # pináculo quebrado
    b.ico((-0.38, 0.0, 0.9), (0.06, 0.06, 0.03), core, jit=0.3, seed=520)
    # costas do espaldar: relevo de degraus, a grande rachadura diagonal que atravessa a laje
    for k in range(4):
        b.box((0, 0.08, 0.5 - k * 0.32), (0.78 - k * 0.08, 0.025, 0.08), stone, top=(0.95, 1.0))
    for xs in (-1, 1):
        b.box((xs * 0.33, 0.08, 0.0), (0.07, 0.03, 1.3), stone)
    rnd = random.Random(524)
    pts = [(-0.42 + 0.84 * t + (rnd.random() - 0.5) * 0.08, 0.7 - 1.4 * t) for t in (0, 0.2, 0.4, 0.6, 0.8, 1.0)]
    for yy in (-0.075, 0.075):
        for k in range(len(pts) - 1):
            b.seg((pts[k][0], yy * 1.1, pts[k][1]), (pts[k + 1][0], yy * 1.1, pts[k + 1][1]), 0.045, ember, w2=0.03, d=0.012)
    b.reset()
    _ember_crack(b, (0.25, 0.22, 2.2), (0.1, 0.26, 1.4), ember, w=0.03, seed=521, n=6)
    _ember_crack(b, (-0.3, 0.2, 2.1), (-0.15, 0.24, 1.6), ember, w=0.024, seed=522, n=4)
    for k, (x, z) in enumerate(((0.2, 2.26), (-0.05, 2.28), (-0.25, 2.25))):
        b.ico((x, 0.2, z), (0.08, 0.07, 0.05), stone, jit=0.35, seed=523 + k)
    # braços em mangas de manto, mãos de pedra
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.31 * side
        loft(a, [(x, 0.0, 1.4, 0.09, 0.09, 2.0), (x * 1.05, -0.03, 1.12, 0.1, 0.1, 2.0), (x * 1.07, -0.07, 0.9, 0.13, 0.12, 2.0),
                 (x * 1.08, -0.08, 0.82, 0.14, 0.13, 2.0)], stone, n=14, caps=False)
        loft(a, [(x * 1.08, -0.08, 0.86, 0.135, 0.125, 2.0), (x * 1.08, -0.08, 0.82, 0.14, 0.13, 2.0)], stoneD, n=14)
        a.ico((x * 1.08, -0.11, 0.74), (0.06, 0.06, 0.07), stoneL, jit=0.2, seed=530 + side)
    # cetro-maça na direita: esfera de pedra rachada com brasa dentro
    a = P['ArmR']
    a.seg((-0.335, -0.14, 0.2), (-0.335, -0.15, 1.6), 0.05, basalt)
    for z in (0.5, 1.0, 1.5):
        loft(a, [(-0.335, -0.145, z, 0.04, 0.04, 2.0), (-0.335, -0.145, z + 0.05, 0.04, 0.04, 2.0)], stoneL, n=8)
    a.ico((-0.335, -0.15, 1.75), (0.17, 0.17, 0.17), stoneD, jit=0.12, seed=535, sub=2, m2=stone, share=0.3)
    blob(a, (-0.335, -0.27, 1.76), 0.06, core, n=8, rings=4, sq=(1.0, 0.5, 1.4))
    _ember_crack(a, (-0.4, -0.29, 1.88), (-0.3, -0.3, 1.62), ember, w=0.02, seed=536, n=4)
    for k in range(4):
        t = 2 * math.pi * k / 4
        a.seg((-0.335 + math.cos(t) * 0.13, -0.15 + math.sin(t) * 0.13, 1.84), (-0.335 + math.cos(t) * 0.17, -0.15 + math.sin(t) * 0.17, 1.98),
              0.04, stone, w2=0.006, d=0.04)
    # pedaço do próprio rosto na esquerda
    a = P['ArmL']
    a.tf(loc=(0.345, -0.2, 0.7), rot=(70, 0, 20))
    loft(a, [(0, 0, -0.02, 0.06, 0.1, 2.0), (0, 0, 0.0, 0.07, 0.11, 2.0), (0, 0, 0.025, 0.06, 0.1, 2.0), (0, 0, 0.035, 0.0, 0.0)], stoneL, n=12, arc=None)
    a.reset()
    blob(a, (0.36, -0.24, 0.72), 0.012, ember, n=6, rings=3)
    # pés de basalto sob o manto
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.12 * side
        l.seg((x, 0.0, 0.3), (x, -0.02, 0.06), 0.06, stoneD, w2=0.055)
        l.box((x, -0.08, 0.04), (0.14, 0.26, 0.08), basalt, top=(0.85, 0.7))
    # cabeça: meia face de pedra, a outra metade é brasa; coroa partida, a metade direita pairando torta
    h = P['Head']
    h.seg((0, 0.02, 1.42), (0, 0.02, 1.5), 0.09, stoneD)
    loft(h, [(0, 0.0, 1.48, 0.0, 0.0), (0.0, -0.01, 1.5, 0.08, 0.08, 2.2), (0.0, -0.02, 1.58, 0.11, 0.115, 2.2),
             (0.0, 0.0, 1.7, 0.115, 0.12, 2.2), (0.0, 0.01, 1.78, 0.1, 0.1, 2.2), (0, 0.01, 1.82, 0.0, 0.0)], stone, n=16, arc=(0, 190))
    blob(h, (-0.03, -0.02, 1.66), 0.1, core, n=10, rings=5, sq=(0.9, 1.0, 1.3))
    for k, (z, s) in enumerate(((1.56, 0.03), (1.64, 0.04), (1.72, 0.035), (1.79, 0.03))):
        h.ico((-0.01, -0.1 + 0.02 * k, z), (s, s, s), stoneD, jit=0.4, seed=540 + k)                  # borda partida
    h.box((0.05, -0.115, 1.66), (0.06, 0.02, 0.016), core)                                           # o olho que sobrou
    h.box((0.06, -0.11, 1.69), (0.1, 0.03, 0.025), stoneL, top=(0.8, 1.0))                            # sobrancelha
    h.box((0.045, -0.105, 1.55), (0.08, 0.035, 0.03), stoneL)                                         # queixo
    for k in range(5):   # barba de pedra entalhada (só na metade que sobrou)
        h.seg((0.01 + k * 0.022, -0.1, 1.55), (0.015 + k * 0.024, -0.1 + 0.005 * k, 1.43), 0.02, stone, w2=0.01, d=0.02)
    # coroa: metade esquerda na cabeça, metade direita pairando torta
    for xs, loc, rot in ((1, (0, 0, 0), (0, 0, 0)), (-1, (-0.05, 0.02, 0.18), (6, -18, 10))):
        h.tf(loc=(loc[0], loc[1], 1.78 + loc[2]), rot=rot)
        loft(h, [(0, 0.0, 0.0, 0.125, 0.13, 2.0), (0, 0.0, 0.06, 0.13, 0.135, 2.0)], stoneL, n=16, arc=((0, 180) if xs > 0 else (180, 360)))
        for k in range(3):
            t = math.radians((30 + k * 60) if xs > 0 else (210 + k * 60)) - math.pi / 2
            c = (math.cos(t) * 0.125, math.sin(t) * 0.13)
            h.seg((c[0], c[1], 0.05), (c[0] * 1.1, c[1] * 1.1, 0.2 - 0.04 * (k % 2)), 0.05, stoneL, w2=0.008, d=0.03)
        h.reset()
    h.ico((-0.12, -0.02, 1.9), (0.03, 0.03, 0.03), core, jit=0.3, seed=545)
    return finish(name, cat, coll, P)


def build_rei_partido():
    """Monta o Rei Partido na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = rei_partido(c)
    r.location = (162, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


# ================================================================ Vigília da Chama
def faisca_faminta(coll, name='FaiscaFaminta', cat='Monsters'):
    """Mariposa da Vigília da Chama que come brasa: corpo de penugem chamuscada, abdômen de carvão em anéis com brasa entre
    eles, olhos compostos acesos, antenas de pena e uma tromba enrolada. Asas de papel queimado (duas por lado), escuras,
    com a borda em brasa, nervuras de cinza, furos queimados e uma mancha de olho acesa. Patas finas penduradas. Três
    faíscas orbitam (Orb0..2). Rig da mariposa (Body, WingL/WingR, Orb0..2)."""
    fuzz = mat('EmberMothFuzz', '#3a302a', rough=0.95)
    fuzzD = mat('EmberMothFuzzDark', '#221c18', rough=0.95)
    coal = mat('EmberMothCoal', '#161312', rough=0.9)
    wingM = mat('EmberMothWing', '#3e3530', rough=0.9)
    wingD = mat('EmberMothWingDark', '#262020', rough=0.9)
    ashV = mat('EmberMothAsh', '#6a625a', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    eye = mat('EmberMothEye', '#ffb040', emit=2.5)
    b = B()
    # tórax peludo e abdômen de carvão em anéis, com brasa entre eles
    b.ico((0, -0.08, 1.52), (0.16, 0.2, 0.15), fuzz, jit=0.12, seed=600, sub=2, m2=fuzzD, share=0.3)
    b.tf(loc=(0, 0.08, 1.5), rot=(-105, 0, 0))
    rings = [(0, 0.0, 0.0, 0.1, 0.1, 2.0)]
    for k in range(6):
        z = 0.06 + k * 0.08
        r = 0.13 - abs(k - 1.5) * 0.015 - k * 0.008
        rings += [(0, 0.0, z, r, r * 0.95, 2.0), (0, 0.0, z + 0.06, r * 0.86, r * 0.82, 2.0)]
    rings.append((0, 0.0, 0.58, 0.0, 0.0))
    mats = []
    for k in range(len(rings) - 1):
        mats.append(core if k % 2 == 0 and 0 < k < len(rings) - 2 else coal)
    loft(b, rings, mats, n=12)
    b.reset()
    # colar de penugem
    for k in range(10):
        t = 2 * math.pi * k / 10
        b.seg((math.cos(t) * 0.12, -0.2 + math.sin(t) * 0.05, 1.55 + math.sin(t) * 0.06), (math.cos(t) * 0.18, -0.24 + math.sin(t) * 0.04, 1.46),
              0.05, fuzzD if k % 2 else fuzz, w2=0.01, d=0.02)
    # cabeça, olhos compostos, tromba enrolada e antenas de pena
    b.ico((0, -0.3, 1.54), (0.1, 0.09, 0.09), fuzzD, jit=0.12, seed=601)
    for xs in (-1, 1):
        blob(b, (xs * 0.075, -0.34, 1.57), 0.05, eye, n=10, rings=6, sq=(0.8, 1.0, 1.1))
        pts = [(xs * 0.04, -0.36, 1.62), (xs * 0.12, -0.46, 1.78), (xs * 0.22, -0.5, 1.92), (xs * 0.3, -0.48, 2.02)]
        for k in range(3):
            b.seg(pts[k], pts[k + 1], 0.012, fuzzD, w2=0.009)
            for j in range(3):   # barbas da pena
                t = (j + 0.5) / 3
                c = tuple(pts[k][i] + (pts[k + 1][i] - pts[k][i]) * t for i in range(3))
                b.seg(c, (c[0] + xs * 0.06, c[1] + 0.03, c[2] - 0.03), 0.008, fuzz, w2=0.002, d=0.004)
    pts = [(0, -0.37, 1.48), (0, -0.42, 1.42), (0, -0.45, 1.36), (0, -0.42, 1.31), (0, -0.38, 1.32)]
    for k in range(4):
        b.seg(pts[k], pts[k + 1], 0.012, coal, w2=0.009)
    b.ico((0, -0.38, 1.32), (0.015, 0.015, 0.015), core, seed=602)
    # patas finas penduradas
    for i, (x, y) in enumerate(((0.07, -0.16), (-0.07, -0.16), (0.08, -0.06), (-0.08, -0.06), (0.07, 0.04), (-0.07, 0.04))):
        xs = 1 if x > 0 else -1
        knee = (x + xs * 0.1, y - 0.03, 1.34)
        b.seg((x, y, 1.42), knee, 0.016, coal, w2=0.012)
        b.seg(knee, (x + xs * 0.12, y - 0.05 + 0.02 * (i // 2), 1.16), 0.012, coal, w2=0.004)
    parts = []
    # asas de papel queimado, duas por lado, borda em brasa
    for side, pname in ((1, 'WingL'), (-1, 'WingR')):
        w = B()
        fore = [(0.12, -0.18, 1.58), (0.55, -0.42, 1.78), (0.98, -0.5, 1.92), (1.12, -0.3, 1.78), (1.02, -0.02, 1.62), (0.7, 0.06, 1.55),
                (0.36, 0.02, 1.52), (0.12, -0.02, 1.52)]
        hind = [(0.1, 0.0, 1.5), (0.4, 0.08, 1.48), (0.72, 0.2, 1.38), (0.78, 0.44, 1.28), (0.52, 0.56, 1.26), (0.28, 0.42, 1.36),
                (0.1, 0.16, 1.46)]
        for pts, m, off in ((fore, wingM, 0.0), (hind, wingD, -0.004)):
            P2 = [(x * side, y, z + off) for x, y, z in pts]
            c = tuple(sum(p[i] for p in P2) / len(P2) for i in range(3))
            n = len(P2)
            allp = P2 + [c]
            w.poly(allp, [(k, (k + 1) % n, n) for k in range(n)], m)
            w.poly(allp, [((k + 1) % n, k, n) for k in range(n)], m)
            for k in range(1, n - 1):   # borda em brasa (pula a raiz)
                p0, p1 = P2[k], P2[(k + 1) % n]
                if k < n - 2:
                    w.seg(p0, p1, 0.022, ember, w2=0.018, d=0.01)
            for k in (1, 2, 3):   # nervuras de cinza da raiz até a borda
                w.seg((P2[0][0], P2[0][1], P2[0][2] + 0.006), (P2[k][0] * 0.92, P2[k][1] * 0.92, P2[k][2] + 0.006), 0.012, ashV, w2=0.006, d=0.004)
        # mancha de olho acesa e furos queimados
        blob(w, (0.68 * side, -0.24, 1.72), 0.07, coal, n=10, rings=4, sq=(1.0, 1.0, 0.15))
        blob(w, (0.68 * side, -0.24, 1.73), 0.035, core, n=8, rings=4, sq=(1.0, 1.0, 0.2))
        for k, (x, y, z) in enumerate(((0.92, -0.2, 1.76), (0.5, 0.3, 1.36), (0.86, -0.38, 1.85))):
            blob(w, (x * side, y, z + 0.008), 0.035 - 0.008 * k, ember, n=8, rings=3, sq=(1.0, 1.0, 0.12))
            blob(w, (x * side, y, z + 0.012), 0.025 - 0.006 * k, coal, n=8, rings=3, sq=(1.0, 1.0, 0.12))
        parts.append((pname, w, (0.12 * side, 0, 1.5)))
    for i in range(3):   # faíscas que orbitam
        o = B()
        o.ico((0.9, 0, 1.4), (0.045, 0.045, 0.07), core, jit=0.3, seed=610 + i)
        o.ico((0.9, 0.0, 1.47), (0.02, 0.02, 0.04), eye, jit=0.3, seed=613 + i)
        parts.append(('Orb%d' % i, o, (0.9, 0, 1.4)))
    return finish_custom(name, cat, coll, b, parts)


def build_faisca():
    """Monta a Faísca Faminta na coleção Monsters, aplica o mid poly (sem subdividir as asas) e devolve o nome."""
    c = collection('Monsters')
    r = faisca_faminta(c)
    r.location = (166, 10, 0)
    midpoly(r, level=0, sharp_deg=60)
    return r.name


def carvoeiro_oco(coll, name='CarvoeiroOco', cat='Monsters'):
    """Carvoeiro que queimou junto com a carvoaria e ficou oco: corpo curvado de carvão rachado, peito aberto como um forno
    com brasas dentro, capuz de pano de fuligem com o rosto vazio e dois olhos de brasa. Nas costas, um cesto de vime
    queimado cheio de carvão aceso; na direita, uma pá de cabo comprido com a lâmina chamuscada. Pele de carvão em placas
    com rachaduras acesas, pés descalços de cinza. Pivôs humanos."""
    char = mat('CollierChar', '#1e1a18', rough=0.95)
    charL = mat('CollierCharLight', '#3a3430', rough=0.95)
    ash = mat('CollierAsh', '#6a625a', rough=0.95)
    cloth = mat('CollierCloth', '#2e2a26', rough=0.95)
    wicker = mat('CollierWicker', '#4a3424', rough=0.95)
    wood = mat('CollierWood', '#3a2a1e', rough=0.9)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    P = hparts(1.0)
    b = P['Body']
    # tronco curvado para a frente, peito aberto como boca de forno
    b.tf(loc=(0, 0.0, 0.88), rot=(14, 0, 0))
    loft(b, [(0, 0.0, 0.0, 0.17, 0.13, 2.0), (0, 0.0, 0.12, 0.19, 0.14, 2.0), (0, 0.0, 0.34, 0.23, 0.16, 2.0),
             (0, 0.01, 0.5, 0.26, 0.17, 2.0), (0, 0.02, 0.58, 0.14, 0.1, 2.0)], [char, char, charL, char], n=16, arc=(35, 325))
    loft(b, [(0, 0.06, 0.02, 0.12, 0.07, 2.0), (0, 0.08, 0.5, 0.17, 0.08, 2.0)], char, n=12)
    blob(b, (0, -0.02, 0.32), 0.11, core, n=10, rings=5, sq=(1.1, 0.7, 1.2))
    for k in range(4):
        b.ico((-0.06 + k * 0.04, -0.1, 0.2 + (k % 2) * 0.05), (0.035, 0.03, 0.03), char if k % 2 else charL, jit=0.3, seed=620 + k)
    for xs in (-1, 1):   # bordas do forno, lascadas
        b.ico((xs * 0.12, -0.13, 0.36), (0.05, 0.04, 0.16), charL, jit=0.3, seed=625 + xs)
    _ember_crack(b, (0.2, -0.06, 0.5), (0.22, -0.02, 0.1), ember, w=0.016, seed=627, n=4)
    _ember_crack(b, (-0.18, 0.08, 0.48), (-0.2, 0.1, 0.15), ember, w=0.014, seed=628, n=3)
    b.reset()
    loft(b, [(0, 0.0, 0.82, 0.2, 0.15, 2.0), (0, 0.0, 0.92, 0.2, 0.15, 2.0)], cloth, n=16)                 # cinto de pano
    for k in range(5):   # trapos pendurados do cinto
        x = -0.16 + k * 0.08
        b.seg((x, -0.13 + abs(x) * 0.2, 0.86), (x * 1.2, -0.16, 0.58 - 0.04 * (k % 2)), 0.07, cloth if k % 2 else ash, w2=0.03, d=0.01)
    # cesto de vime queimado nas costas, cheio de carvão aceso
    b.tf(loc=(0, 0.28, 1.25), rot=(-10, 0, 4))
    loft(b, [(0, 0, -0.25, 0.16, 0.12, 2.0), (0, 0, 0.1, 0.2, 0.15, 2.0), (0, 0, 0.18, 0.21, 0.16, 2.0)], wicker, n=12, caps=False)
    for k in range(5):
        loft(b, [(0, 0, -0.22 + k * 0.09, 0.17 + k * 0.009, 0.13 + k * 0.007, 2.0), (0, 0, -0.2 + k * 0.09, 0.17 + k * 0.009, 0.13 + k * 0.007, 2.0)],
             wood, n=12)
    loft(b, [(0, 0, -0.25, 0.0, 0.0), (0, 0, -0.25, 0.16, 0.12, 2.0)], wicker, n=12)
    for k in range(7):
        t = 2 * math.pi * k / 7
        b.ico((math.cos(t) * 0.1, math.sin(t) * 0.07, 0.2), (0.07, 0.06, 0.06), char if k % 2 else charL, jit=0.3, seed=630 + k, m2=ember, share=0.3)
    blob(b, (0, 0, 0.18), 0.12, core, n=10, rings=4, sq=(1.3, 1.0, 0.35))
    b.reset()
    for xs in (-1, 1):   # alças de corda
        b.seg((xs * 0.14, -0.05, 1.36), (xs * 0.15, 0.2, 1.35), 0.025, cloth, d=0.02)
        b.seg((xs * 0.15, -0.08, 1.0), (xs * 0.15, 0.2, 1.05), 0.025, cloth, d=0.02)
    # braços compridos de carvão; pá na direita
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.25 * side
        loft(a, [(x, -0.05, 1.38, 0.06, 0.06, 2.0), (x * 1.12, -0.1, 1.12, 0.05, 0.05, 2.0), (x * 1.15, -0.16, 0.9, 0.045, 0.045, 2.0),
                 (x * 1.15, -0.2, 0.74, 0.04, 0.04, 2.0)], [char, charL, char], n=8)
        blob(a, (x * 1.12, -0.1, 1.12), 0.03, core, n=6, rings=3)
        a.ico((x * 1.16, -0.22, 0.7), (0.045, 0.04, 0.05), charL, jit=0.25, seed=640 + side)
        for f in (-1, 0, 1):
            a.seg((x * 1.16 + f * 0.018, -0.24, 0.67), (x * 1.18 + f * 0.024, -0.27, 0.58), 0.013, char, w2=0.005)
    a = P['ArmR']
    a.seg((-0.29, -0.0, 1.25), (-0.29, -0.42, 0.08), 0.035, wood)
    a.tf(loc=(-0.29, -0.45, 0.06), rot=(-70, 0, 0))
    a.box((0, 0, 0.05), (0.2, 0.025, 0.24), charL, top=(0.85, 1.0))
    a.reset()
    _ember_crack(a, (-0.36, -0.52, 0.08), (-0.22, -0.48, 0.12), ember, w=0.012, seed=645, n=3)
    # pernas finas de carvão, pés de cinza
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.11 * side
        loft(l, [(x, 0.0, 0.86, 0.075, 0.075, 2.0), (x, -0.03, 0.5, 0.055, 0.055, 2.0), (x, 0.0, 0.1, 0.04, 0.04, 2.0)], [char, charL], n=8)
        blob(l, (x, -0.04, 0.5), 0.035, core, n=6, rings=3)
        l.box((x, -0.06, 0.035), (0.1, 0.22, 0.07), ash, top=(0.8, 0.6))
    # cabeça: capuz de fuligem com o rosto vazio e dois olhos de brasa
    h = P['Head']
    h.seg((0, 0.0, 1.42), (0, -0.06, 1.5), 0.06, char)
    loft(h, [(0, -0.04, 1.44, 0.15, 0.14, 2.1), (0, -0.08, 1.58, 0.15, 0.15, 2.1), (0, -0.05, 1.72, 0.12, 0.12, 2.1),
             (0, 0.02, 1.8, 0.06, 0.06, 2.1), (0, 0.08, 1.83, 0.0, 0.0)], cloth, n=14, arc=(38, 322))
    blob(h, (0, -0.07, 1.6), 0.11, char, n=10, rings=5)
    for xs in (-1, 1):
        blob(h, (xs * 0.04, -0.17, 1.62), 0.018, core, n=8, rings=4, sq=(1.2, 0.6, 0.8))
    h.ico((0.0, -0.18, 1.54), (0.03, 0.015, 0.02), ember, seed=648)
    return finish(name, cat, coll, P)


def build_carvoeiro():
    """Monta o Carvoeiro Oco na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = carvoeiro_oco(c)
    r.location = (170, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


def aticador_cinzas(coll, name='AticadorCinzas', cat='Monsters'):
    """Atiçadora da Vigília da Chama, a que mantém os fogos acesos: magra e alta, casaco longo de pano cinza de cinzas com a
    barra em tiras chamuscadas e acesas, avental de couro queimado com um fole pendurado, rosto de cinza clara com as faces
    fundas, nariz comprido e olhos de brasa nas órbitas, cabelo de fios de cinza com pontas acesas que sobem como fumaça.
    Na direita, o atiçador: vara longa de madeira carbonizada com a ponta curva em brasa. Mãos de dedos longos pretos de
    fuligem. Pivôs humanos."""
    coat = mat('StokerCoat', '#4a4440', rough=0.95)
    coatD = mat('StokerCoatDark', '#2e2a28', rough=0.95)
    leather = mat('StokerLeather', '#3a2a22', rough=0.9)
    skin = mat('StokerSkin', '#8a827a', rough=0.9)
    skinD = mat('StokerSkinDark', '#5a524c', rough=0.9)
    char = mat('CollierChar', '#1e1a18', rough=0.95)
    wood = mat('CollierWood', '#3a2a1e', rough=0.9)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    P = hparts(1.0)
    b = P['Body']
    loft(b, [(0, 0.03, 0.0, 0.3, 0.26, 2.2), (0, 0.02, 0.4, 0.24, 0.2, 2.2), (0, 0.0, 0.84, 0.17, 0.13, 2.2),
             (0, 0.0, 1.15, 0.19, 0.13, 2.2), (0, 0.0, 1.38, 0.19, 0.12, 2.2), (0, 0.0, 1.45, 0.08, 0.07, 2.2)],
         [coatD, coat, coat, coat, coatD], n=16)
    rnd = random.Random(650)
    for k in range(10):   # barra em tiras chamuscadas, algumas acesas
        a = -math.pi / 2 + 2 * math.pi * (k + 0.5) / 10
        L = 0.1 + 0.12 * rnd.random()
        b.seg((math.cos(a) * 0.29, 0.03 + math.sin(a) * 0.25, 0.14), (math.cos(a) * 0.32, 0.03 + math.sin(a) * 0.28, 0.14 - L),
              0.1, coatD, w2=0.03, d=0.012)
        if k % 3 == 0:
            b.seg((math.cos(a) * 0.322, 0.03 + math.sin(a) * 0.282, 0.06 - L * 0.4), (math.cos(a) * 0.325, 0.03 + math.sin(a) * 0.285, 0.14 - L),
                  0.04, ember, w2=0.012, d=0.014)
    # lapelas e gola alta
    for xs in (-1, 1):
        b.seg((xs * 0.05, -0.13, 1.4), (xs * 0.14, -0.12, 0.95), 0.07, coatD, w2=0.04, d=0.02)
    loft(b, [(0, 0.02, 1.36, 0.17, 0.12, 2.1), (0, 0.05, 1.55, 0.16, 0.1, 2.1)], coatD, n=12, arc=(100, 260))
    # avental de couro queimado e fole pendurado
    b.box((0, -0.15, 0.62), (0.28, 0.03, 0.5), leather, top=(0.7, 1.0))
    _ember_crack(b, (0.06, -0.17, 0.8), (-0.04, -0.17, 0.45), ember, w=0.014, seed=651, n=4)
    loft(b, [(0, 0.0, 0.86, 0.175, 0.135, 2.2), (0, 0.0, 0.92, 0.175, 0.135, 2.2)], leather, n=16)
    b.tf(loc=(0.2, -0.06, 0.66), rot=(0, 0, 25))
    b.box((0, 0, 0), (0.06, 0.18, 0.24), leather, top=(1.0, 0.45))
    b.box((0, 0, 0.0), (0.075, 0.16, 0.06), wood)
    b.seg((0, -0.04, -0.12), (0, -0.06, -0.24), 0.025, char, w2=0.012)
    b.reset()
    # braços longos e finos, dedos pretos
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.24 * side
        loft(a, [(x, 0.0, 1.38, 0.06, 0.06, 2.0), (x * 1.08, -0.04, 1.08, 0.06, 0.06, 2.0), (x * 1.12, -0.08, 0.84, 0.07, 0.065, 2.0)],
             coat, n=10, caps=False)
        a.seg((x * 1.12, -0.08, 0.86), (x * 1.13, -0.1, 0.72), 0.03, skinD, w2=0.025)
        for f in (-1.5, -0.5, 0.5, 1.5):
            a.seg((x * 1.13 + f * 0.014, -0.11, 0.71), (x * 1.15 + f * 0.022, -0.14, 0.58), 0.011, char, w2=0.004)
    # o atiçador
    a = P['ArmR']
    a.seg((-0.27, -0.12, 0.1), (-0.27, -0.13, 1.7), 0.035, wood)
    a.seg((-0.27, -0.13, 1.7), (-0.25, -0.2, 1.82), 0.03, char, w2=0.02)
    a.seg((-0.25, -0.2, 1.82), (-0.24, -0.3, 1.8), 0.022, core, w2=0.008)
    for z in (0.5, 1.0, 1.4):
        _ember_crack(a, (-0.285, -0.145, z), (-0.27, -0.15, z + 0.12), ember, w=0.008, seed=655 + int(z * 10), n=2)
    # pernas finas sob o casaco, botas de couro
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.09 * side
        l.seg((x, 0.0, 0.4), (x, -0.01, 0.08), 0.05, coatD, w2=0.045)
        l.box((x, -0.06, 0.04), (0.09, 0.24, 0.08), leather, top=(0.8, 0.6))
    # cabeça de cinza clara, faces fundas, olhos de brasa, cabelo que sobe como fumaça
    h = P['Head']
    h.seg((0, 0.01, 1.42), (0, 0.0, 1.5), 0.05, skinD)
    loft(h, [(0, 0.0, 1.48, 0.0, 0.0), (0, -0.02, 1.5, 0.05, 0.05, 2.2), (0, -0.02, 1.56, 0.07, 0.08, 2.2),
             (0, 0.0, 1.66, 0.085, 0.095, 2.2), (0, 0.01, 1.75, 0.08, 0.09, 2.2), (0, 0.01, 1.79, 0.0, 0.0)], skin, n=14)
    for xs in (-1, 1):
        blob(h, (xs * 0.035, -0.075, 1.67), 0.024, char, n=8, rings=4, sq=(1.0, 0.5, 0.8))
        blob(h, (xs * 0.035, -0.083, 1.67), 0.011, core, n=6, rings=3)
        blob(h, (xs * 0.05, -0.065, 1.58), 0.02, skinD, n=6, rings=3, sq=(0.6, 0.4, 1.4))     # faces fundas
    h.seg((0, -0.085, 1.66), (0, -0.13, 1.58), 0.022, skin, w2=0.008, d=0.02)                     # nariz comprido
    h.box((0, -0.085, 1.54), (0.04, 0.01, 0.008), char)
    rnd = random.Random(660)
    for k in range(9):   # cabelo de fios de cinza subindo como fumaça
        t = math.radians(100 + k * 20) - math.pi / 2
        x0, y0 = math.cos(t) * 0.07, math.sin(t) * 0.08 + 0.01
        tip = (x0 * 1.8 + (rnd.random() - 0.5) * 0.06, y0 * 1.6 + 0.08, 1.92 + rnd.random() * 0.12)
        h.seg((x0, y0, 1.74), tip, 0.03, coatD if k % 2 else skinD, w2=0.006, d=0.01)
        if k % 2 == 0:
            h.seg(tip, (tip[0] + 0.01, tip[1] + 0.02, tip[2] + 0.06), 0.01, ember, w2=0.003, d=0.008)
    return finish(name, cat, coll, P)


def build_aticador():
    """Monta a Atiçadora de Cinzas na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    # orçamento de monstro comum (1 500 a 4 000): caixas com 1 segmento por canto
    global BIG_SIZE
    old, BIG_SIZE = BIG_SIZE, 0.9
    try:
        r = aticador_cinzas(c)
    finally:
        BIG_SIZE = old
    r.location = (174, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


def bruto_escoria(coll, name='BrutoEscoria', cat='Monsters'):
    """Bruto da Vigília da Chama feito da escória que sobra das fogueiras: corpo corcunda de caroços derretidos que esfriaram
    (pardo-escuro e preto vítreo), escorridos de escória pingando dos ombros e do queixo, uma cratera de escória ainda líquida
    nas costas, cabeça pequena e baixa com a boca acesa. O braço direito arrasta uma massa de escória incandescente como
    clava; o esquerdo é curto e grosso. Pivôs do golem."""
    slag = mat('SlagBrown', '#3a2c26', rough=0.9)
    slagD = mat('SlagDark', '#221a18', rough=0.9)
    glass = mat('SlagGlass', '#141012', rough=0.3)
    crust = mat('SlagCrust', '#5a4436', rough=0.95)
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    b = B()
    rnd = random.Random(700)
    b.ico((0, 0.08, 1.45), (0.62, 0.5, 0.55), slag, jit=0.2, seed=701, sub=2)   # corcova
    b.ico((0, -0.06, 1.0), (0.46, 0.38, 0.36), slagD, jit=0.2, seed=702, sub=2)            # ventre
    for k in range(14):   # caroços derretidos espalhados
        t = rnd.random() * 2 * math.pi
        z = 1.0 + rnd.random() * 0.85
        r = 0.1 + rnd.random() * 0.1
        rad = 0.5 if z > 1.25 else 0.4
        b.ico((math.cos(t) * rad, 0.06 + math.sin(t) * rad * 0.75, z), (r, r, r * 0.85), glass if k % 3 == 0 else crust, jit=0.2, seed=703 + k)
    # cratera de escória líquida nas costas
    b.tf(loc=(0.05, 0.42, 1.75), rot=(-35, 0, 0))
    loft(b, [(0, 0, -0.05, 0.22, 0.18, 2.0), (0, 0, 0.06, 0.25, 0.21, 2.0), (0, 0, 0.1, 0.2, 0.16, 2.0)], crust, n=14, caps=False)
    loft(b, [(0, 0, 0.04, 0.0, 0.0), (0, 0, 0.05, 0.19, 0.15, 2.0)], core, n=14)
    b.reset()
    # escorridos pingando dos ombros, da cratera e do peito
    for k, (p0, p1) in enumerate((((0.45, -0.1, 1.75), (0.55, -0.2, 1.25)), ((-0.4, -0.2, 1.7), (-0.48, -0.3, 1.3)),
                                   ((0.12, 0.55, 1.7), (0.18, 0.6, 1.2)), ((-0.1, 0.52, 1.65), (-0.12, 0.55, 1.35)),
                                   ((0.0, -0.45, 1.55), (0.04, -0.45, 1.15)))):
        for t, r in ((0.0, 0.06), (0.45, 0.045), (0.85, 0.032)):
            c = tuple(p0[q] + (p1[q] - p0[q]) * t for q in range(3))
            blob(b, c, r, glass if k % 2 else slagD, n=8, rings=4, sq=(0.9, 0.7, 1.6))
        blob(b, p1, 0.03, ember if k % 2 == 0 else glass, n=8, rings=4, sq=(1.0, 1.0, 1.3))
    _ember_crack(b, (0.3, -0.42, 1.7), (0.2, -0.38, 1.1), ember, w=0.03, seed=715, n=5)
    _ember_crack(b, (-0.25, -0.4, 1.55), (-0.35, -0.3, 1.1), ember, w=0.024, seed=716, n=4)
    # cabeça pequena e baixa, boca acesa, escória pingando do queixo
    h = B()
    h.ico((0, -0.38, 1.9), (0.18, 0.16, 0.14), slagD, jit=0.15, seed=720, sub=2)
    h.box((0, -0.53, 1.84), (0.16, 0.03, 0.04), core, top=(0.7, 1.0))
    for xs in (-1, 1):
        blob(h, (xs * 0.06, -0.52, 1.95), 0.02, ember, n=6, rings=3)
    h.seg((0.02, -0.5, 1.8), (0.03, -0.52, 1.64), 0.04, glass, w2=0.015, d=0.03)
    blob(h, (0.03, -0.52, 1.63), 0.02, ember, n=6, rings=3)
    parts = [('Head', h, (0, -0.12, 2.1))]
    # braço direito arrasta a massa incandescente
    a = B(); x = -0.88
    a.ico((x, 0, 1.6), (0.27, 0.27, 0.38), slag, jit=0.12, seed=730, sub=2)
    a.ico((x - 0.04, -0.04, 1.05), (0.24, 0.24, 0.32), slagD, jit=0.15, seed=731)
    a.ico((x - 0.06, -0.12, 0.42), (0.36, 0.34, 0.32), crust, jit=0.18, seed=732, sub=2)
    blob(a, (x - 0.06, -0.38, 0.42), 0.17, core, n=10, rings=5, sq=(1.1, 0.5, 0.9))
    _ember_crack(a, (x - 0.36, -0.2, 0.6), (x - 0.3, -0.25, 0.2), ember, w=0.03, seed=733, n=4)
    _ember_crack(a, (x + 0.22, -0.2, 0.55), (x + 0.2, -0.28, 0.25), ember, w=0.03, seed=734, n=3)
    parts.append(('ArmR', a, (x, 0, 1.9)))
    # braço esquerdo curto e grosso
    a = B(); x = 0.86
    a.ico((x, 0, 1.58), (0.28, 0.28, 0.34), slag, jit=0.12, seed=740, sub=2)
    a.ico((x + 0.03, -0.06, 1.08), (0.27, 0.26, 0.28), slagD, jit=0.15, seed=741, sub=2)
    blob(a, (x + 0.04, -0.3, 1.0), 0.06, ember, n=8, rings=4)
    a.ico((x + 0.03, -0.1, 0.78), (0.24, 0.23, 0.2), glass, jit=0.2, seed=742)
    parts.append(('ArmL', a, (x, 0, 1.9)))
    for side, pn in ((1, 'LegL'), (-1, 'LegR')):
        l = B(); x = 0.32 * side
        l.ico((x, 0, 0.55), (0.26, 0.28, 0.32), slagD, jit=0.12, seed=750 + side, sub=2)
        l.ico((x, -0.06, 0.14), (0.28, 0.32, 0.15), crust, jit=0.15, seed=752 + side, zmin=0.0)
        blob(l, (x + side * 0.1, -0.24, 0.5), 0.04, ember, n=6, rings=3)
        parts.append((pn, l, (x, 0, 0.8)))
    return finish_custom(name, cat, coll, b, parts)


def build_bruto_escoria():
    """Monta o Bruto de Escória na coleção Monsters, aplica o mid poly (facetado: escória empedrada) e devolve o nome."""
    c = collection('Monsters')
    r = bruto_escoria(c)
    r.location = (178, 10, 0)
    midpoly(r, level=0, sharp_deg=40)
    return r.name


def devorador_brasas(coll, name='DevoradorBrasas', cat='Monsters'):
    """Chefe da Vigília da Chama: gigante corcunda de casca carbonizada que come o fogo da Pira. A peça marcante é a bocarra
    vertical que rasga a barriga de alto a baixo, com dentes de obsidiana dos dois lados e a garganta acesa por dentro. Cabeça
    pequena e baixa com chifres de carvão que fumegam nas pontas acesas, chaminés de carvão nas costas, braços longos com garras
    de obsidiana; a mão esquerda leva um punhado de brasas até a boca. Placas de casca com rachaduras acesas, pernas curtas e
    grossas. Pivôs do golem."""
    bark = mat('DevourerBark', '#2a2220', rough=0.95)
    barkD = mat('DevourerBarkDark', '#181412', rough=0.95)
    ashC = mat('DevourerAsh', '#5c544c', rough=0.95)
    obs = mat('EmberHoundObsidian', '#141414', rough=0.4)
    gum = mat('DevourerGum', '#5a1e14', rough=0.8)
    bone = mat('Fang', '#e8e2d0')
    ember = mat('CitadelEmber', '#ff5a14', emit=1.4)
    core = mat('CitadelEmberCore', '#ff8a2a', emit=2.0)
    b = B()
    # tronco corcunda de casca, mais largo embaixo (barriga)
    loft(b, [(0, 0.0, 0.7, 0.36, 0.3, 2.0), (0, -0.04, 0.95, 0.5, 0.42, 2.0), (0, -0.02, 1.3, 0.56, 0.44, 2.0),
             (0, 0.04, 1.65, 0.6, 0.42, 2.0), (0, 0.1, 1.95, 0.5, 0.36, 2.0), (0, 0.12, 2.1, 0.24, 0.2, 2.0)],
         [barkD, bark, bark, bark, barkD], n=20, arc=(18, 342))
    # a bocarra: garganta acesa, gengivas e duas fileiras de dentes de obsidiana
    loft(b, [(0, -0.1, 0.8, 0.0, 0.0), (0, -0.14, 0.86, 0.08, 0.12, 2.0), (0, -0.16, 1.3, 0.14, 0.2, 2.0), (0, -0.12, 1.74, 0.08, 0.12, 2.0),
             (0, -0.08, 1.8, 0.0, 0.0)], core, n=12)
    for xs in (-1, 1):
        b.tf(loc=(xs * 0.11, -0.45, 0.0), rot=(0, 0, 0))
        for k in range(9):
            z = 0.9 + k * 0.1
            w = 0.05 + 0.08 * math.sin(math.pi * (k + 0.5) / 9)
            b.seg((xs * (w + 0.06), 0.02, z), (xs * (w - 0.08), -0.03, z - 0.04), 0.06, bone, w2=0.008, d=0.045)
        b.reset()
        loft(b, [(xs * 0.14, -0.36, 0.86, 0.04, 0.04, 2.0), (xs * 0.22, -0.4, 1.3, 0.05, 0.05, 2.0), (xs * 0.13, -0.36, 1.76, 0.04, 0.04, 2.0)],
             gum, n=8)
        # lábios de casca grossa
        loft(b, [(xs * 0.17, -0.38, 0.82, 0.06, 0.06, 2.0), (xs * 0.27, -0.42, 1.3, 0.07, 0.08, 2.0), (xs * 0.16, -0.38, 1.8, 0.06, 0.06, 2.0)],
             barkD, n=8)
    blob(b, (0, 0.1, 2.06), 0.27, barkD, n=12, rings=6, sq=(1.0, 0.85, 0.5))   # fecha o alto do tronco
    # placas de casca com rachaduras acesas
    rnd = random.Random(800)
    for k in range(10):
        t = math.radians(30 + k * 32) - math.pi / 2
        z = 1.0 + (k % 4) * 0.25
        x, y = math.cos(t) * 0.55, -0.02 + math.sin(t) * 0.43
        b.ico((x, y, z), (0.14, 0.12, 0.16), bark if k % 2 else barkD, jit=0.25, seed=801 + k)
    for k, (p0, p1) in enumerate((((0.45, -0.25, 1.85), (0.52, -0.2, 1.1)), ((-0.48, -0.2, 1.8), (-0.55, -0.15, 1.05)),
                                   ((0.2, 0.42, 1.9), (0.3, 0.45, 1.0)), ((-0.25, 0.42, 1.85), (-0.2, 0.44, 1.1)))):
        _ember_crack(b, p0, p1, ember, w=0.03, seed=812 + k, n=5)
    # chaminés de carvão nas costas, bocas acesas
    for k, (x, y, z, h, tilt) in enumerate(((0.25, 0.35, 1.95, 0.5, 15), (-0.2, 0.38, 1.9, 0.4, -12), (0.02, 0.4, 2.0, 0.62, 3))):
        b.tf(loc=(x, y, z), rot=(-25, tilt, 0))
        loft(b, [(0, 0, -0.1, 0.11, 0.11, 2.0), (0, 0, h, 0.08, 0.08, 2.0), (0, 0, h + 0.04, 0.1, 0.1, 2.0)], barkD, n=8, caps=False)
        loft(b, [(0, 0, h - 0.02, 0.0, 0.0), (0, 0, h, 0.075, 0.075, 2.0)], core, n=8)
        b.reset()
    # ombros de cinza
    for xs in (-1, 1):
        b.ico((xs * 0.66, 0.05, 1.98), (0.3, 0.28, 0.2), ashC if xs > 0 else bark, jit=0.2, seed=820 + xs)
    # cabeça pequena e baixa com chifres de carvão fumegando
    h = B()
    h.ico((0, -0.3, 2.12), (0.2, 0.2, 0.16), bark, jit=0.15, seed=830, sub=2)
    h.box((0, -0.47, 2.15), (0.3, 0.06, 0.06), barkD, top=(0.8, 1.0))
    for xs in (-1, 1):
        blob(h, (xs * 0.07, -0.47, 2.1), 0.025, core, n=8, rings=4, sq=(1.3, 0.5, 0.7))
        pts = [(xs * 0.12, -0.3, 2.22), (xs * 0.26, -0.28, 2.38), (xs * 0.3, -0.2, 2.58), (xs * 0.26, -0.12, 2.72)]
        for k in range(3):
            h.seg(pts[k], pts[k + 1], 0.09 - k * 0.025, barkD, w2=0.07 - k * 0.025)
        h.ico(pts[3], (0.03, 0.03, 0.05), core, jit=0.3, seed=832 + xs)
    h.seg((0.02, -0.46, 2.02), (0.0, -0.5, 1.94), 0.12, barkD, w2=0.06, d=0.04)       # queixo
    parts = [('Head', h, (0, -0.12, 2.1))]
    # braços longos com garras; a esquerda leva brasas à boca
    for side, pn in ((1, 'ArmL'), (-1, 'ArmR')):
        a = B(); x = 0.88 * side
        loft(a, [(x, 0, 1.95, 0.18, 0.18, 2.0), (x * 1.03, -0.04, 1.6, 0.15, 0.15, 2.0), (x * 1.04, -0.08, 1.4, 0.11, 0.11, 2.0),
                 (x * 1.05, -0.1, 1.2, 0.13, 0.13, 2.0), (x * 1.04, -0.14, 0.95, 0.15, 0.14, 2.0), (x * 1.03, -0.18, 0.75, 0.1, 0.1, 2.0),
                 (x * 1.02, -0.2, 0.6, 0.14, 0.12, 2.0)], [bark, bark, barkD, bark, bark, barkD], n=12)
        blob(a, (x * 1.05, -0.24, 1.2), 0.05, core, n=8, rings=4)
        _ember_crack(a, (x * 1.12, -0.1, 1.75), (x * 1.13, -0.2, 0.9), ember, w=0.02, seed=840 + side, n=4)
        for f in (-1.5, -0.5, 0.5, 1.5):
            a.seg((x * 1.02 + f * 0.05, -0.28, 0.58), (x * 1.02 + f * 0.07, -0.4, 0.4), 0.04, obs, w2=0.006, d=0.035)
        parts.append((pn, a, (x, 0, 1.9)))
    a = parts[1][1]   # ArmL
    for k in range(5):
        a.ico((0.9 + (k % 3 - 1) * 0.06, -0.36 - (k // 3) * 0.05, 0.62 + (k % 2) * 0.05), (0.04, 0.04, 0.035), core if k % 2 else ember,
              jit=0.3, seed=845 + k)
    for side, pn in ((1, 'LegL'), (-1, 'LegR')):
        l = B(); x = 0.32 * side
        loft(l, [(x, 0, 0.8, 0.22, 0.24, 2.0), (x, -0.03, 0.45, 0.18, 0.2, 2.0), (x, -0.02, 0.2, 0.17, 0.19, 2.0)], [bark, barkD], n=12)
        l.ico((x, -0.1, 0.1), (0.24, 0.3, 0.12), barkD, jit=0.15, seed=850 + side, zmin=0.0)
        for f in (-1, 0, 1):
            l.seg((x + f * 0.08, -0.32, 0.08), (x + f * 0.1, -0.44, 0.02), 0.045, obs, w2=0.008, d=0.04)
        blob(l, (x, -0.21, 0.45), 0.04, core, n=6, rings=3)
        parts.append((pn, l, (x, 0, 0.8)))
    return finish_custom(name, cat, coll, b, parts)


def build_devorador():
    """Monta o Devorador de Brasas na coleção Monsters, aplica o mid poly e devolve o nome."""
    c = collection('Monsters')
    r = devorador_brasas(c)
    r.location = (184, 10, 0)
    midpoly(r, level=0, sharp_deg=55)
    return r.name


# ================================================================ Fenda da Geada Rubra
def estilhaco_fenda(coll, name='EstilhacoFenda', cat='Monsters'):
    """Caçador rápido que sai da Fenda da Geada Rubra: corpo curvado de lascas de gelo turvo com veios rubros acesos por
    dentro e crosta de geada branca nas juntas, cabeça de feixe de lascas com uma fresta rubra, braço direito que termina numa
    lâmina longa de gelo e esquerdo com três garras de lasca. Lascas soltas pairam atrás dos ombros. Pivôs humanos."""
    ice = mat('RimeIce', '#a9c7d6', rough=0.3)
    iceD = mat('RimeIceDeep', '#6f93a8', rough=0.3)
    snow = mat('RimeSnow', '#eef2f4')
    rock = mat('RimeRock', '#4c4f57', rough=0.95)
    core = mat('RimeCoreGlow', '#ff4a4a', emit=4.0)
    vein = mat('RimeVeinGlow', '#d8394a', emit=1.6)
    P = hparts(1.0)
    b = P['Body']
    # tronco curvado de lascas
    b.ico((0, 0.02, 1.22), (0.22, 0.16, 0.24), iceD, jit=0.2, seed=900)
    b.ico((0, 0.0, 0.98), (0.16, 0.12, 0.14), rock, jit=0.2, seed=901)
    _crystal_cluster(b, (0.0, 0.1, 1.32), 5, 0.38, ice, seed=902, up=(0, 0.7, 0.7))
    _crystal_cluster(b, (0.15, 0.05, 1.38), 3, 0.25, iceD, seed=903, up=(0.6, 0.4, 0.7))
    b.gem((0.02, -0.15, 1.22), 0.05, 0.14, core)
    for k in range(5):   # veios rubros saindo do núcleo
        a = math.radians(k * 72 + 20)
        b.seg((0.02 + math.cos(a) * 0.04, -0.15, 1.22 + math.sin(a) * 0.05), (0.02 + math.cos(a) * 0.18, -0.12, 1.22 + math.sin(a) * 0.2),
              0.018, vein, w2=0.006, d=0.015)
    for xs in (-1, 1):   # ombros de geada
        b.ico((xs * 0.22, 0.0, 1.4), (0.09, 0.09, 0.07), snow, jit=0.25, seed=905 + xs)
    # lascas soltas pairando atrás
    for k, (x, y, z) in enumerate(((0.28, 0.3, 1.6), (-0.22, 0.34, 1.55), (0.05, 0.42, 1.72))):
        b.tf(loc=(x, y, z), rot=(20 * k - 20, 15, 30 * k))
        loft(b, [(0, 0, -0.08, 0.0, 0.0), (0, 0, 0.0, 0.035, 0.03, 2), (0, 0, 0.12, 0.0, 0.0)], ice if k % 2 else iceD, n=6)
        b.reset()
    # braço direito: lâmina longa de gelo
    a = P['ArmR']
    a.ico((-0.29, 0.0, 1.24), (0.07, 0.07, 0.14), iceD, jit=0.2, seed=910)
    a.ico((-0.31, -0.04, 1.0), (0.06, 0.06, 0.12), ice, jit=0.2, seed=911)
    a.ico((-0.31, -0.06, 0.86), (0.05, 0.05, 0.05), snow, jit=0.25, seed=912)
    a.tf(loc=(-0.31, -0.1, 0.82), rot=(150, 0, 0))
    loft(a, [(0, 0, -0.05, 0.03, 0.06, 1.2), (0, 0, 0.3, 0.02, 0.07, 1.2), (0, 0, 0.62, 0.0, 0.0)], ice, n=4)
    a.seg((0, -0.0, 0.0), (0, 0.0, 0.5), 0.012, vein, w2=0.003, d=0.045)
    a.reset()
    # braço esquerdo: três garras de lasca
    a = P['ArmL']
    a.ico((0.29, 0.0, 1.24), (0.07, 0.07, 0.14), iceD, jit=0.2, seed=915)
    a.ico((0.31, -0.04, 1.0), (0.06, 0.06, 0.12), ice, jit=0.2, seed=916)
    a.ico((0.31, -0.07, 0.84), (0.06, 0.05, 0.05), rock, jit=0.25, seed=917)
    for f in (-1, 0, 1):
        a.seg((0.31 + f * 0.03, -0.09, 0.8), (0.32 + f * 0.05, -0.2, 0.6), 0.03, ice, w2=0.004, d=0.03)
    # pernas de lascas, pés de rocha com geada
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.12 * side
        l.ico((x, 0.0, 0.72), (0.08, 0.08, 0.16), iceD, jit=0.2, seed=920 + side)
        l.ico((x, -0.03, 0.34), (0.07, 0.07, 0.21), ice, jit=0.2, seed=922 + side)
        l.box((x, -0.06, 0.06), (0.12, 0.24, 0.12), rock, top=(0.8, 0.6))
        l.ico((x, -0.06, 0.13), (0.08, 0.12, 0.03), snow, jit=0.25, seed=924 + side)
    # cabeça: feixe de lascas com fresta rubra
    h = P['Head']
    h.ico((0, -0.04, 1.56), (0.11, 0.11, 0.11), iceD, jit=0.2, seed=930)
    h.box((0, -0.15, 1.56), (0.12, 0.02, 0.022), core)
    _crystal_cluster(h, (0, 0.0, 1.62), 5, 0.26, ice, seed=931, up=(0, 0.6, 0.8))
    return finish(name, cat, coll, P)


def build_estilhaco():
    """Monta o Estilhaço da Fenda na coleção Monsters (facetado: gelo lascado) e devolve o nome."""
    c = collection('Monsters')
    r = estilhaco_fenda(c)
    r.location = (188, 10, 0)
    midpoly(r, level=0, sharp_deg=35)
    return r.name


def colosso_geada_rubra(coll, name='ColossoGeadaRubra', cat='Monsters'):
    """Chefe da Fenda da Geada Rubra: colosso de geleira e rocha escura com o peito rachado mostrando um coração de cristal
    rubro, veios vermelhos acesos correndo pelo gelo, ombros de geleira com neve e punhos de rocha. A peça marcante: um cristal
    rubro enorme que brota das costas como uma chama congelada, cercado de espinhos de gelo azul. Cabeça baixa de gelo com
    chifres de lasca e olhos rubros. Pivôs humanos."""
    ice = mat('RimeIce', '#a9c7d6', rough=0.3)
    iceD = mat('RimeIceDeep', '#6f93a8', rough=0.3)
    snow = mat('RimeSnow', '#eef2f4')
    rock = mat('RimeRock', '#4c4f57', rough=0.95)
    rockD = mat('RimeRockDark', '#33353c', rough=0.95)
    red = mat('CrimsonCrystal', '#b8303a', rough=0.3)
    core = mat('RimeCoreGlow', '#ff4a4a', emit=4.0)
    vein = mat('RimeVeinGlow', '#d8394a', emit=1.6)
    P = hparts(1.0)
    b = P['Body']
    b.ico((0, 0.02, 1.18), (0.34, 0.26, 0.3), iceD, jit=0.15, seed=940)
    b.ico((0, 0.02, 0.94), (0.26, 0.2, 0.14), rockD, jit=0.15, seed=941)
    # peito rachado com o coração rubro
    for xs in (-1, 1):
        b.ico((xs * 0.13, -0.2, 1.2), (0.12, 0.08, 0.2), ice, jit=0.25, seed=942 + xs)
    b.gem((0, -0.22, 1.2), 0.08, 0.2, core)
    for k in range(6):
        a = math.radians(k * 60 + 10)
        b.seg((math.cos(a) * 0.06, -0.24, 1.2 + math.sin(a) * 0.07), (math.cos(a) * 0.3, -0.18, 1.2 + math.sin(a) * 0.26), 0.022, vein, w2=0.006, d=0.018)
    # ombros de geleira com neve
    for xs, s2 in ((1, 1.0), (-1, 0.85)):
        b.ico((xs * 0.36, 0.0, 1.4), (0.18 * s2, 0.18 * s2, 0.12 * s2), rock, jit=0.18, seed=945 + xs)
        b.ico((xs * 0.36, 0.01, 1.49), (0.17 * s2, 0.16 * s2, 0.05), snow, jit=0.2, seed=947 + xs)
    # o cristal rubro das costas, chama congelada, cercado de espinhos de gelo
    b.tf(loc=(0.03, 0.24, 1.35), rot=(-18, 6, 0))
    loft(b, [(0, 0, -0.1, 0.12, 0.1, 2), (0, 0, 0.4, 0.13, 0.11, 2), (0, 0.04, 0.7, 0.08, 0.07, 2), (0, 0.06, 0.95, 0.0, 0.0)], red, n=6)
    for k, (ox, h2, tilt) in enumerate(((0.12, 0.5, 25), (-0.12, 0.6, -22), (0.2, 0.35, 40), (-0.18, 0.4, -38))):
        b.tf(loc=(0.03 + ox, 0.26, 1.35), rot=(-18, 6 + tilt, 0))
        loft(b, [(0, 0, -0.05, 0.06, 0.05, 2), (0, 0, h2 * 0.7, 0.05, 0.045, 2), (0, 0, h2, 0.0, 0.0)], red if k % 2 else ice, n=6)
    b.reset()
    blob(b, (0.03, 0.3, 1.45), 0.06, core, n=8, rings=4)
    _crystal_cluster(b, (-0.2, 0.18, 1.48), 3, 0.3, ice, seed=950, up=(-0.5, 0.5, 0.8))
    _crystal_cluster(b, (0.25, 0.16, 1.5), 3, 0.3, iceD, seed=951, up=(0.5, 0.5, 0.8))
    # braços de gelo com punhos de rocha
    for side, part in ((1, 'ArmL'), (-1, 'ArmR')):
        a = P[part]; x = 0.36 * side
        a.ico((x, 0.0, 1.2), (0.11, 0.11, 0.18), ice, jit=0.15, seed=955 + side)
        a.ico((x * 1.03, -0.03, 0.92), (0.1, 0.1, 0.15), iceD, jit=0.15, seed=957 + side)
        a.ico((x * 1.05, -0.05, 0.7), (0.13, 0.13, 0.11), rock, jit=0.18, seed=959 + side)
        a.seg((x * 1.1, -0.1, 1.1), (x * 1.08, -0.12, 0.82), 0.014, vein, d=0.014)
        _crystal_cluster(a, (x * 1.1, 0.03, 0.76), 3, 0.14, red if side > 0 else ice, seed=961 + side, up=(side * 0.6, 0.2, 0.4))
    for side, part in ((1, 'LegL'), (-1, 'LegR')):
        l = P[part]; x = 0.15 * side
        l.ico((x, 0.0, 0.68), (0.1, 0.11, 0.2), iceD, jit=0.15, seed=965 + side)
        l.ico((x, -0.02, 0.32), (0.11, 0.11, 0.2), rock, jit=0.15, seed=967 + side)
        l.box((x, -0.05, 0.07), (0.17, 0.27, 0.14), rockD, top=(0.8, 0.7))
        l.ico((x, -0.05, 0.15), (0.1, 0.14, 0.03), snow, jit=0.2, seed=969 + side)
    # cabeça baixa de gelo, chifres de lasca, olhos rubros
    h = P['Head']
    h.ico((0, -0.06, 1.55), (0.12, 0.12, 0.11), ice, jit=0.15, seed=970)
    h.box((0, -0.16, 1.6), (0.2, 0.06, 0.04), rock, top=(0.8, 1.0))
    for xs in (-1, 1):
        h.box((xs * 0.045, -0.175, 1.56), (0.04, 0.012, 0.018), core)
        h.tf(loc=(xs * 0.09, -0.04, 1.62), rot=(-10, xs * 35, 0))
        loft(h, [(0, 0, 0.0, 0.035, 0.03, 2), (0, 0.02, 0.12, 0.025, 0.02, 2), (0, 0.05, 0.22, 0.0, 0.0)], iceD, n=6)
        h.reset()
    return finish(name, cat, coll, P)


def build_colosso_geada():
    """Monta o Colosso da Geada Rubra na coleção Monsters (facetado: gelo e rocha) e devolve o nome."""
    c = collection('Monsters')
    r = colosso_geada_rubra(c)
    r.location = (192, 10, 0)
    midpoly(r, level=0, sharp_deg=35)
    return r.name


# ================================================================ prévia (render das capturas em Art/previews)
def preview(name, path, ground='#8a6a58', bg=(0.06, 0.045, 0.04), warm=True, lens=60, res=(1200, 1200), dist=1.0):
    """Renderiza só o modelo, com chão, três luzes de área e câmera em 3/4 pela frente; restaura a cena depois."""
    sc = bpy.context.scene
    r = bpy.data.objects[name]
    keep = {r.name} | {c.name for c in r.children_recursive}
    pts = [c.matrix_world @ Vector(co) for c in r.children_recursive if c.type == 'MESH' for co in c.bound_box]
    lo = Vector((min(v.x for v in pts), min(v.y for v in pts), min(v.z for v in pts)))
    hi = Vector((max(v.x for v in pts), max(v.y for v in pts), max(v.z for v in pts)))
    cx, cy = (lo.x + hi.x) / 2, (lo.y + hi.y) / 2
    tgt = Vector((cx, cy, (lo.z + hi.z) / 2))
    k = max(0.6, max(hi.x - lo.x, hi.y - lo.y, hi.z - lo.z) / 2.2) * dist   # enquadra pelo maior lado
    hidden, made = [], []
    for o in sc.objects:
        if o.type in ('MESH', 'EMPTY', 'CURVE') and o.name not in keep and not o.hide_render:
            o.hide_render = True; hidden.append(o.name)
    bpy.ops.mesh.primitive_plane_add(size=14, location=(cx, cy, 0)); g = bpy.context.object; made.append(g)
    g.data.materials.append(mat('TmpGround', ground))

    def light(nm, off, energy, color):
        L = bpy.data.lights.new(nm, 'AREA'); L.energy = energy * k * k; L.color = color; L.size = 3 * k
        o = bpy.data.objects.new(nm, L); sc.collection.objects.link(o); o.location = tgt + Vector(off) * k
        o.rotation_euler = (tgt - o.location).to_track_quat('-Z', 'Y').to_euler(); made.append(o)
    key = (1, 0.88, 0.74) if warm else (0.88, 0.93, 1.0)
    light('TKey', (-2.5, -3.0, 2.6), 650, key)
    light('TFill', (3.0, -2.2, 1.0), 170, (0.7, 0.8, 1.0))
    light('TRim', (0.4, 3.2, 2.2), 520, (1, 0.75, 0.55) if warm else (0.75, 0.88, 1.0))
    cd = bpy.data.cameras.new('TCam'); cd.lens = lens
    cam = bpy.data.objects.new('TCam', cd); sc.collection.objects.link(cam); made.append(cam)
    cam.location = tgt + Vector((-2.4, -3.6, 0.9)) * k
    cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
    old = (sc.camera, sc.render.resolution_x, sc.render.resolution_y, sc.render.filepath)
    w = sc.world; bgn = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    oldbg = tuple(bgn.inputs[0].default_value); oldst = bgn.inputs[1].default_value
    bgn.inputs[0].default_value = (*bg, 1); bgn.inputs[1].default_value = 1.0
    sc.camera = cam; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.filepath = path
    try:
        bpy.ops.render.render(write_still=True)
    finally:
        sc.camera, sc.render.resolution_x, sc.render.resolution_y, sc.render.filepath = old
        bgn.inputs[0].default_value = oldbg; bgn.inputs[1].default_value = oldst
        for o in made: bpy.data.objects.remove(o, do_unlink=True)
        for n in hidden: sc.objects[n].hide_render = False
    return path
