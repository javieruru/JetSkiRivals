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
        public NetworkVariable<int> Look = new NetworkVariable<int>();                // aspecto del piloto (PilotLook)
        public NetworkVariable<int> Upg = new NetworkVariable<int>();                 // mejoras + cosméticos empaquetados (Profile.Pack)
        // --- modo power-ups ---
        public NetworkVariable<int> Item = new NetworkVariable<int>();                // objeto que tiene en la mano (Race.PowerUps), 0 = ninguno
        public NetworkVariable<double> ItemAt = new NetworkVariable<double>();        // reloj del servidor desde el que se puede usar (mientras tanto gira la ruleta)
        public NetworkVariable<bool> Shield = new NetworkVariable<bool>();            // escudo activo (burbuja)
        public NetworkVariable<bool> Stunned = new NetworkVariable<bool>();           // girando por un golpe
        [HideInInspector] public double shieldEnd;
        [HideInInspector] public int gatesServer, trackIdx; [HideInInspector] public bool finishedServer; [HideInInspector] public Vector3 prevRacePos;
        public float SpeedKmh; [HideInInspector] public float LocalThrottle; Vector3 lastPos; float nextTurboPub;
        /// <summary>Acelerador de esta moto si se conoce aquí (servidor o dueño); NaN en los demás (el sonido lo estima por la aceleración).</summary>
        public float ThrottleNow => IsServer ? ctl.cmd.throttle : (IsOwner && !IsBot ? LocalThrottle : float.NaN);
        public JetSkiController Ctl => ctl;
        public bool IsBot => Platform.Value == PlatformBot;
        public static bool AutoDrive, AutoPilot;   // solo pruebas automáticas (-autodrive / -autopilot: el anfitrión se conduce con la IA)
        [HideInInspector] public bool skipArrival;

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
            Profile.Unpack(Upg.Value, out _, out _, out _, out _, out int fl, out int vs);
            if (sv != null) { sv.Apply(ci); sv.ApplyVest(Profile.VestCol[vs]); sv.ApplyLook(Look.Value); }
            if (loggedLook != Look.Value) { loggedLook = Look.Value; Debug.Log($"[JSR] PILOTO-LOOK {Alias.Value} look={Look.Value} ({(IsServer ? "servidor" : "cliente")})"); }
            var fx = GetComponent<SkiFx>(); if (fx != null) fx.SetFlameColor(Profile.FlameCol[fl]);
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
                var mr = label.GetComponent<MeshRenderer>(); if (mr) mr.enabled = !mine;   // mi propio cartel no tapa la pantalla
            }
            if (Time.deltaTime > 0) { float v = (transform.position - lastPos).magnitude / Time.deltaTime * 3.6f; SpeedKmh = Mathf.Lerp(SpeedKmh, v > 260f ? SpeedKmh : v, 0.15f); lastPos = transform.position; }
            if (IsServer && Time.time >= nextTurboPub) { nextTurboPub = Time.time + 0.2f; if (Mathf.Abs(TurboLevel.Value - ctl.turboEnergy) > 0.01f) TurboLevel.Value = ctl.turboEnergy; }
            if (IsServer)
            {
                bool flame = ctl.turboActive || ctl.Boosting; if (TurboOn.Value != flame) TurboOn.Value = flame;
                if (Stunned.Value != ctl.Stunned) Stunned.Value = ctl.Stunned;
                if (Shield.Value && NetworkManager.ServerTime.Time > shieldEnd) Shield.Value = false;
                Profile.Unpack(Upg.Value, out int e, out int td, out int tr, out int h, out _, out _);
                bool on = RoomState.Instance == null || RoomState.Instance.UpgradesOn.Value;
                if (!on) { e = td = tr = h = 0; }
                if (ctl.lvEngine != e || ctl.lvTurboDur != td || ctl.lvTurboRec != tr || ctl.lvHandling != h) ctl.SetLevels(e, td, tr, h);
            }
            if (IsServer && arriving) ArriveUpdate();
            if (!IsOwner || IsBot || (AutoPilot && IsServer)) return;
            var cmd = AutoPilot ? AutoCmd() : LocalInput.Read();
            if (AutoDrive) cmd = new JetSkiController.Cmd { throttle = 1, steer = 0.3f };
            LocalThrottle = cmd.throttle; LocalInput.ConsumeRam();   // sin embestidas en carrera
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
            return new JetSkiController.Cmd { throttle = .92f, steer = Mathf.Clamp(Vector3.SignedAngle(transform.forward, to, Vector3.up) / 30f, -1, 1) };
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
            if (arriving) return;
            if (!RoomState.Instance || !RoomState.Instance.CanDrive) { ctl.cmd = default; return; }
            ctl.cmd = new JetSkiController.Cmd { throttle = Mathf.Clamp(throttle, -1, 1), steer = Mathf.Clamp(steer, -1, 1), turbo = turbo };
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
            Item.Value = 0; Shield.Value = false; Stunned.Value = false; shieldEnd = 0; ctl.ClearEffects();
            var rs = RoomState.Instance; LapStart.Value = rs ? rs.GoTime.Value : 0; prevRacePos = transform.position; trackIdx = Race.TrackData.NearestGlobal(transform.position);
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
