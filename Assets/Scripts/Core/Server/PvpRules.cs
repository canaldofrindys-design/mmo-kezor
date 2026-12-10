#nullable enable
using System;
using Kezor.Core.Characters;
using Kezor.Core.World;

namespace Kezor.Core.Server
{
    /// <summary>
    /// O que as regras de PvP precisam saber do <see cref="GameServer"/> (ADR-0015 Decisão 2). O canal implementa; as regras só
    /// perguntam, nunca mudam o estado.
    /// </summary>
    public interface IPvpContext
    {
        MapDefinition MapOf(int mapId);
        bool SameParty(Character a, Character b);
        bool SameGuild(Character a, Character b);
        bool SameAlliance(Character a, Character b);
        /// <summary>As guildas dos dois estão em guerra (a cópia do canal).</summary>
        bool AtWar(Character a, Character b);
        /// <summary>A vítima bateu no assassino há pouco (legítima defesa do MU).</summary>
        bool SelfDefense(Character victim, Character killer);
        /// <summary>Vila onde se desperta (o Vale).</summary>
        MapDefinition Town { get; }
    }

    /// <summary>
    /// Regras de combate entre heróis, trocáveis por <c>World</c> (ADR-0015 Decisão 2): o combate pergunta aqui, nunca testa
    /// "estou no cerco". <see cref="DefaultPvpRules"/> são as de hoje; a batalha do cerco terá as dela (lados, área × 0,4, sem PK).
    /// </summary>
    /// <example><code>
    /// var why = rules.CanAttack(atacante, alvo);          // "" = pode
    /// float area = rules.AreaDamageScale(atacante, alvo); // 0 = a área não atinge este herói
    /// if (rules.CountsAsPk(assassino, vitima)) assassino.AddPlayerKill();
    /// </code></example>
    public interface IPvpRules
    {
        /// <summary>"" = pode atacar; senão, o motivo (sem "ERR").</summary>
        string CanAttack(Character attacker, Character target);
        /// <summary>Multiplicador do dano de área de <paramref name="attacker"/> em <paramref name="target"/>; 0 = não atinge.</summary>
        float AreaDamageScale(Character attacker, Character target);
        /// <summary>O abate dá karma ao assassino (a vítima era inocente).</summary>
        bool CountsAsPk(Character killer, Character victim);
        /// <summary>Bater em <paramref name="target"/> levanta a bandeira de combate do atacante (pvp-e-karma.md §3.2).</summary>
        bool FlagsAttacker(Character attacker, Character target);
        /// <summary>Onde o herói caído desperta.</summary>
        (int MapId, float X, float Z) RespawnPoint(Character dead);
        /// <summary>"" = pode bater na estrutura do cerco; senão, o motivo (a batalha recusa o próprio lado defensor).</summary>
        string CanAttackStructure(Character attacker, SiegeStructureState structure);
        /// <summary>O herói é de lado atacante (trava a recuperação da estátua a 15 m; alvo das torres).</summary>
        bool IsSiegeAttacker(Character c);
        /// <summary>O abate conta ponto numa guerra por abates entre as guildas (a batalha do cerco não conta).</summary>
        bool CountsForWar(Character killer, Character victim);
        /// <summary>
        /// A morte pode fazer o PK perder item (party-and-pk.md §3.7). <paramref name="killer"/> é null quando foi um monstro.
        /// Não vale na guerra de guildas nem na batalha do cerco.
        /// </summary>
        bool CanLoseItem(Character dead, Character? killer);
    }

    /// <summary>
    /// PvP de hoje (party-and-pk.md §3.4–3.5, guilds-and-war.md §3.6): sem PvP na vila; grupo, guilda e aliada não se atacam; abaixo
    /// do nível 6 é protegido; a área não atinge heróis; guerra, assassino e legítima defesa não dão PK; desperta na vila do Vale.
    /// </summary>
    public sealed class DefaultPvpRules : IPvpRules
    {
        /// <summary>Herói abaixo deste nível não pode ser atacado.</summary>
        public const int ProtectedBelowLevel = 6;

        private readonly IPvpContext _ctx;

        public DefaultPvpRules(IPvpContext ctx) { _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx)); }

        public string CanAttack(Character a, Character b)
        {
            if (a == b) return "não pode atacar a si mesmo";
            if (a.MapId != b.MapId) return "alvo em outro mapa";
            var map = _ctx.MapOf(a.MapId);
            if (map.InSafeZone(a.X, a.Z) || map.InSafeZone(b.X, b.Z)) return "PvP proibido na vila";
            if (_ctx.SameParty(a, b)) return "não pode atacar o seu grupo";
            if (_ctx.SameGuild(a, b)) return "não pode atacar a sua guilda";   // sem fogo amigo na guilda (decidido por Alex Lima em 2026-11-29)
            if (_ctx.SameAlliance(a, b)) return "não pode atacar uma guilda aliada";   // nem entre aliadas (GDD guilds-and-war §3.6)
            if (b.Level < ProtectedBelowLevel) return "jogadores abaixo do nível 6 são protegidos";
            return "";
        }

        public float AreaDamageScale(Character attacker, Character target) => 0f;

        /// <summary>Fora da batalha não há lados: qualquer herói bate (as estruturas só existem no mapa 105).</summary>
        public string CanAttackStructure(Character attacker, SiegeStructureState structure) => "";

        public bool IsSiegeAttacker(Character c) => false;

        public bool CountsForWar(Character killer, Character victim) => true;

        /// <summary>Karma só por inocente (sem karma e sem bandeira), fora de guerra e sem legítima defesa.</summary>
        public bool CountsAsPk(Character killer, Character victim) =>
            !_ctx.AtWar(killer, victim) && victim.IsInnocent && !_ctx.SelfDefense(victim, killer);

        /// <summary>Bater em quem não é caótico levanta a bandeira (guerra e Arena não contam).</summary>
        public bool FlagsAttacker(Character attacker, Character target) =>
            !target.IsChaotic && !_ctx.AtWar(attacker, target) && attacker.MapId != MapDefinition.ArenaId;

        /// <summary>Qualquer morte do PK (monstro ou herói), menos por guerra de guildas.</summary>
        public bool CanLoseItem(Character dead, Character? killer) => killer == null || !_ctx.AtWar(killer, dead);

        public (int MapId, float X, float Z) RespawnPoint(Character dead)
        {
            var town = _ctx.Town;
            return (town.Id, town.RespawnX, town.RespawnZ);
        }
    }

    /// <summary>
    /// Como montar um <c>World</c> (ADR-0015 Decisão 1). O padrão (tudo null/true) é o canal de hoje: todos os mapas, eventos da
    /// agenda, ranking e guildas locais e <see cref="DefaultPvpRules"/>. A batalha do cerco (<c>World</c> 0) monta só o mapa dela.
    /// </summary>
    /// <example><code>
    /// var opt = new ServerOptions { World = new WorldOptions { MapIds = new[] { 105 }, Events = false, Rules = ctx => new SiegeBattle(ctx) } };
    /// </code></example>
    public sealed class WorldOptions
    {
        /// <summary>Mapas deste World; null = todos. O Vale entra sempre (é onde se desperta e onde fica a vila).</summary>
        public int[]? MapIds;
        /// <summary>Invasão e Fenda da agenda (e o anúncio local do cerco).</summary>
        public bool Events = true;
        /// <summary>Ranking e guildas do próprio canal quando não há Realm (ADR-0016 passo 4).</summary>
        public bool LocalRankingAndGuilds = true;
        /// <summary>Regras de PvP; null = <see cref="DefaultPvpRules"/>.</summary>
        public Func<IPvpContext, IPvpRules>? Rules;
    }
}
