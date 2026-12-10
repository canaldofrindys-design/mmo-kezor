using System;

namespace Kezor.Core.Characters
{
    /// <summary>
    /// Raças originais de Kezor (design/gdd/racas-e-profissoes.md §3.1). <see cref="None"/> é o herói antigo, criado antes da
    /// Direção 2.0 sem raça escolhida: o servidor dá a raça padrão da classe ao carregar o save.
    /// </summary>
    public enum Race { None = 0, Human = 1, Silvan = 2, Umbral = 3, Cinzan = 4, Rochan = 5 }

    /// <summary>
    /// Definição de uma raça: bônus de atributos somados na criação (e no renascimento), bônus percentuais permanentes e as
    /// classes que a raça pode seguir. Os números ficam aqui, num lugar só, para o balanceamento.
    /// </summary>
    /// <example><code>
    /// var def = RaceDefinition.Get(Race.Rochan);
    /// if (!def.Allows(CharacterClass.Arcanist)) { /* "Rochanos não seguem o caminho do Arcanista" */ }
    /// </code></example>
    public sealed class RaceDefinition
    {
        public Race Race;
        public string DisplayName = "";
        /// <summary>Código de 3 letras do protocolo (CREATE nome classe raça).</summary>
        public string Code = "";
        public string Lore = "";
        /// <summary>Somado aos atributos de base da classe na criação.</summary>
        public Attributes StatBonus;
        /// <summary>Bônus percentuais permanentes (vida, mana, velocidade de movimento, crítico, taxa de defesa, crafting).</summary>
        public int HpPercent, MpPercent, MoveSpeedPercent, CritPercent, DefenseRatePercent, CraftBonusPercent;
        /// <summary>Classes que a raça pode seguir.</summary>
        public ClassMask Classes;
        /// <summary>Traço racial em uma linha (tela de criação).</summary>
        public string Trait = "";
        /// <summary>
        /// Proporção do corpo (só visual, o cliente escala o modelo): altura e largura relativas ao humano. A colisão e o
        /// alcance não mudam, para nenhuma raça ganhar vantagem por tamanho.
        /// </summary>
        public float BodyHeight = 1f, BodyWidth = 1f;

        public bool Allows(CharacterClass c) => (Classes & ClassDefinition.MaskOf(c)) != 0;

        public static readonly RaceDefinition Unbound = new RaceDefinition
        {
            Race = Race.None, DisplayName = "Sem raça", Code = "---", Classes = ClassMask.All, Trait = "herói anterior às raças"
        };

        public static readonly RaceDefinition Human = new RaceDefinition
        {
            Race = Race.Human, DisplayName = "Humano", Code = "HUM",
            Lore = "O povo de Brasalume, que reergueu a vila depois das Cinzas. Aprende qualquer ofício de armas ou de saber.",
            StatBonus = new Attributes(2, 2, 2, 2), HpPercent = 0, MpPercent = 0, DefenseRatePercent = 5,
            Classes = ClassMask.Warden | ClassMask.Arcanist | ClassMask.Ranger | ClassMask.Bladeweaver | ClassMask.Commander,
            Trait = "Versátil: +2 em todos os atributos e +5% de taxa de defesa"
        };

        public static readonly RaceDefinition Silvan = new RaceDefinition
        {
            Race = Race.Silvan, DisplayName = "Silvano", Code = "SIL",
            Lore = "Guardiões do Bosque Cinzento, de vida longa e passos leves. Ouvem o Véu como quem ouve o vento.",
            StatBonus = new Attributes(0, 4, 0, 4), MpPercent = 5, MoveSpeedPercent = 5,
            Classes = ClassMask.Ranger | ClassMask.Arcanist | ClassMask.Invoker,
            BodyHeight = 1.04f, BodyWidth = 0.94f,
            Trait = "Ágil: +5% de velocidade de movimento e +5% de mana"
        };

        public static readonly RaceDefinition Umbral = new RaceDefinition
        {
            Race = Race.Umbral, DisplayName = "Umbral", Code = "UMB",
            Lore = "Nascidos à sombra do Véu, de pele cinza-azulada. Golpeiam primeiro e perguntam depois.",
            StatBonus = new Attributes(3, 3, -2, 4), HpPercent = -5, CritPercent = 5,
            Classes = ClassMask.Bladeweaver | ClassMask.Invoker | ClassMask.Arcanist | ClassMask.Ranger,
            BodyHeight = 1.0f, BodyWidth = 0.96f,
            Trait = "Letal: +5% de chance de crítico, −5% de vida"
        };

        public static readonly RaceDefinition Cinzan = new RaceDefinition
        {
            Race = Race.Cinzan, DisplayName = "Cinzano", Code = "CIN",
            Lore = "Tribos das planícies queimadas que sobreviveram às Cinzas. Corpos enormes, vozes de trovão.",
            StatBonus = new Attributes(4, -2, 6, 0), HpPercent = 10, MoveSpeedPercent = -3,
            Classes = ClassMask.Warden | ClassMask.EmberFist | ClassMask.Commander | ClassMask.Invoker,
            BodyHeight = 1.08f, BodyWidth = 1.1f,
            Trait = "Robusto: +10% de vida, −3% de velocidade de movimento"
        };

        public static readonly RaceDefinition Rochan = new RaceDefinition
        {
            Race = Race.Rochan, DisplayName = "Rochano", Code = "ROC",
            Lore = "Mineiros e ferreiros das encostas de pedra. Baixos, teimosos e os melhores artesãos de Kezor.",
            StatBonus = new Attributes(3, 0, 5, 0), HpPercent = 5, CraftBonusPercent = 10,
            Classes = ClassMask.Warden | ClassMask.EmberFist | ClassMask.Commander,
            BodyHeight = 0.86f, BodyWidth = 1.12f,
            Trait = "Artesão: +10% de sucesso no crafting e +5% de vida"
        };

        /// <summary>As cinco raças jogáveis (sem <see cref="Unbound"/>), na ordem da tela de criação.</summary>
        public static readonly RaceDefinition[] Playable = { Human, Silvan, Umbral, Cinzan, Rochan };

        public static RaceDefinition Get(Race r) => r switch
        {
            Race.Human => Human, Race.Silvan => Silvan, Race.Umbral => Umbral,
            Race.Cinzan => Cinzan, Race.Rochan => Rochan, _ => Unbound
        };

        /// <summary>Raça dada a quem não escolheu (CREATE sem raça, save antigo): a primeira raça jogável que aceita a classe.</summary>
        public static Race DefaultFor(CharacterClass c)
        {
            foreach (var r in Playable) if (r.Allows(c)) return r.Race;
            return Race.Human;
        }

        public static bool TryParse(string code, out Race race)
        {
            foreach (var d in Playable)
                if (string.Equals(d.Code, code, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(d.Race.ToString(), code, StringComparison.OrdinalIgnoreCase)) { race = d.Race; return true; }
            race = Race.None; return false;
        }
    }
}
