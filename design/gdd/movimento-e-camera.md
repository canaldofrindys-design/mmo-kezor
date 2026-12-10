# Movimento e câmera de mundo aberto — Design Document

> **Status**: Implementado (2026-12-10), falta ver no editor do Unity
> **Pedido**: Alex Lima, 2026-12-10: "remodelar toda parte do personagem, peso, caminhada... está muito lento... a câmera está
> muito travada e fixa, crie o efeito de câmera livre"
> **Depende de**: `maps-and-events.md` §3.2 (passo na vila), `sets-and-accessories.md` (velocidade da montaria), ADR-0002 (servidor autoritativo)

## 1. Overview
O herói corre mais rápido e com peso: arranca, freia na chegada e perde velocidade numa virada brusca, tudo decidido pelo
servidor. O corpo inclina na curva e na arrancada (só visual). A câmera alta e fixa virou uma câmera livre de mundo aberto:
orbita em volta do herói com o botão direito, inclina do quase rasante ao quase vertical, vai de por cima do ombro até bem
longe, não entra no chão e, com o herói andando, volta devagar para as costas dele.

## 2. Player Fantasy
Explorar um mundo grande: olhar o horizonte, girar para ver quem vem atrás, correr por campos abertos sem sensação de
lentidão, e sentir o corpo do herói (não um cursor deslizando).

## 3. Detailed Rules
### 3.1 Velocidade (servidor)
- Corrida a pé de todas as classes: **5,0 m/s** (era 5,5; foi a 6,8 e voltou para 5,0 em 2026-12-10: no mapa aberto parecia acelerado, perto do trote da vila fica natural). `ClassDefinition.BaseRunSpeed`.
- Na área segura, a pé: **trote de 4,4 m/s** (era caminhada de 2,2). `GameServer.TownWalkSpeed`. Montado, sem teto.
- Montaria, buffs, auras, Ascensão, raça e profissão multiplicam como antes (`Character.MoveSpeed`).

### 3.2 Peso do passo (servidor, `GameServer.HeroSpeed`)
- Arrancada: a velocidade sobe **22 m/s²** até o máximo (≈0,23 s para 5,0 m/s).
- Chegada: a velocidade fica abaixo de `√(2 × 26 × metros que faltam)`, nunca abaixo de 1,2 m/s.
- Virada de mais de 90° com o herói correndo: a velocidade cai para **55%** e volta a acelerar.
- Ficou um tick sem andar, ou foi levado para longe (portal, `/warp`, renascer): a próxima arrancada começa do zero.
- O cliente não decide nada disso: só mostra a posição do servidor.

### 3.3 Corpo (cliente, `EntityView`)
- Inclina até 9° para dentro da curva (pela velocidade de giro) e até 5° para a frente na arrancada e para trás na freada.
- Na vila o herói passa a trotar com o clipe de corrida (a mistura andar ↔ correr segue só a velocidade).
- Passada da corrida: o clipe `Run` tem velocidade natural de ~3,9 m/s (passada 2,90 m em 0,74 s). Acima disso a
  passada cresce (pernas e braços ampliam o giro) em vez de só acelerar o ciclo: fator = √(velocidade ÷ natural), no
  máximo 1,3. A 5,0 m/s a cadência sobe ~1,13× e o passo cobre ~3,3 m.
- Posição entre pacotes do servidor: interpolação em velocidade constante entre o último ponto e o novo, na duração
  medida entre pacotes (0,05–0,25 s); salto acima de 8 m teleporta. Sem o pulsar da aproximação exponencial.

### 3.4 Câmera livre (cliente, `IsoCamera`)
- Botão direito arrastando (mais de 6 px) ou botão do meio: gira (horizontal) e inclina (vertical). Clique direito sem
  arrastar continua usando a skill. Sobre um alvo, a skill sai no aperto, como antes.
- Setas (reconfiguráveis em Opções ▸ Teclas): giram 110°/s e inclinam 60°/s.
- Inclinação de 6° a 82°; padrão 34°. Zoom de 2,6 m a 40 m, em passos de 12% por clique da roda; padrão 13 m.
  De perto o foco sobe do peito para a altura do ombro.
- Não entra no chão: raio esférico na camada Ground (ou marcha pela altura do mapa). O terreno puxa a câmera na hora e,
  quando libera, ela volta em ~0,35 s.
- Volta para as costas: com o herói andando a mais de 2 m/s e sem mexer na câmera há 1,6 s, o giro vai até a direção do
  herói, no máximo 70°/s. Não dá meia-volta sozinha (herói vindo de frente para a câmera, mais de 150°). Desliga em
  Opções ▸ Câmera.
- Home: volta para trás do herói, inclinação e zoom padrão. Ângulo, inclinação e zoom ficam salvos.
- Campo de visão de 42° (era 35°) e plano de corte longe em 280 m.

## 4. Formulas
- `v(t+dt) = min(vMax, v(t) + 22·dt)`; na chegada `v ≤ max(1,2, √(52·d))`; virada > 90°: `v ← 0,55·v`.
- Distância saindo parado em `t` segundos (sem freio): `t ≤ vMax/22 → 11·t²`; senão `vMax·t − vMax²/44`
  (`GameServer.DistanceFromRest`). Com 5,0 m/s: 4,43 m em 1 s.

## 5. Edge Cases
- Clique de mover a cada 0,1 s segurando o botão: a velocidade continua (mesmo tick seguido); só a virada brusca freia.
- Perseguir alvo para atacar usa o mesmo passo (arranca e freia no alcance).
- Teleporte enquanto corre: arranca do zero no novo lugar.
- Botão direito apertado na interface e solto no mundo: não usa a skill.
- Câmera numa encosta íngreme: a distância encolhe até 1,56 m do foco no mínimo; nunca fica abaixo do chão + 0,45 m.

## 6. Dependencies
`maps-and-events.md` (o teto da vila mudou de 2,2 para 4,4 m/s), `sets-and-accessories.md` (base 5,0 m/s), `KeyMap`
(4 ações novas de câmera), shader `KezorLowPoly` (furo de visão continua valendo).

## 7. Tuning Knobs
| Valor | Onde | Padrão |
|---|---|---|
| Corrida a pé | `ClassDefinition.BaseRunSpeed` | 5,0 m/s |
| Trote na vila | `GameServer.TownWalkSpeed` | 4,4 m/s |
| Arrancada / freio | `GameServer.HeroAccel` / `HeroBrake` | 22 / 26 m/s² |
| Velocidade que sobra na virada | `GameServer.HeroTurnKeep` | 0,55 |
| Inclinação do corpo | `EntityView.MaxLeanSide` / `MaxLeanFwd` | 9° / 5° |
| Zoom | `IsoCamera.MinDistance` / `MaxDistance` / `DefaultDistance` | 2,6 / 40 / 13 m |
| Inclinação da câmera | `IsoCamera.MinPitch` / `MaxPitch` / `DefaultPitch` | 6° / 82° / 34° |
| Volta às costas | `IsoCamera.FollowRate` / `FollowDelay` | 70°/s / 1,6 s |

## 8. Acceptance Criteria
- [x] Saindo parado, o herói leva ~0,31 s para chegar à corrida cheia (`HeroMovementTests`).
- [x] Freia perto do destino e para nele (`HeroMovementTests`).
- [x] Meia-volta perde velocidade; curva leve não (`HeroMovementTests`).
- [x] Parado um tick, arranca do zero (`HeroMovementTests`).
- [x] Todas as classes correm a 5,0 m/s; na vila, no máximo 4,4 m/s a pé (`ClassCriteriaTests`, `MapCriteriaTests`).
- [ ] No Unity: arrastar o botão direito gira e inclina a câmera, e o clique direito sem arrastar usa a skill (captura em `production/qa/evidence/`).
- [ ] No Unity: a câmera não atravessa o chão numa encosta e volta para as costas do herói ao correr (captura).
