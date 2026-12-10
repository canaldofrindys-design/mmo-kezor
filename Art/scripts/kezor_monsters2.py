# Kezor — Direção 2.0: monstros com modelo próprio para os mapas que ainda usavam outro modelo com outra cor.
# Requer a mesma cadeia do kezor_oficios.py (lib → humans → monsters → env → equip → classes2 → export → heroes2 → midpoly
# → heroes3) no mesmo namespace. Anatomia por loft (formas orgânicas) e passe mid poly.
# Hierarquia igual à do lobo: Body → Head, Leg0..Leg3 (0 = dianteira esq., 1 = dianteira dir., 2 = traseira esq., 3 = traseira dir.).
import math, random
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
    r = lince(c)
    r.location = (50, 10, 0)
    midpoly(r, level=1, sharp_deg=70)   # uma subdivisão: pelagem arredondada (~10 mil tris)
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
    r = escorpiao(c)
    r.location = (53, 10, 0)
    midpoly(r, level=1, sharp_deg=70, skip=tuple('Leg%d' % i for i in range(8)))   # pernas finas sem subdivisão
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
    r = harpia(c)
    r.location = (56, 10, 0)
    midpoly(r, level=1, sharp_deg=70, skip=('WingL', 'WingR'))
    return r.name
