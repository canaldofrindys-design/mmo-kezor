using System;
using System.Collections.Generic;

namespace Kezor.Core.Characters
{
    /// <summary>Bônus permanentes de uma profissão (já somados dos ofícios anteriores: vale só o da profissão atual).</summary>
    public struct ProfessionBonus
    {
        public int HpPercent, MpPercent, DamagePercent, MagicPercent, DefensePercent, CritPercent, AttackSpeed, ReductionPercent, MoveSpeedPercent, HealPercent;
    }

    /// <summary>
    /// Uma profissão (design/gdd/racas-e-profissoes.md §3.3): cada classe de base se divide em dois caminhos no 1º ofício
    /// (nível 20); cada caminho avança no 2º (nível 40) e no 3º ofício (nível 70). Id = classe·100 + caminho·10 + ofício.
    /// </summary>
    /// <example><code>
    /// var next = ProfessionCatalog.Choices(heroi);            // o que o herói pode escolher agora
    /// var why = ProfessionCatalog.CanChange(heroi, next[0]);  // "" = pode
    /// </code></example>
    /// <summary>Papel no grupo para o bônus de experiência (combate-de-grupo.md, "Bônus por papéis").</summary>
    public enum PartyRole { None = 0, Front = 1, Healer = 2, Support = 3, Damage = 4 }

    public sealed class ProfessionDefinition
    {
        public int Id;
        public CharacterClass Class;
        /// <summary>1, 2 ou 3 (ofício).</summary>
        public int Tier;
        /// <summary>Caminho: 1 ou 2.</summary>
        public int Path;
        /// <summary>Profissão de que esta avança (0 no 1º ofício: vem da classe de base).</summary>
        public int ParentId;
        public string Name = "";
        /// <summary>Papel no grupo (linha de frente, cura, controle, dano...).</summary>
        public string Role = "";
        public string Description = "";
        public ProfessionBonus Bonus;

        /// <summary>
        /// Papel que conta no bônus de grupo: os caminhos de linha de frente (Guardião 1, Punho 1), de cura (Invocadora 1) e de
        /// suporte (Comandante 1) são papéis-chave; o resto é dano.
        /// </summary>
        public PartyRole PartyRole => (Class, Path) switch
        {
            (CharacterClass.Warden, 1) or (CharacterClass.EmberFist, 1) => PartyRole.Front,
            (CharacterClass.Invoker, 1) => PartyRole.Healer,
            (CharacterClass.Commander, 1) => PartyRole.Support,
            _ => PartyRole.Damage,
        };

        public int MinLevel => ProfessionCatalog.TierLevel(Tier);
        public long GoldCost => ProfessionCatalog.TierCost(Tier);
    }

    /// <summary>Catálogo das 42 profissões (7 classes × 2 caminhos × 3 ofícios) e as regras de troca.</summary>
    public static class ProfessionCatalog
    {
        /// <summary>Nível mínimo de cada ofício (1º, 2º, 3º).</summary>
        public static readonly int[] TierLevels = { 20, 40, 70 };
        /// <summary>Custo em ouro de cada ofício (pago ao Mestre de Ofícios).</summary>
        public static readonly long[] TierCosts = { 10_000, 250_000, 3_000_000 };
        public const int MaxTier = 3;

        public static int TierLevel(int tier) => TierLevels[Math.Clamp(tier, 1, MaxTier) - 1];
        public static long TierCost(int tier) => TierCosts[Math.Clamp(tier, 1, MaxTier) - 1];

        private static readonly Dictionary<int, ProfessionDefinition> ById = new Dictionary<int, ProfessionDefinition>();
        public static readonly List<ProfessionDefinition> All = new List<ProfessionDefinition>();

        public static ProfessionDefinition? Get(int id) => id != 0 && ById.TryGetValue(id, out var p) ? p : null;

        /// <summary>Id da profissão: classe·100 + caminho·10 + ofício (Guardião caminho 1 ofício 2 = 12; Arcanista = 1xx...).</summary>
        public static int IdOf(CharacterClass c, int path, int tier) => ((int)c + 1) * 100 + path * 10 + tier;

        /// <summary>O ofício atual do herói (0 = classe de base).</summary>
        public static int TierOf(int professionId) => Get(professionId)?.Tier ?? 0;

        /// <summary>Profissões que o herói pode escolher a seguir (sem olhar nível nem ouro): 2 no 1º ofício, 1 nos outros.</summary>
        public static List<ProfessionDefinition> Choices(Character c)
        {
            var list = new List<ProfessionDefinition>();
            var cur = Get(c.ProfessionId);
            foreach (var p in All)
            {
                if (p.Class != c.Class) continue;
                if (cur == null ? p.Tier == 1 : p.ParentId == cur.Id) list.Add(p);
            }
            return list;
        }

        /// <summary>Por que o herói não pode virar <paramref name="p"/> agora ("" = pode). Não confere a vila nem cobra o ouro.</summary>
        public static string CanChange(Character c, ProfessionDefinition p)
        {
            if (p.Class != c.Class) return "essa profissão é de outra classe";
            var cur = Get(c.ProfessionId);
            if (cur != null && cur.Tier >= MaxTier) return "você já está no último ofício";
            if (cur == null ? p.Tier != 1 : p.ParentId != cur.Id) return $"{p.Name} não segue da sua profissão atual";
            if (c.Level < p.MinLevel) return $"requer nível {p.MinLevel}";
            if (c.Gold < p.GoldCost) return $"ouro insuficiente ({p.GoldCost})";
            return "";
        }

        private static void Add(CharacterClass cls, int path, string role, (string name, string desc)[] tiers, ProfessionBonus[] bonus)
        {
            for (int t = 1; t <= MaxTier; t++)
            {
                var p = new ProfessionDefinition
                {
                    Id = IdOf(cls, path, t), Class = cls, Tier = t, Path = path, ParentId = t == 1 ? 0 : IdOf(cls, path, t - 1),
                    Name = tiers[t - 1].name, Description = tiers[t - 1].desc, Role = role, Bonus = bonus[t - 1]
                };
                ById[p.Id] = p; All.Add(p);
            }
        }

        private static ProfessionBonus[] Scale(ProfessionBonus b)
        {   // 1º ofício = base, 2º = ×2, 3º = ×3 (os bônus de cada ofício já incluem os anteriores)
            var r = new ProfessionBonus[MaxTier];
            for (int t = 1; t <= MaxTier; t++)
                r[t - 1] = new ProfessionBonus
                {
                    HpPercent = b.HpPercent * t, MpPercent = b.MpPercent * t, DamagePercent = b.DamagePercent * t, MagicPercent = b.MagicPercent * t,
                    DefensePercent = b.DefensePercent * t, CritPercent = b.CritPercent * t, AttackSpeed = b.AttackSpeed * t,
                    ReductionPercent = b.ReductionPercent * t, MoveSpeedPercent = b.MoveSpeedPercent * t, HealPercent = b.HealPercent * t
                };
            return r;
        }

        static ProfessionCatalog()
        {
            // ---- Guardião Rúnico
            Add(CharacterClass.Warden, 1, "Linha de frente (tanque)", new[]
            {
                ("Baluarte", "Escudo erguido e runas de proteção: segura os monstros longe do grupo."),
                ("Muralha Juramentada", "Juramentos gravados no escudo devolvem parte da dor a quem ataca."),
                ("Bastião Eterno", "Uma fortaleza viva: o grupo inteiro se esconde atrás dele."),
            }, Scale(new ProfessionBonus { HpPercent = 8, DefensePercent = 8, ReductionPercent = 2 }));
            Add(CharacterClass.Warden, 2, "Dano corpo a corpo", new[]
            {
                ("Carrasco Rúnico", "Larga o escudo e ergue armas de duas mãos com runas de fúria."),
                ("Ceifador de Juramentos", "Cada juramento quebrado vira força no próximo golpe."),
                ("Senhor da Ruína", "Golpes que racham a terra e a armadura de quem estiver na frente."),
            }, Scale(new ProfessionBonus { DamagePercent = 7, CritPercent = 2, HpPercent = 3 }));
            // ---- Arcanista do Véu
            Add(CharacterClass.Arcanist, 1, "Dano mágico", new[]
            {
                ("Piromante do Véu", "Puxa do Véu o fogo que queimou as planícies."),
                ("Arquimago da Brasa", "Chamas que ficam no chão e consomem grupos inteiros."),
                ("Chama Primordial", "O fogo do princípio do mundo, que nenhuma armadura detém."),
            }, Scale(new ProfessionBonus { MagicPercent = 8, CritPercent = 1 }));
            Add(CharacterClass.Arcanist, 2, "Controle", new[]
            {
                ("Tecelão de Geada", "Gelo que prende e retarda: o inimigo chega devagar ao grupo."),
                ("Vidente do Inverno", "Lê o frio do Véu e congela a vontade dos inimigos."),
                ("Soberano da Geada", "Tempestades de gelo que param exércitos."),
            }, Scale(new ProfessionBonus { MagicPercent = 5, MpPercent = 6, DefensePercent = 3 }));
            // ---- Patrulheiro Selvagem
            Add(CharacterClass.Ranger, 1, "Dano à distância", new[]
            {
                ("Flecha Silenciosa", "Um disparo, um abate: precisão acima de tudo."),
                ("Mira Fantasma", "A flecha encontra o ponto fraco que ninguém viu."),
                ("Arqueiro do Crepúsculo", "Atira da linha do horizonte antes de ser visto."),
            }, Scale(new ProfessionBonus { DamagePercent = 6, CritPercent = 3 }));
            Add(CharacterClass.Ranger, 2, "Batedor e velocidade", new[]
            {
                ("Batedor das Trilhas", "Conhece cada atalho do bosque e corre como o vento."),
                ("Caçador de Sombras", "Armadilhas e disparos rápidos na retaguarda inimiga."),
                ("Lobo Cinzento", "O predador do Bosque Cinzento: rápido, incansável, letal."),
            }, Scale(new ProfessionBonus { AttackSpeed = 4, MoveSpeedPercent = 3, DamagePercent = 3 }));
            // ---- Lâmina Arcana
            Add(CharacterClass.Bladeweaver, 1, "Duelista", new[]
            {
                ("Duelista Arcano", "Esgrima pura, com runas só no fio da lâmina."),
                ("Lâmina Espectral", "A espada corta o corpo e o eco da alma."),
                ("Mestre do Fio", "Um corte tão rápido que o Véu demora a fechar."),
            }, Scale(new ProfessionBonus { DamagePercent = 6, AttackSpeed = 3, CritPercent = 1 }));
            Add(CharacterClass.Bladeweaver, 2, "Híbrido mágico", new[]
            {
                ("Feiticeiro de Aço", "Solta ondas arcanas pela espada, de média distância."),
                ("Runa Viva", "As runas da lâmina ganham vontade própria."),
                ("Tempestade de Aço", "Aço e magia em redemoinho ao redor do herói."),
            }, Scale(new ProfessionBonus { MagicPercent = 5, DamagePercent = 4, MpPercent = 3 }));
            // ---- Comandante do Estandarte
            Add(CharacterClass.Commander, 1, "Suporte de grupo", new[]
            {
                ("Arauto de Guerra", "Gritos de guerra e estandartes que fortalecem o grupo."),
                ("Marechal", "Coordena o grupo: as auras ficam maiores e mais fortes."),
                ("Voz do Estandarte", "Onde o estandarte tremula, ninguém recua."),
            }, Scale(new ProfessionBonus { HpPercent = 4, DefensePercent = 4, HealPercent = 5, MpPercent = 3 }));
            Add(CharacterClass.Commander, 2, "Lanceiro", new[]
            {
                ("Lanceiro de Ferro", "Lança longa contra a linha inimiga."),
                ("Rompe-Linhas", "Investidas que abrem caminho no meio da batalha."),
                ("Senhor da Lança", "A lança chega antes de qualquer espada."),
            }, Scale(new ProfessionBonus { DamagePercent = 6, DefensePercent = 3 }));
            // ---- Invocadora de Ecos
            Add(CharacterClass.Invoker, 1, "Cura e proteção", new[]
            {
                ("Sineira da Aurora", "O sino que acorda os ecos também fecha feridas."),
                ("Oráculo do Sino", "Badaladas que curam o grupo inteiro de uma vez."),
                ("Santa do Último Badalo", "Seu sino traz de volta quem já caía."),
            }, Scale(new ProfessionBonus { HealPercent = 12, MpPercent = 6, HpPercent = 2 }));
            Add(CharacterClass.Invoker, 2, "Maldições e invocações", new[]
            {
                ("Pastora de Ecos", "Guia espíritos que lutam ao seu lado."),
                ("Coro dos Mortos", "Muitas vozes, muitos espíritos, uma maldição só."),
                ("Tecelã da Agonia", "Maldições que pesam e corroem até o último fôlego."),
            }, Scale(new ProfessionBonus { MagicPercent = 7, CritPercent = 1, MpPercent = 2 }));
            // ---- Punho de Brasa
            Add(CharacterClass.EmberFist, 1, "Monge resistente", new[]
            {
                ("Monge da Fornalha", "Treina o corpo no calor até não sentir dor."),
                ("Punho de Magma", "Cada soco deixa a pele do inimigo em brasa."),
                ("Coração Vulcânico", "Uma fornalha viva que não cai."),
            }, Scale(new ProfessionBonus { HpPercent = 6, ReductionPercent = 2, DamagePercent = 3 }));
            Add(CharacterClass.EmberFist, 2, "Velocidade e combos", new[]
            {
                ("Rasga-Ventos", "Socos tão rápidos que levantam poeira."),
                ("Tufão de Cinzas", "Combos em redemoinho que não deixam o inimigo respirar."),
                ("Furacão Rubro", "Uma tempestade de punhos em brasa."),
            }, Scale(new ProfessionBonus { AttackSpeed = 4, DamagePercent = 4, CritPercent = 1 }));
        }
    }
}
