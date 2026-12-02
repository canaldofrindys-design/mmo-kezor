# Inventário em grade e baú da conta — Design Document

> **Reverse-documented from implementation** — gerado a partir de `Assets/Scripts/Core/Items/{Inventory,Vault}.cs`,
> `Assets/Scripts/Core/Characters/Character.cs` e `Assets/Scripts/Core/Server/GameServer*.cs` em 2026-11-29.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.

---
**Status**: Approved (design review lean, 2026-11-29; reverse-documented)
**Source**: `Assets/Scripts/Core/Items/Inventory.cs`, `Assets/Scripts/Core/Items/Vault.cs`, `GameServer.Commands.cs` (baú), `GameServer.cs` (comandos e envio)
**Date**: 2026-11-29
**Implementation Status**: Fully implemented
**Systems**: sistema 10 do `systems-index.md`
---

## Summary

Cada herói carrega uma mochila em grade de 8 × 8 casas. Cada item ocupa um retângulo fixo (uma espada 1 × 3, uma
armadura 2 × 3, asas 3 × 2), sem rotação, como no MU. Consumíveis, runas e materiais empilham. Na vila, perto da
guardiã do baú (Ilsa), o herói abre o baú da conta: 8 × 15 casas e até 2 bilhões de ouro, o mesmo para todos os
personagens da conta. Itens vinculados não vão para o baú.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Itens e Forja`, `Persistência (ADR)`, `HUD (ADR)`

---

## 1. Overview

**Purpose**: limitar quanto o herói carrega para dar peso às escolhas de loot e às viagens de volta à vila, e dar à conta
um lugar seguro para guardar itens e ouro entre personagens.

**Scope**: grade, tamanho dos itens, empilhar, mover e trocar de lugar, baú da conta, ouro guardado, regras de "cabe".
Fora: atributos dos itens (`items-and-forge.md`), troca e loja (`social-economy.md`), drops e itens no chão
(`monsters-and-drops.md`), equipamento vestido (`classes-and-attributes.md`).

## 2. Player Fantasy

"A mochila é o Tetris do MU": encaixar o loot, decidir o que fica e voltar à vila com ela cheia. O baú é o cofre da
família de heróis da conta, onde o item do personagem principal espera o alternativo crescer. Serve ao pilar 1
(grind longo e recompensador): cada viagem de caça termina quando a mochila enche.

## 3. Detailed Design

### 3.1 Grade

- **Mochila:** 8 colunas × 8 linhas = 64 casas (`Character.InventorySize = 64`, `InventoryColumns = 8`).
- **Baú:** 8 colunas × 15 linhas = 120 casas (`Vault.Columns = 8`, `Rows = 15`).
- **Canto:** cada item é guardado pelo índice da casa do canto superior esquerdo ("slot"). As outras casas que ele cobre
  apontam para esse canto.
- **Sem rotação.** O item só cabe se o retângulo inteiro estiver livre e dentro da grade.

### 3.2 Tamanho dos itens (`ItemSize.Of`)

| Item | Tamanho (L × A) |
|---|---|
| Poção, runa, mascote, material e outros | 1 × 1 |
| Espada | 1 × 3; 1 × 4 se dano máximo ≥ 40 ou épica |
| Cajado, lança | 1 × 4 |
| Machado, armadura | 2 × 3 |
| Arco | 2 × 4 |
| Manopla, tomo, escudo, elmo, calça, luvas, botas | 2 × 2 |
| Montaria | 2 × 2 |
| Asas | 3 × 2 |

### 3.3 Operações

- **Adicionar (`TryAdd`):** se o item empilha (`MaxStack > 1`), primeiro completa uma pilha igual que ainda caiba
  inteira; senão, procura o primeiro lugar livre, de cima para baixo e da esquerda para a direita.
- **Pôr numa casa (`Put`):** só se couber naquela casa.
- **Mover (`IMOVE <de> <para>`):** move dentro da grade. Se não couber e o destino tiver um item **do mesmo tamanho**,
  os dois trocam de lugar (`MoveOrSwap`). Senão: "não cabe aí".
- **Consumir:** tira uma unidade; a pilha some quando chega a 0.
- **Simular (`CanReceive`):** a troca e a compra conferem antes se tudo o que vai entrar cabe, já tirando o que sai.
- **Versão:** cada mudança soma 1 à versão. O servidor reenvia a grade quando a versão muda.

### 3.4 Baú da conta

- **Onde:** só perto da guardiã do baú, na vila, a até 6,5 m (`VaultRange`). Se o herói se afasta, o baú fecha sozinho.
- **De quem:** da conta. Todos os personagens da conta veem o mesmo baú (`c.Vault = s.Account.Vault`).
- **Comandos:** `VAULT` abre, `VCLOSE` fecha, `VPUT <slot> [qtd] [casa]` guarda, `VTAKE <slot> [qtd] [casa]` retira,
  `VMOVE` move dentro do baú, `VGOLDIN <ouro>` e `VGOLDOUT <ouro>` guardam e retiram ouro.
- **Quantidade parcial:** guardar ou retirar parte de uma pilha cria uma pilha nova com a mesma qualidade.
- **Vinculados:** item vinculado (`Bound`) não pode ir para o baú.
- **Ouro:** até 2 000 000 000 no baú (`Vault.MaxGold`).

### 3.5 Estados e dados

- Mochila: itens por canto, salvos com o personagem. Baú: itens e ouro, salvos com a conta (ADR de persistência).
- O cliente só mostra. Toda operação é pedida ao servidor, que confere e responde `OK` ou `ERR`.

### 3.6 Pontos de integração

- **Drops e chão** (`monsters-and-drops.md`): `PICK` usa `TryAdd`; mochila cheia deixa o item no chão.
- **Troca e loja** (`social-economy.md`): usam `CanReceive`. Com a loja pessoal aberta, `PICK` é recusado.
- **Forja e runas** (`items-and-forge.md`): consomem e devolvem itens na mochila.
- **Prêmio da Fenda** (`maps-and-events.md`): entra na mochila; com ela cheia, fica no chão aos pés do herói, reservado para ele.

## 4. Formulas

| Fórmula | Expressão | Valor |
|---|---|---|
| Casas da mochila | `colunas × linhas` | 8 × 8 = 64 |
| Casas do baú | `colunas × linhas` | 8 × 15 = 120 |
| Cabe | todas as casas de `[x0, x0+L) × [y0, y0+A)` livres e dentro da grade | — |
| Empilhar | `quantidade atual + nova ≤ MaxStack` | poções e materiais: 50 |
| Ouro do baú | `ouro + depósito ≤ 2 000 000 000` | — |

## 5. Edge Cases

- **Mochila cheia ao pegar:** o servidor avisa "Inventário cheio." e o item continua no chão, com as regras de reserva de `monsters-and-drops.md`.
- **Pilha que não cabe inteira:** `TryAdd` não divide a pilha nova entre duas pilhas. Se nenhuma pilha comporta tudo,
  ela ocupa uma casa livre nova. `INTENT UNKNOWN`: o MU completa a pilha e põe o resto em outra casa.
- **Trocar de lugar com tamanhos diferentes:** recusado.
- **Afastar-se do baú com ele aberto:** fecha sozinho (`@VAULT CLOSE`).
- **Ouro acima do teto:** recusado com "o baú guarda no máximo 2 000 000 000 de ouro".
- **Dois personagens da mesma conta online ao mesmo tempo:** impossível. O login recusa com "esta conta já está
  conectada", então não há disputa pelo baú. (Ver o ADR de contas.)
- **Item vinculado:** pode ser movido na mochila, mas não vai para o baú, nem para a troca, nem para a venda na loja pessoal.

## 6. Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Itens e banco de itens (5) | este depende | definição, tamanho e `MaxStack` |
| Contas (20) | este depende | o baú é da conta (ADR na Technical Setup) |
| Persistência (21) | este depende | mochila e baú salvos (ADR) |
| Drops e ouro (11) | depende deste | `PICK` e mochila cheia |
| Troca e lojas (17) | depende deste | `CanReceive` antes de trocar ou comprar |
| Runas e Forja (6) | depende deste | consome e devolve itens |
| HUD (23) | depende deste | janelas da mochila e do baú (ADR) |

## 7. Tuning Knobs

| Parâmetro | Valor | Origem |
|---|---|---|
| Grade da mochila | 8 × 8 | MU |
| Grade do baú | 8 × 15 | MU (baú padrão do MU) |
| Raio do baú | 6,5 m | Kezor |
| Teto de ouro do baú | 2 000 000 000 | MU |
| Tamanhos dos itens | tabela §3.2 | MU (aproximado) |
| `MaxStack` | por item, no `ItemDatabase` | Kezor |

## 8. Acceptance Criteria

**Verified (lido no código atual; `InventoryGridTests.cs`):**
- ✅ Um item só cabe se o retângulo inteiro estiver livre e dentro da grade.
- ✅ Itens iguais empilham até o `MaxStack`.
- ✅ Mover para um item do mesmo tamanho troca os dois de lugar.
- ✅ O baú só abre a até 6,5 m da guardiã e fecha quando o herói se afasta.
- ✅ Item vinculado é recusado no baú.
- ✅ O baú é o mesmo para todos os personagens da conta.

**Critérios testáveis:** (todos com teste em 2026-11-30: `InventoryCriteriaTests`, `VaultTests`, `BoundItemTests`, `AccountTests`)
- [x] Mochila vazia: uma armadura (2 × 3) entra no slot 0; uma segunda armadura entra no slot 2.
- [x] Espada com dano máximo 39 ocupa 1 × 3; com 40, ocupa 1 × 4.
- [x] Asas (3 × 2) no slot 6 da mochila (coluna 6) são recusadas: passariam da coluna 7.
- [x] Pilha de 45 poções + 5 poções iguais vira uma pilha de 50; mais 1 poção abre uma pilha nova.
- [x] Mochila com 64 itens 1 × 1: `PICK` avisa "Inventário cheio." (mensagem de sistema) e o item continua no chão.
- [x] `IMOVE` de um elmo (2 × 2) para cima de luvas (2 × 2) troca os dois; para cima de uma armadura (2 × 3) responde "não cabe aí".
- [x] `VAULT` a 6,4 m da guardiã abre; a 6,6 m é recusado; com o baú aberto, andar até 7 m fecha o baú.
- [x] `VPUT` de um item `Bound` é recusado; o item fica na mochila.
- [x] Baú com 1 999 999 000 de ouro: `VGOLDIN 1000` aceita; `VGOLDIN 1` depois disso é recusado.
- [x] Personagem A da conta guarda um item; personagem B da mesma conta faz login e vê o item no baú.
- [x] Segundo login na mesma conta com a primeira sessão aberta: recusado com "esta conta já está conectada".

**A conferir:**
- [x] Pegar uma pilha que não cabe inteira em nenhuma pilha existente: comportamento do MU (ver Edge Cases). Conferido no OpenMU em 2026-11-30: completa a pilha com espaço e o resto fica no chão; implementado assim.

## Open Questions and Follow-Up Work

1. ✅ **Dividir pilha ao pegar:** recomendação aplicada (story `inventario-e-bau/story-004`): completa as pilhas que existem; o que
   não couber e não tiver casa livre fica no chão (`Inventory.FillStacks`). Conferido no OpenMU em 2026-11-30 (ver "A conferir").
2. ✅ **Expandir o baú:** fica para depois (recomendação do Claude, 2026-12-02). No MU o baú extra vem da loja paga, e o Kezor não
   tem loja paga nem item que o dê. O baú de 120 casas da conta continua. Revisitar se surgir uma loja de cosméticos ou um prêmio de evento
   que peça mais espaço.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código, para o gate de Systems Design |
| 2026-11-29 | Claude | Design review lean: critérios testáveis |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Items/Inventory.cs`*
