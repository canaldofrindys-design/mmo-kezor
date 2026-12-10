# Crafting — Design Document

**Status**: Implementado (Direção 2.0, `direcao-mundo-aberto.md` área 6)
**Data**: 2026-12-10
**Código**: `Core/Items/Crafting.cs`, `ItemDatabase.cs` (materiais 1100–1111), `Drops.cs`, `GameServer.Crafting.cs`,
`Client/UI/CraftingWindow.cs` (tecla N)
**Testes**: `CraftingTests.cs`

## Overview

Monstros deixam materiais; na vila, a bancada do Mestre de Ofícios transforma materiais e ouro em itens. Há receitas de
base (refinar minério e couro, poções) e uma receita para cada peça de equipamento de nível 15 a 65 (armas e conjuntos,
sem épicos, asas nem itens de alto tier). Equipamento pode falhar; a falha consome tudo. Às vezes sai uma obra-prima.

## Player Fantasy

"Juntei minério a semana inteira e forjei meu peitoral." O caçador vira fornecedor: materiais giram nas lojas de jogador
e quem faz crafting (principalmente Rochanos) vira peça importante da economia.

## Detailed Rules

- `CRAFT LIST [página] [MINHA]`: 20 receitas por página (`id;nome;resultado;qtd;ofício;chance;ouro;itemxqtd,...`).
  `MINHA` mostra só o equipamento da classe do herói.
- `CRAFT INFO <id>`: materiais que tem/precisa, chance e o que falta.
- `CRAFT MAKE <id> [vezes]`: só na vila. Equipamento um de cada vez; refinos e poções até 50 de uma vez.
- O servidor confere ofício, ouro, materiais e espaço na mochila **antes** de cobrar. Cobra ouro e materiais, rola a
  chance por tentativa e põe o resultado na mochila.
- Obra-prima: equipamento que dá certo tem 10% de sair com Sorte; o reino é avisado.

### Materiais
| Id | Material | Cai de monstros nível |
|---|---|---|
| 1100 | Couro Curtido | 1+ |
| 1101 | Minério de Ferro Negro | 1+ |
| 1102 | Fio de Véu | 20+ |
| 1103 | Cinza Ardente | 40+ |
| 1104 | Essência Sombria | 70+ |
| 1110 | Lingote de Aço Rúnico | só crafting (4 minérios) |
| 1111 | Tecido Encantado | só crafting (3 couros + 2 fios) |

Drop: 15% por abate (chefe: sempre, 3 a 5 unidades), sorteado entre os materiais do nível; rolado **depois** de todos os
outros drops, para não mudar a sorte deles.

## Formulas

Receita de equipamento com nível de drop `L` (`big` = 2 para peitoral e armas, 1 para o resto):
- Base: `(2 + L/10) × big` lingotes (placas, armas físicas) ou tecidos (mantos, cajados, tomos).
- `L ≥ 25`: + `1 + L/20` Fios de Véu. `L ≥ 45`: + `(L/15) × big` Cinzas Ardentes. `L ≥ 65`: + `2 × big` Essências.
- Ouro = `1000 × L × big`. Ofício: `L ≤ 20` nenhum, `≤ 45` 1º, acima 2º.
- Chance = `max(55, 90 − (L − 15)/2)` + 10 do Rochano, até 100. Ex.: L 45 → 75% (Rochano 85%).

## Edge Cases

- Mochila sem espaço para o resultado: recusado antes de cobrar.
- Receita inexistente, quantidade fora de 1–50, equipamento em lote: recusado.
- Falha parcial em lote (poções 100%, refinos 100%: hoje só equipamento falha).
- Fora da vila: "use a bancada do Mestre de Ofícios na vila".

## Dependencies

Raças (bônus do Rochano), Profissões (ofício mínimo), Monstros e drops (materiais), Mochila, Lojas de jogador (venda
de materiais), Interface (janela N, ícones dos materiais: rodar Kezor ▸ Gerar ícones no editor).

## Tuning Knobs

| Botão | Onde | Faixa segura |
|---|---|---|
| `MaterialChancePerMil` | `DropSystem` | 50–300 |
| `MasterworkPercent` | `CraftingCatalog` | 0–25 |
| `SuccessFor` (90 → 55) | `CraftingCatalog` | 40–100 |
| Fórmula de quantidade/ouro | `CraftingCatalog` | ±50% |

## Acceptance Criteria

- [x] Refinar 8 minérios dá 2 lingotes e cobra 2× o ouro.
- [x] Equipamento com rolagem acima da chance falha e consome tudo; com rolagem baixa sai (e pode ser obra-prima).
- [x] Rochano tem +10% de chance; receita de 2º ofício recusa quem não tem.
- [x] Monstros nível < 20 só deixam materiais de nível ≤ ao deles.
- [x] `CRAFT MAKE` fora da vila é recusado.
