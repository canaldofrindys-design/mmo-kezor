#!/usr/bin/env python3
# Kezor: mede quantas cores escritas à mão nos scripts do Blender e no cliente seguem a paleta (design/art/paleta.json).
# Uso:  python3 Tools/auditar-cores.py [--md saída.md]
# Só observa e conta (não muda nada): para cada arquivo, quantas cores estão no padrão (distância de cor ΔE até a cor mais
# perto da paleta), quantas passam do limite de croma (cor viva) da categoria e quantas usam as cores reservadas aos itens fora deles.
import json, math, os, re, sys
from collections import defaultdict

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HEX = re.compile(r"#([0-9a-fA-F]{6})\b")


def rgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def lab(h):
    def lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = (lin(c) for c in rgb(h))
    x = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047
    y = 0.2126 * r + 0.7152 * g + 0.0722 * b
    z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883
    f = lambda t: t ** (1 / 3) if t > 0.008856 else 7.787 * t + 16 / 116
    fx, fy, fz = f(x), f(y), f(z)
    return 116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz)


def croma(h):
    """(maior canal − menor canal): o quanto a cor é viva, sem punir os tons escuros como a saturação do HSV."""
    r, g, b = rgb(h)
    return max(r, g, b) - min(r, g, b)


def tokens(d, prefixo=""):
    """Achata a paleta em (nome, hex). Ignora as chaves que começam com '_' e os ambientes (testados à parte)."""
    for k, v in d.items():
        if k.startswith('_') or k in ("regras", "versao", "ambiente_mapas"):
            continue
        nome = f"{prefixo}{k}"
        if isinstance(v, str) and v.startswith('#'):
            yield nome, v
        elif isinstance(v, list):
            for i, h in enumerate(v):
                yield f"{nome}[{i}]", h
        elif isinstance(v, dict):
            yield from tokens(v, nome + ".")


def categoria(caminho):
    n = os.path.basename(caminho).lower()
    if "/ui/" in caminho.replace("\\", "/").lower() or "hud" in n or "icons" in n or "tooltip" in n:
        return "interface"
    if any(p in n for p in ("monster", "monstr")):
        return "monstro"
    if any(p in n for p in ("hero", "armor", "sets", "equip", "wings", "gear", "class", "body", "fit", "humans", "mpfb", "lineup")):
        return "heroi"
    if any(p in n for p in ("vfx", "effect", "skill")):
        return "efeito"
    return "mundo"


def main():
    pal = json.load(open(os.path.join(RAIZ, "design/art/paleta.json"), encoding="utf-8"))
    regras = pal["regras"]
    toks = [(n, h.lower(), lab(h)) for n, h in tokens(pal)]
    reservados = {h.lower() for k, h in pal["reservado_itens"].items() if not k.startswith('_')}
    sat_max = {"mundo": regras["mundo_croma_max"], "heroi": regras["heroi_croma_max"], "monstro": regras["monstro_croma_max"]}
    fontes = []
    for pasta, ext in (("Art/scripts", ".py"), ("Assets/Scripts/Client", ".cs")):
        for base, _, arqs in os.walk(os.path.join(RAIZ, pasta)):
            fontes += [os.path.join(base, a) for a in arqs if a.endswith(ext) and a not in ("kezor_palette.py", "KezorPalette.cs")]
    linhas, total = [], defaultdict(int)
    por_arquivo = []
    for f in sorted(fontes):
        texto = open(f, encoding="utf-8", errors="replace").read()
        cores = [m.group(0).lower() for m in HEX.finditer(texto)]
        if not cores:
            continue
        cat = categoria(f)
        dentro = perto = fora = sat = res = 0
        piores = []
        for c in cores:
            L = lab(c)
            nome, h, d = min(((n, h, math.dist(L, l)) for n, h, l in toks), key=lambda t: t[2])
            s = croma(c)
            emissiva = nome.startswith(("luz_e_fogo", "reservado", "efeitos"))
            if d <= regras["delta_e_no_padrao"]: dentro += 1
            elif d <= regras["delta_e_perto"]: perto += 1
            else: fora += 1; piores.append((d, c, nome))
            if cat in sat_max and not emissiva and s > sat_max[cat]: sat += 1
            if c in reservados and cat in ("mundo", "monstro"): res += 1
        rel = os.path.relpath(f, RAIZ)
        por_arquivo.append((rel, cat, len(cores), dentro, perto, fora, sat, res, sorted(piores, reverse=True)[:3]))
        for k, v in (("cores", len(cores)), ("dentro", dentro), ("perto", perto), ("fora", fora), ("sat", sat), ("res", res)):
            total[k] += v
    distintas = len({m.lower() for f in fontes for m in HEX.findall(open(f, encoding='utf-8', errors='replace').read())})
    out = ["# Auditoria de cores (gerada por `Tools/auditar-cores.py`)", "",
           f"Paleta: {len(toks)} cores em `design/art/paleta.json`. Cores escritas à mão no código: **{total['cores']}** usos, "
           f"**{distintas}** valores diferentes.", "",
           f"- No padrão (ΔE ≤ {regras['delta_e_no_padrao']}): {total['dentro']} ({100 * total['dentro'] / max(1, total['cores']):.0f}%)",
           f"- Perto (ΔE ≤ {regras['delta_e_perto']}): {total['perto']}",
           f"- Fora: {total['fora']}",
           f"- Croma (cor viva) acima do limite da categoria: {total['sat']}",
           f"- Cor reservada a item usada em cenário ou monstro: {total['res']}", "",
           "| Arquivo | Categoria | Usos | No padrão | Perto | Fora | Viva demais | Reservada fora do item | Mais longe da paleta |",
           "|---|---|---|---|---|---|---|---|---|"]
    for rel, cat, n, a, b, c, s, r, piores in sorted(por_arquivo, key=lambda t: -t[5]):
        pi = ", ".join(f"`{h}`→{nm} (ΔE {d:.0f})" for d, h, nm in piores)
        out.append(f"| `{rel}` | {cat} | {n} | {a} | {b} | {c} | {s} | {r} | {pi} |")
    texto = "\n".join(out) + "\n"
    if "--md" in sys.argv:
        caminho = sys.argv[sys.argv.index("--md") + 1]
        open(caminho, "w", encoding="utf-8").write(texto)
        print(f"Relatório em {caminho}")
    else:
        print(texto)
    print(f"Resumo: {total['dentro']}/{total['cores']} no padrão, {total['fora']} fora, {total['sat']} vivas demais, {total['res']} reservadas fora do item.")


if __name__ == "__main__":
    main()
