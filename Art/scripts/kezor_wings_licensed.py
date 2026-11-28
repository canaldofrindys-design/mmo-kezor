# -*- coding: utf-8 -*-
"""Asas de terceiros (licenciadas) convertidas para o formato de asas do jogo.

Fontes em Art/sources/wings/<pasta> (créditos em docs/CREDITOS.md). Para cada asa:
  1. importa o modelo (FBX/GLB); o par de asas vem na pose de descanso do esqueleto, sem animação;
     a borboleta vem como um quadrado com textura recortada, então a malha é gerada pelo contorno do alfa;
  2. coloca nas costas do herói no tamanho das asas do jogo (Z para cima, frente -Y, esquerda do herói = +X);
  3. divide em WingL / WingR (pivô na raiz de cada asa, onde o EntityView gira para bater) sob o nó "Wings";
  4. duplica as faces viradas (membranas finas: o Kezor/LowPoly descarta as costas das faces);
  5. grava as texturas em Resources/Textures/Equip/<Nome>_Base/_Normal/_Mask (R metal, G oclusão, B lisura)
     e o FBX em Resources/Models/Wings/<Nome>.fbx.

    /tmp/bv/bin/python Art/scripts/kezor_wings_licensed.py            # todas
    /tmp/bv/bin/python Art/scripts/kezor_wings_licensed.py Asas_Fada  # uma
No Blender do PC: abra o Scripting e rode o arquivo (KZ_RES aponta para Assets/Resources se precisar).
"""
import bpy, bmesh, os, sys, math
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
SRC = os.path.join(REPO, 'Art', 'sources', 'wings')
RES = os.environ.get('KZ_RES', os.path.join(REPO, 'Assets', 'Resources'))
sys.path.insert(0, HERE)
from kezor_lib import mat, collection, root, wipe  # noqa: E402

# largura total do par, topo das pontas, profundidade da raiz (costas = y 0,13) e altura do pivô (ombro)
WINGS = {
    'Asas_Demoniacas': dict(src='demon/demon_wings.fbx', base='demon/albedo.png', normal='demon/normal.png',
                            ao='demon/ao.png', smooth=0.32, width=2.75, top=2.12, y0=0.17, pivot_z=1.42, turn=180),
    'Asas_Grifo': dict(src='grifo/wing_low.fbx', base='grifo/wing_low_wing_low_BaseColor.png',
                       normal='grifo/wing_low_wing_low_Normal.png', smooth=0.22, width=2.7, top=2.18, y0=0.17,
                       pivot_z=1.40, turn=180, decimate=0.6),
    'Asas_Fada': dict(src='fada/butterfly_wings.glb', base='fada/butterfly_tex.png', smooth=0.5, width=2.3,
                      top=2.02, y0=0.19, pivot_z=1.36, turn=0, alpha_mesh=True),
}


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def imp(path):
    before = set(bpy.data.objects)
    if path.lower().endswith(('.glb', '.gltf')):
        bpy.ops.import_scene.gltf(filepath=path)
    else:
        bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def world_bmesh(objs):
    """junta as malhas importadas no espaço do mundo (esqueleto na pose de descanso)."""
    for o in objs:
        if o.type == 'ARMATURE':
            o.data.pose_position = 'REST'
            o.animation_data_clear()
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new()
    for o in objs:
        if o.type != 'MESH':
            continue
        ev = o.evaluated_get(dg)
        me = bpy.data.meshes.new_from_object(ev)
        me.transform(o.matrix_world)
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    return bm


def alpha_bmesh(tex_path, cells=(160, 80), thr=0.5):
    """malha recortada pelo contorno do alfa da textura (plano XZ, u -> x, v -> z, 1 x 0,5)."""
    from PIL import Image
    a = np.asarray(Image.open(tex_path).convert('RGBA'), dtype=np.float32)[..., 3] / 255.0
    H, W = a.shape
    nx, nz = cells

    def alpha(u, v):  # bilinear, v = 0 embaixo
        x, y = u * (W - 1), (1 - v) * (H - 1)
        x0, y0 = int(min(W - 2, max(0, math.floor(x)))), int(min(H - 2, max(0, math.floor(y))))
        fx, fy = x - x0, y - y0
        return (a[y0, x0] * (1 - fx) * (1 - fy) + a[y0, x0 + 1] * fx * (1 - fy)
                + a[y0 + 1, x0] * (1 - fx) * fy + a[y0 + 1, x0 + 1] * fx * fy)

    A = np.array([[alpha(i / nx, j / nz) for i in range(nx + 1)] for j in range(nz + 1)])
    keep = np.zeros((nz, nx), bool)
    for j in range(nz):
        for i in range(nx):
            keep[j, i] = max(A[j, i], A[j, i + 1], A[j + 1, i], A[j + 1, i + 1]) >= thr
    # vértices de fora (alfa < limiar) deslizam até o contorno, pela média dos cruzamentos nas arestas da grade
    pos = {}
    for j in range(nz + 1):
        for i in range(nx + 1):
            p = np.array([i / nx, j / nz])
            if A[j, i] < thr:
                hits = []
                for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    ii, jj = i + di, j + dj
                    if 0 <= ii <= nx and 0 <= jj <= nz and A[jj, ii] >= thr:
                        t = (thr - A[j, i]) / max(1e-6, A[jj, ii] - A[j, i])
                        hits.append(p + t * np.array([di / nx, dj / nz]))
                if hits:
                    p = np.mean(hits, axis=0)
            pos[(i, j)] = p
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new('UVMap')
    vs = {}

    def vert(i, j):
        if (i, j) not in vs:
            u, v = pos[(i, j)]
            vs[(i, j)] = (bm.verts.new(((u - 0.5), 0.0, (v - 0.5) * H / W)), (u, v))
        return vs[(i, j)]

    for j in range(nz):
        for i in range(nx):
            if not keep[j, i]:
                continue
            q = [vert(i, j), vert(i + 1, j), vert(i + 1, j + 1), vert(i, j + 1)]
            # célula de canto (só 1 vértice dentro) vira triângulo
            ins = [A[jj, ii] >= thr for ii, jj in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            if sum(ins) == 1:
                k = ins.index(True)
                q = [q[k], q[(k + 1) % 4], q[(k + 3) % 4]]
            try:
                f = bm.faces.new([x[0] for x in q])
            except ValueError:
                continue
            for lp, (_, uv) in zip(f.loops, q):
                lp[uvl].uv = uv
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    # normal virada para trás do herói (+Y): o lado pintado aparece para quem olha as costas
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    return bm


def decimate(bm, ratio):
    me = bpy.data.meshes.new('_dec')
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new('_dec', me)
    bpy.context.scene.collection.objects.link(o)
    md = o.modifiers.new('d', 'DECIMATE')
    md.ratio = ratio
    md.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get()
    out = bmesh.new()
    out.from_mesh(bpy.data.meshes.new_from_object(o.evaluated_get(dg)))
    bpy.data.objects.remove(o, do_unlink=True)
    return out


def place(bm, cfg):
    """gira, escala e posiciona o par nas costas do herói."""
    if cfg.get('turn'):
        bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(cfg['turn']), 3, 'Z'))
    co = np.array([v.co[:] for v in bm.verts])
    mn, mx = co.min(0), co.max(0)
    s = cfg['width'] / (mx[0] - mn[0])
    for v in bm.verts:
        v.co = Vector(((v.co.x - (mn[0] + mx[0]) / 2) * s, (v.co.y - mn[1]) * s + cfg['y0'], (v.co.z - mx[2]) * s + cfg['top']))


def half(bm, side):
    """cópia com as faces de um lado (side = +1 esquerda do herói, -1 direita)."""
    h = bm.copy()
    kill = [f for f in h.faces if (f.calc_center_median().x * side) <= 0]
    bmesh.ops.delete(h, geom=kill, context='FACES')
    loose = [v for v in h.verts if not v.link_faces]
    bmesh.ops.delete(h, geom=loose, context='VERTS')
    return h


def double_side(bm):
    """duplica as faces viradas ao contrário (o shader descarta o verso)."""
    faces = bm.faces[:]
    dup = bmesh.ops.duplicate(bm, geom=faces)
    nf = [g for g in dup['geom'] if isinstance(g, bmesh.types.BMFace)]
    bmesh.ops.reverse_faces(bm, faces=nf)
    bm.normal_update()
    for v in {v for f in nf for v in f.verts}:                 # 1,5 mm para fora: as duas faces não disputam o mesmo lugar
        v.co += v.normal * 0.0015
    return bm


def mesh_obj(bm, name, part, m, coll, parent, pivot):
    pv = Vector(pivot)
    for v in bm.verts:
        v.co -= pv
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(m)
    for p in me.polygons:
        p.use_smooth = True
    o = bpy.data.objects.new(name, me)
    coll.objects.link(o)
    o['pivot'] = tuple(pv)
    o['part'] = part
    o.parent = parent
    o.location = pv - Vector(parent['pivot'])
    return o


def avg_hex(path):
    from PIL import Image
    a = np.asarray(Image.open(path).convert('RGBA'), dtype=np.float32) / 255.0
    w = a[..., 3:4] > 0.5
    c = (a[..., :3] * w).sum((0, 1)) / max(1, w.sum())
    return '#%02x%02x%02x' % tuple(int(x * 255) for x in c)


def write_maps(name, cfg):
    from PIL import Image
    out = os.path.join(RES, 'Textures', 'Equip')
    os.makedirs(out, exist_ok=True)
    base = Image.open(os.path.join(SRC, cfg['base'])).convert('RGBA')
    base.convert('RGB').save(os.path.join(out, name + '_Base.png'))
    if cfg.get('normal'):
        Image.open(os.path.join(SRC, cfg['normal'])).convert('RGB').save(os.path.join(out, name + '_Normal.png'))
    w, h = base.size
    occ = (np.asarray(Image.open(os.path.join(SRC, cfg['ao'])).convert('L').resize((w, h))) if cfg.get('ao')
           else np.full((h, w), 255, np.uint8))
    mask = np.dstack([np.zeros((h, w), np.uint8), occ, np.full((h, w), int(cfg['smooth'] * 255), np.uint8)])
    Image.fromarray(mask, 'RGB').save(os.path.join(out, name + '_Mask.png'))


def build(name, cfg):
    clear()
    if cfg.get('alpha_mesh'):
        bm = alpha_bmesh(os.path.join(SRC, cfg['base']))
    else:
        objs = imp(os.path.join(SRC, cfg['src']))
        bm = world_bmesh(objs)
        for o in objs:
            bpy.data.objects.remove(o, do_unlink=True)
    if cfg.get('decimate'):                                     # penas: 34 mil triângulos é demais para cada herói
        bm = decimate(bm, cfg['decimate'])
    place(bm, cfg)
    coll = collection('Wings')
    wipe(name)
    r = root(name, coll, 'Wings')
    hub = bpy.data.objects.new(name + '.Wings', None)          # nó "Wings": o Gear procura WingL/WingR nele
    coll.objects.link(hub)
    hub['pivot'] = (0.0, 0.0, 0.0)
    hub['part'] = 'Wings'
    hub.parent = r
    m = mat('Wing_' + name, avg_hex(os.path.join(SRC, cfg['base'])), rough=0.7)
    gap = 0.06
    for side, part in ((1, 'WingL'), (-1, 'WingR')):
        h = double_side(half(bm, side))
        mesh_obj(h, name + '.' + part, part, m, coll, hub, (gap * side, cfg['y0'] + 0.02, cfg['pivot_z']))
    bm.free()
    write_maps(name, cfg)
    return r


def export(names):
    src = open(os.path.join(HERE, 'kezor_export.py'), encoding='utf-8').read().replace('print(export_all())', '')
    ns = {}
    exec(compile(src, 'kezor_export.py', 'exec'), ns)
    ns['OUT'] = os.path.join(RES, 'Models')
    ns['export_all'].__globals__['OUT'] = ns['OUT']
    return ns['export_all'](only=names)


if __name__ == '__main__':
    args = [a for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else sys.argv[1:]
    names = [n for n in args if n in WINGS] or list(WINGS)
    for n in names:
        print('->', n, flush=True)
        build(n, WINGS[n])
        print(export([n]), flush=True)
        if os.environ.get('KZ_BLEND'):
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.environ['KZ_BLEND'], n + '.blend'))
