# Story 004: Cofre da guilda: depositar e sacar sem perder ouro

> **Epic**: Guildas, aliança, cofre e ranking compartilhados entre canais
> **Status**: In Review
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: L (1 dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/guilds-and-war.md` §3.7 · **Requirement**: `TR-guilds-003`
**ADR**: ADR-0016, Decisões 6 e 7 (Migration Plan passo 6)

## Acceptance Criteria

- [x] `GUILD DEPOSIT <n>` (qualquer membro) e `GUILD WITHDRAW <n>` (só o líder, até 50 000 000 por saque e até o saldo), perto do Hadrik.
- [x] Cada operação tem `OpId`; o herói fica pendente (sem save periódico) até o Realm responder; recusa devolve o ouro.
- [x] Guilda e herói gravados no mesmo lote (`SaveBatch` com `GuildItem` + `CharacterItem`).
- [x] Canal que cai com operação aberta: o Realm decide qual versão do herói grava (`GoldRescue`).
- [x] Dissolver com saldo > 0 é recusado: "Saque o cofre antes de dissolver a guilda."
- [x] Conservação: depósitos, saques e quedas aleatórios mantêm Σ heróis + Σ cofres igual.

## Test Evidence

`Assets/Tests/EditMode/GuildVaultTests.cs`.

## Dev Notes (2026-12-02)

- Comandos: `GUILD DEPOSIT <ouro>` (qualquer membro), `GUILD WITHDRAW <ouro>` (líder, até `Guild.MaxWithdraw` = 50 000 000 e até o
  saldo), os dois perto do Hadrik e fora de troca/loja; `GUILD VAULT` mostra o saldo a qualquer membro.
- `Guild.VaultGold` (disponível) e `Guild.VaultReserved` (saques reservados, só em memória). O arquivo grava a soma: se o processo
  inteiro cair com um saque reservado, o ouro continua no cofre e o herói não o recebeu.
- Realm (`Realm.GuildVault.cs`): decisão por `(canal, OpId)` guardada até o `GuildGoldAck` do canal ou o `GoldRescue`; canal parado
  (`WorldStopped`) devolve ao cofre o saque reservado que ficou sem resgate. Mensagens em `GuildMessages.cs`.
- Canal (`GameServer.GuildVault.cs`): o herói com operação aberta não entra no `SaveTogether` (autosave, troca, `salvar`); a queda da
  conexão espera a resposta (`Session.CloseAfterGold`) e só então grava e solta a conta. As linhas seguintes da sessão já ficavam
  guardadas pelo pedido ao Realm (Decisão 17), então `SELECT`, troca e portal não acontecem no meio.
- `GameServer.SaveAllStopping()` (chamado pelo `RealmHost` ao parar o canal, por desligamento ou queda) manda o `GoldRescue` com as
  duas fotos e depois salva os outros. O `SaveAll()` comum (autosave, console) não manda resgate.
- `IGuildGoldStore`: o `WriterRepository` grava guilda e herói num `SaveBatch` só (uma transação; teste
  `WriterRepositoryTests.GuildVault_GuildAndHeroGoInOneTransaction`). Sem gravador, `RepoGuildGoldStore` grava um depois do outro.
- Desvios do ADR: o resgate só existe no caminho do `RealmHost` (o host do editor sem Realm grava direto, como antes); o saque não tem
  teto de ouro do herói porque o herói não tem teto hoje, então o `GuildGoldCancel` existe mas o canal não o usa.
- Sem Realm (servidor antigo e testes), o canal é o dono do cofre e faz tudo na hora, gravando guilda e herói juntos.
- Testes: `GuildVaultTests` (15, dois canais; conservação com 8 sementes de 150 operações, quedas de conexão e parada dos dois canais
  em pontos diferentes). Mutações conferidas: sem resgate (3 falham), save periódico do pendente (1), queda sem esperar (1), resgate
  gravando a foto errada (2 sementes), sem ack (1).
