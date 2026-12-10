# Architecture Traceability Index
Last Updated: 2026-11-30
Engine: Unity 6.6 (6000.6.7f1), URP 17.6

## Coverage Summary
- Total requirements: 97
- Covered: 96 (99%) por ADR **Accepted** (aceites de 2026-11-30)
- Partial: 0
- Gaps: 1

O ADR-0005 está Superseded e não cobre nada; os ADR-0003, 0004 e 0006 valem na parte que não foi substituída.

## Full Matrix
| Requirement ID | GDD | Sistema | Requisito | ADR Coverage | Status |
|---|---|---|---|---|---|
| TR-classes-001 | classes-and-attributes | Classes | 7 classes com definição estática (ClassDefinition: atributos iniciais, pontos por nível, constantes, alcance, movimento) lida por servidor e cliente | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-classes-002 | classes-and-attributes | Classes | Vida, mana, AG e SD recalculados (truncados) a partir de atributos, nível, itens e Ascensão; não salvos | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-classes-003 | classes-and-attributes | Classes | Classe, atributos (incluindo o Comando do Comandante) e pontos livres persistem no personagem | ADR-0011 | ✅ |
| TR-classes-004 | classes-and-attributes | Classes | Distribuição de pontos só pelo servidor (comando validado); não existe comando para tirar pontos | ADR-0002, ADR-0004 | ✅ |
| TR-classes-005 | classes-and-attributes | Classes | 5º atributo Comando só para o Comandante (inicial 25, máx. 32 767, volta a 25 no renascimento) no modelo, no comando de pontos e na janela Personagem | ADR-0001, ADR-0002, ADR-0003, ADR-0011 | ✅ |
| TR-classes-006 | classes-and-attributes | Vitais | Ticks de vitais no servidor: mana e AG a cada 3 s; SD 10%/s só na área segura após 6 s sem apanhar; fim de combate após 5 s | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-classes-007 | classes-and-attributes | Classes | Status de combate em camadas (atributos, itens, conjunto, asas, mascote, Ascensão, buffs), recalculados quando uma camada muda | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-combat-001 | combat-and-skills | Combate | Resolução de golpe no servidor (acerto TA/TD, dano físico/mágico/híbrido, crítico, excelente, defesa, absorção, SD) com RNG só do servidor (IRandom) | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-combat-002 | combat-and-skills | Combate | Catálogo de skills (48 + ataque básico) com custo de mana/AG, recarga, alcance, área, buffs, DoT, lentidão, invocação | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-combat-003 | combat-and-skills | Combate | HitType numerado no protocolo; valores novos sempre no fim | ADR-0004 | ✅ |
| TR-combat-004 | combat-and-skills | Combate | Skills aprendidas e atalhos (1–0, QWER) persistem; buffs e vitais não | ADR-0011 | ✅ |
| TR-combat-005 | combat-and-skills | Combate | Permissão de ataque herói × herói vem da regra única (party-and-pk §3.4); skill em área passa alvo por alvo, com o redutor do cerco | ADR-0001, ADR-0002, ADR-0003, ADR-0015 | ✅ |
| TR-combat-006 | combat-and-skills | Combate | Estruturas do cerco como alvos sem esquiva (TD = defesa) | ADR-0015 | ✅ |
| TR-combat-007 | combat-and-skills | Combate | Estado temporal por herói no servidor: intervalo de golpe max(0,2; 0,8·50/(50+vel)), recargas, janela de combo de 3 s, Fluxo de Brasa e fila de skills | ADR-0001, ADR-0002, ADR-0003, ADR-0014 | ✅ |
| TR-combat-008 | combat-and-skills | Combate | Ecos da Invocadora como entidades aliadas do servidor (A*, até 2, 30 s), sem ser alvo, escalando com o Power de quem invocou; abate e DoT creditados a ela | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-combat-009 | combat-and-skills | Combate | Auras e buffs de grupo por raio, um de cada tipo, o maior vence, sem somar | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-combat-010 | combat-and-skills | Combate | VFX de skill no cliente (SkillVfx, shader Kezor/Fx) disparados pelo id da skill e pelo HitType recebidos | ADR-0007 | ✅ |
| TR-progression-001 | progression | Progressão | Curva de experiência até 400, renascimento até 50, experiência parada no 400 antes do R = 50 | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-progression-002 | progression | Progressão | Árvore da Ascensão (3 ramos × 15 nós, ranks, 200 níveis, custo de reset) liberada no 400 com R = 50, permanente ao renascer, bônus aplicados no combate | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-progression-003 | progression | Progressão | Nível, experiência, renascimentos, pontos e Ascensão persistem | ADR-0011 | ✅ |
| TR-progression-004 | progression | Progressão | Taxa de experiência configurável por servidor (ExperienceRate, 1x padrão) | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-progression-005 | progression | Progressão | Personagem antigo carrega sob regras novas: tabela nova vale dali em diante, Ascensão antiga guardada sem ganho até R = 50 (save com versão) | ADR-0011 | ✅ |
| TR-progression-006 | progression | Progressão | Experiência em inteiro de 64 bits no Core, no protocolo e no save | ADR-0001, ADR-0002, ADR-0003, ADR-0004, ADR-0011 | ✅ |
| TR-items-001 | items-and-forge | Itens | Banco de itens estático (ItemDatabase) com tipo, slot, base, requisitos, durabilidade, nível de drop, classes, tamanho, tier, bônus de asas e vinculado (Bound) | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-items-002 | items-and-forge | Itens | Instância de item com nível 0–15, Sorte, Skill, opção 0–7, até 2 Ascendentes sem repetir, durabilidade e quantidade | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-items-003 | items-and-forge | Forja | Receitas da Forja (refino +10~+15, Vórtice, asas, asas de classe, Pedra da Vida) só na vila, chance e custo no servidor, sorteio no servidor; prévia sem efeito | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-items-004 | items-and-forge | Forja | Resultado da Forja e débito de ouro e itens acontecem juntos (sem estado parcial) | ADR-0002, ADR-0011 | ✅ |
| TR-items-005 | items-and-forge | Itens | Todos os campos do item persistem na mochila, equipamento ou baú | ADR-0011 | ✅ |
| TR-items-006 | items-and-forge | Itens | Brilho de refino e aura de Ascendente desenhados pelo cliente a partir dos campos do item | ADR-0007 | ✅ |
| TR-items-007 | items-and-forge | Runas | Runas (Aurora, Eclipse, Vital) aplicadas com sorteio do servidor; fora da faixa ou no máximo, recusa sem consumir | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-items-008 | items-and-forge | Itens | Status efetivo do item calculado dos campos e não salvo; durabilidade < 20% corta pela metade e 0 anula, e a mudança chega ao cliente | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-items-009 | items-and-forge | Itens | Item vinculado recusado em baú, troca, loja pessoal e queda do PK, por uma checagem única | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-monsters-001 | monsters-and-drops | Monstros | Monstros com máquina de estados (Parado, Vagando, Perseguindo, Voltando), coleira de 16 u e aggro; ao voltar, enche a vida e zera o dano | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-monsters-002 | monsters-and-drops | Monstros | A* sobre a grade de bloqueio do mapa, com área segura proibida | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-monsters-003 | monsters-and-drops | Monstros | Dano por herói guardado no monstro (TopDamager) para dono do drop e placares; se o maior saiu, vale o último golpe | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-monsters-004 | monsters-and-drops | Drops | Tabela de drops por dados e trocável (chances provisórias): itens, runas, poções, joias, ouro, garantidos de chefe e drops do cerco | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-monsters-005 | monsters-and-drops | Drops | Item no chão reservado ao dono e ao grupo por 30 s, some aos 90 s | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-monsters-006 | monsters-and-drops | Monstros | Nada de monstro ou chão persiste; tudo é recriado quando o servidor sobe | ADR-0011 | ✅ |
| TR-monsters-007 | monsters-and-drops | Drops | DropSystem com RNG injetável e semente fixa para testes EditMode determinísticos | ADR-0001, ADR-0002 | ✅ |
| TR-monsters-008 | monsters-and-drops | Monstros | Eventos de morte e recompensa (@EV DIE, GOLD, EXP) do servidor para o cliente | ADR-0004 | ✅ |
| TR-maps-001 | maps-and-events | Mapas | MapDefinition com obstáculos, bloqueio, área segura, portais, spawns e renascer, igual no servidor e no cliente | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-maps-002 | maps-and-events | Mapas | Uma Transfer para portal, /warp e morte (desmonta, limpa caminho, espera de 2 s, solta aggro); /warp confere nível, custo, 5 s após ataque, PK, e recusa o mapa 5 | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-maps-003 | maps-and-events | Mapas | AOI de 60 m: o cliente só recebe o que está perto | ADR-0004, ADR-0014 | ✅ |
| TR-maps-004 | maps-and-events | Eventos | Agenda por horário fixo (fuso de Brasília), aviso 30 s antes, sem Invasão no sábado 21:00, horário perdido não roda, testável com relógio falso | ADR-0013 | ✅ |
| TR-maps-005 | maps-and-events | Eventos | Placar de dano da Fenda (só online) e prêmio no inventário ou no chão (120/300 s) | ADR-0013 | ✅ |
| TR-maps-006 | maps-and-events | Mapas | Posição salva com LayoutVersion; posição dentro de parede vai para o ponto livre mais próximo | ADR-0011 | ✅ |
| TR-maps-007 | maps-and-events | Mapas | Posição de login conforme o mapa salvo, a hora e o acesso (mapa 5 → Fonte de Brasas); a instância some se o servidor reiniciar | ADR-0015 | ✅ |
| TR-maps-008 | maps-and-events | Eventos | Anúncio do servidor para todos os mapas e canais (evento, vitória, abate PvP) | ADR-0010 | ✅ |
| TR-maps-009 | maps-and-events | Mapas | Velocidade a pé limitada a 4,4 m/s (TownWalkSpeed; era 2,2 até 2026-12-10) na área segura, decidida pelo servidor | ADR-0002 | ✅ |
| TR-inventory-001 | inventory-and-vault | Inventário | Grade 8 × 8 por herói, item pela casa do canto, retangular sem rotação, pilhas, mover e trocar entre itens do mesmo tamanho | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-inventory-002 | inventory-and-vault | Baú | Baú 8 × 15 e até 2 000 000 000 de ouro por conta, compartilhado pelos personagens | ADR-0010 | ✅ |
| TR-inventory-003 | inventory-and-vault | Baú | Uma sessão por conta em todo o servidor (todos os canais) | ADR-0010, ADR-0012 | ✅ |
| TR-inventory-004 | inventory-and-vault | Inventário | CanReceive simula a entrada, já tirando o que sai, antes de troca e compra | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-inventory-005 | inventory-and-vault | Inventário | Versão da grade; o servidor reenvia a grade quando a versão muda | ADR-0004, ADR-0017 | ✅ |
| TR-inventory-006 | inventory-and-vault | Baú | Mochila salva com o personagem e baú com a conta, sem perder item entre as duas gravações | ADR-0010, ADR-0011 | ✅ |
| TR-inventory-007 | inventory-and-vault | Inventário | Toda operação de mochila e baú é um comando (IMOVE, VPUT, VTAKE, VGOLDIN…) com OK/ERR; o cliente só mostra | ADR-0002, ADR-0004 | ✅ |
| TR-inventory-008 | inventory-and-vault | Baú | Sessão do baú presa à distância da NPC (6,5 m), conferida a cada tick; o servidor fecha e avisa (@VAULT CLOSE) | ADR-0010 | ✅ |
| TR-party-001 | party-and-pk | Grupo | Grupo até 5; experiência para vivos no mesmo mapa a até 25 m, TopDamager sempre recebe, média de nível, bônus por 3+ classes, divisão por nível; convite de 30 s | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-party-002 | party-and-pk | PK | Regra única e ordenada de quem pode atacar quem (mesmo herói/outro mapa/caído → vila → guilda ou aliança → grupo, exceto cerco → nível < 6), por alvo | ADR-0001, ADR-0002, ADR-0003, ADR-0015 | ✅ |
| TR-party-003 | party-and-pk | PK | Grau de PK e infâmia persistem e caem só com o herói online, 3 h por grau | ADR-0011 | ✅ |
| TR-party-004 | party-and-pk | PK | Registro de acertos (atacante, vítima, hora) com janela de 60 s para legítima defesa, e exceções por guerra e cerco | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-party-005 | party-and-pk | PK | Morte do PK (proposta): sorteio de 10/25/50% entre mochila e equipamento, sem vinculados; item cai sem dono antes da Transfer | ADR-0001, ADR-0002, ADR-0003 | ✅ |
| TR-party-006 | party-and-pk | Grupo | O snapshot leva o grupo e a infâmia de cada herói (cor do nome e ícone) | ADR-0014 | ✅ |
| TR-party-007 | party-and-pk | Grupo | Chat de grupo entre mapas (/p) | ADR-0004 | ✅ |
| TR-guilds-001 | guilds-and-war | Guildas | Cargos (líder, oficial, membro); limite = nível do líder ÷ 10 (+ Comando ÷ 10, até 80), recalculado no renascimento sem expulsar; guerra por abates de 600 s com placar | ADR-0016 | ✅ |
| TR-guilds-002 | guilds-and-war | Guildas | Guildas visíveis e iguais em todos os canais (membro em canal diferente) | ADR-0010, ADR-0016 | ✅ |
| TR-guilds-003 | guilds-and-war | Aliança | Aliança de até 3 com guilda principal, sem fogo amigo e com chat; cofre da guilda: todos depositam, só o líder saca até 50 000 000; dissolver só com cofre vazio | ADR-0016 | ✅ |
| TR-guilds-004 | guilds-and-war | Guildas | Guildas persistem; travas de quinta 12:00 a sábado 21:10 em LEAVE, KICK, DISBAND e aliança | ADR-0011, ADR-0013, ADR-0016 | ✅ |
| TR-guilds-005 | guilds-and-war | Guildas | Chat de guilda e aliança (/g, /a, até 120 caracteres) e avisos entregues a todos os destinatários online em qualquer canal | ADR-0016 | ✅ |
| TR-guilds-006 | guilds-and-war | Guildas | Guerra por abates só na memória (some no reinício); só o resultado final é salvo; abates no cerco não contam | ADR-0016 | ✅ |
| TR-guilds-007 | guilds-and-war | Guildas | Nome da guilda (depois brasão e título) no snapshot de cada herói, desenhado acima da cabeça | ADR-0014, ADR-0016, ADR-0017 | ✅ |
| TR-guilds-008 | guilds-and-war | Guildas | O personagem líder não pode ser apagado (Contas pergunta à Guilda) | ADR-0016 | ✅ |
| TR-economy-001 | social-economy | Troca | Troca com confirmação dupla e execução atômica (até 12 itens; mudança destrava; cancela a 6 m, troca de mapa, morte, desconexão) | ADR-0002, ADR-0011 | ✅ |
| TR-economy-002 | social-economy | Loja pessoal | Loja na vila, até 16 anúncios, compra atômica pelo preço anunciado (ouro e runas), anúncio sai se o item mudar; vinculados recusados | ADR-0011 | ✅ |
| TR-economy-003 | social-economy | Lojas NPC | Mercadora com catálogo, preço, revenda e conserto; imposto do castelo (0–10%) sobre compra e forja vai ao cofre da dona | ADR-0016 | ✅ |
| TR-economy-004 | social-economy | Ranking | Ranking salvo e comum a todos os canais; pontuação 400 × R + nível + 100 × Ascensão; geral, por classe e de guildas; apagado sai | ADR-0010, ADR-0011, ADR-0016 | ✅ |
| TR-economy-005 | social-economy | Troca | Troca e venda na loja gravam os dois personagens na hora e vão para um log, que gera o relatório de ouro em circulação | ADR-0011 | ✅ |
| TR-economy-006 | social-economy | Protocolo | Linhas da economia (@TRADE, @PSHOP com runas, @RANK, SHOP ADD) e a placa da loja no snapshot | ADR-0004, ADR-0017 | ✅ |
| TR-siege-001 | castle-siege | Cerco | Ciclo semanal por relógio de Brasília: inscrição dom 00:00–seg 23:59, Insígnias ter–qua, anúncio qui 12:00, preparação até sáb 20:59, batalha sáb 21:00–21:10, travas até 21:10 | ADR-0013 | ✅ |
| TR-siege-002 | castle-siege | Cerco | Instância única da batalha com limite de 100, de todos os canais, vaga guardada no canal de origem até 21:15 | ADR-0010, ADR-0014, ADR-0015 | ✅ |
| TR-siege-003 | castle-siege | Cerco | Portões, estátuas, torres e armas de cerco com vida e defesa; cura da estátua sem atacante a 15 m; melhorias pagas só na preparação | ADR-0015 | ✅ |
| TR-siege-004 | castle-siege | Cerco | Um selo por vez, só com o escudo desligado; selador e 2 pedestais por 30 s; ordem fixa no tick; inversão de lados, renasceres, estátuas e escudo | ADR-0015 | ✅ |
| TR-siege-005 | castle-siege | Cerco | Persistem a dona da Fortaleza, os níveis das estruturas e o imposto (que começa em 0% para a nova dona); o cofre é da guilda | ADR-0011, ADR-0013, ADR-0016 | ✅ |
| TR-siege-006 | castle-siege | Cerco | Lado = aliança (até 4 lados); grupo ignorado, área em outro lado × 0,4, buff só no mesmo lado, sem PK nem perda de item | ADR-0015 | ✅ |
| TR-siege-007 | castle-siege | Cerco | Listas de 25 por aliança com até 2 seladores, cada herói numa lista, travadas às 21:00; sem lista, os 25 de maior nível online | ADR-0015 | ✅ |
| TR-siege-008 | castle-siege | Cerco | A batalha não persiste: reinício cancela, a dona antiga fica, e o caso vai ao log | ADR-0013, ADR-0015 | ✅ |
| TR-siege-009 | castle-siege | Cerco | Snapshot da instância com lado e cor de cada herói, estruturas, selo, placar e tempo; Pedra da Vida como renascer destrutível | ADR-0015, ADR-0017 | ✅ |
| TR-siege-010 | castle-siege | Cerco | Cerco com 100 jogadores no mapa dentro do orçamento de quadro (teste de carga) | ADR-0007, ADR-0014 | ✅ |
| TR-platform-001 | systems-index (20) | Contas e canais | Login com hash PBKDF2, bloqueio por tentativas, banimento, lista de servidores e canais | ADR-0012 | ✅ |
| TR-platform-002 | systems-index (21) | Persistência | Salvar ao sair, a cada AutosaveSeconds e no desligamento; backup do banco | ADR-0011 | ✅ |
| TR-platform-003 | systems-index (22) | Protocolo | Texto por linha, respostas na ordem, snapshot a 10 Hz, tick de ~30 Hz, meta de 100 jogadores por canal | ADR-0004, ADR-0014 | ✅ |
| TR-platform-004 | systems-index (23) | HUD | HUD, janelas e login em UI Toolkit, só desenhando o ClientState | ADR-0009, ADR-0017 | ✅ |
| TR-platform-005 | systems-index | Plataforma | Kezor.Core em C# puro (netstandard2.1, sem UnityEngine), igual no servidor, nos testes e no cliente | ADR-0001 | ✅ |
| TR-platform-006 | game-concept | Plataforma | Cliente PC Windows x64; servidor dedicado Linux x64 em .NET 8 | ADR-0001, ADR-0011, ADR-0012 | ✅ |
| TR-platform-007 | game-concept | Render | Cliente a 60 fps com 100 heróis na tela, câmera isométrica e clique para mover | ADR-0007, ADR-0017 | ✅ |
| TR-platform-008 | systems-index (24) | Visual do herói | Visual do herói montado do snapshot (equipamento, asas, montaria, mascote, refino), VFX de skill em código e bloom | ADR-0007, ADR-0014 | ✅ |
| TR-platform-009 | systems-index (25) | Mundo e áudio | Mundo visual e áudio: noite, ambiente e sons com licença registrada (SONS_LICENCAS.md) | — | ❌ |

## Known Gaps
- ❌ **TR-platform-009** (systems-index (25) → Mundo e áudio): Mundo visual e áudio: noite, ambiente e sons com licença registrada (SONS_LICENCAS.md).
  Sugestão: `/architecture-decision "Áudio do cliente: mixer, carga dos sons e licenças"` · Domínio: Audio · Risco de engine: LOW

### Parciais


## Superseded Requirements
Nenhum. Texto revisado em relação à base provisória da `architecture.md` (mesmo id, texto novo): TR-classes-001, TR-classes-003, TR-classes-004, TR-combat-001, TR-progression-002, TR-items-001, TR-items-002, TR-items-003, TR-monsters-001, TR-monsters-003, TR-monsters-004, TR-maps-002, TR-maps-004, TR-inventory-001, TR-party-001, TR-party-002, TR-party-003, TR-guilds-001, TR-guilds-003, TR-economy-001, TR-economy-002, TR-economy-003, TR-economy-004, TR-siege-001, TR-siege-003, TR-siege-004, TR-siege-005.
