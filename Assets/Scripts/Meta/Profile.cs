using System;
using UnityEngine;

namespace JetSkiRivals.Meta
{
    /// <summary>Perfil del jugador: monedas, mejoras de la moto y cosméticos. Se guarda en este dispositivo (PlayerPrefs).</summary>
    public static class Profile
    {
        public const int MaxLv = 5, StartCoins = 250;
        public static readonly string[] UpgName = { "Motor", "Turbo · duración", "Turbo · recarga", "Manejo" };
        public static readonly string[] UpgDesc =
        {
            "+4 % de velocidad máxima y +5 % de aceleración por nivel.",
            "El turbo dura un 20 % más por nivel.",
            "El turbo se recarga un 25 % más rápido por nivel.",
            "+4 % de giro por nivel: más agarre en las curvas."
        };
        static readonly int[] cost = { 200, 400, 700, 1100, 1600 };

        public static readonly string[] FlameName = { "Fuego", "Azul eléctrico", "Verde ácido", "Violeta", "Blanco hielo" };
        public static readonly Color[] FlameCol = { new Color(1f, .45f, .05f), new Color(.15f, .55f, 1f), new Color(.30f, 1f, .20f), new Color(.72f, .25f, 1f), new Color(.85f, .95f, 1f) };
        public static readonly int[] FlameCost = { 0, 300, 300, 450, 600 };
        public static readonly string[] VestName = { "Naranja", "Blanco", "Negro", "Rosa", "Dorado" };
        public static readonly Color[] VestCol = { new Color(1f, .38f, .05f), new Color(.92f, .94f, .96f), new Color(.08f, .08f, .1f), new Color(1f, .3f, .62f), new Color(.95f, .72f, .15f) };
        public static readonly int[] VestCost = { 0, 250, 250, 350, 600 };

        [Serializable] class Data
        {
            public int coins = StartCoins; public int[] lv = new int[4]; public int flame, vest, ownF = 1, ownV = 1; public int look = PilotLook.Presets[0].look; public int races, wins, podiums; public float bestLap = -1f; public int earned;
        }
        static Data d; static Data D { get { if (d == null) Load(); return d; } }
        public static bool Dirty;

        static void Load()
        {
            try { d = JsonUtility.FromJson<Data>(PlayerPrefs.GetString("perfil_v1", "")); } catch { d = null; }
            if (d == null) d = new Data(); if (d.lv == null || d.lv.Length != 4) d.lv = new int[4];
        }
        public static void Save() { PlayerPrefs.SetString("perfil_v1", JsonUtility.ToJson(D)); PlayerPrefs.Save(); }

        public static int Coins => D.coins;
        public static int Level(int i) => D.lv[i];
        public static int Look => PilotLook.Sanitize(D.look); public static void SetLook(int l) { D.look = PilotLook.Sanitize(l); Save(); }
        public static int Flame => D.flame; public static int Vest => D.vest;
        public static int Races => D.races; public static int Wins => D.wins; public static int Podiums => D.podiums; public static int Earned => D.earned; public static float BestLap => D.bestLap;
        public static bool OwnsFlame(int i) => (D.ownF & (1 << i)) != 0; public static bool OwnsVest(int i) => (D.ownV & (1 << i)) != 0;

        public static int UpgradeCost(int i) { int l = D.lv[i]; return l >= MaxLv ? -1 : cost[l]; }
        public static bool BuyUpgrade(int i) { int c = UpgradeCost(i); if (c < 0 || D.coins < c) return false; D.coins -= c; D.lv[i]++; Save(); return true; }
        public static bool BuyFlame(int i) { if (OwnsFlame(i)) { D.flame = i; Save(); return true; } if (D.coins < FlameCost[i]) return false; D.coins -= FlameCost[i]; D.ownF |= 1 << i; D.flame = i; Save(); return true; }
        public static bool BuyVest(int i) { if (OwnsVest(i)) { D.vest = i; Save(); return true; } if (D.coins < VestCost[i]) return false; D.coins -= VestCost[i]; D.ownV |= 1 << i; D.vest = i; Save(); return true; }
        public static void ResetAll() { d = new Data(); Save(); }
        public static void Give(int coins) { D.coins += coins; D.earned += Mathf.Max(0, coins); Save(); }

        // ---- envío por red: motor | turbo dur. | turbo rec. | manejo | llama | chaleco (3 bits cada uno) ----
        public static int Pack() => Pack(D.lv[0], D.lv[1], D.lv[2], D.lv[3], D.flame, D.vest);
        public static int Pack(int e, int td, int tr, int h, int fl, int vs) => (e & 7) | (td & 7) << 3 | (tr & 7) << 6 | (h & 7) << 9 | (fl & 7) << 12 | (vs & 7) << 15;
        public static void Unpack(int p, out int e, out int td, out int tr, out int h, out int fl, out int vs)
        { e = Mathf.Min(p & 7, MaxLv); td = Mathf.Min(p >> 3 & 7, MaxLv); tr = Mathf.Min(p >> 6 & 7, MaxLv); h = Mathf.Min(p >> 9 & 7, MaxLv); fl = Mathf.Min(p >> 12 & 7, 4); vs = Mathf.Min(p >> 15 & 7, 4); }

        // ---- premios ----
        public struct Reward { public int total; public string[] lines; public int[] amounts; public bool recordLap; }
        public static Reward Last;
        static readonly int[] byRank = { 350, 220, 140, 90 };

        /// <summary>Calcula, entrega y guarda el premio de una carrera. rank 1..total; total==1 es contrarreloj.</summary>
        public static Reward AwardRace(int rank, int total, bool dnf, bool fastestLap, float myBestLap, int laps, int pickups = 0)
        {
            var lines = new System.Collections.Generic.List<string>(); var amts = new System.Collections.Generic.List<int>();
            float scale = laps <= 1 ? .6f : laps >= 5 ? 1.5f : 1f; bool record = false;
            void Add(string t, float v) { int a = Mathf.RoundToInt(v * scale); if (a <= 0) return; lines.Add(t); amts.Add(a); }
            if (dnf) Add("No terminaste · participación", 20);
            else if (total <= 1) Add("Contrarreloj completada", 100);
            else Add($"Posición {rank}º de {total}", byRank[Mathf.Clamp(rank - 1, 0, 3)]);
            if (!dnf && fastestLap && total > 1) Add("Vuelta más rápida de la carrera", 50);
            if (!dnf && myBestLap > 0 && (D.bestLap < 0 || myBestLap < D.bestLap - 0.005f)) { if (D.bestLap > 0) Add("Récord personal de vuelta", 60); D.bestLap = myBestLap; record = true; }
            if (pickups > 0) { lines.Add($"Monedas recogidas en el circuito"); amts.Add(pickups); }
            int sum = 0; foreach (var a in amts) sum += a;
            D.coins += sum; D.earned += sum; D.races++; if (!dnf && rank == 1 && total > 1) D.wins++; if (!dnf && rank <= 3 && total > 1) D.podiums++; Save();
            Last = new Reward { total = sum, lines = lines.ToArray(), amounts = amts.ToArray(), recordLap = record }; return Last;
        }
    }
}
