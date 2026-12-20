using UnityEngine;
using JetSkiRivals.Net;
using JetSkiRivals.Race;

namespace JetSkiRivals.World
{
    /// <summary>Muestra el circuito elegido: la escena trae el decorado de todos (boyas, puertas, rampas, islas…) y aquí se activa solo el que toca.
    /// Con una sala en marcha manda el circuito de la sala (lo fija el anfitrión); en el menú, la elección local.</summary>
    public class CircuitSwitch : MonoBehaviour
    {
        public GameObject[] roots;
        public static int Preview;                       // elección local (menú)
        static CircuitSwitch inst; int shown = -1;

        void Awake() { inst = this; Apply(Mathf.Clamp(Preview, 0, TrackData.CircuitCount - 1)); }
        void OnDestroy() { if (inst == this) inst = null; }

        void Update()
        {
            var rs = RoomState.Instance; int want = rs != null && rs.IsSpawned ? rs.Circuit.Value : Preview;
            if (want != shown) Apply(want);
        }

        /// <summary>Cambia ya mismo (el anfitrión lo necesita antes de poner las motos en la parrilla).</summary>
        public static void ApplyNow(int id) { if (inst != null) inst.Apply(id); else TrackData.Select(id); }

        void Apply(int id)
        {
            id = Mathf.Clamp(id, 0, TrackData.CircuitCount - 1); TrackData.Select(id);
            if (roots != null) for (int i = 0; i < roots.Length; i++) if (roots[i] != null) roots[i].SetActive(i == id);
            shown = id; Debug.Log($"[JSR] CIRCUITO {TrackData.Names[id]} ({TrackData.Length:F0} m, {TrackData.GateCount} puertas)");
        }
    }
}
