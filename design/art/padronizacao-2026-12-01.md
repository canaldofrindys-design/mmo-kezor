# Padronização visual do Kezor (2026-12-01)

> **Pedido do Alex**: "a parte artística do projeto está bem fraca, sem padrão nenhum". · **Escrito por**: Claude
> **Padrão**: `design/art/art-bible.md` (agora com as 9 seções) e a paleta em números, `design/art/paleta.json`.

## 1. O que as capturas mostram (diagnóstico)

Olhei as capturas em `Art/previews/` e comparei com o guia de arte (seções 1 a 4, já aprovadas por você em 29/11).

| # | Problema | Onde se vê | Regra que ele quebra |
|---|---|---|---|
| 1 | **Três estilos de personagem convivendo**: bloco com cabeça cúbica e olho de pixel, mid poly dos sets novos e as peças CC BY | `Classes.png`, `selecao_v3.png`, `urp_selecao_antes.png` | Um estilo só (seção 5, nova) |
| 2 | **Vila clara e colorida demais** para fantasia sombria: reboco quase branco, água azul viva, toldo listrado azul, grama verde-limão | `cidade_v4_praca.png`, `cidade_v4_mercado.png` | Mundo dessaturado para o herói ser o mais vivo da tela (seção 4) |
| 3 | **Cripta violeta** com o tapete e a gema do trono na cor do +13 (`#a77bff`) e portais com as cores do +9 e do Ascendente | `urp_cripta_antes.png`, código `WorldBuilder.Maps.cs` | Princípio 2: cor de runa só no item |
| 4 | **+13 e +15 apagam o herói**: a armadura vira uma mancha azul sem metal nem silhueta | `urp_heroi15_antes.png`, `urp_selecao_antes.png` | Princípio 3: legível com 100 heróis |
| 5 | **Cores escritas à mão sem nome**: 618 valores diferentes no código e nos scripts do Blender, metade fora de qualquer paleta | `design/art/auditoria-cores.md` | Não havia paleta em arquivo |
| 6 | **Masmorra de caixas lisas**: chão e parede sem material dominante, sem marco nem luz de tocha | `urp_vale_antes.png` | Seção 6 (nova): material dominante e marco por mapa |
| 7 | Guia de arte com as seções 5 a 9 vazias: nada dizia orçamento, nomes, pastas, rosto, NPC ou cenário | `design/art/art-bible.md` | — |

## 2. O que já mudou (neste branch)

- **Guia de arte completo**: seções 5 (personagens: um estilo, como herói, NPC, monstro e chefe se distinguem, rosto, LOD,
  brilho que não apaga), 6 (arquitetura de Brasalume, material por mapa, textura, densidade, história pelo ambiente), 7
  (interface), 8 (padrões de arquivo e orçamento de triângulos) e 9 (referências, com o que evitar). Corrigida a frase que dizia
  Escarpa "ocre" (o mapa é de geada).
- **Paleta em arquivo** (`design/art/paleta.json`, 177 cores com nome): mundo, luz e fogo, portais, Cripta, herói (metal, couro,
  bronze, pele e o acento de cada classe), monstro, efeitos por elemento, interface e as cores reservadas aos itens. O script
  `Tools/gerar-paleta.py` gera `KezorPalette` (C#, em `Core/Visual`) e `kezor_palette.py` (Blender). Cor nova entra primeiro no JSON.
- **Testes que travam o padrão** (`PaletteTests`, 5 testes): o código gerado bate com o JSON; cor do mundo com croma até 0,3 e
  monstro até 0,35; cor de runa só no grupo reservado; todo mapa tem luz e névoa com névoa em ordem; e o cenário do cliente não usa
  cor de runa. O último teste falhou na Cripta e nos portais antes da correção.
- **Luz e névoa por mapa vêm da paleta** (`KezorLook.ApplyEnvironment`): os mesmos valores de antes, com duas mudanças de propósito:
  a **Cripta** sai do violeta para azul-acinzentado (vidro negro) e o **céu de dia do Vale** fica menos azul.
- **Cripta e portais sem cor de runa**: tapete e gema do trono em brilho frio de vidro negro; portais por destino com a paleta
  `portais` (vila âmbar, Pântano musgo, Cripta azul frio, Escarpa vermelho de geada).
- **Grama e flores do Vale** pela paleta (sem verde-limão nem flor saturada).
- **Vila no Blender** (`Art/scripts/kezor_city4.py`): a tabela de materiais agora aponta para a paleta. Pedra e reboco mais
  escuros, água escura, toldos em tecido gasto, telha queimada. Croma médio 0,29 → 0,24 e valor médio 0,59 → 0,51. **Só aparece no
  jogo depois de reexportar** (passo 2 abaixo).
- **Auditoria**: `python3 Tools/auditar-cores.py` mede quantas cores do código seguem a paleta (hoje 626 de 970 usos, 65%) e lista
  os piores arquivos. Relatório em `design/art/auditoria-cores.md`.

### Segunda rodada (noite de 01/12)

- **Brilho do +11/+13/+15 na armadura mais baixo por dentro** (`Gear.cs`, `RefineBaseGlow` 0,18 → 0,08 e `ArmorFlowPulse` 0,5):
  pela conta do shader, o meio das placas +15 recebia até ~0,8 de azul somado à cor do metal (~0,3); agora recebe ~0,3. A borda
  (Fresnel), as faíscas e a aura no chão não mudaram. As armas ficam iguais. Se ainda apagar ou ficar fraco demais, são essas duas
  constantes.
- **Todo modelo do Blender encaixa na paleta ao ser gerado**: `kezor_lib.mat()` passa a cor por `Art/scripts/kezor_snap.py`. Cor
  fosca que está perto de uma cor da paleta (ΔE até 14) vira a da paleta; cor longe, emissiva ou reservada fica como está. Das 348
  cores de material escritas nos scripts, 269 encaixam. Vale para tudo o que for reexportado; `KEZOR_PALETTE_SNAP=0` desliga.
- **Skills sem cor de runa** (`SkillVfx.Recipes.cs`): o violeta e o eclipse saíam na cor do +13, o fogo-fátuo e o gelo na do +15, o
  dourado na do +9 e o verde no Ascendente. Agora usam a paleta `efeitos` (sombra, gelo, sagrado, vida, veneno). O raio de luz do
  nível novo também deixou de usar o dourado do +9. O teste da paleta passou a vigiar os arquivos de efeito.

## 3. O que precisa de você (não consigo ver o jogo daqui)

1. **Olhar a Cripta, os portais e o Vale na Unity** (Play, `/warp` para a Cripta). Se a Cripta azul-acinzentada ficar escura demais,
   o ajuste é só em `design/art/paleta.json`, `ambiente_mapas.cripta`, e depois `python3 Tools/gerar-paleta.py`.
2. **Reexportar a vila**: `blender -b -P Art/scripts/kezor_city4.py -- --out Assets/Resources/Models/Environment` e olhar a praça
   de dia e de noite. Mande uma captura para `Art/previews/cidade_v5_praca.png`.
3. **Brilho do +13 e do +15**: já baixei pela conta (segunda rodada acima); confira uma armadura +15 na seleção e no Vale. O ajuste
   fino é `RefineBaseGlow` e `ArmorFlowPulse` em `Assets/Scripts/Client/Gear.cs`.
4. **Reexportar heróis e monstros** com os scripts do Blender para o encaixe na paleta aparecer no jogo.
5. **Revisar as seções 5 a 9 do guia de arte** e dizer "aprovado" ou o que mudar.

Instalar o Blender aqui no ambiente da nuvem para renderizar as prévias eu mesmo foi bloqueado pela permissão. Se você liberar,
consigo gerar as capturas de antes e depois sozinho nas próximas rodadas.

## 4. Próximos passos que recomendo (em ordem)

1. **Heróis num estilo só**: tirar do jogo o modelo antigo em bloco (onde ainda é usado como reserva) e passar os sets e as peças
   CC BY pela paleta `heroi` (o `kezor_class_sets_code.py` e o `kezor_sets_cls.py` são os mais fora do padrão).
2. **Monstros pela paleta `monstro`**: o encaixe automático já pega as cores perto; falta trocar à mão as longe (o limo verde-limão, a marca violeta da aranha) e pôr olhos e feridas em brasa.
3. **Masmorra e Cripta com material dominante e marco** (seção 6): pilares, tochas e chão de pedra fria em vez de caixas lisas.
4. ~~Efeitos de skill pela paleta `efeitos`~~ (feito na segunda rodada).
5. Ir subindo a auditoria de 65% para mais de 90% das cores no padrão, um arquivo por vez, com captura de antes e depois.
