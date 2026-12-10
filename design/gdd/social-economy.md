# Economia social: troca, lojas e ranking — Design Document

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de
> `Assets/Scripts/Core/Server/{GameServer.Trade,GameServer.Shop,GameServer.Commands,Ranking}.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Reverse-Documented
**Source**: `GameServer.Trade.cs`, `GameServer.Shop.cs`, `GameServer.Commands.cs` (`Buy`, `Sell`, `SellPrice`, `Repair`), `Ranking.cs`
**Date**: 2026-11-29
**Verified By**: — (aguardando o autor)
**Implementation Status**: Implemented
**Systems**: 17 (Troca, loja pessoal e lojas de NPC) e 19 (Ranking) do `systems-index.md`
---

## Summary

O ouro circula entre jogadores por dois caminhos seguros: a **troca** frente a frente, com trava e confirmação dupla, e a
**loja pessoal**, uma barraca na vila com até 16 itens a preço fixo. A Mercadora Tália vende o básico (poções, equipamento
inicial, montarias, anéis e amuletos) e compra qualquer item. O **ranking** ordena os heróis por renascimento e nível,
no geral e por classe, e ordena as guildas.

> **Quick reference** — Layer: `Economy` / `Meta` · Priority: `Alpha` · Key deps: `Itens e inventário`, `Mapas (vila)`, `Guildas`, `Persistência`

## Overview

No MU, o mercado entre jogadores é o centro da economia: as joias e os itens refinados são a moeda de verdade. O Kezor
segue esse modelo. A loja de NPC só vende o começo do jogo, e tudo que importa vem de drop, forja e jogadores. Toda
troca e toda venda em loja pessoal são validadas no servidor, de uma vez e por inteiro, e ficam no log.

## Player Fantasy

"Montei minha barraca na praça e vendi a Runa da Aurora pelo preço que eu quis." O jogador que não quer caçar o dia
inteiro pode ser comerciante. O ranking é a vitrine pública do esforço (pilar "O equipamento é o placar").

## Detailed Design

### 3.1 Troca entre jogadores (`TRADE`)

1. **Pedido:** `TRADE <nome>`. O outro precisa estar no mesmo mapa, a até 4 m, vivo e fora de outra troca. Ele responde com `ACCEPT` ou `DECLINE`.
2. **Oferta:** cada lado faz `ADD <slot>` e `REMOVE <slot>` com até 12 itens da mochila, e `GOLD <n>` com o ouro.
   - Itens vinculados não entram.
   - Qualquer mudança destrava os dois lados.
3. **Travar:** `LOCK` trava a sua oferta.
4. **Confirmar:** `CONFIRM` só vale com os dois lados travados. Quando os dois confirmam, o servidor revalida:
   - os itens continuam nos mesmos espaços e são os mesmos objetos;
   - o ouro oferecido existe;
   - a mochila de cada um tem espaço, contando os espaços que ele mesmo libera.
   Se algo falhar, nada muda e a troca fecha com o motivo.
5. **Execução:** a troca acontece de uma vez, os dois personagens são salvos na hora e a troca vai para o log.
6. **Cancelamento automático:** a troca cancela se os dois ficam a mais de 6 m, mudam de mapa, morrem ou desconectam.
   Se um item oferecido mudar (por exemplo, a pilha de poções foi usada), ele sai da oferta ou é atualizado, e os dois lados destravam.

### 3.2 Loja pessoal (`SHOP`)

- **Montar:** `SHOP ADD <slot> <ouro> [runas]` anuncia um item da mochila. As runas vão em texto livre ("2 aurora 1 eclipse")
  ou no formato do protocolo ("AURORA:2,ECLIPSE:1").
  - Ouro de 0 a 2 000 000 000; com 0 de ouro o preço precisa ter runas. Até 50 de cada runa (`RunePrice.MaxPerKind`).
  - Itens vinculados não entram.
  - No máximo 16 anúncios (`ShopMaxListings`).
- **Abrir:** `SHOP OPEN <nome>` só funciona na área segura da vila, fora de troca e com pelo menos 1 anúncio.
  - O nome tem até 24 caracteres (o padrão é "Loja de X").
  - O herói desmonta e para. O nome da loja vai no snapshot como placa.
- **Comprar:** `SHOP VIEW <dono>` mostra a vitrine para quem está a até 6 m. `SHOP BUY <dono> <slot> <ouro> [runas]` exige o preço
  (ouro e runas, no formato do protocolo) igual ao anunciado. Se o dono mudou o preço, o comprador precisa abrir a vitrine de novo.
- **Validação:** o servidor confere o item no espaço, o ouro e a mochila do comprador. A compra é atômica, os dois são salvos
  e a venda vai para o log. O dono recebe a mensagem.
- **Fechamento:** a loja fecha sozinha quando tudo é vendido ou quando o dono sai da vila, morre ou desconecta. Um anúncio
  some se o item sai do lugar.
- **Moeda e taxa:** hoje só ouro, sem taxa. As runas como preço foram decididas (§3.6).

### 3.3 Mercadora Tália (lojas de NPC)

`BUY <itemId> [qtd]` e `SELL <slot>` só funcionam na vila. `REPAIR` conserta todo o equipamento.

| Categoria | Itens e preço |
|---|---|
| Poções | Rubra 40, Rubra Maior 300, Rubra Suprema 1 500, Cerúlea 50, Cerúlea Maior 400 (compra em pilha) |
| Armas iniciais | 800 cada (Lâmina de Ferro, Cajado do Aprendiz, Arco de Caça, Lâmina Rúnica Curta, Lança do Recruta, Tomo do Eco Menor, Manoplas de Couro Cru) |
| Armas de meio caminho (desde 2026-12-02) | 6 000 cada, a de nível de drop 15 de cada classe (Machado de Guerra, Varinha de Âmbar, Arco Composto, Sabre do Crepúsculo Arcano, Lança de Vanguarda, Sino de Prata Velada, Manoplas de Ferro Fundido). Motivo: a arma da classe quase nunca cai do 20 ao 45 (`design/balance/primeira-hora.md`) |
| Couro | elmo 300, armadura 500, calças 400, luvas 250, botas 250 |
| Montarias e companheiros | Diabrete de Cinza 300 000, Lume Guardião 800 000, Lagarto de Basalto 1 500 000, Lobo de Brasas 6 000 000 |
| Anéis e amuleto | Pulso Vivo 90 000, Maré Arcana 90 000, Basalto 120 000, Amuleto do Lume 350 000 |
| Orbes e pergaminhos | os de nível de drop até 20 (`SkillCatalog.ShopDropLevel`), pelo preço do livro (`BookPrice`); os outros só caem de monstros |

**Preço de venda ao NPC (`SellPrice`):**
- item da loja sem refino: ¼ do preço × quantidade;
- runa: 50 000;
- poção: 5 por unidade;
- outro item: `200 + refino² × 150`, mais 5 000 se for Ascendente.

**Conserto:** hoje `Σ (durabilidade que falta) × (20 + refino × 15)`. Decidido na revisão cruzada (falta o código): multiplicar por `1 + nível de drop ÷ 50` (`items-and-forge.md` §3.1).

### 3.4 Ranking (`RANKING`)

- **Pontuação individual:** `400 × renascimentos + nível + 100 × nível de Ascensão` (`progression.md` §3.1; no código desde 2026-12-02, `RankingEntry.Score`, teste `RankingWarTests.AscensionLevel_AddsOneHundredToTheScore_AndSurvivesTheSave`). O desempate é pela experiência e depois pelo nome. Este GDD é o dono da fórmula.
- **Listas:**
  - geral, top 10;
  - por classe (`GUA`, `ARC`, `PAT`, `LAM`, `COM`, `INV`, `PUN`), top 10;
  - guildas, top 10, com `Σ pontuação dos membros + 1 000 × vitórias`.
- **Atualização:** ao subir de nível, ao salvar e, para quem está online, a cada consulta. O ranking é salvo quando muda.
- **Personagem apagado:** desde 2026-11-29 sai do ranking. Antes, ele ficava lá para sempre (corrigido; teste em
  `CharacterSelectTests.DeleteNeedsTheExactNameAndFreesTheSlot`).
- **Arena** (`RANKING ARENA`): pontos da Arena do Crepúsculo na semana; regras em `event-arena.md` §3.8.

### 3.5 Fluxo do ouro

| Entra no jogo | Sai do jogo |
|---|---|
| ouro inicial (20 000) | `/warp` (30 k a 250 k) |
| ouro de monstros e chefes | — (fundar guilda não cobra, como no MU; `guilds-and-war.md` §3.1) |
| venda ao NPC | compra no NPC (montarias até 6 M) |
| prêmio da Fenda (7,4 M por vitória) | forja (custo × fator de nível do item, decidido) |
| — | renascimento `1 M × (R + 1)` (1,275 bilhão para os 50) |
| — | reset da Ascensão `max(1 M, 500 k × gastos)` |
| — | Pedra da Vida (5 M) e melhorias do castelo (1 a 3 M, saem do cofre) |
| — | conserto |
| — | imposto do castelo (planejado, vai para o dono, não sai do jogo) |

A troca e a loja pessoal só movem ouro e runas entre jogadores.

### 3.6 Decisões de 2026-11-29 (Alex Lima)

**Loja aberta não troca.** Já está no código: quem está com a loja aberta não recebe nem faz pedido de troca, e o `ACCEPT`
também confere. Isso evita a trapaça de trocar o item anunciado no meio de uma compra. Teste: `ShopTests.OpenShopCannotTrade`.

**Aviso ao vender item valioso para o NPC.** Já está no código:
- `SELL` de item +7 ou mais, ou Ascendente, responde "confirme: ... vale só N ouro" e não vende.
- `SELL <slot> SIM` vende.
- No cliente, o segundo clique em "Vender" no mesmo item em até 10 s confirma (`KezorGame.SellSlot`).
- Teste: `ShopTests.SellingValuableItemNeedsConfirmation`.

**A loja pessoal aceita runas como preço, igual ao MU.** No código desde 2026-12-02 (`RunePrice`, `GameServer.Shop`, testes
`ShopTests.ListingWithRunes_MovesGoldAndRunesAtOnce_AndRefusesWithoutTheRunes` e `RunePrice_ReadsFriendlyTextAndProtocol_InAFixedOrder`):
- Cada anúncio tem um preço em ouro e, opcionalmente, um preço em runas. Por exemplo: "2 Runas da Aurora + 1 Runa do Eclipse + 500 000".
- As runas aceitas são as joias do Kezor que fazem papel de moeda no MU: Aurora (Bless), Eclipse (Soul), Vital (Life) e Cristal do Vórtice (Chaos).
- Na compra, o servidor confere e move ouro e runas de uma vez, como hoje.
- O protocolo `SHOP ADD <slot> <ouro> [runas]` e a vitrine `@PSHOP` (`slot;ouro;runas;item...`) têm o campo das runas. A janela
  "Minha loja" ganhou o campo "Runas"; a vitrine mostra o preço por extenso e só libera "Comprar" com as runas na mochila.
- Na compra, o servidor tira as runas da mochila do comprador e põe na do vendedor junto com o ouro, tudo ou nada: se o item não
  cabe no comprador ou as runas não cabem no vendedor, nada muda.

## Formulas

| Fórmula | Expressão |
|---|---|
| Venda ao NPC (item da loja, sem refino) | `max(1, ShopPrice × qtd ÷ 4)` |
| Venda ao NPC (outros) | `200 + refino² × 150 (+5 000 se Ascendente)`; runa 50 000; poção 5 por unidade |
| Conserto | `Σ (MaxDur − Dur) × (20 + refino × 15)` × `(1 + nível de drop ÷ 50)` (`ForgeCost.Scale`) |
| Pontuação do herói | `400 × Rebirths + Level + 100 × Ascensão` |
| Pontuação da guilda | `Σ Score(membros) + 1 000 × Wins` |

**Exemplo:** um +9 Ascendente vendido ao NPC rende `200 + 81 × 150 + 5 000 = 17 350`.

## Edge Cases

- **Venda de item valioso ao NPC:** um +11 Ascendente vale só 23 350 na Tália. Desde 2026-11-29 a venda pede confirmação (§3.6).
- **Runa barata no NPC:** a runa vende por 50 000 fixo. Isso define um piso de preço para runas no mercado.
- **Loja e troca ao mesmo tempo:** não dá para abrir a loja durante uma troca nem trocar com a loja aberta (desde 2026-11-29).
- **Item anunciado e trocado:** se o dono troca o item anunciado, o anúncio some no próximo tick.
- **Item anunciado que muda no mesmo espaço** (runa que falha, forja): desde 2026-11-29 o anúncio guarda como o item estava e sai se ele mudar. A compra também confere. Teste: `ShopTests.ListedItemThatChangesIsUnlisted`.
- **Item oferecido na troca que muda no mesmo lote da confirmação** (bebeu da pilha, guardou parte no baú e mandou `TRADE CONFIRM` antes do próximo Tick): desde 2026-12-02 a confirmação final confere os itens; se algum mudou, destrava os dois lados e mostra de novo (a regra 6 valia só no Tick). Teste: `TradeTests.OfferedStackShrinksInTheSameBatchAsTheConfirm_TradeUnlocks_AndTheOtherSideKeepsItsGold`.
- **Preço mudado na última hora:** a compra falha, e o comprador precisa reabrir a vitrine. Isso evita golpe de preço.
- **Mochila cheia na troca:** o servidor conta os espaços que cada um libera, então trocar 1 por 1 com a mochila cheia funciona.
- **Ranking por nome:** se um nome apagado for criado de novo, o novo herói começa do zero no ranking.
- **Sem taxa na loja pessoal:** com o imposto do castelo planejado só na Tália e no Bram, a loja pessoal fica livre de imposto, como no MU.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Itens e inventário (5) | este depende | `Inventory`, `Bound`, `ShopPrice`, `CanReceive`, grade 8×8 |
| Mapas (13) | este depende | área segura para loja, NPC e conserto |
| Guildas (18) | este depende | `Wins` e membros para o ranking de guildas |
| Progressão (4) | este depende | renascimentos, nível e Ascensão na pontuação do ranking |
| Cerco ao castelo (29) | este depende | taxa de imposto do dono sobre `BUY` e `FORGE` (`castle-siege.md` §3.7) |
| Persistência (21) | este depende | salvar os dois lados na hora; `IRankingRepository` |
| HUD (23) | depende deste | `@TRADE`, `@PSHOP`, `@RANK`, placa da loja no snapshot |

## Tuning Knobs

| Parâmetro | Atual | Origem |
|---|---|---|
| `TradeRange` / `TradeBreakRange` | 4 m / 6 m | Kezor |
| Itens por troca | 12 | Kezor |
| `ShopMaxListings` | 16 | Kezor |
| `ShopViewRange` | 6 m | Kezor |
| `ShopMaxPrice` | 2 000 000 000 | Kezor (limite do MU é parecido) |
| Divisor de venda ao NPC | 4 | Kezor |
| Preço fixo da runa no NPC | 50 000 | Kezor |
| Peso do renascimento no ranking | 400 | Kezor (igual ao nível máximo) |
| Peso da vitória de guerra | 1 000 | Kezor |

## Acceptance Criteria

**Verified (lido no código atual):**
- ✅ A troca só executa com os dois lados travados e confirmados, e qualquer mudança destrava.
- ✅ A troca revalida itens, ouro e espaço; se falhar, nada muda.
- ✅ A troca cancela com mais de 6 m, mudança de mapa, morte ou saída.
- ✅ A loja pessoal só abre na vila, com no máximo 16 anúncios, e fecha ao sair da vila.
- ✅ A compra na loja pessoal exige o preço anunciado.
- ✅ Itens vinculados não entram em troca nem em loja.
- ✅ O ranking ordena por `400 × renascimentos + nível`.
- ✅ Personagem apagado sai do ranking (corrigido em 2026-11-29).

**Unclear**:
- ✅ DECIDIDO e aplicado: venda de item +7 ou Ascendente ao NPC pede confirmação.
- ✅ DECIDIDO e aplicado: loja aberta não troca.
- ✅ DECIDIDO e implementado (2026-12-02): a loja pessoal aceita runas como preço (§3.6).
- ✅ A economia é medida: o log tem o ouro dos heróis online a cada autosave e o `EconomyAudit` soma o banco inteiro (ouro total, inflação). Com o prêmio da Fenda de 7,4 M e montarias de 6 M, vale medir no playtest.

---

**Definition of Done**:
- [x] Autor decide as perguntas abaixo.
- [x] Código: preço em runas na loja pessoal (servidor, protocolo e janela), com teste (2026-12-02).
- [x] Teste da troca com mochila cheia: `TradeTests.FullInventoryCancelsWithoutChanges`.
- [x] Relatório de ouro em circulação no log do servidor: linha "economia:" a cada ciclo de autosave (`GameServer.GoldOnline`, 2026-12-02); o baú entra no `EconomyAudit`.

---

## Open Questions and Follow-Up Work

Respondidas por Alex Lima em 2026-11-29:
1. ~~Moeda da loja pessoal?~~ Aceita runas, igual ao MU. Proposta na §3.6.
2. ~~Aviso na venda ao NPC?~~ Sim. Aplicado para +7 ou mais e Ascendente.
3. ~~Troca com loja aberta?~~ Não. Aplicado, para evitar trapaça.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código; ranking passa a remover personagem apagado |
| 2026-11-29 | Claude | Decisões: runas como preço, aviso de venda, loja aberta não troca (§3.6) |
| 2026-11-29 | Claude | Revisão cruzada: conserto com fator de nível, peso da Ascensão no ranking, quadro de ouro completo, loja tira item que mudou |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Server/GameServer.Trade.cs`*

---

## Direção 2.0 — loja de compra (2026-12-10)

Parte da conversão (`direcao-mundo-aberto.md` área 5). Código em `GameServer.BuyShop.cs`, cliente em
`UI/BuyShopWindows.cs` (tecla **U**); testes em `BuyShopTests.cs`.

- **Anunciar:** `BUYSHOP ADD <itemId> <qtd> <ouro por unidade>` (até 12 pedidos; o ouro do herói precisa cobrir todos),
  `BUYSHOP REMOVE <itemId>`, `BUYSHOP OPEN [nome]` (só na vila, parado), `BUYSHOP CLOSE`. Pedidos só mudam com a loja fechada.
- **Placa:** o snapshot mostra "Compra: <nome>"; clicar no herói abre a vitrine de compra (`BUYSHOP VIEW`).
- **Vender:** `BUYSHOP SELL <comprador> <itemId> <slot> <qtd> <ouro>`. O servidor confere: barraca aberta e a até 6 m,
  pedido existente com quantidade, preço igual ao anunciado, item não vinculado no espaço dado, ouro do comprador e
  espaço na mochila dele. Pilha parcial se divide. Grava comprador e vendedor juntos (Persistência 009).
- **Fecha sozinha:** pedidos completos, comprador sem ouro para os pedidos, morto ou fora da vila.
- Loja de venda (`SHOP`) e de compra não abrem ao mesmo tempo.
- **Tuning:** `BuyShopMaxOrders` (6–20), `ShopViewRange` (compartilhado com a loja de venda).
