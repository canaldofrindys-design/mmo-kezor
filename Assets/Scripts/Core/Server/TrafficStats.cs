#nullable enable
namespace Kezor.Core.Server
{
    /// <summary>Tráfego de saída de um host numa janela (soak, ADR-0014): bytes/s e linhas/s.</summary>
    public sealed class TrafficStats
    {
        public readonly double Seconds, BytesPerSecond, ClientAvgBytesPerSecond, ClientP99BytesPerSecond;
        public readonly int Clients, DroppedSlow;
        public readonly double SnapshotLinesPerSecond, EventLinesPerSecond, OtherLinesPerSecond;

        public TrafficStats(double seconds, double bytesPerSecond, double clientAvg, double clientP99, int clients,
                            double snapshotLines, double eventLines, double otherLines, int droppedSlow)
        {
            Seconds = seconds; BytesPerSecond = bytesPerSecond; ClientAvgBytesPerSecond = clientAvg; ClientP99BytesPerSecond = clientP99;
            Clients = clients; SnapshotLinesPerSecond = snapshotLines; EventLinesPerSecond = eventLines; OtherLinesPerSecond = otherLines;
            DroppedSlow = droppedSlow;
        }

        public string Describe() =>
            $"saída {BytesPerSecond / 1024:0.0} KB/s ({BytesPerSecond * 8 / 1_000_000:0.00} Mbit/s), por cliente média {ClientAvgBytesPerSecond / 1024:0.0} KB/s e p99 " +
            $"{ClientP99BytesPerSecond / 1024:0.0} KB/s ({Clients} conexões) · linhas/s: @S {SnapshotLinesPerSecond:0}, @EV {EventLinesPerSecond:0}, outras {OtherLinesPerSecond:0}" +
            (DroppedSlow > 0 ? $" · {DroppedSlow} derrubada(s) por fila" : "");
    }
}
