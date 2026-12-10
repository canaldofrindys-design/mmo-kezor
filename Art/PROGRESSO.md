# Kezor: modelos low poly (Blender → Unity)

Fonte: `Art/Kezor_Models.blend` (coleções Classes, Npcs, Monsters, Environment e PreviewStage, que tem só chão e luzes para os renders).
Tudo é gerado por script e dá para refazer:
- `Art/scripts/kezor_lib.py`: materiais (uma cor por material, emissão para o que brilha) e o construtor de malha flat-shaded.
- `Art/scripts/kezor_humans.py`: classes, NPCs, Ossada, Cria e Arauto.
- `Art/scripts/kezor_monsters.py`: Lodo, Lobo, Aranha e Golem.
- `Art/scripts/kezor_env.py`: cenário.
- `Art/scripts/kezor_export.py`: exporta todos os FBX.

Para recriar, execute no Blender os .py na ordem acima, no mesmo namespace (`exec`), e chame cada função passando a coleção.

## Eixos e hierarquia
- No Blender a frente do modelo é **-Y** (a vista Front mostra o rosto), a esquerda do personagem é +X e a origem fica nos pés.
- Os FBX saem com Forward -Z / Up Y e escala FBX All, então no Unity a escala é 1 e a frente fica em **+Z**.
- O "Apply Transform" (bake_space_transform) do exportador do Blender grava rotação de 90° errada nos objetos filhos. Por isso
  o `kezor_export.py` converte malhas e pivôs para Y-up à mão antes de exportar. Resultado: no FBX todas as partes têm rotação 0
  e escala 1, e o pivô fica na articulação. Conferi isso lendo os 21 arquivos.
- Hierarquia no FBX: `Body` (origem nos pés) → `Head`, `ArmL`, `ArmR`, `LegL`, `LegR`. Lobo: Leg0..Leg3 (0 = dianteira esq., 1 = dianteira dir.,
  2 = traseira esq., 3 = traseira dir.). Aranha: Leg0..Leg7 (0–3 lado esquerdo, 4–7 direito, da frente para trás). Arauto: Orb0..Orb2 (orbes).
  Lodo: só `Body`. Cenário: uma malha com o nome do modelo; a Fonte tem o filho `Gem` (gema, para girar/flutuar).
- Os materiais se chamam `K_<Nome>` e são compartilhados entre modelos. Não há texturas.

## Modelos
| Modelo | FBX | Tris |
|---|---|---|
| Guardião Rúnico | Classes/GuardiaoRunico.fbx | 644 |
| Arcanista do Véu | Classes/ArcanistaDoVeu.fbx | 784 |
| Patrulheiro Selvagem | Classes/PatrulheiroSelvagem.fbx | 764 |
| Mercadora Tália | Npcs/MercadoraTalia.fbx | 548 |
| Ferreiro Bram | Npcs/FerreiroBram.fbx | 512 |
| Sentinela Orvo | Npcs/SentinelaOrvo.fbx | 636 |
| Lince da Geada (Direção 2.0, `kezor_monsters2.py`, id 13; Body → Head, Leg0..Leg3) | Monsters/LinceGeada.fbx | 3 200 |
| Escorpião de Sal (Direção 2.0, `kezor_monsters2.py`, id 25; Body → Leg0..Leg7) | Monsters/EscorpiaoSal.fbx | 4 338 |
| Harpia da Nevasca (Direção 2.0, `kezor_monsters2.py`, id 21; Body → Head, WingL, WingR) | Monsters/HarpiaNevasca.fbx | 5 334 |
| Cavaleiro Hibernal (Direção 2.0, `kezor_monsters2.py`, id 24; humanoide) | Monsters/CavaleiroHibernal.fbx | 7 828 |
| Gigante de Sal (Direção 2.0, `kezor_monsters2.py`, id 26; pivôs do golem) | Monsters/GiganteSal.fbx | 3 680 |
| Serpe de Geada (Direção 2.0, `kezor_monsters2.py`, id 16; Body → Head, WingL, WingR) | Monsters/SerpeGeada.fbx | 4 257 |
| Vigia de Gelo Rubro (Direção 2.0, `kezor_monsters2.py`, id 14; pivôs do golem) | Monsters/VigiaGeloRubro.fbx | 2 088 |
| Ossada Congelada (Direção 2.0, `kezor_monsters2.py`, id 15; pivôs humanos) | Monsters/OssadaCongelada.fbx | 5 904 |
| Eremita da Geada (Direção 2.0, `kezor_monsters2.py`, id 23; pivôs humanos, corcunda) | Monsters/EremitaGeada.fbx | 5 564 |
| Brutamontes do Pico (Direção 2.0, `kezor_monsters2.py`, id 22; pivôs do golem) | Monsters/BrutamontesPico.fbx | 8 850 |
| Rainha da Geada Eterna (Direção 2.0, `kezor_monsters2.py`, id 56, chefe; rig do espectro: braços e Orb0..2) | Monsters/RainhaGeada.fbx | 7 558 |
| Vigia Ossudo (Direção 2.0, `kezor_monsters2.py`, id 17; pivôs humanos) | Monsters/VigiaOssudo.fbx | 5 442 |
| Mortalha Errante (Direção 2.0, `kezor_monsters2.py`, id 18; rig do espectro: braços e Orb0..2) | Monsters/MortalhaErrante.fbx | 3 246 |
| Carniceiro de Ossos (Direção 2.0, `kezor_monsters2.py`, id 19; pivôs do golem) | Monsters/CarniceiroOssos.fbx | 5 384 |
| Sacerdote Ossário (Direção 2.0, `kezor_monsters2.py`, id 20; pivôs humanos) | Monsters/SacerdoteOssario.fbx | 5 188 |
| Arquiconde de Ossário (Direção 2.0, `kezor_monsters2.py`, id 55, chefe; pivôs humanos) | Monsters/ArquicondeOssario.fbx | 9 754 |
| Nômade Ressequido (Direção 2.0, `kezor_monsters2.py`, id 27; pivôs humanos) | Monsters/NomadeRessequido.fbx | 4 132 |
| Vidente das Areias (Direção 2.0, `kezor_monsters2.py`, id 28; pivôs humanos) | Monsters/VidenteAreias.fbx | 3 892 |
| Tirano de Sal Rubro (Direção 2.0, `kezor_monsters2.py`, id 57, chefe; pivôs humanos) | Monsters/TiranoSalRubro.fbx | 3 376 |
| Sanguessuga Lúgubre (Direção 2.0, `kezor_monsters2.py`, id 29; Body → Head, Leg0..5) | Monsters/SanguessugaLugubre.fbx | 2 480 |
| Ogro do Lodo (Direção 2.0, `kezor_monsters2.py`, id 30; pivôs humanos) | Monsters/OgroLodo.fbx | 4 524 |
| Lamentadora (Direção 2.0, `kezor_monsters2.py`, id 31; rig do espectro: braços e Orb0..2) | Monsters/Lamentadora.fbx | 2 414 |
| Guardião Afogado (Direção 2.0, `kezor_monsters2.py`, id 32; pivôs da sentinela) | Monsters/GuardiaoAfogado.fbx | 3 850 |
| Afogador Ancestral (Direção 2.0, `kezor_monsters2.py`, id 58, chefe; pivôs humanos) | Monsters/AfogadorAncestral.fbx | 5 436 |
| Sentinela Partida (Direção 2.0, `kezor_monsters2.py`, id 33; pivôs da sentinela) | Monsters/SentinelaPartida.fbx | 4 380 |
| Cão de Brasa Negra (Direção 2.0, `kezor_monsters2.py`, id 34; hierarquia do lobo) | Monsters/CaoBrasaNegra.fbx | 6 542 |
| Colosso Rachado (Direção 2.0, `kezor_monsters2.py`, id 35; pivôs do golem) | Monsters/ColossoRachado.fbx | 3 896 |
| Juiz Sem Rosto (Direção 2.0, `kezor_monsters2.py`, id 36; pivôs humanos) | Monsters/JuizSemRosto.fbx | 4 828 |
| Arauto da Ruptura (Direção 2.0, `kezor_monsters2.py`, id 37; rig do espectro) | Monsters/ArautoRuptura.fbx | 4 114 |
| Rei Partido (Direção 2.0, `kezor_monsters2.py`, id 59, chefe; pivôs humanos) | Monsters/ReiPartido.fbx | 9 616 |
| Faísca Faminta (Direção 2.0, `kezor_monsters2.py`, id 38; rig da mariposa) | Monsters/FaiscaFaminta.fbx | 5 304 |
| Carvoeiro Oco (Direção 2.0, `kezor_monsters2.py`, id 39; pivôs humanos) | Monsters/CarvoeiroOco.fbx | 3 966 |
| Atiçador de Cinzas (Direção 2.0, `kezor_monsters2.py`, id 40; pivôs humanos) | Monsters/AticadorCinzas.fbx | 4 212 |
| Bruto de Escória (Direção 2.0, `kezor_monsters2.py`, id 41; pivôs do golem) | Monsters/BrutoEscoria.fbx | 3 600 |
| Devorador de Brasas (Direção 2.0, `kezor_monsters2.py`, id 62, chefe; pivôs do golem) | Monsters/DevoradorBrasas.fbx | 8 568 |
| Estilhaço da Fenda (Direção 2.0, `kezor_monsters2.py`, id 54; pivôs humanos) | Monsters/EstilhacoFenda.fbx | 1 668 |
| Colosso da Geada Rubra (Direção 2.0, `kezor_monsters2.py`, id 53, chefe; pivôs humanos) | Monsters/ColossoGeadaRubra.fbx | 1 920 |
| Traços de raça (Direção 2.0, `kezor_racas.py`; Piece no osso Head, só sem elmo) | Equip/Raca_Silvano, Raca_Umbral, Raca_Cinzano, Raca_Rochano.fbx | 2 774 / 864 / 2 052 / 1 964 |
| Bancada de ofícios (Direção 2.0, `kezor_oficios.py`) | Environment/BancadaOficios.fbx | 3 376 |
| Pira da Vigília (Direção 2.0, `kezor_vigilia.py`, mapa 11) | Environment/PiraVigilia.fbx | 3 278 |
| Arco da Vigília (Direção 2.0, `kezor_vigilia.py`, portões das ondas) | Environment/ArcoVigilia.fbx | 1 402 |
| Trono da Rainha (Direção 2.0, `kezor_tronos.py`, cume do Pico, mapa 7) | Environment/TronoGelo.fbx | 836 |
| Trono do Tirano (Direção 2.0, `kezor_tronos.py`, Templo de Sal, mapa 8) | Environment/TronoSal.fbx | 1 072 |
| Portão do cerco (Direção 2.0, `kezor_cerco.py`, estrutura 0) | Environment/CercoPortao.fbx | 3 144 |
| Estátua guardiã (Direção 2.0, `kezor_cerco.py`, estrutura 1) | Environment/CercoEstatua.fbx | 1 368 |
| Torre de guarda (Direção 2.0, `kezor_cerco.py`, estrutura 2) | Environment/CercoTorre.fbx | 1 950 |
| Pedra da Vida (Direção 2.0, `kezor_cerco.py`, estrutura 3) | Environment/CercoPedraVida.fbx | 374 |
| Coluna da Arena (Direção 2.0, `kezor_arena.py`, mapa 12) | Environment/ColunaArena.fbx | 2 258 |
| Tocha da Arena (Direção 2.0, `kezor_arena.py`, mureta do fosso) | Environment/TochaArena.fbx | 290 |
| Trono da Cripta (Direção 2.0, `kezor_tronos2.py`, Cripta de Vidro Negro) | Environment/TronoCripta.fbx | 398 |
| Trono do Ossário (Direção 2.0, `kezor_tronos2.py`, Catacumbas) | Environment/TronoOssario.fbx | 3 104 |
| Trono da Cidadela (Direção 2.0, `kezor_tronos2.py`, Cidadela Partida) | Environment/TronoCidadela.fbx | 358 |
| Pilar de ossos (Direção 2.0, `kezor_tronos2.py`, Catacumbas) | Environment/PilarOssos.fbx | 4 332 |
| Coluna partida (Direção 2.0, `kezor_tronos2.py`, Cidadela; altura variada no cliente) | Environment/ColunaPartida.fbx | 276 |
| Agulha de gelo (Direção 2.0, `kezor_cristais.py`, Escarpa e Pico) | Environment/AgulhaGelo.fbx | 284 |
| Coluna de sal (Direção 2.0, `kezor_cristais.py`, Dunas) | Environment/ColunaSal.fbx | 240 |
| Pilar do Templo de Sal (Direção 2.0, `kezor_cristais.py`) | Environment/PilarSal.fbx | 412 |
| Braseiro da muralha (Direção 2.0, `kezor_fortaleza.py`, Fortaleza) | Environment/BraseiroMuralha.fbx | 512 |
| Estandarte da muralha (Direção 2.0, `kezor_fortaleza.py`, substituído pelo de `kezor_estandartes.py`) | Environment/EstandarteMuralha.fbx | — |
| Pedestal do Selo (Direção 2.0, `kezor_fortaleza.py`) | Environment/PedestalSelo.fbx | 540 |
| Torreão da Fortaleza (Direção 2.0, `kezor_torreao.py`) | Environment/TorreaoFortaleza.fbx | 2 182 |
| Itens de chão (Direção 2.0, `kezor_loot.py`) | Loot/ (19 FBX: poções, runas, orbe, pergaminho, 11 materiais) | 88 a 852 cada |
| Bloco da mureta da Arena (Direção 2.0, `kezor_muretas.py`) | Environment/BlocoMureta.fbx | 236 |
| Bloco da mureta rachado (Direção 2.0, `kezor_muretas.py`) | Environment/BlocoMuretaRachado.fbx | 332 |
| Degrau da arquibancada (Direção 2.0, `kezor_muretas.py`) | Environment/DegrauArena.fbx | 148 |
| Estandarte da Arena (Direção 2.0, `kezor_muretas.py`) | Environment/EstandarteArena.fbx | 718 |
| Bloco de muro baixo (Direção 2.0, `kezor_muretas.py`) | Environment/BlocoMuroBaixo.fbx | 348 |
| Penhasco gelado do cume (Direção 2.0, `kezor_pico.py`) | Environment/PenhascoGelado.fbx | 1 116 |
| Cristais de gelo do trono (Direção 2.0, `kezor_pico.py`) | Environment/CristalPico.fbx | 248 |
| Cristais rubros da Fenda (Direção 2.0, `kezor_pico.py`) | Environment/CristalFenda.fbx | 248 |
| Sentinela Brena (Direção 2.0, `kezor_sentinelas.py`) | Npcs/SentinelaBrena.fbx | 6 382 |
| Sentinela Caio (Direção 2.0, `kezor_sentinelas.py`) | Npcs/SentinelaCaio.fbx | 6 814 |
| Sentinela Mírian (Direção 2.0, `kezor_sentinelas.py`) | Npcs/SentinelaMirian.fbx | 7 184 |
| Grade de ferro do cemitério (Direção 2.0, `kezor_grade.py`) | Environment/GradeFerro.fbx | 968 |
| Pilar da grade (Direção 2.0, `kezor_grade.py`) | Environment/PilarGrade.fbx | 1 184 |
| Estandarte da fúria (Direção 2.0, `kezor_estandartes.py`) | Environment/EstandarteFuria.fbx | 670 |
| Estandarte da muralha (Direção 2.0, `kezor_estandartes.py`) | Environment/EstandarteMuralha.fbx | 702 |
| Estandarte do vento (Direção 2.0, `kezor_estandartes.py`) | Environment/EstandarteVento.fbx | 822 |
| Pavês de Ossos (Direção 2.0, `kezor_escudos.py`) | Equip/Escudo_PavesOssos.fbx | 2 636 |
| Escudo do Sal Rubro (Direção 2.0, `kezor_escudos.py`) | Equip/Escudo_SalRubro.fbx | 456 |
| Escudo do Pântano Lúgubre (Direção 2.0, `kezor_escudos.py`) | Equip/Escudo_PantanoLugubre.fbx | 780 |
| Baluarte Partido (Direção 2.0, `kezor_escudos.py`) | Equip/Escudo_BaluarteRachado.fbx | 1 108 |
| Anel de Basalto (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AnelBasalto.fbx | 308 |
| Anel do Pulso Vivo (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AnelPulsoVivo.fbx | 452 |
| Anel da Maré Arcana (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AnelMareArcana.fbx | 692 |
| Anel da Brasa Afiada (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AnelBrasaAfiada.fbx | 198 |
| Amuleto do Lume (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AmuletoLume.fbx | 1 924 |
| Amuleto da Cinza Rúnica (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AmuletoCinzaRunica.fbx | 1 696 |
| Anel da Geada Rubra (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AnelGeadaRubra.fbx | 222 |
| Amuleto do Coração do Colosso (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AmuletoColosso.fbx | 1 814 |
| Anel do Ossário (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AnelOssario.fbx | 308 |
| Amuleto da Miragem de Sal (Direção 2.0, `kezor_joias.py`) | Loot/Joia_AmuletoMiragemSal.fbx | 1 824 |
| Selo do Rei Partido (Direção 2.0, `kezor_joias.py`) | Loot/Joia_SeloReiPartido.fbx | 268 |
| Costelas de fera colossal (Direção 2.0, `kezor_dunas.py`) | Environment/CostelasGigante.fbx | 2 158 |
| Crânio de fera colossal (Direção 2.0, `kezor_dunas.py`) | Environment/CranioGigante.fbx | 834 |
| Marco de arenito (Direção 2.0, `kezor_dunas.py`) | Environment/MarcoArenito.fbx | 344 |
| Arbusto seco (Direção 2.0, `kezor_dunas.py`) | Environment/ArbustoSeco.fbx | 1 172 |
| Ossos espalhados (Direção 2.0, `kezor_dunas.py`) | Environment/OssosEspalhados.fbx | 264 |
| Pinheiro nevado (Direção 2.0, `kezor_geada.py`) | Environment/PinheiroNevado.fbx | 702 |
| Tronco caído (Direção 2.0, `kezor_geada.py`) | Environment/TroncoCaido.fbx | 376 |
| Pedra nevada (Direção 2.0, `kezor_geada.py`) | Environment/PedraNevada.fbx | 152 |
| Cabeça de colosso (Direção 2.0, `kezor_geada.py`) | Environment/CabecaColosso.fbx | 456 |
| Árvore do brejo (Direção 2.0, `kezor_pantano.py`) | Environment/ArvoreMangue.fbx | 964 |
| Barco afundado (Direção 2.0, `kezor_pantano.py`) | Environment/BarcoAfundado.fbx | 916 |
| Palafita em ruína (Direção 2.0, `kezor_pantano.py`) | Environment/PalafitaRuina.fbx | 556 |
| Marco de estrada (Direção 2.0, `kezor_vale.py`) | Environment/MarcoEstrada.fbx | 420 |
| Placa de encruzilhada (Direção 2.0, `kezor_vale.py`) | Environment/PlacaEncruzilhada.fbx | 514 |
| Altar de beira de estrada (Direção 2.0, `kezor_vale.py`) | Environment/SantuarioBeira.fbx | 570 |
| Acampamento abandonado (Direção 2.0, `kezor_vale.py`) | Environment/AcampamentoAbandonado.fbx | 1 012 |
| Vigia de vidro negro (Direção 2.0, `kezor_cripta.py`) | Environment/EstatuaVigia.fbx | 410 |
| Cacos de vidro negro (Direção 2.0, `kezor_cripta.py`) | Environment/EstilhacosVidro.fbx | 174 |
| Entulho do cerco (Direção 2.0, `kezor_restos_cerco.py`) | Environment/EntulhoCerco.fbx | 628 |
| Catapulta quebrada (Direção 2.0, `kezor_restos_cerco.py`) | Environment/CatapultaQuebrada.fbx | 1 708 |
| Suporte de armas (Direção 2.0, `kezor_armas.py`) | Environment/SuporteArmas.fbx | 476 |
| Restos de luta (Direção 2.0, `kezor_armas.py`) | Environment/ArmasCaidas.fbx | 376 |
| Samambaia (Direção 2.0, `kezor_bosque.py`) | Environment/Samambaia.fbx | 888 |
| Flores do campo (Direção 2.0, `kezor_bosque.py`) | Environment/FloresCampo.fbx | 874 |
| Toco com musgo (Direção 2.0, `kezor_bosque.py`) | Environment/TocoMusgo.fbx | 450 |
| Tronco caído com musgo (Direção 2.0, `kezor_bosque.py`) | Environment/TroncoMusgo.fbx | 596 |
| Nenúfares (Direção 2.0, `kezor_brejo.py`) | Environment/NenufaresBrejo.fbx | 636 |
| Joelhos de raiz (Direção 2.0, `kezor_brejo.py`) | Environment/RaizesBrejo.fbx | 1 038 |
| Corvo (Direção 2.0, `kezor_corvo.py`, asas AsaE/AsaD separadas) | Environment/Corvo.fbx | 606 |
| Capim com geada (Direção 2.0, `kezor_chao_aberto.py`) | Environment/CapimGelado.fbx | 308 |
| Monte de neve (Direção 2.0, `kezor_chao_aberto.py`) | Environment/MonteNeve.fbx | 180 |
| Capim de duna (Direção 2.0, `kezor_chao_aberto.py`) | Environment/CapimDuna.fbx | 644 |
| Cervo e corça (Direção 2.0, `kezor_fauna.py`; Cabeca e Pata0..3 como filhos) | Environment/Cervo.fbx, Corca.fbx | 848 / 704 |
| Coelho (Direção 2.0, `kezor_fauna.py`) | Environment/Coelho.fbx | 724 |
| Sapo do brejo (Direção 2.0, `kezor_fauna.py`) | Environment/Sapo.fbx | 272 |
| Lagarto das dunas (Direção 2.0, `kezor_fauna.py`) | Environment/Lagarto.fbx | 240 |
| Lebre da neve (Direção 2.0, `kezor_fauna.py`) | Environment/LebreNeve.fbx | 724 |
| Cabra-montesa (Direção 2.0, `kezor_fauna.py`) | Environment/CabraMontes.fbx | 892 |
| Morcego das masmorras (Direção 2.0, `kezor_morcego.py`) | Environment/Morcego.fbx | 470 |
| Rato das masmorras (Direção 2.0, `kezor_fauna.py`) | Environment/Rato.fbx | 308 |
| Garça de pé (Direção 2.0, `kezor_garca.py`) | Environment/Garca.fbx | 436 |
| Garça em voo (Direção 2.0, `kezor_garca.py`) | Environment/GarcaVoo.fbx | 400 |
| Águia-das-rochas (Direção 2.0, `kezor_aguia.py`) | Environment/Aguia.fbx | 430 |
| Monte de feno (Direção 2.0, `kezor_feno_varal.py`, refeito) | Environment/Feno.fbx | 520 |
| Varal de quintal (Direção 2.0, `kezor_feno_varal.py`, refeito) | Environment/Varal.fbx | 441 |
| Mausoléu (Direção 2.0, `kezor_gotico.py`, camada gótica dos mapas) | Environment/Mausoleu.fbx | 3 024 |
| Estátua carpideira (Direção 2.0, `kezor_gotico.py`) | Environment/EstatuaCarpideira.fbx | 1 186 |
| Anjo do cemitério (Direção 2.0, `kezor_gotico.py`) | Environment/AnjoCemiterio.fbx | 1 666 |
| Lampião de ferro (Direção 2.0, `kezor_gotico.py`) | Environment/LampiaoFerro.fbx | 748 |
| Sarcófago (Direção 2.0, `kezor_gotico.py`, masmorras) | Environment/Sarcofago.fbx | 1 424 |
| Lápides 1–5 (Direção 2.0, `kezor_gotico2.py`, cemitérios) | Environment/Lapide1..5.fbx | 74–272 |
| Obelisco rúnico (Direção 2.0, `kezor_gotico2.py`) | Environment/ObeliscoRunico.fbx | 720 |
| Forca com gaiola (Direção 2.0, `kezor_gotico2.py`) | Environment/Forca.fbx | 682 |
| Candelabro (Direção 2.0, `kezor_gotico2.py`) | Environment/Candelabro.fbx | 652 |
| Estandarte rasgado (Direção 2.0, `kezor_gotico2.py`) | Environment/EstandarteRasgado.fbx | 416 |
| Braseiro gótico (Direção 2.0, `kezor_gotico2.py`) | Environment/BraseiroGotico.fbx | 326 |
| Arco ogival (Direção 2.0, `kezor_gotico3.py`, ruínas) | Environment/ArcoOgival.fbx | 684 |
| Arco ogival quebrado (Direção 2.0, `kezor_gotico3.py`) | Environment/ArcoOgivalQuebrado.fbx | 492 |
| Muro em ruína com lanceta (Direção 2.0, `kezor_gotico3.py`) | Environment/MuroRuina.fbx | 956 |
| Coluna partida / inteira (Direção 2.0, `kezor_gotico3.py`) | Environment/ColunaRuina.fbx, ColunaInteira.fbx | 548 / 1 044 |
| Caixão (Direção 2.0, `kezor_gotico3.py`) | Environment/Caixao.fbx | 148 |
| Pilha de crânios (Direção 2.0, `kezor_gotico3.py`) | Environment/PilhaCranios.fbx | 1 976 |
| Velas no chão (Direção 2.0, `kezor_gotico3.py`) | Environment/VelasChao.fbx | 640 |
| Pilar afogado (Direção 2.0, `kezor_afogador.py`, Pântano Lúgubre) | Environment/PilarAfogado.fbx | 832 |
| Altar do Afogador (Direção 2.0, `kezor_afogador.py`) | Environment/AltarAfogador.fbx | 2 012 |
| Mestra Oriel, dos Ofícios (Direção 2.0, `kezor_oficios.py`, anatomia v3 + mid poly) | Npcs/MestraOficios.fbx | 10 232 |
| Capitão Varek, da Fortaleza (Direção 2.0, `kezor_varek.py`, NPC do cerco; anatomia v3 + mid poly) | Npcs/CapitaoVarek.fbx | 10 928 |
| Irmã Vesna (Direção 2.0, `kezor_moradores.py`, moradora da vila) | Npcs/IrmaVesna.fbx | 6 260 |
| Cavalariço Doran (Direção 2.0, `kezor_moradores.py`) | Npcs/CavalaricoDoran.fbx | 6 760 |
| Velha Moira (Direção 2.0, `kezor_moradores.py`) | Npcs/VelhaMoira.fbx | 7 152 |
| Mestre Talo, o Escriba (Direção 2.0, `kezor_moradores.py`) | Npcs/MestreTalo.fbx | 8 126 |
| Pequeno Bento (Direção 2.0, `kezor_moradores.py`; o cliente reduz para 0,68) | Npcs/PequenoBento.fbx | 6 260 |
| Lodo Musgoso | Monsters/LodoMusgoso.fbx | 272 |
| Lobo Cinzento | Monsters/LoboCinzento.fbx | 384 |
| Aranha Tecelã | Monsters/AranhaTecela.fbx | 556 |
| Ossada Errante | Monsters/OssadaErrante.fbx | 684 |
| Golem de Basalto | Monsters/GolemDeBasalto.fbx | 632 |
| Cria das Cinzas | Monsters/CriaDasCinzas.fbx | 526 |
| Arauto das Cinzas | Monsters/ArautoDasCinzas.fbx | 854 |
| Casa de enxaimel | Environment/CasaEnxaimel.fbx | 880 |
| Torre de portão | Environment/TorrePortao.fbx | 364 |
| Segmento de muralha (4 m em X, lado de fora = frente) | Environment/MuralhaSegmento.fbx | 264 |
| Fonte de Brasas (+ Gem) | Environment/FonteDeBrasas.fbx | 432 |
| Pinheiro | Environment/Pinheiro.fbx | 68 |
| Árvore de copa | Environment/ArvoreCopa.fbx | 116 |
| Árvore morta (refeita na Direção 2.0, `kezor_mortas.py`) | Environment/ArvoreMorta.fbx | 1 667 |
| Toco do pântano (refeito na Direção 2.0, `kezor_mortas.py`) | Environment/TocoPantano.fbx | 616 |
| Pedra (refeita na Direção 2.0, `kezor_pedra.py`) | Environment/Pedra.fbx | 320 |

Pré-visualizações: `Art/previews/Classes.png`, `Npcs.png`, `Monsters.png` e `Environment.png`.

## Integração no Unity (etapa 2)
FBX em `Assets/Resources/Models/<Categoria>/` (o caminho antigo `Assets/Models` foi movido para cá). A tabela acima usa os
caminhos relativos a essa pasta. O kezor_export.py também grava a cor de vértice `Col` (sRGB do material; alfa < 0,5 nos materiais emissivos).

Feito e compilado sem erros, conforme o Logs/Editor.log de 21:49 (Kezor.Client, Kezor.Editor e os 21 FBX importados):
- `Assets/Scripts/Editor/ModelImportPostprocessor.cs`: escala 1, preserveHierarchy, sem animação/câmeras/luzes/materiais,
  Read/Write só em Environment. Conferido nos .meta.
- `Assets/Scripts/Client/ModelLibrary.cs`: `ModelLibrary` (Resources.Load com cache; troca os materiais pelo Kezor/LowPoly;
  `Rig()` monta o Rig por nome; Height pelos bounds), `StaticBatch` (combina malhas legíveis com TRS e tint) e `Spinner` (gema da fonte).
- `Models.cs`: Player, Npc e Monster tentam o FBX primeiro (mapas ClassModel, NpcModel e MonsterModels 1, 2, 3, 4, 5, 50, 51);
  Lodo com Bouncy, Arauto com Hover e orbes em ExtraLegs. Se não houver FBX, usa o procedural de antes. A arma do jogador é a do FBX
  da classe; quando a arma muda, o rig é recriado com o mesmo FBX.
- `WorldBuilder.cs`: muralha (28 segmentos, portões simétricos), 8 torres (escala 0,8, porta para a praça), casas (escala 0,78–0,90,
  mesma rotação do código), Fonte de Brasas instanciada com Spinner na gema, e natureza (pedra, pinheiro, copa, morta) combinada por
  chunk 4×4 com a mesma sequência aleatória de posição/rotação/escala e tint mais frio longe da vila. Fallback procedural por tipo.
- README.md, seção Arte, atualizada.

## Teste no jogo pelo UnityMCP (etapa 3, 21/11/2026)
UnityMCP ligado via HTTP em `127.0.0.1:8090`. Cena `Assets/Scenes/Kezor.unity` criada pelo menu **Kezor ▸ Criar cena do jogo (cliente)**,
Play em modo local (servidor embutido/loopback). Unity 6000.6.7f1.

Conferido no jogo:
- Console sem erros nem avisos do projeto.
- Personagem aparece, anda, ataca, sobe de nível e pega itens; monstros (Lodo, Lobo, Aranha, Ossada) e os 3 NPCs visíveis com nome.
- Frente dos FBX em **+Z**: personagem, NPCs e lobo vistos de frente com a câmera em +Z (viseira, escudo na mão esquerda, focinho).
- Muralha circular, 8 torres com a porta para a praça, Fonte de Brasas com a gema girando, natureza por chunk.
- HUD IMGUI: painel do personagem, minimapa, orbes de HP/MP, barra de skills, exp, chat, janela de ajuda, números de dano.

Corrigido:
- **Casas de costas para a praça**: a rotação apontava a frente (+Z, porta) para fora. Agora `yaw = -a - 90` (porta para o centro).
- **Sem colisão**: o jogador atravessava muralha, torres, casas e fonte. O `MapDefinition` agora guarda muralha (raio 16, 1,4 m),
  torres, casas, fonte e postes como obstáculos; o servidor bloqueia o passo, desvia girando a direção (contorna círculos)
  e atravessa a muralha só pelos portões (`Steer` escolhe o portão). O `WorldBuilder` lê casas e torres desses mesmos dados.
- **Teste TcpEndToEnd falhava só no Unity**: os `await` do `TcpServerHost` voltavam para a thread principal (contexto de sincronização
  da Unity), presa no teste. Agora usam `ConfigureAwait(false)`; no modo Host isso também tira a latência de um frame.
- **Chat cortava mensagens longas** e cobria o orbe de HP: agora quebra linha e fica acima dos orbes.
- Avisos do compilador: `FindObjectsSortMode` obsoleto no Unity 6.6 (com `#if`) e campo `Rig` não serializável.
- Testes: 43/43 no Unity (EditMode) e no `dotnet test`. Novo teste `WallBlocksAndGatesRoute`; `MovementIsServerSideAndSpeedLimited`
  agora parte da linha do portão leste (antes andava 50 m em linha reta através da muralha).

Capturas: `Art/previews/ingame_cidade.png` (praça com HUD), `ingame_combate.png` (luta com Lodo, dano e barra de vida),
`ingame_visao_geral.png` (vila de cima, sem HUD).

## Ajustes da vila (etapa 4, 21/11/2026)
- **Casas fora das estradas:** 7 casas em ângulos fixos (62°, 116°, 154°, 206°, 240°, 300°, 334°), todas a 26° ou mais do eixo
  de um portão e longe da barraca da Tália e da forja do Bram. Os 8 postes de lanterna giraram 22,5° para sair do meio das ruas.
  Tudo fica no `MapDefinition` (colisão do servidor) e o `WorldBuilder` desenha a partir dos mesmos dados.
  Novo teste `EveryGateHasAClearRoadToTheSquare`: faixa de 2,4 m livre do lado de fora de cada portão até a praça, e o herói
  atravessa em linha reta no tempo da distância.
- **Câmera não perde o herói:** o shader `Kezor/LowPoly` ganhou `_Occluder` e o global `_KezorSeeTarget` (posto pela `IsoCamera`).
  Nas malhas da vila e da natureza (material `KezorLook.OccluderMaterial`), o que fica num cilindro de ~3 m entre a câmera e o
  herói vira pontilhado (Bayer 4×4, até ~90% recortado), sem ordenar transparência e funcionando nas malhas combinadas.
  Personagens, monstros e terreno não são recortados.
- **Telhados variados:** o vermelho do telhado da CasaEnxaimel é trocado por vértice (vermelho, ardósia, musgo, telha queimada).
- Testes: 44/44 no Unity e no `dotnet test`.

Capturas: `Art/previews/ingame_visao_geral_v2.png` (estradas livres, telhados), `ingame_oclusao_v2.png` (herói atrás da muralha
sul, visto pelo recorte), `ingame_cidade_v2.png` (praça com HUD).

## Equipamento visível, asas, montarias e mascotes (etapa 5, 21/11/2026)
Tudo original de Kezor (nomes, modelos e itens). Script novo: `Art/scripts/kezor_equip.py` (rodar depois de lib, humans e monsters;
`build_all()` cria os modelos e `export_all(only=...)` do kezor_export exporta só eles). 53 modelos, salvos no `.blend`:
- **Corpos base sem equipamento**: `Classes/<Classe>Base.fbx` (cabelo à mostra, roupa simples da cor da classe).
  O cliente usa o modelo antigo (já armado) só se o Base não existir.
- **Peças** em `Equip/`: conjuntos Couro, Escamas e Rúnica (elmo, armadura, calças, luvas e botas, com L/R), Véu (capuz, túnica,
  sandálias), 13 armas (inclui as 3 épicas) e 2 escudos. Cada peça tem a malha `Piece` com o pivô na articulação
  (Head, Body, ArmL/ArmR, LegL/LegR). O arco vai na mão esquerda.
- **Asas** em `Wings/` (Cinza, Crepúsculo, Brasalume): `Wings` → `WingL`/`WingR`, que batem.
- **Montarias** em `Mounts/` (Lagarto de Basalto, Lobo de Brasas): Body → Head, Tail, Leg0..3, com sela e brasas emissivas.
- **Mascotes** em `Pets/` (Diabrete de Cinza com asas, Lume Guardião com 3 orbes).

Regras no servidor (Core): slots `Wings`, `Mount` e `Pet`; asas dão dano/absorção/defesa e crescem com runas; montaria com `MOUNT`
(tecla R) e velocidade validada no servidor (desmonta ao atacar, cair ou tirar a montaria); Diabrete recolhe itens a 6 m e dá +10% de ouro;
Lume dá +15 de defesa e −5% de dano; 3 receitas de asas na Forja Arcana com a Pena de Brasa; 3 armas épicas (uma por classe);
absorção limitada a 80%; `GM ITEM <id> [nível]`. A aparência vai no `@S` (classe `Appearance`) e os outros jogadores veem tudo.

Cliente: `Gear.cs` pendura as peças no rig, liga o brilho de runa (propriedades `_Glow`/`_GlowColor` novas no shader, pulsando),
faíscas (ParticleSystem com o próprio material Kezor e cor emissiva; foi preciso ligar o módulo embutido
`com.unity.modules.particlesystem`), aura Ascendente, rastro (TrailRenderer) das armas épicas no golpe, asas batendo, montaria
(o cavaleiro senta na sela e quem anda é a montaria) e o mascote que segue por cima do ombro. O inventário ganhou os 3 slots.

Testes: 50/50 no Unity e no `dotnet test` (novo `GearTests.cs`: aparência no snapshot, asas, forja de asas, montaria, mascotes, épicas).

Capturas (Play pelo UnityMCP, modo local, com outros 2 jogadores no servidor embutido):
`Art/previews/equip_sem_item.png` (herói sem nada), `equip_equipado.png` (Rúnica + Fendente Rubro +15 + escudo +13 Ascendente
+ Asas de Brasalume +9), `equip_grupo.png` (os 3 heróis), `equip_asas.png` (os 3 tiers de asas de costas),
`equip_montaria.png` (Patrulheiro no Lobo de Brasas), `equip_pets.png` (Lume Guardião e Diabrete), `equip_combate_hud.png`
(golpe com HUD e os 10 slots no inventário).

## Marco 2: conjuntos, mapas, baú e contas (etapa 6, 22/11/2026)
Tudo original de Kezor. Scripts novos do Blender: `Art/scripts/kezor_world2.py` (Ilsa, baú, portal) e
`Art/scripts/kezor_world2_maps.py` (8 monstros e 6 peças de cenário); rodar depois de lib, humans, monsters, env e equip.
- **Conjuntos**: Placas Rúnicas e Véu agora têm 5 peças (itens 132, 133, 142, 143, 144; modelos Véu de calças/luvas novos).
  Bônus de conjunto completo (`ArmorSets`): Couro, Escamas, Véu e Placas Rúnicas.
- **Vários mapas** (`MapDefinition.CreateAll`): Vale de Brasalume (1), Pântano de Turfa Negra (2, nível 20+) e
  Cripta de Vidro Negro (3, nível 45+). Cada personagem, monstro e item tem `MapId`; snapshots, combate, grupo e aggro são por mapa.
  Portais (arco `PortalArco` com vórtice da cor do destino) e `WARP <código>` com custo e nível mínimo; morrer leva à vila.
  **A*** (`Pathfinder`, grade de 1 m) substituiu o desvio local: o herói contorna casas, poças e paredes de masmorra.
- **Pântano**: poças de turfa intransponíveis, árvores mortas, tocos, juncos e cogumelos fátuos; névoa verde.
  Monstros: Rastejante da Turfa, Bruxa do Junco, Carniçal Afogado, Mariposa Fátua (voa, asas batendo).
- **Cripta**: chão de ladrilhos só nos salões/corredores (`Floors`), paredes automáticas nas bordas, pilares, cristais e trono.
  Monstros: Sentinela de Vidro, Aranha de Obsidiana, Espectro Vítreo; chefe Soberano de Vidro Negro (drop garantido de arma épica ou asas).
- **Baú da cidade** (`Vault`, 8×15 + ouro até 2 bi): NPC Ilsa, a Guardiã, e baú de ferro na praça; comandos `VAULT/VPUT/VTAKE/VGOLDIN/VGOLDOUT/VCLOSE`,
  mensagem `@VAULT`; janela no HUD com arrastar entre baú e mochila. Itens `Bound` não entram.
- **Contas**: `REGISTER/AUTH/CHARS/PLAY`, até 3 personagens por conta, senha PBKDF2-SHA256 (120 000 iterações, sal de 16 bytes).
  O baú é da conta (compartilhado). Saves em JSON (`JsonFileRepository`, gravação atômica) no servidor dedicado: ao desconectar,
  a cada 60 s e ao desligar (Ctrl+C). O modo local continua como convidado. Tela de login/seleção de personagem no cliente.
- Testes: 71/71 no Unity e no `dotnet test` (novos: SetTests, MapTests, VaultTests, AccountTests).

Capturas: `Art/previews/bau.png`, `bau_ilsa.png`, `m2_portais.png`, `m2_pantano.png`, `m2_pantano_monstros.png`, `m2_cripta.png`,
`m2_cripta_trono.png`, `m2_morte_volta_vila.png`, `m2_login_personagens.png` (servidor dedicado real), `m2_online_jogando.png`
(depois de reiniciar o servidor: nível, ouro e posição voltaram do save).

## Marco 3: IA dos monstros, troca e guildas (etapa 7, 22/11/2026)
- **IA com A***: perseguição e volta ao ponto de origem usam o mesmo A* dos jogadores (`StepMonster`, recalcula quando o alvo anda
  1,5 m ou a cada 1 s). Contorna quinas da Cripta sem entrar na parede; leash de 16 m; se travar no caminho de volta, reaparece no spawn.
- **Troca segura** (`GameServer.Trade.cs`): `TRADE <nome>` (até 4 m), `ACCEPT/DECLINE`, `ADD/REMOVE <slot>`, `GOLD <n>`, `LOCK` (passo 1),
  `CONFIRM` (passo 2, só com os dois travados), `CANCEL`. Qualquer mudança — inclusive no item oferecido (usar parte da pilha, guardar no baú) —
  destrava os dois. Na confirmação o servidor revalida itens, ouro e espaço e troca tudo de uma vez; se algo falhar, nada muda.
  Afastar-se (mais de 6 m), trocar de mapa, cair ou sair cancela. Itens vinculados não são trocáveis. Mensagem `@TRADE`.
  Cliente: tecla **T** sobre outro jogador (ou `/trade Nome`), aviso com Aceitar/Recusar, janela ao lado da mochila.
- **Guildas** (`Guilds.cs`, `GameServer.Guild.cs`): fundar com **Hadrik, o Arauto das Guildas** (praça; nível 50, 500 mil de ouro),
  convidar (líder/oficial), aceitar, sair (a liderança passa ao oficial), expulsar (só cargo menor), promover/rebaixar (líder), dissolver.
  Chat de guilda `/g texto`. O nome da guilda vai no snapshot e aparece acima do herói para todos. Salvas em `guilds/<nome>.json`.
  Janela da guilda na tecla **G**. Modelo do Hadrik com estandarte (Blender, `kezor_world2.py`).
- Testes: 82/82 no Unity e no `dotnet test` (novos: MonsterAiTests, TradeTests, GuildTests).

Capturas: `Art/previews/m3_guilda.png` (3 heróis da guilda Brasaviva com o nome acima, janela de cargos e chat de guilda),
`m3_troca.png` (troca com itens dos dois lados, ouro e o parceiro já confirmado).

## Marco 4: loja pessoal, ranking e guerra de guildas (etapa 8, 22/11/2026)
- **Loja pessoal** (`GameServer.Shop.cs`): `SHOP ADD <slot> <preço>`, `SHOP OPEN <nome>` (só na vila; o herói fica parado — andar,
  atacar e pegar itens pedem para fechar), `SHOP REMOVE`, `SHOP CLOSE`, `SHOP VIEW <jogador>` (até 6 m) e `SHOP BUY <jogador> <slot> <preço>`.
  A compra confere item no mesmo espaço (`ReferenceEquals`), o preço anunciado (protege contra trocar o preço na última hora), ouro e
  mochila, e troca tudo de uma vez. A loja fecha se o dono sair da vila, cair, desconectar ou vender tudo. Mensagem `@PSHOP`.
  O nome da loja vai no snapshot e aparece numa placa acima do vendedor. Cliente: tecla **B** monta a barraca (duplo clique na mochila anuncia);
  clicar num vendedor abre a vitrine.
- **Ranking** (`Ranking.cs`): resumo de cada personagem (classe, nível, renascimentos, experiência) atualizado ao entrar, ao subir de nível e ao salvar;
  pontuação = 400 × renascimentos + nível. `RANKING GERAL|GUA|ARC|PAT|GUILDAS` manda `@RANK` (top 10) e responde a sua posição.
  Guildas: soma dos membros + 1000 por vitória em guerra. Salvo em `ranking.json` (reconstruído dos saves se faltar). Janela na tecla **K**.
- **Guerra de guildas** (`GameServer.War.cs`): `GUILD WAR <guilda>` (líder), `GUILD WARACCEPT/WARDECLINE` (líder do outro lado, 2 min),
  `GUILD WARINFO`. 10 minutos; cada abate entre as duas guildas fora da vila vale 1 ponto e não dá infâmia. No fim, o servidor anuncia
  o vencedor e grava vitória/derrota/empate na guilda (salvo). Faixa de placar e tempo no topo da tela; guilda inimiga em vermelho.
- Testes: 89/89 no Unity e no `dotnet test` (novos: ShopTests, RankingWarTests).

Capturas: `Art/previews/m4_loja.png` (placas "Bazar da Mirela" e "Escudos do Toran" e a vitrine), `m4_guerra.png` (placar Brasaviva 2 x 0 Corvos),
`m4_ranking.png` (geral) e `m4_ranking_guildas.png` (Brasaviva com 1 vitória).

## 4 classes novas originais (etapa 9, 22/11/2026)
- **Lâmina Arcana** (híbrida espada+magia), **Comandante do Estandarte** (lança, estandartes com aura de grupo, ordens em área),
  **Invocadora de Ecos** (até 2 ecos aliados com A*, maldições de lentidão e dano contínuo) e **Punho de Brasa** (manoplas,
  ataque a cada 0,5 s, Fluxo de Brasa). Todas originais do Kezor; números em `docs/DESIGN.md`.
- Cada classe: 6 skills, conjunto de 5 peças (Trama Arcana, Bastião, Véu dos Ecos, Couro Ígneo), 3 armas e 1 épica com rastro
  (Lâmina Astral Partida, Haste do Juramento Solar, Sino do Silêncio Eterno, Núcleo de Brasa Viva).
- Blender (`Art/scripts/kezor_classes2.py`): 4 corpos base (o Comandante leva o estandarte nas costas), 4 conjuntos × 8 peças,
  16 armas (manoplas com par _L para a mão esquerda) e os ecos Sombrio e Luminoso — 58 FBX.
- Cliente: criação em grade com as 7 classes (local e online), ranking com aba por classe, barra de 6 skills com ícones desenhados
  em código (`SkillIcons.cs`), estandarte com mastro, bandeira e anel de aura, nome verde nos ecos (fora da mira), efeitos de CAST,
  projétil da Invocadora e "FLUXO!" no Punho.
- Play pelo UnityMCP com as 4 novas (nível 120, épica +11 e conjunto +9) e as 3 antigas (nível 40): sem erros no console.
  Correções achadas no teste:
  - buff/estandarte/eco pedidos durante o ataque automático respondiam "aguarde" e se perdiam: agora entram numa fila (`PendingUtility`);
  - com a fila, a simulação passou a lançar os buffs de verdade: Invocadora subiu para 1,61× e Lâmina para 1,38×; reequilibrado
    (força dos ecos ENE/60 → ENE/110, Lâmina Ressonante +20% → +15%): Lâmina 165, Invocadora 146 contra média 125;
  - rótulos de estandartes no mesmo lugar se sobrepunham: escalonados por tipo;
  - ranking por classe dizia "você está em 0º lugar" para quem não é da classe.
- Ajustes finais: as peças e armas da Invocadora agora exigem energia como requisito principal; a força ficou baixa
  (0 a 10, ou seja, até 14 no +15), e a Invocadora com a força inicial (15) usa tudo. Fluxo de Brasa testado no Play contra o Arauto das Cinzas
  (`/gm event`): "FLUXO!" com golpe Combo de 417 (`classes_punho_fluxo.png`).
- Testes: 100/100 no Unity e no `dotnet test` (novos: ClassTests, com simulação de DPS, fila de skills e requisitos da Invocadora).

Capturas: `Art/previews/classes_criacao.png` (7 classes), `classes_lamina.png` (Lâmina Ressonante + Maré de Lâminas),
`classes_comandante.png` e `classes_comandante_estandartes.png` (estandartes com aura), `classes_invocadora.png` (dois ecos aliados),
`classes_punho.png` (manoplas épicas), `classes_ranking.png` (abas por classe) e `classes_antigas_patrulheiro.png`.

## Design e interface (etapa 10, 22/11/2026)
Estilo próprio do Kezor (fantasia sombria de brasa e cinza, cantos chanfrados); nada copia a interface de outro jogo.
- **Guia visual** em `docs/UI_GUIDE.md`: paleta (tokens USS), tipografia, espaçamentos, estados e componentes. Fontes **Cinzel**
  (títulos) e **Inter** (texto) em `Assets/Resources/Fonts`, licença SIL OFL 1.1 junto.
- **Arte desenhada em código** (`UiRaster` + `UiArtBaker`, menu Kezor ▸ Gerar arte da UI): molduras, faixa de título, botões em
  4 estados, slots, abas, campos, anel das orbes com gemas de brasa, vidro, moldura do minimapa, chapa da barra, toast, silhueta
  do herói e 14 glifos de menu. Tema em `Assets/Resources/UI/Kezor.uss`.
- **UI Toolkit** (`Assets/Scripts/Client/UI`): só apresentação; lê o `ClientState` e chama ações do `KezorGame`
  (`KezorGame.UiBridge.cs`). O IMGUI antigo foi removido. Escala pela altura (referência 1600×900) vezes a opção do jogador.
- **HUD**: quadro do herói, buffs com timer (o servidor agora manda buffs, auras e recargas no `@ME`), grupo, quadro do alvo,
  minimapa redondo com relevo, orbes com líquido animado, 6 skills com recarga radial e avisos, poções, exp segmentada, menu,
  chat com abas e toasts; nomes e números de dano em UI Toolkit.
- **Janelas** (14): personagem, inventário com silhueta e 10 slots, baú, troca, loja do NPC, forja, grupo, guilda, ranking,
  minha loja, vitrine, mapa e viagem, opções (escala, minimapa, volume, qualidade, FPS, VSync, tela cheia, teclas) e ajuda.
  Arrastam pelo título, guardam a posição, fecham no X ou Esc. Tooltip rico com conjunto e comparação; arrastar e soltar.
- **Telas de entrada**: login/conta, criação e seleção com o herói 3D girando num pedestal (RenderTexture, arrastar gira,
  opção de ver o equipamento da classe) e tela de carregamento entre mapas com dica.
- **Ícones** (`IconBaker`, menu Kezor ▸ Gerar ícones): 94 itens renderizados dos próprios FBX (armas na diagonal, contorno
  escuro) e poções/runas em 2D; 33 skills com emblema da classe e símbolo do tipo. Atlas 128 px + mapa de recortes.
- Testes: 101/101 no Unity e no `dotnet test` (novo: buffs e recargas chegam ao cliente). Play em 1080p e 1440p.
- `Build/ClientCheck` agora compila contra as DLLs do Unity 6 instalado.

Capturas (antes → depois): `ui_antes_hud.png` → `ui_depois_hud_1080p.png`, `ui_depois_hud_1440p.png`, `ui_depois_hud_pantano_1440p.png`;
`ui_antes_janelas.png` → `ui_depois_janelas.png`, `ui_depois_bau.png`; `ui_antes_criacao.png` → `ui_depois_criacao.png`,
`ui_depois_login.png`; carregamento: `ui_depois_carregamento.png`, `ui_depois_carregamento_pantano.png`.

## Heróis v2, inventário em grade e HUD em barra (etapa 11, 22/11/2026)
Convenções clássicas do gênero com arte própria do Kezor (sem copiar a interface de outro jogo).
- **Heróis v2 no Blender** (`Art/scripts/kezor_heroes2.py`): os 7 corpos base passaram de ~340 para ~4.000 triângulos,
  todas as arestas chanfradas, rosto completo (maxilar, queixo, nariz, sobrancelhas, olhos com íris, orelhas, boca), cabelo por
  classe, mãos com dedos e polegar, ombros, cotovelos, joelheiras, botas com dobra/biqueira/sola, cinto com fivela e bolsa,
  placas no peito; 3–4 tons por material. Pivôs e partes iguais: equipamento visível e animações continuam funcionando.
- **Equipamento v2**: os 8 conjuntos ganharam detalhes por estilo (ombreiras em camadas com friso e rebites, gorjal, emblema,
  placa das costas, escamas, crista, malar, protetor nasal, ponta de capuz, nós dos dedos, punhos, biqueiras, coxotes,
  joelheiras) e todas as peças e armas ganharam chanfro. **AO assado** (Cycles) nas cores de vértice; 106 FBX exportados.
- **Inventário em grade**: `Inventory` com casas e tamanho por item (`ItemSize`), mochila 8×8 e baú 8×15, encaixe, mover
  (`IMOVE`/`VMOVE`), casa de destino no `VPUT`/`VTAKE`, troca com simulação de espaço, equipar que desfaz se não couber,
  migração de saves (reempacota; sobra vai para o baú). Cliente: `GridView` com prévia verde/vermelha ao arrastar;
  ícones renderizados no formato de cada item (96 px por casa). 8 testes novos (`InventoryGridTests`).
- **HUD v3**: barra única na base com orbes nos berços das pontas, skills e poções no centro, menu nos dois lados e
  experiência segmentada embaixo (arte nova `hudbar` e `cradle`).
- Testes: 109/109 no Unity e no `dotnet test`. Play em 1080p.

Renders/capturas: `herois_v2_antes.png`, `herois_v2_depois.png`, `herois_v2_equipados.png`, `hud_v3_hud.png`,
`hud_v3_inventario.png`, `hud_v3_bau.png`, `hud_v3_arrastar.png`.

## Estilo heroico (etapa 12, 22/11/2026)
Direção em `docs/ESTILO_REFERENCIA.md` (princípios gerais do gênero, motivos próprios: brasa, cinza, runas; nenhuma
referência a arquivos de outros jogos).
- **Conjuntos v3** (`Art/scripts/kezor_style3.py`): ombreiras grandes em 3–4 placas com aro, filigrana e rebite de runa,
  chama de brasa erguida nos pesados, gorjal alto, peitoral com filigrana e emblema, **capa em três painéis com brasão de
  brasa**, tabardo, elmos marcantes por estilo, punhos em sino, biqueiras de metal; contraste metal polido × couro/tecido
  fosco na cor de vértice. 64 peças reexportadas.
- **Interface em metal trabalhado**: molduras com cantos de filigrana, títulos centralizados em Cinzel com brasão,
  brasão central na barra, orbes de 172 px com anel de 24 facetas, cravos e coroa de chama.
- **Efeitos**: refino +11/+13/+15 bem mais forte, aura no chão (1 ou 2 anéis girando + faíscas), épicas com dois sistemas
  de faíscas e rastro mais largo, asas 30% maiores.
- Testes: 109/109. Capturas: `estilo_antes_*.png` → `estilo_depois_herois.png`, `estilo_depois_herois_costas.png`,
  `estilo_depois_hud.png`, `estilo_depois_janelas.png`.

## Seleção em fileira (etapa 13, 22/11/2026)
- **Cena noturna original** `Environment/SelecaoPatio` (`Art/scripts/kezor_select.py`, ~12k tris): pátio de lajes,
  muralha de basalto com pontas de ferro e torres, quatro braseiros com fogo animado e faíscas, árvores mortas, degraus.
- Até **5 heróis por conta** (era 3) lado a lado, com modelo real, equipamento, asas, brilho de refino e animação parada;
  cada um ocupa ~25% da altura da tela.
- **Placa** sobre cada herói: nome, guilda e cargo, classe, nível, renascimentos; "Vazio" nos lugares livres (clique abre
  a criação). Clique seleciona (anel de brasa girando no chão, leve zoom); duplo clique ou Enter entra; setas trocam.
- **Criar** e **Menu** (opções, sair da conta, fechar o jogo) à esquerda; **Apagar** e **Entrar** à direita. Apagar pede o
  nome digitado e o servidor confere (`DELCHAR nome nome`; não apaga dentro do mundo nem líder de guilda).
- `CHARS` agora traz `nome:classe:nível:renascimentos:guilda:cargo:aparência`; igual nos modos local, LAN e servidor.
- Testes: 112/112 (3 novos em `CharacterSelectTests`). Capturas: `selecao_fileira.png`, `selecao_apagar.png`,
  `selecao_vazio.png`, `selecao_criar.png`.

## Escala e brilho (etapa 14, 22/11/2026)
- **Vila 1,5× maior** em volta do herói: muralha (raio 24, 5,6 m de altura), torres, casas, fonte, postes de lanterna novos
  (4 m, com braço e lanterna), baú, portais (arco 1,8×) e as bancas da Tália e do Bram. Árvores 1,75× (5–12 m), pedras,
  tocos e pilares da cripta também cresceram. Colisão, posições de NPCs, área segura, portais e grupos de monstros perto
  da vila acompanham (`MapDefinition.TownScale`); alcance do baú e da guilda 6,5 m; AOI 60 m.
- **Câmera alta**: 50°, distância padrão 32 m, zoom entre 20 e 44 m.
- **Noite com braseiros**: luar azul; 8 braseiros nos portões (com colisão), postes, forja, fonte e portais iluminam o
  entorno com luzes locais no shader (as 8 mais próximas, com tremulação de chama).
- **HDR + bloom**: refino +11/+13/+15, armas épicas, asas de Brasalume e faíscas passam de 1 no buffer HDR; bloom próprio
  (pré-filtro com joelho, 6 níveis, ombro suave). Opções: liga/desliga e intensidade 0–200%.
- `GM TP x z` para capturas. Teste novo `TownScaleKeepsNpcsChestPortalsAndBraziersCoherent`; 113/113.
- Capturas: `escala_antes.png` → `escala_depois.png`, `escala_portao.png`, `escala_brilho_depois.png`,
  `escala_brilho_sem_bloom.png`.
- A HUD mais escura e discreta, com botões pequenos nos cantos, entra junto da HUD v4 (etapa seguinte), que refaz a barra.

## Inventário v4 (etapa 15, 22/11/2026)
- **Painel alto preso à direita**. No bloco de equipamento cada slot tem o formato do que recebe: arma e escudo 2×3,
  armadura 2×3, asas 3×2, elmo, luvas, calças e botas 2×2, joias, mascote e montaria 1×1. A disposição é mascote/montaria,
  amuleto, elmo e asas no alto; arma, anel, armadura, anel e escudo no meio; luvas, calças e botas embaixo. Slot vazio mostra
  uma silhueta-guia (12 desenhos novos em `UiArtBaker`).
- Mochila 8×8 com números de pilha grandes, fundo na cor da raridade (raro azul, refinado dourado, épico laranja,
  Ascendente verde) e contador de casas livres. Rodapé com ouro e os botões Reparar, Forja, Compactar/Expandir e Fechar.
- **Joias novas** no servidor: slots Amuleto, Anel 1 e Anel 2; 4 anéis e 2 amuletos (vida, mana, resistência, dano), com
  drop, loja, salvamento, protocolo e ícones 2D próprios. Tooltip mostra os atributos.
- Testes: `JewelryTests` (3); 116/116. Captura: `inventario_v4.png`.

## HUD v4 (etapa 16, 22/11/2026)
- As orbes saíram. No lugar entraram os **Cristais de Vida e Mana**: gema hexagonal com engaste de bronze, líquido com
  superfície ondulando, facetas e borda de brasa pulsando com pouca vida.
- **Vigor** e **Escudo** são mecânicas novas no servidor (ver `docs/DESIGN.md`), com barras verticais finas ao lado dos cristais.
- **Atalhos Q W E R** de consumível: arrastar da mochila, total na mochila, validação no servidor, salvos por personagem.
- Skills 1–5 e o slot de **magia ativa** (botão direito), menu de 8 botões quadrados pequenos, experiência em 20
  segmentos com dica. Base escura e discreta (fundo quase preto com filete de bronze).
- O mapeamento do teclado do Input System passou a cobrir todas as letras e números. Antes G, K, B, O, T e as skills 5 e 6
  não respondiam.
- Testes: `VitalsTests` (4). O simulador de DPS passou a respeitar o vigor; 120/120. Captura: `hud_v4.png`.

## Árvore da Ascensão (etapa 17, 22/11/2026)
- Ascensão permanente liberada no nível 400, com curva própria, 1 ponto por nível e máximo 200 (regras no `docs/DESIGN.md`).
- 3 ramos por classe, com 15 nós cada: Bastião, Fúria e o ramo exclusivo da classe. São 7 ramos de classe com nomes próprios.
  Os nós têm ranks, pré-requisitos e linhas liberadas por pontos.
- Protocolo LEARN/RESET (redistribuição custa ouro), `@ASC` para o cliente e salvamento no personagem.
- Janela de tela cheia na tecla A, com 13 emblemas novos (um por efeito) tingidos pela cor do ramo. Aprendido fica dourado,
  disponível fica em brasa e trancado fica apagado.
- Testes: `AscensionTests` (4); 124/124. Captura: `ascensao.png`.

## Login com lista de servidores (etapa 18, 22/11/2026)
- Tela nova: fundo 3D cinematográfico, logotipo e painel pequeno com Local, LAN e os servidores do `servers.json`.
  Mostra canais, status por ping TCP (comando STATUS), população e latência. Fluxo servidor → conta → seleção, lembrando
  o último servidor e a conta (sem a senha). Menu com Opções, Créditos e Sair. Nome, canal e limite do dedicado são configuráveis.
- Correção: as chamas dos braseiros da seleção perdiam o pivô na importação (apareciam todas no centro). Também ajustei o
  bloom e a luz da seleção, para os heróis +15 não estourarem.
- Testes: `ServerListTests` (4: parser, STATUS, servidor lotado, ping TCP real); 128/128.
- Capturas: `login_servidores.png` (com o servidor dedicado de verdade rodando), `login_conta.png`,
  `login_selecao_servidor.png`, `login_creditos.png` e `selecao_fileira.png` (refeita).

## Seleção v2 (etapa 19, 22/11/2026)
- Seguindo o formato de referência do dono (convenção do gênero, arte e cena próprias do Kezor):
  - plano aberto e escuro, heróis menores na faixa de baixo, mais espaçados (passo 2,6 m);
  - cena nova `SelecaoPatio` v2: portão rúnico de basalto com grade, braseiros em pilares, escadarias laterais e mais árvores mortas;
  - placas compactas logo acima da cabeça: nome, (guilda · cargo), classe e nível, renascimentos;
  - botões pequenos nos cantos: Criar e Menu à esquerda, Apagar e Entrar à direita.
- Captura: `selecao_v2.png`.
- Ajuste seguinte: faixa escura fina na base com os botões pequenos, heróis a 86% (~17% da altura), câmera um pouco mais longe e bloom mais forte no palco escuro (refino alto, épicas e asas). Captura: `selecao_v3.png`.

## Inventário v5 (etapa 20, 22/11/2026)
- Seguindo o formato de referência do dono (convenção do gênero, com arte própria):
  - painel "Equipamento" alto, colado na borda direita e no topo;
  - slots: mascote, amuleto, elmo e asas em cima; arma, montaria, armadura e escudo no meio; luvas, anel, calças, anel e botas embaixo;
  - slot ocupado em carvão com borda na cor da raridade (paleta do Kezor); vazio cinza com silhueta-guia;
  - mochila 8×8 com fundo dos itens em carvão quente e números de pilha grandes no canto de cima;
  - caixa de ouro com valor grande; botões quadrados: X para fechar à esquerda; reparar, forja e compactar/expandir (brasa) à direita. Só a estrutura segue a referência; cores e acabamento são do Kezor.
- Captura: `inventario_v5.png`.

## HUD v5 (etapa 21, 22/11/2026)
- A estrutura segue a referência do dono e a paleta é do Kezor.
- Barra única e compacta, nesta ordem: atalhos Q W E R de poção (com o total), Cristal de Vida com o número, barra vertical
  de Vigor com o número embaixo, skills 1–5, magia ativa (moldura em âmbar, botão direito), barra vertical de Escudo com o
  número embaixo, Cristal de Mana e uma fileira de 5 botões quadrados (Inventário, Personagem, Guilda, Ascensão, Opções).
- Experiência em segmentos finos embaixo da barra, com a porcentagem no fim e o detalhe na dica.
- Ranking (K), mapa (M), grupo (P) e ajuda (H) seguem nas teclas.
- Captura: `hud_v5.png`.

## Árvore da Ascensão v2 (etapa 22, 22/11/2026)
- A estrutura segue a referência do dono e a paleta é do Kezor.
- Cabeçalho em caixas: classe, nível de Ascensão, pontos de Ascensão, experiência em % e Redistribuir.
- Três colunas com o título do ramo e os pontos gastos ("Bastião: 12"). Cada nó é uma carta de emblema com a caixinha do
  rank ao lado (âmbar no máximo) e uma seta de brasa até o nó de baixo quando aprendido.
- A janela fica acima da HUD, que continua visível.
- Captura: `ascensao_v2.png`.

## Itens por clique e câmera v2 (etapa 23, 22/11/2026)
- **Clique para pegar, clique para soltar**. O 1º clique esquerdo prende o item ao cursor, no tamanho da grade e com prévia
  verde/vermelha. O 2º clique solta na casa ou slot sob o cursor (mochila, equipamento, baú, troca, loja ou atalhos Q W E R).
  - Em cima de um item do mesmo tamanho, os dois trocam e o antigo vai para o cursor (`IMOVE`/`VMOVE` respondem `OK troca n`).
  - Clique no chão do mundo larga o item (`DROP`), pedindo confirmação se ele for valioso. Esc ou clique direito devolve.
  - Duplo clique e clique direito ainda equipam ou usam. O arrastar antigo saiu.
  - Com item no cursor, cliques não andam nem atacam. O servidor valida cada movimento; se recusar, o item continua na mão.
- **Câmera**: nada reseta mais rotação e zoom. A causa era a vista do herói refeita (troca de item, mapa) zerar distância e
  ângulo, e o passeio do login mexer no mesmo ângulo. Rotação e zoom ficam salvos (`kz.camYaw`, `kz.camDist`) e valem entre
  mapas e ao relogar. Só a tecla **Home** volta ao padrão.
- **Zoom**: padrão a 30 m e 50°, com o herói em ~10% da altura em 1080p. Limites de 16 a 36 m e rolagem suave.
- Testes: `ItemHandTests` (5); 133/133. Capturas: `camera_v2.png`, `inventario_clique.png`.
- **Correção: o herói não se mexe ao trocar equipamento.**
  - Causa: ao mudar o visual, a vista do herói era destruída e recriada na posição do último snapshot, olhando para +Z e com
    a animação zerada. Por isso ele virava, dava um pulinho e a câmera "encaixava" de novo.
  - Agora a vista nova herda a posição já interpolada, a direção, a passada e a fase da antiga, e a câmera não encaixa.
  - Cliques na interface também não viram comando de mundo, nem no quadro seguinte.
  - O servidor não mexe em posição nem movimento ao equipar (teste novo `EquippingDoesNotMoveStopOrTurnTheHero`); 134/134.

## Cidade v2 e polimento dos props (etapa 24, 22/11/2026)
- **31 modelos novos** no Blender (`Art/scripts/kezor_town2.py`), low poly sem cara de caixa e com AO assada:
  - prédios: casas Casa2A, Casa2B e Casa2C e o Sobrado2, com telhas em fileiras, beirais, pontas de caibro, enxaimel,
    janelas com venezianas, portas de tábuas com ferragens, chaminés de pedra, lanterna na porta e floreira;
  - defesa: muralha em blocos irregulares com ameias chanfradas, torre redonda em fiadas com telhado cônico e bandeira,
    arco de portão com aduelas, chave de runa e grade erguida;
  - praça e distritos: fonte de 12 lados com degrau e gema, templo com colunata, forja com fornalha, estábulo com baias e
    feno, três barracas de feira com toldo curvo;
  - natureza: duas árvores com galhos e copa em grupos, dois pinheiros irregulares e duas pedras facetadas;
  - objetos: barril, caixote, carroça, poço, banco, vaso, cerca, estandarte, poste com lanterna, braseiro em tripé e baú.
- **Vale de 260 m e vila de raio 45 m** (antes 24): praça, rua circular, quatro distritos, 24 casas, postes nas ruas,
  braseiros nos portões, 13 NPCs (4 guardas e 5 moradores novos com fala própria). A planta é original do Kezor.
- Colisão, zona segura, renascer, portais e grupos de monstros foram refeitos para o mapa maior. A vila é desenhada em 8 fatias
  (culling por setor); ~140 fps no editor em 1080p.
- Os testes com coordenadas fixas passaram a usar o centro do Vale. Teste novo `CityV2IsBigNavigableAndCoherent`
  (caminho de cada portão até a praça e da praça até cada NPC); 134/134.
- Capturas: `cidade_v2_visao.png`, `cidade_v2_praca.png`, `cidade_v2_mercado.png`, `cidade_v2_portao.png`,
  `props_v2_casas.png`, `props_v2_sobrado.png`, `props_v2_pecas.png`. Antes: `escala_depois.png`.

## Etapa 25 — mid poly estilizado (heróis, cidade, ambiente)
- Shader `Kezor/LowPoly` refeito com `KezorCommon.cginc`: textura de detalhe por tipo de material (id na 2ª UV, projeção
  triplanar no espaço do objeto, relevo de normal), névoa rasteira, instancing e vento (`_Wind`). Novo `Kezor/Terrain`
  (splat por vértice: grama, terra, calçamento, cascalho). Texturas 100% procedurais (`DetailTextures.cs`, 14 camadas).
- Blender `Art/scripts/kezor_midpoly.py`: caixas e membros com cantos arredondados (substitui `cbox`, `B.box`, `B.seg`),
  normais suaves ponderadas, AO por canto, id de material na UV2, telhas curvas, hera e musgo (`Muralha2Hera`).
  Refeitos e exportados: 7 classes, 8 conjuntos, armas, escudos, asas (109), 32 peças da cidade e natureza, peças do
  Pântano/Cripta, portal, pedra e árvore morta.
- LODs automáticos (Mesh LOD do Unity 6) em heróis, equipamentos e asas. ~25k tris por herói equipado no LOD0.
- Terreno suave (célula 1,25 m) com splat; grama, flores (inclusive a flor-brasa), arbustos, folhas, pedrinhas e poças
  por GPU instancing (`GroundScatter`, ~56 mil instâncias no Vale, desenhadas só perto da câmera); vagalumes, poeira e
  brasas dos braseiros/forja (`AmbientFx`). Cripta com lajes chanfradas.
- Desempenho no editor, 1080p: Vale ~125-130 fps, Pântano ~140, Cripta ~143. Testes 136/136 (Unity e dotnet).
- Capturas: `midpoly_herois_antes(_perto).png` × `midpoly_herois_depois(_perto).png`, `midpoly_cidade_antes.png` ×
  `midpoly_cidade_depois.png`, `midpoly_campo_depois.png`, `midpoly_pantano_depois.png`, `midpoly_cripta_depois.png`.
- Falta: redesenho das silhuetas peça por peça (elmos curvos, ombreiras em camadas, capas com dobras, rosto e mãos).

## Cidade v4 — Brasalume remodelada (etapa 26, 27/11/2026)
- A vila antiga (circular, modelos v2) foi removida: 28 FBX da cidade v2 apagados e `kezor_town3.py` aposentado.
- **Kit novo no Blender** (`Art/scripts/kezor_city4.py`, 28 modelos com AO assada e id de material na UV2): muralha de
  cantaria com ameias, fiadas e hera; torre redonda com telhado cônico de ardósia; portão fortificado com duas torres,
  grade, brasão e estandartes; quatro casas (pedra, enxaimel, sobrado de 3 andares, casa com telheiro); Taverna,
  Loja, Ferraria com forja, Capela com campanário e rosácea, Salão das Guildas com pórtico e torreões, Estábulo;
  Fonte da Brasa com gema, piso de lajes da praça; barracas (vermelha, azul, amarela), poste com lanterna, braseiro,
  estandarte, poço, banco, canteiro, caixotes, barris e obelisco. Casas com ~25 mil triângulos.
- **Planta nova**: cidade murada quadrada de 104 m de lado, portões nos quatro lados, 12 torres, praça circular calçada
  com a fonte, avenidas em cruz, anel interno, rua junto à muralha, quarteirões fechados de casas, mercado (NE),
  capela (NO), salão das guildas (SE), taverna (SO), ferraria e estábulo. 51 prédios, 80 peças, 13 NPCs.
- Colisão por retângulos girados (`ObstacleBox`) para casas e torres de portão, zona segura quadrada, terreno/minimapa/
  vegetação seguindo as ruas novas (`IsTownStreet`), som da forja na Ferraria. Caminhada na vila mantida em 2,2 m/s.
- Testes: `CityV4IsWalledNavigableAndCoherent` e `WallBlocksAndGatesRoute` refeitos; 157 ok (dotnet).
- Capturas (Blender, câmera do jogo): `cidade_v4_visao.png`, `cidade_v4_praca.png`, `cidade_v4_mercado.png`,
  `cidade_v4_portao.png`, `cidade_v4_taverna.png`, `cidade_v4_capela.png` e as versões `_noite`.

## Pendências
- ~~Teclas ainda não são reconfiguráveis (a janela de opções só lista); rebinding fica para depois.~~ Feito: Opções ▸ Teclas troca a tecla de cada uma das ações (37 desde as setas da câmera) (regras no `KeyMap` do Core, com teste; salvas em `kz.keys` no PlayerPrefs). Botões do mouse, Ctrl, Enter e Esc ficam fixos. Os atalhos extras V (inventário) e F1 (ajuda) saíram: cada ação tem uma tecla só.
- ~~Duas skills básicas da mesma classe às vezes têm emblemas parecidos (ex.: Jab e Gancho); dá para diferenciar mais.~~ Feito no `IconBaker` (e705bf7): Jab, Gancho, Rajada de Punhos e Coluna de Cinzas têm desenho próprio, e a folha `skills.png` já foi gerada de novo.
- Sem TLS na conexão: a senha vai pela rede até o servidor (que só guarda o hash). Usar TLS/túnel antes de abrir ao público. Situação em 2026-12-10: servidor e cliente já falam TLS com pin (épico `seguranca-login-tls`, stories 001–003); falta o teste no player do Unity (Mono e IL2CPP) da story 003 antes de ligar o certificado no VPS (`docs/SERVIDOR-ONLINE.md`).
- O recorte da câmera às vezes pega a borda de uma casa ao lado do herói (ela fica pontilhada). Mitigado em 2026-12-10: no `KezorLowPoly.shader` o furo afina de 2,8 m para 1,6 m de raio nos últimos ~7 m antes do herói. Falta conferir no Unity encostando o herói numa casa da vila.
- ~~Peças de Rúnica sem item~~: resolvido; as Grevas, Manoplas e Botas de Placas Rúnicas (ids 142 a 144) usam os modelos `Runica_Calca*`, `Runica_Luva*` e `Runica_Bota*`.
- Prédios da cidade v4 acima do teto de prédio (1 000 a 4 000), medidos em 2026-12-10: casas 24–27 mil triângulos, Loja 27 mil, Ferraria 25 mil, Estábulo 17 mil, Torre 15 mil, Portão 31 mil, Capela e Salão das Guildas 43–44 mil, Taverna 51 mil. O peso vem do chanfro (`bev`) em cada pedra do `kezor_city4.py`. O Vale roda a ~125 fps no editor, então ficou como está; se faltar desempenho, o primeiro corte é tirar o chanfro das pedras pequenas e comparar as prévias.
- O cavaleiro montado não tem animação própria de ataque (desmonta ao atacar, como manda a regra).
- ~~As faíscas são quadradinhos~~: desde 2026-12-10 as faíscas do refino e as brasas dos fogos são losangos 3D que giram no ar (`GearFx.DiamondMesh` e `GearFx.UseDiamond`). As faíscas das skills continuam esticadas pela velocidade.

## Direção 2.0: Mestra dos Ofícios (10/12/2026)
`Art/scripts/kezor_oficios.py`: NPC de crafting do Vale, feito no Blender 5.2 pelo MCP. Avental de couro, cinto de ferramentas
com frascos de essência, livro de ofícios preso por corrente, meia-capa no ombro esquerdo, luva de forja, óculos de forja na testa,
trança e martelo rúnico na mão direita. Paleta sóbria (verde-acinzentado, couro, latão), brilho só nas runas, lentes e frascos.
Rodar depois da cadeia lib → humans → monsters → env → equip → classes2 → export (sem a última linha) → heroes2 → midpoly → heroes3,
chamar `build_oficios()` e `export_v2(['MestraOficios'])`. Prévia: `Art/previews/npc_mestra_oficios.png`.
Bancada: `build_bancada()` e `export_v2(['BancadaOficios'])`; no jogo fica 1,9 m atrás da Mestra (`MapDefinition.CraftBench*`,
obstáculo no servidor, `WorldBuilder.BuildCraftBench` no cliente). Prévia com as duas: `Art/previews/bancada_oficios.png`.

## Direção 2.0: Lince da Geada com modelo próprio (10/12/2026)
`Art/scripts/kezor_monsters2.py` (`build_lince()` + `export_v2(['LinceGeada'])`): felino do Pico da Geada Eterna, antes um lobo
pintado de azul. Tronco, cabeça e pernas por loft, colar de pelos no rosto, orelhas com tufo, patas de neve, rosetas e
cristais de geada na espinha; uma subdivisão no passe mid poly. Saiu de `MonsterSkins` e entrou em `MonsterModels`.
Prévia: `Art/previews/lince_geada.png`.
Escorpião de Sal (`build_escorpiao()` + `export_v2(['EscorpiaoSal'])`): antes uma aranha recolorida. Carapaça em placas com
crostas de sal, pinças pesadas, cauda em arco com ferrão aceso; mesma hierarquia da aranha (Leg0..Leg7), pernas sem
subdivisão. Prévia: `Art/previews/escorpiao_sal.png`.
Harpia da Nevasca (`build_harpia()` + `export_v2(['HarpiaNevasca'])`): antes uma mariposa recolorida. Ave de rapina com
cabeça de coruja, crista de penas de gelo, garras penduradas, asas em leque com agulhas de gelo; hierarquia da mariposa
(WingL/WingR batem no cliente). Prévia: `Art/previews/harpia_nevasca.png`.
Cavaleiro Hibernal (`build_cavaleiro()` + `export_v2(['CavaleiroHibernal'])`): antes a sentinela de vidro recolorida.
Corpo v3 com couraça, ombreiras com geada, saia de placas, elmo fechado com fresta acesa, manto rasgado com pingentes de gelo
e montante de gelo. Prévia: `Art/previews/cavaleiro_hibernal.png`.
Gigante de Sal (`build_gigante()` + `export_v2(['GiganteSal'])`): antes o golem recolorido. Corcunda de arenito vermelho com
feixes de cristal de sal nas costas e nos ombros, braços longos, rosto de pedra com olhos de sal aceso; pivôs do golem.
`preview(nome, caminho)` no mesmo arquivo renderiza as prévias (`Art/previews/gigante_sal.png`).
Serpe de Geada (`build_serpe()` + `export_v2(['SerpeGeada'])`): antes o espectro recolorido. Corpo longo em S com ventre
claro e espinhos de geada, cabeça de dragão com chifres de gelo, asas curtas de membrana (batem no cliente) e barbatana de
gelo na cauda. Prévia: `Art/previews/serpe_geada.png`.
Vigia de Gelo Rubro (`build_vigia()` + `export_v2(['VigiaGeloRubro'])`): antes o golem recolorido. Gelo lascado de propósito
(facetado), coração rubro aceso com veios, ombros de pedra com neve. Prévia: `Art/previews/vigia_gelo_rubro.png`. Dica: rode
`preview()` numa chamada separada do `export_v2` (a assadura de AO troca o motor de render no meio).
Ossada Congelada (`build_ossada_congelada()` + `export_v2(['OssadaCongelada'])`): antes a ossada recolorida de azul. Um
explorador morto no gelo: costelas com couraça de gelo, ombreiras de cristal, manto de pele rasgado com pingentes, mandíbula
caída, olhos de luz fria e picareta velha. Prévia: `Art/previews/ossada_congelada.png`.
Eremita da Geada (`build_eremita()` + `export_v2(['EremitaGeada'])`): antes a bruxa do pântano pintada de azul. Velho
corcunda em manto de lã com pele branca nos ombros, capuz fundo com pingentes, barba que virou gelo, orbe de geada na mão
esquerda e cajado torto com cristal. Prévia: `Art/previews/eremita_geada.png`.
Brutamontes do Pico (`build_brutamontes()` + `export_v2(['BrutamontesPico'])`): antes o golem cinza. Bruto peludo de
corcunda alta, peito e rosto de pele cinza-azulada, chifres curvos de carneiro, presas, colar de dentes, braços que quase
tocam o chão e um tronco congelado como clava. As mechas de pelo (`_shag`) servem para outros monstros peludos.
Prévia: `Art/previews/brutamontes_pico.png`.
Rainha da Geada Eterna (`build_rainha()` + `export_v2(['RainhaGeada'])`): antes o espectro de vidro pintado de branco.
Flutua num vestido azul-escuro que vira lascas de gelo na barra, gola de cristal em leque, cabelo congelado e a peça
marcante de chefe: a coroa alta de gelo com uma ponta partida. Três lascas acesas orbitam em volta (Orb0..2).
Prévia: `Art/previews/rainha_geada.png`. Com ela, o Pico da Geada Eterna não usa mais nenhum recolor.
Vigia Ossudo (`build_vigia_ossudo()` + `export_v2(['VigiaOssudo'])`): primeiro das Catacumbas. Esqueleto de osso velho
(`_skeleton`, base comum dos mortos das Catacumbas) sob mortalha de linho e corda, elmo de crânio de fera com chifres,
escudo de omoplata gigante, maça de fêmur e uma vela acesa no ombro. Prévia: `Art/previews/vigia_ossudo.png`.
Mortalha Errante (`build_mortalha()` + `export_v2(['MortalhaErrante'])`): lençol de enterro que flutua sozinho, capuz
vazio com escuridão e olhos pálidos, tiras e bandagens arrastando, dedos de osso, rosário de contas e três velas que
orbitam acesas. Prévia: `Art/previews/mortalha_errante.png`.
Carniceiro de Ossos (`build_carniceiro()` + `export_v2(['CarniceiroOssos'])`): massa de carne costurada dentro de duas
caixas torácicas fundidas, brasa âmbar no peito, avental de couro remendado, corcunda de vértebras pontudas, cabeça num
saco de couro com um olho só, cutelo de mandíbula gigante na direita e gancho de osso na esquerda. No limite do orçamento
(as costelas são correntes de segmentos). Prévia: `Art/previews/carniceiro_ossos.png`.
Sacerdote Ossário (`build_sacerdote()` + `export_v2(['SacerdoteOssario'])`): túnica cor de sangue seco com estola de placas
de osso, coroa de velas acesas sobre o crânio, gola alta, cajado com relicário de crânio entre velas e incensário de crânio
com brasa pendurado num cordão de contas. Prévia: `Art/previews/sacerdote_ossario.png`.
Arquiconde de Ossário (`build_arquiconde()` + `export_v2(['ArquicondeOssario'])`): nobre morto de casaca de veludo
roxo-negro aberta sobre as costelas, gola alta, ombreiras de crânios e espada larga de osso de gigante. A peça marcante de
chefe é a roda de ossário nas costas: anel de crânios e velas acesas, como um lustre de capela.
Prévia: `Art/previews/arquiconde_ossario.png`. Com ele, as Catacumbas de Ossário não usam mais nenhum recolor.
Nômade Ressequido (`build_nomade()` + `export_v2(['NomadeRessequido'])`): primeiro das Dunas de Sal Rubro. Andarilho seco
pelo deserto, pele de couro sobre as costelas, faixas cruzadas, turbante e véu, olhos rubros, faixa vermelha, cristais de sal
rubro brotando das costas e foice curva de cristal num cabo de osso. Prévia: `Art/previews/nomade_ressequido.png`.
Vidente das Areias (`build_vidente()` + `export_v2(['VidenteAreias'])`): camadas de véu cor de areia e vermelho, máscara
lisa de sal com um rasgo de luz e terceiro olho, colar de lascas de sal, coque alto de faixas e cajado com ampulheta de areia
rubra acesa (sem vidro opaco, para a areia aparecer de longe). Prévia: `Art/previews/vidente_areias.png`.
Tirano de Sal Rubro (`build_tirano()` + `export_v2(['TiranoSalRubro'])`): rei de arenito e sal rubro, facetado de
propósito (pedra e cristal), com rachaduras acesas no peito, manto rasgado, máscara de sal com olhos acesos e marreta de
pedra com cristais. A peça marcante de chefe é a coroa-espinha de cristal rubro que brota das costas e sobe acima da cabeça.
Prévia: `Art/previews/tirano_sal_rubro.png`. Com ele, as Dunas de Sal Rubro não usam mais nenhum recolor.
Sanguessuga Lúgubre (`build_sanguessuga()` + `export_v2(['SanguessugaLugubre'])`): primeira do Pântano Lúgubre.
Sanguessuga do tamanho de um homem, corpo em anéis, ventre claro, pintas pálidas acesas e bolhas de lodo nas costas, seis
abas carnudas que ondulam (Leg0..5) e cabeça em ventosa com anel de dentes. Prévia: `Art/previews/sanguessuga_lugubre.png`.
Ogro do Lodo (`build_ogro()` + `export_v2(['OgroLodo'])`): ogro gordo de pele cinza-esverdeada, barriga enorme, cabeça
baixa com presas e olhos amarelos, musgo, juncos e nenúfares nos ombros, tanga de juncos e machado de pedra chata num galho
torto. Prévia: `Art/previews/ogro_lodo.png`.
Lamentadora (`build_lamentadora()` + `export_v2(['Lamentadora'])`): afogada que flutua, vestido verde-água que afina em
fiapos, cabelo negro molhado sobre o rosto, boca aberta num grito com luz fria dentro, algas enroscadas, braços esticados e
três gotas de luz que orbitam. Prévia: `Art/previews/lamentadora.png`.
Guardião Afogado (`build_guardiao()` + `export_v2(['GuardiaoAfogado'])`): estátua-guardiã de um templo engolido pelo pântano,
pedra lisa de água com cracas, algas e musgo, máscara com olhos ocos acesos, escudo de concha gigante e tridente de madeira de
deriva com pontas de osso de peixe. Prévia: `Art/previews/guardiao_afogado.png`.
Afogador Ancestral (`build_afogador()` + `export_v2(['AfogadorAncestral'])`): coisa antiga do fundo, carne preto-esverdeada,
ventre pálido, manto de algas, barbatana dorsal, cabeça de peixe abissal com dentes-agulha e mãos de membrana. A peça marcante
de chefe é a antena-isca que curva por cima da cabeça e pende acesa na frente do rosto.
Prévia: `Art/previews/afogador_ancestral.png`. Com ele, o Pântano Lúgubre não usa mais nenhum recolor.
Sentinela Partida (`build_sentinela_partida()` + `export_v2(['SentinelaPartida'])`): vigia da Cidadela montado com os restos
de uma coluna partida e mantido de pé pela brasa. O fuste canelado racha em duas metades desencontradas com um núcleo de brasa
entre elas e lascas soltas na fenda; um lintel quebrado pesa sobre o ombro esquerdo; o capitel partido em diagonal é a cabeça,
com uma fresta de brasa por olho. Juntas de brasa no pescoço, cotovelos e joelhos, punho de rocha rachada na esquerda e um
estilhaço de obelisco com veio aceso na direita. Pedra cinza-escura, basalto e fuligem; nada violeta.
Prévia: `Art/previews/sentinela_partida.png`.
Cão de Brasa Negra (`build_cao_brasa()` + `export_v2(['CaoBrasaNegra'])`): cão de caça de lava que esfriou por fora, couro
de crosta de basalto com brasa vazando pelas rachaduras, peito fundo e cintura de galgo, crina de espinhos de obsidiana e crânio
comprido com a boca entreaberta acesa. O flanco direito perdeu a crosta e mostra as costelas contra a brasa; a orelha direita
quebrou. Prévia: `Art/previews/cao_brasa_negra.png`.
Colosso Rachado (`build_colosso_rachado()` + `export_v2(['ColossoRachado'])`): basalto rachado de cima a baixo, a fenda
abre o peito e mostra o coração de brasa. Colunas hexagonais de basalto (`_basalt_columns`) brotam do ombro esquerdo e das
costas, algumas acesas como chaminés com fuligem escorrendo. Cabeça pequena afundada entre os ombros com uma fresta só. Braço
direito enorme com punho de marreta; o esquerdo quebrou no antebraço e a mão é um punhado de pedras soltas presas pela brasa.
Prévia: `Art/previews/colosso_rachado.png`.
Juiz Sem Rosto (`build_juiz()` + `export_v2(['JuizSemRosto'])`): juiz do tribunal em túnica cinza de cinzas com faixa
de pedra rachada, ombreiras de pedra em degraus (mais altas na esquerda), máscara oval lisa sem feição partida por uma fresta de
brasa e chapéu de lajes empilhadas. Na direita, o malho do veredito de cabo longo (o golpe de 2,4 m); na esquerda, uma balança
partida com um prato só, cheio de brasa. Grilhões pendem do cinto. Prévia: `Art/previews/juiz_sem_rosto.png`.
Arauto da Ruptura (`build_arauto_ruptura()` + `export_v2(['ArautoRuptura'])`): tronco oco de pedra rachada que flutua,
peito aberto com núcleo de brasa entre costelas de pedra, panos de fuligem no lugar das pernas e um rastro de pedras soltas. No
lugar do rosto, dentro do capuz de pedra, uma trombeta curva com a boca acesa; uma coroa de lascas paira em cima. Ombros
desencontrados (chifre de pedra e entulho), dedos de lasca e três estilhaços com brasa que orbitam (Orb0..2).
Prévia: `Art/previews/arauto_ruptura.png`.
Rei Partido (`build_rei_partido()` + `export_v2(['ReiPartido'])`): a estátua do rei partida ao meio de alto a baixo; a
metade direita subiu, recuou e entortou, e uma costura de brasa corre entre as duas da coroa à barra do manto. Meia face de
pedra com barba entalhada e um olho de fresta, a outra metade é brasa; a coroa partiu e a metade direita paira torta. Cetro-maça
com esfera rachada na direita e o pedaço do próprio rosto na esquerda. A peça marcante de chefe é o espaldar do trono preso às
costas, laje enorme com relevo de degraus, rachadura diagonal acesa dos dois lados, um pináculo inteiro e outro quebrado.
Prévia: `Art/previews/rei_partido.png`. Com ele, a Cidadela Partida não usa mais nenhum recolor.
Faísca Faminta (`build_faisca()` + `export_v2(['FaiscaFaminta'])`): mariposa da Vigília da Chama que come brasa. Penugem
chamuscada, abdômen de carvão em anéis com brasa entre eles, olhos compostos acesos, antenas de pena e tromba enrolada. Duas
asas de papel queimado por lado, com a borda em brasa, nervuras de cinza, furos queimados e uma mancha de olho acesa; patas
finas penduradas e três faíscas que orbitam. Prévia: `Art/previews/faisca_faminta.png`.
Carvoeiro Oco (`build_carvoeiro()` + `export_v2(['CarvoeiroOco'])`): carvoeiro que queimou com a carvoaria e ficou oco,
corpo curvado de carvão com o peito aberto como boca de forno e brasas dentro, capuz de fuligem com o rosto vazio e dois olhos
de brasa, cesto de vime queimado cheio de carvão aceso nas costas e uma pá de cabo comprido. Prévia: `Art/previews/carvoeiro_oco.png`.
Atiçador de Cinzas (`build_aticador()` + `export_v2(['AticadorCinzas'])`): a que mantém os fogos acesos, magra e alta, de
casaco longo cinza com a barra em tiras chamuscadas e acesas, avental de couro queimado com um fole pendurado, rosto de cinza
clara de faces fundas e nariz comprido, olhos de brasa e cabelo de fios que sobem como fumaça com pontas acesas. Na direita, o
atiçador de madeira carbonizada com a ponta curva em brasa. Prévia: `Art/previews/aticador_cinzas.png`.
Bruto de Escória (`build_bruto_escoria()` + `export_v2(['BrutoEscoria'])`): corcunda de caroços de escória que esfriaram
(pardo-escuro, crosta e preto vítreo), escorridos pingando dos ombros e do queixo, uma cratera de escória ainda líquida nas costas e
a cabeça baixa com a boca acesa. O braço direito arrasta uma massa incandescente como clava; o esquerdo é curto e grosso. Uma cor
por caroço, sem mistura por face (evita o xadrez de triângulos). Prévia: `Art/previews/bruto_escoria.png`.
Devorador de Brasas (`build_devorador()` + `export_v2(['DevoradorBrasas'])`): gigante corcunda de casca carbonizada que come o
fogo da Pira. A peça marcante de chefe é a bocarra vertical que rasga a barriga de alto a baixo, com lábios de casca, gengiva,
duas fileiras de dentes e a garganta acesa. Cabeça baixa com chifres de carvão fumegando nas pontas, chaminés acesas nas costas,
braços longos com garras de obsidiana e um punhado de brasas na mão esquerda. Antes ele usava o modelo do Arauto das Cinzas
(flutuante); agora anda com pivôs do golem. Prévia: `Art/previews/devorador_brasas.png`. Com ele, a Vigília da Chama não usa
mais nenhum recolor.
Estilhaço da Fenda (`build_estilhaco()`) e Colosso da Geada Rubra (`build_colosso_geada()`), exportados juntos com
`export_v2(['EstilhacoFenda', 'ColossoGeadaRubra'])`: os dois da Fenda da Geada Rubra, facetados de propósito (gelo lascado). O
Estilhaço é um caçador curvado de lascas de gelo com veios rubros saindo do núcleo, lâmina longa de gelo na direita, três garras
na esquerda e lascas soltas pairando atrás. O Colosso tem o peito rachado com coração rubro, ombros de geleira com neve, punhos de
rocha e, como peça marcante de chefe, um cristal rubro enorme brotando das costas como chama congelada. Prévias:
`Art/previews/estilhaco_fenda.png` e `Art/previews/colosso_geada_rubra.png`. Com eles, `Models.MonsterSkins` ficou vazio: nenhum
monstro usa mais o modelo de outro com outra cor.
Traços de raça (`kezor_racas.py`: `build_racas()` + `export_v2(['Raca_Silvano', 'Raca_Umbral', 'Raca_Cinzano', 'Raca_Rochano'])`):
uma peça por raça presa ao osso da cabeça, do mesmo jeito que um elmo, conferida contra uma cabeça de referência que não exporta
(`__HeadProxy_*`). Silvano com orelhas de folha e diadema de ramo; Umbral com chifres curvos para trás; Cinzano com crista de
basalto e brasa, cristas de pedra sobre os olhos e argolas; Rochano com barba em tufos, três tranças com contas e quartzo atrás
das orelhas. O cliente só monta o traço com a cabeça descoberta (`Models.RaceTraits`). Prévias: `Art/previews/raca_*.png`.
Capitão Varek, da Fortaleza (`kezor_varek.py`: `build_varek()` + `export_v2(['CapitaoVarek'])`): o NPC do cerco, que antes
usava o modelo da sentinela. Veterano de couraça de aço escurecido sobre gibão carmim, tabardo carmim com friso cor de brasa e a
torre da Fortaleza no peito, ombreira pesada em lâminas só do lado do escudo e espaldar de couro do lado da espada, meia-capa no
ombro direito, elmo pendurado no cinto (fala de rosto à mostra), cabelo grisalho, barba rente e cicatriz na face. Espada longa
apontada para o chão e escudo de pipa com a mesma torre. Prévia: `Art/previews/npc_capitao_varek.png`.
Pira e arcos do Santuário da Vigília (`kezor_vigilia.py`: `build_vigilia()` + `export_v2(['PiraVigilia', 'ArcoVigilia'])`):
trocam os cilindros, cones e caixas procedurais de `WorldBuilder.Vigil` (que ficam como reserva se o FBX faltar). A Pira tem dois
degraus de blocos de pedra queimada com manchas de fuligem, a bacia de ferro com costelas e seis pés de garra, a cama de brasas
com carvão, uma fogueira cruzada de toras carbonizadas com rachaduras acesas e as línguas de fogo; cinza e ossos de oferenda no pé.
O arco tem pilares de blocos com plinto e capitel, frisos de brasa nas juntas, uma rachadura acesa, viga com pedra-chave, um
braseiro aceso em cima e correntes penduradas. Prévias: `Art/previews/pira_vigilia.png` e `Art/previews/arco_vigilia.png`.
Tronos dos chefes de mapa aberto (`kezor_tronos.py`: `build_tronos()` + `export_v2(['TronoGelo', 'TronoSal'])`): trocam as três
caixas de cada trono procedural (que ficam de reserva sem o FBX). O da Rainha da Geada Eterna é um leque de lascas de gelo de até
6 m com veios azuis acesos, assento de gelo com neve dura, braços de lascas com pingentes, degraus de gelo velho e lascas menores
brotando do estrado de rocha, mais do lado do vento. O do Tirano de Sal Rubro é um estrado de blocos de arenito com crosta de sal,
assento de sal com manta desbotada, braços de arenito com crânios de chacal, encosto de laje de topo quebrado rasgado por colunas
de sal, um sol rachado em baixo-relevo aceso no meio e um estandarte rasgado. Os dois olham para o oeste, de onde se chega
(`WorldBuilder.PlaceThrone`). Prévias: `Art/previews/trono_gelo.png` e `Art/previews/trono_sal.png`.
Estruturas do cerco (`kezor_cerco.py`: `build_cerco()` + `export_v2(['CercoPortao', 'CercoEstatua', 'CercoTorre', 'CercoPedraVida'])`):
as quatro entidades da Fortaleza que podem ser derrubadas deixam de ser caixas (`Models.Structure` fica com elas de reserva). O
portão tem duas folhas de tábuas com cintas, cravos, escoras e argolas de ferro, dentes embaixo, a torre da Fortaleza em brasa e a
verga de pedra; a estátua é um guerreiro de pedra de capa e elmo fechado com olhos de brasa, mãos no pomo da espada cravada e
rachaduras acesas; a torre tem fiadas de blocos desencontrados, cinta, mísulas, ameias, seteiras acesas, porta reforçada e braseiro;
a Pedra da Vida é um menir com veios de brasa, anéis entalhados e uma brasa viva no topo. A frente fica em -Z no Unity, como nas
caixas. Prévias: `Art/previews/cerco_*.png`.
Arena do Crepúsculo (`kezor_arena.py`: `build_arena()` + `export_v2(['ColunaArena', 'TochaArena'])`): as cinco colunas do fosso
viram tambores lascados com caneluras e talhos de golpes, corrente enrolada com grilhão pendurado, faixa de estandarte rasgada,
capitel de canto partido e um suporte de tocha aceso que o cliente vira para o centro do fosso; as tochas da mureta ganham haste
de ferro torcida e cesto com chama. As peças procedurais ficam de reserva. Prévia: `Art/previews/coluna_arena.png`.
Masmorras (`kezor_tronos2.py`: `build_tronos2()` + `export_v2(['TronoCripta', 'TronoOssario', 'TronoCidadela', 'PilarOssos',
'ColunaPartida'])`): cada masmorra ganha o seu trono no fim do tapete, no lugar das duas caixas e da gema. Cripta: lâminas de vidro
negro em leque com veios azul-frios e a gema flutuando no alto. Catacumbas: assento de ossos amarrados, braços de fêmures cruzados com
crânios, encosto de costelas com ossos atravessados e uma fileira de crânios, velas derretidas no degrau. Cidadela: basalto rachado
ao meio com brasa viva na fenda, a metade direita do encosto tombando e um pináculo quebrado. Os obstáculos das Catacumbas viram
pilares de ossos em feixes com faixas de crânios, e os da Cidadela, colunas partidas com racha de brasa (altura e giro variados por
`WorldBuilder.PlacePillar`). Prévias: `Art/previews/trono_cripta.png`, `trono_ossario.png` e `trono_cidadela.png`.
Obstáculos pequenos de gelo e sal (`kezor_cristais.py`: `build_cristais()` + `export_v2(['AgulhaGelo', 'ColunaSal', 'PilarSal'])`):
as agulhas de gelo da Escarpa e do Pico viram feixes de cristais facetados de alturas diferentes sobre rocha com neve, as colunas de
sal das Dunas viram feixes de cristais branco-rosados sobre crosta e areia, e os oito pilares das passagens do Templo de Sal viram
tambores de arenito gastos com capitel de sal escorrendo. O cliente gira cada peça e varia a altura (`WorldBuilder.PlacePillar`).
Prévias: `Art/previews/agulha_gelo.png` e `Art/previews/coluna_sal.png`.
Fortaleza de Cinzarrubra (`kezor_fortaleza.py`: `build_fortaleza()` + `export_v2(['BraseiroMuralha', 'EstandarteMuralha', 'PedestalSelo'])`):
os braseiros de cada lado dos portões viram cestos de ferro batido sobre tripé com carvão em brasa, os estandartes viram panos
pendurados num varão com a torre do selo bordada e a ponta rasgada (frente virada para fora da muralha), e o pedestal do Selo vira
um plinto de basalto com anel de brasa e quatro garras de ferro segurando o disco com a torre entalhada. Os pedestais laterais
seguem procedurais (são pisados pelos defensores). Prévias: `Art/previews/braseiro_muralha.png`, `estandarte_muralha.png` e
`pedestal_selo.png`.
Moradores da vila (`kezor_moradores.py`: `build_moradores()` + `export_v2(MORADORES)`): os cinco NPCs "deco" do mapa 0
usavam o corpo base de uma classe de herói escolhido pelo nome. Agora cada um tem modelo próprio na anatomia v3: a Irmã Vesna
com hábito de lã, véu, escapulário e o lume da capela na mão; o Cavalariço Doran com colete de couro, chapéu de palha, corda no
ombro, balde e escova de escamas; a Velha Moira com xale de tricô, avental, coque grisalho, bengala de raiz e cesto de ervas; o
Mestre Talo com túnica longa, gorro vinho, óculos redondos, pena, livro aberto e porta-rolos nas costas; e o Pequeno Bento com
túnica curta, sacola com maçã, espada de pau e joelho ralado (a cabeça sai maior e o cliente reduz o modelo para 0,68).
`Models.DecoModels` liga o nome do NPC ao modelo; quem não tem modelo continua com o corpo base. Prévias:
`Art/previews/npc_irma_vesna.png`, `npc_cavalarico_doran.png`, `npc_velha_moira.png`, `npc_mestre_talo.png` e
`npc_pequeno_bento.png`.
Camada gótica dos mapas, parte 1 (`kezor_gotico.py`: `build_gotico()` + `export_v2(GOTICO)`): as peças mais vistas do kit
procedural (`WorldBuilder.GothicKit.cs`) ganham modelo nas mesmas medidas. O mausoléu dos cemitérios tem cantaria em fiadas
desencontradas, contrafortes com pináculos e crochês, telhado de ardósia com crista de ferro, frontão com cruz, rosácea acesa e
porta ogival com grade, brasa e cadeado; a estátua carpideira tem o capuz vazio em sombra e as mãos no pomo da espada; o anjo
tem asas de pedra recolhidas em três camadas com as pontas das penas recortadas; o lampião tem poste torneado, braço com voluta
e lanterna de seis lados; e o sarcófago das masmorras tem pés em garra, arcadas entalhadas e a efígie com a espada de bronze.
O cliente junta os modelos por chunk numa malha só (`GothicChunks.AddModel`) e mantém as luzes nos mesmos pontos
(`WorldBuilder.KitModel`; sem o FBX, desenha o kit). Prévias: `Art/previews/mausoleu.png`, `estatua_carpideira.png`,
`anjo_cemiterio.png`, `lampiao_ferro.png` e `sarcofago.png`.
Camada gótica dos mapas, parte 2 (`kezor_gotico2.py`: `build_gotico2()` + `export_v2(GOTICO2)`): cinco lápides (arredondada
com cruz entalhada, ogival com inscrição, cruz de anel, quebrada com o pedaço caído e obelisco pequeno), cada uma com laje e
monte de terra; o obelisco rúnico com as runas de brasa nas quatro faces, racha acesa e musgo; a forca com a gaiola de ferro e a
ossada encolhida; o candelabro de três pés com volutas e cera escorrida; o estandarte rasgado em tiras com fiapos e o anel de
brasa; e o braseiro de tripé com espinhos e carvão. O cliente sorteia a lápide e a inclinação, encurta o estandarte na altura
pedida e mantém luzes e fagulhas. Prévias: `Art/previews/lapide1.png`, `lapide3.png`, `obelisco_runico.png`, `forca.png`,
`candelabro.png`, `estandarte_rasgado.png` e `braseiro_gotico.png`.
Camada gótica dos mapas, parte 3 (`kezor_gotico3.py`: `build_gotico3()` + `export_v2(GOTICO3)`): as ruínas e os adereços pequenos.
O arco ogival tem pilares em blocos desencontrados, aduelas com moldura no intradorso e o fecho com runa de brasa; o quebrado perde
o pilar direito, metade das aduelas e deixa entulho e um bloco caído; o muro em ruína tem fiadas com o topo quebrado, a lanceta com
moldura, grade e brasa ao fundo, peitoril, musgo e entulho; as colunas têm plinto torneado e caneluras (a partida com tambores
caídos, a inteira com capitel de volutas); e há caixão de seis lados com cruz de bronze e alças, pilha de crânios com ossos longos e
a laje de velas com cera escorrida. O cliente estica arco e muro pela matriz (vão, altura, comprimento) e espelha as variações.
Prévias: `Art/previews/arco_ogival.png`, `arco_ogival_quebrado.png`, `muro_ruina.png`, `coluna_ruina.png`, `coluna_inteira.png`,
`caixao.png`, `pilha_cranios.png` e `velas_chao.png`.
Ilha do Afogador (`kezor_afogador.py`: `build_afogador()` + `export_v2(['PilarAfogado', 'AltarAfogador'])`): o anel de pilares
e o altar do chefe do Pântano Lúgubre deixam de ser cilindros e caixas. Os pilares têm tambores tortos, faixa de ondas entalhada,
limo escorrendo, cracas na base e algas penduradas no topo partido (o cliente encurta cada um na altura sorteada); o altar tem
duas lajes, relevo de mãos subindo da linha d'água, correntes enferrujadas nos cantos, poça rasa no tampo e o cristal fátuo
flutuando com lascas em órbita. Prévias: `Art/previews/pilar_afogado.png` e `altar_afogador.png`.
Torreões da Fortaleza (`kezor_torreao.py`: `build_torreao()` + `export_v2(['TorreaoFortaleza'])`): os doze torreões de canto das
três muralhas trocam o cilindro com cone por uma torre de 8 m em fiadas desencontradas de pedra cinza-avermelhada, embasamento em
talude com brasa nas juntas, cordão de pedra, seteiras (as de cima acesas), balcão de mata-cães com ameias, telhado cônico de
ferro com nervuras e a flâmula carmim. O cliente junta os doze numa malha só, com as seteiras viradas para fora. Prévia:
`Art/previews/torreao_fortaleza.png`.
Muralhas da Fortaleza: as três muralhas deixam de ser caixas lisas com ameias e passam a usar o segmento de muralha da vila
(`Muralha4` e `Muralha4Hera`, de `kezor_city4.py`), esticado em cada caixa do servidor até a ponta, engrossado para 3 m,
baixado para 6 m e puxado para o cinza-avermelhado de Cinzarrubra, com talude, seteiras e ameias viradas para fora do centro.
Cada muralha é uma malha própria (a câmera descarta as que não vê). Sem o FBX, o cliente volta para a caixa com ameias.

Itens de chão (`kezor_loot.py`: `build_loot()` + `export_v2(LOOT)`, pasta `Models/Loot`): o que cai no chão e não é
equipamento deixa de ser caixa e gema procedural. Poções Rubra e Cerúlea são frascos bojudos com o líquido aceso, gargalo de
vidro, rolha, lacre escorrido e etiqueta; as quatro runas são tábuas de pedra quase deitadas com o glifo aceso na cor da runa
(sol nascente, lua cortada, folha, espiral); o orbe de skill fica num tripé de bronze com o núcleo em brasa e o pergaminho tem
fita e selo aceso. Os onze materiais de ofício e do cerco ganham peça própria: pena de brasa, rolo de couro curtido, minério de
ferro negro com veios, carretel de fio de véu, pote de cinza ardente, frasco de essência sombria, lingote de aço rúnico, pilha
de tecido encantado, runa da muralha, cristal da Pedra da Vida e a insígnia da Fortaleza. O cliente amplia a peça 1,6×, gira um
pouco ao acaso e cai no procedural se faltar o FBX. Prévias: `Art/previews/loot_*.png`.
Muretas dos mapas de evento (`kezor_muretas.py`: `build_muretas()` + `export_v2(MURETAS)`): a mureta do fosso da Arena do
Crepúsculo passa a ser blocos de três pedras com capa chanfrada e a lua do crepúsculo acesa nas duas faces (um em cada sete
lascado, rachado e com musgo); a arquibancada usa o degrau de pedra em fiadas com laje gasta; os dois estandartes ganham mastro
de ferro com base de pedra, travessa dourada e pano carmim com a lua de bronze e a barra em V, de frente para a arquibancada.
O bloco de muro baixo, de fiadas desencontradas e topo quebrado, monta a muralha do Santuário da Vigília (tinto na pedra do
santuário) e as ruínas de arenito do Templo de Sal; os braseiros da Vigília passam a usar o braseiro de tripé gótico. Tudo vai
numa malha só por mapa e volta às caixas sem o FBX. Prévias: `Art/previews/bloco_mureta.png`, `bloco_mureta_rachado.png`,
`degrau_arena.png`, `estandarte_arena.png` e `bloco_muro_baixo.png`.
Cume do Pico e Fenda da Escarpa (`kezor_pico.py`: `build_pico()` + `export_v2(PICO)`): as oito rochas do anel do cume deixam
de ser dois icosaedros e viram penhascos de blocos angulosos em camadas desencontradas, com agulhas de rocha furando a capa de
gelo facetada, pingentes no beiral, veios de gelo aceso nas frestas e neve no pé; as gemas em volta do trono da Rainha e da Fenda
viram grupos de cristais (gelo claro e gelo rubro) sobre pedra com neve, com núcleo aceso e lascas no chão. Tudo numa malha só
por mapa, com a versão procedural de volta se faltar o FBX. Prévias: `Art/previews/penhasco_gelado.png`, `cristal_pico.png` e
`cristal_fenda.png`.
Sentinelas da vila (`kezor_sentinelas.py`: `build_sentinelas()` + `export_v2(SENTINELAS)`): os três guardas que repetiam o
modelo do Sentinela Orvo ganham corpo, rosto e arma próprios, com o uniforme da guarda (sobreveste cinza com faixa âmbar e a
chama acesa, ombreiras de ferro escurecido). Brena, no portão norte, tem rabo de cavalo ruivo, gibão acolchoado, glaive e trompa
de chifre no cinto; Caio, no leste, cota de malha, elmo de nasal com crista, lança curta, espada embainhada e escudo-pipa com a
chama; Mírian, no oeste, é a veterana de cabelo grisalho, tapa-olho e cicatriz, com arco longo e aljava. O cliente escolhe o
modelo pelo nome (`Models.GuardModels`) e volta ao do Orvo se faltar o FBX. Prévias: `Art/previews/npc_sentinela_brena.png`,
`npc_sentinela_caio.png` e `npc_sentinela_mirian.png`.
Grade dos cemitérios (`kezor_grade.py`: `build_grade()` + `export_v2(GRADE)`): a cerca de ferro em volta dos túmulos troca
as caixas finas por lances de 2 m sobre mureta de pedra com capa chanfrada: barras de ferro batido em alturas alternadas com
ponta de lança e farpas, duas travessas com braçadeiras, volutas no alto e barras curtas no pé, mais o pilar de pedra com painel
rebaixado e pinha de bronze em cada ponta. A grade fica facetada (sem o arredondamento do mid poly, menos de mil triângulos por
lance) porque se repete muito; o cliente estica cada lance até o fim do trecho e na altura pedida. Prévias:
`Art/previews/grade_ferro.png` e `pilar_grade.png`.
Estandartes de aura do Comandante (`kezor_estandartes.py`: `build_estandartes()` + `export_v2(ESTANDARTES)`): o mastro com
uma placa colorida vira estandarte de guerra de 3,2 m fincado num pé de três garras de ferro, mastro de madeira com anéis de
bronze, travessa com pontas, pano em ondas com orla dourada, barra em ponta com pingente e franja, o emblema aceso num medalhão
(chama na fúria, torre na muralha, redemoinho no vento) e a gema da cor da aura no topo. O anel do raio continua procedural,
porque o raio vem do servidor. Prévias: `Art/previews/estandarte_furia.png`, `estandarte_muralha_aura.png` e `estandarte_vento.png`.
Tom do mapa nas peças góticas: as peças do Blender da camada gótica (feitas na pedra fria neutra) passam a receber a pedra do
mapa ao entrar na malha do chunk: pedra quente nas Catacumbas, Vigília, Arena, Fortaleza e Cidadela, arenito nas Dunas e um
branco-azulado de geada na Escarpa e no Pico (`GothicTheme.ModelTint`). As partes acesas (velas, brasas, runas) ficam como estão.
Isso devolve o efeito de geada e sal que se perdeu quando o kit procedural deu lugar aos modelos.
Ícones de poções, runas e materiais (`kezor_icones_loot.py` no Blender + `kezor_icones_loot_fix.py` fora dele): os ícones da
mochila desses itens passam a ser renderizados dos próprios modelos de chão, em 3/4 com contorno escuro, como os do equipamento
(`Art/icons/items/item_<id>.png`). As poções e runas trocam o desenho 2D pelo modelo, e os dez materiais que ainda não tinham
ícone (apareciam só com o nome na casa) ganham o seu. O atlas `Resources/UI/Icons/items.png` foi atualizado no lugar, sem mexer
nos outros ícones, e o "Kezor ▸ Gerar ícones" usa os mesmos PNGs quando for rodado de novo.
Escudos das faixas altas (`kezor_escudos.py`: `build_escudos()` + `export_v2(ESCUDOS)`): os quatro escudos que eram o Pavês do
Juramento tingido ganham modelo próprio, na mesma montagem do braço esquerdo. O Pavês de Ossos é feito de tábuas de osso
amarradas com costelas cruzadas e um crânio de olhos acesos; o Escudo do Sal Rubro, um escudo de bico de arenito rubro com
cristais de sal na borda e o sol de sal aceso; o Escudo do Pântano Lúgubre, um disco de madeira afogada com aro enferrujado,
limo, algas e o olho fátuo na bossa; e o Baluarte Partido, um escudo-torre de ferro negro rachado ao meio, com brasa na fenda e o
canto perdido. A tinta da faixa sai desses quatro (a cor já está no modelo), e os ícones de 2 × 2 casas vêm do mesmo render
(`Art/icons/items/item_122` a `125`, no atlas). Prévias: `Art/previews/escudo_paves_ossos.png`, `escudo_sal_rubro.png`,
`escudo_pantano_lugubre.png` e `escudo_baluarte_rachado.png`.

Joias (`kezor_joias.py`: `build_joias()` + `export_v2(JOIAS)`): os onze anéis e amuletos (itens 600 a 610) eram desenhados em 2D
no ícone e caíam no chão como gema procedural; agora cada um tem modelo próprio. Anéis: basalto com pedra bruta presa em grampos,
ouro com o rubi pulsante, prata com a gota da maré em garras, ferro negro com a brasa em espinhos, prata com cristais de geada
rubra, osso com o crânio pequeno e o selo de ouro partido com a brasa na fenda. Amuletos, numa corrente fechada em gota que nasce
na argola do pingente: a lanterninha do lume acesa, a pedra de cinza com a runa ciano, o coração de pedra com brasa preso em garra
de ferro e o sol de sal com raios de cristal. No chão saem por `Models.LootModelPath` (escala 2,2 para ler na câmera), e os ícones
vêm do mesmo render (`Art/icons/items/item_600` a `610`; 600–607 trocam os desenhos 2D no atlas, 608–610 ganham casas livres).
Prévia: `Art/previews/joias_folha.png`.

Ícones de skills (`IconBaker`, desenho 2D): o atlas `UI/Icons/skills.png` tinha só 30 das 53 skills (as da Direção 2.0 e as
de arma mostravam só o nome). O gerador ganhou desenhos de cura (cruz; o sino com as ondas da badalada para a Invocadora, três
ondas quando cura o grupo), de provocação (escudo com o grito) e uma tabela por id para as skills que repetiriam o símbolo da
classe: chama, onda, raio, queda de astro, redemoinho e espíritos para a Arcanista; golpe descendente, machado, lança, escudo e
redemoinho para as skills de arma (fundo bronze quando servem a várias classes). O atlas foi refeito com as 53, no mesmo
empacotamento do "Gerar ícones" (o mesmo código, rodado fora do Unity). Prévia: `Art/previews/icones_skills.png`.

Dunas de Sal Rubro (`kezor_dunas.py`: `build_dunas()` + `export_v2(DUNAS)`): o mapa só tinha poços, colunas de sal e o templo, e
o resto era pedra e tronco de pântano tingidos de areia. Agora há ossadas de feras colossais nas encostas perto da borda (três
costelas de ~9 m, deitadas de bruços e meio enterradas, com costelas partidas e dunas no pé; três crânios afundados com um chifre
inteiro e outro quebrado), nove marcos de arenito comidos pelo vento com uma runa de sal acesa, e o espalhamento troca o tronco e
a árvore de pântano por arbustos secos de espinhos e ossos soltos. Os marcos evitam poços, templo, portais, a chegada e o centro
dos grupos de monstros (`WorldBuilder.BuildDuneLandmarks`); sem os modelos, o mapa volta ao que era. Prévia: `Art/previews/dunas_marcos.png`.

Escarpa da Geada Rubra e Pico da Geada Eterna (`kezor_geada.py`: `build_geada()` + `export_v2(GEADA)`): os dois mapas
espalhavam a árvore morta e o toco do pântano pintados de azul. Agora o espalhamento usa pinheiros tortos com neve nas camadas
de cima, troncos caídos e partidos com a raiz arrancada e pingentes, e rochedos com capa de neve (mais a pedra antiga tingida);
nas encostas aparecem até três cabeças de pedra de um colosso antigo, afundadas na neve, com a coroa rachada, gelo saindo de um
olho e uma brasa fria no outro. O espalhamento de marcos virou `WorldBuilder.ScatterLandmarks` (o mesmo das Dunas), que evita a
Fenda e o anel do cume. Prévia: `Art/previews/geada_kit.png`.

Pântanos (`kezor_pantano.py`: `build_pantano()` + `export_v2(PANTANO)`): metade das árvores mortas do Pântano de Turfa Negra e do
Lúgubre vira a árvore do brejo, em pé sobre raízes em arco, com copa rala e barba de musgo. Na beira das poças grandes aparecem
até três barcos de pesca meio afundados, com a proa para dentro da água, o remo caído e a rede podre; e longe das trilhas, duas
cabanas de palafita desabando, com o telhado de junco cedendo e uma lanterna de fungo aceso. No Lúgubre tudo fica cinzento e
longe da Ilha do Afogador (`WorldBuilder.BuildSwampLandmarks`). Prévia: `Art/previews/pantano_marcos.png`.

Masmorras (sem modelo novo, reaproveitando o kit gótico): nas Catacumbas, as velas do chão viram o candelabro de ferro e as
caixas com gema junto das paredes viram pilhas de crânios, caixões encostados e velas no chão; na Cidadela Partida, o entulho dos
salões passa a ser a pedra do Blender com a cor das lajes. Ficam num lote próprio (`— miudezas`), fora da troca de material das
paredes; sem os modelos, volta o procedural.

Vale de Brasalume (`kezor_vale.py`: `build_vale()` + `export_v2(VALE)`): para o Vale ler como mundo aberto, as duas estradas
ganham marcos de pedra a cada ~38 m, alternando de lado, com a seta entalhada em brasa fraca virada para a estrada; cada terceiro
marco vira um altarzinho com telhado de ardósia, vela acesa e oferendas. Em cada saída da vila há uma placa de encruzilhada com
três tábuas em seta (só símbolos queimados, sem letras) e uma lanterna apagada, e no meio do mato, longe da vila e das estradas,
até quatro acampamentos abandonados (fogueira com a última brasa, troncos de assento, tenda caída, caldeirão tombado).
`WorldBuilder.BuildValeLandmarks`. Prévia: `Art/previews/vale_marcos.png`.

Cripta de Vidro Negro (`kezor_cripta.py`: `build_cripta()` + `export_v2(CRIPTA)`): cada salão grande ganha dois vigias
encapuzados de vidro negro sobre pedestais, de costas para as paredes compridas, de mãos no pomo da espada fincada e com
rachaduras de brilho frio, e até quatro montes de cacos caídos do teto, fora do tapete do trono e longe dos pilares. No Vale, o
campo ganhou sub-bosque com o arbusto dos canteiros da vila. Prévia: `Art/previews/cripta_miudezas.png`.

Fortaleza de Cinzarrubra (`kezor_restos_cerco.py`: `build_restos()` + `export_v2(RESTOS)`): o entulho de fora da muralha
externa deixou de ser icosaedros soltos e virou montes de alvenaria derrubada (ameia tombada, blocos talhados, viga queimada,
pedras de catapulta e brasa), 1 ou 2 por grupo, tingidos para o tom da muralha. Quatro catapultas dos atacantes caídas de lado,
com o braço partido e a concha derramada, ficam no campo de fora: duas do lado dos portões, entre a muralha e os pontos de
renascer, e uma em cada flanco, cada uma com uma luz de brasa. Prévia: `Art/previews/restos_cerco.png`.

Miudezas de batalha (`kezor_armas.py`: `build_armas()` + `export_v2(ARMAS)`): suporte de armas de madeira com lanças, espadas,
machado e escudo pendurado, e restos de luta (escudo partido, espada fincada, elmo caído, lanças quebradas e um pano rasgado).
A Arena ganhou dois suportes nas pontas da arquibancada e quatro montes de restos entre a mureta e os paredões (nada dentro do
fosso); o Santuário da Vigília, dois suportes dos lados da chegada e oito montes junto às muralhas, fora dos portões; a Fortaleza,
dois suportes atrás do renascer do defensor e seis montes perto dos portões, fora do caminho reto. A Fortaleza também ganhou provisões do defensor: barris e caixotes da vila, puxados para o cinza, junto aos suportes e por dentro dos portões do meio e de dentro. Prévia:
`Art/previews/armas_batalha.png`. Na vila, um suporte fica encostado na fachada da Ferraria do Bram, de frente para a rua.

Chão do Bosque Cinzento (`kezor_bosque.py`: `build_bosque()` + `export_v2(BOSQUE)`): samambaias com frondes em dente de serra,
moitas de flores do campo (ocre, lilás apagado e branco-osso, na paleta dessaturada da Direção 2.0), tocos com raízes, musgo e
cogumelos de orelha, e troncos caídos ocos com musgo e samambaia nova. `WorldBuilder.BuildValeForestFloor` espalha tudo fora da
muralha: flores no cinturão de campo logo depois dela, samambaias, tocos e troncos cada vez mais densos no fundo do bosque; nada
nas estradas, nos portais, nas clareiras góticas nem nos obstáculos do servidor. Lotes de 40 m para o recorte de câmera. Prévia:
`Art/previews/bosque_chao.png`.

Poças dos pântanos (`kezor_brejo.py`: `build_brejo()` + `export_v2(BREJO)`): ilhas de nenúfares com folhas cortadas em V, botões
e flores claras boiando fora do anel de brilho de cada poça, e joelhos de raiz nodosos rasgando a água perto da margem das poças
maiores. No Pântano Lúgubre há menos nenúfares, mais raízes e tudo puxado para o cinza. Prévia: `Art/previews/brejo_pocas.png`.

Árvore morta e toco do pântano refeitos (`kezor_mortas.py`: `build_mortas()` + `export_v2(MORTAS)`): as duas peças antigas que
aparecem em quase todo mapa (pântanos, Vale, Escarpa, Pico, dunas) eram um tronco reto com espetos e um toco cônico. A árvore
agora tem tronco torto contínuo (tubo sem emendas), raízes abertas, galhos que se ramificam duas vezes e quebram em ponta e um
galho caído no pé; o toco tem topo lascado com miolo podre, raízes em contraforte, musgo de turfa e orelhas-de-pau. Mesmo nome,
tamanho e pivô dos antigos, então entram no lugar sem mudar código. Prévia: `Art/previews/arvore_toco_mortos.png`.

Pedra genérica refeita (`kezor_pedra.py`: `build_pedra()` + `export_v2(PEDRA)`): a pedra tingida das dunas, da Escarpa, do Pico,
dos pântanos e do entulho da Cidadela era um bloco de 40 triângulos; agora é um rochedo facetado partido por uma rachadura funda,
com a lasca solta encostada, uma pedra média e seixos no pé, em cinzas neutros para o tingimento de cada mapa. Mesmo tamanho e
pivô. Prévia: `Art/previews/pedra_refeita.png`.

Vila: três modelos antigos que estavam no projeto sem uso entram na rua. A bigorna fica ao lado do Ferreiro Bram, na frente do
galpão da forja; duas mesas de taverna ficam na frente da varanda da Taverna do Lume Velho; a lenha empilhada fica no oitão leste da
taverna. O feno e o varal antigos (amarelo e cores de bandeira saturados) foram refeitos na paleta sóbria (`kezor_feno_varal.py`: monte de feno com fardos amarrados e forcado; varal de quintal com lençol, camisa, panos, prendedores e cesto de vime) e entram também: o feno no lado norte do Estábulo do Doran, os varais em dois quintais dos cantos. Prévia: `Art/previews/feno_varal.png`. Cada um dos quatro sentinelas dos portões ganhou um suporte de armas na beira da avenida, do outro lado, de frente para ele.

Corvos (`kezor_corvo.py`: `build_corvo()` + `export_v2(CORVO)`): corvo em voo com as asas como filhos separados (AsaE e AsaD,
pivô no ombro). `CrowFlock.cs` monta bandos de 3 a 6 corvos rodeando no alto dos cemitérios góticos, de duas poças dos pântanos,
da Torre do Selo e do campo do cerco na Fortaleza, e de dois pontos das dunas, da Escarpa e do Pico. Cada corvo gira no seu
círculo, alterna bater de asas e planeio, sobe e desce devagar e inclina na curva. Nada em masmorras nem nos mapas de evento.
Prévia: `Art/previews/corvo.png`.

Chão dos planaltos (`kezor_chao_aberto.py`: `build_chao_aberto()` + `export_v2(CHAO_ABERTO)`): a Escarpa, o Pico e as Dunas ficam
fora da grama da vila e tinham o chão liso. `WorldBuilder.ScatterCover` (lotes de 40 m) espalha tufos de capim com geada e montes
de neve soprada na Escarpa e no Pico, longe das fendas, das agulhas, dos portais, dos paredões e do anel do cume, e touceiras de
capim seco com hastes de semente nas Dunas, longe dos poços de sal, das colunas e das muralhas do templo. Prévia:
`Art/previews/chao_planaltos.png`.

**Orçamento de triângulos (Direção 2.0).** Os doze props novos de cenário passaram do limite da bíblia de arte para objetos pequenos (50–800). Agora são montados facetados, sem o arredondamento das peças, o que combina com o estilo mid poly e corta de 1,5× a 6× os triângulos (a catapulta caiu de 6 672 para 1 708, o suporte de armas de 3 268 para 476). Como espalhamos centenas de samambaias e flores pelo Vale, isso pesa direto no desempenho. A camada gótica (`kezor_gotico.py`, `kezor_gotico2.py`, `kezor_gotico3.py`, 23 peças) passou pelo mesmo corte: o mausoléu foi de 22 232 para 3 024 triângulos (dentro do limite de prédio) e o muro em ruína de 8 508 para 956. Prévia: `Art/previews/gotico_facetado.png`. Depois vieram os marcos e as estruturas dos mapas (bancada, Vigília, tronos, cerco, Arena, Fortaleza, estandartes, dunas, geada, pântano, Vale e Afogador, 40 modelos): o Torreão foi de 20 150 para 2 182, a torre do cerco de 18 462 para 1 950, a Pira de 14 022 para 3 278 e o pinheiro nevado, que se repete centenas de vezes na Geada, de 3 700 para 702. Os blocos das muretas da Arena, o penhasco do cume, o pilar de sal e a vigia de vidro negro também (o bloco de muro baixo, que se repete pela borda dos mapas, foi de 2 140 para 348). Prévia: `Art/previews/marcos_facetados.png`. Os monstros continuam arredondados (facetados ficavam com cara de bloquinho, contra a regra de monstro orgânico); só os seis que tinham uma subdivisão inteira (lince, escorpião, harpia, serpe, sanguessuga e cão de brasa) perderam a subdivisão e ganharam caixas de um segmento por canto. Na prévia a diferença não aparece e eles ficaram de 2 a 3 vezes mais leves (o lince de 9 856 para 3 200). Outros treze monstros comuns ganharam só as caixas de um segmento por canto, sem diferença visível: o Carniceiro de Ossos foi de 20 612 para 10 568 (e para 5 384 com as 108 costelas finas facetadas) e o Brutamontes de 16 230 para 8 850. Esses dois e o Cavaleiro Hibernal ainda passam do teto de monstro comum; o resto do peso está nas peças orgânicas (ossos, pelos) e pede refazer o modelo.

Fauna do Vale (`kezor_fauna.py`: `build_fauna()` + `export_v2(FAUNA)`): cervo de galhada, corça e coelho-bravo, na paleta de terra sóbria. O cervo e a corça têm o pescoço com a cabeça (Cabeca) e as quatro patas como filhos, com o pivô no ombro e no quadril. `AmbientFauna.cs` solta nove manadas de 2 a 4 (um macho e corças) e 24 coelhos no Bosque Cinzento, longe da muralha, das estradas, dos portais e das clareiras góticas. Os bichos pastam de cabeça baixa mastigando, levantam a cabeça para olhar, andam em volta do lugar de costume com passo diagonal e disparam a galope (o coelho em pulos longos) quando um jogador chega a 11 m (7 m para o coelho), contornando obstáculos. É só enfeite do cliente, sem servidor e sem ataque. Prévia: `Art/previews/fauna_vale.png`. Nos dois pântanos, sapos (`Sapo`, 272 triângulos) ficam sentados na margem das poças maiores (até 32 no Pântano de Turfa, 12 no Lúgubre), pulam em arco para dentro da água quando alguém chega a 5 m e voltam a aparecer de 8 a 18 s depois, num ponto da margem longe dos jogadores. Prévia: `Art/previews/sapo.png`. Nas Dunas de Sal Rubro, 28 lagartos (`Lagarto`, 240 triângulos) tomam sol parados e correm em disparadas curtas, rabeando, para longe de quem chega a 6 m. Prévia: `Art/previews/lagarto.png`. No Pico da Geada, 20 lebres da neve (`LebreNeve`, 724 triângulos: o coelho com a pelagem clara de inverno) fazem o mesmo que os coelhos do Vale. Prévia: `Art/previews/lebre_neve.png`. Na Escarpa, sete rebanhos de 2 a 4 cabras-montesas (`CabraMontes`, 892 triângulos: o corpo do cervo mais baixo e cheio, chifres curvos para trás e barbicha, com os mesmos pivôs Cabeca e Pata0..3) se comportam como os cervos. Prévia: `Art/previews/cabra_montes.png`. Na Cripta e nas Catacumbas, `BatSwarm.cs` solta revoadas de 3 a 6 morcegos (`Morcego`, `kezor_morcego.py`, 470 triângulos, asas AsaE/AsaD com pivô no ombro) em até seis salões grandes: voam em laços tortos no alto das paredes e se agitam (mais rápidos e mais baixos) quando um jogador entra no salão. Prévia: `Art/previews/morcego.png`. Na Cripta, nas Catacumbas e na Cidadela Partida, 22 ratos (`Rato`, 308 triângulos) correm em disparadas curtas pelos salões, como os lagartos das Dunas. Prévia: `Art/previews/rato.png`. Nos pântanos, garças-cinzentas (`kezor_garca.py`: `Garca` de pé com a cabeça como filho, 436 triângulos; `GarcaVoo` com as asas AsaE/AsaD, 400) ficam na margem das poças grandes dando bicadas de pesca (6 no Pântano de Turfa, 3 no Lúgubre) e, quando alguém chega a 9 m, trocam para o modelo em voo e vão, em arco, até a poça mais longe dos jogadores. Prévia: `Art/previews/garca.png`. Nos céus da Escarpa, do Pico e das Dunas, o `CrowFlock` troca os corvos por uma ou duas águias-das-rochas por centro (`Aguia`, 430 triângulos, asas AsaE/AsaD), mais altas (18–26 m), em círculos largos e quase sempre planando. Prévia: `Art/previews/aguia.png`. Ainda não visto rodando no Unity.

Limpeza (2026-12-10): saíram de `Assets/Resources/Models/Environment` seis FBX da cidade v3 que nada no código carregava (`Casa3A`, `Casa3B`, `Casa3C`, `Casarao3`, `Taverna3` e `CaixotePilha`, 6,8 MB e até 89 mil triângulos cada). Tudo dentro de `Resources` entra no build do jogador mesmo sem uso; a fonte continua no histórico do git.

**Vale v5, mundo aberto (2026-12-10).** O Vale de Brasalume foi refeito do zero: o mapa passou de 360 m para 720 m, e a capital, murada, tem 200 m de lado, com 20 torres na muralha. Dentro dela há uma praça central com a fonte, um anel viário e um segundo anel de ruas residenciais, o Castelo do Lorde ao norte (`Castelo5`, 36 910 triângulos), o Templo da Chama a oeste (`Templo5`, 28 370), o Grande Mercado a nordeste, a Guilda a sudeste e o quarteirão de ofícios a sudoeste. Pela cidade andam 34 NPCs. A leste corre um rio sinuoso que bloqueia a passagem; ele se atravessa por três pontes de pedra (`Ponte5`, 6 076). Os portais do Pântano e da Cripta ficam do outro lado do rio, e os campos de caça vão se espalhando para longe da muralha. Fonte em `Art/scripts/kezor_capital5.py`, prévia em `Art/previews/capital5.png`. Heróis salvos na planta antiga voltam para a fonte (`LayoutVersion` 5). Ainda não visto rodando no Unity.

**Capital v5 removida (2026-12-10).** A capital do Vale v5 foi reprovada no teste e saiu inteira do mapa: muralha, castelo, templo, casas, ruas, mercado e os moradores decorativos. Fica uma clareira em volta da Fonte da Brasa (área segura de 28 m) com os NPCs de serviço (loja, forja, ofícios, baú, guilda e cerco) e o Sentinela Orvo no caminho do sul, provisoriamente, até a nova cidade ser desenhada. O resto do Vale (720 m, bosque, rio, pontes, monstros e portais) continua. `Castelo5` e `Templo5` saíram de `Resources` (a fonte fica em `Art/scripts/kezor_capital5.py`); `Ponte5` continua nas pontes. Heróis salvos na planta v5 voltam para a Fonte (`LayoutVersion` 6).

**Brasalume v6 em terraços (2026-12-10).** A capital voltou, agora pensada pelo caminho de chegada e não pela quantidade de prédios: três terraços num morro ao norte da Fonte. Embaixo (altura 3 m) ficam o portão sul e os portões leste e oeste, com estábulo, casas e o Sentinela Orvo. Uma escadaria larga sobe ao terraço da Praça (8 m), com a Fonte, a loja, a forja, a taverna, a casa de câmbio e os ofícios. Uma escadaria estreita sobe ao alto (16 m), com a guilda, a capela, o mirante e o **Farol da Brasa**, a torre de ~49 m cuja brasa (a 41 m) se vê de qualquer ponto do Vale. As peças da cidade v4 (casas, muralha, portões, torres) foram reaproveitadas; os muros de arrimo e as escadarias são procedurais (`WorldBuilder.City.cs`). Planta única em `Core/World/CityLayout.cs`, que serve para a colisão do servidor e para o terreno do cliente. Modelo novo: `Environment/Farol6.fbx` (5 060 triângulos, fonte em `Art/scripts/kezor_farol6.py`, prévia em `Art/previews/farol6.png`). Heróis salvos na planta anterior voltam para a Fonte (`LayoutVersion` 7). Ainda não visto rodando no Unity.
