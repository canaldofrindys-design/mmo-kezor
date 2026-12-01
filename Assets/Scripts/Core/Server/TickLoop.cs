#nullable enable
using System;

namespace Kezor.Core.Server
{
    /// <summary>Partes medidas de um tick (ADR-0014 Decisão 2).</summary>
    public enum TickPart { Game, Snapshot, Pump, Total }

    /// <summary>p50, p99 e máximo (ms) por <see cref="TickPart"/> na janela, quantos ticks e quantos começaram atrasados.</summary>
    public sealed class TickStats
    {
        public readonly double[] P50Ms, P99Ms, MaxMs;
        public readonly int Ticks, Late;
        public TickStats(double[] p50, double[] p99, double[] max, int ticks, int late) { P50Ms = p50; P99Ms = p99; MaxMs = max; Ticks = ticks; Late = late; }
        public string Describe() =>
            $"tick p50 {P50Ms[(int)TickPart.Total]:0.0} ms, p99 {P99Ms[(int)TickPart.Total]:0.0} ms, máx {MaxMs[(int)TickPart.Total]:0.0} ms " +
            $"(jogo {P99Ms[(int)TickPart.Game]:0.0}{(MaxMs[(int)TickPart.Snapshot] > 0 ? $", snapshot {P99Ms[(int)TickPart.Snapshot]:0.0}" : "")}, comandos {P99Ms[(int)TickPart.Pump]:0.0} no p99) · {Ticks} ticks, {Late} atrasados";
    }

    /// <summary>
    /// Laço de um World com prazo fixo (ADR-0014 Decisão 1): o próximo prazo é sempre o anterior + 1/hz, nunca "agora + 33 ms"
    /// depois do trabalho. Atrasou: o próximo tick começa na hora, sem ticks colados para compensar; atrasou mais de 100 ms: o
    /// prazo recomeça a partir de agora. <c>dt</c> = tempo real desde o tick anterior, com teto. Snapshot a cada 3º tick.
    /// Relógio injetável (ticks de <c>Stopwatch</c> em produção) para testar com relógio falso. Só a thread do World usa.
    /// Mede as partes do tick numa janela fixa (sem alocar por tick) para o log de status.
    /// </summary>
    public sealed class TickLoop
    {
        public const int SnapshotEvery = 3;
        public const double ResyncAfterMs = 100;

        private readonly Func<long> _now;
        private readonly double _ticksPerMs, _periodTicks, _maxDt;
        private double _deadline;                 // em ticks do relógio
        private long _lastTickStart = -1, _partStart;
        private long _tickCount = -1;
        private readonly double[][] _samples;     // [parte][janela]
        private readonly int[] _count;
        private readonly int _window;
        private int _ticksInWindow, _lateInWindow;
        private readonly bool[] _marked = new bool[4];

        /// <param name="nowTicks">Relógio monotônico (produção: <c>Stopwatch.GetTimestamp</c>).</param>
        /// <param name="ticksPerSecond">Resolução do relógio (produção: <c>Stopwatch.Frequency</c>).</param>
        public TickLoop(Func<long> nowTicks, long ticksPerSecond, double hz = 30.0, double maxDt = 0.1, int windowTicks = 1800)
        {
            _now = nowTicks;
            _ticksPerMs = ticksPerSecond / 1000.0;
            _periodTicks = ticksPerSecond / hz;
            _maxDt = maxDt;
            _window = Math.Max(1, windowTicks);
            _samples = new double[4][];
            for (int i = 0; i < 4; i++) _samples[i] = new double[_window];
            _count = new int[4];
            _deadline = _now();
        }

        public double PeriodMs => _periodTicks / _ticksPerMs;
        /// <summary>Quantos ticks já começaram.</summary>
        public long TickCount => _tickCount + 1;

        /// <summary>Quanto falta até o próximo prazo, em ms (0 = hora do tick).</summary>
        public double NextDelayMs() => Math.Max(0, (_deadline - _now()) / _ticksPerMs);

        /// <summary>O tick atual é de snapshot (1 de cada <see cref="SnapshotEvery"/>, a partir do primeiro).</summary>
        public bool IsSnapshotTick => _tickCount >= 0 && _tickCount % SnapshotEvery == 0;

        /// <summary>Começa um tick: devolve o <c>dt</c> real (com teto) e marca o próximo prazo.</summary>
        public float BeginTick()
        {
            long now = _now();
            bool late = now - _deadline > _ticksPerMs;   // começou mais de 1 ms depois do prazo
            if ((now - _deadline) / _ticksPerMs > ResyncAfterMs) _deadline = now;   // atraso grande: recomeça daqui
            _deadline += _periodTicks;
            if (_deadline < now) _deadline = now;                                       // nunca prazo no passado: nada de ticks colados
            double dt = _lastTickStart < 0 ? _periodTicks / _ticksPerMs / 1000.0 : (now - _lastTickStart) / _ticksPerMs / 1000.0;
            _lastTickStart = now;
            _partStart = now;
            _tickCount++;
            if (late && _tickCount > 0) _lateInWindow++;
            _ticksInWindow++;
            Array.Clear(_marked, 0, _marked.Length);
            return (float)Math.Min(_maxDt, Math.Max(0, dt));
        }

        /// <summary>Fecha uma parte (Game, Snapshot, Pump) medindo desde a parte anterior; Total mede desde o início do tick.</summary>
        public void Mark(TickPart part)
        {
            long now = _now();
            double ms = part == TickPart.Total ? (now - _lastTickStart) / _ticksPerMs : (now - _partStart) / _ticksPerMs;
            if (part != TickPart.Total) _partStart = now;
            int p = (int)part;
            if (_marked[p]) return;
            _marked[p] = true;
            if (_count[p] < _window) _samples[p][_count[p]++] = ms;
        }

        /// <summary>Estatística da janela desde a última chamada, e zera. Aloca (só para o log de status).</summary>
        public TickStats TakeStats()
        {
            var p50 = new double[4]; var p99 = new double[4]; var max = new double[4];
            for (int p = 0; p < 4; p++)
            {
                int n = _count[p];
                if (n == 0) continue;
                var copy = new double[n];
                Array.Copy(_samples[p], copy, n);
                Array.Sort(copy);
                p50[p] = copy[Percentile(n, 0.50)];
                p99[p] = copy[Percentile(n, 0.99)];
                max[p] = copy[n - 1];
                _count[p] = 0;
            }
            var st = new TickStats(p50, p99, max, _ticksInWindow, _lateInWindow);
            _ticksInWindow = 0; _lateInWindow = 0;
            return st;
        }

        private static int Percentile(int n, double q) => Math.Min(n - 1, Math.Max(0, (int)Math.Ceiling(q * n) - 1));
    }
}
