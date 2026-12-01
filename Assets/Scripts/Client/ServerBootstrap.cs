using UnityEngine;
using Kezor.Core.Server;

namespace Kezor.Client
{
    /// <summary>
    /// Servidor dedicado dentro do Unity (build "Dedicated Server" ou batchmode). Coloque numa cena vazia.
    /// Alternativa sem Unity: Build/Headless (dotnet run). As threads de rede só enfileiram; Pump() roda aqui.
    /// </summary>
    public sealed class ServerBootstrap : MonoBehaviour
    {
        [SerializeField] private int port = Protocol.DefaultPort;
        [SerializeField] private int tickRate = 30;
        [Tooltip("GM para todas as contas (só para teste)")]
        [SerializeField] private bool allowGm;
        [Tooltip("Contas com comandos GM")]
        [SerializeField] private string[] gmAccounts = new string[0];
        [Tooltip("Nome e canal mostrados na lista de servidores do login (comando STATUS)")]
        [SerializeField] private string serverName = "Kezor";
        [SerializeField] private int channel = 1;
        [SerializeField] private int maxPlayers = 500;
        [Tooltip("Taxa de experiência (MU oficial = 1x)")]
        [SerializeField] private float experienceRate = 1f;
        [Tooltip("VERTICAL SLICE - NOT FOR PRODUCTION: runa x5 e herói novo nível 15 com arma +6")]
        [SerializeField] private bool sliceMode;
        [Tooltip("Pasta dos saves JSON; vazio = Application.persistentDataPath/kezor-data")]
        [SerializeField] private string dataFolder = "";

        private GameServer? _game;
        private TcpServerHost? _host;

        private void Awake()
        {
            Application.targetFrameRate = tickRate;
            Application.runInBackground = true;
            var folder = string.IsNullOrEmpty(dataFolder) ? System.IO.Path.Combine(Application.persistentDataPath, "kezor-data") : dataFolder;
            var options = new ServerOptions { AllowGm = allowGm, RequireAccounts = true, ServerName = serverName, Channel = channel, MaxPlayers = maxPlayers, ExperienceRate = experienceRate > 0 ? experienceRate : 1f,
                RuneDropRate = sliceMode ? ServerOptions.SliceRuneDropRate : 1, SliceStart = sliceMode };
            foreach (var a in gmAccounts) if (!string.IsNullOrWhiteSpace(a)) options.GmAccounts.Add(a.Trim());
            _game = new GameServer(repo: new JsonFileRepository(folder), options: options);
            // ADR-0012: o servidor do Unity fala texto puro, então escuta só neste PC (127.0.0.1). Servidor público = Build/Headless com TLS.
            _host = new TcpServerHost(_game, port, bind: System.Net.IPAddress.Loopback);
            _host.Start();
            Debug.Log($"[Kezor] servidor \"{serverName}\" canal {channel} ouvindo em 127.0.0.1:{port} (só este PC; servidor público é o Kezor.Server com TLS)");
        }

        /// <summary>30 ticks/s por consulta, no máximo 1 por frame, com o dt do TickLoop (ADR-0014).</summary>
        private TickLoop? _loop;

        private void Update()
        {
            _loop ??= new TickLoop(System.Diagnostics.Stopwatch.GetTimestamp, System.Diagnostics.Stopwatch.Frequency);
            if (_loop.NextDelayMs() > 4) return;   // até 4 ms antes vale: com targetFrameRate = tickRate o frame chega no limite
            _game!.Tick(_loop.BeginTick());
            _host!.Pump();
        }

        private void OnApplicationQuit() => _game?.SaveAll();

        private void OnDestroy() { _game?.SaveAll(); _host?.Dispose(); }
    }
}
