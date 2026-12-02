# -*- coding: utf-8 -*-
"""Exporta os sets do Guardião refeitos no Blender (Cavaleiro, Rúnica, Templário e Soberano) no formato do jogo.

Usa as funções de kezor_sketchfab_set.py (export_parts, write_hide, encode_uv), mas com outra entrada: aqui a
armadura já vem vestida no corpo do jogo e com pesos próprios (grupos de vértices com os ossos do PA_Esqueleto),
feitos à mão por set. Então:
  - os pesos NÃO são transferidos de novo do corpo: vão direto para a UV (KZ_W0..3), com qualquer osso;
  - cada ilha da malha vira uma peça pelo osso que mais pesa nela (cabeça = Elmo, tronco = Armadura, braço = Luva,
    perna = Calça/Bota); saia que pega as duas pernas fica na Armadura; ilha que vai da coxa à canela é cortada
    no joelho (faces acima de KNEE = Calça);
  - set de um material só grava uma textura do set (<Set>_Base/_Normal/_Mask), que o Gear usa para todas as peças.

Rodar no Blender com o .blend dos sets aberto (cenas Fonte, Runica, Templario e Soberano) e o modelo do jogo
importado como GR_Body/GR_Head/GR_ArmL/GR_ArmR/GR_LegL/GR_LegR (pivôs e pele escondida):
    exec(open(r'C:\\MuProtoUnity\\Art\\scripts\\kezor_guardiao_export.py', encoding='utf-8').read())
    exportar_tudo()
"""
import bpy, bmesh, os
import numpy as np

_P = os.path.join(os.path.dirname(os.path.abspath(__file__)) if '__file__' in globals() else r'C:\MuProtoUnity\Art\scripts',
                  'kezor_sketchfab_set.py')
NS = {'__name__': 'kz_set'}
exec(compile(open(_P, encoding='utf-8').read(), _P, 'exec'), NS)
BO = NS['BONE_ORDER']
PIECES = ['Elmo', 'Armadura', 'LuvaL', 'LuvaR', 'CalcaL', 'CalcaR', 'BotaL', 'BotaR']
KNEE = 0.47                                  # corte coxa/canela (m), entre o joelho do corpo (0,53) e a canela
MODEL = 'GuardiaoRunicoBase'
TEX = os.path.join(NS['ROOT'], 'Textures', 'Equip')


def _pesos_proprios(src, dst, allowed, mix=None, rigid=True):
    """Troca o transfer_weights do pipeline: mantém os pesos feitos no Blender; o osso principal da peça vem primeiro."""
    NS['encode_uv'](dst, tuple(allowed) + tuple(b for b in BO if b not in allowed), None)


NS['transfer_weights'] = _pesos_proprios
NS['HIDE_ZMIN'].clear()
NS['HIDE_ZMIN']['Armadura'] = 0.80           # saia e faldas não escondem as pernas (abrem buraco ao andar)


def copia_mundo(src, name):
    o = NS['world_copy'](src, name)
    for m in list(o.modifiers):
        o.modifiers.remove(m)
    return o


def _peca_perna(mn, mx, side):
    if mn[2] < KNEE - 0.08 and mx[2] > KNEE + 0.08 and mx[2] - mn[2] > 0.35:
        return 'KNEE' + side
    return ('Calca' if (mn[2] + mx[2]) / 2 >= 0.42 else 'Bota') + side


def regra_pesos(idx, co, W, src_name):
    """Peça da ilha pelo grupo de ossos que mais pesa nela."""
    p = co[idx]; mn = p.min(0); mx = p.max(0)
    side = 'L' if p[:, 0].mean() > 0 else 'R'
    s = lambda names: sum(W[n][idx].sum() for n in names if n in W)
    arm_l = s(['ArmL', 'ForeArmL', 'HandL']); arm_r = s(['ArmR', 'ForeArmR', 'HandR'])
    grupos = [('h', s(['Head'])), ('t', s(['Body', 'Chest'])), ('a', arm_l + arm_r),
              ('l', s(['LegL', 'ShinL', 'FootL', 'LegR', 'ShinR', 'FootR']))]
    best = max(grupos, key=lambda t: t[1])[0]
    if best == 'h':
        return 'Elmo'
    if best == 'a':
        return 'Luva' + ('L' if arm_l >= arm_r else 'R')
    if best == 'l':
        return 'Armadura' if (mn[0] < -0.05 and mx[0] > 0.05) else _peca_perna(mn, mx, side)
    return 'Armadura'


def regra_objeto(kind):
    """Rúnica: a peça vem do objeto de origem (cada um tem o seu material no atlas)."""
    def r(idx, co, W, src_name):
        p = co[idx]; mn = p.min(0); mx = p.max(0)
        side = 'L' if p[:, 0].mean() > 0 else 'R'
        if kind in ('Elmo', 'Armadura'):
            return kind
        if kind == 'Luva':
            return 'Luva' + side
        return _peca_perna(mn, mx, side)
    return r


def dividir(o, regra, prefix):
    """Divide a cópia o nas peças do jogo (por ilha; ilhas da coxa à canela cortadas no joelho por face)."""
    me = o.data; n = len(me.vertices)
    co = np.zeros(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    gi = {g.index: g.name for g in o.vertex_groups}
    W = {}
    for v in me.vertices:
        for g in v.groups:
            W.setdefault(gi[g.group], np.zeros(n))[v.index] = g.weight
    vp = [None] * n
    for c in NS['_components'](o):
        r = regra(np.array(c), co, W, o.name)
        for i in c:
            vp[i] = r
    fp = []
    for f in me.polygons:
        r = vp[f.vertices[0]]
        if r.startswith('KNEE'):
            z = np.mean([co[i][2] for i in f.vertices])
            r = ('Calca' if z >= KNEE else 'Bota') + r[-1]
        fp.append(r)
    out = {}
    for pc in PIECES:
        sel = {i for i, r in enumerate(fp) if r == pc}
        if not sel:
            continue
        c = NS['_dup'](o, '%s_%s' % (prefix, pc))
        bm = bmesh.new(); bm.from_mesh(c.data); bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in sel], context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        bm.to_mesh(c.data); bm.free()
        out[pc] = c
    return out


# ---------------------------------------------------------------- texturas de um material só
def _s2l(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def _l2s(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055)


def _hsv(rgb, sat, val):
    """Mesmo efeito do nó Matiz/Saturação do Blender (matiz 0,5 = sem mudança) sobre cor linear."""
    mx = rgb.max(-1); mn = rgb.min(-1); d = mx - mn
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    s2 = np.clip(s * sat, 0, 1); v2 = mx * val
    t = np.where(d[..., None] > 1e-6, (rgb - mn[..., None]) / np.maximum(d[..., None], 1e-6), 0)
    return v2[..., None] * (1 - s2[..., None]) + t * (v2 * s2)[..., None]


def mapas_do_set(mat, out, size=2048, sat=None, val=None, rough=None, mascara=(0.75, 0.5)):
    """<out>_Base/_Normal/_Mask. sat/val = ajuste de cor do material; rough = (min, max) do Map Range da rugosidade;
    sem mapa de metal/rugosidade, a máscara usa (metal, lisura) constantes."""
    px, tex, rs = NS['_px'], NS['_tex'], NS['_resize']
    b = rs(px(tex(mat, 'baseColor')), size, size).copy()
    if sat is not None:
        b[..., :3] = _l2s(_hsv(_s2l(b[..., :3]), sat, val))
    b[..., 3] = 1
    ni = tex(mat, 'normal')
    if ni is not None:
        nrm = rs(px(ni), size, size).copy()
    else:
        nrm = np.zeros((size, size, 4), np.float32); nrm[...] = (0.5, 0.5, 1.0, 1.0)
    nrm[..., 3] = 1
    mk = np.zeros((size, size, 4), np.float32); mk[..., 3] = 1
    mi = tex(mat, 'metallicRoughness')
    if mi is not None:
        mr = rs(px(mi), size, size)
        r = mr[..., 1]
        if rough:
            r = rough[0] + r * (rough[1] - rough[0])
        mk[..., 0] = mr[..., 2]; mk[..., 1] = mr[..., 0]; mk[..., 2] = 1 - r
    else:
        mk[..., 0] = mascara[0]; mk[..., 1] = 1; mk[..., 2] = mascara[1]
    NS['_save'](b, os.path.join(TEX, out + '_Base.png'), True)
    NS['_save'](nrm, os.path.join(TEX, out + '_Normal.png'), False)
    NS['_save'](mk, os.path.join(TEX, out + '_Mask.png'), False)


def pivos():
    g = lambda n: tuple(bpy.data.objects['GR_' + n].matrix_world.translation)
    return {'Armadura': (0.0, 0.0, 0.0), 'Elmo': g('Head'), 'LuvaL': g('ArmL'), 'LuvaR': g('ArmR'),
            'CalcaL': g('LegL'), 'CalcaR': g('LegR'), 'BotaL': g('LegL'), 'BotaR': g('LegR')}


def corpo():
    return [bpy.data.objects['GR_Body'], bpy.data.objects['GR_Head']]


def _limpar(prefix):
    for x in [x for x in bpy.data.objects if x.name.startswith(prefix)]:
        bpy.data.objects.remove(x, do_unlink=True)


def exportar_um_material(set_name, fontes, mat_name, **mapas):
    """Set com um material: junta as fontes (já com pesos), divide em peças, grava textura do set, FBX e pele escondida."""
    _limpar('KZX_')
    cs = [copia_mundo(o, 'KZX_c%d' % i) for i, o in enumerate(fontes)]
    src = NS['_join'](cs, 'KZX_src') if len(cs) > 1 else cs[0]
    pecas = dividir(src, regra_pesos, 'KZX_' + set_name)
    bpy.data.objects.remove(src, do_unlink=True)
    mat = bpy.data.materials[mat_name]
    parts = {pc: ([o], [mat], set_name) for pc, o in pecas.items()}
    mapas_do_set(mat, set_name, **mapas)
    rep = NS['export_parts'](set_name, parts, None, pivos(), textures=False)
    hide = NS['write_hide'](set_name, MODEL, parts, corpo())
    _limpar('KZX_')
    return rep, hide


def exportar_runica():
    """Rúnica: seis materiais, atlas por grupo (Elmo, Armadura, Luva, Pernas) como no set original."""
    _limpar('KZX_')
    kinds = {'RW_Helmet': 'Elmo', 'RW_Breastplate': 'Armadura', 'RW_Shoulders': 'Armadura',
             'RW_Arms': 'Luva', 'RW_Gloves': 'Luva', 'RW_Legs': 'Legs'}
    ordem = {'Elmo': ['RW_Helmet'], 'Armadura': ['RW_Breastplate', 'RW_Shoulders'],
             'Luva': ['RW_Arms', 'RW_Gloves'], 'Pernas': ['RW_Legs']}
    got = {}
    for src, kind in kinds.items():
        w = copia_mundo(bpy.data.objects[src], 'KZX_src')
        for pc, o in dividir(w, regra_objeto(kind), 'KZX_RU_' + src[3:]).items():
            got.setdefault(pc, {})[src] = o
        bpy.data.objects.remove(w, do_unlink=True)
    mats = {s: bpy.data.objects[s].material_slots[0].material for s in kinds}
    parts = {}
    for pc in PIECES:
        tn = pc if pc in ('Elmo', 'Armadura') else 'Luva' if pc.startswith('Luva') else 'Pernas'
        objs = [got.get(pc, {})[s] for s in ordem[tn] if s in got.get(pc, {})]
        parts[pc] = (objs, [mats[s] for s in ordem[tn] if s in got.get(pc, {})], tn)
    rep = NS['export_parts']('Runica', parts, None, pivos(), textures=True)
    hide = NS['write_hide']('Runica', MODEL, parts, corpo())
    _limpar('KZX_')
    return rep, hide


def exportar_tudo():
    """Os quatro sets do Guardião, com os nomes dos objetos do .blend dos sets (2026-12-02)."""
    cav = [o for o in bpy.data.objects if o.name.startswith('WV_') and o.type == 'MESH']
    return {
        'Cavaleiro': exportar_um_material('Cavaleiro', cav, 'CV_Metal', sat=0.6, val=1.25, rough=(0.3, 0.85)),
        'Runica': exportar_runica(),
        'Templario': exportar_um_material('Templario', [bpy.data.objects['TW_All']], 'Material_0', mascara=(0.75, 0.5)),
        'Soberano': exportar_um_material('Soberano', [bpy.data.objects['SD_All']], 'Armor'),
    }
