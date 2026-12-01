#nullable enable
using System.Collections.Generic;
using Kezor.Core.Server.Security;
using Kezor.Core.Time;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// Monta o Realm e liga os Worlds (ADR-0010). Cada <see cref="Build"/> devolve um Realm novo, sem nada herdado de
    /// outro: o Realm não guarda estado <c>static</c>. (O único estado <c>static</c> mutável do Core hoje é o contador de
    /// UID dos itens e o cache dos mapas; nenhum dos dois guarda sessão, e zerar o de UID poderia repetir IDs de itens
    /// carregados, por isso fica como está.)
    /// <code>
    /// var realm = new RealmBuilder().AddWorld(canal1).AddWorld(canal2).WithPasswords(worker).Build();
    /// </code>
    /// </summary>
    public sealed class RealmBuilder
    {
        private readonly List<IWorld> _worlds = new List<IWorld>();
        private IPasswordWorker? _passwords;
        private IClock? _clock;
        private IEnumerable<string>? _gm;
        private bool _allowAllGm;

        /// <summary>Contas com comandos GM (o Realm confere quem pede moderação). <paramref name="allowAll"/>: todo mundo é GM (só teste).</summary>
        public RealmBuilder WithGm(IEnumerable<string>? accounts, bool allowAll = false) { _gm = accounts; _allowAllGm = allowAll; return this; }

        public RealmBuilder AddWorld(IWorld world) { _worlds.Add(world); return this; }

        /// <summary>Hash de senha fora das threads do jogo (ADR-0012). O dono do worker (o host) faz o <c>Dispose</c>.</summary>
        public RealmBuilder WithPasswords(IPasswordWorker? passwords) { _passwords = passwords; return this; }

        /// <summary>Relógio do prazo do código de volta (testes passam um <see cref="FakeClock"/>).</summary>
        public RealmBuilder WithClock(IClock? clock) { _clock = clock; return this; }

        public Realm Build()
        {
            var realm = new Realm(_passwords, _clock, _gm, _allowAllGm);
            foreach (var w in _worlds) realm.AddWorld(w);
            return realm;
        }
    }
}
