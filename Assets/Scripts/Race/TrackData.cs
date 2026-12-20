using UnityEngine;

namespace JetSkiRivals.Race
{
    /// <summary>Circuito «Caribe»: curva cerrada (Catmull-Rom) con puertas de control. Datos puros y deterministas: anfitrión, clientes, bots y el constructor de escena calculan exactamente lo mismo.</summary>
    public static class TrackData
    {
        // Puntos de control (x, z). El índice 0 es la línea de salida y meta; la pista se recorre en este orden.
        public static readonly Vector2[] Ctrl =
        {
            new Vector2(-20, 60), new Vector2(45, 62), new Vector2(110, 80), new Vector2(160, 125), new Vector2(170, 190), new Vector2(125, 235), new Vector2(55, 240),
            new Vector2(0, 205), new Vector2(-55, 225), new Vector2(-120, 200), new Vector2(-150, 140), new Vector2(-120, 85), new Vector2(-72, 64)
        };
        public const float HalfWidth = 16f;     // mitad del ancho de pista (las boyas laterales están aquí)
        public const float GateHalf = 28f;      // la puerta de control acepta cruces algo fuera de las boyas
        public const float OffTrackStart = 22f; // desde aquí el agua «agarra» y frena
        public const int Samples = 30;          // muestras por tramo

        public static int GateCount => Ctrl.Length;
        public static Vector3[] Pts, Tan, Right; public static float[] Cum; public static float Length;
        public static Vector3[] GatePos, GateFwd, GateRight;
        static bool built;

        public static void Build()
        {
            if (built) return; built = true;
            int n = Ctrl.Length, total = n * Samples; Pts = new Vector3[total]; Tan = new Vector3[total]; Right = new Vector3[total]; Cum = new float[total + 1];
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = Ctrl[(i + n - 1) % n], p1 = Ctrl[i], p2 = Ctrl[(i + 1) % n], p3 = Ctrl[(i + 2) % n];
                for (int k = 0; k < Samples; k++)
                {
                    float t = k / (float)Samples;
                    Vector2 q = 0.5f * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t);
                    Pts[i * Samples + k] = new Vector3(q.x, 0, q.y);
                }
            }
            for (int i = 0; i < total; i++)
            {
                Cum[i + 1] = Cum[i] + (Pts[(i + 1) % total] - Pts[i]).magnitude;
                var t = Pts[(i + 1) % total] - Pts[(i + total - 1) % total]; t.y = 0; Tan[i] = t.normalized; Right[i] = new Vector3(Tan[i].z, 0, -Tan[i].x);
            }
            Length = Cum[total];
            GatePos = new Vector3[n]; GateFwd = new Vector3[n]; GateRight = new Vector3[n];
            for (int g = 0; g < n; g++) { GatePos[g] = Pts[g * Samples]; GateFwd[g] = Tan[g * Samples]; GateRight[g] = Right[g * Samples]; }
        }

        public static int Count { get { Build(); return Pts.Length; } }
        public static int Wrap(int i) { int c = Count; return ((i % c) + c) % c; }

        /// <summary>Muestra más cercana a p, buscando alrededor de una pista (hint) para no saltar al otro lado del circuito.</summary>
        public static int Nearest(Vector3 p, int hint, int window = 30)
        {
            Build(); int best = Wrap(hint); float bd = float.MaxValue;
            for (int o = -window; o <= window; o++)
            {
                int i = Wrap(hint + o); var d = Pts[i] - p; d.y = 0; float m = d.sqrMagnitude; if (m < bd) { bd = m; best = i; }
            }
            return best;
        }

        /// <summary>Búsqueda global (solo al principio o si se perdió la pista).</summary>
        public static int NearestGlobal(Vector3 p)
        {
            Build(); int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Pts.Length; i++) { var d = Pts[i] - p; d.y = 0; float m = d.sqrMagnitude; if (m < bd) { bd = m; best = i; } }
            return best;
        }

        public static int Ahead(int idx, float meters)
        {
            Build(); int c = Pts.Length; float target = Cum[idx] + meters; int i = idx; float acc = 0;
            while (acc < meters && acc < Length) { int nx = (i + 1) % c; acc += (Pts[nx] - Pts[i]).magnitude; i = nx; }
            return i;
        }

        /// <summary>Distancia lateral con signo respecto al eje de la pista (positivo = derecha).</summary>
        public static float Lateral(Vector3 p, int idx) { Build(); var d = p - Pts[idx]; d.y = 0; return Vector3.Dot(d, Right[idx]); }

        /// <summary>Ángulo (grados) que gira el trazado entre idx y los siguientes «meters» metros: mide lo cerrada que es la curva.</summary>
        public static float TurnAhead(int idx, float meters) { Build(); return Mathf.Abs(Vector3.SignedAngle(Tan[idx], Tan[Ahead(idx, meters)], Vector3.up)); }

        public static void Bounds2D(out Vector2 min, out Vector2 max)
        {
            Build(); min = new Vector2(1e9f, 1e9f); max = new Vector2(-1e9f, -1e9f);
            foreach (var p in Pts) { min = Vector2.Min(min, new Vector2(p.x, p.z)); max = Vector2.Max(max, new Vector2(p.x, p.z)); }
        }

        /// <summary>Parrilla de salida detrás de la línea: 2 columnas escalonadas. Orden por plaza.</summary>
        public static void GridSlot(int slot, out Vector3 pos, out Quaternion rot)
        {
            Build(); int row = slot / 2, col = slot % 2;
            pos = GatePos[0] - GateFwd[0] * (9f + row * 8f + col * 3.5f) + GateRight[0] * (col == 0 ? -4.5f : 4.5f); pos.y = 0.4f;
            rot = Quaternion.LookRotation(GateFwd[0]);
        }
    }
}
