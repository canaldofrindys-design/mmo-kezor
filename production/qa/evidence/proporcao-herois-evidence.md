# Evidência: proporção dos heróis no jogo (2026-12-01)

Mudança: `HeroProportion` (Core) + `HeroShape` (cliente), chamada em `Gear.Player` depois de esconder a pele coberta.
Testes automáticos: `HeroProportionTests` (5). Falta a captura no Unity (não consigo abrir o jogo daqui).

## O que conferir (Play, tela de seleção e Vale)
1. As 7 classes sem armadura: cabeça menor, braços e pernas afinando, nada descolado no pescoço, ombro, pulso ou tornozelo.
2. Um set completo em 2 classes (ex.: Rúnica no Guardião e no Arcanista): luva cobre o braço, bota cobre a perna, elmo senta na cabeça.
3. Andar, correr e atacar: nenhuma pele atravessando a armadura (as listas de `Resources/Equip/Hide` continuam valendo).
4. Arma e escudo continuam na mão.
5. Comparar com o original: `HeroShape.Settings = HeroProportion.Off` (ou o commit anterior).

Capturas: `production/qa/evidence/proporcao_antes.png` e `proporcao_depois.png`.
