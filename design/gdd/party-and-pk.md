# Grupo, PvP e PK — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

> **Reverse-documented from implementation** — gerado por `/reverse-document` a partir de
> `Assets/Scripts/Core/Server/Party.cs`, `GameServer.cs`, `GameServer.Commands.cs` e `Assets/Scripts/Core/Characters/Character.cs` em 2026-11-29, no commit `3281ff2`.
> Isto registra o que o código **faz**. O que está marcado `INTENT UNKNOWN` foi inferido e não confirmado pelo autor.
> Onde este documento e o código discordarem, não assuma que o documento é o requisito.

---
**Status**: Reverse-Documented
**Source**: `Party.cs`, `GameServer.cs` (`OnMonsterKilled`, `CanAttackPlayer`, `OnPlayerKilled`), `GameServer.Commands.cs` (`PartyCmd`, `LeaveParty`), `Character.cs` (PK)
**Date**: 2026-11-29
**Verified By**: — (aguardando o autor)
**Implementation Status**: Implemented
**Systems**: 15 (Grupo e divisão de experiência) e 16 (PK e infâmia) do `systems-index.md`
**Direção 2.0**: o PK por graus (§3.5–3.7) foi substituído por karma — ver `pvp-e-karma.md`.
---

## Summary

Até 5 heróis formam um grupo que divide a experiência com bônus do MU clássico, divide o loot reservado e recebe os
buffs de grupo. Fora da vila, qualquer herói de nível 6 ou mais pode ser atacado por outro que não seja do seu grupo.
Matar um inocente sobe o grau de PK do assassino. Cada grau leva 3 horas de jogo online para cair.

> **Quick reference** — Layer: `Progression` (grupo) e `Gameplay` (PK) · Priority: `Vertical Slice` / `Alpha` · Key deps: `Classes e atributos`, `Monstros e drops`, `Mapas e eventos`, `Guildas`

## Overview

O grupo é o jeito mais rápido de subir: dois heróis juntos rendem 160% da experiência de um monstro, e um grupo de 3 ou
mais classes diferentes chega a 300%. O PvP é livre fora da vila, como no MU. O sistema de PK marca quem mata inocentes
com uma cor e um grau que todos veem no nome. O herói que mata um assassino não ganha PK.

## Player Fantasy

"Caço melhor com amigos, e todo mundo sabe quem é perigoso." O grupo misto é recompensado, o que empurra os jogadores
a montar times com classes diferentes. O nome vermelho com caveira (art bible, seção 4) avisa de longe quem é assassino.

## Detailed Design

### 3.1 Formar e desfazer o grupo

| Comando | Regra |
|---|---|
| `PARTY INVITE <nome>` | O alvo precisa estar online e fora de grupo. Quem convida precisa estar sem grupo ou ser o líder de um grupo com vaga. O convite chega ao alvo e substitui um convite anterior. |
| `PARTY ACCEPT` | Aceita o último convite. Se quem convidou saiu do jogo, o convite expirou. Se quem convidou não tinha grupo, o grupo nasce com ele como líder. |
| `PARTY LEAVE` | Sai do grupo. Se sobra só 1, o grupo acaba. Se o líder sai, o primeiro da lista vira líder. |
| Desconectar | Sai do grupo do mesmo jeito que `LEAVE` e apaga o convite pendente. |

- **Tamanho:** no máximo 5 membros (`Party.MaxMembers`).
- **Chat:** `/p texto` vai para todos os membros, em qualquer mapa.
- **Distância e mapa:** o convite não exige distância nem o mesmo mapa.
- **Interface:** o snapshot manda o id do grupo de cada herói, e o cliente desenha o nome em `#8fd0ff` com o ícone de elo.

### 3.2 O que o grupo compartilha

| Benefício | Quem recebe |
|---|---|
| Experiência | membros vivos, no mesmo mapa, a até 25 m do monstro (`ShareRange`), mais o dono da morte |
| Loot reservado | todo item que cai fica reservado ao dono e ao grupo dele (`OwnerPartyId`) por 30 s |
| Buffs de grupo | skills com `PartyBuff` atingem membros vivos no mesmo mapa dentro do raio da aura |
| Proteção | membros não podem atacar uns aos outros |

### 3.3 Divisão de experiência

1. O dono da morte é quem mais causou dano (`TopDamager`). Ele sempre entra na divisão, mesmo longe ou morto.
2. A experiência base usa a **média de nível** de quem recebe contra o nível do monstro (`BaseExpFor`, ver GDD de progressão).
3. A base é multiplicada pelo bônus do grupo (tabela abaixo), por um sorteio de 100% a 150% e pela taxa do servidor.
4. O total é dividido entre os membros **proporcionalmente ao nível** de cada um. Cada um recebe no mínimo 1.

| Membros que recebem | Grupo comum | Todas as classes diferentes (3+) |
|---|---|---|
| 1 | 100% | — |
| 2 | 160% | 160% |
| 3 | 180% | 230% |
| 4 | 200% | 270% |
| 5 | 220% | 300% |

### 3.4 Quem pode atacar quem (PvP)

`CanAttackPlayer` recusa o ataque, com mensagem, quando:
- o alvo é o próprio herói;
- o alvo está em outro mapa;
- o atacante **ou** o alvo está na área segura da vila;
- os dois estão no mesmo grupo;
- os dois estão na mesma guilda (desde 2026-11-29, "não pode atacar a sua guilda");
- o alvo é de nível menor que 6 ("jogadores abaixo do nível 6 são protegidos").

**Regra única de permissão de ataque (revisão cruzada de 2026-11-29).** Este GDD é o dono da regra. Ela vale para ataque
direto e para cada alvo atingido por skill em área, em todos os mapas, inclusive no cerco. A ordem das checagens é:
1. mesmo herói, outro mapa ou herói caído: recusa;
2. atacante ou alvo na área segura da vila: recusa;
3. mesma guilda ou guildas aliadas (`guilds-and-war.md` §3.6): recusa, **sem exceção** (nem com Ctrl, nem no cerco).
   Mesmo grupo: recusa, exceto dentro da Fortaleza durante a batalha, onde só guilda e aliança protegem
   (`castle-siege.md`, Edge Cases);
4. alvo abaixo do nível 6: recusa;
5. o resto é permitido. Além da exceção de grupo do passo 3, o cerco só tira o PK do abate (§3.5). Dentro da Fortaleza
   durante a batalha, buffs de grupo só atingem membros do mesmo lado.

A proteção de aliança está no código (`DefaultPvpRules.CanAttack`: "não pode atacar uma guilda aliada"). Hoje as skills em área só atingem
monstros como alvos secundários (`combat-and-skills.md`). Quando passarem a atingir heróis, cada herói passa por esta regra.

Fora desses casos, o PvP é livre em todos os mapas. Atacar desmonta o atacante. Cada golpe que acerta registra o par
(atacante, vítima) com a hora, para a legítima defesa.

### 3.5 Graus de PK

| Infâmia | Grau | Nome (cores da art bible, seção 4) | Matá-lo dá PK? |
|---|---|---|---|
| 0 | normal | `#efe6d4` | sim |
| 1 | aviso | `#ff6a5a`, caveira | sim |
| 2 | assassino 1º grau | `#c8261c`, caveira dupla | não |
| 3 | assassino 2º grau | `#c8261c`, caveira dupla | não |

**Ao matar um herói**, o assassino sobe um grau, exceto se:
- a morte foi de uma guerra de guildas ativa entre os dois (conta ponto na guerra);
- a morte foi no cerco, entre lados diferentes (cada aliança é um lado, `castle-siege.md` §3.4), dentro da Fortaleza
  durante a batalha (`castle-siege.md` §3.6);
- a vítima já era assassina (infâmia 2+);
- foi legítima defesa: a vítima tinha acertado o assassino nos 60 s anteriores.

**Tempo:**
- Subir de grau (até o 3º) recomeça o tempo com pelo menos 3 h.
- No 3º grau, cada nova morte soma mais 3 h.
- O tempo só corre com o herói online. Quando chega a zero, o herói cai um grau e o próximo grau ganha mais 3 h.
- Infâmia e tempo restante são salvos no personagem.

**Anúncio:** toda morte em PvP sai para o servidor inteiro ("X derrotou Y em combate!").

### 3.6 O que o PK **não** faz hoje

O grau de PK hoje é só uma marca. No código atual o assassino:
- não perde itens ao morrer;
- não perde experiência;
- não tem preço diferente na loja;
- não é atacado pelas sentinelas;
- não tem restrição de `/warp`, portal ou vila.

A morte de qualquer herói só o leva de volta à Fonte (ver `maps-and-events.md` §3.6).

### 3.7 Decisões de 2026-11-29 (Alex Lima) e proposta de valores

Os valores marcados como "proposta" são do Claude e podem ser ajustados.

**Convite de grupo vence em 30 s.** Já aplicado no código: `PartyInviteSeconds = 30`. Um `PARTY ACCEPT` depois disso
responde "convite expirado". Há teste em `ServerTests.PartyInviteExpiresAfter30Seconds`.

**Morte comum não custa nada.** Fica como está: nem experiência nem ouro.

**PK tem viagem restrita.** Implementado em 2026-12-02 (`GameServer.Warp`, teste `PkPenaltyTests.PkHero_CannotWarp_ButInnocentCan`):
- Herói com PK (grau 1 ou mais) não usa `/warp`. A resposta é "assassinos não podem usar o teleporte".
- Os portais continuam abertos, para o PK não ficar preso num mapa.

**PK pode perder item ao morrer.** Implementado em 2026-12-02 (`PkPenalty`, `IPvpRules.CanLoseItem`, testes em `PkPenaltyTests`):
- Ao morrer, um herói com PK tem chance de deixar cair **um** item no chão:
  - grau 1: 10%;
  - grau 2: 25%;
  - grau 3: 50%.
- O item é sorteado entre o inventário e o equipamento. Itens vinculados não caem.
- O item cai sem dono, sem a reserva de 30 s, e some aos 90 s como qualquer item no chão.
- A morte por guerra de guildas não faz o PK perder item, nem a morte no cerco dentro da Fortaleza durante a batalha.
- A queda vale para qualquer morte do PK, para monstro ou para jogador.
- O item cai no lugar onde o herói morreu, antes de ele ser levado à vila.
- "Vinculado" é o item com `Bound` (`items-and-forge.md`).
- Bloqueio de `/warp`: as regras de viagem ficam em `maps-and-events.md` §3.4.

Loja mais cara e guardas atacando ficam de fora.

## Formulas

| Fórmula | Expressão |
|---|---|
| Experiência do grupo | `pool = BaseExpFor(ΣNv / n, NvM) × ExpPercent(n, classesDiferentes) / 100 × (1 + rand(0..0,5)) × ExperienceRate` |
| Parte de cada membro | `max(1, pool × Nv_membro / ΣNv)` |
| Classes diferentes | `n ≥ 3` e nenhuma classe repetida entre quem recebe |
| Grau de PK | `min(Infamy, 3)` |
| Assassino | `Infamy ≥ 2` |
| Legítima defesa | `agora − último acerto da vítima no assassino ≤ 60 s` |
| Tempo de PK | `PkStageSeconds = 3 × 3600` s por grau, só online |

**Exemplo:** um Guardião 50 e um Arcanista 30 matam um monstro de nível 40. A média é 40. O pool é `BaseExpFor(40, 40) × 1,6`.
O Guardião leva 50/80 = 62,5% e o Arcanista 37,5%.

## Edge Cases

- **Dono morto ou longe:** o dono da morte sempre recebe a parte dele, mesmo morto ou a mais de 25 m. Os outros membros só recebem se estiverem perto e vivos.
- **Dono saiu do jogo:** se o maior dano saiu, quem deu o último golpe vira o dono.
- **Convite sobrescrito:** um segundo convite apaga o primeiro sem avisar quem convidou antes. O prazo de 30 s recomeça.
- **Média de nível no grupo:** um herói de nível baixo puxa a média para baixo. Isso pode tirar a penalidade de nível alto da base (`playerLevel > NvM + 10`), e o herói alto ainda leva a maior parte pelo nível. `[inferred]` É o comportamento do MU clássico.
- **Ataque de dentro da vila:** é recusado mesmo com o alvo fora. Atacar alguém que está na vila também é recusado.
- **Golpe em área:** hoje o golpe em área só atinge monstros além do alvo escolhido. Se passar a atingir heróis, cada um passa pela regra única da §3.4.
- **PK offline:** o tempo não corre. Um PK que joga pouco carrega a marca por muitos dias.
- **Legítima defesa só vale num sentido:** se A ataca B e B mata A, B não ganha PK. Se A mata B, A ganha.

## Dependencies

| Sistema | Direção | Interface |
|---|---|---|
| Classes e atributos (1) | este depende | nível e classe dos membros |
| Progressão e experiência (4) | este depende | `BaseExpFor`, `GainExperience`, Ascensão |
| Monstros e drops (11, 12) | este depende | `TopDamager`, `OwnerPartyId` do item no chão |
| Mapas e eventos (13, 14) | este depende | área segura, morte e renascer |
| Combate e skills (2) | este fornece | buffs de grupo (`PartyBuff`), regra única de ataque |
| Cerco ao castelo (29) | depende deste | regra de ataque; o cerco tira o PK do abate entre lados |
| Mapas e eventos (13) | depende deste | PK sem `/warp` |
| Guildas e guerra (18) | este depende | `CountWarKill` |
| Persistência (21) | este fornece | `infamy` e `pksec` no arquivo do personagem |
| HUD (23) | depende deste | id do grupo e infâmia no snapshot, cor do nome |

## Tuning Knobs

| Parâmetro | Atual | Origem | Efeito |
|---|---|---|---|
| `Party.MaxMembers` | 5 | MU | tamanho do grupo |
| `Party.ShareRange` | 25 m | Kezor | distância para dividir experiência |
| `ExpPercent` | 160/180/200/220, misto 230/270/300 | MU clássico | bônus do grupo |
| Nível de proteção PvP | 6 | MU | iniciantes a salvo |
| `SelfDefenseSeconds` | 60 s | MU | janela da legítima defesa |
| `PkStageSeconds` | 3 h por grau | Kezor `[inferred]` | quanto a marca dura |
| Graus de PK | 0–3 | MU | quantos níveis de assassino |

## Acceptance Criteria

**Verified (lido no código atual):**
- ✅ Grupo aceita no máximo 5 e só o líder convida.
- ✅ Sair com 2 membros desfaz o grupo; o líder que sai passa a liderança.
- ✅ Bônus de 160% a 300% conforme a tabela.
- ✅ Membros do grupo pegam o item reservado.
- ✅ PvP recusado na vila, no mesmo grupo e contra nível menor que 6.
- ✅ Matar inocente sobe 1 grau; matar assassino, legítima defesa e guerra não sobem.
- ✅ O grau cai após 3 h online e fica salvo.

**Unclear**:
- ✅ DECIDIDO e implementado (2026-12-02): o PK não usa `/warp` e tem chance de perder item ao morrer (seção 3.7).
- ✅ DECIDIDO: a morte comum não custa nada.
- ✅ DECIDIDO e aplicado: o convite vence em 30 s.

---

**Definition of Done**:
- [x] Autor decide as punições do PK e da morte comum.
- [ ] Autor confirma as chances de 10/25/50% e o bloqueio de `/warp` para grau 1+.
- [x] Código: bloqueio de `/warp` e perda de item do PK, com testes (`PkPenaltyTests`, 2026-12-02).
- [x] Teste da divisão de experiência com 3 classes diferentes: `PartyExpTests.ThreeDifferentClasses_Get230Percent_SplitByLevel` (falha sem o bônus de classes ou com divisão igual).
- [x] Teste da legítima defesa (60 s): `MuMechanicsTests.SelfDefenseAndKillingMurderersGiveNoPk` e `SelfDefense_ExpiresAfter60Seconds_AndTheRevengeKillGivesPk` (este falha com o prazo maior).

---

## Open Questions and Follow-Up Work

Respondidas por Alex Lima em 2026-11-29:
1. ~~Punição do PK?~~ Viagem restrita e chance de cair item. Proposta na seção 3.7.
2. ~~Morte comum custa?~~ Não custa nada.
3. ~~Convite expira?~~ Sim, em 30 s. Aplicado.

## Version History

| Date | Author | Changes |
|------|--------|---------|
| 2026-11-29 | Claude (reverse-doc) | Documentação inicial a partir do código |
| 2026-11-29 | Claude | Decisões: punição do PK, morte comum, convite de 30 s (seção 3.7) |
| 2026-11-29 | Claude | Revisão cruzada: regra única de ataque (§3.4), exceções do cerco, onde o item do PK cai |
| 2026-11-29 | Claude | 2ª revisão: PK entre lados diferentes (lado = aliança), grupo não protege na Fortaleza |
| 2026-11-29 | Claude | 3ª revisão: exceção de grupo e buffs de grupo no cerco |

*This document was generated by `/reverse-document design Assets/Scripts/Core/Server/Party.cs`*
