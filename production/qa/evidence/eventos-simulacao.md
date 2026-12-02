# Simulação da Vigília, da Arena e dos chefes do roteiro

**Data**: 2026-12-02 · **Autor**: Claude (bloco autônomo) · **Ferramenta**: `Build/Sim` (servidor no próprio processo, sem rede, 30 Hz)

```
dotnet run -c Release --project Build/Sim -- vigil --heroes 12 --level 170 --skills
dotnet run -c Release --project Build/Sim -- arena --fighters 60
dotnet run -c Release --project Build/Sim -- boss --heroes 5 --skills
```

Os heróis são Guardiões-bot equipados como jogadores da faixa: arma e escudo do roteiro (tier 4 +7 até o nível 209, tier 5 +9 do
210 ao 299, tier 6 +11 do 300 em diante), conjunto do Soberano e asas, 35% dos pontos em VIT e 63% em FOR. A cada 0,5 s ganham
vida, mana e vigor cheios: a simulação mede o dano e o tempo do grupo e o tempo de tick, **não** a sobrevivência. Com `--skills`
usam o Ciclone de Aço (área) nas ondas e a Estocada Mortal no alvo único; sem ela, só o golpe básico.

## Vigília da Chama (números do GDD: Devorador com 240 000 de vida, evento de 600 s)

| Grupo | Resultado | Devorador apareceu |
|---|---|---|
| 6 heróis nível 160, skills | derrota por tempo (Pira cheia, Devorador vivo) | 212 s |
| 6 heróis nível 170, skills | derrota por tempo | 205 s |
| 12 heróis nível 160, skills | vitória em 372 s | 144 s |
| 12 heróis nível 170, skills | vitória em 328 s | 127 s |
| 24 heróis nível 170, skills | vitória em 179 s | 73 s |
| 6 heróis nível 240, skills | vitória em 275 s | 93 s |
| 12 heróis nível 170, só golpe básico | derrota por tempo (chama 84) | 300 s |
| 24 heróis nível 170, só golpe básico | vitória em 510 s | 280 s |

**Conclusão**: os números ficam. O grupo médio (10–12 heróis no começo da faixa) vence; o pequeno só vence no topo da faixa.

**Registro honesto**: a primeira rodada usou só golpe básico e levou a um ajuste (Devorador 180 000, evento 720 s). A rodada com
skills mostrou que o ajuste deixava 6 heróis nível 160 vencerem com a Pira cheia; o ajuste foi desfeito antes de ir para o PR.

**Achado**: quando todos os heróis correm atrás do monstro mais perto, sem guardar portão, metade das ondas passa mesmo com 40
heróis nível 260. A Vigília pede divisão nos três portões, como o GDD quer.

## Chefes do roteiro (5 heróis do nível do chefe, com skills)

| Chefe | Vida | Tempo para cair | Renasce em |
|---|---|---|---|
| Arquiconde de Ossário (158) | 160 000 | 62 s | 300 s |
| Rainha da Geada Eterna (198) | 280 000 | 115 s | 300 s |
| Tirano de Sal Rubro (248) | 490 000 | 150 s | 300 s |
| Afogador Ancestral (298) | 860 000 | 279 s | 300 s |
| Rei Partido (398) | 1 500 000 | 386 s | 300 s |

Só com golpe básico os tempos são 4 a 5 vezes maiores (Arquiconde 254 s; o Afogador e o Rei não caem em 15 min). Com skills, o
tempo sobe de faixa em faixa e fica perto do renascimento de 5 min no fim do roteiro: o chefe vale a disputa entre grupos sem ser
impossível para um grupo de 5. Nenhum número muda.

## Arena do Crepúsculo

| Lutadores (nível 200) | Duração das 3 rodadas | Tick médio | Tick p99 |
|---|---|---|---|
| 20 | 176 s | 0,46 ms | 2,60 ms |
| 60 | 167 s | 0,86 ms | 4,51 ms |

## Tempo de tick

O orçamento do tick é 33 ms (30 Hz, ADR-0014). O p99 ficou abaixo de 5 ms em todos os casos. Os máximos isolados (60 a 110 ms)
ficam nos 2 primeiros segundos da execução (compilação JIT e primeira alocação dos mapas). Depois deles o pior tick foi 21,6 ms
(Arena com 60 lutadores) e 17,8 ms (Vigília com 24 heróis usando skills em área), abaixo do orçamento.
