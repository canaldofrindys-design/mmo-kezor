# Auditoria de cores (gerada por `Tools/auditar-cores.py`)

Paleta: 177 cores em `design/art/paleta.json`. Cores escritas à mão no código: **970** usos, **567** valores diferentes.

- No padrão (ΔE ≤ 6): 626 (65%)
- Perto (ΔE ≤ 14): 284
- Fora: 60
- Croma (cor viva) acima do limite da categoria: 74
- Cor reservada a item usada em cenário ou monstro: 12

| Arquivo | Categoria | Usos | No padrão | Perto | Fora | Viva demais | Reservada fora do item | Mais longe da paleta |
|---|---|---|---|---|---|---|---|---|
| `Art/scripts/kezor_world2_maps.py` | mundo | 38 | 17 | 12 | 9 | 0 | 0 | `#6affe0`→reservado_itens.runa_15 (ΔE 27), `#9bff6a`→reservado_itens.ascendente (ΔE 27), `#e8ff6a`→efeitos.veneno[2] (ΔE 23) |
| `Assets/Scripts/Client/SkillVfx.Recipes.cs` | efeito | 25 | 9 | 10 | 6 | 0 | 0 | `#9dff3a`→reservado_itens.ascendente (ΔE 43), `#8a3cff`→reservado_itens.runa_13 (ΔE 38), `#c04aff`→reservado_itens.runa_13 (ΔE 31) |
| `Art/scripts/kezor_body_cls.py` | heroi | 47 | 19 | 23 | 5 | 1 | 0 | `#c8707e`→portais.escarpa (ΔE 25), `#c0707a`→heroi.pele[1] (ΔE 24), `#8a4ac0`→reservado_itens.runa_13 (ΔE 19) |
| `Assets/Scripts/Client/UI/HudView.cs` | interface | 40 | 18 | 17 | 5 | 0 | 0 | `#f0a0e0`→efeitos.sombra[2] (ΔE 26), `#ff9a6a`→reservado_itens.epico (ΔE 20), `#081650`→heroi.acento_arcanista[1] (ΔE 18) |
| `Art/scripts/kezor_sets_cls.py` | heroi | 35 | 19 | 12 | 4 | 3 | 0 | `#ff5cd6`→reservado_itens.runa_13 (ΔE 41), `#5a2a86`→efeitos.sombra[1] (ΔE 17), `#c4b2e2`→efeitos.raio[1] (ΔE 16) |
| `Assets/Scripts/Client/Gear.cs` | heroi | 42 | 22 | 16 | 4 | 7 | 0 | `#b6ffd9`→portais.pantano (ΔE 24), `#e0b8ff`→efeitos.raio[1] (ΔE 18), `#4fcf8a`→efeitos.vida[1] (ΔE 15) |
| `Assets/Scripts/Client/WorldBuilder.Frost.cs` | mundo | 15 | 9 | 2 | 4 | 4 | 0 | `#b0707a`→monstro.carne[2] (ΔE 22), `#ff8a8a`→portais.escarpa (ΔE 18), `#ff4a5a`→interface.perigo (ΔE 15) |
| `Assets/Scripts/Client/Models.cs` | mundo | 98 | 67 | 28 | 3 | 23 | 6 | `#8dff6a`→reservado_itens.ascendente (ΔE 25), `#7a3b8f`→efeitos.sombra[1] (ΔE 15), `#6b3a5a`→heroi.acento_invocadora[1] (ΔE 15) |
| `Art/scripts/kezor_class_sets_code.py` | heroi | 22 | 9 | 11 | 2 | 6 | 0 | `#4fcf8a`→efeitos.vida[1] (ΔE 15), `#5f8dff`→efeitos.raio[0] (ΔE 15) |
| `Art/scripts/kezor_classes2.py` | heroi | 66 | 47 | 17 | 2 | 0 | 0 | `#e0b8ff`→efeitos.raio[1] (ΔE 18), `#9fe8e0`→reservado_itens.runa_15 (ΔE 15) |
| `Art/scripts/kezor_monsters.py` | monstro | 20 | 10 | 8 | 2 | 2 | 0 | `#8dff6a`→reservado_itens.ascendente (ΔE 25), `#7a3b8f`→efeitos.sombra[1] (ΔE 15) |
| `Assets/Scripts/Client/AmbientFx.cs` | mundo | 8 | 3 | 3 | 2 | 0 | 0 | `#a8a0ff`→efeitos.raio[1] (ΔE 17), `#b8f07a`→efeitos.veneno[2] (ΔE 14) |
| `Assets/Scripts/Client/KezorGame.cs` | mundo | 16 | 6 | 8 | 2 | 3 | 1 | `#c59bff`→efeitos.sombra[2] (ΔE 21), `#9be36a`→efeitos.vida[1] (ΔE 20) |
| `Assets/Scripts/Client/SkillIcons.cs` | interface | 14 | 7 | 5 | 2 | 0 | 0 | `#b0ff8a`→efeitos.vida[1] (ΔE 20), `#c9a8ff`→efeitos.raio[1] (ΔE 18) |
| `Assets/Scripts/Client/UI/Windows.cs` | interface | 52 | 44 | 6 | 2 | 0 | 0 | `#ff8a7a`→portais.escarpa (ΔE 17), `#ff8a7a`→portais.escarpa (ΔE 17) |
| `Art/scripts/kezor_humans.py` | heroi | 54 | 39 | 14 | 1 | 3 | 0 | `#6b3a5a`→heroi.acento_invocadora[1] (ΔE 15) |
| `Art/scripts/kezor_town2.py` | mundo | 44 | 31 | 12 | 1 | 9 | 2 | `#c84a6a`→portais.escarpa (ΔE 20) |
| `Assets/Scripts/Client/GroundScatter.cs` | mundo | 22 | 12 | 9 | 1 | 2 | 0 | `#a39a5a`→heroi.bronze[2] (ΔE 15) |
| `Assets/Scripts/Client/KezorGame.Hud.cs` | interface | 6 | 3 | 2 | 1 | 0 | 0 | `#ff8a8a`→portais.escarpa (ΔE 18) |
| `Assets/Scripts/Client/UI/AscensionWindow.cs` | interface | 13 | 10 | 2 | 1 | 0 | 0 | `#c9a8ff`→efeitos.raio[1] (ΔE 18) |
| `Assets/Scripts/Client/WorldBuilder.Maps.cs` | mundo | 17 | 15 | 1 | 1 | 0 | 0 | `#2f6a4a`→heroi.acento_patrulheiro[2] (ΔE 15) |
| `Art/scripts/kezor_armor5.py` | heroi | 11 | 7 | 4 | 0 | 3 | 0 |  |
| `Art/scripts/kezor_armor6.py` | heroi | 7 | 4 | 3 | 0 | 1 | 0 |  |
| `Art/scripts/kezor_env.py` | mundo | 27 | 23 | 4 | 0 | 3 | 0 |  |
| `Art/scripts/kezor_equip.py` | heroi | 59 | 44 | 15 | 0 | 2 | 0 |  |
| `Art/scripts/kezor_export.py` | mundo | 1 | 0 | 1 | 0 | 0 | 0 |  |
| `Art/scripts/kezor_hero4.py` | heroi | 16 | 12 | 4 | 0 | 0 | 0 |  |
| `Art/scripts/kezor_heroes2.py` | heroi | 5 | 5 | 0 | 0 | 0 | 0 |  |
| `Art/scripts/kezor_heroes3.py` | heroi | 4 | 3 | 1 | 0 | 0 | 0 |  |
| `Art/scripts/kezor_midpoly.py` | mundo | 1 | 1 | 0 | 0 | 0 | 0 |  |
| `Art/scripts/kezor_mpfb.py` | heroi | 1 | 0 | 1 | 0 | 0 | 0 |  |
| `Art/scripts/kezor_select.py` | mundo | 15 | 15 | 0 | 0 | 0 | 1 |  |
| `Art/scripts/kezor_sets6.py` | heroi | 14 | 7 | 7 | 0 | 0 | 0 |  |
| `Art/scripts/kezor_world2.py` | mundo | 20 | 13 | 7 | 0 | 2 | 2 |  |
| `Assets/Scripts/Client/Effects.cs` | efeito | 1 | 1 | 0 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/UI/EntryScreens.cs` | interface | 1 | 0 | 1 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/UI/InventoryWindow.cs` | interface | 3 | 3 | 0 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/UI/Items.cs` | interface | 30 | 27 | 3 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/UI/LoginScreen.cs` | interface | 2 | 0 | 2 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/UI/SelectScreen.cs` | interface | 8 | 7 | 1 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/UI/SkillTooltip.cs` | interface | 10 | 9 | 1 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/UI/WorldLabels.cs` | interface | 17 | 11 | 6 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/WorldBuilder.Terrain.cs` | mundo | 14 | 11 | 3 | 0 | 0 | 0 |  |
| `Assets/Scripts/Client/WorldBuilder.cs` | mundo | 9 | 7 | 2 | 0 | 0 | 0 |  |
