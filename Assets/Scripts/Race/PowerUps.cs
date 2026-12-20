using UnityEngine;

namespace JetSkiRivals.Race
{
    /// <summary>Datos del modo POWER-UPS (estilo Mario Kart): cajas de objetos en la pista, los 5 objetos y el sorteo según la posición.
    /// Las cajas salen de TrackData con cuentas deterministas: el anfitrión, los clientes y el constructor de escena obtienen las mismas posiciones.</summary>
    public static class PowerUps
    {
        public const int None = 0, Boost = 1, Torpedo = 2, Barrel = 3, Shield = 4, Storm = 5, Count = 6;
        public static readonly string[] Names = { "", "IMPULSO", "TORPEDO", "BARRIL", "ESCUDO", "OLEADA" };
        public static readonly string[] Info =
        {
            "", "Acelerón de 2 segundos", "Va directo al rival que va adelante y no falla", "Soltalo atrás: frena a quien lo toque", "Te protege de un golpe", "Frena a todos los que van delante",
        };
        public static readonly Color[] Cols =
        {
            Color.white, new Color(.30f, .95f, 1f), new Color(1f, .36f, .26f), new Color(1f, .78f, .15f), new Color(.40f, .65f, 1f), new Color(.78f, .48f, 1f),
        };
        public static string Name(int i) => i > 0 && i < Names.Length ? Names[i] : "";
        public static Color Col(int i) => i > 0 && i < Cols.Length ? Cols[i] : Color.white;

        public const float BoxRadius = 3.4f, BoxRespawn = 4f, RevealSecs = 1.1f;
        public const float BoostSecs = 2.4f, ShieldSecs = 9f, StunSecs = 1.5f, SlowSecs = 3.2f;
        public const float TorpedoSpeed = 40f, TorpedoTurn = 150f, TorpedoLife = 14f, TorpedoHit = 2.3f;
        public const float TorpedoOver = 14f;     // el torpedo siempre va al menos esto (m/s) más rápido que su objetivo
        public const float TorpedoRamp = 7f;      // y si tarda, acelera cada segundo (m/s) para no quedar persiguiendo
        public const float GhostSecs = 4.2f;      // oleada: quien la tira atraviesa a los frenados (así no choca con ellos y se frena)
        public const float MineLife = 50f, MineArm = 1.0f, MineHit = 2.3f;

        public static Vector3[] Boxes; static bool built; public static void Reset() { built = false; }
        static readonly float[] RowArcs = { 40f, 300f, 470f, 600f, 730f };
        static readonly float[] RowLat = { -7.5f, -2.5f, 2.5f, 7.5f };   // 4 cajas por fila: la pista mide 32 m de ancho, así toda la fila se puede agarrar sin salirse de la línea

        public static void Build()
        {
            if (built) return; built = true; TrackFeatures.Build();
            var l = new System.Collections.Generic.List<Vector3>();
            float k = TrackData.Length / 839f;   // las filas de cajas se reparten con la misma proporción en todos los circuitos
            foreach (float a in RowArcs) foreach (float lat in RowLat) l.Add(TrackFeatures.PointAt(a * k, lat));
            Boxes = l.ToArray();
        }

        // pesos del sorteo (Boost, Torpedo, Barrel, Shield, Storm) para el que va primero / en medio / último
        static readonly int[][] Weights =
        {
            new[] { 25, 0, 35, 40, 0 },
            new[] { 26, 30, 20, 14, 10 },
            new[] { 30, 28, 0, 10, 32 },
        };

        /// <summary>Objeto al azar: los de atrás reciben objetos más agresivos (torpedo, oleada) y los de adelante objetos de defensa.</summary>
        public static int Roll(int rankIndex, int total, System.Random rng)
        {
            int tier = rankIndex <= 0 ? 0 : rankIndex >= total - 1 ? 2 : 1; var w = Weights[tier]; int sum = 0; foreach (int x in w) sum += x;
            int r = rng.Next(sum); for (int i = 0; i < w.Length; i++) { if (r < w[i]) return i + 1; r -= w[i]; }
            return Boost;
        }
    }
}
