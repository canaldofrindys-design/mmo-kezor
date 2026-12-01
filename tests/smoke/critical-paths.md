# Smoke Test: Critical Paths

**Purpose**: Run these 10-15 checks in under 15 minutes before any QA hand-off.
**Run via**: `/smoke-check` (which reads this file)
**Update**: Add new entries when new core systems are implemented.

## Core Stability (always run)

1. O cliente abre até a tela de login sem erro no Console (≤ 10 s na segunda execução, ADR-0007 Decisão 8)
2. "Servidor deste PC" sobe, a conta entra e um personagem chega à vila do Vale
3. Login, seleção de personagem e as janelas principais (inventário, personagem, opções) respondem a mouse e teclado sem travar
   (confere também o Input Manager antigo no Unity 6.6, ADR-0008)
4. Sair do Play e entrar de novo não duplica luz direcional, `Volume` nem `PanelSettings` (ADR-0007 Decisão 4, ADR-0017)

## Core Mechanic (update per sprint)

5. Clicar no chão move o herói; dentro da vila a pé ele anda no passo de vila (2,2 m/s)
6. Atacar um monstro fora da vila: número de dano aparece, o monstro morre, o drop cai e pode ser pego
7. Usar uma skill pelo atalho (1–0) gasta mana ou AG e respeita a recarga
8. Chat do mapa e da guilda chegam aos outros heróis (dois clientes no "Servidor deste PC")

## Data Integrity

9. Sair e entrar de novo: nível, experiência, mochila, equipamento e posição voltam iguais
10. Guardar um item e ouro no baú com um personagem e retirar com outro da mesma conta
11. Troca entre dois heróis: os dois lados ficam com o que foi combinado, e nada some se um desconectar no meio

## Performance

12. Vila à noite com 100 heróis de teste (`GM BOTS 100`) no PC de referência: sem queda visível de quadro (60 fps, ADR-0007 Decisão 8)
13. Sem crescimento de memória em 5 minutos de jogo na vila
