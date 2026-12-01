#!/usr/bin/env python3
# Kezor: gera a paleta para o código a partir de design/art/paleta.json (fonte única).
#   Assets/Scripts/Core/Visual/KezorPalette.cs  (cliente e testes; C# puro, sem UnityEngine)
#   Art/scripts/kezor_palette.py                 (scripts do Blender)
# Uso: python3 Tools/gerar-paleta.py   (rode de novo sempre que mudar o JSON; o teste PaletteTests acusa se esquecer)
import json, os, re
from collections import OrderedDict

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def pascal(s):
    return "".join(p.capitalize() for p in re.split(r"[_\s]+", s) if p)


def main():
    pal = json.load(open(os.path.join(RAIZ, "design/art/paleta.json"), encoding="utf-8"), object_pairs_hook=OrderedDict)
    cs, py = [], []
    cs += ["// GERADO por Tools/gerar-paleta.py a partir de design/art/paleta.json. Não edite à mão: mude o JSON e rode o script.",
           "using System.Collections.Generic;", "", "namespace Kezor.Core.Visual", "{",
           "    /// <summary>",
           "    /// Paleta do Kezor (guia de arte, seção 4 e 8): cada cor do mundo, do herói, dos monstros, dos efeitos e da interface",
           "    /// tem um nome. Use <c>KezorPalette.Mundo.Pedra[2]</c> em vez de escrever um hex novo; no cliente,",
           "    /// <c>KezorLook.Hex(KezorPalette.Portais.Cripta)</c>. Rampas vão da sombra para a luz.",
           "    /// </summary>",
           "    public static class KezorPalette", "    {",
           f"        /// <summary>Versão da paleta no JSON.</summary>", f"        public const int Version = {pal['versao']};", ""]
    py += ["# GERADO por Tools/gerar-paleta.py a partir de design/art/paleta.json. Não edite à mão.",
           "# Uso nos scripts do Blender: from kezor_palette import P; mat('Pedra', P['mundo']['pedra'][2])", "", "P = {"]
    todos = []
    for grupo, val in pal.items():
        if grupo.startswith("_") or grupo in ("versao", "regras", "ambiente_mapas"):
            continue
        cs.append(f"        /// <summary>Grupo \"{grupo}\".</summary>")
        cs.append(f"        public static class {pascal(grupo)}")
        cs.append("        {")
        py.append(f"    {grupo!r}: {{")
        for k, v in val.items():
            if k.startswith("_"):
                continue
            if isinstance(v, str):
                cs.append(f"            public const string {pascal(k)} = \"{v}\";")
                todos.append(v)
            else:
                cs.append(f"            public static readonly string[] {pascal(k)} = {{ {', '.join(chr(34) + h + chr(34) for h in v)} }};")
                todos += v
            py.append(f"        {k!r}: {v!r},")
        cs.append("        }")
        cs.append("")
        py.append("    },")
    py.append("}")
    py.append("")
    py.append("REGRAS = " + repr(dict(pal["regras"])))
    py.append("AMBIENTES = " + repr({k: dict(v) for k, v in pal["ambiente_mapas"].items() if not k.startswith("_")}))
    # ambientes por mapa
    cs += ["        /// <summary>Luz e névoa de um mapa (guia de arte, seção 2): cores em hex e névoa em metros.</summary>",
           "        public sealed class Ambience",
           "        {",
           "            public string Sun = \"\", Sky = \"\", Ground = \"\", Fog = \"\";",
           "            public float FogStart, FogEnd, FogStrength;",
           "        }", "",
           "        /// <summary>Ambientes por nome (vale_noite, vale_dia, pantano, cripta, escarpa).</summary>",
           "        public static readonly IReadOnlyDictionary<string, Ambience> Ambiences = new Dictionary<string, Ambience>",
           "        {"]
    for k, v in pal["ambiente_mapas"].items():
        if k.startswith("_"):
            continue
        f = lambda x: f"{x}f"
        cs.append(f"            [\"{k}\"] = new Ambience {{ Sun = \"{v['sol']}\", Sky = \"{v['ceu']}\", Ground = \"{v['chao']}\", Fog = \"{v['nevoa']}\", "
                  f"FogStart = {f(v['nevoa_inicio'])}, FogEnd = {f(v['nevoa_fim'])}, FogStrength = {f(v['nevoa_forca'])} }},")
    cs += ["        };", "",
           "        /// <summary>Todas as cores da paleta (sem os ambientes), na ordem do JSON. Para testes e auditoria.</summary>",
           "        public static readonly string[] All =", "        {"]
    for i in range(0, len(todos), 8):
        cs.append("            " + ", ".join(f"\"{h}\"" for h in todos[i:i + 8]) + ",")
    cs += ["        };", "    }", "}", ""]
    destino_cs = os.path.join(RAIZ, "Assets/Scripts/Core/Visual/KezorPalette.cs")
    os.makedirs(os.path.dirname(destino_cs), exist_ok=True)
    open(destino_cs, "w", encoding="utf-8").write("\n".join(cs))
    open(os.path.join(RAIZ, "Art/scripts/kezor_palette.py"), "w", encoding="utf-8").write("\n".join(py) + "\n")
    print(f"{len(todos)} cores: {os.path.relpath(destino_cs, RAIZ)} e Art/scripts/kezor_palette.py")


if __name__ == "__main__":
    main()
