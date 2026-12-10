# Kezor — Farol da Brasa (Brasalume v6): o marco da capital em terraços, no alto do terraço do Farol (arte original do Kezor).
#   Farol6 — torre de pedra escura de ~49 m com a brasa acesa numa lanterna de pilares, visível de qualquer ponto do Vale.
#
# Usa o kit da cidade v4 (kezor_city4.py: Kit, stone_course_ring, cone_roof, finish, export_fbx) e as mesmas convenções:
# Blender Z para cima, frente = -Y (Unity +Z), origem no chão no centro da base, cor no vértice 'Col' com oclusão assada.
# Caixas sem chanfro (cenário facetado). A base quadrada de 12 × 12 m bate com CityLayout.BeaconHalf (6 m); a brasa fica
# a ~41 m do chão (WorldBuilder.BuildBeacon põe a luz ali). Mudou aqui = mude lá também.
#
# Uso no Blender (com o kezor_city4.py e o kezor_palette.py na mesma pasta):
#   ns = {'__name__': 'kezor_city4', '__file__': D + 'kezor_city4.py'}
#   exec(open(D + 'kezor_city4.py', encoding='utf-8').read(), ns)
#   exec(open(D + 'kezor_farol6.py', encoding='utf-8').read(), ns)
#   ns['build_farol6'](out=r'C:\MuProtoUnity\Assets\Resources\Models')
import math, os, sys

if 'Kit' not in globals():   # rodando sozinho: carrega o kit da cidade v4
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from kezor_city4 import *   # noqa: F401,F403


def _flat(k):
    """Caixas sem chanfro (guia de arte: cenário facetado)."""
    raw = k.box
    def box(c, size, m, bev=0.02, **kw):
        return raw(c, size, m, bev=0.0, **kw)
    k.box = box
    return k


def farol6():
    """Farol da Brasa: embasamento quadrado com contrafortes e porta, fuste octogonal em dois estágios com seteiras acesas,
    balcão com ameias, lanterna de oito pilares com a brasa no meio e agulha de lousa com remate dourado."""
    k = _flat(Kit('Farol6', 6101))
    # ---- embasamento: degrau, bloco de 11 m com fiadas, contrafortes nos cantos e a porta da frente (-Y)
    k.box((0, 0, 0.3), (12.0, 12.0, 0.6), 'stone2')
    for i in range(6):
        z = 0.6 + i * 1.4
        inset = 0.0 if i % 2 == 0 else 0.08
        k.box((0, 0, z + 0.7), (11.0 - inset, 11.0 - inset, 1.4), 'stone' if i % 2 == 0 else 'stone2', var=k.tone(0.05))
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.box((sx * 5.4, sy * 5.4, 4.6), (1.8, 1.8, 9.2), 'stone2', top=(0.75, 0.75))
            k.box((sx * 5.4, sy * 5.4, 9.5), (1.4, 1.4, 0.6), 'stone_lt')
    k.box((0, -5.56, 2.2), (2.4, 0.2, 3.4), 'wood')                 # porta
    k.box((0, -5.7, 4.2), (3.2, 0.5, 0.6), 'stone_lt')               # verga
    for sx in (-1, 1):
        k.box((sx * 1.5, -5.7, 2.2), (0.5, 0.5, 4.0), 'stone_lt')    # ombreiras
        k.box((sx * 2.9, -5.62, 6.4), (0.9, 0.12, 2.6), 'cloth_r')  # estandartes da cidade
    # cornija e ameias do terraço do embasamento
    k.box((0, 0, 9.2), (12.0, 12.0, 0.6), 'stone_lt')
    for i in range(7):
        t = -5.4 + i * 1.8
        for (x, y) in ((t, -5.7), (t, 5.7), (-5.7, t), (5.7, t)):
            k.box((x, y, 9.95), (0.9, 0.9, 0.9) if abs(x) > 5 and abs(y) > 5 else ((0.9, 0.45, 0.9) if abs(y) > 5 else (0.45, 0.9, 0.9)), 'stone')
    # ---- fuste: dois estágios octogonais com cordão entre eles e seteiras acesas
    stone_course_ring(k, 0, 0, 3.9, 9.5, 24.0, m='stone', alt='stone2', n=8, ch=(1.1, 1.4), thick=0.18)
    k.lathe((0, 0, 23.9), [(3.92, 0), (4.35, 0.3), (4.35, 0.6), (3.5, 0.9)], 'stone_lt', n=8)
    stone_course_ring(k, 0, 0, 3.4, 24.5, 36.0, m='stone', alt='stone2', n=8, ch=(1.1, 1.4), thick=0.16)
    for i in range(4):
        k.push((0, 0, 0), rz=i * 90 + 22.5)
        for zz, r in ((14.0, 3.9), (19.5, 3.9), (28.5, 3.4), (33.0, 3.4)):
            k.box((r + 0.04, 0, zz), (0.12, 0.3, 1.4), 'glass_dim', bev=0)
        k.pop()
    # ---- balcão da lanterna com ameias e mísulas
    k.lathe((0, 0, 35.9), [(3.42, 0), (4.6, 0.5), (4.6, 0.9)], 'stone_lt', n=8)
    for i in range(16):
        k.push((0, 0, 0), rz=i * 22.5)
        k.box((4.35, 0, 37.25), (0.5, 0.9, 0.8), 'stone', var=k.tone(0.05))
        k.pop()
    # ---- lanterna: oito pilares, a bacia de ferro e a brasa acesa
    for i in range(8):
        k.push((0, 0, 0), rz=i * 45 + 22.5)
        k.box((2.9, 0, 39.6), (0.55, 0.55, 5.4), 'stone2')
        k.pop()
    k.cyl((0, 0, 37.0), 1.9, 1.3, 'iron', n=8)
    k.cyl((0, 0, 38.3), 1.6, 1.6, 'fire', n=8)
    k.cyl((0, 0, 39.9), 1.1, 1.6, 'fire', n=6)
    k.cyl((0, 0, 41.4), 0.6, 1.2, 'fire', n=5)
    k.lathe((0, 0, 42.3), [(3.3, 0), (3.7, 0.3), (3.7, 0.7)], 'stone_lt', n=8)
    # ---- agulha de lousa com remate dourado
    cone_roof(k, 0, 0, 43.0, 3.9, 6.0, rows=6, n=8)
    k.cyl((0, 0, 48.8), 0.08, 2.0, 'gold', n=6)
    k.box((0, 0, 50.2), (0.1, 1.1, 0.6), 'cloth_r', bev=0)
    k.meta_size = (12.0, 12.0)
    return k


def build_farol6(out=None, ao=True, coll_name='Capital6'):
    """Monta (e exporta, com out) o Farol6. Retorna (nome, triângulos, medidas)."""
    coll = bpy.data.collections.get(coll_name)
    if coll is None:
        coll = bpy.data.collections.new(coll_name)
        bpy.context.scene.collection.children.link(coll)
    old = bpy.data.objects.get('Farol6')
    if old is not None:
        bpy.data.objects.remove(old, do_unlink=True)
    ob = build_object(farol6, coll, ao=ao)
    if out:
        export_fbx(ob, os.path.join(out, 'Environment', ob.name + '.fbx'))
    rep = (ob.name, tri_count(ob), tuple(round(v, 2) for v in ob.dimensions))
    print(f'[farol6] {rep}', flush=True)
    return rep


if __name__ == '__main__' and '--out' in sys.argv:
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    build_farol6(out=argv[argv.index('--out') + 1])
