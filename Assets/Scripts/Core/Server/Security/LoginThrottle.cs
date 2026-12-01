#nullable enable
using System;
using System.Collections.Generic;

namespace Kezor.Core.Server.Security
{
    /// <summary>
    /// Bloqueio por tentativas erradas (ADR-0012 Decisão 7). Só a thread do Realm usa: sem locks.
    /// Por IP: 5 erros em 60 s → 30 s de espera. Por conta (exista ou não, sem distinguir maiúsculas):
    /// 5 erros em 15 min → 60 s. Nunca bloqueia uma conta de vez. Cadastro: no máximo 3 contas novas por IP por hora.
    /// </summary>
    public sealed class LoginThrottle
    {
        public int MaxFailures = 5;
        public double IpWindow = 60, IpLock = 30;
        public double AccountWindow = 15 * 60, AccountLock = 60;
        public int MaxRegistersPerHour = 3;
        public double RegisterWindow = 3600;
        /// <summary>De quanto em quanto tempo as entradas velhas são apagadas (a memória não cresce sem limite).</summary>
        public double SweepEvery = 60;

        private readonly Dictionary<string, List<double>> _ip = new Dictionary<string, List<double>>();
        private readonly Dictionary<string, List<double>> _account = new Dictionary<string, List<double>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<double>> _register = new Dictionary<string, List<double>>();
        private double _lastSweep = double.NegativeInfinity;

        /// <summary>Quantas chaves estão guardadas (IP, conta e cadastro somados). Para teste e diagnóstico.</summary>
        public int TrackedKeys => _ip.Count + _account.Count + _register.Count;

        /// <summary>A mensagem de espera, ou null se pode tentar. Conferir antes de qualquer hash.</summary>
        public string? Blocked(string address, string account, double now)
        {
            double left = Math.Max(Left(_ip, address, now, IpWindow, IpLock), Left(_account, Norm(account), now, AccountWindow, AccountLock));
            return left > 0 ? $"ERR muitas tentativas erradas, espere {Math.Ceiling(left)} s" : null;
        }

        /// <summary>Conta uma senha errada (ou conta inexistente) para o IP e para o nome.</summary>
        public void Failed(string address, string account, double now)
        {
            Sweep(now);
            Add(_ip, address, now, IpWindow);
            Add(_account, Norm(account), now, AccountWindow);
        }

        /// <summary>Pode criar mais uma conta deste IP? Se sim, já conta o cadastro.</summary>
        public bool CanRegister(string address, double now)
        {
            Sweep(now);
            if (!_register.TryGetValue(address, out var list)) _register[address] = list = new List<double>();
            list.RemoveAll(t => now - t >= RegisterWindow);
            if (list.Count >= MaxRegistersPerHour) return false;
            list.Add(now);
            return true;
        }

        private static string Norm(string account) => (account ?? "").Trim();

        private double Left(Dictionary<string, List<double>> map, string key, double now, double window, double lockSeconds)
        {
            if (key == "" || !map.TryGetValue(key, out var list)) return 0;
            list.RemoveAll(t => now - t > window);
            if (list.Count < MaxFailures) return 0;
            double left = list[list.Count - 1] + lockSeconds - now;
            if (left <= 0) { list.Clear(); return 0; }
            return left;
        }

        private static void Add(Dictionary<string, List<double>> map, string key, double now, double window)
        {
            if (key == "") return;
            if (!map.TryGetValue(key, out var list)) map[key] = list = new List<double>();
            list.RemoveAll(t => now - t > window);
            list.Add(now);
        }

        private void Sweep(double now)
        {
            if (now - _lastSweep < SweepEvery) return;
            _lastSweep = now;
            Prune(_ip, now, IpWindow + IpLock);
            Prune(_account, now, AccountWindow + AccountLock);
            Prune(_register, now, RegisterWindow);
        }

        private static void Prune(Dictionary<string, List<double>> map, double now, double keep)
        {
            List<string>? dead = null;
            foreach (var kv in map)
                if (kv.Value.Count == 0 || now - kv.Value[kv.Value.Count - 1] > keep) (dead ??= new List<string>()).Add(kv.Key);
            if (dead != null) foreach (var k in dead) map.Remove(k);
        }
    }
}
