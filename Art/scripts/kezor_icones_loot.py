# Kezor — Direção 2.0: ícones de poções, runas e materiais renderizados dos modelos de chão (kezor_loot.py).
# Gera um PNG transparente por modelo (câmera ortográfica em 3/4, três luzes de área, sem chão) em
# ~/Kezor-Blender-Export/loot_icons/<Modelo>.png, em 384 px. Depois, fora do Blender, kezor_icones_loot_fix.py reduz para
# 96 px, desenha o contorno escuro dos outros ícones e grava Art/icons/items/item_<id>.png (o "Gerar ícones" do Unity usa).
# Requer o namespace do kezor_loot.py (modelos já montados com build_loot).
#
# Uso no Blender:
#   exec(open(D + 'kezor_icones_loot.py', encoding='utf-8').read(), G)
#   G['render_loot_icons']()
import bpy, math, os
from mathutils import Vector


def render_loot_icons(names=None, res=384, out=None):
    """Renderiza cada modelo de LOOT sozinho, fundo transparente, e devolve a lista de arquivos."""
    names = names or LOOT
    out = out or os.path.expanduser(r"~\Kezor-Blender-Export\loot_icons")
    os.makedirs(out, exist_ok=True)
    sc = bpy.context.scene
    keep_state = (sc.render.film_transparent, sc.render.resolution_x, sc.render.resolution_y, sc.view_settings.view_transform,
                  sc.camera, sc.render.filepath)
    made, files = [], []
    cam_data = bpy.data.cameras.new('KzIconCam'); cam_data.type = 'ORTHO'
    cam = bpy.data.objects.new('KzIconCam', cam_data); sc.collection.objects.link(cam); made.append(cam)
    lights = []
    for nm, energy, color in (('KzIconKey', 600, (1.0, 0.9, 0.78)), ('KzIconFill', 220, (0.7, 0.76, 0.9)), ('KzIconRim', 380, (1.0, 0.95, 0.9))):
        L = bpy.data.lights.new(nm, 'AREA'); L.energy = energy; L.color = color; L.size = 2.0
        o = bpy.data.objects.new(nm, L); sc.collection.objects.link(o); made.append(o); lights.append(o)
    hidden = []
    try:
        sc.render.film_transparent = True
        sc.render.resolution_x = sc.render.resolution_y = res
        sc.view_settings.view_transform = 'Standard'
        sc.camera = cam
        for n in names:
            r = bpy.data.objects[n]
            keep = {r.name} | {c.name for c in r.children_recursive} | {o.name for o in made}
            for o in sc.objects:
                if o.name not in keep and not o.hide_render and o.type in ('MESH', 'EMPTY', 'CURVE', 'LIGHT'):
                    o.hide_render = True; hidden.append(o)
            pts = [c.matrix_world @ Vector(co) for c in r.children_recursive if c.type == 'MESH' for co in c.bound_box]
            lo = Vector((min(v.x for v in pts), min(v.y for v in pts), min(v.z for v in pts)))
            hi = Vector((max(v.x for v in pts), max(v.y for v in pts), max(v.z for v in pts)))
            tgt = (lo + hi) / 2
            size = max((hi - lo).length, 0.05)
            d = Vector((0.55, -1.0, 0.75)).normalized()   # 3/4 pela frente, de cima
            cam.location = tgt + d * size * 4
            cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
            cam_data.ortho_scale = size * 1.02
            for o, off in zip(lights, ((-1.2, -1.6, 1.8), (1.8, -0.8, 0.6), (0.4, 1.8, 1.4))):
                o.location = tgt + Vector(off) * size * 2
                o.rotation_euler = (tgt - o.location).to_track_quat('-Z', 'Y').to_euler()
                o.data.size = size * 2
                o.data.energy = {'KzIconKey': 600, 'KzIconFill': 220, 'KzIconRim': 380}[o.name.split('.')[0]] * size * size
            path = os.path.join(out, n + '.png')
            sc.render.filepath = path
            bpy.ops.render.render(write_still=True)
            files.append(path)
            for o in hidden:
                o.hide_render = False
            hidden.clear()
    finally:
        for o in hidden:
            o.hide_render = False
        (sc.render.film_transparent, sc.render.resolution_x, sc.render.resolution_y, sc.view_settings.view_transform,
         sc.camera, sc.render.filepath) = keep_state
        for o in made:
            data = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if isinstance(data, bpy.types.Camera):
                bpy.data.cameras.remove(data)
            elif isinstance(data, bpy.types.Light):
                bpy.data.lights.remove(data)
    return files
