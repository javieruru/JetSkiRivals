using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using JetSkiRivals.Bots;
using JetSkiRivals.Gameplay;
using JetSkiRivals.Inputs;
using JetSkiRivals.Meta;

namespace JetSkiRivals.Net
{
    /// <summary>Moto de cada participante (persona o bot). Cada plaza tiene un Slot estable, independiente de la conexión.</summary>
    [RequireComponent(typeof(JetSkiController))]
    public class PlayerSki : NetworkBehaviour
    {
        public static readonly Color[] Palette = { new Color(.07f, .60f, .66f), new Color(1f, .5f, .05f), new Color(.1f, .8f, .3f), new Color(.9f, .1f, .1f) };
        public static readonly string[] ColorNames = { "Turquesa", "Naranja", "Verde", "Rojo" };
        public const int PlatformPC = 0, PlatformPhone = 1, PlatformBot = 2;

        public NetworkVariable<FixedString64Bytes> Alias = new NetworkVariable<FixedString64Bytes>();
        public NetworkVariable<int> ColorIndex = new NetworkVariable<int>();
        public NetworkVariable<int> Platform = new NetworkVariable<int>();
        public NetworkVariable<bool> Ready = new NetworkVariable<bool>();
        public NetworkVariable<int> PingMs = new NetworkVariable<int>(-1);     // -1 = sin muestra válida (nunca 0 como sustituto)
        public NetworkVariable<bool> PingHigh = new NetworkVariable<bool>();
        public NetworkVariable<int> Difficulty = new NetworkVariable<int>();   // solo bots
        public NetworkVariable<int> Slot = new NetworkVariable<int>(-1);

        // --- carrera (el servidor decide; los clientes solo leen) ---
        public NetworkVariable<int> RaceGates = new NetworkVariable<int>();           // puertas de control pasadas (la meta cierra cada vuelta)
        public NetworkVariable<int> RaceRank = new NetworkVariable<int>();            // posición actual 1..4
        public NetworkVariable<float> FinishTime = new NetworkVariable<float>(-1f);   // s desde el «¡YA!»; -1 = sin terminar
        public NetworkVariable<float> BestLap = new NetworkVariable<float>(-1f);
        public NetworkVariable<double> LapStart = new NetworkVariable<double>();      // reloj del servidor al empezar la vuelta actual
        public NetworkVariable<float> TurboLevel = new NetworkVariable<float>(1f);
        public NetworkVariable<bool> TurboOn = new NetworkVariable<bool>();           // el turbo está encendido (efecto de llama)
        public NetworkVariable<bool> TurboLocked = new NetworkVariable<bool>();       // se acabó con el botón apretado: hay que soltarlo y volver a apretarlo
        public NetworkVariable<int> Look = new NetworkVariable<int>();                // aspecto del piloto (PilotLook)
        public NetworkVariable<int> Upg = new NetworkVariable<int>();                 // mejoras + cosméticos empaquetados (Profile.Pack)
        // --- modo power-ups ---
        public NetworkVariable<int> Item = new NetworkVariable<int>();                // objeto que tiene en la mano (Race.PowerUps), 0 = ninguno
        public NetworkVariable<double> ItemAt = new NetworkVariable<double>();        // reloj del servidor desde el que se puede usar (mientras tanto gira la ruleta)
        public NetworkVariable<bool> Shield = new NetworkVariable<bool>();            // escudo activo (burbuja)
        public NetworkVariable<bool> Stunned = new NetworkVariable<bool>();           // girando por un golpe
        [HideInInspector] public double shieldEnd, basicEnd;   // basicEnd: hasta cuándo juega sin las mejoras de la tienda (power-up BÁSICO)
        readonly int[] lvTmp = new int[Profile.NUpg];
        [HideInInspector] public int gatesServer, trackIdx; [HideInInspector] public bool finishedServer; [HideInInspector] public Vector3 prevRacePos;
        public float SpeedKmh; [HideInInspector] public float LocalThrottle; Vector3 lastPos; float nextTurboPub;
        /// <summary>Acelerador de esta moto si se conoce aquí (servidor o dueño); NaN en los demás (el sonido lo estima por la aceleración).</summary>
        public float ThrottleNow => IsServer ? ctl.cmd.throttle : (IsOwner && !IsBot ? LocalThrottle : float.NaN);
        public JetSkiController Ctl => ctl;
        public bool IsBot => Platform.Value == PlatformBot;
        public static bool AutoDrive, AutoPilot, AutoPerfect, AutoTurboHold; public static float AutoRespawnAt = -1f;   // solo pruebas: -autoperfect (turbo justo en el «¡YA!»), -autorespawn <s>   // solo pruebas automáticas (-autodrive / -autopilot: el anfitrión se conduce con la IA)
        [HideInInspector] public bool skipArrival;
        /// <summary>Práctica / carrera sola: las motos aparecen directo en su puesto de la parrilla (sin pasar por el muelle). Lo fija LanLobby.</summary>
        public static bool GridSpawn;

        /// <summary>Servidor: cuándo cruzó la meta (reloj del servidor). Después la moto frena sola y la carrera termina enseguida si ya llegaron todas las personas.</summary>
        [HideInInspector] public double finishedAtServer;
        int finIdx = -1; double lastRespawnAt = -99, turboEdgeAt = -99; bool prevTurboCmd, perfectChecked = true;
        JetSkiController ctl; Renderer[] rends; TextMesh label; float nextSend;
        bool arriving; float arriveDeadline;

        void Awake() { ctl = GetComponent<JetSkiController>(); }

        public static Vector3 SlotPos(int i) => new Vector3(-6f + i * 4f, 0.4f, -2f);

        public override void OnNetworkSpawn()
        {
            rends = GetComponentsInChildren<Renderer>();
            var go = new GameObject("Etiqueta"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0, 2.3f, 0);
            label = go.AddComponent<TextMesh>(); label.anchor = TextAnchor.MiddleCenter; label.characterSize = .035f; label.fontSize = 100; label.color = Color.white;
            Registry.Add(this); lastPos = transform.position;
            ColorIndex.OnValueChanged += (_, __) => ApplyColor(); Upg.OnValueChanged += (_, __) => ApplyColor(); Look.OnValueChanged += (_, __) => ApplyColor(); ApplyColor();
            var rb = GetComponent<Rigidbody>(); rb.useGravity = false;
            if (IsOwner && !IsBot && NetworkManager.Singleton.LocalClientId == OwnerClientId) { var cam = Camera.main?.GetComponent<FollowCamera>(); if (cam) cam.target = transform; }
            if (IsServer)
            {
                bool[] used = new bool[NetProtocol.MaxSlots]; foreach (var o in Registry.All) if (o.Slot.Value >= 0 && o.Slot.Value < used.Length) used[o.Slot.Value] = true;
                int s = 0; while (s < used.Length - 1 && used[s]) s++; Slot.Value = s;
                var target = SlotPos(s);
                var phase = RoomState.Instance ? RoomState.Instance.Phase.Value : 0;
                bool arrive = !skipArrival && phase == 0 && OwnerClientId != NetworkManager.ServerClientId || (!skipArrival && IsBot && phase == 0);
                Vector3 pos = target; Quaternion rot = Quaternion.identity;
                if (GridSpawn && phase == 0) { Race.TrackData.GridSlot(Mathf.Clamp(s, 0, NetProtocol.MaxSlots - 1), out pos, out rot); arrive = false; }
                if (arrive) { pos = target + new Vector3(14f, 0, -38f); rot = Quaternion.LookRotation((target - pos).normalized); arriving = true; arriveDeadline = Time.time + 9f; }
                transform.SetPositionAndRotation(pos, rot); rb.position = pos; rb.rotation = rot;
                if (AutoPilot && !IsBot && OwnerClientId == NetworkManager.ServerClientId) { var ap = gameObject.AddComponent<BotBrain>(); ap.profile = BotProfile.For(BotDifficulty.Dificil); ap.seed = 4242; }
                if (IsBot) { var br = gameObject.AddComponent<BotBrain>(); br.profile = BotProfile.For((BotDifficulty)Difficulty.Value); br.seed = s * 7919; }
            }
        }
        public override void OnNetworkDespawn() { if (IsServer) RaceManager.Instance?.OnSkiGone(this); Registry.Remove(this); }

        int loggedLook = -1;
        void ApplyColor()
        {
            int ci = Mathf.Clamp(ColorIndex.Value, 0, 3); var sv = GetComponentInChildren<SkiVisual>();
            int fl = Profile.UnpackFlame(Upg.Value), vs = Profile.UnpackVest(Upg.Value);
            if (sv != null) { sv.Apply(ci); sv.ApplyVest(Profile.VestCol[vs]); sv.ApplyLook(Look.Value); }
            if (loggedLook != Look.Value) { loggedLook = Look.Value; Debug.Log($"[JSR] PILOTO-LOOK {Alias.Value} look={Look.Value} ({(IsServer ? "servidor" : "cliente")})"); }
            var fx = GetComponent<SkiFx>(); if (fx != null) { fx.SetFlameColor(Profile.FlameCol[fl]); fx.SetWakeColor(Profile.WakeCol[Profile.UnpackWake(Upg.Value)]); }
        }

        void Update()
        {
            if (label)
            {
                string icon = Platform.Value == PlatformPC ? "[PC]" : Platform.Value == PlatformPhone ? "[CEL]" : "";
                string crown = !IsBot && OwnerClientId == NetworkManager.ServerClientId ? "♛ " : "";
                label.text = $"{crown}{Alias.Value} {icon}{(Ready.Value ? " ✔ Listo" : "")}";
                if (Camera.main) label.transform.rotation = Camera.main.transform.rotation;
                bool mine = IsOwner && !IsBot && NetworkManager.Singleton.LocalClientId == OwnerClientId;
                var mr = label.GetComponent<MeshRenderer>(); if (mr) mr.enabled = !mine && (World.Settings.ShowNames || RoomState.Instance == null || RoomState.Instance.Phase.Value == 0);   // mi propio cartel no tapa la pantalla; en carrera los nombres se pueden apagar en Ajustes
            }
            if (Time.deltaTime > 0) { float v = (transform.position - lastPos).magnitude / Time.deltaTime * 3.6f; SpeedKmh = Mathf.Lerp(SpeedKmh, v > 260f ? SpeedKmh : v, 0.15f); lastPos = transform.position; }
            if (IsServer && Time.time >= nextTurboPub) { nextTurboPub = Time.time + 0.2f; if (Mathf.Abs(TurboLevel.Value - ctl.turboEnergy) > 0.01f) TurboLevel.Value = ctl.turboEnergy; }
            if (IsServer)
            {
                bool flame = ctl.turboActive || ctl.Boosting; if (TurboOn.Value != flame) TurboOn.Value = flame;
                if (Stunned.Value != ctl.Stunned) Stunned.Value = ctl.Stunned;
                if (Shield.Value && NetworkManager.ServerTime.Time > shieldEnd) Shield.Value = false;
                if (TurboLocked.Value != ctl.turboLocked) TurboLocked.Value = ctl.turboLocked;
                bool on = RoomState.Instance == null || RoomState.Instance.UpgradesOn.Value;
                if (!on || NetworkManager.ServerTime.Time < basicEnd) System.Array.Clear(lvTmp, 0, lvTmp.Length); else Profile.UnpackLv(Upg.Value, lvTmp);
                if (!ctl.SameLevels(lvTmp)) ctl.SetLevels(lvTmp);
            }
            if (IsServer && finishedServer && !IsBot && !(AutoPilot && OwnerClientId == NetworkManager.ServerClientId)) ctl.cmd = FinishCmd();   // ya llegó: frena y se queda en la pista sin que tengas que hacer nada
            if (IsServer && !IsBot && !perfectChecked && RoomState.Instance != null && (RoomState.Instance.Phase.Value == 1 || RoomState.Instance.Phase.Value == 2) && NetworkManager.ServerTime.Time > RoomState.Instance.GoTime.Value + .3)
            {
                // ARRANQUE PERFECTO: apretar el turbo (soltado antes) justo en el «¡YA!» da un empujón extra
                perfectChecked = true; double dtGo = turboEdgeAt - RoomState.Instance.GoTime.Value;
                if (dtGo > -.5 && dtGo < .3) { ctl.PadBoost(1.6f); PerfectStartRpc(); Debug.Log($"[JSR] ARRANQUE PERFECTO {Alias.Value}"); }
            }
            if (IsServer && arriving) ArriveUpdate();
            if (!IsOwner || IsBot || (AutoPilot && IsServer)) return;
            var cmd = AutoPilot ? AutoCmd() : LocalInput.Read();
            if (AutoDrive) cmd = new JetSkiController.Cmd { throttle = 1, steer = 0.3f };
            var rsNow = RoomState.Instance; if (rsNow != null && rsNow.Phase.Value == 2 && FinishTime.Value < 0f) { Profile.NoteSpeed(SpeedKmh); if (cmd.turbo && TurboOn.Value) Profile.AddTurboTime(Time.deltaTime); }   // logros: velocidad máxima y tiempo de turbo
            LocalThrottle = cmd.throttle; LocalInput.ConsumeRam();   // sin embestidas en carrera
            if (LocalInput.ConsumeRespawn() || (AutoRespawnAt > 0 && Time.time > AutoRespawnAt)) { AutoRespawnAt = -1f; RespawnServerRpc(); }   // R / Y / botón A PISTA
            if (LocalInput.ConsumeUse() && Item.Value != 0) UseItemServerRpc();   // usar el objeto (Espacio / E / botón OBJETO)
            if (Time.unscaledTime >= nextSend) { nextSend = Time.unscaledTime + 1f / 30f; SendCmdServerRpc(cmd.throttle, cmd.steer, cmd.turbo); }
        }

        int autoIdx = -1;
        /// <summary>Solo pruebas (-autopilot en un cliente): sigue el circuito sin intervención humana.</summary>
        JetSkiController.Cmd AutoCmd()
        {
            var rs = RoomState.Instance; if (rs == null || !rs.CanDrive || rs.Phase.Value == 3) return default;
            autoIdx = autoIdx < 0 ? Race.TrackData.NearestGlobal(transform.position) : Race.TrackData.Nearest(transform.position, autoIdx, 40);
            var to = Race.TrackData.Pts[Race.TrackData.Ahead(autoIdx, 16f)] - transform.position; to.y = 0;
            return new JetSkiController.Cmd { throttle = .92f, steer = Mathf.Clamp(Vector3.SignedAngle(transform.forward, to, Vector3.up) / 30f, -1, 1), turbo = AutoPerfect && NetworkManager.ServerTime.Time < rs.GoTime.Value + 1.5 };
        }

        /// <summary>Llegada navegando al amarre y frenada (el servidor conduce con las mismas órdenes).</summary>
        void ArriveUpdate()
        {
            var target = SlotPos(Slot.Value); var to = target - transform.position; to.y = 0; float d = to.magnitude;
            var rb = GetComponent<Rigidbody>(); float speed = Vector3.Dot(rb.linearVelocity, transform.forward);
            if (d < 2.2f || Time.time > arriveDeadline)
            {
                arriving = false; ctl.cmd = default; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                transform.SetPositionAndRotation(target, Quaternion.identity); rb.position = target; rb.rotation = Quaternion.identity; return;
            }
            float ang = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            float desired = Mathf.Clamp(d * .7f, 3f, 14f);
            ctl.cmd = new JetSkiController.Cmd { steer = Mathf.Clamp(ang / 25f, -1, 1), throttle = speed < desired ? 1 : (speed > desired + 2 ? -.6f : 0) };
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        void SendCmdServerRpc(float throttle, float steer, bool turbo)
        {
            if (turbo && !prevTurboCmd) turboEdgeAt = NetworkManager.ServerTime.Time; prevTurboCmd = turbo;   // cuándo se apretó el turbo (arranque perfecto)
            if (arriving || finishedServer) return;   // llegando al amarre o ya en meta: manda el servidor
            if (!RoomState.Instance || !RoomState.Instance.CanDrive) { ctl.cmd = default; return; }
            ctl.cmd = new JetSkiController.Cmd { throttle = Mathf.Clamp(throttle, -1, 1), steer = Mathf.Clamp(steer, -1, 1), turbo = turbo };
        }

        /// <summary>Después de la meta: sigue la pista despacio y frena hasta quedar quieta (el jugador no tiene que hacer nada).</summary>
        JetSkiController.Cmd FinishCmd()
        {
            var rb = GetComponent<Rigidbody>(); var P = Race.TrackData.Pts;
            finIdx = finIdx < 0 ? Race.TrackData.NearestGlobal(transform.position) : Race.TrackData.Nearest(transform.position, finIdx, 40);
            var to = P[Race.TrackData.Ahead(finIdx, 14f)] - transform.position; to.y = 0;
            float v = Vector3.Dot(rb.linearVelocity, transform.forward), t = (float)(NetworkManager.ServerTime.Time - finishedAtServer);
            return new JetSkiController.Cmd { throttle = t < 1.2f ? .4f : v > 4f ? -.6f : 0f, steer = Mathf.Clamp(Vector3.SignedAngle(transform.forward, to, Vector3.up) / 30f, -1, 1) };
        }

        /// <summary>Un power-up te afecta (cegado, sordo, sin mejoras, mareado, anclado): solo lo ve y lo oye el dueño de la moto.</summary>
        [Rpc(SendTo.Owner)] public void DebuffRpc(int kind, float secs) { if (IsBot) return; PowerUpManager.ClientDebuff(kind, secs); }
        /// <summary>Estadísticas para el dueño: 0 usó un objeto · 1 golpeó a un rival · 2 monedas de una bolsa (n).</summary>
        [Rpc(SendTo.Owner)] public void StatRpc(int kind, int n)
        {
            if (IsBot) return;
            if (kind == 0) Profile.AddItemUsed(); else if (kind == 1) Profile.AddHit();
            else if (kind == 2) { World.TrackFeaturesView.Collected += n; World.TrackFeaturesView.Banner($"¡BOLSA DE MONEDAS!  +{n}", Race.PowerUps.Col(12), 1.6f); World.GameAudio.PlayCoin(); }
        }

        [Rpc(SendTo.Owner)] void PerfectStartRpc() { if (IsBot) return; Profile.AddPerfect(); World.TrackFeaturesView.Banner("¡ARRANQUE PERFECTO!", new Color(1f, .85f, .2f), 2.2f); }

        /// <summary>«A pista» (R / Y / botón): te devuelve al centro de la pista mirando hacia adelante si te quedaste trabado. Cada 5 s como mucho; el turbo no se recarga.</summary>
        [Rpc(SendTo.Server)]
        void RespawnServerRpc()
        {
            var rs = RoomState.Instance; double now = NetworkManager.ServerTime.Time;
            if (rs == null || rs.Phase.Value != 2 || !rs.CanDrive || finishedServer || now - lastRespawnAt < 5.0) return;
            lastRespawnAt = now; var P = Race.TrackData.Pts; int i = Race.TrackData.Nearest(transform.position, trackIdx, 60);
            var pos = P[i]; pos.y = 0.4f; var fw = P[Race.TrackData.Ahead(i, 8f)] - P[i]; fw.y = 0; if (fw.sqrMagnitude < .01f) fw = Vector3.forward;
            float te = ctl.turboEnergy; ServerPlaceAt(pos, Quaternion.LookRotation(fw.normalized)); ctl.turboEnergy = te; ctl.ClearEffects();
            Debug.Log($"[JSR] A PISTA {Alias.Value}");
        }

        /// <summary>Servidor: vuelve a su amarre sin conexión nueva (revancha / volver al muelle).</summary>
        public void ServerResetToSlot()
        {
            var pos = SlotPos(Slot.Value); var rb = GetComponent<Rigidbody>();
            ctl.cmd = default; ctl.turboEnergy = 1f; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; arriving = false;
            transform.SetPositionAndRotation(pos, Quaternion.identity); rb.position = pos; rb.rotation = Quaternion.identity;
            GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(pos, Quaternion.identity, transform.localScale);
        }
        public void ServerResetRace()
        {
            gatesServer = 0; finishedServer = false; RaceGates.Value = 0; RaceRank.Value = 0; FinishTime.Value = -1f; BestLap.Value = -1f; TurboLevel.Value = 1f; ctl.turboEnergy = 1f;
            Item.Value = 0; Shield.Value = false; Stunned.Value = false; shieldEnd = 0; basicEnd = 0; TurboLocked.Value = false; ctl.ClearEffects();
            finIdx = -1; finishedAtServer = 0; perfectChecked = false; turboEdgeAt = -99; var rs = RoomState.Instance; LapStart.Value = rs ? rs.GoTime.Value : 0; prevRacePos = transform.position; trackIdx = Race.TrackData.NearestGlobal(transform.position);
        }

        /// <summary>Servidor: coloca la moto en su puesto de la parrilla (sin conexión nueva).</summary>
        public void ServerPlaceAt(Vector3 pos, Quaternion rot)
        {
            var rb = GetComponent<Rigidbody>(); ctl.cmd = default; ctl.turboEnergy = 1f; arriving = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(pos, rot); rb.position = pos; rb.rotation = rot; prevRacePos = pos; trackIdx = Race.TrackData.NearestGlobal(pos);
            GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(pos, rot, transform.localScale);
        }

        [Rpc(SendTo.Server)] void UseItemServerRpc() { PowerUpManager.Instance?.ServerUse(this); }
        [Rpc(SendTo.Server)] public void SetReadyServerRpc(bool ready) { Ready.Value = ready; }
        [Rpc(SendTo.Server)] public void SetColorServerRpc(int idx)
        {
            idx = Mathf.Clamp(idx, 0, 3);
            foreach (var o in Registry.All) if (o != this && o.ColorIndex.Value == idx) return;   // color ya usado: no hay duplicados
            ColorIndex.Value = idx;
        }

        public static class Registry
        {
            public static readonly System.Collections.Generic.List<PlayerSki> All = new System.Collections.Generic.List<PlayerSki>();
            public static void Add(PlayerSki p) { All.RemoveAll(x => x == null); if (!All.Contains(p)) All.Add(p); }
            public static void Remove(PlayerSki p) { All.Remove(p); }
            public static int Humans() { int n = 0; foreach (var p in All) if (p != null && !p.IsBot) n++; return n; }
            public static int Bots() { int n = 0; foreach (var p in All) if (p != null && p.IsBot) n++; return n; }
        }
    }
}
