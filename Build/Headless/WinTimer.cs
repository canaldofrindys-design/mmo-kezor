#nullable enable
using System;
using System.Runtime.InteropServices;

namespace Kezor.Server
{
    /// <summary>
    /// Windows: <c>timeBeginPeriod(1)</c> para o <c>Thread.Sleep</c> do laço acordar perto do prazo (sem isso, 15,6 ms de
    /// granularidade). Só no servidor dedicado, nunca no Core (ADR-0014 Decisão 1). No Linux não faz nada.
    /// </summary>
    public sealed class WinTimer : IDisposable
    {
        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint ms);

        public bool Active { get; private set; }

        public WinTimer()
        {
            if (!OperatingSystem.IsWindows()) return;
            try { Active = timeBeginPeriod(1) == 0; } catch { Active = false; }
        }

        public void Dispose()
        {
            if (!Active) return;
            Active = false;
            try { timeEndPeriod(1); } catch { }
        }
    }
}
