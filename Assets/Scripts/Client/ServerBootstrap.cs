using UnityEngine;
using Kezor.Core.Server;
using Kezor.Core.Server.Realm;

namespace Kezor.Client
{
    /// <summary>
    /// Servidor dedicado dentro do Unity (build "Dedicated Server" ou batchmode). Coloque numa cena vazia.
    /// Alternativa sem Unity: Build/Headless (dotnet run). O canal roda na thread do RealmHost (ADR-0010), igual ao dedicado.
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

        private RealmHost? _realmHost;

        /// <summary>
        /// Sobe o Realm com um canal (ADR-0010, story realm-e-canais 002): o World roda na thread dele, não no Update.
        /// Para em <c>OnDisable</c>, <c>OnApplicationQuit</c> e antes do reload de scripts no editor (Play sem domain reload).
        /// </summary>
        private void OnEnable()
        {
            if (_realmHost != null) return;
            Application.targetFrameRate = tickRate;
            Application.runInBackground = true;
            var folder = string.IsNullOrEmpty(dataFolder) ? System.IO.Path.Combine(Application.persistentDataPath, "kezor-data") : dataFolder;
            var options = new ServerOptions { AllowGm = allowGm, RequireAccounts = true, ServerName = serverName, Channel = channel, MaxPlayers = maxPlayers, ExperienceRate = experienceRate > 0 ? experienceRate : 1f,
                RuneDropRate = sliceMode ? ServerOptions.SliceRuneDropRate : 1, SliceStart = sliceMode };
            foreach (var a in gmAccounts) if (!string.IsNullOrWhiteSpace(a)) options.GmAccounts.Add(a.Trim());
            var game = new GameServer(repo: new JsonFileRepository(folder), options: options);
            // ADR-0012: o servidor do Unity fala texto puro, então escuta só neste PC (127.0.0.1). Servidor público = Build/Headless com TLS.
            var net = new TcpServerHost(game, port, bind: System.Net.IPAddress.Loopback);
            // hash de senha fora da thread do canal (ADR-0012); o host é dono do worker e o para no Stop
            var host = new RealmHost(new[] { new RealmChannel(game, net) { PreciseTiming = false } }, new Kezor.Core.Server.Security.PasswordWorker(options.PasswordIterations))
                { Log = text => Debug.LogWarning("[Kezor] " + text), RealmCrashed = e => Debug.LogError("[Kezor] erro no Realm: " + e) };
            host.Start();   // porta em uso: a exceção aparece no Console e o servidor não sobe
            _realmHost = host;
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += StopServer;
#endif
            Debug.Log($"[Kezor] servidor \"{serverName}\" canal {channel} ouvindo em 127.0.0.1:{port} (só este PC; servidor público é o Kezor.Server com TLS)");
        }

        private void OnDisable() => StopServer();

        private void OnApplicationQuit() => StopServer();

        /// <summary>Para o canal (salva todo mundo) e o Realm, com Join de até 5 s em cada thread. Pode ser chamado várias vezes.</summary>
        private void StopServer()
        {
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= StopServer;
#endif
            var host = _realmHost;
            _realmHost = null;
            if (host == null) return;
            host.Stop();
            Debug.Log($"[Kezor] servidor parado ({host.AliveThreads} thread(s) do Realm/World ainda vivas)");
        }
    }
}
