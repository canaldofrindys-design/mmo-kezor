# Mecânicas do Kezor x MU Online clássico

> **Decisão de 2026-12-10: classe única.** O jogo recomeça só com o **Guardião Rúnico**. Arcanista do Véu, Patrulheiro
> Selvagem, Lâmina Arcana, Comandante do Estandarte, Invocadora de Ecos e Punho de Brasa saíram do código com as skills,
> conjuntos, armas, asas de classe, profissões e ramos da Ascensão. O que este documento diz dessas classes fica como
> histórico e não vale para o jogo atual (`docs/DESIGN.md`, seção "Classe: só o Guardião Rúnico").

Levantamento feito para deixar as **regras e fórmulas** do Kezor iguais às do MU Online. Nomes, arte, sons e textos
continuam do Kezor. As fórmulas do MU foram conferidas no **OpenMU** (emulador de código aberto do MU, licença MIT),
que reproduz o servidor original. Onde o OpenMU não tem o número, está marcado como **a confirmar**.

Equivalência de classes usada em tudo abaixo:

| Kezor | Papel no MU |
|---|---|
| Guardião Rúnico | Dark Knight |
| Arcanista do Véu | Dark Wizard |
| Patrulheiro Selvagem | Fairy Elf |
| Lâmina Arcana | Magic Gladiator |
| Comandante do Estandarte | Dark Lord |
| Invocadora de Ecos | Summoner |
| Punho de Brasa | Rage Fighter |

Legenda: ✅ já era igual · ✏️ muda neste PR · ⏳ fica para depois (motivo na linha)

> **Estado em 2026-12-02** (conferido no código): todas as linhas ✏️ das seções 1 a 3 estão aplicadas: atributos e pontos por
> nível em `CharacterClass.cs`, vida, mana e AG pelas fórmulas do MU, recuperação a cada 3 s (`Character.ManaRecovery`), defesa
> final ÷ 2 e velocidade de ataque por classe. As colunas "hoje" abaixo descrevem o Kezor **antes** daquele PR. O Comando existe
> desde 2026-11-30 e tem efeito nos estandartes e nos requisitos desde 2026-12-02 (`design/gdd/classes-and-attributes.md` §3.4).

## 1. Atributos e pontos por nível

| Classe | FOR/AGI/VIT/ENE hoje | MU | Pontos por nível hoje → MU |
|---|---|---|---|
| Guardião | 28/20/25/10 ✅ | 28/20/25/10 | 5 → 5 ✅ |
| Arcanista | 18/18/15/30 ✅ | 18/18/15/30 | 5 → 5 ✅ |
| Patrulheiro | 22/25/20/15 ✅ | 22/25/20/15 | 5 → 5 ✅ |
| Lâmina Arcana | 24/20/20/22 ✏️ | 26/26/26/26 | 5 → **7** ✏️ |
| Comandante | 24/18/26/20 ✏️ | 26/20/20/15 (+25 de Comando) | 5 → **7** ✏️ |
| Invocadora | 15/18/18/32 ✏️ | 21/21/18/23 | 5 → 5 ✅ |
| Punho de Brasa | 26/27/22/10 ✏️ | 32/27/25/20 | 5 → **7** ✏️ |

✅ O atributo **Comando** do Dark Lord existe desde 2026-11-30 (só o Comandante); requisitos das skills e estandartes com Comando desde 2026-12-02.

## 2. Vida, mana e AG (Vigor)

Fórmula do MU: `valor = constante + por_nível × nível + por_atributo × atributo` (atributo total, com os pontos gastos).

| Classe | Vida | Mana | AG máximo |
|---|---|---|---|
| Guardião | 35 + 2·Nv + 3·VIT | 10 + 0,5·Nv + 1·ENE | ENE + 0,3·VIT + 0,2·AGI + 0,15·FOR |
| Arcanista | 30 + 1·Nv + 2·VIT | 2·Nv + 2·ENE | 0,2·ENE + 0,3·VIT + 0,4·AGI + 0,2·FOR |
| Patrulheiro | 39 + 1·Nv + 2·VIT | 6 + 1,5·Nv + 1,5·ENE | 0,2·ENE + 0,3·VIT + 0,2·AGI + 0,3·FOR |
| Lâmina Arcana | 57 + 1·Nv + 2·VIT | 7 + 1·Nv + 2·ENE | 0,15·ENE + 0,3·VIT + 0,25·AGI + 0,2·FOR |
| Comandante | 48,5 + 1,5·Nv + 2·VIT | 38 + 1·Nv + 1,5·(ENE−15) | 0,15·ENE + 0,1·VIT + 0,2·AGI + 0,3·FOR |
| Invocadora | 39 + 1·Nv + 2·VIT | 6 + 1,5·Nv + 1,7·ENE | 0,15·ENE + 0,3·VIT + 0,25·AGI + 0,2·FOR |
| Punho de Brasa | 57 + 1,3·Nv + 2·VIT | 7 + 1·Nv + 1,3·ENE | ENE + 0,3·VIT + 0,2·AGI + 0,15·FOR |

Hoje: as três primeiras classes estavam quase iguais (diferença de 1 a 2 pontos); as quatro novas tinham números próprios. ✏️
Hoje o Vigor máximo é 100 + AGI/10 para todos. ✏️
Gasto de AG: cada skill gasta o AG da skill equivalente do MU (a maioria das magias e as skills iniciais não gastam). Tabela na seção 10. ✅

**Recuperação** (MU): vida **não** volta sozinha (só poção, opção de item ou descansando); mana volta 3,7% do máximo a cada 3 s;
AG volta 2 por tique (+3 na zona segura) + 5% do máximo (Guardião) ou 3% (demais). Hoje o Kezor recupera 1% de vida/s (5% na vila)
e 3%/s de mana (8% na vila). ✏️ *(intervalo de 3 s do AG e da mana conferido no OpenMU em 2026-12-02: `Regeneration.Interval` = 3 s)*

## 3. Dano, defesa e taxas

| Classe | Dano físico mín ~ máx | Dano mágico | Defesa (AGI) | Taxa de ataque | Taxa de defesa |
|---|---|---|---|---|---|
| Guardião | FOR/6 ~ FOR/4 ✅ | — | AGI/3 | 5·Nv + 1,5·AGI + FOR/4 | AGI/3 |
| Arcanista | FOR/8 ~ FOR/4 ✅ | ENE/9 ~ ENE/4 ✅ | AGI/4 | igual | AGI/3 |
| Patrulheiro | FOR/14+AGI/7 ~ FOR/8+AGI/4 ✅ | — | **AGI/10** (hoje /6) | igual | **AGI/4** (hoje /3) |
| Lâmina Arcana | **FOR/6+ENE/12 ~ FOR/4+ENE/8** | ENE/9 ~ ENE/4 | **AGI/5** | igual | AGI/3 |
| Comandante | **FOR/7+ENE/14 ~ FOR/5+ENE/10** | — | **AGI/7** | **5·Nv + 2,5·AGI + FOR/6** | **AGI/7** |
| Invocadora | **(FOR+AGI)/7 ~ (FOR+AGI)/4** | ENE/9 ~ ENE/4 | AGI/3 | igual | **AGI/4** |
| Punho de Brasa | **FOR/7+VIT/15 ~ FOR/5+VIT/12** | — | **AGI/8** | **3·Nv + 1,25·AGI + FOR/6** | **AGI/10** |

**Defesa final** no MU = (defesa da AGI + defesa dos itens) ÷ 2. Hoje o Kezor não divide por 2. ✏️

**Velocidade de ataque** (MU): AGI/15 (Guardião, Lâmina), AGI/20 (Arcanista, Invocadora), AGI/50 (Patrulheiro), AGI/10 (Comandante),
AGI/9 (Punho), mais +7 da opção excelente. Hoje todos batem a cada 0,6 s (Punho 0,5 s). ✏️
*(O MU converte velocidade em animação no cliente, sem fórmula pública. O Kezor usa intervalo = 0,8 s × 50/(50+velocidade), mínimo 0,2 s: a confirmar.)*

## 4. Como um golpe é calculado

| Passo | Kezor hoje | MU |
|---|---|---|
| Chance de acerto | TA/(TA+TD), entre 5% e 95% | se TA > TD: 1 − TD/TA; senão 3% ✏️ |
| Dano da skill | % do dano + valor fixo | soma `dano` ~ `dano×1,5` ao dano base ✏️ |
| Golpe excelente | dano máx × 1,2 (10% da opção) ✅ | dano máx × 1,2 |
| Crítico | dano máx (5% da Sorte) ✅ | dano máx |
| Defesa | subtrai ✅ | subtrai |
| Alvo com TD maior que a TA do atacante (PvM) | nada | dano × 0,3 ✏️ |
| Dano mínimo | máx(1, nível/10) ✅ | máx(1, nível/10) |
| Asas | +% de dano e −% de dano recebido ✅ | igual |
| Multiplicador de skill da classe | não existe | Guardião 200% + ENE/10%, Lâmina 200%, Comandante 200% + ENE/20%, Punho 50% + ENE/10%, demais 100% ✏️ |
| Combo do Guardião | (FOR+AGI) × 1,5 | (FOR+AGI+ENE) ÷ 2 ✏️ |
| Escudo (SD) | segura dano de monstro e de jogador | só em **PvP**: 90% do golpe vai no SD e 10% na vida ✏️ |
| SD máximo | 20% da vida | 1,2·(FOR+AGI+VIT+ENE) + defesa + Nv²/30 ✏️ |
| Recarga do SD | em qualquer lugar, após 6 s | só na zona segura ✏️ |

## 5. Experiência e níveis

| | Kezor hoje | MU |
|---|---|---|
| Exp total para chegar ao nível N | por nível: 5·N²·(N+10)+100 | 10·(N+8)·(N−1)², e a partir do 256 soma 1000·(N−247)·(N−256)² ✏️ |
| Exp por monstro | valor fixo de cada monstro, cortado se você tem +10 níveis | (NvM+25)·NvM/3; se Nv > NvM+10, × (NvM+10)/Nv; monstro 65+ soma (NvM−64)·(NvM/4); depois sorteia de 100% a 150% ✏️ |
| Divisão no grupo | +15% por membro, divide por nível | base pela média de nível do grupo × membros × bônus do grupo, dividida por nível ✏️ |
| Nível máximo | 400 ✅ | 400 |
| Taxa do servidor | não existe | multiplicador do servidor (1x no oficial) ✏️ *(opção `ExperienceRate`)* |

Bônus de grupo: os valores do OpenMU são configuráveis. Uso os do MU clássico: grupo comum 2/3/4/5 membros = 160/180/200/220% e
grupo de classes todas diferentes (3+) = 230/270/300% da experiência de um monstro, divididos pelo nível de cada membro
(dois heróis do mesmo nível ganham 80% cada) *(a confirmar)*.

## 6. Itens e refino

| | Kezor hoje | MU |
|---|---|---|
| Runa da Aurora (Bless) | +0~+5 → +1, 100% ✅ | igual |
| Runa do Eclipse (Soul) | só de +6 a +8 | de **+0 a +8**, 50% (+25% com Sorte); falha: +7 e +8 voltam a +0, abaixo disso cai 1 nível ✏️ |
| Runa Vital (Life) | +4 por vez, 50%, falha tira a opção ✅ | igual |
| Refino +10~+15 (Chaos) | 60/55/50/45/40/35%, Sorte +20%, máx 75% | Sorte **+25%** ✏️ |
| Bônus por nível | +3 até +9, depois +4,+5…+9 ✅ | igual |
| Opções excelentes (armas) | 3 de 6 | + dano 2%, + velocidade de ataque 7, mana ao matar (mana/8) ✏️ |
| Opções excelentes (armaduras) | 3 de 6 | + mana máx 4%, reflete 5% do dano, +40% de zen ✏️ |
| Opções por item excelente | 1 garantida, 2ª a 0,1% (máx. 2) | igual ✅ |
| Chance de item excelente | 1% | 0,1% ✏️ |
| Opções do item que cai | Sorte 10%, Skill 30%, opção +1 a +2 | Sorte 25%, Skill 50%, opção +1 a +3; excelente cai +0 e com skill ✅ (aplicado em 2026-12-02, `design/balance/drops-mu.md`) |
| Asas nível 1/2/3 (dano / absorção) | 12/20/32% e 10/18/26% | 12/32/39% e 12/25/39% ✏️ *(por nível: dano +2% e Crepúsculo +1%, como no MU ✅; absorção +0,5% contra +2% do MU, porque aqui soma na redução de 80%)* |
| Poções | recuperam um valor fixo | % da vida/mana máx + bônus que diminui com o nível: pequena 10% + (100−Nv), média 20% + (150−Nv), grande 30% + (200−Nv) ✏️ |
| Ouro (zen) por monstro | sorteio até o máximo do monstro, sempre | exp ganha + 7, com 50% de chance ✅ (conferido no OpenMU em 2026-12-02) |

## 7. PK (matar jogadores)

| | Kezor hoje | MU |
|---|---|---|
| Estados | contador de infâmia, nome vermelho | 1 morte = aviso (laranja), 2 = assassino 1º grau (vermelho), 3+ = 2º grau ✏️ |
| Duração | para sempre | cada grau dura 3 h jogando; depois cai um grau ✏️ |
| Legítima defesa | não existe | quem foi atacado primeiro pode revidar sem virar PK ✏️ (60 s, conferido no OpenMU em 2026-12-02: `SelfDefensePlugIn`, 1 minuto) |
| Matar um assassino | dá infâmia | não dá ✏️ |
| Guerra de guilda | não dá infâmia ✅ | igual |
| Fundar e entrar em guilda | nível 100 no NPC, sem custo; entrar com nível 6 ✅ (OpenMU `TalkNpcAction`, `GuildRequestAction`) | igual |

⏳ Queda de itens ao morrer como assassino: o próprio OpenMU ainda não implementou; fica para depois com os números confirmados.

## 8. O que já estava igual ou fica como está

- **Reset (Renascimento)**: não existe no MU oficial, é regra de servidor privado. O do Kezor (nível 400, ouro, volta ao 1 com pontos
  bônus) é o modelo comum desses servidores. ✅
- **Movimento por clique** e **ataque contínuo ao clicar no monstro**: já funcionam como no MU. ✅
- **Desgaste**: arma gasta ao atacar, armadura ao apanhar, item com pouca durabilidade rende menos. ✅
- ⏳ **Classes liberadas por nível** (no MU a Lâmina e o Comandante só abrem com um herói nível 220/250): mudaria quem pode jogar hoje.
- ✅ **Skills**: sistema do MU completo na seção 10 (aprender com orbe/pergaminho, skill de arma, mana e AG por skill, atalhos 1–0).

## 9. O que muda para quem já joga

- Os heróis salvos continuam com os atributos que já tinham. Os pontos por nível novos valem dos próximos níveis em diante,
  e o renascimento volta aos atributos iniciais novos.
- A experiência guardada dentro do nível continua; como a tabela mudou, o herói pode subir de nível no próximo monstro.
- As classes deixam de ser equilibradas entre si pelo Kezor: como no MU, umas batem mais forte que outras em cada fase.
- A taxa de experiência do servidor começa em 1x, como no MU oficial. Para testar mais rápido, mude `ExperienceRate` nas opções do servidor.

## 10. Skills

Regras do MU (conferidas no OpenMU: `SkillsInitializer`, `Orbs`, `Scrolls` e `OrbRequirements` da Season 6):

| Regra | Como ficou no Kezor |
|---|---|
| De onde vem a skill | **Da classe** (já nasce sabendo), **orbe/pergaminho** (usa o item na mochila; o item some e a skill fica para sempre) ou **arma/escudo com a opção Skill** (só enquanto equipado) |
| Requisitos | Os do orbe/pergaminho do MU: nível, força, agilidade e energia (atributos totais). Valem para aprender e para usar: depois do renascimento a skill continua aprendida, mas só volta a sair quando o herói cumprir os requisitos de novo |
| Energia pedida pelo pergaminho | `20 + 4 × nível de drop × fator / 100` (MU). Ex.: Centelha Rubra (drop 5) pede 40; Chuva de Brasas (drop 35) pede 160 |
| Onde consegue o item | Cai de monstros a partir do nível de drop do orbe (1,5% por monstro, chefe 30%). Os de drop até nível 20 a **Mercadora Tália** vende, pelo preço do MU (como as lojas de Lorencia/Noria) |
| Skill da arma | Espada e manoplas: Golpe Descendente · machado: Talho Ascendente · lança: Arremetida · escudo: Postura de Escudo · arco: Saraivada · Lâmina do Vórtice: Redemoinho do Vórtice. Cajados e tomos não têm skill (como no MU). A opção Skill só cai em itens que têm skill |
| Custo | Mana e AG próprios de cada skill (os do MU). Sem mana ou AG a skill não sai; o ataque básico nunca gasta |
| Dano | O "dano da skill" do MU soma de `dano` a `dano × 1,5` ao dano base e o total é multiplicado pela classe (seção 4). Skills de vários golpes dão um golpe inteiro por acerto (Punho: 4 × 50% = 200%) |
| Buffs do Patrulheiro | Casca do Bosque = 2 + ENE/8 de defesa e Fúria do Bosque = 3 + ENE/7 de dano, 60 s, para você e o grupo por perto (fórmulas do MU) |
| Recarga | Como no MU, as skills de ataque não têm recarga própria (só o intervalo do golpe, pela velocidade de ataque). Buffs, estandartes e ecos mantêm a recarga do Kezor |
| Atalhos | Teclas **1–9 e 0**. Na janela Personagem (C): mouse em cima da skill + **Ctrl + número** põe no atalho; clique escolhe como magia ativa; botão direito usa. Skill nova entra sozinha no primeiro atalho livre. Os atalhos ficam salvos no herói |
| Quem já jogava | Heróis salvos antes deste sistema ficam com todas as skills de orbe/pergaminho cujos requisitos já cumprem (ninguém perde o que usava) |

⏳ Ficam para depois: o atributo **Comando** do Comandante (o MU pede Comando em algumas skills dele), as skills de mestre (árvore do nível 400+ do MU)
e a cura do Patrulheiro (precisa de alvo aliado, que o Kezor ainda não tem).

Todas as skills (gerado do `SkillCatalog`; "dano 0" = só o dano base × multiplicador da classe, como as skills de arma do MU):

| Skill | Classe | Como consegue | MP | AG | Requisitos | Efeito | Equivalente no MU |
|---|---|---|---|---|---|---|---|
| Corte Rúnico | Guardião | da classe | 8 | — | — | dano 15 | Impale (aqui sem o nível 28: é a skill inicial) |
| Ciclone de Aço | Guardião | orbe (drop nv 47) | 10 | 10 | nível 80 | dano 0, área 3 | Twisting Slash |
| Estocada Mortal | Guardião | orbe (drop nv 72) | 15 | 12 | nível 160 | dano 70, área 1,5 | Death Stab |
| Fúria Rúnica | Guardião | orbe (drop nv 78) | 25 | 20 | nível 170 | dano 60, área 3,5 | Rageful Blow |
| Dardo Etéreo | Arcanista | da classe | 1 | — | — | magia dano 3 | Energy Ball |
| Centelha Rubra | Arcanista | pergaminho (drop nv 5, loja 300) | 3 | — | energia 40 | magia dano 8 | Fire Ball |
| Onda do Véu | Arcanista | pergaminho (drop nv 9, loja 1,100) | 5 | — | energia 56 | magia dano 14 | Power Wave |
| Raio do Véu | Arcanista | pergaminho (drop nv 13, loja 3,000) | 15 | — | energia 72 | magia dano 17 | Lightning |
| Queda de Astro | Arcanista | pergaminho (drop nv 21) | 12 | — | energia 104 | magia dano 21 | Meteorite |
| Chuva de Brasas | Arcanista | pergaminho (drop nv 35) | 50 | — | energia 160 | magia dano 25, área 3,5 | Flame |
| Tormenta Espiral | Arcanista | pergaminho (drop nv 40) | 60 | — | energia 180 | magia dano 35, área 3,5 | Twister |
| Espíritos do Véu | Arcanista | pergaminho (drop nv 50) | 90 | — | energia 220 | magia dano 45, área 4,5 | Evil Spirit |
| Fornalha do Véu | Arcanista | pergaminho (drop nv 60) | 160 | — | energia 260 | magia dano 120, área 4 | Hellfire |
| Disparo Perfurante | Patrulheiro | da classe | 5 | — | — | dano 10 | — (inicial do Kezor) |
| Saraivada | Patrulheiro | arma com Skill | 5 | — | — | dano 0, área 3 | Triple Shot (arco com Skill) |
| Cura | Patrulheiro | orbe (drop nv 8, loja 800) | 20 | — | energia 52 | vida 5+ENE/5 no aliado mais ferido do grupo a 6 m (ou em si) | Heal |
| Casca do Bosque | Patrulheiro | orbe (drop nv 13, loja 3,000) | 30 | — | energia 72 | +defesa 2+ENE/8 por 60s (grupo) | Greater Defense |
| Fúria do Bosque | Patrulheiro | orbe (drop nv 18, loja 7,000) | 40 | — | energia 92 | +dano fixo 3+ENE/7 por 60s (grupo) | Greater Damage |
| Flecha Trespassante | Patrulheiro | orbe (drop nv 64) | 7 | 9 | nível 130 | dano 70, área 2 | Penetration |
| Flecha de Geada | Patrulheiro | orbe (drop nv 81) | 10 | 12 | agilidade 646 | dano 105, lentidão 50% | Ice Arrow |
| Fio Encantado | Lâmina | da classe | 6 | — | — | híbrida dano 12 | — (inicial do Kezor) |
| Onda Arcana | Lâmina | da classe | 15 | — | — | híbrida dano 0, área 2,5 | Power Slash |
| Lâmina Ressonante | Lâmina | pergaminho (drop nv 10, loja 8,000) | 20 | 6 | nível 10 | +% dano 15 por 15s | — (Kezor) |
| Corte Estelar | Lâmina | pergaminho (drop nv 20, loja 30,000) | 20 | 15 | nível 20 | híbrida dano 75 | Spiral Slash |
| Maré de Lâminas | Lâmina | pergaminho (drop nv 60) | 15 | 20 | força 596 | híbrida dano 80, área 3,5 | Fire Slash |
| Eclipse da Lâmina | Lâmina | pergaminho (drop nv 100) | 20 | 25 | nível 220 | híbrida dano 140, lentidão 30% | Flame Strike |
| Estocada de Lança | Comandante | da classe | 10 | — | — | dano 10 | Force |
| Estandarte da Fúria | Comandante | pergaminho (drop nv 82) | 50 | 50 | energia 102 | estandarte | Increase Critical Damage (sem Comando) |
| Ordem: Investida! | Comandante | pergaminho (drop nv 74) | 25 | — | energia 79 | dano 100, área 1,5 | Fire Burst |
| Estandarte da Muralha | Comandante | pergaminho (drop nv 20, loja 30,000) | 25 | 6 | nível 20 | estandarte | — (Kezor) |
| Estandarte do Vento | Comandante | pergaminho (drop nv 40) | 25 | 6 | nível 40 | estandarte | — (Kezor) |
| Ordem: Cerco de Ferro | Comandante | pergaminho (drop nv 102) | 45 | 10 | energia 150 | dano 130, área 4, lentidão 25% | Fire Scream (sem Comando) |
| Sussurro do Eco | Invocadora | da classe | 4 | — | — | magia dano 8 | — (inicial do Kezor) |
| Eco Sombrio | Invocadora | pergaminho (drop nv 3, loja 150) | 40 | — | energia 45 (era 90 até 2026-12-02: só no nível ~19) | invocação | Summon (orbe do Elf) |
| Maldição do Peso | Invocadora | pergaminho (drop nv 25) | 38 | — | energia 120 | magia dano 10, lentidão 40% | Ice |
| Chaga Ecoante | Invocadora | pergaminho (drop nv 35) | 50 | — | energia 150 | magia dano 35, chaga 30%/s | Drain Life |
| Eco Luminoso | Invocadora | pergaminho (drop nv 30) | 70 | — | energia 170 | invocação | Summon (2º eco) |
| Coro dos Ecos | Invocadora | pergaminho (drop nv 80) | 110 | 10 | nível 80 · energia 99 | magia dano 65, área 4, chaga 20%/s | Requiem |
| Jab de Brasa | Punho | da classe | 9 | — | — | dano 0, 4 golpes | Killing Blow |
| Gancho Ígneo | Punho | da classe | 9 | — | — | dano 0, 2 golpes | Beast Uppercut |
| Passo da Chama | Punho | pergaminho (drop nv 10, loja 8,000) | 15 | 6 | nível 10 | +% velocidade 25 por 10s | — (Kezor) |
| Rajada de Punhos | Punho | pergaminho (drop nv 80) | 15 | 20 | nível 150 | dano 4, 4 golpes | Chain Drive |
| Coluna de Cinzas | Punho | pergaminho (drop nv 90) | 50 | 30 | nível 150 | dano 40, 4 golpes, área 2,5 | Dragon Roar |
| Fúria do Núcleo | Punho | pergaminho (drop nv 100) | 100 | 100 | nível 200 | dano 50 | Dragon Slasher |
| Golpe Descendente | Guardião, Lâmina, Comandante, Punho | arma com Skill | 9 | — | — | dano 0 | Falling Slash |
| Talho Ascendente | Guardião, Lâmina, Comandante | arma com Skill | 8 | — | — | dano 0 | Uppercut |
| Arremetida | Guardião, Lâmina, Comandante | arma com Skill | 9 | — | — | dano 0 | Lunge |
| Postura de Escudo | Guardião, Lâmina, Comandante | arma com Skill | 30 | — | — | +defesa 20 por 10s | Defense |
| Redemoinho do Vórtice | todas | arma com Skill | 10 | 10 | — | dano 20, área 3 | — (Kezor, Lâmina do Vórtice) |

Skills marcadas "Kezor" não têm equivalente no MU: mantêm os números do Kezor e gastam 6 de AG.
As skills de nível muito alto (160 a 220) seguem o MU: o Guardião, por exemplo, só ganha o Ciclone de Aço no nível 80.


### Efeitos visuais das skills

Cada skill tem um efeito próprio, feito em código (sem arte, textura ou som de terceiros): `SkillVfx.cs` é o motor
(partículas de brilho, rastros de lâmina, raios, projéteis com cauda, marcas no chão, luz e tremor de câmera) e
`SkillVfx.Recipes.cs` tem a receita de cada skill. O shader `Kezor/Fx` (Resources/Shaders/KezorFx.shader) desenha as
formas (brilho, rastro, anel, estrela, lasca, rachadura, círculo mágico, fumaça) direto da UV, e o Bloom faz o resto.

| Classe | Skill | Efeito |
|---|---|---|
| Guardião | Corte Rúnico | arco de runa em brasa e círculo rúnico no alvo |
| Guardião | Ciclone de Aço | giro duplo de aço e runa em volta do herói, poeira e faíscas |
| Guardião | Estocada Mortal | estocada que atravessa o alvo num feixe vermelho |
| Guardião | Fúria Rúnica | golpe no chão: rachadura, pedras voando, colunas de runa em volta, tremor |
| Arcanista | Dardo Etéreo | estrela violeta com cauda de purpurina |
| Arcanista | Centelha Rubra | bola de fogo que explode com fumaça |
| Arcanista | Onda do Véu | onda azul que corre rente ao chão e sobe no alvo |
| Arcanista | Raio do Véu | três raios que caem do céu, rachadura e clarão |
| Arcanista | Queda de Astro | rocha em brasa que despenca, explosão, pedras e tremor |
| Arcanista | Chuva de Brasas | círculo de fogo e doze brasas caindo na área |
| Arcanista | Tormenta Espiral | tornado de vento, poeira e pedras girando |
| Arcanista | Espíritos do Véu | dez espíritos que saem girando do Arcanista |
| Arcanista | Fornalha do Véu | anel de colunas de fogo e explosão no meio |
| Patrulheiro | Disparo Perfurante / Saraivada | flecha dourada; leque de cinco flechas |
| Patrulheiro | Flecha Trespassante | feixe verde que atravessa a fila |
| Patrulheiro | Flecha de Geada | flecha de gelo que estilhaça em cristais e névoa |
| Patrulheiro | Casca / Fúria do Bosque | folhas girando e casca verde; aura vermelha em labaredas |
| Lâmina Arcana | Fio Encantado / Onda Arcana | corte azul com estrelas; onda azul que se abre |
| Lâmina Arcana | Lâmina Ressonante | chama azul que envolve o herói |
| Lâmina Arcana | Corte Estelar | dois cortes cruzados, espiral e chuva de estrelas |
| Lâmina Arcana | Maré de Lâminas | redemoinho de lâminas em brasa |
| Lâmina Arcana | Eclipse da Lâmina | sombra que implode e um X violeta devastador |
| Comandante | Estocada de Lança / Investida | lança de luz dourada; estrela que explode |
| Comandante | Estandartes | coluna de luz do céu e círculo do tamanho da aura |
| Comandante | Cerco de Ferro | três ondas de choque e lanças de ferro saindo do chão |
| Invocador | Sussurro do Eco | espírito que serpenteia até o alvo |
| Invocador | Ecos (invocações) | portal girando ao lado do Invocador |
| Invocador | Maldição do Peso / Chaga Ecoante | cristais de gelo que prendem; gota venenosa que corrói (bolhas a cada tique) |
| Invocador | Coro dos Ecos | espíritos que vêm de todos os lados e estouram no centro |
| Punho de Brasa | Jab / Gancho / Rajada | fagulhas a cada soco, ganchos de fogo, corrente que explode no último |
| Punho de Brasa | Passo da Chama | chamas nos pés e anel de fogo |
| Punho de Brasa | Coluna de Cinzas | quatro colunas de fogo e cinza |
| Punho de Brasa | Fúria do Núcleo | o punho junta o calor e explode, com coluna de fogo e tremor |
| Armas | Golpe Descendente / Talho Ascendente / Arremetida | corte de cima, corte de baixo, avanço de aço |
| Armas | Postura de Escudo / Redemoinho do Vórtice | cúpula dourada; três espirais violeta que puxam tudo |
