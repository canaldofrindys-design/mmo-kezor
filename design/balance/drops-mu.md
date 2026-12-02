# Drops: Kezor x MU (regras do OpenMU)

> **Pendência fechada**: `monsters-and-drops.md` Q1 ("Seguir o MU", Alex Lima, 2026-11-29). Feito por Claude no bloco autônomo de
> 2026-12-02. Fonte: o código do OpenMU (servidor de MU em C#, licença MIT), arquivos `src/GameLogic/DefaultDropGenerator.cs` e
> `src/Persistence/Initialization/GameConfigurationInitializerBase.cs`, lidos em 2026-12-02. Só regras e números; nenhum texto, nome
> ou arte.

## Comparação

| Regra | MU (OpenMU) | Kezor antes | Kezor agora |
|---|---|---|---|
| Ouro por morte | 50%, experiência ganha + 7 | 50%, experiência + 7 | igual |
| Item por morte | grupo "item aleatório" 30% (inclui poções e outros consumíveis) | equipamento 12% + poção 9% + pena 4% + livro 1,5% + joia 1,2% ≈ 28% | igual (a soma já bate) |
| Ouro e item na mesma morte | não: um sorteio escolhe um grupo | sim: sorteios independentes | igual (ver "Diferenças que ficam") |
| Sorte | 25% (`AddChance` 0,25) | 10% | **25%** |
| Skill | 50% (`SkillDropChancePercent`), só item que tem skill | 30% | **50%** |
| Opção adicional | 25%, nível 1 a 3 (`MaximumItemOptionLevelDrop` 3) | 25%, nível 1 a 2 | **25%, nível 1 a 3** (+4 a +12) |
| Excelente | grupo de 0,01% por morte; item sem refino e sempre com skill | 0,1% dos itens (≈ 0,012% por morte), com o refino e a skill do sorteio | **0,1% dos itens, +0 e com a skill da arma** |
| Opções do excelente | 1 garantida, 2ª a 0,1% (`AddChance` 0,001, máx. 2) | igual (era 20%, corrigido) | igual |
| Refino do item que cai | `(nível do monstro − nível de drop) / 3`, com a janela de 12 níveis isso dá +0 a +3 | +0 a +min(nível/10, 6), sorteado | igual (ver abaixo) |
| Itens que podem cair | nível de drop entre o do monstro − 11 e o do monstro | qualquer um com nível de drop até o do monstro + 5 | igual (ver abaixo) |
| Joias (runas) | grupo de 0,1% por morte | 2,5% por morte | igual (ver abaixo) |

## Diferenças que ficam (decisão de Alex)

1. **Janela de itens.** O MU só deixa cair itens até 12 níveis abaixo do monstro, porque as tabelas do MU têm item em quase todo
   nível. As do Kezor têm buracos grandes: depois do 65 os conjuntos param, e as armas do roteiro estão no 140, 210 e 310. Com a
   janela do MU, um monstro de nível 330 da Cidadela não teria nenhum item para deixar cair, e um de nível 100 da Escarpa também
   não. Recomendação: manter a regra do Kezor até as tabelas ficarem densas (armaduras do 120+, `items-high-tier.md` Q1); aí a
   janela do MU e o refino `(diferença)/3` entram juntos, porque um depende do outro.
2. **Runas a 0,1%.** No OpenMU, o grupo de joias tem 0,1% por morte. O Kezor dá 2,5%, e o código chama isso de "1 = MU" desde a
   Vertical Slice. Trocar para 0,1% deixaria o refino 25 vezes mais caro em mortes: pelo `design/balance/custo-de-refino.md`, as
   runas já são quase todo o custo do +15. Recomendação: manter 2,5% e decidir no playtest, junto com a taxa do servidor
   (`horas-por-faixa.md` recomenda 10× de experiência no lançamento).
3. **Ouro ou item.** No MU uma morte dá ouro **ou** item; aqui pode dar os dois. Juntar os sorteios mudaria todos os testes com
   semente e não muda a média de ouro nem de itens por morte. Recomendação: manter.

## O que muda para o jogador

- Itens com sorte ficam 2,5 vezes mais comuns. A sorte soma +25% na chance do refino (Runa do Eclipse e Forja Arcana, como no MU), então mais gente tenta o
  +15 com sorte; o custo de cada tentativa não muda (`custo-de-refino.md`).
- Metade das armas que podem ter skill cai com ela (antes 30%).
- A opção adicional pode cair em +12 (antes no máximo +8). O teto de 28 pelo refino com Runa Vital não muda.
- O excelente cai +0, como no MU: o valor está nas opções, não no refino.

## Testes

`Assets/Tests/EditMode/DropRulesTests.cs`: 40 000 mortes do Lince da Geada dão sorte, skill e opção dentro de 3 pontos de 25%, 50%
e 25%, e a opção chega a 3; os excelentes do Soberano caem +0 e com a skill da arma. Os dois testes falham no código antigo.
