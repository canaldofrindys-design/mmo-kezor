# Revisão ADR-0014 — unity-specialist

**Veredito: CONCERNS.** A direção está certa. Há 1 bloqueio no cliente e alguns ajustes.

1. **[blocking] Troca de mapa apaga as fichas novas.** `SendSnapshots` põe o `@S` na fila antes do `@ME`. `ParseMe` e `@WELCOME` chamam `Entities.Clear()` quando o mapa muda. O `@S !` traz as fichas, o `@ME` apaga tudo, e o servidor acha que o cliente ainda tem essas entidades. Drops, estandartes e heróis parados ficam invisíveis. Decisão 4: "O cliente **must** limpar `Entities` só com `!`. `ParseMe` e `@WELCOME` só sobem `MapVersion`. No recomeço, o `@ME` vai antes do `@S !`."

2. **[should-fix] O host roda no `Update`, sem thread.** `KezorGame.PumpHost` (o "Servidor deste PC", que também vai no build do jogador) e `ServerBootstrap.Update` fazem um tick por frame. Decisão 1, trocar "no editor, o laço aceita o jitter" por: "No `Update`, o `TickLoop` funciona por consulta (`if (loop.NextDelayMs() == 0)`), no máximo 1 tick por frame. Na thread do ADR-0010, ele usa `Sleep` e para em `OnDisable`, `OnApplicationQuit` e `beforeAssemblyReload`."

3. **[should-fix] Windows.** O prazo fixo já mantém a média em 30 Hz com 15,6 ms. Acrescentar: "`timeBeginPeriod`/`timeEndPeriod` por `DllImport("winmm.dll")` só no `Kezor.Server`, nunca no Core, com guarda `OperatingSystem.IsWindows()`. Dormir `restante − 2 ms` e esperar o resto com `SpinWait`, porque o Windows 11 pode ignorar a resolução pedida."

4. **[should-fix] Snapshot a 7,5 Hz.** `_snapshotAcc = 0` e 3 × 0,0333 < 0,1, então o snapshot só sai no 4º tick. Acrescentar: "Snapshot por contador (`tick % 3 == 0`). O teto interno de `dt` em `GameServer.Tick` passa para 0,1 s."

5. **[should-fix] `InfoVersion` nos setters não funciona.** `MaxHp` (muda com buff), guilda, loja, grupo, arma e aparência são derivados e não têm setter. Decisão 5: "`InfoSig` = hash dos campos de ficha a cada snapshot. `InfoLine` fica guardada na entidade e só é remontada quando `InfoSig` muda. `MaxHp` vai no movimento: `~;id;x;z;hp;maxhp;dir`."

6. **[should-fix] `-` por diferença.** Decisão 3: "`-` = ids em `Known` que não estão na vista atual. Isso cobre morte, invocação, drop pego ou expirado e estandarte que acabou. Monstro que renasce com o mesmo id recebe `+`. Formato `-;id;motivo` (0 vista, 1 morte, 2 mapa), para a `EntityView` saber se toca `PlayDeath`."

7. **[should-fix] `~` de id desconhecido.** Hoje esse caso cria um `Player` sem nome. Acrescentar: "`~` de id desconhecido é ignorado e pede `!`." `LastSeen` deixa de servir para apagar.

8. **[should-fix] Estimativa otimista.** Um `~` tem uns 29 B. 50 heróis + 30 monstros andando dão cerca de 2,3 KB por `@S`. O `@ME` leva X e Z, então vai a cada snapshot enquanto o jogador anda (cerca de 300 B). O HP regenerando também manda `~` de quem está parado. Total: 25–28 KB/s, acima da meta. Consequences: "≈ 2,5–3 KB por `@S`. Tirar X e Z do `@ME`."

9. **[nit]** Teto de banda contado em bytes UTF-8. Quando um `~` é cortado, não atualizar `Known.move`.

10. **[nit] GC no Mono (Boehm).** Reaproveitar a lista `ents` e trocar `_sessions.Values.ToList()` por iteração direta.
