using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using JetSkiRivals.Bots;
using JetSkiRivals.Inputs;
using JetSkiRivals.Meta;
using JetSkiRivals.Race;
using JetSkiRivals.UI;
using K = JetSkiRivals.UI.UiKit.Kind;

namespace JetSkiRivals.Net
{
    /// <summary>Menú LAN provisional (IMGUI, en español): crear sala, buscar, unirme por IP, sala, Listo, iniciar, ping.</summary>
    public partial class LanLobby : MonoBehaviour
    {
        enum Screen_ { Menu, Solo, Lan, Room, Shop, Settings, Piloto, Controls, Logros, Misiones, Jugar, Copa, PadEdit }
        Screen_ screen = Screen_.Menu;
        string alias, ip = "192.168.0.10", portText = NetProtocol.DefaultGamePort.ToString(), roomName, message = "", hostPrefsKey = "alias";
        int colorPref; LanDiscovery discovery; float nextProbe; bool connecting; float connectDeadline;
        List<IPAddress> ips = new List<IPAddress>(); int ipIndex; bool showScoreboard, showPingHud = true, permAsked;
        readonly Dictionary<ulong, string> pending = new Dictionary<ulong, string>();
        BotManager bots; UnityTransport utp; Unity.Netcode.Transports.SinglePlayer.SinglePlayerTransport spt; bool practice; int pBots = 3; BotDifficulty pDiff = BotDifficulty.Normal;
        PingService pingSvc; GUIStyle big, norm, title; float scale = 1;
        public static string LastTestLog = "";

        NetworkManager NM => NetworkManager.Singleton;
        bool InSession => NM != null && (NM.IsListening);
        int PlatformId => Application.isMobilePlatform ? 1 : 0;

        void Awake()
        {
            alias = PlayerPrefs.GetString(hostPrefsKey, Application.isMobilePlatform ? "Celu" : "Piloto"); pMode = PlayerPrefs.GetInt("mode", PlayerPrefs.GetInt("items", 0) == 1 ? 2 : 0); pMask = PlayerPrefs.GetInt("pumask", PowerUps.AllMask); if (PowerUps.CountOn(pMask) == 0) pMask = PowerUps.AllMask;
            SetCircuit(PlayerPrefs.GetInt("circuit", 0));
            Meta.Updater.Create(gameObject);
            colorPref = PlayerPrefs.GetInt("color", 0); roomName = "Sala de " + alias;
            pingSvc = GetComponent<PingService>(); RefreshIps();
            bots = GetComponent<BotManager>() ?? gameObject.AddComponent<BotManager>();
            utp = GetComponent<UnityTransport>(); spt = gameObject.AddComponent<Unity.Netcode.Transports.SinglePlayer.SinglePlayerTransport>();
        }

        void Start()
        {
            World.GameAudio.Init();
            World.Settings.ApplyDisplay();   // límite de FPS, vsync, pantalla encendida y la ventana que eligió el jugador
            NM.NetworkConfig.ConnectionApproval = true; NM.ConnectionApprovalCallback = Approve; NM.NetworkConfig.ClientConnectionBufferTimeout = JoinNgoSeconds; utp.OnTransportEvent += OnTransportEv;
            NM.OnClientConnectedCallback += OnConnected; NM.OnClientDisconnectCallback += OnDisconnected;
            // Automatización de pruebas: -autohost | -autojoin <ip> | -simdelay <ms> | -autoquit <s> | -alias <x>
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++) { if (a[i] == "-preset" && i + 1 < a.Length) Profile.SetLook(PilotLook.Presets[int.Parse(a[i + 1]) % PilotLook.Presets.Length].look); if (a[i] == "-look" && i + 1 < a.Length) Profile.SetLook(int.Parse(a[i + 1])); if (a[i] == "-alias" && i + 1 < a.Length) alias = a[i + 1]; if (a[i] == "-autodrive") PlayerSki.AutoDrive = true; if (a[i] == "-lookback") LocalInput.ForceLookBack = true; if (a[i] == "-noautoupdate") Updater.NoAuto = true; if (a[i] == "-autoperfect") PlayerSki.AutoPerfect = true; if (a[i] == "-autorespawn" && i + 1 < a.Length) PlayerSki.AutoRespawnAt = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture); if (a[i] == "-autopilot") PlayerSki.AutoPilot = true; if (a[i] == "-waitguest") _waitGuest = true; if (a[i] == "-tod" && i + 1 < a.Length) World.Settings.TodOverride = int.Parse(a[i + 1]); if (a[i] == "-laps" && i + 1 < a.Length) pLaps = Mathf.Clamp(int.Parse(a[i + 1]), 1, 9); if (a[i] == "-items") pMode = 2; if (a[i] == "-autoturbohold") { PlayerSki.AutoTurboHold = true; Gameplay.JetSkiController.LogTurbo = true; } if (a[i] == "-mode" && i + 1 < a.Length) pMode = Mathf.Clamp(int.Parse(a[i + 1]), 0, 2); if (a[i] == "-pumask" && i + 1 < a.Length) pMask = int.Parse(a[i + 1]) & PowerUps.AllMask; if (a[i] == "-pupick") puPick = true; if (a[i] == "-touchui") { LocalInput.ForceTouch = true; UI.UiKit.ForceScreenKeys = true; } if (a[i] == "-controls" && i + 1 < a.Length) LocalInput.Scheme = int.Parse(a[i + 1]); if (a[i] == "-quality" && i + 1 < a.Length) World.Settings.Quality = int.Parse(a[i + 1]); if (a[i] == "-openfield") UI.UiKit.TestAutoOpen = true; if (a[i] == "-autoapply") Meta.Updater.AutoApply = true; if (a[i] == "-noupdate") Meta.Updater.Disabled = true; if (a[i] == "-autoaccept") AutoAccept = true; if (a[i] == "-autoreject") AutoReject = true; if (a[i] == "-decidedelay" && i + 1 < a.Length) autoDecideDelay = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture); if (a[i] == "-verifyfiles") Meta.Updater.ForceVerify = true; if (a[i] == "-fps") World.Settings.ShowFps = true; if (a[i] == "-updateurl" && i + 1 < a.Length) Meta.Updater.UrlOverride = a[i + 1]; if (a[i] == "-updateversion" && i + 1 < a.Length) Meta.Updater.VersionOverride = a[i + 1]; }   // banderas que deben estar listas antes de crear la sala
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "-screen" && i + 1 < a.Length) { if (System.Enum.TryParse(a[i + 1], true, out Screen_ sc)) screen = sc; if (screen == Screen_.Lan) OpenLan(); if (screen == Screen_.PadEdit) OpenPadEdit(LocalInput.Scheme, Screen_.Settings); }   // solo pruebas: abrir una pantalla
                if (a[i] == "-tab" && i + 1 < a.Length) { shopTab = int.Parse(a[i + 1]); pilotTab = shopTab; } if (a[i] == "-fx" && i + 1 < a.Length) shopFx = int.Parse(a[i + 1]);
                if (a[i] == "-givecoins" && i + 1 < a.Length) Profile.Give(int.Parse(a[i + 1]));
                if (a[i] == "-missionclaim") { int t0 = Profile.Coins, t = 0; for (int w = 0; w < 2; w++) for (int k = 0; k < Profile.MissionSlots; k++) t += Profile.ClaimMission(w == 1, k); int b1 = Profile.ClaimBonus(false), b2 = Profile.ClaimBonus(true); Debug.Log($"[JSR] MISIONES cobradas={t} bono_dia={b1} bono_semana={b2} saldo {t0}->{Profile.Coins} pendientes={Profile.MissionsToClaim}"); }
                if (a[i] == "-menukeys" && i + 1 < a.Length) menuKeys = a[i + 1];
                if (a[i] == "-hoplog") { Gameplay.SkiFx.LogHops = true; Gameplay.JetSkiController.LogHops = true; } if (a[i] == "-shotair" && i + 1 < a.Length) Gameplay.SkiFx.ShotAirPath = a[i + 1];
                if (a[i] == "-missiondone") Profile.DebugFillMissions();   // solo pruebas: deja las misiones de hoy completas y las de la semana a la mitad
                if (a[i] == "-selftouch") LocalInput.SelfTest();
                if (a[i] == "-giveitem" && i + 1 < a.Length) PowerUpManager.TestItem = int.Parse(a[i + 1]); if (a[i] == "-giveat" && i + 1 < a.Length) PowerUpManager.TestAt = int.Parse(a[i + 1]); if (a[i] == "-noghost") PowerUpManager.NoGhost = true;   // solo pruebas: da un objeto al humano y registra qué pasa
                if (a[i] == "-padtest") { LocalInput.PadSelfTest(); StartCoroutine(KeyTest()); }   // solo pruebas: botones personalizados y teclas configurables
                if (a[i] == "-paddrag") StartCoroutine(PadDragTest());   // solo pruebas: arrastra botones con un ratón falso y guarda
                if (a[i] == "-autohost") StartHost();
                if (a[i] == "-autojoin" && i + 1 < a.Length) { ip = a[i + 1]; Join(); }
                if (a[i] == "-simdelay" && i + 1 < a.Length) PingService.SimMs = int.Parse(a[i + 1]);
                if (a[i] == "-simwindow" && i + 2 < a.Length) { PingService.SimStart = float.Parse(a[i + 1]); PingService.SimEnd = float.Parse(a[i + 2]); }
                if (a[i] == "-practice" && i + 1 < a.Length) { pBots = int.Parse(a[i + 1]); StartPractice(pBots); }
                if (a[i] == "-autobots" && i + 1 < a.Length) { bots.Mode = a[i + 1] == "fill" ? BotMode.Completar : BotMode.Manual; _autoFill = a[i + 1] == "fill"; if (!_autoFill) _autoBots = int.Parse(a[i + 1]); }
                if (a[i] == "-shotview" && i + 1 < a.Length) ShotView = a[i + 1];
                if (a[i] == "-autorematch") _autoRematch = true;
                if (a[i] == "-circuit" && i + 1 < a.Length) SetCircuit(int.Parse(a[i + 1]), true);   // solo pruebas: circuito 0..3 aunque esté bloqueado
                if (a[i] == "-unlockall") { for (int c = 0; c < TrackData.CircuitCount; c++) Profile.UnlockCircuit(c); }
                if (a[i] == "-copa" && i + 1 < a.Length) { Championship.Begin(int.Parse(a[i + 1])); StartCupRace(); }   // solo pruebas: empieza una copa nueva (dificultad 0..3)
                if (a[i] == "-again" && i + 1 < a.Length) { _againAt = Time.realtimeSinceStartup + float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture); }   // solo pruebas: a los S segundos sale al menú y vuelve a entrar a la práctica (segunda partida de la misma sesión)
                if (a[i] == "-againcircuit" && i + 1 < a.Length) { _againCircuit = int.Parse(a[i + 1]); }   // solo pruebas: en la segunda partida cambia el circuito y las vueltas, como haría el jugador en el menú
                if (a[i] == "-settab" && i + 1 < a.Length) { setTab = Mathf.Clamp(int.Parse(a[i + 1]), 0, SetTabs.Length - 1); }   // solo pruebas: pestaña de Ajustes
                if (a[i] == "-copanext") { _autoNext = true; }   // solo pruebas: pasa solo a la carrera siguiente de la copa
                if (a[i] == "-laps" && i + 1 < a.Length) pLaps = Mathf.Clamp(int.Parse(a[i + 1]), 1, 9);
                if (a[i] == "-shot" && i + 2 < a.Length) StartCoroutine(Shot(a[i + 1], float.Parse(a[i + 2])));
                if (a[i] == "-autoready") AutoReady = true; if (a[i] == "-autostart") AutoStart = true; if (a[i] == "-autodrive") PlayerSki.AutoDrive = true; if (a[i] == "-autopilot") PlayerSki.AutoPilot = true;
                if (a[i] == "-autoquit" && i + 1 < a.Length) Invoke(nameof(Quit), float.Parse(a[i + 1]));
            }
        }
        static bool AutoReady, AutoStart; static string ShotView = ""; int pLaps = 3; int pMode, pMask = PowerUps.AllMask; bool puPick; int lastPhaseSeen = -1; bool _autoRematch, _autoNext, _autoFill, _waitGuest; float _againAt = -1f; int _againBots, _againCircuit = -1; int _autoBots; bool _autoBotsDone;
        void Quit() { Application.Quit(); }
        void DoRematch() { Log("REVANCHA (motos antes: " + FindObjectsByType<PlayerSki>().Length + ")"); RoomState.Instance.ServerRematch(); Invoke(nameof(LogAfterRematch), 1f); }
        void LogAfterRematch() { Log("REVANCHA hecha (motos: " + FindObjectsByType<PlayerSki>().Length + ")"); }
        System.Collections.IEnumerator Shot(string path, float after)
        {
            Log("SHOT espera " + after + " vista=" + ShotView); yield return new WaitForSeconds(after); yield return new WaitForEndOfFrame();
            var cam = Camera.main; Log("SHOT cam=" + (cam != null));
            if (ShotView != "" && cam != null)   // solo pruebas: vista fija alrededor de mi moto
            {
                PlayerSki mine = null; foreach (var p in FindObjectsByType<PlayerSki>()) if (p.IsOwner && !p.IsBot) mine = p;
                if (mine != null)
                {
                    var fc = cam.GetComponent<JetSkiRivals.Gameplay.FollowCamera>(); if (fc) fc.enabled = false; var t = mine.transform; Vector3 c = t.position + Vector3.up * 1.0f;
                    if (ShotView == "grid") { Race.TrackData.Build(); var g0 = Race.TrackData.GatePos[0]; var f0 = Race.TrackData.GateFwd[0]; var r0 = Race.TrackData.GateRight[0]; cam.transform.position = g0 + f0 * 3f + r0 * 17f + Vector3.up * 3.4f; cam.transform.LookAt(g0 - f0 * 13f + Vector3.up * .8f); yield return null; yield return new WaitForEndOfFrame(); goto capture; }
                    if (ShotView == "row") { cam.transform.position = new Vector3(1.5f, 2.4f, -11f); cam.transform.LookAt(new Vector3(0f, 1f, -2f)); yield return null; yield return new WaitForEndOfFrame(); goto capture; }
                    Vector3 pos = ShotView == "side" ? c + t.right * 4.2f + Vector3.up * .6f : ShotView == "front" ? c + t.forward * 4f + t.right * 1.6f + Vector3.up * .8f : c - t.forward * 3.2f + Vector3.up * 1.2f;
                    cam.transform.position = pos; cam.transform.LookAt(c); yield return null; yield return new WaitForEndOfFrame();
                }
            }
            if (cam != null)   // render directo de la cámara (no depende de la ventana)
            {
                var rt = new RenderTexture(1280, 720, 24); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
                RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = null;
                System.IO.File.WriteAllBytes(path.Replace(".png", "_camara.png"), t.EncodeToPNG());
            }
            capture: ;
            var st = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(path, st.EncodeToPNG()); Log("CAPTURA " + path);
        }

        void RefreshIps()
        {
            ips.Clear();
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var u in n.GetIPProperties().UnicastAddresses)
                    if (u.Address.AddressFamily == AddressFamily.InterNetwork) ips.Add(u.Address);
            }
            ips.Sort((x, y) => Priv(y).CompareTo(Priv(x))); ipIndex = 0;
        }
        static int Priv(IPAddress a) { var b = a.GetAddressBytes(); return (b[0] == 192 && b[1] == 168) ? 3 : b[0] == 10 ? 2 : (b[0] == 172 && b[1] >= 16 && b[1] < 32) ? 1 : 0; }
        string LocalIp => ips.Count > 0 ? ips[ipIndex % ips.Count].ToString() : "(sin red)";

        // ---------- conexión ----------
        void Configure(string address, ushort port, string listen)
        {
            var u = utp;
            utp.SetConnectionData(address, port, listen);
        }

        ushort Port() => ushort.TryParse(portText, out var p) && p > 0 ? p : NetProtocol.DefaultGamePort;

        public void StartHost() => StartHostInternal(false);

        /// <summary>Práctica / modo libre: transporte local sin sockets, sin permisos de red ni descubrimiento.</summary>
        public void StartPractice(int nBots)
        {
            if (NM.IsListening) return;
            practice = true; PlayerSki.GridSpawn = true; NM.NetworkConfig.NetworkTransport = spt; pending[NetworkManager.ServerClientId] = Payload();
            if (!NM.StartHost()) { message = "No se pudo iniciar la práctica."; practice = false; PlayerSki.GridSpawn = false; NM.NetworkConfig.NetworkTransport = utp; return; }
            var diff = Championship.Racing ? (BotDifficulty)Championship.Diff : pDiff; bots.Mode = BotMode.Manual; bots.DefaultDifficulty = diff;
            for (int i = 0; i < nBots; i++) bots.AddBot(diff, true);
            practiceBots = nBots; screen = Screen_.Room; practiceTries = 0; Invoke(nameof(PracticeGo), .15f); Log($"PRACTICA {nBots} bots sin red, modo {(nBots > 0 ? new[] { "NORMAL", "TURBO", "POWER-UPS" }[pMode] : "NORMAL")}");
        }
        int pCircuit;
        /// <summary>Circuito elegido en el menú (se guarda). «force» salta el bloqueo (solo pruebas).</summary>
        void SetCircuit(int id, bool force = false)
        {
            id = Mathf.Clamp(id, 0, TrackData.CircuitCount - 1); if (!force && !Profile.OwnsCircuit(id)) id = 0;
            pCircuit = id; World.CircuitSwitch.Preview = id; PlayerPrefs.SetInt("circuit", id);
        }
        /// <summary>Arranca la carrera que toca de la copa (contra los 3 bots, sin red).</summary>
        void StartCupRace() { Championship.Racing = true; pBots = 3; World.CircuitSwitch.Preview = Championship.CurrentCircuit; StartPractice(3); }
        /// <summary>Podio de la copa → siguiente carrera: mismas motos y bots, otro circuito.</summary>
        void NextCupRace()
        {
            var rs = RoomState.Instance; if (rs == null || !NM.IsServer || !Championship.Racing || Championship.Finished || rs.Phase.Value != 3) return;
            Championship.Advance(); rs.ServerSetCircuit(Championship.CurrentCircuit); podiumCoins = -1; Log($"COPA siguiente carrera {Championship.Round + 1}/{Championship.Rounds}: {TrackData.Names[Championship.CurrentCircuit]}"); rs.ServerRematch();
        }
        int practiceBots;
        int practiceTries; float exitArmedUntil;
        /// <summary>Arranca la práctica apenas están todas las motos (la mía y los bots) y la sala. Antes esperaba 1,2 s fijos: se veía el muelle y, en un celular lento, a veces ni arrancaba. Ahora reintenta cada 0,1 s (hasta 8 s) y entonces las pone en la parrilla.</summary>
        void AgainGo() { if (_againCircuit >= 0) { SetCircuit(_againCircuit, true); pLaps = 2; Log($"OTRA PARTIDA: cambio el circuito a {TrackData.Names[pCircuit]} y las vueltas a 2"); } StartPractice(_againBots); }
        void PracticeGo()
        {
            if (!NM.IsListening) return;
            var rs = RoomState.Instance; bool ready = rs != null && rs.IsSpawned && PlayerSki.Registry.Humans() >= 1 && PlayerSki.Registry.Bots() >= practiceBots;
            if (!ready && ++practiceTries < 80) { Invoke(nameof(PracticeGo), .1f); return; }
            if (rs == null) return;
            Log($"PRACTICA lista: fase {rs.Phase.Value}, intentos {practiceTries}");
            bool cup = Championship.Racing;   // la copa: 2 vueltas, sin objetos y el circuito que toca
            rs.ServerSetCircuit(cup ? Championship.CurrentCircuit : pCircuit);
            rs.Laps.Value = cup ? Championship.LapsPerRace : pLaps; rs.TimeOfDay.Value = World.Settings.Tod; rs.Mode.Value = practiceBots > 0 && !cup ? pMode : 0; rs.ItemMask.Value = pMask; rs.ServerStart();
        }

        void StartHostInternal(bool _)
        {
            if (NM.IsListening) return;
            if (!LocalNetworkPermission.Granted()) { message = "Falta permiso de red local."; return; }
            practice = false; PlayerSki.GridSpawn = false; NM.NetworkConfig.NetworkTransport = utp; bots.Mode = BotMode.Sin;
            Configure(LocalIp == "(sin red)" ? "127.0.0.1" : LocalIp, Port(), "0.0.0.0");   // escucha en todas; los invitados usan la IP real
            PlayerPrefs.SetString(hostPrefsKey, alias);
            pending[NetworkManager.ServerClientId] = Payload();
            if (!NM.StartHost()) { message = "No se pudo crear la sala: el puerto " + Port() + " está ocupado. Cambiá el puerto."; return; }
            discovery?.Dispose(); discovery = new LanDiscovery();
            if (!discovery.Start(NetProtocol.DefaultDiscoveryPort, HostInfo)) message = "Sala creada, pero la búsqueda automática no está disponible. Compartí la IP manualmente.";
            screen = Screen_.Room; Log("HOST listo en " + LocalIp + ":" + Port());
        }

        public void Join()
        {
            if (NM.IsListening || connecting) return;
            practice = false; NM.NetworkConfig.NetworkTransport = utp;
            if (!LocalNetworkPermission.Granted()) { message = "Falta permiso de red local."; return; }
            if (!IPAddress.TryParse(ip.Trim(), out _)) { message = "IP incorrecta. Usá el formato 192.168.0.10"; return; }
            Configure(ip.Trim(), Port(), null);
            NM.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Payload());
            connecting = true; transportUp = false; connectDeadline = Time.realtimeSinceStartup + 8f; message = "Conectando a " + ip + "…";
            if (!NM.StartClient()) { connecting = false; message = "No se pudo iniciar la conexión."; }
        }

        string Payload() => $"{NetProtocol.Version}|{alias}|{PlatformId}|{colorPref}|{Meta.Profile.Pack()}|{Meta.Profile.Look}";

        RoomInfo HostInfo() => new RoomInfo
        {
            game = NetProtocol.GameId, proto = NetProtocol.Version, room = roomName, mode = "Carrera", map = "Circuito Caribe", state = RoomState.Instance && RoomState.Instance.Phase.Value != 0 ? "playing" : "lobby",
            port = Port(), humans = PlayerSki.Registry.Humans(), bots = PlayerSki.Registry.Bots(), slots = NetProtocol.MaxSlots
        };

        void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
        {
            if (req.ClientNetworkId == NetworkManager.ServerClientId) { res.Approved = true; res.CreatePlayerObject = true; res.Position = SlotPos(0); res.Rotation = Quaternion.identity; return; }
            var p = Encoding.UTF8.GetString(req.Payload).Split('|');
            if (p.Length < 4 || !int.TryParse(p[0], out int v) || v != NetProtocol.Version) { Deny(res, "Versión incompatible: actualizá el juego en ambos dispositivos."); return; }
            if (RoomState.Instance && RoomState.Instance.Phase.Value != 0) { Deny(res, "La partida ya empezó."); return; }
            if (PlayerSki.Registry.Humans() >= NetProtocol.MaxSlots) { Deny(res, "Sala llena."); return; }   // con bots, la persona reemplaza a un bot
            pending[req.ClientNetworkId] = Encoding.UTF8.GetString(req.Payload);
            res.CreatePlayerObject = true; res.Position = SlotPos(0); res.Rotation = Quaternion.identity;
            int.TryParse(p.Length > 2 ? p[2] : "0", out int plat); AskHost(req.ClientNetworkId, p[1], plat, res);   // queda pendiente hasta que el anfitrión toque ACEPTAR o RECHAZAR
        }
        static void Deny(NetworkManager.ConnectionApprovalResponse r, string why) { r.Approved = false; r.Reason = why; }
        static Vector3 SlotPos(int i) => new Vector3(-6f + i * 4f, 0.4f, -2f);

        void OnConnected(ulong id)
        {
            if (NM.IsServer)
            {
                if (id == NetworkManager.ServerClientId && RoomState.Instance) { RoomState.Instance.TimeOfDay.Value = World.Settings.Tod; RoomState.Instance.Mode.Value = pMode; RoomState.Instance.ItemMask.Value = pMask; RoomState.Instance.ServerSetCircuit(pCircuit); }
                var po = NM.ConnectedClients[id].PlayerObject; var ps = po ? po.GetComponent<PlayerSki>() : null;
                if (ps != null && pending.TryGetValue(id, out var pl))
                {
                    var p = pl.Split('|'); ps.Alias.Value = p[1]; int.TryParse(p[2], out int plat); ps.Platform.Value = plat;
                    if (id != NetworkManager.ServerClientId) bots.Rebalance();   // la persona reemplaza a un bot ANTES de elegir color (libera su plaza y color)
                    int want = int.Parse(p[3]); var used = new HashSet<int>(); foreach (var o in PlayerSki.Registry.All) if (o != ps) used.Add(o.ColorIndex.Value);
                    for (int tries = 0; tries < 4 && used.Contains(want); tries++) want = (want + 1) % 4; ps.ColorIndex.Value = want;
                    if (p.Length > 4 && int.TryParse(p[4], out int upk)) ps.Upg.Value = Meta.Profile.Sanitize(upk);
                    if (p.Length > 5 && int.TryParse(p[5], out int lk)) ps.Look.Value = Meta.PilotLook.Sanitize(lk);
                }
                if (id != NetworkManager.ServerClientId && ps != null)
                {
                    bool hadBots = bots.BotCount > 0;
                    RoomState.Instance?.NoticeRpc(ps.Alias.Value + " entró al muelle" + (hadBots && PlayerSki.Registry.Bots() < 3 && bots.Mode != BotMode.Sin ? "" : ""));
                }
                Log($"CONECTADO {id} ({(ps ? ps.Alias.Value.ToString() : "?")})");
            }
            else { connecting = false; screen = Screen_.Room; message = ""; Log("CLIENTE unido, id " + id); }
        }

        void OnDisconnected(ulong id)
        {
            pingSvc?.OnLeft(id); pending.Remove(id);
            if (NM.IsServer) { Log("DESCONECTADO " + id); Invoke(nameof(RebalanceLater), 0.6f); return; }
            // cliente: perdió al anfitrión o fue rechazado
            string reason = NM.DisconnectReason;
            transportUp = false; connecting = false; message = !string.IsNullOrEmpty(reason) ? reason : (screen == Screen_.Room ? "Se perdió la conexión con el anfitrión. Volviste al menú LAN." : "No se pudo conectar: verificá la IP y que ambos estén en la misma red Wi-Fi.");
            Leave(false);
        }

        string lastCd = ""; static void GameAudio_Beep(string cd) { bool go = cd.ToUpper().Contains("YA") || cd.ToUpper().Contains("GO"); World.GameAudio.Play(go ? World.GameAudio.BeepHi : World.GameAudio.BeepLo, 1f); }
        void RebalanceLater() { if (NM && NM.IsServer) bots.Rebalance(); }

        public void Leave(bool keepMessage = true)
        {
            if (NM.IsListening || connecting) NM.Shutdown();
            CancelInvoke(nameof(PracticeGo)); discovery?.Dispose(); discovery = null; connecting = false; transportUp = false; joinReqs.Clear(); pending.Clear(); pingSvc?.Tracker.Clear();
            bool wasPractice = practice; practice = false; PlayerSki.GridSpawn = false; NM.NetworkConfig.NetworkTransport = utp; bool wasCup = Championship.Racing; Championship.Racing = false; World.CircuitSwitch.Preview = pCircuit;
            screen = wasPractice ? (wasCup ? Screen_.Copa : Screen_.Menu) : Screen_.Lan; if (keepMessage) message = "";
        }

        void Log(string s) { LastTestLog += s + "\n"; Debug.Log("[JSR] " + s); }

        // ---------- ciclo ----------
        void OnApplicationPause(bool paused)
        {
            LocalInput.Blocked |= paused;   // soltar controles
            if (!paused) { LocalInput.Blocked = false; pingSvc?.Tracker.InvalidateAll(); if (NM && NM.IsClient && !NM.IsServer && !NM.IsConnectedClient) { message = "Se perdió la conexión con el anfitrión."; Leave(false); } }
        }

        float nextLog;
        void Update()
        {
            { int ph = RoomState.Instance != null && InSession ? RoomState.Instance.Phase.Value : -1; if (ph != lastPhaseSeen) { if (ph == 1) LocalInput.CalibrateTilt(); lastPhaseSeen = ph; } }
            if (connecting && Time.realtimeSinceStartup > connectDeadline) { message = transportUp ? "El anfitrión no te respondió a tiempo. Pedile que te acepte y probá de nuevo." : "Tiempo agotado. Revisá la IP y el puerto, que la sala siga abierta y que el Firewall de Windows deje pasar el juego (redes privadas)."; connecting = false; transportUp = false; NM.Shutdown(); }
            UpdateJoinRequests();
            if (screen == Screen_.PadEdit && !UiKit.EditorOpen) PadEditPointer();
            if (screen == Screen_.Settings && setTab == 5) KeyBinds.Poll();
            if (Keyboard.current != null) { if (Keyboard.current.tabKey.wasPressedThisFrame) showScoreboard = !showScoreboard; if (Keyboard.current.escapeKey.wasPressedThisFrame && screen == Screen_.Room) LocalInput.Blocked = !LocalInput.Blocked; }
            if (screen == Screen_.Lan && discovery != null && Time.realtimeSinceStartup > nextProbe) { nextProbe = Time.realtimeSinceStartup + NetProtocol.DiscoveryIntervalSeconds; discovery.Probe_(); }
            if (InSession && NM.IsServer && !practice && !_autoBotsDone && RoomState.Instance != null) { _autoBotsDone = true; if (_autoFill) bots.Rebalance(); else for (int i = 0; i < _autoBots; i++) bots.AddBot(BotDifficulty.Normal); }
            if (_againAt > 0 && practice && InSession && Time.realtimeSinceStartup > _againAt) { _againAt = -1f; _againBots = practiceBots; Log($"OTRA PARTIDA: salgo al menú (fase {(RoomState.Instance != null ? RoomState.Instance.Phase.Value : -1)}) y vuelvo a entrar"); Leave(); Invoke(nameof(AgainGo), 1.5f); }
            if (_autoNext && InSession && NM.IsServer && Championship.Racing && RoomState.Instance != null && RoomState.Instance.Phase.Value == 3 && !IsInvoking(nameof(NextCupRace)) && !Championship.Finished) Invoke(nameof(NextCupRace), 4f);
            if (_autoRematch && InSession && NM.IsServer && RoomState.Instance != null && RoomState.Instance.Phase.Value == 3) { _autoRematch = false; Invoke(nameof(DoRematch), 4f); }
            if (InSession && (AutoReady || AutoStart))
            {
                foreach (var p in FindObjectsByType<PlayerSki>()) if (AutoReady && p.IsOwner && !p.IsBot && !NM.IsServer && !p.Ready.Value) p.SetReadyServerRpc(true);
                if (AutoStart && NM.IsServer && RoomState.Instance && RoomState.Instance.Phase.Value == 0)
                { var l = FindObjectsByType<PlayerSki>(); bool all = l.Length >= 2; int guests = 0; foreach (var p in l) if (!p.IsBot && p.OwnerClientId != 0) { guests++; if (!p.Ready.Value) all = false; } if (_waitGuest && guests == 0) all = false; if (all) { RoomState.Instance.Laps.Value = pLaps; RoomState.Instance.ServerStart(); } }
            }
            if (InSession && Time.realtimeSinceStartup > nextLog)
            {
                nextLog = Time.realtimeSinceStartup + 2f; var sb = new StringBuilder("TABLA");
                foreach (var p in FindObjectsByType<PlayerSki>()) sb.Append($" | {p.Alias.Value} owner={p.OwnerClientId} ping={(p.IsBot ? "IA" : p.OwnerClientId == 0 ? "Local" : p.PingMs.Value < 0 ? "—" : p.PingMs.Value + "ms")} pos={p.transform.position:F1} alto={p.PingHigh.Value} listo={p.Ready.Value} puertas={p.RaceGates.Value} pos={p.RaceRank.Value} meta={(p.FinishTime.Value < 0 ? "-" : p.FinishTime.Value.ToString("F1"))} mejor={p.BestLap.Value:F1} slot={p.Slot.Value} dif={(p.IsBot ? p.Difficulty.Value : -1)}");
                if (RoomState.Instance != null) sb.Append($" || fase={RoomState.Instance.Phase.Value} vueltas={RoomState.Instance.Laps.Value}");
                Log(sb.ToString());
            }
        }

        /// <summary>Prueba automática (-padtest): cambia teclas, aprieta teclas falsas y comprueba las órdenes que recibe el juego.</summary>
        System.Collections.IEnumerator KeyTest()
        {
            var kb = Keyboard.current; if (kb == null) { Debug.Log("[JSR] KEYTEST sin teclado"); yield break; }
            string Press(Key k) { InputSystem.QueueStateEvent(kb, new KeyboardState(k)); InputSystem.Update(); var c = LocalInput.Read(); return $"gas={c.throttle:0.0} steer={c.steer:0.0} turbo={(c.turbo ? 1 : 0)} objeto={(LocalInput.ConsumeUse() ? 1 : 0)}"; }
            void Free() { InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update(); }
            yield return null; KeyBinds.ResetAll();
            Debug.Log("[JSR] KEYTEST de fábrica: W -> " + Press(Key.W)); Free(); yield return null;
            Debug.Log("[JSR] KEYTEST de fábrica: flecha izquierda -> " + Press(Key.LeftArrow)); Free(); yield return null;
            KeyBinds.TestSet(LocalInput.Btn.Gas, 0, Key.T); Debug.Log("[JSR] KEYTEST ACELERAR ahora es " + KeyBinds.Name(KeyBinds.Get(LocalInput.Btn.Gas, 0)) + " / " + KeyBinds.Name(KeyBinds.Get(LocalInput.Btn.Gas, 1)));
            Debug.Log("[JSR] KEYTEST con T -> " + Press(Key.T)); Free(); yield return null;
            Debug.Log("[JSR] KEYTEST W ya no acelera -> " + Press(Key.W)); Free(); yield return null;
            Debug.Log("[JSR] KEYTEST flecha arriba (tecla 2) -> " + Press(Key.UpArrow)); Free(); yield return null;
            KeyBinds.TestSet(LocalInput.Btn.Brake, 0, Key.T); Debug.Log("[JSR] KEYTEST conflicto: FRENAR toma T -> ACELERAR=" + KeyBinds.Name(KeyBinds.Get(LocalInput.Btn.Gas, 0)) + " FRENAR=" + KeyBinds.Name(KeyBinds.Get(LocalInput.Btn.Brake, 0)) + " · " + KeyBinds.Message);
            Debug.Log("[JSR] KEYTEST T (ahora frena) -> " + Press(Key.T)); Free(); yield return null;
            KeyBinds.TestSet(LocalInput.Btn.Turbo, 0, Key.Tab); Debug.Log("[JSR] KEYTEST TAB reservada -> TURBO=" + KeyBinds.Name(KeyBinds.Get(LocalInput.Btn.Turbo, 0)) + " · " + KeyBinds.Message);
            Debug.Log("[JSR] KEYTEST guardado: " + PlayerPrefs.GetString("teclas_v1", "(vacío)"));
            KeyBinds.ResetAll(); Debug.Log("[JSR] KEYTEST restablecidas: W -> " + Press(Key.W)); Free();
        }

        void OnDestroy() { discovery?.Dispose(); }

        // ---------- GUI ----------
        void Styles()
        {
            scale = Mathf.Max(1f, UnityEngine.Screen.height / 720f);
            big = new GUIStyle(GUI.skin.button) { fontSize = 26 }; norm = new GUIStyle(GUI.skin.label) { fontSize = 22, normal = { textColor = Color.white } };
            title = new GUIStyle(norm) { fontSize = 40, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = new Color(.2f, 1f, 1f) } };
        }

        void OnGUI()
        {
            UI.UiKit.BeginFrame(); if (Event.current.type == EventType.Repaint) UpdateMusic();
            World.GameAudio.SetAmbient(screen == Screen_.Room && InSession && RoomState.Instance != null && RoomState.Instance.Phase.Value >= 1 ? .1f : .3f);
            Styles(); GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float W = UnityEngine.Screen.width / scale, H = UnityEngine.Screen.height / scale;
            bool updModal = screen != Screen_.Room && !InSession && Updater.ModalOn;   // ventana central de actualización
            bool askModal = joinReqs.Count > 0 && screen == Screen_.Room && InSession;   // pedido de unión: ventana central para el anfitrión
            bool modal = UI.UiKit.EditorOpen || updModal || askModal;   // teclado o ventana abiertos: lo de abajo solo se dibuja, no recibe toques
            if (!modal || Event.current.type == EventType.Repaint)
            {
                if (LocalInput.IsTouchDevice) DrawTouch();
                if (puPick) PowerUpPicker(W, H); else if (screen == Screen_.Room && InSession) DrawRoomHud(W, H); else DrawMenus(W, H);
                if (!string.IsNullOrEmpty(message)) UI.UiKit.Pill(new Rect(W / 2 - Mathf.Min(W - 40, 900) / 2, H - 62, Mathf.Min(W - 40, 900), 46), message, 20, new Color(1f, .9f, .4f));
            }
            UI.UiKit.DrawEditor(W, H);
            if (World.Settings.ShowFps) DrawFps(W);
            if (askModal) DrawJoinRequests(W, H);
            if (updModal) UpdateModal(W, H);
        }

        float fpsAvg = 60f;
        /// <summary>Cuadros por segundo (promedio suave), arriba a la derecha, si está activado en Ajustes: sirve para elegir la calidad gráfica.</summary>
        void DrawFps(float W)
        {
            if (Event.current.type != EventType.Repaint) return;
            float dt = Time.unscaledDeltaTime; if (dt > 0f) fpsAvg = Mathf.Lerp(fpsAvg, 1f / dt, .05f);
            int f = Mathf.RoundToInt(fpsAvg); var c = f >= 50 ? UI.UiKit.Good : f >= 28 ? UI.UiKit.Gold : UI.UiKit.Bad;
            var fr = LocalInput.IsTouchDevice && screen == Screen_.Room ? new Rect(W / 2 + 158, 14, 110, 22) : new Rect(W - 130, -2, 118, 22);   // en el celular, en carrera, el botón SALIR ocupa la esquina: va al lado del panel de vuelta
            UI.UiKit.Label(fr, f + " FPS", 15, c, fr.x > W / 2 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);   // pegado al borde de arriba: no tapa la píldora de monedas del menú ni el HUD de la carrera
        }

        void UpdateMusic()
        {
            var rs = RoomState.Instance; bool racing = screen == Screen_.Room && InSession && rs != null && (rs.Phase.Value == 1 || rs.Phase.Value == 2);
            World.GameMusic.Play(!racing ? World.GameMusic.Track.Menu : (rs.TimeOfDay.Value <= 1 ? World.GameMusic.Track.Dia : World.GameMusic.Track.Noche), racing ? .72f : 1f);
        }
        bool Buy(bool ok, bool wasOwned) { if (!ok) World.GameAudio.PlayDeny(); else if (wasOwned) World.GameAudio.PlayPop(); else World.GameAudio.PlayCoin(); return ok; }

        void LapPicker(ref int laps)
        {
            GUILayout.BeginHorizontal(); GUILayout.Label("Vueltas", norm, GUILayout.Width(110));
            foreach (int n in new[] { 1, 3, 5 }) if (GUILayout.Toggle(laps == n, n.ToString(), GUI.skin.button, GUILayout.Height(36), GUILayout.Width(60))) laps = n;
            GUILayout.EndHorizontal();
        }

        void OpenLan()
        {
            LocalNetworkPermission.Request(ok =>
            {
                if (!ok) { message = "Permiso de red local denegado."; return; }
                RefreshIps(); discovery?.Dispose(); discovery = new LanDiscovery();
                if (!discovery.Start(NetProtocol.DefaultDiscoveryPort)) message = "La búsqueda automática no está disponible. Usá UNIRME POR IP.";
            });
        }

        void HostChanged(string msg)
        {
            foreach (var p in PlayerSki.Registry.All) if (!p.IsBot) p.Ready.Value = false;   // un cambio de reglas reinicia los "Listo" (el ping nunca lo hace)
            RoomState.Instance?.NoticeRpc(msg);
        }

        void DrawRoomHud(float W, float H)
        {
            var rs = RoomState.Instance; var skis = new List<PlayerSki>(FindObjectsByType<PlayerSki>()); skis.Sort((a, b) => a.Slot.Value.CompareTo(b.Slot.Value));
            PlayerSki me = null; foreach (var s in skis) if (s.IsOwner && !s.IsBot) me = s;
            bool host = NM.IsServer; int phase = rs ? rs.Phase.Value : 0;
            if (Time.realtimeSinceStartup < RoomState.NoticeUntil) UI.UiKit.Pill(new Rect(W / 2 - 280, 96, 560, 44), RoomState.Notice, 20, new Color(1f, .9f, .4f));
            if (phase == 0 && !practice) DrawLobby(W, H, skis, me, host, rs);
            else
            {
                string cd = rs ? rs.Countdown() : ""; if (cd != lastCd) { lastCd = cd; if (cd != "") GameAudio_Beep(cd); } if (cd != "") GUI.Label(new Rect(W / 2 - 150, H / 2 - 120, 300, 120), cd, new GUIStyle(title) { fontSize = 100, alignment = TextAnchor.MiddleCenter });
                if (phase == 3) { DrawPodium(W, H, host, me, skis); return; }
                DrawRound(W, H, skis, me);
                if (!practice && showPingHud && me != null && !host) { string t = me.PingMs.Value < 0 ? "Midiendo…" : me.PingMs.Value + " ms"; var c = me.PingMs.Value < 0 ? Color.gray : PingTracker.ColorFor(PingTracker.BandFor(me.PingMs.Value)); var st = new GUIStyle(norm); st.normal.textColor = c; GUI.Label(new Rect(W - 260, 10, 250, 36), "Ping " + t + (me.PingHigh.Value ? "  ¡Ping alto!" : ""), st); }
                if (showScoreboard) { GUILayout.BeginArea(new Rect(W / 2 - 280, 120, 560, 300)); GUI.Box(new Rect(0, 0, 560, 300), GUIContent.none); DrawTable(skis); GUILayout.EndArea(); }
                if (GUI.Button(new Rect(W - 100, 56, 86, 44), "Tabla")) showScoreboard = !showScoreboard;
                if (LocalInput.IsTouchDevice && UI.UiKit.Button(new Rect(W - 310, 56, 200, 44), "CONTROL: " + LocalInput.SchemeNames[LocalInput.Scheme], K.Ghost, true, 15)) { LocalInput.Scheme = (LocalInput.Scheme + 1) % LocalInput.SchemeNames.Length; LocalInput.CalibrateTilt(); }
                var exitR = LocalInput.IsTouchDevice ? new Rect(W - 206, 8, 192, 42) : new Rect(W - 190, H - 60, 180, 48);   // en el celular va arriba: abajo tapaba TURBO/GAS
                // salir pide confirmación: un toque sin querer en la carrera no te saca ni manda a todos al muelle
                bool armed = Time.unscaledTime < exitArmedUntil;
                if (practice) { if (GUI.Button(exitR, armed ? "¿SEGURO? TOCÁ OTRA VEZ" : "SALIR AL MENÚ")) { if (armed) Leave(); else exitArmedUntil = Time.unscaledTime + 3f; } }
                else if (host && GUI.Button(exitR, armed ? "¿SEGURO? TOCÁ OTRA VEZ" : "VOLVER AL MUELLE")) { if (armed) { exitArmedUntil = 0; rs.ServerBackToPier(); } else exitArmedUntil = Time.unscaledTime + 3f; }
            }
        }

        void DrawTable(List<PlayerSki> skis)
        {
            GUILayout.BeginHorizontal(); GUILayout.Label("Piloto", norm, GUILayout.Width(250)); GUILayout.Label("Equipo", norm, GUILayout.Width(130)); if (!practice) GUILayout.Label("Ping", norm, GUILayout.Width(120)); GUILayout.EndHorizontal();
            foreach (var s in skis)
            {
                string icon = s.Platform.Value == 0 ? "PC" : s.Platform.Value == 1 ? "Celular" : "BOT " + BotProfile.Label((BotDifficulty)s.Difficulty.Value);
                string name = (!s.IsBot && s.OwnerClientId == NetworkManager.ServerClientId ? "♛ " : "") + s.Alias.Value + (s.Ready.Value ? " ✔ Listo" : "");
                string ping; Color pc = Color.white;
                if (s.IsBot) ping = "IA";
                else if (s.OwnerClientId == NetworkManager.ServerClientId) ping = "Local";
                else if (s.PingMs.Value < 0) ping = "Midiendo…";
                else { ping = s.PingMs.Value + " ms"; pc = PingTracker.ColorFor(PingTracker.BandFor(s.PingMs.Value)); }
                var st = new GUIStyle(norm); st.normal.textColor = pc;
                GUILayout.BeginHorizontal(); GUILayout.Label(name, norm, GUILayout.Width(250)); GUILayout.Label(icon, norm, GUILayout.Width(130)); if (!practice) GUILayout.Label(ping, st, GUILayout.Width(120)); GUILayout.EndHorizontal();
            }
        }

        void DrawTouch()
        {
            if (screen != Screen_.Room) return;
            var rs = RoomState.Instance; bool racing = InSession && rs != null && rs.Phase.Value >= 1 && rs.Phase.Value <= 2; if (!racing && !practice) return;
            int sch = LocalInput.Scheme; PlayerSki me = null; foreach (var p in PlayerSki.Registry.All) if (p != null && !p.IsBot && p.IsOwner) { me = p; break; }
            bool items = rs != null && rs.HandItems;
            foreach (LocalInput.Btn b in System.Enum.GetValues(typeof(LocalInput.Btn)))
            {
                if (!LocalInput.Has(b, sch) || (b == LocalInput.Btn.Item && !items)) continue;
                var r = LocalInput.Layout(b, sch); var rr = new Rect(r.x / scale, r.y / scale, r.width / scale, r.height / scale);
                Color tint = b == LocalInput.Btn.Turbo ? UiKit.Orange : b == LocalInput.Btn.Brake ? UiKit.Bad : b == LocalInput.Btn.Item ? UiKit.Gold : b == LocalInput.Btn.Gas ? UiKit.Good : UiKit.Cyan;
                string lab = LocalInput.Label(b), ico = null; bool dim = false; float fill = -1f;
                if (b == LocalInput.Btn.Item && me != null && me.Item.Value != 0) { bool roll = NM.ServerTime.Time < me.ItemAt.Value; int shown = roll ? 1 + (int)(Time.time * 14f) % 15 : me.Item.Value; lab = roll ? "..." : PowerUps.Name(me.Item.Value); ico = UiKit.ItemIcon(shown); tint = PowerUps.Col(shown); }
                if (b == LocalInput.Btn.Turbo && me != null) { fill = me.TurboLevel.Value; dim = me.TurboLocked.Value; }   // anillo con el turbo que queda; apagado mientras recarga
                UiKit.PadVisual(rr, lab, LocalInput.Pressed(b), tint, TouchLayout.Alpha, ico, fill, dim);
            }
            if ((sch == 0 || sch == 3) && LocalInput.StickActive)   // joystick flotante bajo el dedo
            {
                var o = LocalInput.StickVisualOrigin; var sp = LocalInput.StickVisualPos; Vector2 og = new Vector2(o.x, Screen.height - o.y) / scale, kp = new Vector2(sp.x, Screen.height - sp.y) / scale; Vector2 d = kp - og; if (d.magnitude > 70f) d = d.normalized * 70f;
                UiKit.Disc(og, 78f, new Color(1, 1, 1, .16f)); UiKit.Disc(og + d, 34f, new Color(.2f, .9f, 1f, .75f));
            }
        }
    }
}
