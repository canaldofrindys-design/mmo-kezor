# -*- coding: utf-8 -*-
"""Converte o "knight warrior" (modelo gerado no Tripo, esqueleto Mixamo) no herói base do Kezor (Guardião Rúnico).

Fonte: Art/fontes/cavaleiro/knight_warrior.glb. Saída: Assets/Resources/Models/Classes/GuardiaoRunicoBase.fbx.
Roda fora da Unity, com o Blender como módulo Python (pip install bpy):
    python kezor_cavaleiro.py Art/fontes/cavaleiro/knight_warrior.glb Assets/Resources/Models/Classes/GuardiaoRunicoBase.fbx

  1. pose neutra: coxas, canelas, braços e antebraços apontados para baixo e a pose aplicada na malha;
  2. escala: coxa na altura 0,92 (a do esqueleto do jogo), pés no chão, quadril no centro;
  3. capa: corta o que voa para fora da caixa do corpo (a capa esculpida ao vento ficava congelada ao andar);
  4. cor de vértice: média 3×3 da textura base, alfa 1 (o shader Kezor/LowPoly não usa textura);
  5. pesos: ossos Mixamo somados nos 15 ossos do jogo (KezorAnim.BoneNames) e gravados nas UV KZ_W0..3;
  5b. capa: o tecido azul atrás do tronco vai para a corrente Cape0..2 (ossos 15..17), balançada no jogo pelo CapeSway;
  6. Body com os pivôs Head, ArmL, ArmR, LegL, LegR e as juntas Chest, ForeArm*, Hand*, Shin*, Foot* e Cape0..2 (o SkinRig usa).
"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector, Quaternion, Matrix
SRC, OUT = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
mesh = next(o for o in bpy.data.objects if o.type == 'MESH' and len(o.vertex_groups) > 0)
for o in [o for o in bpy.data.objects if o.type == 'MESH' and o is not mesh]: bpy.data.objects.remove(o)
P = 'mixamorig:'
def pb(n): return arm.pose.bones[P + n]

# ---------------------------------------------------------------- 1. pose neutra: pernas retas, braços pendendo
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
def aim(name, child, target_dir):
    bpy.context.view_layer.update()
    b = pb(name)
    mw = arm.matrix_world
    h = mw @ b.head; t = mw @ pb(child).head
    cur = (t - h).normalized()
    q = cur.rotation_difference(target_dir.normalized())
    # rotação em espaço do mundo em torno da cabeça do osso
    M = mw.inverted() @ (Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h)) @ mw
    b.matrix = M @ b.matrix
DOWN = Vector((0, 0, -1))
for side, sx in (('Left', 1), ('Right', -1)):
    aim(side + 'UpLeg', side + 'Leg', Vector((sx * 0.06, 0, -1)))
    aim(side + 'Leg', side + 'Foot', Vector((sx * 0.02, 0.02, -1)))
    aim(side + 'Arm', side + 'ForeArm', Vector((sx * 0.22, 0.02, -1)))
    aim(side + 'ForeArm', side + 'Hand', Vector((sx * 0.12, -0.08, -1)))
bpy.context.view_layer.update()
bpy.ops.object.mode_set(mode='OBJECT')
# aplica a pose na malha (o modificador de armadura do glTF)
bpy.context.view_layer.objects.active = mesh
for m in list(mesh.modifiers):
    if m.type == 'ARMATURE':
        bpy.ops.object.modifier_apply(modifier=m.name)
# posições das juntas na pose nova
bpy.context.view_layer.update()
J = {n.replace(P, ''): (arm.matrix_world @ pbn.head) for n, pbn in [(b.name, b) for b in arm.pose.bones]}
# malha em coordenadas do mundo
mesh.data.transform(mesh.matrix_world); mesh.parent = None; mesh.matrix_world = Matrix.Identity(4)

# ---------------------------------------------------------------- 2. escala e posição: coxa na altura 0,92 do esqueleto do jogo
hipz = (J['LeftUpLeg'].z + J['RightUpLeg'].z) / 2
feet = min(v.co.z for v in mesh.data.vertices)
S = 0.92 / (hipz - feet)
cx = (J['LeftUpLeg'].x + J['RightUpLeg'].x) / 2; cy = (J['LeftUpLeg'].y + J['RightUpLeg'].y) / 2
T = Matrix.Scale(S, 4) @ Matrix.Translation(Vector((-cx, -cy, -feet)))
mesh.data.transform(T)
J = {k: T @ v for k, v in J.items()}
print('ESCALA', S, 'altura', max(v.co.z for v in mesh.data.vertices))
for k in ['Hips','LeftUpLeg','LeftLeg','LeftFoot','RightUpLeg','RightLeg','RightFoot','Spine2','Neck','Head','HeadTop_End','LeftArm','LeftForeArm','LeftHand','RightArm','RightForeArm','RightHand']:
    if k in J: print('J', k, tuple(round(x, 3) for x in J[k]))

# ---------------------------------------------------------------- 3. capa
import bmesh
XMIN, XMAX, YMIN = -0.33, 0.36, -0.32   # caixa do corpo (m): o que passa daqui é a capa voando
bm = bmesh.new(); bm.from_mesh(mesh.data)
dead = [f for f in bm.faces if (lambda c: c.x < XMIN or c.x > XMAX or c.y < YMIN)(f.calc_center_median())]
n0 = len(bm.faces)
touched = set(v.index for f in dead for v in f.verts)
bmesh.ops.delete(bm, geom=dead, context='FACES')
# ilhas pequenas que sobraram soltas
bm.faces.ensure_lookup_table()
seen = set(); small = []
for f in bm.faces:
    if f.index in seen: continue
    stack = [f]; isl = []; seen.add(f.index)
    while stack:
        g = stack.pop(); isl.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h.index not in seen: seen.add(h.index); stack.append(h)
    if len(isl) < 60 and any(v.index in touched for g in isl for v in g.verts): small += isl
bmesh.ops.delete(bm, geom=small, context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
print('faces', n0, '->', len(bm.faces), 'cortadas', len(dead), 'ilhas', len(small))
bm.to_mesh(mesh.data); bm.free()

me = mesh.data
o = mesh

# ---------------------------------------------------------------- cor de vértice a partir da textura base
img = None
for m in me.materials:
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image and 'basecolor' in n.image.name.lower(): img = n.image
if img is None:
    img = next(i for i in bpy.data.images if 'basecolor' in i.name.lower())
w, h = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, img.channels)[:, :, :3]
uv = np.zeros(len(me.loops) * 2, dtype=np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
# média 3×3 texels: menos ruído de textura (o jogo é mid poly estilizado)
xs = np.clip((uv[:, 0] % 1.0) * (w - 1), 1, w - 2); ys = np.clip((uv[:, 1] % 1.0) * (h - 1), 1, h - 2)
acc = np.zeros((len(uv), 3), np.float32)
for dx in (-1, 0, 1):
    for dy in (-1, 0, 1):
        acc += px[(ys + dy).astype(int), (xs + dx).astype(int)]
col = acc / 9.0
# o shader do jogo é mais escuro que o PBR: um pouco de brilho e contraste
col = np.clip(col * 1.18 + 0.02, 0, 1)
for a in list(me.color_attributes): me.color_attributes.remove(a)
ca = me.color_attributes.new(name='Col', type='BYTE_COLOR', domain='CORNER')
rgba = np.concatenate([col, np.ones((len(col), 1), np.float32)], 1)   # alfa 1 = não emissivo
ca.data.foreach_set('color_srgb', rgba.ravel())

# ---------------------------------------------------------------- pesos Mixamo → ossos do jogo (KezorAnim.BoneNames)
BONE_ORDER = ['Body', 'Chest', 'Head', 'ArmL', 'ForeArmL', 'HandL', 'ArmR', 'ForeArmR', 'HandR',
              'LegL', 'ShinL', 'FootL', 'LegR', 'ShinR', 'FootR']
def kz(name):
    n = name.replace('mixamorig:', '')
    for side, s in (('Left', 'L'), ('Right', 'R')):
        if n.startswith(side):
            r = n[len(side):]
            if r == 'Shoulder': return 'Chest'
            if r == 'Arm': return 'Arm' + s
            if r == 'ForeArm': return 'ForeArm' + s
            if r.startswith('Hand'): return 'Hand' + s
            if r == 'UpLeg': return 'Leg' + s
            if r == 'Leg': return 'Shin' + s
            if r.startswith('Foot') or r.startswith('Toe'): return 'Foot' + s
    if n in ('Hips', 'Spine'): return 'Body'
    if n in ('Spine1', 'Spine2'): return 'Chest'
    if n in ('Neck', 'Head') or n.startswith('HeadTop'): return 'Head'
    return 'Body'
gname = {g.index: kz(g.name) for g in o.vertex_groups}
per_v = []
for v in me.vertices:
    acc = {}
    for g in v.groups:
        if g.weight > 1e-4: acc[gname[g.group]] = acc.get(gname[g.group], 0) + g.weight
    if not acc: acc = {'Body': 1.0}
    lst = sorted(acc.items(), key=lambda t: -t[1])[:4]
    tot = sum(x for _, x in lst)
    lst = [(BONE_ORDER.index(b), x / tot) for b, x in lst] + [(0, 0.0)] * 4
    per_v.append(lst[:4])
# ---------------------------------------------------------------- capa: 3 ossos de balanço (Cape0..2, índices 15..17)
# A capa é o tecido azul atrás do tronco. Os vértices dela passam do peito para uma corrente de 3 ossos que o jogo
# balança por mola (CapeSway.cs): o topo continua preso aos ombros, a barra é quem mais balança.
li = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li)
NV = len(me.vertices)
vcol = np.zeros((NV, 3)); cnt = np.zeros(NV); np.add.at(vcol, li, col); np.add.at(cnt, li, 1); vcol /= np.maximum(cnt, 1)[:, None]
VC = np.array([v.co[:] for v in me.vertices])
blue = (vcol[:, 2] > vcol[:, 0] * 1.15) & (vcol[:, 2] > vcol[:, 1] * 1.05)
cand = blue & (VC[:, 1] > 0.02) & (VC[:, 2] > 0.35) & (VC[:, 2] < 1.40)
# só as ilhas grandes (a capa em si); manchas azuis soltas nas pernas e nos braços ficam como estão
# (o glTF duplica vértices nas costuras de UV: solda por posição antes de juntar as ilhas)
key = {}
weld = np.array([key.setdefault(tuple(np.round(VC[i] * 1000).astype(int)), i) for i in range(NV)])
adj = [[] for _ in range(NV)]
for i in range(NV):
    if weld[i] != i: adj[i].append(weld[i]); adj[weld[i]].append(i)
for e in me.edges:
    a, b = e.vertices
    if cand[a] and cand[b]: adj[a].append(b); adj[b].append(a)
cape = np.zeros(NV, bool); seen = np.zeros(NV, bool)
for st in np.nonzero(cand)[0]:
    if seen[st]: continue
    comp = [st]; seen[st] = True; k = 0
    while k < len(comp):
        for nb in adj[comp[k]]:
            if not seen[nb]: seen[nb] = True; comp.append(nb)
        k += 1
    if len(comp) >= 40: cape[comp] = True
CV = VC[cape]
z_top, z_bot = CV[:, 2].max(), CV[:, 2].min()
CAPE_T = (0.0, 0.42, 0.76)          # posição de cada osso ao longo da capa (0 = ombros, 1 = barra)
def at_t(t):
    zz = z_top - t * (z_top - z_bot)
    band = CV[np.abs(CV[:, 2] - zz) < 0.06]
    return Vector((float(np.median(CV[:, 0])), float(np.median(band[:, 1])), float(zz)))
cape_pos = [at_t(t) for t in CAPE_T]
cape_pos[0].z -= 0.03              # pivô um pouco abaixo da costura dos ombros
NODES = [(-1, -0.12)] + [(15 + i, t) for i, t in enumerate(CAPE_T)]   # -1 = peito (topo preso)
def tent(t):
    out = {}
    for j, (b, tb) in enumerate(NODES):
        lo = NODES[j - 1][1] if j > 0 else None; hi = NODES[j + 1][1] if j + 1 < len(NODES) else None
        if t <= tb: w = 1.0 if lo is None else max(0.0, (t - lo) / (tb - lo))
        else: w = 1.0 if hi is None else max(0.0, (hi - t) / (hi - tb))
        if w > 0: out[1 if b < 0 else b] = out.get(1 if b < 0 else b, 0) + w
    return out
for i in np.nonzero(cape)[0]:
    t = float((z_top - VC[i, 2]) / (z_top - z_bot))
    k = min(1.0, max(0.0, t / 0.15)); k = k * k * (3 - 2 * k)      # topo: mistura com os pesos originais
    acc = {}
    for b, x in per_v[i]:
        if x > 0: acc[b] = acc.get(b, 0) + x * (1 - k)
    for b, x in tent(t).items(): acc[b] = acc.get(b, 0) + x * k
    lst = sorted(acc.items(), key=lambda q: -q[1])[:4]
    tot = sum(x for _, x in lst)
    per_v[i] = ([(b, x / tot) for b, x in lst] + [(0, 0.0)] * 4)[:4]
print('capa', int(cape.sum()), 'vértices; z', round(z_bot, 3), '..', round(z_top, 3), '; ossos', [tuple(round(c, 3) for c in p) for p in cape_pos])

while len(me.uv_layers) < 2: me.uv_layers.new(name='MatId')
me.uv_layers[1].name = 'MatId'
z = np.zeros(len(me.loops) * 2, np.float32); me.uv_layers[1].data.foreach_set('uv', z)   # sem textura de detalhe
for k in range(4):
    lay = me.uv_layers.new(name='KZ_W%d' % k)
    flat = np.array([per_v[i][k] for i in li], np.float32).ravel()
    lay.data.foreach_set('uv', flat)
for g in list(o.vertex_groups): o.vertex_groups.remove(g)
print('uv', [u.name for u in me.uv_layers])

# ---------------------------------------------------------------- objetos no formato do herói: Body + pivôs
for x in [x for x in bpy.data.objects if x is not o]: bpy.data.objects.remove(x)
o.name = 'Body'; me.name = 'GuardiaoCavaleiro'
mat = bpy.data.materials.new('Kezor'); me.materials.clear(); me.materials.append(mat)
# como os outros modelos do jogo: malha com Y para cima no espaço do Body e o Body girado +90° em X, para o Unity
# receber o Body sem rotação (o SkinRig lê as alturas no Y local do Body). Os pivôs ficam sem rotação local.
import math
from mathutils import Matrix as _M
def empty(name, pos, parent):
    e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e)
    e.parent = parent; e.matrix_parent_inverse = _M.Identity(4)
    e.location = Vector((pos.x, pos.z, -pos.y)); return e

# pivô da cabeça como o do Guardião antigo (0,318 m abaixo do topo, um pouco à frente do centro): os traços de raça encaixam
hv = [v.co for v in me.vertices if v.co.z > J['Head'].z]
top = max(v.co.z for v in me.vertices)
head_pivot = Vector((J['Neck'].x, sum(v.y for v in hv) / len(hv) - 0.025, top - 0.318))
pivots = {
    'Head': head_pivot, 'ArmL': J['LeftArm'], 'ArmR': J['RightArm'], 'LegL': J['LeftUpLeg'], 'LegR': J['RightUpLeg'],
}
me.transform(_M.Rotation(-math.pi / 2, 4, 'X'))
o.rotation_mode = 'XYZ'; o.rotation_euler = (math.pi / 2, 0, 0)
E = {k: empty(k, v, o) for k, v in pivots.items()}
# juntas internas: o SkinRig usa estas em vez das alturas padrão (o cavaleiro tem outras proporções)
empty('Chest', J['Spine1'], o)
empty('ForeArmL', J['LeftForeArm'] - J['LeftArm'], E['ArmL']); empty('HandL', J['LeftHand'] - J['LeftArm'], E['ArmL'])
empty('ForeArmR', J['RightForeArm'] - J['RightArm'], E['ArmR']); empty('HandR', J['RightHand'] - J['RightArm'], E['ArmR'])
empty('ShinL', J['LeftLeg'] - J['LeftUpLeg'], E['LegL']); empty('FootL', J['LeftFoot'] - J['LeftUpLeg'], E['LegL'])
empty('ShinR', J['RightLeg'] - J['RightUpLeg'], E['LegR']); empty('FootR', J['RightFoot'] - J['RightUpLeg'], E['LegR'])
for i, cp in enumerate(cape_pos): empty('Cape%d' % i, cp, o)   # o SkinRig monta a corrente Cape0 > Cape1 > Cape2
bpy.context.view_layer.update()
for x in bpy.data.objects: x.select_set(True)
bpy.context.view_layer.objects.active = o
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={'MESH', 'EMPTY'},
                         global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         bake_space_transform=False, axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False,
                         bake_anim=False, path_mode='COPY', embed_textures=False, use_custom_props=False, colors_type='SRGB')
print('FBX', OUT)
