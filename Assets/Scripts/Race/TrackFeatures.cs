using System.Collections.Generic;
using UnityEngine;

namespace JetSkiRivals.Race
{
    /// <summary>Marca los colchones invisibles de las rampas (barandas y pared del borde): los bots no los esquivan como si fueran obstáculos.</summary>
    public class RampSolid : MonoBehaviour { }

    /// <summary>Rampas, plataformas de impulso, monedas y barriles del circuito. Todo sale de TrackData con cuentas deterministas:
    /// el anfitrión (física), los clientes (monedas y sonidos), los bots y el constructor de escena obtienen exactamente lo mismo.</summary>
    public static class TrackFeatures
    {
        public struct Zone { public Vector3 c, f, r; public float len, wid, h; public int idx; }

        public const float RampLen = 14f, RampWid = 12f, RampH = 2.5f, RampEase = .2f;   // la rampa sube suave y luego en línea recta hasta el borde
        public const float PadLen = 12f, PadWid = 11f;
        public const float CoinRadius = 3f, CoinDy = 2.3f;
        public const float BoostSecs = 1.5f;

        public static Zone[] Ramps, Pads; public static Vector3[] Coins; public static int[] CoinValue; public static Vector3[] Barrels;
        static bool built;
        /// <summary>Largo de referencia del Caribe: las posiciones de los extras de los demás circuitos se reparten con la misma proporción.</summary>
        const float RefLength = 839f;
        public static void Reset() { built = false; }

        public static void Build()
        {
            if (built) return; built = true; TrackData.Build();
            float k = TrackData.Length / RefLength, span = TrackData.Current == 0 ? 1f : 1.9f;   // en los otros circuitos se busca la recta en una ventana más ancha
            var taken = new List<float>(); var rampArcs = new List<float>(); var padArcs = new List<float>();
            // rampas: tramos rectos largos (ataque + salto + aterrizaje)
            foreach (float s in new[] { 170f, 440f, 700f }) { float a = Straight(s * k, 40f * span, 16f, 40f, taken, 40f, 14f); rampArcs.Add(a); taken.Add(a); }
            // plataformas de impulso: una justo después de la salida, una justo antes de la 2.ª rampa (salto largo) y dos más en rectas
            float p0 = Straight(80f * k, 25f * span, 6f, 24f, taken, 32f, 10f); padArcs.Add(p0); taken.Add(p0);
            padArcs.Add(rampArcs[1] - 38f); taken.Add(rampArcs[1] - 38f);
            foreach (float s in new[] { 590f, 790f }) { float a = Straight(s * k, 30f * span, 6f, 24f, taken, 32f, 10f); padArcs.Add(a); taken.Add(a); }

            Ramps = new Zone[rampArcs.Count]; for (int i = 0; i < Ramps.Length; i++) Ramps[i] = MakeZone(rampArcs[i], 0f, RampLen, RampWid, RampH);
            Pads = new Zone[padArcs.Count]; for (int i = 0; i < Pads.Length; i++) Pads[i] = MakeZone(padArcs[i], 0f, PadLen, PadWid, 0f);

            var coins = new List<Vector3>(); var vals = new List<int>();
            // estelas de monedas por la pista (con un leve zigzag)
            int tr = 0; foreach (float s0r in new[] { 118f, 238f, 335f, 508f, 628f, 748f })
            {
                float s0 = s0r * k;
                for (int kk = 0; kk < 6; kk++)
                {
                    float s = s0 + kk * 6.5f; var z = MakeZone(s, Mathf.Sin(kk * .95f + tr * 1.7f) * 4f, 0, 0, 0);
                    var p = z.c; p.y = 1.05f; if (InsideAny(p, 5f)) continue; coins.Add(p); vals.Add(1);
                }
                tr++;
            }
            // monedas en el aire, siguiendo la trayectoria del salto de cada rampa
            foreach (var q in Ramps)
            {
                Vector3 lip = q.c + q.f * (q.len * .5f);
                foreach (var (d, y) in new[] { (6f, 3.7f), (12f, 3.9f), (18f, 3.3f) }) { var p = lip + q.f * d; p.y = y; coins.Add(p); vals.Add(2); }
            }
            Coins = coins.ToArray(); CoinValue = vals.ToArray();

            // barriles flotantes en grupos de tres hacia un lado de la pista
            var bar = new List<Vector3>(); int side = 1;
            foreach (float s0r in new[] { 208f, 520f, 652f })
            {
                float s = s0r * k; for (int guard = 0; guard < 8; guard++) { var z0 = MakeZone(s, 0, 0, 0, 0); if (!InsideAny(z0.c, 22f)) break; s += 14f; }
                float[] da = { 0f, 3.4f, 6.3f }, off = { 9.5f, 12.2f, 9.0f };
                for (int j = 0; j < 3; j++) bar.Add(MakeZone(s + da[j], off[j] * side, 0, 0, 0).c);
                side = -side;
            }
            Barrels = bar.ToArray();
        }

        // ---------- geometría de la pista ----------
        static int IdxAtArc(float s)
        {
            float L = TrackData.Length; s = ((s % L) + L) % L; var cum = TrackData.Cum; int lo = 0, hi = TrackData.Pts.Length - 1;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (cum[mid] <= s) lo = mid; else hi = mid - 1; }
            return lo;
        }

        /// <summary>Punto de la pista a «arc» metros de la meta, desplazado «lateral» m a la derecha de la línea central.</summary>
        public static Vector3 PointAt(float arc, float lateral) { TrackData.Build(); return MakeZone(arc, lateral, 0, 0, 0).c; }

        static Zone MakeZone(float arc, float lateral, float len, float wid, float h)
        {
            int i = IdxAtArc(arc); var f = TrackData.Tan[i]; f.y = 0; f.Normalize(); var r = new Vector3(f.z, 0, -f.x);
            return new Zone { c = TrackData.Pts[i] + r * lateral, f = f, r = r, len = len, wid = wid, h = h, idx = i };
        }

        /// <summary>El tramo más recto cerca de «s0» (ventana desde «behind» m antes hasta «ahead» m después), separado de lo ya colocado.</summary>
        static float Straight(float s0, float span, float behind, float ahead, List<float> taken, float sep, float gateClear)
        {
            float best = s0, bestScore = float.MaxValue;
            for (float s = s0 - span; s <= s0 + span + .01f; s += 3f)
            {
                bool ok = true; foreach (float t in taken) { float d = Mathf.Abs(s - t); d = Mathf.Min(d, TrackData.Length - d); if (d < sep) ok = false; }
                for (int g = 0; g < TrackData.GateCount; g++) { float d = Mathf.Abs(s - TrackData.Cum[g * TrackData.Samples]); d = Mathf.Min(d, TrackData.Length - d); if (d < gateClear) ok = false; }
                if (!ok || s < 30f || s > TrackData.Length - 60f) continue;
                int a = IdxAtArc(s - behind), m = IdxAtArc(s), b = IdxAtArc(s + ahead);
                float score = Mathf.Max(Ang(a, m), Ang(m, b), Ang(a, b)) + Mathf.Abs(s - s0) * .02f;
                if (score < bestScore) { bestScore = score; best = s; }
            }
            return best;
        }
        static float Ang(int a, int b) => Mathf.Abs(Vector3.SignedAngle(TrackData.Tan[a], TrackData.Tan[b], Vector3.up));

        static bool InsideAny(Vector3 p, float margin)
        {
            foreach (var z in Ramps) if (Local(z, p, out float u, out float v) && Mathf.Abs(u) < z.len * .5f + margin && Mathf.Abs(v) < z.wid * .5f + margin) return true;
            foreach (var z in Pads) if (Local(z, p, out float u, out float v) && Mathf.Abs(u) < z.len * .5f + margin && Mathf.Abs(v) < z.wid * .5f + margin) return true;
            return false;
        }
        static bool Local(Zone z, Vector3 p, out float u, out float v) { float dx = p.x - z.c.x, dz = p.z - z.c.z; u = dx * z.f.x + dz * z.f.z; v = dx * z.r.x + dz * z.r.z; return true; }

        // ---------- rampas (física compartida por el servidor; las mallas del constructor usan el mismo perfil) ----------
        /// <summary>Perfil de la rampa: h 0..1 y su derivada, para s 0..1 a lo largo de la rampa (entrada suave y luego recta).</summary>
        public static void Profile(float s, out float h, out float dh)
        {
            const float e = RampEase; float norm = 1f / (1f - e * .5f);
            if (s < e) { h = s * s / (2f * e) * norm; dh = s / e * norm; } else { h = (s - e * .5f) * norm; dh = norm; }
        }

        /// <summary>Altura del suelo de la rampa en (x,z) (0 si no hay rampa) y su pendiente horizontal (m de altura por m recorrido en x y z).</summary>
        public static float GroundHeight(float x, float z, out Vector2 grad)
        {
            grad = default; if (!built) Build();
            for (int i = 0; i < Ramps.Length; i++)
            {
                var q = Ramps[i]; float dx = x - q.c.x, dz = z - q.c.z, u = dx * q.f.x + dz * q.f.z, v = dx * q.r.x + dz * q.r.z;
                if (u < -q.len * .5f || u > q.len * .5f || v < -q.wid * .5f || v > q.wid * .5f) continue;
                Profile((u + q.len * .5f) / q.len, out float h, out float dh); float k = q.h * dh / q.len;
                grad = new Vector2(q.f.x, q.f.z) * k; return q.h * h;
            }
            return 0f;
        }

        public static bool InPad(Vector3 p)
        {
            if (!built) Build();
            for (int i = 0; i < Pads.Length; i++)
            {
                var q = Pads[i]; float dx = p.x - q.c.x, dz = p.z - q.c.z, u = dx * q.f.x + dz * q.f.z, v = dx * q.r.x + dz * q.r.z;
                if (Mathf.Abs(u) < q.len * .5f && Mathf.Abs(v) < q.wid * .5f) return true;
            }
            return false;
        }
    }
}
