"""
Kezor — bloco de equipamento do inventário no tema premium, modelado e renderizado no Blender (Cycles).

  eslot / eslot_hover   poço de pedra escura com moldura de aço chanfrada e rebites (9-slice 14 na tela)
  equip_bg              laje de pedra atrás dos slots (360x304 na tela)
  g_s_*                 silhuetas prateadas em relevo de cada peça, tiradas dos MODELOS 3D do próprio jogo
                        (elmo do Cavaleiro, peitoral do Marechal, grevas do Cruzado, luvas do Soberano, botas do Duelista, espada, pavês, asas, montaria, mascote);
                        anel e amuleto são modelados aqui.

    python Art/ui/blender/equip.py                 # tudo
    python Art/ui/blender/equip.py eslot s_helm    # algumas
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(__file__)
sys.path.insert(0, HERE)
import bpy  # noqa: E402
from mathutils import Vector, Euler  # noqa: E402
import kzb  # noqa: E402
from kzb import *  # noqa: E402,F401,F403
import icons  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'UI', 'Premium')
SAMPLES = int(os.environ.get('KZ_SAMPLES', '96'))
PIECES = {}


def piece(fn):
    PIECES[fn.__name__] = fn
    return fn


def out(name):
    return os.path.join(OUT, name + '.png')


def pewter():
    return metal('pewter', (0.42, 0.42, 0.44), rough=(0.26, 0.48), dirt=0.28, bump=0.06, noise_scale=0.05, ao_dist=6.0)


def granite(name='granite', base=(0.014, 0.0135, 0.013)):
    """pedra escura granulada (um pouco mais áspera e fria que a do console)."""
    m = stone(base, name)
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == 'BUMP')
    b.inputs['Strength'].default_value = 0.55
    v = nt.nodes.new('ShaderNodeTexVoronoi')
    v.inputs['Scale'].default_value = 0.9
    tc = nt.nodes.new('ShaderNodeTexCoord')
    nt.links.new(tc.outputs['Object'], v.inputs['Vector'])
    mx = nt.nodes.new('ShaderNodeMath')
    mx.operation = 'ADD'
    nt.links.new(b.inputs['Height'].links[0].from_socket, mx.inputs[0])
    sc = nt.nodes.new('ShaderNodeMath')
    sc.operation = 'MULTIPLY'
    sc.inputs[1].default_value = 0.5
    nt.links.new(v.outputs['Distance'], sc.inputs[0])
    nt.links.new(sc.outputs[0], mx.inputs[1])
    nt.links.new(mx.outputs[0], b.inputs['Height'])
    return m


# ============================================================================================== slot de equipamento

def eslot_scene(H=32):
    reset(SAMPLES)
    M = {'pewter': pewter(), 'gold': gold(), 'iron': iron()}
    path = chamfer_rect(-H, -H, H, H, 7)
    # moldura chanfrada: lábio de ferro, aresta de estanho polido, rampa para dentro
    sweep(path, [(0, 0), (0, 2.6), (0.6, 3.6), (1.6, 4.2)], M['iron'], 'lip')
    sweep(path, [(1.6, 4.2), (2.6, 5.4), (4.0, 5.9), (5.4, 5.6), (6.4, 4.6)], M['pewter'], 'edge')
    sweep(path, [(6.4, 4.6), (8.2, 2.8), (9.6, 1.2), (10.4, 0.2), (10.8, -0.6)], M['pewter'], 'ramp')
    sweep(path, round_profile(10.8, 11.8, -0.6, 0.4, 6, -0.6), M['gold'], 'filet')
    floor_plane(-H + 11, -H + 11, H - 11, H - 11, granite(), -1.0, 'well')
    for sx in (-1, 1):
        for sy in (-1, 1):
            ball(M['pewter'], sx * (H - 7.2), sy * (H - 7.2), 1.5, 4.6, f'rv{sx}{sy}', 0.85)
    camera(-H, -H, H, H)
    return path


@piece
def eslot():
    """slot de equipamento: 64x64 na tela, 9-slice 14 (28 na textura)."""
    path = eslot_scene()
    render(out('eslot'))
    # destaque: brilho quente na rampa e aresta mais clara
    glow = emissive((1.0, 0.62, 0.25), 0.9, 'hot')
    sweep(path, [(7.0, 4.2), (8.6, 2.6), (10.2, 0.6)], glow, 'hl')
    render(out('eslot_hover'))


@piece
def equip_bg():
    """laje de pedra atrás do bloco de equipamento: 360x304 na tela (cantos 24, estica no meio)."""
    reset(SAMPLES)
    W, H = 180, 152
    path = chamfer_rect(-W, -H, W, H, 10)
    plate(path, 1.0, granite('slab', (0.011, 0.0105, 0.01)), 'slab', 1.0, z0=-1.0)
    sweep(path, [(0, 0), (0, 2.0), (0.8, 2.8), (2.2, 3.0), (3.4, 2.2), (4.4, 0.6), (5.0, 0.0)], pewter(), 'rim')
    sweep(path, round_profile(5.0, 6.2, 0.0, 1.1, 6, 0.0), gold(), 'filet')
    camera(-W, -H, W, H)
    render(out('equip_bg'))


# ============================================================================================== silhuetas em relevo

SIL = {
    # nome: (modelos, vista: pitch, yaw)
    's_helm': (['Equip/Cavaleiro_Elmo'], 8, 24),
    's_armor': (['Equip/Marechal_Armadura'], 6, 18),
    's_pants': (['Equip/Cruzado_CalcaL', 'Equip/Cruzado_CalcaR'], 6, 12),
    's_gloves': (['Equip/Soberano_LuvaL', 'Equip/Soberano_LuvaR'], 10, 10),
    's_boots': (['Equip/Duelista_BotaL', 'Equip/Duelista_BotaR'], 12, 22),
    's_weapon': (['Equip/Arma_LaminaFerro'], 4, 20),
    's_shield': (['Equip/Escudo_PavesJuramento'], 4, 18),
    's_wings': (['Wings/Asas_Crepusculo'], 6, 0),
    's_mount': (['Mounts/Montaria_LoboBrasas'], 10, 40),
    's_pet': (['Pets/Mascote_DiabreteCinza'], 8, 24),
    's_ring': (None, 10, 0),
    's_amulet': (None, 4, 0),
}
KIND = {'s_weapon': 'Sword', 's_shield': 'Shield'}


def silver_all(meshes, mat):
    for o in meshes:
        o.data.materials.clear()
        o.data.materials.append(mat)
        me = o.data
        if me.attributes.get('custom_normal') is not None:
            me.attributes.remove(me.attributes['custom_normal'])
        for p in me.polygons:
            p.use_smooth = True
        try:
            me.set_sharp_from_angle(angle=math.radians(38))
        except Exception:
            pass


def model_ring(mat, gem):
    """anel em pé, de frente, levemente girado: aro grosso, engaste em cima e gema facetada."""
    objs = []
    bpy.ops.mesh.primitive_torus_add(major_radius=0.5, minor_radius=0.1, major_segments=48, minor_segments=12,
                                     location=(0, 0, 0), rotation=(math.radians(90), 0, math.radians(35)))
    t = bpy.context.active_object
    t.scale = (1, 1, 1.25)
    objs.append(t)
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.22, depth=0.16, location=(0, 0, 0.6))
    objs.append(bpy.context.active_object)
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.19, radius2=0.08, depth=0.16, location=(0, 0, 0.75))
    objs.append(bpy.context.active_object)
    for o in objs:
        o.data.materials.append(mat)
        for p in o.data.polygons:
            p.use_smooth = False
    return objs


def model_amulet(mat):
    """amuleto: corrente em U de elos e pingente em gota com aro."""
    objs = []
    n = 27
    for i in range(n):
        t = i / (n - 1)
        a = math.pi * (0.06 + 0.88 * t)
        x, z = math.cos(a) * 0.5, (1 - math.sin(a)) * 0.75 + 0.02
        ta = math.atan2(-math.cos(a) * 0.75, -math.sin(a) * 0.5)     # direção da corrente no plano XZ
        rot = (math.radians(90), ta, 0) if i % 2 == 0 else (0, ta, 0)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.042, minor_radius=0.013, major_segments=12, minor_segments=6,
                                         location=(x, 0, z), rotation=rot)
        o = bpy.context.active_object
        o.scale = (1.0, 1.0, 1.0)
        objs.append(o)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=0.2, location=(0, 0, -0.38))
    p = bpy.context.active_object
    p.scale = (1, 0.5, 1.35)
    objs.append(p)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.2, minor_radius=0.035, major_segments=32, minor_segments=8,
                                     location=(0, 0, -0.38), rotation=(math.radians(90), 0, 0))
    r = bpy.context.active_object
    r.scale = (1, 1.35, 1)
    objs.append(r)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.06, minor_radius=0.02, major_segments=12, minor_segments=6,
                                     location=(0, 0, -0.06), rotation=(math.radians(90), 0, 0))
    objs.append(bpy.context.active_object)
    for o in objs:
        o.data.materials.append(mat)
        for f in o.data.polygons:
            f.use_smooth = True
    return objs


def emboss(path):
    """sombra de relevo (para baixo-direita) e contorno escuro fino: a peça parece cravada na pedra."""
    im = Image.open(path).convert('RGBA')
    a = im.split()[3]
    sh = Image.new('L', im.size, 0)
    sh.paste(a, (3, 4))
    sh = sh.filter(ImageFilter.GaussianBlur(2.5))
    ring = a.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.0))
    sa = np.maximum(np.asarray(sh, np.float32) * 0.75, np.asarray(ring, np.float32) * 0.7) / 255
    base = np.zeros((im.height, im.width, 4), np.float32)
    base[..., :3] = (0.01, 0.008, 0.008)
    base[..., 3] = sa
    src = np.asarray(im, np.float32) / 255
    al = src[..., 3:4]
    oa = al + base[..., 3:4] * (1 - al)
    rgb = (src[..., :3] * al + base[..., :3] * base[..., 3:4] * (1 - al)) / np.maximum(oa, 1e-6)
    Image.fromarray((np.clip(np.concatenate([rgb, oa], -1), 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(path)


def silhouette(name):
    models, pitch, yaw = SIL[name]
    reset(SAMPLES)
    sc = bpy.context.scene
    sc.world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.9
    sc.view_settings.exposure = 0.0
    mat = metal('silver', (0.56, 0.56, 0.58), rough=(0.24, 0.42), dirt=0.45, bump=0.04, noise_scale=0.05, ao_dist=8.0)
    meshes = []
    if models:
        for i, mp in enumerate(models):
            ms = icons.import_model(mp)
            if len(models) == 2:
                # par (esquerda/direita): afasta para os dois lados sem sobrepor
                pts = icons.world_verts(ms)
                w = max(p.x for p in pts) - min(p.x for p in pts)
                cx = (max(p.x for p in pts) + min(p.x for p in pts)) / 2
                dx = (w * 0.55 if i == 0 else -w * 0.55) - cx
                for o in ms:
                    if o.parent is None:
                        o.location.x += dx
                bpy.context.view_layer.update()
            meshes += ms
        silver_all(meshes, mat)
    elif name == 's_ring':
        meshes = model_ring(mat, None)
    else:
        meshes = model_amulet(mat)
    d = {'kind': KIND.get(name, 'None'), 'slot': 'None'}
    icons.normalize(meshes, d)
    # câmera ortográfica na vista pedida; tamanho da imagem segue a proporção da peça (lado maior 256 px)
    rot = Euler((math.radians(90 - pitch), 0, math.radians(-yaw)), 'XYZ')
    R = rot.to_matrix()
    right, up, back = R.col[0], R.col[1], R.col[2]
    pts = icons.world_verts(meshes)
    xs, ys = [p.dot(right) for p in pts], [p.dot(up) for p in pts]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    wx, wy = (max(xs) - min(xs)) * 1.12, (max(ys) - min(ys)) * 1.12
    S = 256
    W, H = (S, max(16, int(S * wy / wx))) if wx >= wy else (max(16, int(S * wx / wy)), S)
    cam = bpy.data.cameras.new('cam')
    cam.type = 'ORTHO'
    cam.sensor_fit = 'HORIZONTAL' if wx >= wy else 'VERTICAL'
    cam.ortho_scale = max(wx, wy)
    cam.clip_start, cam.clip_end = 1, 6000
    co = bpy.data.objects.new('cam', cam)
    sc.collection.objects.link(co)
    co.rotation_euler = rot
    co.location = right * cx + up * cy + back * 2000
    sc.camera = co
    sc.render.resolution_x, sc.render.resolution_y = W, H
    for o in [o for o in bpy.data.objects if o.type == 'LIGHT']:
        bpy.data.objects.remove(o)
    tgt = right * cx + up * cy

    def area(nm, r, u, b, size, energy, color):
        o = kzb.add_area(nm, tgt + right * r + up * u + back * b, (0, 0, 0), size, energy, color)
        kzb.point_at(o, tgt)
        return o
    area('key', -600, 700, 800, 600, 9e6, (1.0, 0.97, 0.92))
    area('fill', 700, 100, 700, 900, 1.5e6, (0.8, 0.85, 1.0))
    area('rim', 500, 500, -700, 400, 3e6, (1.0, 0.9, 0.8))
    render(out('g_' + name))
    emboss(out('g_' + name))


for _n in SIL:
    PIECES[_n] = (lambda n: (lambda: silhouette(n)))(_n)


if __name__ == '__main__':
    names = sys.argv[1:] or list(PIECES)
    for n in names:
        print('->', n, flush=True)
        PIECES[n]()
