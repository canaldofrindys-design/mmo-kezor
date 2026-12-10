# -*- coding: utf-8 -*-
"""Converte um personagem do Tripo (esqueleto Mixamo) no formato do Kezor: o herói base (Guardião Rúnico) ou, com
--monstro, um monstro humanoide.

Herói: Art/fontes/cavaleiro/knight_armor.glb (cavaleiro de armadura em T-pose) → Assets/Resources/Models/Classes/GuardiaoRunicoBase.fbx.
Roda fora da Unity, com o Blender como módulo Python (pip install bpy):
    python kezor_cavaleiro.py Art/fontes/cavaleiro/knight_armor.glb Assets/Resources/Models/Classes/GuardiaoRunicoBase.fbx
    python kezor_cavaleiro.py --monstro Art/fontes/sacerdote/xama_cranio.glb Assets/Resources/Models/Monsters/SacerdoteOssario.fbx

  1. pose neutra: coxas, canelas, braços e antebraços apontados para baixo e a pose aplicada na malha;
  2. escala: coxa na altura 0,92 (a do esqueleto do jogo), pés no chão, quadril no centro;
  3. capa: corta o que voa para fora da caixa do corpo (a capa esculpida ao vento ficava congelada ao andar);
  4. cor de vértice: média 3×3 da textura base, alfa 1 (reserva; o jogo usa as texturas do passo 4b);
  4b. texturas 2048 (cor, relevo, máscara metal/lisura) em Resources/Models/Textures para o _UseMaps do shader;
  5. pesos: ossos Mixamo somados nos 15 ossos do jogo (KezorAnim.BoneNames) e gravados nas UV KZ_W0..3;
  5b. capa: o tecido azul atrás do tronco vai para a corrente Cape0..2 (ossos 15..17), balançada no jogo pelo CapeSway;
  6. Body com os pivôs Head, ArmL, ArmR, LegL, LegR e as juntas Chest, ForeArm*, Hand*, Shin*, Foot* e Cape0..2 (o SkinRig usa).
"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector, Quaternion, Matrix
SRC, OUT = sys.argv[-2], sys.argv[-1]
# --monstro: mesmo caminho para um monstro humanoide (ex.: xamã → Monsters/SacerdoteOssario.fbx): sem corte e ossos
# de capa e sem girar a cabeça (só o herói tem essas correções do modelo do cavaleiro)
HERO = '--monstro' not in sys.argv
# --corta-capa: corta o que voa para fora da caixa do corpo (capa esculpida ao vento); --capa-azul: dá 3 ossos de balanço
# ao tecido azul atrás do tronco (CapeSway). Eram do primeiro cavaleiro; o herói atual (knight_armor) não usa nenhum dos dois.
CUT_CAPE = '--corta-capa' in sys.argv
CAPE = HERO and '--capa-azul' in sys.argv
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
DOWN = Vector((0, 0, -1)); UP = Vector((0, 0, 1)); LEFT = Vector((1, 0, 0))   # frente = -Y, esquerda = +X
def jw(n):
    bpy.context.view_layer.update(); return arm.matrix_world @ pb(n).head
def turn(name, q, pivot):
    # gira o osso (e os filhos) em torno de um ponto do mundo
    bpy.context.view_layer.update()
    mw = arm.matrix_world
    M = mw.inverted() @ (Matrix.Translation(pivot) @ q.to_matrix().to_4x4() @ Matrix.Translation(-pivot)) @ mw
    pb(name).matrix = M @ pb(name).matrix
# o modelo veio numa pose torta (quadril girado, ombro esquerdo mais alto e para trás): endireita o tronco primeiro
turn('Hips', (jw('LeftUpLeg') - jw('RightUpLeg')).normalized().rotation_difference(LEFT), jw('Hips'))
aim('Spine', 'Spine1', UP); aim('Spine1', 'Spine2', UP); aim('Spine2', 'Neck', UP)
d = jw('LeftArm') - jw('RightArm')
turn('Spine2', d.normalized().rotation_difference(LEFT), jw('Spine2'))
aim('Neck', 'Head', UP)
for side, sx in (('Left', 1), ('Right', -1)):
    # pernas retas e verticais (as juntas do joelho e do tornozelo do jogo ficam na mesma vertical do quadril)
    aim(side + 'UpLeg', side + 'Leg', DOWN)
    aim(side + 'Leg', side + 'Foot', DOWN)
    aim(side + 'Foot', side + 'ToeBase', Vector((sx * 0.08, -1, -0.45)))    # pés para a frente (um vinha virado para fora)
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

if HERO:
    # cabeça: o modelo olha para o lado (rosto virado ~90° para a direita). O rosto é a pele (cor quente e clara) da
    # cabeça: a direção do centro da cabeça até o centro da pele é para onde ele olha. Gira a cabeça (pesos da cabeça e
    # metade do pescoço) em torno do pescoço até o rosto apontar para a frente (-Y)
    gH = mesh.vertex_groups.get(P + 'Head'); gN = mesh.vertex_groups.get(P + 'Neck')
    def gw(v, g):
        return next((x.weight for x in v.groups if g is not None and x.group == g.index), 0.0)
    hw = np.array([min(1.0, gw(v, gH) + 0.5 * gw(v, gN)) for v in mesh.data.vertices])
    HV = np.array([v.co[:] for v in mesh.data.vertices])
    _im = next(i for i in bpy.data.images if 'basecolor' in i.name.lower())
    _w, _h = _im.size
    _px = np.zeros(_w * _h * _im.channels, np.float32); _im.pixels.foreach_get(_px); _px = _px.reshape(_h, _w, _im.channels)[:, :, :3]
    _uv = np.zeros(len(mesh.data.loops) * 2, np.float32); mesh.data.uv_layers[0].data.foreach_get('uv', _uv); _uv = _uv.reshape(-1, 2)
    _li = np.zeros(len(mesh.data.loops), np.int32); mesh.data.loops.foreach_get('vertex_index', _li)
    _c = _px[np.clip(((_uv[:, 1] % 1) * (_h - 1)).astype(int), 0, _h - 1), np.clip(((_uv[:, 0] % 1) * (_w - 1)).astype(int), 0, _w - 1)]
    VCOL = np.zeros((len(HV), 3)); _n = np.zeros(len(HV)); np.add.at(VCOL, _li, _c); np.add.at(_n, _li, 1); VCOL /= np.maximum(_n, 1)[:, None]
    head = hw > 0.8
    lum = VCOL @ np.array([0.3, 0.59, 0.11])
    skin = head & (VCOL[:, 0] > VCOL[:, 2] * 1.2) & (lum > np.percentile(lum[head], 60))
    fd = HV[skin, :2].mean(0) - HV[head, :2].mean(0)
    yaw = math.atan2(-1.0, 0.0) - math.atan2(fd[1], fd[0])
    yaw = (yaw + math.pi) % (2 * math.pi) - math.pi
    print('cabeça: rosto a %.1f°, gira %.1f° (pele %d vértices)' % (math.degrees(math.atan2(fd[1], fd[0])), math.degrees(yaw), int(skin.sum())))
    if abs(yaw) < math.radians(25) or skin.sum() < 50: yaw = 0.0     # já olha para a frente: não mexe
    neck = J['Neck']
    R = Matrix.Rotation(yaw, 3, 'Z')
    for v, w in zip(mesh.data.vertices, hw):
        if w <= 0 or yaw == 0.0: continue
        q = Vector((v.co.x - neck.x, v.co.y - neck.y, v.co.z))
        r = R @ q
        v.co = v.co.lerp(Vector((r.x + neck.x, r.y + neck.y, r.z)), float(w))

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

if CUT_CAPE:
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

# ---------------------------------------------------------------- 4b. texturas 2048 para o caminho _UseMaps do Kezor/LowPoly
# Só a cor de vértice achatava o modelo (detalhe da textura virava ruído escuro, sem leitura de forma). O jogo usa as
# texturas do modelo: Resources/Models/Textures/<nome>_Base (cor), _Normal (relevo) e _Mask (R metal, G oclusão, B lisura).
TEX = 2048
TEX_DIR = os.path.normpath(os.path.join(os.path.dirname(OUT), '..', 'Textures'))
os.makedirs(TEX_DIR, exist_ok=True)
STEM = os.path.splitext(os.path.basename(OUT))[0]
def tex_of(key):
    return next((i for i in bpy.data.images if key in i.name.lower()), None)
def read_scaled(im):
    im.scale(TEX, TEX)
    a = np.zeros(TEX * TEX * im.channels, np.float32); im.pixels.foreach_get(a)
    return a.reshape(TEX, TEX, im.channels)
def save_png(arr, name, jpg=False):
    out = bpy.data.images.new(name, TEX, TEX, alpha=False)
    out.colorspace_settings.name = 'Non-Color'          # grava os valores como estão (a cor já vem em sRGB)
    rgba = np.concatenate([arr[:, :, :3], np.ones((TEX, TEX, 1), np.float32)], 2)
    out.pixels.foreach_set(np.clip(rgba, 0, 1).ravel())
    out.filepath_raw = os.path.join(TEX_DIR, name + ('.jpg' if jpg else '.png')); out.file_format = 'JPEG' if jpg else 'PNG'
    if jpg: bpy.context.scene.render.image_settings.quality = 92
    out.save()
    print('textura', out.filepath_raw)
base = read_scaled(img)[:, :, :3]
save_png(np.clip(np.power(base, 0.85) * 1.1, 0, 1), STEM + '_Base', jpg=True)   # mais claro: armadura preta sumia no chão escuro
nim = tex_of('normal')
if nim is not None: save_png(read_scaled(nim), STEM + '_Normal', jpg=True)
rim = tex_of('_rm') or tex_of('rough')
if rim is not None:
    rm = read_scaled(rim)   # glTF: G = aspereza, B = metal
    save_png(np.stack([rm[:, :, 2], np.ones((TEX, TEX), np.float32), 1.0 - rm[:, :, 1]], 2), STEM + '_Mask')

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
def seg_dist(p, a, b):
    ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9))); return (p - (a + ab * t)).length
def smooth(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
gname = {g.index: kz(g.name) for g in o.vertex_groups}
per_v = []
for v in me.vertices:
    acc = {}
    for g in v.groups:
        if g.weight > 1e-4: acc[gname[g.group]] = acc.get(gname[g.group], 0) + g.weight
    if not acc: acc = {'Body': 1.0}
    # pernas: o esqueleto do Tripo tem a perna esquerda 10% mais curta que a direita, e o joelho e o tornozelo
    # ficavam em alturas diferentes (o herói mancava). O lado vem dos pesos do Mixamo; coxa/canela/pé vêm da altura,
    # com a mesma fórmula e as mesmas juntas do esqueleto padrão do jogo (SkinRig.Weights: joelho 0,53, tornozelo 0,10)
    for sd in 'LR':
        leg = sum(acc.pop(b, 0.0) for b in ('Leg' + sd, 'Shin' + sd, 'Foot' + sd))
        if leg <= 0: continue
        k = smooth(0.59, 0.47, v.co.z); a = smooth(0.15, 0.08, v.co.z)
        for b, x in (('Leg' + sd, 1 - k), ('Shin' + sd, k * (1 - a)), ('Foot' + sd, k * a)):
            if x > 0: acc[b] = acc.get(b, 0) + leg * x
    # o auto-rig do Tripo pôs pedaços da capa e da barra nos braços e nas pernas: ao andar eles saíam junto com o
    # braço (tiras esticadas). Peso de braço longe do braço vai para o peito; de perna longe da perna, para o quadril
    co = v.co
    for sd, side in (('L', 'Left'), ('R', 'Right')):
        tip = J[side + 'Hand'] + (J[side + 'Hand'] - J[side + 'ForeArm']).normalized() * 0.2   # mão e dedos
        far = seg_dist(co, J[side + 'Arm'], tip) > 0.12 and (co.y > 0.10 or co.z > J[side + 'Hand'].z + 0.1)
        if co.z < J[side + 'Arm'].z - 0.08 and far:     # (a palma junto da coxa continua na mão)
            for b in ('Arm' + sd, 'ForeArm' + sd, 'Hand' + sd):
                # (monstro: o que pende na cintura vai para o quadril; no peito balançava no golpe)
                to = 'Body' if (not HERO and co.z < J['Spine1'].z) else 'Chest'
                if b in acc: acc[to] = acc.get(to, 0) + acc.pop(b)
        hx = J[side + 'UpLeg'].x
        # só atrás das pernas (os pés vão para a frente); passagem suave, sem costura entre o que vai e o que fica
        f = smooth(0.10, 0.16, co.y) * smooth(0.12, 0.19, math.hypot(co.x - hx, co.y))
        if f > 0:
            for b in ('Leg' + sd, 'Shin' + sd, 'Foot' + sd):
                if b in acc:
                    x = acc[b] * f; acc[b] -= x; acc['Body'] = acc.get('Body', 0) + x
    # mão encostada na coxa: vértice com peso de braço e de perna ao mesmo tempo fica só com o lado mais forte
    # (o SkinRig corta as faces entre braço e perna; meio a meio a malha esticava ao andar)
    armw = sum(x for b, x in acc.items() if b[:-1] in ('Arm', 'ForeArm', 'Hand'))
    legw = sum(x for b, x in acc.items() if b[:-1] in ('Leg', 'Shin', 'Foot'))
    if armw > 0 and legw > 0:
        drop = ('Leg', 'Shin', 'Foot') if armw >= legw else ('Arm', 'ForeArm', 'Hand')
        acc = {b: x for b, x in acc.items() if b[:-1] not in drop}
    lst = sorted(acc.items(), key=lambda t: -t[1])[:4]
    tot = sum(x for _, x in lst)
    lst = [(BONE_ORDER.index(b), x / tot) for b, x in lst] + [(0, 0.0)] * 4
    per_v.append(lst[:4])
li = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li)
# pano entre as pernas (tabardo, saia): o auto-rig passa de uma coxa para a outra em poucos centímetros e o pano
# rasgava ao abrir o passo. Suaviza os pesos ali (média com os vizinhos), espalhando a transição pelo pano todo
NVs = len(me.vertices)
VCs = np.array([v.co[:] for v in me.vertices])
Wd = np.zeros((NVs, len(BONE_ORDER)))
for i, lst in enumerate(per_v):
    for b, x in lst: Wd[i, b] += x
keys = {}
welds = np.array([keys.setdefault(tuple(np.round(VCs[i] * 1000).astype(int)), i) for i in range(NVs)])
ea = np.array([e.vertices[0] for e in me.edges]); eb = np.array([e.vertices[1] for e in me.edges])
ea, eb = welds[ea], welds[eb]
region = (np.abs(VCs[:, 0]) < 0.16) & (VCs[:, 2] > 0.30) & (VCs[:, 2] < 0.98)
Wm = Wd.copy()
for i in range(NVs): Wm[welds[i]] = Wd[i] if welds[i] == i else Wm[welds[i]]
for it in range(25):
    acc_ = np.zeros_like(Wm); cnt_ = np.zeros(NVs)
    np.add.at(acc_, ea, Wm[eb]); np.add.at(acc_, eb, Wm[ea]); np.add.at(cnt_, ea, 1); np.add.at(cnt_, eb, 1)
    avg = acc_ / np.maximum(cnt_, 1)[:, None]
    m = region & (cnt_ > 0)
    Wm[m] = 0.5 * Wm[m] + 0.5 * avg[m]
Wm = Wm[welds]
nsm = 0
for i in np.nonzero(region)[0]:
    order = np.argsort(-Wm[i])[:4]
    tot = Wm[i, order].sum()
    if tot <= 1e-6: continue
    per_v[i] = [(int(b), float(Wm[i, b] / tot)) for b in order]; nsm += 1
print('pesos suavizados entre as pernas', nsm)
if not HERO:
    # monstro: penduricalhos soltos (crânios, bolsas, contas) são ilhas pequenas da malha com pesos misturados
    # (metade quadril, metade coxa) que esticavam ao andar e no golpe. Cada ilha pequena fica rígida no osso que
    # mais pesa nela.
    NVm = len(me.vertices)
    VCm = np.array([v.co[:] for v in me.vertices])
    keym = {}
    weldm = np.array([keym.setdefault(tuple(np.round(VCm[i] * 1000).astype(int)), i) for i in range(NVm)])
    par = list(range(NVm))
    def root(i):
        while par[i] != i: par[i] = par[par[i]]; i = par[i]
        return i
    for i in range(NVm): par[root(i)] = root(int(weldm[i]))
    for e in me.edges:
        a, b = root(e.vertices[0]), root(e.vertices[1])
        if a != b: par[a] = b
    groups = {}
    for i in range(NVm): groups.setdefault(root(i), []).append(i)
    nrig = 0
    for vs in groups.values():
        if len(vs) > 400: continue
        tot = {}
        for i in vs:
            for b, x in per_v[i]: tot[b] = tot.get(b, 0) + x
        best = max(tot, key=tot.get)
        for i in vs: per_v[i] = [(best, 1.0)] + [(0, 0.0)] * 3
        nrig += 1
    print('ilhas rígidas', nrig)
if CAPE:
    # ---------------------------------------------------------------- capa: 3 ossos de balanço (Cape0..2, índices 15..17)
    # A capa é o tecido azul atrás do tronco. Os vértices dela passam do peito para uma corrente de 3 ossos que o jogo
    # balança por mola (CapeSway.cs): o topo continua preso aos ombros, a barra é quem mais balança.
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
# joelho e tornozelo sem marcador: o SkinRig usa as alturas padrão, as mesmas dos pesos das pernas
if CAPE:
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
