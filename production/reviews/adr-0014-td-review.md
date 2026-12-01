# TD-ADR: ADR-0014 Orçamento do tick e da banda

**Revisor:** technical-director · **Data:** 2026-11-29 · **Veredito: CONCERNS**

A direção está certa e o tamanho é adequado para um desenvolvedor. O bloqueio é a identidade das entidades no protocolo com estado.

## Findings

1. **[blocking] Decisões 3 e 5: id ambíguo e reuso.** `_nextCharId` começa em 1 e sobe a cada `PLAY`, e `_nextEntityId` começa em 10 000. Depois de uns 10 mil `PLAY`, herói e monstro podem ter o mesmo id, e `~;<id>` não diz o tipo. Com delta, o erro fica para sempre. Correção: "Um contador único por `World` para todos os tipos, nunca reusado enquanto o processo vive. `InfoVersion` sai de um contador global do `World`, para que entidade nova nunca repita a versão conhecida. `Monster.Respawn` sobe `InfoVersion`."

2. **[blocking] Decisão 3: `-` definido por causa.** Faltam logout de outro jogador, drop pego ou vencido, teleporte ou renascer no mesmo mapa e saída para o cerco. Correção: "A cada snapshot, `-` = `Known` − visíveis, e `+` = visíveis − `Known`, ou visíveis com `InfoVersion` mudada. `+` também grava a assinatura do movimento."

3. **[should-fix] Decisão 7: teto que dessincroniza.** Se o `~` cortado atualizar `Known.move`, a entidade que parou fica com posição velha para sempre. Correção: "O `~` cortado não atualiza `Known`." Ou tirar a Decisão 7: a estimativa é 15 KB/s.

4. **[should-fix] Decisão 1 e Key Interfaces: o `TickLoop` não se encaixa no ADR-0010.** O `World` do cerco não tem `TcpServerHost`. `Flush` faz `_game.DrainOutbox` de um `GameServer` só. Duas threads na mesma conexão perdem a ordem. Correção: "Cada `World` põe as linhas direto na fila da conexão. Depois do `SiegeEnterRequest`, o `World` de origem não escreve mais nada nessa sessão. O `!` sai do destino depois do `Admit`." O laço fica no `RealmHost`, não no `Program.cs` (Migration 1).

5. **[should-fix] Decisão 2: VPS de referência irreal.** "1 vCPU por canal" não cabe em 2 a 4 núcleos com o `Realm`, o `PersistenceWriter` e o TLS. Correção: "Referência: 2 vCPU, 2 canais cheios mais `Realm`." O soak roda os dois `World` juntos. `TickStats` ganha o total e uma janela de 1 min.

6. **[should-fix] Validation: o cerco não é testado.** Com 100 heróis lutando, são cerca de 30 KB/s, acima da meta de 20 KB/s. Correção: adicionar o soak "100 bots em combate num mapa só", com a meta do cerco declarada.

7. **[should-fix] Key Interfaces: o `TickLoop` não é testável.** Falta a fonte de tempo, mas a Validation usa "relógio falso". Correção: `TickLoop(Func<long> nowTicks, double hz = 30, double maxDt = 0.1)`.

8. **[should-fix] Guidelines: "revisão de código confere" não é testável.** Correção: um teste EditMode muda cada campo de `P`, `M`, `B` e `D` e confere que muda `InfoVersion` ou a assinatura. A lista de campos de ficha também esquece `B.Value` e o lado ou cor do cerco (`castle-siege.md`: "ícones e cores de lado").

9. **[should-fix] Tabela de GDD.** TR-inventory-005 é a versão da grade, e TR-combat-003 é o `HitType` no fim do enum. O ADR não trata nenhum dos dois. Tirar ou reescrever. TR-siege-002 só fica coberto depois dos itens 4 e 6.

10. **[nit] Decisão 4: formato do `!`.** Fixar `@S <tempo>|!|+;…`. `~` ou `-` com id desconhecido no cliente gera log e `REFRESH`, com limite de 1 a cada 10 s.

11. **[nit] Decisão 1 e ADR-0013: game time.** Com teto de 0,1 s, o tempo de jogo fica atrás da parede depois de um tick lento. Dizer que é intencional.

12. **[nit] Dependências.** Pôr ADR-0011 e ADR-0013 em Depends On. Marcar o ADR-0003 como revisado em parte, como pede a `architecture.md`.
