# Kezor — encaixa cores de material na paleta (design/art/paleta.json; guia de arte, seções 4 e 8).
# Usado por kezor_lib.mat(): uma cor fosca que está PERTO de uma cor da paleta (ΔE até "delta_e_perto") vira exatamente a cor da
# paleta, para todos os modelos falarem a mesma língua. Cor longe de tudo fica como está (e aparece na auditoria), cor emissiva
# nunca muda e as cores reservadas aos itens, aos efeitos e à interface não servem de alvo. Não depende do bpy.
# Desligar: variável de ambiente KEZOR_PALETTE_SNAP=0.
import math, os

from kezor_palette import P, REGRAS

_GRUPOS_ALVO = ("mundo", "heroi", "monstro")


def _rgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def lab(h):
    def lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = (lin(c) for c in _rgb(h))
    x = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047
    y = 0.2126 * r + 0.7152 * g + 0.0722 * b
    z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883
    f = lambda t: t ** (1 / 3) if t > 0.008856 else 7.787 * t + 16 / 116
    fx, fy, fz = f(x), f(y), f(z)
    return 116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz)


def _alvos():
    for g in _GRUPOS_ALVO:
        for k, v in P[g].items():
            for i, h in enumerate([v] if isinstance(v, str) else v):
                yield f"{g}.{k}" + ("" if isinstance(v, str) else f"[{i}]"), h.lower(), lab(h)


_ALVOS = list(_alvos())


def nearest(hexs):
    """(nome, hex, ΔE) da cor da paleta mais perto, entre mundo, herói e monstro."""
    L = lab(hexs)
    return min(((n, h, math.dist(L, l)) for n, h, l in _ALVOS), key=lambda t: t[2])


def snap(hexs, emit=0.0):
    """Cor que o material deve usar: a da paleta se estiver perto, senão a original. Emissiva não muda."""
    if emit > 0 or os.environ.get("KEZOR_PALETTE_SNAP", "1") == "0" or not isinstance(hexs, str) or not hexs.startswith('#'):
        return hexs
    nome, h, d = nearest(hexs)
    return h if d <= REGRAS["delta_e_perto"] else hexs
