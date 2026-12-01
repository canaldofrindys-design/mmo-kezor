#nullable enable
using System;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Ids de entidade de um World (ADR-0014 Decisão 3): um só contador para heróis, monstros, drops, estandartes e pets, que
    /// só sobe e nunca reusa. Antes heróis começavam em 1 e o resto em 10 000, e depois de ~10 000 entradas um herói podia ganhar
    /// o id de um monstro. Só a thread do World usa. Com 1 000 ids por segundo, o <c>int</c> dura 24 dias sem reiniciar o
    /// servidor; passou do limite, lança em vez de repetir.
    /// </summary>
    public sealed class EntityIds
    {
        private int _last;

        public EntityIds(int first = 1) { _last = first - 1; }

        /// <summary>O último id dado (0 se nenhum).</summary>
        public int Last => _last;

        public int Next()
        {
            if (_last == int.MaxValue) throw new InvalidOperationException("ids de entidade esgotados neste World: reinicie o servidor");
            return ++_last;
        }
    }
}
