# Sons do Kezor: fontes e licenças

Os sons em `Assets/Resources/Audio` (efeitos em `Sfx`, loops em `Ambiente`) são desenhados em camadas a partir de
gravações livres e remixados por `Tools/Sons/montar_sons.py` (cortes, altura, camadas, EQ, compressão, reverb de
sala, limitador e loudness padronizado). Nenhum arquivo de áudio de outro jogo (por exemplo, do MU Online, que
pertence à Webzen) foi usado.

## Crédito obrigatório (CC BY 4.0)

A base principal é o **Oculus Audio Pack 01**, gravado e editado pela equipe de áudio da Oculus/Meta. A licença
CC BY 4.0 permite uso comercial e alterações, desde que o crédito apareça junto com o jogo. Ele está na tela de
Créditos (menu de entrada) e aqui:

> "Oculus Audio Pack 01" by Oculus VR, LLC (https://developers.meta.com/vr/downloads/package/oculus-audio-pack-1/),
> licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Alterações: sons cortados, combinados em
> camadas, com altura, equalização, compressão e reverb alterados.

Cópia usada: github.com/facebookincubator/Meta-open-sound (`corpora/oculus-audio-pack`).

Onde entra: todos os golpes de arma (swooshes e whooshes), socos e chutes de impacto, choque de espadas do crítico,
vozes de dor e queda do herói (masculina e feminina), vozes de criatura dos monstros (troll, ogro, gigante, criatura
sombria, gemidos e sussurros), ossos quebrando, gosma, sinos de cristal, magia, música de subir de nível, estandarte,
moedas, passos na grama e na terra, cliques de madeira e livro da interface, e todo o ambiente da vila (noite na
floresta, vento e pássaros de dia, córrego da fonte, água do poço, martelo na bigorna da forja, burburinho da praça).

## Pacotes CC0 (domínio público, crédito não obrigatório)

Licença CC0: https://creativecommons.org/publicdomain/zero/1.0/

| Pacote | Autor | Página original | Onde entra no jogo |
|---|---|---|---|
| Basic Spell Impacts, Druid Spell Impacts, Healing Spell Impacts (na coletânea 150 Combat Sound Effects) | lentikula | https://opengameart.org/content/150-combat-sound-effects | magias de fogo, gelo, vento e terra, skill em área, brilho do nível |
| Impact Sounds, RPG Audio, Sci-fi Sounds (na mesma coletânea e em cópias diretas) | Kenney | https://kenney.nl/assets/impact-sounds · https://kenney.nl/assets/rpg-audio | pedra, vidro, flecha na madeira, corte de lâmina, moedas, gosma, explosão |
| CoMiGo's Bleeps and Bloops (na mesma coletânea) | Cosmo Myzrail Gorynych | https://comigo.itch.io/bleeps-n-bloops | rocha e vidro quebrando |
| Medieval sound effects: Weapon Textures | MedicineStorm | https://opengameart.org/content/medieval-sound-effects-weapon-textures | disparo do arco longo e recurvo |
| Deep Bone Crack/Break SFX | Zane Little Music | https://opengameart.org/content/deep-bone-crackbreak-sfx | ossos de esqueletos |
| Cure Magic | Someoneman | https://opengameart.org/content/cure-magic | skills de buff |
| Evil Screech 1 | Nocturnal_Vanguard | https://opengameart.org/content/evil-screech-1 | chiado de aranhas e rastejantes |
| SFX Kit | Wyzowl | https://github.com/wyzowl/sfx-kit | camada de grave (boom) da skill em área e do golem, sopro invertido do espectro |

Cópias no GitHub usadas para baixar: github.com/zuujis-cc0 (`opengameart-sound-effect`, `-8`, que só reúne itens CC0),
github.com/Boyquotes (`kenney-impact-sounds-for-godot`, `kenney-rpg-audio-for-godot`).

## Sons sintetizados no projeto (sem gravação de terceiros)

| Som | Como é feito | Onde entra no jogo |
|---|---|---|
| `ui_error` | `Tools/Sons/som_recusa.py`: dois toques graves de senoide com estalo de ruído, gerados com numpy | recusa do servidor na HUD ("mana insuficiente", "mochila cheia") |
