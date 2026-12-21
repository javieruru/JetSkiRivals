using UnityEngine;

namespace JetSkiRivals.Race
{
    /// <summary>Datos de los modos con cajas en la pista: TURBO (las cajas llenan el turbo) y POWER-UPS (estilo Mario Kart, 15 objetos que se pueden prender y apagar).
    /// Las cajas salen de TrackData con cuentas deterministas: el anfitrión, los clientes y el constructor de escena obtienen las mismas posiciones.</summary>
    public static class PowerUps
    {
        public const int None = 0, Boost = 1, Torpedo = 2, Barrel = 3, Shield = 4, Storm = 5, Recharge = 6, FreeTurbo = 7, Blind = 8, Deaf = 9, Basic = 10, Bolt = 11, Coins = 12, Anchor = 13, Dizzy = 14, Triple = 15, Count = 16;
        public const int AllMask = (1 << 15) - 1;   // bit (id - 1) = ese objeto está prendido
        public static readonly string[] Names = { "", "IMPULSO", "TORPEDO", "BARRIL", "ESCUDO", "OLEADA", "RECARGA", "INFINITO", "CEGUERA", "SORDERA", "BÁSICO", "RAYO", "MONEDAS", "ANCLA", "MAREO", "3 BARRILES" };
        public static readonly string[] Info =
        {
            "", "Acelerón de 2 segundos", "Va directo al rival que va adelante y no falla", "Soltalo atrás: frena a quien lo toque", "Te protege de un golpe", "Frena a todos los que van delante",
            "Te llena todo el turbo", "5 segundos de turbo sin gastar energía", "Tinta en la pantalla del rival de adelante", "El rival de adelante se queda sin sonido",
            "Los que van adelante pierden sus mejoras un rato", "Un rayo golpea al que va primero", "Una bolsa de monedas para el premio", "Frena casi del todo al rival de adelante", "El rival de adelante gira al revés", "Suelta tres barriles seguidos",
        };
        public static readonly Color[] Cols =
        {
            Color.white, new Color(.30f, .95f, 1f), new Color(1f, .36f, .26f), new Color(1f, .78f, .15f), new Color(.40f, .65f, 1f), new Color(.78f, .48f, 1f),
            new Color(1f, .55f, .12f), new Color(1f, .93f, .30f), new Color(.55f, .45f, .75f), new Color(.60f, .62f, .70f), new Color(.70f, .80f, .88f), new Color(1f, .95f, .45f), new Color(1f, .82f, .22f), new Color(.45f, .60f, .95f), new Color(1f, .45f, .80f), new Color(1f, .70f, .20f),
        };
        public static string Name(int i) => i > 0 && i < Names.Length ? Names[i] : "";
        public static Color Col(int i) => i > 0 && i < Cols.Length ? Cols[i] : Color.white;
        public static bool On(int mask, int id) => id >= 1 && id <= 15 && (mask & (1 << (id - 1))) != 0;
        public static int CountOn(int mask) { int n = 0; for (int i = 1; i <= 15; i++) if (On(mask, i)) n++; return n; }

        public const float BoxRadius = 3.4f, BoxRespawn = 4f, RevealSecs = 1.1f;
        public const float BoostSecs = 2.4f, ShieldSecs = 9f, StunSecs = 1.5f, SlowSecs = 3.2f;
        public const float FreeTurboSecs = 5f, BlindSecs = 4.5f, DeafSecs = 6f, BasicSecs = 8f, AnchorSecs = 3.6f, AnchorK = .32f, DizzySecs = 4f;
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

        // pesos del sorteo de los 15 objetos para el que va primero / en medio / último (los de ataque no sirven al primero: no tiene a nadie adelante)
        //                                  IMP TOR BAR ESC OLE REC INF CEG SOR BÁS RAY MON ANC MAR 3BA
        static readonly int[][] Weights =
        {
            new[] {                         12,  0, 14, 16,  0, 10,  8,  0,  0,  0,  0, 10,  0,  0, 10 },
            new[] {                         12, 14,  8,  8,  6,  8,  5,  6,  4,  5,  4,  6,  6,  6,  4 },
            new[] {                         12, 12,  0,  4, 10,  8,  8,  4,  3,  8, 12,  4,  6,  6,  0 },
        };

        /// <summary>Objeto al azar entre los que están prendidos en «mask»: los de atrás reciben objetos más agresivos y los de adelante objetos de defensa.</summary>
        public static int Roll(int rankIndex, int total, System.Random rng, int mask = AllMask)
        {
            int tier = rankIndex <= 0 ? 0 : rankIndex >= total - 1 ? 2 : 1; var w = Weights[tier]; int sum = 0;
            for (int i = 0; i < w.Length; i++) if (On(mask, i + 1)) sum += w[i];
            if (sum <= 0) { int n = CountOn(mask); if (n <= 0) return Boost; int k = rng.Next(n); for (int i = 1; i <= 15; i++) if (On(mask, i) && k-- == 0) return i; return Boost; }   // ninguno de los prendidos tiene peso para este puesto: cualquiera de los prendidos
            int r = rng.Next(sum); for (int i = 0; i < w.Length; i++) { if (!On(mask, i + 1)) continue; if (r < w[i]) return i + 1; r -= w[i]; }
            return Boost;
        }
    }
}
