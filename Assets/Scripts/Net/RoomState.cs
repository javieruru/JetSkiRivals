using Unity.Netcode;
using UnityEngine;

namespace JetSkiRivals.Net
{
    /// <summary>Estado de sala sincronizado: 0 muelle, 1 cuenta regresiva (reloj del anfitrión), 2 carrera, 3 podio. Laps = vueltas del circuito.</summary>
    public class RoomState : NetworkBehaviour
    {
        public static RoomState Instance;
        public NetworkVariable<int> Phase = new NetworkVariable<int>();
        public NetworkVariable<double> GoTime = new NetworkVariable<double>();          // ServerTime del "¡YA!"
        public NetworkVariable<int> Laps = new NetworkVariable<int>(3);
        public NetworkVariable<int> TimeOfDay = new NetworkVariable<int>(2);      // 0 mañana, 1 día, 2 atardecer, 3 noche (lo elige el anfitrión)
        public NetworkVariable<bool> UpgradesOn = new NetworkVariable<bool>(true);   // mejoras de la tienda activas en esta sala
        public NetworkVariable<int> Circuit = new NetworkVariable<int>(0);        // 0 Caribe, 1 Manglar, 2 Laguna, 3 Arrecife (lo elige el anfitrión en el muelle)
        public NetworkVariable<int> Mode = new NetworkVariable<int>(0);              // 0 NORMAL · 1 TURBO (las cajas llenan el turbo) · 2 POWER-UPS (cajas con objetos)
        public NetworkVariable<int> ItemMask = new NetworkVariable<int>(JetSkiRivals.Race.PowerUps.AllMask);   // qué power-ups están prendidos en el modo 2 (bit id-1)
        public bool BoxesOn => Mode.Value != 0; public bool HandItems => Mode.Value == 2;
        public bool CanDrive => Phase.Value == 2 || (Phase.Value == 1 && NetworkManager.ServerTime.Time >= GoTime.Value);

        public static string Notice = ""; public static float NoticeUntil;
        [Rpc(SendTo.ClientsAndHost)] public void NoticeRpc(string msg) { Notice = msg; UnityEngine.Debug.Log("[JSR] AVISO " + msg); NoticeUntil = Time.realtimeSinceStartup + 4f; }
        void Awake() { Instance = this; }
        public override void OnNetworkSpawn()
        {
            Instance = this;
            // la sala es un objeto de la escena: sus variables sobreviven a una partida anterior (saliste en plena carrera o desde el podio). Se limpia al abrir la nueva sala
            if (IsServer) { if (Phase.Value != 0) UnityEngine.Debug.Log($"[JSR] SALA con estado de la partida anterior (fase {Phase.Value}): se reinicia"); CancelInvoke(); Phase.Value = 0; GoTime.Value = 0; }
            if (IsServer) Circuit.Value = Mathf.Clamp(World.CircuitSwitch.Preview, 0, JetSkiRivals.Race.TrackData.CircuitCount - 1);   // el circuito elegido en el menú ya es el de la sala (sin pasar por Caribe)
        }

        public string Countdown()
        {
            if (Phase.Value != 1 && Phase.Value != 2) return "";
            double left = GoTime.Value - NetworkManager.ServerTime.Time;
            if (left > 0) return Mathf.CeilToInt((float)left).ToString();
            return NetworkManager.ServerTime.Time - GoTime.Value < 1.0 ? "¡YA!" : "";
        }

        /// <summary>Cambia el circuito de la sala (solo el anfitrión, con las motos en el muelle o entre carreras). Se aplica de inmediato aquí; los clientes lo siguen por la variable.</summary>
        public void ServerSetCircuit(int id)
        {
            if (!IsServer) return; id = Mathf.Clamp(id, 0, JetSkiRivals.Race.TrackData.CircuitCount - 1);
            Circuit.Value = id; World.CircuitSwitch.ApplyNow(id);
        }

        public void ServerStart()
        {
            if (!IsServer || Phase.Value != 0) return;
            BeginRound();
        }

        /// <summary>Revancha: mismos jugadores, colores, bots y dificultad; sin reconectar.</summary>
        public void ServerRematch()
        {
            if (!IsServer || Phase.Value != 3) return;
            foreach (var p in PlayerSki.Registry.All) if (p != null) p.Ready.Value = false;
            BeginRound();
        }

        void BeginRound()
        {
            var rm = RaceManager.Instance; GoTime.Value = NetworkManager.ServerTime.Time + 3.99;
            if (rm != null) { rm.ResetRound(); rm.PlaceOnGrid(); }   // a la parrilla, tras la línea de salida
            Phase.Value = 1;
            CancelInvoke(nameof(Promote)); Invoke(nameof(Promote), 4.2f);
        }
        void Promote() { if (IsServer && Phase.Value == 1) Phase.Value = 2; }

        public void ServerBackToPier()
        {
            if (!IsServer) return; CancelInvoke(); Phase.Value = 0;
            RaceManager.Instance?.ResetRound();
            foreach (var p in PlayerSki.Registry.All) if (p != null) { p.Ready.Value = false; p.ServerResetToSlot(); }
        }
    }
}
