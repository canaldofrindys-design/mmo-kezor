# Kezor — passe de proporção dos heróis DENTRO do esqueleto atual (kezor_anim.BONES; guia de arte, seções 3 e 5).
# NO JOGO a proporção já é aplicada ao montar o herói (Kezor.Core.Visual.HeroProportion + Client/HeroShape.cs), em todos os
# sets exportados. Este script é a MESMA conta para PRÉVIA no Blender: não salve o .blend nem reexporte com ela aplicada, senão
# o jogo aplica duas vezes e as listas de pele escondida (Resources/Equip/Hide) deixam de casar. Use desfazer_todos() depois.
# Mexe só na malha (os ossos e as animações não mudam):
#  1. cabeça e elmo menores em volta do pescoço (o herói lê mais perto de 7 cabeças);
#  2. braços e pernas afinando do ombro ao pulso e do quadril ao tornozelo (sai o "cano" reto);
#  3. ombreiras da armadura mais largas e mais altas (a silhueta larga no topo, seção 3).
# Os sets são itens e qualquer corpo pode vestir qualquer peça, então TODOS os corpos e TODAS as peças recebem os mesmos
# números: assim a luva continua cobrindo o braço e o elmo continua sentando na cabeça. A diferença entre as classes fica
# no desenho de cada set, não aqui.
# Uso no Blender: exec(open(r'...\Art\scripts\kezor_proporcao.py', encoding='utf-8').read()); aplicar_todos()
# É idempotente por objeto: grava 'kezor_proporcao' no objeto e não aplica duas vezes. desfazer_todos() volta a malha
# original enquanto o Blender estiver aberto (cópia em bpy.app.driver_namespace).
import bpy
from mathutils import Vector

# eixos dos membros (x do osso, z de cima, z de baixo) iguais aos de kezor_anim.BONES
BRACO = (0.31, 1.40, 0.70)
PERNA = (0.12, 0.92, 0.03)
PESCOCO_Z = 1.47

CABECA = 0.87          # escala da cabeça e do elmo em volta do pescoço
BRACO_FIM = 0.85       # largura do braço no pulso (1 = cano reto)
PERNA_FIM = 0.86       # largura da perna no tornozelo
OMBREIRA = (0.03, 0.015)   # ombreira para fora e para cima, em metros

CORPOS = ('GuardiaoRunico', 'ArcanistaDoVeu', 'PatrulheiroSelvagem', 'LaminaArcana', 'ComandanteEstandarte',
          'InvocadoraEcos', 'PunhoBrasa')
SETS = ('Runica', 'Veu', 'Trama', 'Bastiao', 'Ecos', 'Igneo', 'Couro', 'Escamas')

_BACKUP = bpy.app.driver_namespace.setdefault('kezor_proporcao_backup', {})


def _mat(o):
    """Matriz da peça relativa à raiz dela (o empty do corpo ou do set), para funcionar mesmo com a raiz fora da origem."""
    r = o
    while r.parent is not None:
        r = r.parent
    m = r.matrix_world.inverted() @ o.matrix_world
    return m, m.inverted()


def _cabeca(o, k):
    """Escala os vértices em volta do pescoço (0, 0, 1.47) no espaço da raiz."""
    mw, inv = _mat(o)
    piv = Vector((0, 0, PESCOCO_Z))
    for v in o.data.vertices:
        w = mw @ v.co
        v.co = inv @ (piv + (w - piv) * k)


def _membro(o, eixo, fim):
    """Afina em volta do eixo do membro: 1 no alto, 'fim' embaixo, só em x e y (o comprimento não muda)."""
    x0, ztop, zbot = eixo
    mw, inv = _mat(o)
    for v in o.data.vertices:
        w = mw @ v.co
        ax = x0 if w.x >= 0 else -x0
        t = min(1.0, max(0.0, (ztop - w.z) / (ztop - zbot)))
        k = 1.0 + (fim - 1.0) * t
        w.x = ax + (w.x - ax) * k
        w.y = w.y * k
        v.co = inv @ w


def _ombreira(o, fora, cima):
    """Leva para fora e para cima o que fica acima do peito e além do pescoço (as ombreiras), com transição suave."""
    mw, inv = _mat(o)
    for v in o.data.vertices:
        w = mw @ v.co
        ax = abs(w.x)
        if ax < 0.2 or w.z < 1.22:
            continue
        p = min(1.0, (ax - 0.2) / 0.1) * min(1.0, (w.z - 1.22) / 0.1)
        w.x += (fora if w.x > 0 else -fora) * p
        w.z += cima * p
        v.co = inv @ w


def _malhas(nome):
    o = bpy.data.objects.get(nome)
    if o is None:
        return []
    return [x for x in [o] + list(o.children_recursive) if x.type == 'MESH']


def _passo(o, f, feitos):
    if o.get('kezor_proporcao', False):
        return
    _BACKUP.setdefault(o.name, [v.co.copy() for v in o.data.vertices])
    f(o)
    o['kezor_proporcao'] = True
    o.data.update()
    feitos.append(o.name)


def _pecas(prefixo, feitos):
    """prefixo: 'GuardiaoRunicoBase.' (corpo) ou 'Runica_' (set)."""
    corpo = prefixo.endswith('.')
    for o in _malhas(prefixo + ('Head' if corpo else 'Elmo')):
        _passo(o, lambda o: _cabeca(o, CABECA), feitos)
    for lado in ('L', 'R'):
        for o in _malhas(prefixo + ('Arm' if corpo else 'Luva') + lado):
            _passo(o, lambda o: _membro(o, BRACO, BRACO_FIM), feitos)
        nomes = ['Leg'] if corpo else ['Calca', 'Bota']
        for n in nomes:
            for o in _malhas(prefixo + n + lado):
                _passo(o, lambda o: _membro(o, PERNA, PERNA_FIM), feitos)
    if not corpo:
        for o in _malhas(prefixo + 'Armadura'):
            _passo(o, lambda o: _ombreira(o, *OMBREIRA), feitos)


def aplicar_todos():
    """Aplica o passe nos 7 corpos e nos 8 sets. Devolve os nomes das malhas alteradas."""
    feitos = []
    for c in CORPOS:
        _pecas(c + 'Base.', feitos)
    for s in SETS:
        _pecas(s + '_', feitos)
    return feitos


def desfazer_todos():
    """Volta a malha original das peças alteradas nesta sessão do Blender."""
    for nome, cos in list(_BACKUP.items()):
        o = bpy.data.objects.get(nome)
        if o is None or len(o.data.vertices) != len(cos):
            continue
        for v, c in zip(o.data.vertices, cos):
            v.co = c
        o.data.update()
        if 'kezor_proporcao' in o:
            del o['kezor_proporcao']
        del _BACKUP[nome]
