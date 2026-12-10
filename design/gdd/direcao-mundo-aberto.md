# Direção 2.0 — Kezor como MMORPG clássico de mundo aberto

**Status**: Aprovado (Alex Lima, 2026-12-10: "suas recomendações serão todas aceitas")
**Data**: 2026-12-10
**Substitui**: o pilar "regras e fórmulas do MU Online clássico" de `game-concept.md`
**Referência de estilo**: MMORPGs clássicos ocidentais/coreanos de mundo aberto (raças, troca de profissão, karma, lojas de
jogador, crafting). É **estilo**, não recriação: nomes, raças, classes, mapas, lore e arte são 100% do Kezor.

---

## 1. O que muda e o que fica

| Fica (base técnica) | Muda (camada de jogo) |
|---|---|
| Servidor autoritativo, protocolo texto, Realm e canais | Herói = **raça + classe + profissão** (troca de profissão nos níveis 20, 40 e 70) |
| Persistência (JSON/SQLite/MySQL), contas, login TLS | **Progressão mais lenta**: perda de experiência ao morrer, menos pontos livres, ritmo do servidor menor |
| Guildas, alianças, guerra, cerco ao castelo | **PvP aberto com karma** no lugar dos graus de PK (bandeira roxa, nome vermelho, karma que se paga caçando) |
| Mapas, monstros, drops, eventos (Invasão, Fenda, Arena, Vigília) | **Combate com alvo travado** e foco em grupo (assistir o alvo do líder, curandeiros, bônus de grupo) |
| Mochila em grade, baú, troca, refino por runas | **Lojas de jogador** de venda e **de compra**; **crafting** por receitas com materiais de monstros |
| UI Toolkit, URP, shader único | Visual **mais sóbrio e realista**: paleta dessaturada, HUD discreto, menos brilho |

Nada disso troca a versão do Unity, o pipeline de render nem o modo de entrada.

## 2. Pilares novos

1. **Quem você é importa.** Raça e profissão definem o papel; não há "build de pontos" que transforme um mago em tanque.
2. **O mundo é aberto e perigoso.** Fora da vila qualquer um pode atacar, mas matar inocentes tem preço (karma).
3. **Ninguém sobe sozinho.** Grupo com papéis (linha de frente, cura, controle, dano) rende mais e sobrevive melhor.
4. **A economia é dos jogadores.** Materiais caem de monstros, viram equipamento no crafting e circulam nas lojas de jogador.
5. **Progresso lento e sólido.** Cada nível pesa; morrer custa experiência.

## 3. Plano por área (ordem de implementação)

| # | Área | Entrega | GDD |
|---|---|---|---|
| 1 | Raças e profissões | 5 raças originais, 7 classes de base restritas por raça, 42 profissões em 3 ofícios (20/40/70). Comando `PROF`, criação com raça | `racas-e-profissoes.md` |
| 2 | PvP com karma | Bandeira de combate (30 s), karma por abate de inocente, queima de karma por experiência, perda de item do caótico | `pvp-e-karma.md` (substitui §3.4–3.7 de `party-and-pk.md`) |
| 3 | Progressão lenta | Perda de experiência ao morrer (PvE), menos pontos por nível depois do 1º ofício, taxa padrão menor | `progression.md` (seção "Direção 2.0") |
| 4 | Combate de grupo | `ASSIST`, alvo travado no cliente (Tab), cura de grupo, bônus de grupo por papéis | `combate-de-grupo.md` |
| 5 | Lojas de compra | `BUYSHOP` (anúncio de compra), venda direta ao comprador | `social-economy.md` (seção "Direção 2.0") |
| 6 | Crafting | Materiais, receitas, `CRAFT`, bônus do Rochano, Mestre de Ofícios na vila | `crafting.md` |
| 7 | HUD e visual sóbrio | Paleta dessaturada, nomes com cor de karma, janela de profissão e de crafting, modelos novos no Blender | `art/art-bible.md` (seção "Direção 2.0") |

Cada área sai num PR próprio com testes de Core (regra nova → Core + teste, como manda o `CLAUDE.md`).

## 4. O que fica para depois (registrado, não esquecido)

- **Teto de nível 400 → 85 e fim do renascimento.** É a mudança de maior impacto: mexe em monstros, mapas, itens, Ascensão,
  ranking e em centenas de testes. Fica para uma etapa própria, com rebalanceamento de todas as faixas de nível. Até lá a
  progressão fica mais lenta pelas regras da área 3.
- **Mundo sem carregamento entre mapas** (streaming): a arquitetura de mapas por id continua; portais seguem existindo.
- **Atributos sem pontos livres** (crescimento automático por classe): avaliar depois do teto de nível.
