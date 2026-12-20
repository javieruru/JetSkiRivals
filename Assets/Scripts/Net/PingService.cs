using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace JetSkiRivals.Net
{
    /// <summary>Solo anfitrión: consulta el RTT del transporte por cada conexión remota 1 vez/s y publica la mediana. Reloj local, sin restar relojes de dispositivos distintos.</summary>
    public class PingService : MonoBehaviour
    {
        public readonly PingTracker Tracker = new PingTracker();
        /// <summary>Latencia artificial SOLO para pruebas de desarrollo (UnityTransport DebugSimulator). 0 = real.</summary>
        /// <summary>SIMULADO (solo pruebas de desarrollo): suma SimMs a la muestra entre SimStart y SimEnd s. No es latencia de red real.</summary>
        public static int SimMs; public static float SimStart, SimEnd = float.MaxValue;
        float next;

        void Update()
        {
            var nm = NetworkManager.Singleton; if (nm == null || !nm.IsServer) { Tracker.Clear(); return; }
            if (Time.realtimeSinceStartup < next) return; next = Time.realtimeSinceStartup + 1f;
            var utp = nm.NetworkConfig.NetworkTransport as UnityTransport; float now = Time.realtimeSinceStartup;
            foreach (var p in PlayerSki.Registry.All)
            {
                if (p == null || p.IsBot || p.OwnerClientId == NetworkManager.ServerClientId) continue;
                if (utp != null) { int rtt = (int)utp.GetCurrentRtt(p.OwnerClientId); if (rtt > 0) { if (SimMs > 0 && Time.time >= SimStart && Time.time <= SimEnd) rtt += SimMs; Tracker.AddSample(p.OwnerClientId, rtt, now); } }
                p.PingMs.Value = Tracker.TryGetPing(p.OwnerClientId, now, out int ms) ? ms : -1;
                p.PingHigh.Value = Tracker.IsHighPing(p.OwnerClientId);
            }
        }
        public void OnLeft(ulong id) => Tracker.Remove(id);
    }
}
