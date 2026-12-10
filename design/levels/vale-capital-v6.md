# Brasalume v6: a capital em terraços

Planta: `Assets/Scripts/Core/World/CityLayout.cs` (números) e `MapDefinition.AddCity` (prédios, adereços e NPCs).
Cliente: `WorldBuilder.City.cs` (muros de arrimo, escadarias, portões, farol). Prévia do blockout: `/mnt/project-files/mapa-v6/blockout-capital.png` no projeto.

## Por que mudou
A capital v5 tinha muitos prédios e nenhuma direção: o jogador não sabia para onde olhar nem para onde ir. A v6 parte de três regras:
1. **Um marco visível de longe.** O Farol da Brasa fica no ponto mais alto da cidade (16 m de terraço + ~41 m até a brasa). De qualquer campo do Vale dá para achar a cidade por ele.
2. **Ruas que levam a algum lugar.** Cada portão desemboca numa rua que vai para a escadaria; a escadaria sobe para a Praça; a escadaria estreita sobe para o Farol.
3. **Paradas.** Cada terraço tem uma função: chegar (baixo), negociar (Praça), se reunir e olhar (alto).

## Os três terraços (coordenadas relativas à Fonte, metros)
| Terraço | Altura | Faixa em z | Largura | O que tem |
|---|---|---|---|---|
| Baixo (chegada) | 3 | −58 a −22 | ±60 | portões sul, leste e oeste; estábulo, casas; Orvo, Caio, Mírian, Doran |
| Praça | 8 | −22 a 22 | ±60 | Fonte (raio 17,5 de praça); loja, forja, câmbio, taverna, ofícios; Tália, Bram, Oriel, Ilsa, Rosa |
| Alto (Farol) | 16 | 22 a 58 | ±36 | Farol (base 12 × 12 em z = 44), guilda, capela, mirante; Hadrik, Varek, Vesna, Belmiro |

- Escadaria 1: meia largura 5 m, de z = −34 até a borda −22. Escadaria 2: meia largura 3,5 m, de z = 10 até a borda 22.
- Portões laterais em z = −40, com rampas de 15 m do chão do Vale até o terraço baixo.
- A estrada do Vale faz uma curva para entrar pelos portões laterais; a estrada norte–sul só existe fora da cidade.

## Critérios de aceite (testes)
- `MapTests.CapitalV6TerracesAreCoherent`: alturas, portões, muros, vãos das escadarias, prédios longe de muros, ruas e uns dos outros.
- `MapTests.CapitalV6IsNavigable`: cada NPC tem lugar para conversar e caminho até ele; há caminho de cada portão e até o mirante.
- `ServerTests.EveryGateLeadsToTheFountain`: um herói sai de fora de cada portão e chega à Fonte sem travar.

## Pendente
- Ver rodando no Unity (luzes, escala das escadarias, câmera nos degraus).
