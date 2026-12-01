#nullable enable
using System.Collections.Generic;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// Monta o Realm e liga os Worlds (ADR-0010). Cada <see cref="Build"/> devolve um Realm novo, sem nada herdado de
    /// outro: o Realm não guarda estado <c>static</c>. (O único estado <c>static</c> mutável do Core hoje é o contador de
    /// UID dos itens e o cache dos mapas; nenhum dos dois guarda sessão, e zerar o de UID poderia repetir IDs de itens
    /// carregados, por isso fica como está.)
    /// </summary>
    public sealed class RealmBuilder
    {
        private readonly List<IWorld> _worlds = new List<IWorld>();

        public RealmBuilder AddWorld(IWorld world) { _worlds.Add(world); return this; }

        public Realm Build()
        {
            var realm = new Realm();
            foreach (var w in _worlds) realm.AddWorld(w);
            return realm;
        }
    }
}
