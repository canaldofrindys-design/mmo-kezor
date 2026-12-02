#nullable enable
using Kezor.Core.Characters;
using Kezor.Core.Server.Realm;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Ranking do lado do canal (ADR-0016, Decisão 14). Sem Realm, o canal é o dono do <see cref="Ranking"/> e grava; com Realm, o
    /// canal só manda a linha do herói quando ela muda (<see cref="RankingSubmit"/>) e pergunta com <see cref="RankingQuery"/>: o
    /// ranking soma os heróis de todos os canais. O <see cref="Ranking"/> local fica como cópia do que este canal viu.
    /// Story: production/epics/guildas-compartilhadas/story-002-ranking-no-realm.md
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Atualiza a linha do herói; com Realm, manda a linha se mudou (<paramref name="always"/>: manda mesmo igual, ao entrar).</summary>
        private void RankUpdate(Character c, bool always = false)
        {
            bool changed = _ranking.Update(c);
            if (_realm != null && (changed || always)) _realm.Post(new RankingSubmit(WorldId, RankingRow.Of(c)));
        }

        /// <summary>Herói apagado sai do ranking (do Realm, com ele ligado).</summary>
        private void RankRemove(string name)
        {
            _ranking.Remove(name);
            _realm?.Post(new RankingRemove(WorldId, name));
        }

        /// <summary>RANKING [GERAL|GUILDAS|ARENA|GUA|ARC|PAT|LAM|COM|INV|PUN]: manda @RANK tipo|pos;nome;classe;nível;renasc;guilda|... (top 10) e responde a sua posição.</summary>
        private string RankingCmd(Session s, Character c, string[] p)
        {
            foreach (var o in Online) RankUpdate(o.Character!);   // quem está online entra atualizado (com Realm, vai antes da pergunta, na mesma fila)
            var kind = p.Length > 1 ? p[1].ToUpperInvariant() : "GERAL";
            if (_realm != null)
            {
                if (!Ranking.ValidKind(kind)) return "ERR use RANKING GERAL|GUILDAS|ARENA|GUA|ARC|PAT|LAM|COM|INV|PUN";
                return BeginGuild(s, new RankingQuery(WorldId, s.Id, c.Name, (int)c.Class, kind, ArenaWeekNow));
            }
            var text = _ranking.Answer(kind, c.Name, c.Class, h => GuildOf(h)?.Name, _ranking.Guilds(_guildDir.All.Values), out var line, ArenaWeekNow);
            if (line != null) Push(s, line);
            return text;
        }
    }
}
