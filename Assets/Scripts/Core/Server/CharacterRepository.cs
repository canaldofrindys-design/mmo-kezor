using System;
using System.Collections.Generic;
using Kezor.Core.Characters;

namespace Kezor.Core.Server
{
    /// <summary>Porta de persistência. Implementar com SQLite/PostgreSQL em produção.</summary>
    public interface ICharacterRepository
    {
        Character? Load(string name);
        void Save(Character c);
        /// <summary>Apaga o personagem salvo (usado pelo DELCHAR da tela de seleção).</summary>
        void Delete(string name) { }
    }

    /// <summary>
    /// Banco que grava heróis e contas juntos numa transação (Persistência 009, AC-1 sem o gravador): o baú passa ouro e itens
    /// entre a conta e o herói, a troca entre dois heróis; gravando tudo junto, uma queda no meio não desfaz um lado só.
    /// O SQLite/MySQL do servidor dedicado implementa; quem não implementa grava um por um, como antes.
    /// </summary>
    public interface IAtomicSaver
    {
        /// <summary>Grava tudo numa transação: ou tudo entra, ou nada. Pode lançar exceção (o chamador registra).</summary>
        void SaveTogether(IReadOnlyList<Character> characters, IReadOnlyList<Account> accounts);
    }

    public sealed class InMemoryCharacterRepository : ICharacterRepository
    {
        private readonly Dictionary<string, Character> _db = new Dictionary<string, Character>(StringComparer.OrdinalIgnoreCase);
        public Character? Load(string name) => _db.TryGetValue(name, out var c) ? c : null;
        public void Save(Character c) => _db[c.Name] = c;
        public void Delete(string name) => _db.Remove(name);
    }
}
