# Raças e Profissões — Design Document

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

**Status**: Implementado (Direção 2.0, `direcao-mundo-aberto.md` área 1)
**Data**: 2026-12-10
**Código**: `Core/Characters/Race.cs`, `Core/Characters/Profession.cs`, `Character.cs`, `GameServer.Profession.cs`
**Testes**: `Assets/Tests/EditMode/RaceProfessionTests.cs`

## Overview

Todo herói é **raça + classe + profissão**. A raça é escolhida na criação, limita as classes possíveis e dá um traço
permanente. A classe de base (as 7 de Kezor) é o ponto de partida. Nos níveis 20, 40 e 70 o herói troca de profissão
com o Mestre de Ofícios na vila: no 1º ofício escolhe um de dois caminhos, e nos seguintes avança no mesmo caminho.

## Player Fantasy

"Sou um Rochano Baluarte: o grupo se esconde atrás do meu escudo." O jogador se apresenta pelo papel, não por pontos.
Cada ofício é um marco que todo o servidor vê ("Fulano tornou-se Senhor da Ruína!").

## Detailed Rules

### 3.1 Raças

| Raça | Código | Atributos (FOR/AGI/VIT/ENE) | Traço | Classes |
|---|---|---|---|---|
| Humano | HUM | +2/+2/+2/+2 | +5% taxa de defesa | Guardião, Arcanista, Patrulheiro, Lâmina, Comandante |
| Silvano | SIL | 0/+4/0/+4 | +5% mana, +5% movimento | Patrulheiro, Arcanista, Invocadora |
| Umbral | UMB | +3/+3/−2/+4 | +5% crítico, −5% vida | Lâmina, Invocadora, Arcanista, Patrulheiro |
| Cinzano | CIN | +4/−2/+6/0 | +10% vida, −3% movimento | Guardião, Punho de Brasa, Comandante, Invocadora |
| Rochano | ROC | +3/0/+5/0 | +5% vida, +10% sucesso no crafting | Guardião, Punho de Brasa, Comandante |

- `CREATE <nome> <classe> [raça]`. Sem raça, o servidor dá a primeira raça da tabela que aceita a classe (`DefaultFor`).
- Par proibido (ex.: Rochano Arcanista) é recusado com mensagem.
- O bônus de atributos entra na criação e volta no renascimento; os percentuais valem sempre.

### 3.2 Saves antigos
Herói sem o campo `race` recebe a raça padrão da classe ao carregar; os atributos salvos não mudam. `race: "None"`
gravado (heróis de teste) continua sem raça. Profissão inexistente ou de outra classe vira classe de base.

### 3.3 Profissões

Id = (classe+1)·100 + caminho·10 + ofício. 2 caminhos × 3 ofícios × 7 classes = 42 profissões (lista em `Profession.cs`).

| Ofício | Nível | Custo (ouro) |
|---|---|---|
| 1º | 20 | 10.000 |
| 2º | 40 | 250.000 |
| 3º | 70 | 3.000.000 |

Comandos: `PROF INFO`, `PROF LIST` (`id;nome;ofício;nível;ouro;papel;pode|motivo` por escolha), `PROF CHANGE <id>` (só
na vila). A troca enche vida e mana e é anunciada a todos os canais.

## Formulas

- Bônus do ofício `t` = bônus base do caminho × `t` (vale só o do ofício atual; não acumula com o anterior).
- Vida = vida do MU × (1 + Ascensão%) × (1 + raça% + profissão%). Mana igual.
- Crítico += raça + profissão; dano% += profissão; defesa += defesa × profissão% (antes da metade final); taxa de defesa
  += taxa × raça%; velocidade de ataque += profissão; movimento × (1 + … + raça% + profissão%).
- Exemplo: Guardião Rochano nível 20, VIT 30: vida base 35 + 2·20 + 3·30 = 165 → ×1,05 (raça) = 173; virando Baluarte
  (+8%): 165 × 1,13 = 186.

## Edge Cases

- Profissão de outra classe, fora de ordem ou pulando ofício: recusada (`CanChange`).
- No 3º ofício `PROF LIST` responde "você já está no último ofício".
- Fora da vila: "fale com o Mestre de Ofícios na vila"; nível e ouro são conferidos antes de cobrar.
- Renascimento mantém a profissão (o ofício é conquista permanente).

## Dependencies

Classes e atributos (base), Combate (bônus nos status), Persistência (`race`, `prof` no JSON), Crafting (bônus do
Rochano), Interface (criação com raça, janela do personagem com ofícios).

## Tuning Knobs

| Botão | Onde | Faixa segura | Efeito |
|---|---|---|---|
| `TierLevels` | `ProfessionCatalog` | 15–30 / 35–50 / 60–80 | ritmo dos marcos |
| `TierCosts` | `ProfessionCatalog` | 5k–50k / 100k–1M / 1M–10M | dreno de ouro |
| Bônus de raça | `RaceDefinition` | ±10% | identidade da raça sem ditar a meta |
| Bônus base do caminho | `ProfessionCatalog` | 2–12% por ofício | força dos papéis |

## Acceptance Criteria

- [x] 5 raças jogáveis, todas as 7 classes jogáveis por pelo menos uma raça.
- [x] `CREATE Nome ARC ROC` é recusado; `CREATE Nome ARC SIL` cria um Silvano.
- [x] 42 profissões, 2 escolhas no 1º ofício, 1 nos seguintes; nível, ouro, caminho e classe conferidos.
- [x] `PROF CHANGE` fora da vila é recusado; dentro, cobra e muda.
- [x] Raça e profissão sobrevivem ao save; save antigo recebe a raça padrão.

## Proporção do corpo (visual)

Cada raça tem `BodyHeight` e `BodyWidth` em `RaceDefinition` (o cliente escala o modelo do herói; colisão e alcance não mudam):

| Raça | Altura | Largura |
|---|---|---|
| Humano | 1,00 | 1,00 |
| Silvano | 1,04 | 0,94 |
| Umbral | 1,00 | 0,96 |
| Cinzano | 1,08 | 1,10 |
| Rochano | 0,86 | 1,12 |

Teste: `RaceProfessionTests.BodyProportionsAreVisualOnlyAndReadable`.

## Traço visual da raça

Além da proporção, cada raça (menos o humano, que é a referência) tem uma peça na cabeça, presa ao osso `Head` como um elmo
(`Models.RaceTraits`, `Assets/Resources/Models/Equip/Raca_<Raça>.fbx`, fonte `Art/scripts/kezor_racas.py`). Ela só aparece com
a cabeça descoberta: com elmo equipado o traço não é montado, então nada atravessa o capacete. A amostra da tela de criação
mostra a raça escolhida (proporção e traço).

| Raça | Traço | Triângulos |
|---|---|---|
| Silvano | Orelhas longas de folha varridas para trás, diadema de ramo com três folhas | 2 774 |
| Umbral | Chifres curvos para trás com anéis de crescimento, orelhas curtas e pontudas | 864 |
| Cinzano | Crista de basalto com brasa, cristas de pedra sobre os olhos, linha de brasa na têmpora, argolas de pedra | 2 052 |
| Rochano | Barba em tufos com três tranças e contas de pedra, bigode, quartzo atrás das orelhas | 1 964 |

Puramente visual: não muda colisão, alcance nem atributos.
