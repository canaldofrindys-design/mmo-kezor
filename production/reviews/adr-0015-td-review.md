# TD-ADR: ADR-0015 Instância do cerco

**Revisor:** technical-director · **Data:** 2026-11-29 · **Veredito: CONCERNS**

A direção está certa e o tamanho serve para um desenvolvedor. Os bloqueios estão no horário do setup, no estado gravado e no trânsito do herói.

## Findings

1. **[blocking] Decisão 2: setup congelado cedo demais.** A `Preparation` vai até 21:00 exclusivo (ADR-0013). Listas e melhorias mudam até 21:00. Correção: "Às 20:59, o `World` 0 carrega só mapa e estruturas. No passo que vira `Battle`, o `Realm` fecha as listas, calcula a padrão, lê os níveis e manda `SiegeSetup`. O `World` 0 lê `Post` antes de `Admit`."

2. **[blocking] Decisões 3, 7 e 9: `SiegeBattleState`.** Ninguém grava `Running`, então o reinício não cancela. Correção: "Às 21:00, o `Realm` grava `realm:siege:<semana>` com `Running`. No fim, `realm:cerco` (dona, níveis) e `realm:siege:<semana>` com `Done` vão num lote. Na falha, grava `Cancelled` e manda `SiegeCancelled`."

3. **[blocking] Key Interfaces: o `HeroTicket` não diz o destino.** O `Realm` não pode mexer no JSON (ADR-0010). Correção: revisar o ADR-0010 com `HeroTicket(..., SiegeSpawn Spawn, string? Notice)`, onde `Spawn` é `PortalArrival`, `SideRespawn`, `FortressCommon` ou `EmberFont`. `Notice` substitui `SiegeEnterRefused`, que vai por outra fila. `SlotHeldUntilUtc` = `BattleStart + 15 min`.

4. **[blocking] Decisão 4: o dono em trânsito.** Faltam: queda antes do `Admit`, login da mesma conta no meio, linhas no `World` N antes do `Route`. Correção: "O `World` N descarta as linhas de sessão em trânsito. O `Realm` recusa login da conta até o `Admit` terminar. Se o `Admit` achar a sessão fechada, ele trata como `Disconnect`. O `Route` faz `Attach` do sink no destino."

5. **[should-fix] Decisão 9 contradiz o ADR-0010.** O ADR-0010 manda gerar o `SaveBatch` e desconectar com "canal reiniciando". Correção: "O laço do `World` 0 gera o `SaveBatch` e avisa o `Realm`. O `Realm` faz `LoadRequest`, que devolve o pendente (ADR-0011 Decisão 8), e roteia sem desconectar. O `Version` continua." Tirar o autosave de 30 s.

6. **[should-fix] Decisão 6 e Risks: posição salva.** Salvo no mapa 5, a dona reinicia na Fortaleza comum; o GDD manda para a Fonte de Brasas. Falta o `DrainAndStop` (passo 6 da `architecture.md`). Correção: "O `World` 0 sempre salva a posição da Fonte de Brasas. O canal de origem salva o ponto de chegada do portal." Corrigir Risks.

7. **[should-fix] Decisões 6 e 7: a volta.**
   - "Manda o `PLAY`" não é um mecanismo. Correção: "`PLAY` na fase `Battle` com herói em `DroppedFromBattle` → `SiegeEnterRequest(Rejoin)`, e o herói mantém o `OriginChannel`."
   - Login entre 21:10 e 21:15 usa a vaga guardada.
   - A saída às 21:10 é por `SiegeLeaveRequest(BattleEnd)`, depois do `SiegeResult`.
   - Pedido depois das 21:10 é recusado; todos os canais cheios → origem.

8. **[should-fix] Decisão 3: lista padrão.** Ela precisa excluir quem entrou na guilda depois de quinta 12:00 (`castle-siege.md` §3.1). Sem lista marcada, o selador é só o líder.

9. **[should-fix] Falta o imposto.** Durante a batalha, os `World` usam a taxa 0 e o `Realm` recusa `TaxCreditRequest`. A nova dona vai aos `World` por `GuildSnapshot`. Taxa inicial da nova dona: perguntar a Alex Lima.

10. **[should-fix] Falta a Pedra da Vida.** A interface não tem `TryPlaceStone`, nem `OnHeroLeft`, que faz o selo falhar quando o selador desconecta. O item sai da mochila ao começar e entra no próximo save.

11. **[nit] Excesso.** O `Realm` já sabe guilda e presença: `PresenceUpdate` leva só o nível. O "101º" é impossível (4 × 25); testar o "26º da aliança". Escrever a ficha como `+;S;…`.

12. **[nit] Validation.** Faltam testes para:
    - queda e login em trânsito;
    - `Running` gravado às 21:00;
    - taxa 0 na batalha;
    - lista mudada às 20:59:30 que vale;
    - desligamento às 21:05 → Fonte de Brasas.
