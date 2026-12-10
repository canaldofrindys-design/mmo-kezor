#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kezor.Core.Characters;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// O Realm como dono do ranking (ADR-0016, Decisão 14): um <see cref="Ranking"/> só para todos os canais. Os canais mandam a
    /// linha do herói quando ela muda (<see cref="RankingSubmit"/>) e perguntam com <see cref="RankingQuery"/>. O Realm grava no
    /// repositório do primeiro canal quando o ranking muda, no máximo a cada <see cref="RankingSaveSeconds"/>, e no desligamento.
    /// Story: production/epics/guildas-compartilhadas/story-002-ranking-no-realm.md
    /// </summary>
    public sealed partial class Realm
    {
        /// <summary>Intervalo mínimo entre gravações do ranking (s).</summary>
        public const double RankingSaveSeconds = 60;

        private readonly Ranking _ranking = new Ranking();
        private IRankingRepository? _rankRepo;
        private bool _rankingLoaded;
        private double _rankingSaveIn = RankingSaveSeconds;

        /// <summary>O ranking de todos os canais (testes e status).</summary>
        public Ranking Ranking => _ranking;

        /// <summary>Carrega o ranking do primeiro World que ligou (o mesmo banco dos heróis).</summary>
        private void AttachRanking(IRankingRepository? repo)
        {
            if (_rankingLoaded) return;
            _rankingLoaded = true;
            _rankRepo = repo;
            if (repo == null) return;
            try { _ranking.Load(repo.LoadRanking()); }
            catch (Exception e) { Console.Error.WriteLine("[Kezor] ranking: " + e.Message); }
        }

        /// <summary>Conta o tempo até a próxima gravação; grava só se mudou.</summary>
        private void AdvanceRankingTime(double dt)
        {
            CheckArenaChampion(dt);
            _rankingSaveIn -= dt;
            if (_rankingSaveIn > 0) return;
            _rankingSaveIn = RankingSaveSeconds;
            SaveRanking();
        }

        private string? _championSent;
        private double _championCheckIn;

        /// <summary>Uma vez por segundo: o campeão da semana mudou (virada de segunda 00:00 ou ranking novo)? Avisa todos os canais.</summary>
        private void CheckArenaChampion(double dt)
        {
            _championCheckIn -= dt;
            if (_championCheckIn > 0) return;
            _championCheckIn = 1;
            int week = Ranking.ArenaWeekOf(Kezor.Core.Time.ServerZone.ToLocal(Kezor.Core.Time.ServerZone.Resolve(), _clock.UtcNow));
            var champ = _ranking.ArenaChampion(week) ?? "";
            if (champ == _championSent) return;
            _championSent = champ;
            var msg = new ArenaChampionNotice(champ);
            foreach (var w in _worlds.Values) w.Deliver(msg);
        }

        /// <summary>Campeão da Arena desta semana ("" = nenhum; testes).</summary>
        public string ArenaChampionNow => _championSent ?? "";

        /// <summary>Grava o ranking se mudou (o <see cref="RealmHost"/> chama no desligamento, depois da última passada da caixa).</summary>
        public void SaveRanking()
        {
            if (_rankRepo == null || !_ranking.Dirty) return;
            try { _rankRepo.SaveRanking(_ranking.Entries.ToList()); _ranking.MarkSaved(); }
            catch (Exception e) { Console.Error.WriteLine("[Kezor] ranking: " + e.Message); }
        }

        private bool HandleRanking(RealmRequest r)
        {
            switch (r)
            {
                case RankingSubmit sub:
                    var row = sub.Row;
                    _ranking.Update(row.Name, ClassDefinition.FromSaved((int)row.Class), row.Level, row.Rebirths, row.Experience, row.Command, row.Ascension);
                    return true;
                case ArenaPointsSubmit ap:
                    _ranking.AddArena(ap.Hero, ClassDefinition.FromSaved((int)ap.Class), ap.Week, ap.Points);
                    return true;
                case RankingRemove rm:
                    _ranking.Remove(rm.Hero);
                    return true;
                case RankingQuery q:
                {
                    IEnumerable<GuildRankingEntry> guilds = _guildSvc == null ? Array.Empty<GuildRankingEntry>() : _ranking.Guilds(_guildSvc.Guilds.Values);
                    var text = _ranking.Answer(q.Kind, q.Hero, ClassDefinition.FromSaved((int)q.HeroClass), h => _guildSvc?.GuildOf(h)?.Name, guilds, out var line, q.ArenaWeek);
                    if (line != null) Reply(new SessionLines(q.WorldId, q.SessionId, new[] { line }));
                    Reply(new GuildReply(q.WorldId, q.SessionId, text));
                    return true;
                }
            }
            return false;
        }
    }
}
