#nullable enable
using System.Collections.Concurrent;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Liga uma conexão que mora num canal ao <c>World</c> da batalha (ADR-0015 Decisão 5, <c>Route(session, 0)</c>). A rede continua
    /// no canal de origem; as linhas do jogador vão para a caixa do destino e as respostas do destino voltam pela caixa do canal.
    /// Cada <c>World</c> só lê a própria caixa no próprio tick, então nenhum estado de jogo é tocado por outra thread.
    /// Só filas concorrentes (fica fora do namespace do Realm: não é estado dele, ADR-0010). Seguro entre threads.
    /// A sessão do convidado no destino tem o id <see cref="GuestId"/> (canal × 1 000 000 + sessão), único entre canais.
    /// </summary>
    /// <example><code>
    /// router.SendIn(0, SessionRouter.GuestId(2, 17), "MOVE 10 20");   // canal 2 encaminha a linha da sessão 17
    /// while (router.TryTakeIn(0, out var m)) ...                        // a batalha trata no tick dela
    /// router.SendOut(2, 17, "@S ...");                                  // e devolve ao canal 2
    /// </code></example>
    public sealed class SessionRouter
    {
        public const string DisconnectLine = "\u0001DISCONNECT";
        private const int Span = 1_000_000;

        private readonly ConcurrentDictionary<int, ConcurrentQueue<(int Session, string Line)>> _in = new ConcurrentDictionary<int, ConcurrentQueue<(int, string)>>();
        private readonly ConcurrentDictionary<int, ConcurrentQueue<(int Session, string Line)>> _out = new ConcurrentDictionary<int, ConcurrentQueue<(int, string)>>();
        /// <summary>Conexões que caíram no meio do trânsito (antes do <c>Admit</c>): o destino trata como queda.</summary>
        private readonly ConcurrentDictionary<long, byte> _closed = new ConcurrentDictionary<long, byte>();

        public static int GuestId(int originWorld, int originSession) => originWorld * Span + originSession;
        public static (int World, int Session) OriginOf(int guestId) => (guestId / Span, guestId % Span);

        private ConcurrentQueue<(int, string)> In(int world) => _in.GetOrAdd(world, _ => new ConcurrentQueue<(int, string)>());
        private ConcurrentQueue<(int, string)> Out(int world) => _out.GetOrAdd(world, _ => new ConcurrentQueue<(int, string)>());

        /// <summary>Linha (ou <see cref="DisconnectLine"/>) da conexão para a sessão convidada no World <paramref name="target"/>.</summary>
        public void SendIn(int target, int guestSession, string line) => In(target).Enqueue((guestSession, line));
        public bool TryTakeIn(int world, out (int Session, string Line) item) => In(world).TryDequeue(out item);

        /// <summary>Saída do World convidado de volta à conexão, no canal <paramref name="originWorld"/>.</summary>
        public void SendOut(int originWorld, int originSession, string line) => Out(originWorld).Enqueue((originSession, line));
        public bool TryTakeOut(int world, out (int Session, string Line) item) => Out(world).TryDequeue(out item);

        private static long Key(int world, int session) => ((long)world << 32) | (uint)session;
        public void MarkClosed(int originWorld, int originSession) => _closed[Key(originWorld, originSession)] = 0;
        /// <summary>Lê e limpa a marca de conexão caída.</summary>
        public bool TakeClosed(int originWorld, int originSession) => _closed.TryRemove(Key(originWorld, originSession), out _);
    }
}
