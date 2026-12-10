# Kezor — Direção 2.0: monstros com modelo próprio para os mapas que ainda usavam outro modelo com outra cor.
# Requer a mesma cadeia do kezor_oficios.py (lib → humans → monsters → env → equip → classes2 → export → heroes2 → midpoly
# → heroes3) no mesmo namespace. Anatomia por loft (formas orgânicas) e passe mid poly.
# Hierarquia igual à do lobo: Body → Head, Leg0..Leg3 (0 = dianteira esq., 1 = dianteira dir., 2 = traseira esq., 3 = traseira dir.).
import math, random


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
