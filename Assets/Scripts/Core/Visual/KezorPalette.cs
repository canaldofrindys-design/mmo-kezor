// GERADO por Tools/gerar-paleta.py a partir de design/art/paleta.json. Não edite à mão: mude o JSON e rode o script.
using System.Collections.Generic;

namespace Kezor.Core.Visual
{
    /// <summary>
    /// Paleta do Kezor (guia de arte, seção 4 e 8): cada cor do mundo, do herói, dos monstros, dos efeitos e da interface
    /// tem um nome. Use <c>KezorPalette.Mundo.Pedra[2]</c> em vez de escrever um hex novo; no cliente,
    /// <c>KezorLook.Hex(KezorPalette.Portais.Cripta)</c>. Rampas vão da sombra para a luz.
    /// </summary>
    public static class KezorPalette
    {
        /// <summary>Versão da paleta no JSON.</summary>
        public const int Version = 1;

        /// <summary>Grupo "mundo".</summary>
        public static class Mundo
        {
            public const string Carvao = "#1a1512";
            public const string FerroVelho = "#4a3f36";
            public const string MusgoCinza = "#4f5a3e";
            public const string OcrePedra = "#8a7656";
            public const string Nevoa = "#9aa4a8";
            public const string Luar = "#6f86a8";
            public static readonly string[] Pedra = { "#2e2823", "#4a3f36", "#6e6052", "#8f8270", "#b3a790" };
            public static readonly string[] PedraFria = { "#26282c", "#3e4148", "#5c6068", "#7f838a" };
            public static readonly string[] Madeira = { "#2a1d14", "#4a3324", "#6b4a32", "#8a6a48" };
            public static readonly string[] Terra = { "#2f271d", "#4a3d2c", "#6b5a42", "#8a7656" };
            public static readonly string[] Vegetacao = { "#1f2619", "#33402a", "#4f5a3e", "#6b7550" };
            public static readonly string[] Telhado = { "#2e1814", "#4f2620", "#6e3a2c", "#3a3f4a" };
            public static readonly string[] Agua = { "#141e22", "#22343b", "#36505a", "#5a747c" };
            public static readonly string[] TecidoMundo = { "#3a2622", "#5a3a30", "#7a5a44", "#9a8466" };
            public static readonly string[] Osso = { "#6b6250", "#9a907a", "#c2b89e" };
            public static readonly string[] Gelo = { "#4a5866", "#7f93a6", "#b8c8d6" };
        }

        /// <summary>Grupo "luz_e_fogo".</summary>
        public static class LuzEFogo
        {
            public const string Brasa = "#ff6a1a";
            public static readonly string[] Chama = { "#c8401a", "#ff6a1a", "#ff9a3a", "#ffc870" };
            public const string Janela = "#ffb347";
            public const string TochaPontual = "#ff7a2a";
            public const string LuarPontual = "#8fa6c8";
        }

        /// <summary>Grupo "portais".</summary>
        public static class Portais
        {
            public const string Vila = "#ffb347";
            public const string Pantano = "#9ac88a";
            public const string Cripta = "#8fa6c8";
            public const string Escarpa = "#e05a5a";
            public const string Catacumbas = "#c2a878";
            public const string Pico = "#9fd4f0";
            public const string Dunas = "#e8907a";
            public const string Lugubre = "#6fb8a0";
            public const string Cidadela = "#e07a3a";
            public const string Vigilia = "#f08a4a";
            public const string Arena = "#d07060";
            public const string Fortaleza = "#c8704e";
        }

        /// <summary>Grupo "cripta_vidro_negro".</summary>
        public static class CriptaVidroNegro
        {
            public const string Brilho = "#7f9cc0";
            public const string Tapete = "#22242e";
            public static readonly string[] Trono = { "#1c1c22", "#2a2c36" };
        }

        /// <summary>Grupo "catacumbas_ossario".</summary>
        public static class CatacumbasOssario
        {
            public const string Brilho = "#b8925a";
            public const string Tapete = "#2a231c";
            public static readonly string[] Trono = { "#2b2620", "#4a4136" };
        }

        /// <summary>Grupo "pico_geada_eterna".</summary>
        public static class PicoGeadaEterna
        {
            public const string Brilho = "#8fd0f0";
            public const string Gelo = "#cfe8f5";
            public static readonly string[] Rocha = { "#4a5260", "#6a7686" };
        }

        /// <summary>Grupo "dunas_sal_rubro".</summary>
        public static class DunasSalRubro
        {
            public static readonly string[] Areia = { "#b0664a", "#c8805e" };
            public const string Sal = "#f0dcd4";
            public const string Brilho = "#f0a090";
            public static readonly string[] Arenito = { "#8a5a44", "#a87458" };
        }

        /// <summary>Grupo "pantano_lugubre".</summary>
        public static class PantanoLugubre
        {
            public const string Agua = "#0e1618";
            public static readonly string[] Lodo = { "#23261e", "#2e3126" };
            public static readonly string[] Musgo = { "#2c3a2a", "#38452f" };
            public const string Fatua = "#7fe0c0";
            public static readonly string[] Pedra = { "#3a3f3c", "#525853" };
        }

        /// <summary>Grupo "cidadela_partida".</summary>
        public static class CidadelaPartida
        {
            public static readonly string[] Pedra = { "#3c3a3a", "#4e4b49" };
            public const string Basalto = "#24211f";
            public const string Brasa = "#e0702a";
            public const string Tapete = "#2a1a14";
        }

        /// <summary>Grupo "santuario_vigilia".</summary>
        public static class SantuarioVigilia
        {
            public static readonly string[] Pedra = { "#3a3230", "#4a403b" };
            public const string Cinza = "#5c5450";
            public const string Chama = "#ff7a24";
            public const string Nucleo = "#ffc07a";
            public const string Ferro = "#2a2624";
        }

        /// <summary>Grupo "arena_crepusculo".</summary>
        public static class ArenaCrepusculo
        {
            public static readonly string[] Areia = { "#4a3a30", "#5a4838" };
            public static readonly string[] Pedra = { "#3e3836", "#55504a" };
            public const string Crepusculo = "#7a3a3a";
            public const string Tocha = "#f07a30";
            public const string Estandarte = "#6a2020";
        }

        /// <summary>Grupo "fortaleza_cinzarrubra".</summary>
        public static class FortalezaCinzarrubra
        {
            public static readonly string[] Muralha = { "#3e3634", "#524844", "#665a54" };
            public static readonly string[] Chao = { "#2e2826", "#3a3230" };
            public const string Cinza = "#5a504c";
            public const string Caminho = "#4a3e36";
            public const string Ferro = "#262220";
            public const string Brasa = "#e8682a";
            public const string Estandarte = "#5a1c18";
        }

        /// <summary>Grupo "heroi".</summary>
        public static class Heroi
        {
            public static readonly string[] Metal = { "#2a2d32", "#4a4f57", "#7a8089", "#b4bac2", "#e2e6ea" };
            public static readonly string[] MetalEscuro = { "#1c1a1a", "#34302e", "#524c46" };
            public static readonly string[] Bronze = { "#4e3b24", "#8a6a3e", "#c49a5a" };
            public static readonly string[] Ouro = { "#6b4f1e", "#b08a3e", "#e8c27a" };
            public static readonly string[] Couro = { "#24170f", "#3f2a1a", "#5f4129", "#80603e" };
            public static readonly string[] Pele = { "#6b4a36", "#9a6e52", "#c49a7a", "#e0bfa0" };
            public static readonly string[] AcentoGuardiao = { "#4a1a16", "#7a2a22", "#a63a2c" };
            public static readonly string[] AcentoArcanista = { "#22203a", "#3a3462", "#5a5090" };
            public static readonly string[] AcentoPatrulheiro = { "#1f2a1a", "#34472a", "#56703e" };
            public static readonly string[] AcentoLamina = { "#1e2230", "#323a52", "#4f5c80" };
            public static readonly string[] AcentoComandante = { "#3a1414", "#6a2020", "#9a3a1c" };
            public static readonly string[] AcentoInvocadora = { "#2a1a30", "#48305a", "#6e4a86" };
            public static readonly string[] AcentoPunho = { "#2e1a10", "#5a2e14", "#8a4a1e" };
        }

        /// <summary>Grupo "monstro".</summary>
        public static class Monstro
        {
            public static readonly string[] Carne = { "#3a2420", "#5a3a30", "#7a5446" };
            public static readonly string[] Quitina = { "#1a1820", "#2e2a38", "#4a4458" };
            public static readonly string[] Pelo = { "#2a2622", "#4a433b", "#6e655a" };
            public static readonly string[] BrasaMonstro = { "#7a2a10", "#c8501a" };
            public static readonly string[] MusgoMonstro = { "#2a3a20", "#46602e", "#6a8a40" };
        }

        /// <summary>Grupo "efeitos".</summary>
        public static class Efeitos
        {
            public static readonly string[] Fogo = { "#c8401a", "#ff7a2a", "#ffc870" };
            public static readonly string[] Gelo = { "#4a7aa0", "#8fc0e0", "#d8eef8" };
            public static readonly string[] Raio = { "#5a6ad0", "#a8b8ff", "#eef0ff" };
            public static readonly string[] Veneno = { "#3a5a1a", "#7aa83a", "#c8e07a" };
            public static readonly string[] Sombra = { "#2a1a3a", "#5a3a7a", "#9a7ac0" };
            public static readonly string[] Sagrado = { "#8a6a2a", "#e8c27a", "#fff0c8" };
            public static readonly string[] Sangue = { "#5a1010", "#a62020", "#e05040" };
            public static readonly string[] Vida = { "#2a6a2a", "#8fe08f" };
        }

        /// <summary>Grupo "interface".</summary>
        public static class Interface
        {
            public static readonly string[] Carvao = { "#0d0b0c", "#16120f", "#241c16", "#33281f" };
            public static readonly string[] Ferro = { "#2b241f", "#4a3f36", "#6e6052" };
            public static readonly string[] Bronze = { "#4e3b24", "#8a6a3e", "#c49a5a" };
            public const string Brasa = "#ff6a1a";
            public const string Ambar = "#ffb347";
            public const string Ouro = "#e8c27a";
            public static readonly string[] Texto = { "#efe6d4", "#b9ad97", "#7d7366", "#55504a" };
            public static readonly string[] Vida = { "#c8261c", "#ff5a3a" };
            public static readonly string[] Mana = { "#2457c8", "#6ab0ff" };
            public const string Experiencia = "#d4a94a";
            public const string Ok = "#8fe08f";
            public const string Perigo = "#ff6a5a";
            public const string Info = "#8fd0ff";
            public const string Grupo = "#8fd0ff";
            public const string Pk = "#ff6a5a";
            public const string PkAlto = "#c8261c";
            public const string Comum = "#e8e2d0";
            public static readonly string[] BrasaoCampo = { "#7a1e1a", "#1e3a6e", "#24502e", "#2a2420", "#6e4a1e", "#4e5560" };
            public static readonly string[] BrasaoCarga = { "#e8c27a", "#d8d0c0", "#0d0b0c" };
        }

        /// <summary>Grupo "reservado_itens".</summary>
        public static class ReservadoItens
        {
            public const string Runa7 = "#bfe3ff";
            public const string Runa9 = "#ffd36a";
            public const string Runa11 = "#ff8a2a";
            public const string Runa13 = "#a77bff";
            public const string Runa15 = "#7af0ff";
            public const string Ascendente = "#6dff9e";
            public const string Epico = "#ff8a3a";
        }

        /// <summary>Luz e névoa de um mapa (guia de arte, seção 2): cores em hex e névoa em metros.</summary>
        public sealed class Ambience
        {
            public string Sun = "", Sky = "", Ground = "", Fog = "";
            public float FogStart, FogEnd, FogStrength;
        }

        /// <summary>Ambientes por nome (vale_noite, vale_dia, pantano, cripta, escarpa).</summary>
        public static readonly IReadOnlyDictionary<string, Ambience> Ambiences = new Dictionary<string, Ambience>
        {
            ["vale_noite"] = new Ambience { Sun = "#404d73", Sky = "#2b3654", Ground = "#120f12", Fog = "#0d111c", FogStart = 34f, FogEnd = 82f, FogStrength = 0.88f },
            ["vale_dia"] = new Ambience { Sun = "#ffedcc", Sky = "#8c9cb4", Ground = "#453d30", Fog = "#9aa8b8", FogStart = 45f, FogEnd = 130f, FogStrength = 0.55f },
            ["pantano"] = new Ambience { Sun = "#9eb38c", Sky = "#526154", Ground = "#24261c", Fog = "#2b362b", FogStart = 10f, FogEnd = 46f, FogStrength = 0.92f },
            ["cripta"] = new Ambience { Sun = "#7f8799", Sky = "#646c80", Ground = "#1e1c22", Fog = "#0c0d12", FogStart = 12f, FogEnd = 40f, FogStrength = 0.95f },
            ["escarpa"] = new Ambience { Sun = "#c7d6f2", Sky = "#8094b3", Ground = "#4d5261", Fog = "#5c6b85", FogStart = 18f, FogEnd = 62f, FogStrength = 0.9f },
            ["catacumbas"] = new Ambience { Sun = "#9a8a70", Sky = "#5e564a", Ground = "#1f1a15", Fog = "#100d0a", FogStart = 12f, FogEnd = 42f, FogStrength = 0.95f },
            ["pico"] = new Ambience { Sun = "#dbe8fa", Sky = "#9fb2cc", Ground = "#5a6070", Fog = "#7d8ca6", FogStart = 16f, FogEnd = 54f, FogStrength = 0.92f },
            ["dunas"] = new Ambience { Sun = "#ffd2a8", Sky = "#d0a088", Ground = "#6a4030", Fog = "#b8907a", FogStart = 22f, FogEnd = 70f, FogStrength = 0.85f },
            ["lugubre"] = new Ambience { Sun = "#8fa8a0", Sky = "#4a5a5c", Ground = "#1c201a", Fog = "#2a3634", FogStart = 10f, FogEnd = 44f, FogStrength = 0.95f },
            ["cidadela"] = new Ambience { Sun = "#b09a88", Sky = "#5a4e48", Ground = "#201a17", Fog = "#16110f", FogStart = 14f, FogEnd = 46f, FogStrength = 0.95f },
            ["vigilia"] = new Ambience { Sun = "#d0a080", Sky = "#5a3a2c", Ground = "#231814", Fog = "#1c120e", FogStart = 18f, FogEnd = 60f, FogStrength = 0.9f },
            ["arena"] = new Ambience { Sun = "#d08a6a", Sky = "#4a2a2a", Ground = "#1e1614", Fog = "#24161a", FogStart = 20f, FogEnd = 62f, FogStrength = 0.85f },
            ["fortaleza"] = new Ambience { Sun = "#e0c2a8", Sky = "#6e6064", Ground = "#2a2220", Fog = "#3a302e", FogStart = 28f, FogEnd = 90f, FogStrength = 0.8f },
        };

        /// <summary>Todas as cores da paleta (sem os ambientes), na ordem do JSON. Para testes e auditoria.</summary>
        public static readonly string[] All =
        {
            "#1a1512", "#4a3f36", "#4f5a3e", "#8a7656", "#9aa4a8", "#6f86a8", "#2e2823", "#4a3f36",
            "#6e6052", "#8f8270", "#b3a790", "#26282c", "#3e4148", "#5c6068", "#7f838a", "#2a1d14",
            "#4a3324", "#6b4a32", "#8a6a48", "#2f271d", "#4a3d2c", "#6b5a42", "#8a7656", "#1f2619",
            "#33402a", "#4f5a3e", "#6b7550", "#2e1814", "#4f2620", "#6e3a2c", "#3a3f4a", "#141e22",
            "#22343b", "#36505a", "#5a747c", "#3a2622", "#5a3a30", "#7a5a44", "#9a8466", "#6b6250",
            "#9a907a", "#c2b89e", "#4a5866", "#7f93a6", "#b8c8d6", "#ff6a1a", "#c8401a", "#ff6a1a",
            "#ff9a3a", "#ffc870", "#ffb347", "#ff7a2a", "#8fa6c8", "#ffb347", "#9ac88a", "#8fa6c8",
            "#e05a5a", "#c2a878", "#9fd4f0", "#e8907a", "#6fb8a0", "#e07a3a", "#f08a4a", "#d07060",
            "#c8704e", "#7f9cc0", "#22242e", "#1c1c22", "#2a2c36", "#b8925a", "#2a231c", "#2b2620",
            "#4a4136", "#8fd0f0", "#cfe8f5", "#4a5260", "#6a7686", "#b0664a", "#c8805e", "#f0dcd4",
            "#f0a090", "#8a5a44", "#a87458", "#0e1618", "#23261e", "#2e3126", "#2c3a2a", "#38452f",
            "#7fe0c0", "#3a3f3c", "#525853", "#3c3a3a", "#4e4b49", "#24211f", "#e0702a", "#2a1a14",
            "#3a3230", "#4a403b", "#5c5450", "#ff7a24", "#ffc07a", "#2a2624", "#4a3a30", "#5a4838",
            "#3e3836", "#55504a", "#7a3a3a", "#f07a30", "#6a2020", "#3e3634", "#524844", "#665a54",
            "#2e2826", "#3a3230", "#5a504c", "#4a3e36", "#262220", "#e8682a", "#5a1c18", "#2a2d32",
            "#4a4f57", "#7a8089", "#b4bac2", "#e2e6ea", "#1c1a1a", "#34302e", "#524c46", "#4e3b24",
            "#8a6a3e", "#c49a5a", "#6b4f1e", "#b08a3e", "#e8c27a", "#24170f", "#3f2a1a", "#5f4129",
            "#80603e", "#6b4a36", "#9a6e52", "#c49a7a", "#e0bfa0", "#4a1a16", "#7a2a22", "#a63a2c",
            "#22203a", "#3a3462", "#5a5090", "#1f2a1a", "#34472a", "#56703e", "#1e2230", "#323a52",
            "#4f5c80", "#3a1414", "#6a2020", "#9a3a1c", "#2a1a30", "#48305a", "#6e4a86", "#2e1a10",
            "#5a2e14", "#8a4a1e", "#3a2420", "#5a3a30", "#7a5446", "#1a1820", "#2e2a38", "#4a4458",
            "#2a2622", "#4a433b", "#6e655a", "#7a2a10", "#c8501a", "#2a3a20", "#46602e", "#6a8a40",
            "#c8401a", "#ff7a2a", "#ffc870", "#4a7aa0", "#8fc0e0", "#d8eef8", "#5a6ad0", "#a8b8ff",
            "#eef0ff", "#3a5a1a", "#7aa83a", "#c8e07a", "#2a1a3a", "#5a3a7a", "#9a7ac0", "#8a6a2a",
            "#e8c27a", "#fff0c8", "#5a1010", "#a62020", "#e05040", "#2a6a2a", "#8fe08f", "#0d0b0c",
            "#16120f", "#241c16", "#33281f", "#2b241f", "#4a3f36", "#6e6052", "#4e3b24", "#8a6a3e",
            "#c49a5a", "#ff6a1a", "#ffb347", "#e8c27a", "#efe6d4", "#b9ad97", "#7d7366", "#55504a",
            "#c8261c", "#ff5a3a", "#2457c8", "#6ab0ff", "#d4a94a", "#8fe08f", "#ff6a5a", "#8fd0ff",
            "#8fd0ff", "#ff6a5a", "#c8261c", "#e8e2d0", "#7a1e1a", "#1e3a6e", "#24502e", "#2a2420",
            "#6e4a1e", "#4e5560", "#e8c27a", "#d8d0c0", "#0d0b0c", "#bfe3ff", "#ffd36a", "#ff8a2a",
            "#a77bff", "#7af0ff", "#6dff9e", "#ff8a3a",
        };
    }
}
