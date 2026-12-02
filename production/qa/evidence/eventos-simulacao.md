# Simulação da Vigília da Chama e da Arena do Crepúsculo

**Data**: 2026-12-02 · **Autor**: Claude (bloco autônomo) · **Ferramenta**: `Build/Sim` (servidor no próprio processo, sem rede, 30 Hz)

```
dotnet run -c Release --project Build/Sim -- vigil --heroes 12 --level 170
dotnet run -c Release --project Build/Sim -- arena --fighters 60
```

Os heróis são bots simples (só golpe básico, vida cheia a cada 0,5 s), equipados como jogadores da faixa: arma e escudo do roteiro
(tier 4 +7 até o nível 219, tier 5 +9 a partir do 220), conjunto do Soberano e asas, 35% dos pontos em VIT e 63% em FOR. Mede o
dano e o tempo do grupo e o tempo de tick, não a sobrevivência nem o uso de skills.

## Vigília da Chama (depois do ajuste: Devorador com 180 000 de vida, evento de 720 s)

| Grupo | Resultado | Devorador apareceu | Tick médio | Tick p99 |
|---|---|---|---|---|
| 6 heróis nível 170 | derrota em 322 s (Pira apagada) | 300 s | 0,24 ms | 1,25 ms |
| 12 heróis nível 170 | vitória em 648 s, chama 84 | 300 s | 0,24 ms | 1,06 ms |
| 24 heróis nível 170 | vitória em 456 s, chama 84 | 280 s | 0,41 ms | 1,92 ms |
| 6 heróis nível 240 | vitória em 458 s, chama 84 | 300 s | 0,24 ms | 1,14 ms |
| 12 heróis nível 240 | vitória em 330 s, chama 88 | 250 s | 0,30 ms | 1,51 ms |

**Antes do ajuste** (240 000 de vida, 600 s): 12 heróis nível 170 perdiam por tempo com o Devorador em 88 000 de vida (37%).
O ajuste (`event-vigil.md`, Version History) deixa o grupo médio vencer com folga pequena.

Achado da simulação: quando os heróis correm todos atrás do monstro mais perto (sem guardar portão), metade das ondas passa
mesmo com 40 heróis nível 260. A Vigília pede divisão nos três portões, como o GDD quer ("o grupo se divide entre os três
portões").

## Arena do Crepúsculo

| Lutadores (nível 200) | Duração das 3 rodadas | Tick médio | Tick p99 |
|---|---|---|---|
| 20 | 176 s | 0,46 ms | 2,60 ms |
| 60 | 167 s | 0,88 ms | 4,64 ms |

## Tempo de tick

O orçamento do tick é 33 ms (30 Hz, ADR-0014). O p99 ficou abaixo de 5 ms em todos os casos. Os máximos isolados (60 a 110 ms)
ficam nos 2 primeiros segundos da execução (compilação JIT e primeira alocação dos mapas). Depois deles, o pior tick foi 13,3 ms
(Vigília com 24 heróis) e 14,0 ms (Arena com 60 lutadores).
