using System.Collections.Generic;
using UnityEngine;

namespace JetSkiRivals.Net
{
    public enum PingBand { None, Green, Yellow, Orange, Red }

    /// <summary>Mediana de las últimas 3 muestras RTT válidas por participante. Sin muestra en 5 s => dato vencido (no 0 ms).</summary>
    public class PingTracker
    {
        public static int GreenMax = 30, YellowMax = 60, OrangeMax = 100;
        public const float StaleSeconds = 5f;
        public const int HighPingStreakLimit = 3;

        class Entry { public readonly Queue<int> Samples = new Queue<int>(); public float LastSampleTime; public int HighStreak; }
        readonly Dictionary<ulong, Entry> entries = new Dictionary<ulong, Entry>();

        /// <param name="now">Tiempo monotónico local (Time.realtimeSinceStartup).</param>
        public void AddSample(ulong participantId, int rttMs, float now)
        {
            if (rttMs < 0) return; // inválida: no inventamos valores
            if (!entries.TryGetValue(participantId, out var e)) entries[participantId] = e = new Entry();
            e.Samples.Enqueue(rttMs);
            while (e.Samples.Count > 3) e.Samples.Dequeue();
            e.LastSampleTime = now;
            e.HighStreak = Median(e) > OrangeMax ? e.HighStreak + 1 : 0;
        }

        /// <summary>Devuelve false si no hay muestra válida reciente (mostrar «Midiendo…»/«—»).</summary>
        public bool TryGetPing(ulong participantId, float now, out int ms)
        {
            ms = 0;
            if (!entries.TryGetValue(participantId, out var e) || e.Samples.Count == 0) return false;
            if (now - e.LastSampleTime > StaleSeconds) { e.Samples.Clear(); e.HighStreak = 0; return false; }
            ms = Median(e); return true;
        }

        public bool IsHighPing(ulong id) => entries.TryGetValue(id, out var e) && e.HighStreak >= HighPingStreakLimit;
        public void Remove(ulong id) => entries.Remove(id);
        public void Clear() => entries.Clear();
        /// <summary>Al volver del segundo plano: esperar muestra nueva.</summary>
        public void InvalidateAll() { foreach (var e in entries.Values) { e.Samples.Clear(); e.HighStreak = 0; } }

        static int Median(Entry e)
        {
            var a = e.Samples.ToArray(); System.Array.Sort(a);
            return a[a.Length / 2];
        }

        public static PingBand BandFor(int ms) => ms <= GreenMax ? PingBand.Green : ms <= YellowMax ? PingBand.Yellow : ms <= OrangeMax ? PingBand.Orange : PingBand.Red;
        public static Color ColorFor(PingBand b) => b switch
        {
            PingBand.Green => new Color(.2f, .85f, .3f), PingBand.Yellow => new Color(.95f, .85f, .1f),
            PingBand.Orange => new Color(1f, .55f, .1f), PingBand.Red => new Color(.9f, .15f, .15f), _ => Color.gray
        };
    }
}
