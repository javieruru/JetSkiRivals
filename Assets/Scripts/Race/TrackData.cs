using UnityEngine;

namespace JetSkiRivals.Race
{
    /// <summary>Circuitos: curvas cerradas (Catmull-Rom) con puertas de control. Datos puros y deterministas: anfitrión, clientes, bots y el constructor de escena calculan exactamente lo mismo.
    /// Todos arrancan en el mismo punto (la línea de salida está frente al muelle); «Select» cambia de circuito y recalcula todo lo que depende de él.</summary>
    public static class TrackData
    {
        public const int CaribeId = 0, ManglarId = 1, LagunaId = 2, ArrecifeId = 3;
        public static readonly string[] Names = { "CARIBE", "MANGLAR", "LAGUNA", "ARRECIFE" };
        public static readonly string[] Style = { "Clásico · equilibrado", "Corto y técnico", "Largo y sinuoso", "Largo y veloz" };

        // Puntos de control (x, z). El índice 0 es la línea de salida y meta; la pista se recorre en este orden.
        static readonly Vector2[][] All =
        {
            P(-20, 60, 45, 62, 110, 80, 160, 125, 170, 190, 125, 235, 55, 240, 0, 205, -55, 225, -120, 200, -150, 140, -120, 85, -72, 64),
            P(-20, 60, 40, 62, 90, 79, 123, 104, 145, 145, 131, 174, 93, 179, 50, 151, 16, 140, -12, 158, -29, 203, -63, 218, -105, 201, -126, 166, -109, 113, -70, 72),
            P(-20, 60, 50, 62, 123, 51, 161, 91, 221, 131, 223, 182, 214, 235, 173, 313, 128, 319, 96, 281, 99, 214, 92, 169, 60, 140, 5, 144, -55, 160, -117, 153, -136, 105, -116, 77, -72, 64),
            P(-20, 60, 55, 60, 140, 53, 226, 72, 279, 83, 323, 161, 306, 204, 254, 239, 174, 252, 116, 268, 60, 253, 2, 238, -50, 242, -114, 221, -136, 161, -113, 98, -76, 66),
        };
        static Vector2[] P(params float[] v) { var r = new Vector2[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(v[i * 2], v[i * 2 + 1]); return r; }

        public static int Current { get; private set; }
        public static Vector2[] Ctrl => All[Current];
        public static string Name => Names[Current];
        public const float HalfWidth = 16f;     // mitad del ancho de pista (las boyas laterales están aquí)
        public const float GateHalf = 28f;      // la puerta de control acepta cruces algo fuera de las boyas
        public const float OffTrackStart = 22f; // desde aquí el agua «agarra» y frena
        public const int Samples = 30;          // muestras por tramo

        /// <summary>Cambia de circuito (no hace nada si ya es ese). Invalida los datos derivados (rampas, monedas, cajas de objetos).</summary>
        public static void Select(int id)
        {
            id = Mathf.Clamp(id, 0, All.Length - 1); if (id == Current && built) return;
            Current = id; built = false; TrackFeatures.Reset(); PowerUps.Reset(); Build();
        }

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

        static Vector2[][] previews; static float[] lengths;
        /// <summary>Trazado del circuito «id» muestreado cada ~12 m (sin cambiar el circuito activo): para dibujar las miniaturas del menú.</summary>
        public static Vector2[] Preview(int id)
        {
            id = Mathf.Clamp(id, 0, All.Length - 1); if (previews == null) { previews = new Vector2[All.Length][]; lengths = new float[All.Length]; }
            if (previews[id] == null)
            {
                var c = All[id]; int n = c.Length, per = 12; var l = new Vector2[n * per]; float len = 0;
                for (int i = 0; i < n; i++)
                {
                    Vector2 p0 = c[(i + n - 1) % n], p1 = c[i], p2 = c[(i + 1) % n], p3 = c[(i + 2) % n];
                    for (int k = 0; k < per; k++) { float t = k / (float)per; l[i * per + k] = 0.5f * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t); }
                }
                for (int i = 0; i < l.Length; i++) len += (l[(i + 1) % l.Length] - l[i]).magnitude;
                previews[id] = l; lengths[id] = len;
            }
            return previews[id];
        }
        /// <summary>Largo aproximado (m) del circuito «id».</summary>
        public static float LengthOf(int id) { id = Mathf.Clamp(id, 0, All.Length - 1); Preview(id); return lengths[id]; }
        public static int GatesOf(int id) => All[Mathf.Clamp(id, 0, All.Length - 1)].Length;

        public static int Count { get { Build(); return Pts.Length; } }
        public static int CircuitCount => All.Length;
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
