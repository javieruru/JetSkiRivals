#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace JetSkiRivals.Net
{
    public static class PingTrackerTests
    {
        [MenuItem("JetSkiRivals/Probar PingTracker")]
        public static void Run()
        {
            var t = new PingTracker();
            Debug.Assert(!t.TryGetPing(1, 0, out _), "sin muestra no debe dar 0 ms");
            t.AddSample(1, 20, 0); t.AddSample(1, 200, 1); t.AddSample(1, 40, 2);
            t.TryGetPing(1, 2, out int m); Debug.Assert(m == 40, "mediana 3");
            Debug.Assert(!t.TryGetPing(1, 8, out _), "vencido a 5 s");
            Debug.Assert(PingTracker.BandFor(30) == PingBand.Green && PingTracker.BandFor(31) == PingBand.Yellow && PingTracker.BandFor(101) == PingBand.Red, "bandas");
            for (int i = 0; i < 3; i++) t.AddSample(2, 150, i);
            Debug.Assert(t.IsHighPing(2), "ping alto");
            Debug.Log("PingTracker: pruebas OK");
        }
    }
}
#endif
