#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Kezor.Core.Server.Realm
{
    /// <summary>
    /// O que é do servidor inteiro (ADR-0010). Nesta etapa (story realm-e-canais 001) só contas online e a sessão dona de
    /// cada conta: a mesma conta não entra em dois canais. Roda como ator: os pedidos chegam por fila e são tratados em
    /// <see cref="Pump"/>, sempre na mesma thread (a do <c>RealmHost</c>, ou a do teste).
    /// </summary>
    public sealed class Realm : IRealm
    {
        public const string AlreadyConnected = "esta conta já está conectada";

        /// <summary>Quem é dono de uma conta online.</summary>
        public readonly struct Owner
        {
            public readonly int WorldId, SessionId;
            public Owner(int worldId, int sessionId) { WorldId = worldId; SessionId = sessionId; }
        }

        private readonly ConcurrentQueue<RealmRequest> _inbox = new ConcurrentQueue<RealmRequest>();
        private readonly Dictionary<int, IWorld> _worlds = new Dictionary<int, IWorld>();
        private readonly Dictionary<string, Owner> _online = new Dictionary<string, Owner>(StringComparer.OrdinalIgnoreCase);

        internal Realm() { }

        /// <summary>Liga um World ao Realm. Feito na montagem (<see cref="RealmBuilder"/>), antes das threads subirem.</summary>
        public void AddWorld(IWorld world)
        {
            if (_worlds.ContainsKey(world.WorldId)) throw new ArgumentException($"World {world.WorldId} repetido");
            _worlds[world.WorldId] = world;
        }

        public void Post(RealmRequest request) => _inbox.Enqueue(request);

        /// <summary>Contas online agora (só para leitura na thread do Realm e nos testes).</summary>
        public int OnlineCount => _online.Count;

        /// <summary>Dono da conta, se ela estiver online.</summary>
        public bool TryGetOwner(string account, out Owner owner) => _online.TryGetValue(account, out owner);

        /// <summary>Trata tudo o que está na caixa. Devolve quantos pedidos tratou.</summary>
        public int Pump()
        {
            int n = 0;
            while (_inbox.TryDequeue(out var r))
            {
                n++;
                switch (r)
                {
                    case LoginRequest l: Login(l); break;
                    case LogoutNotice o: Logout(o); break;
                }
            }
            return n;
        }

        private void Login(LoginRequest l)
        {
            var name = (l.Account ?? "").Trim();
            if (name.Length == 0) { Reply(new LoginReply(l.WorldId, l.SessionId, name, false, "conta vazia")); return; }
            if (_online.ContainsKey(name)) { Reply(new LoginReply(l.WorldId, l.SessionId, name, false, AlreadyConnected)); return; }
            _online[name] = new Owner(l.WorldId, l.SessionId);
            Reply(new LoginReply(l.WorldId, l.SessionId, name, true, ""));
        }

        private void Logout(LogoutNotice o)
        {
            var name = (o.Account ?? "").Trim();
            if (_online.TryGetValue(name, out var owner) && owner.WorldId == o.WorldId && owner.SessionId == o.SessionId)
                _online.Remove(name);
        }

        private void Reply(RealmReply reply)
        {
            if (_worlds.TryGetValue(reply.WorldId, out var w)) w.Deliver(reply);
        }
    }
}
