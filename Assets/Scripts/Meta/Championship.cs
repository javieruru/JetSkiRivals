using System;
using UnityEngine;
using JetSkiRivals.Race;

namespace JetSkiRivals.Meta
{
    /// <summary>Copa Caribe (campeonato en solitario): 4 carreras seguidas, una en cada circuito, contra los 3 bots. Puntos por posición, tabla acumulada,
    /// gran premio y copa al final. El avance se guarda: se puede cerrar el juego y seguir con la carrera que toca.</summary>
    public static class Championship
    {
        public const int Rounds = 4, Racers = 4, LapsPerRace = 2;
        public static readonly int[] Points = { 10, 6, 4, 2 };                 // por posición (1º..4º); abandono = 0
        public static readonly int[] CupPrize = { 1500, 800, 400, 150 };        // monedas según el puesto final (con el multiplicador de la tienda)
        public static readonly string[] Racer = { "TÚ", "Rayo", "Coral", "Tiburón" };
        /// <summary>Orden de los circuitos de la copa: del más fácil al más largo.</summary>
        public static readonly int[] Order = { TrackData.CaribeId, TrackData.ManglarId, TrackData.LagunaId, TrackData.ArrecifeId };
        public static readonly string[] CupName = { "Copa de oro", "Copa de plata", "Copa de bronce", "Medalla de participación" };

        [Serializable] class State { public bool started, finished; public int round, diff = 1; public int[] pts = new int[Racers], lastPos = new int[Racers], myPos = new int[Rounds], myPts = new int[Rounds]; public int finalPos, prize; }
        static State s; static State S { get { if (s == null) Load(); return s; } }
        static void Load()
        {
            try { s = JsonUtility.FromJson<State>(PlayerPrefs.GetString("copa_v1", "")); } catch { s = null; }
            if (s == null) s = new State(); if (s.pts == null || s.pts.Length != Racers) s.pts = new int[Racers]; if (s.lastPos == null || s.lastPos.Length != Racers) s.lastPos = new int[Racers];
            if (s.myPos == null || s.myPos.Length != Rounds) s.myPos = new int[Rounds]; if (s.myPts == null || s.myPts.Length != Rounds) s.myPts = new int[Rounds];
        }
        static void Save() { PlayerPrefs.SetString("copa_v1", JsonUtility.ToJson(S)); PlayerPrefs.Save(); }

        /// <summary>true mientras se está corriendo una carrera de la copa (se apaga al salir a los menús).</summary>
        public static bool Racing;
        public static bool Started => S.started; public static bool Finished => S.finished; public static int Round => Mathf.Clamp(S.round, 0, Rounds - 1); public static int Diff => S.diff;
        public static int CurrentCircuit => Order[Round];
        public static int Pts(int racer) => S.pts[racer]; public static int MyPos(int round) => S.myPos[round]; public static int MyPts(int round) => S.myPts[round];
        public static int FinalPos => S.finalPos; public static int Prize => S.prize;
        public static int RoundsDone => S.finished ? Rounds : Mathf.Clamp(S.round, 0, Rounds);

        public static void Begin(int diff) { s = new State { started = true, diff = Mathf.Clamp(diff, 0, 3) }; Save(); }
        public static void Reset() { s = new State(); Racing = false; Save(); }
        /// <summary>Pasa a la carrera siguiente (después de recoger los puntos de la anterior).</summary>
        public static void Advance() { if (!S.finished && S.round < Rounds - 1) { S.round++; Save(); } }

        /// <summary>Puestos 1..4 de la tabla acumulada: por puntos, y si empatan, gana el que quedó mejor en la última carrera.</summary>
        public static int[] Standing()
        {
            var idx = new[] { 0, 1, 2, 3 }; var st = S;
            Array.Sort(idx, (a, b) => st.pts[a] != st.pts[b] ? st.pts[b].CompareTo(st.pts[a]) : st.lastPos[a].CompareTo(st.lastPos[b]));
            return idx;   // idx[0] = el que va primero
        }
        public static int MyStanding() { var o = Standing(); for (int i = 0; i < o.Length; i++) if (o[i] == 0) return i + 1; return 4; }

        /// <summary>Suma los puntos de una carrera. alias/plat/dnf en el orden de llegada; «mine» = índice de mi fila. Devuelve los puntos míos. Si era la última, cierra la copa y entrega premio y copa.</summary>
        public static int RecordRace(string[] alias, int[] plat, bool[] dnf, int mine)
        {
            var st = S; if (!st.started || st.finished) return 0; int r = Round, myPts = 0;
            for (int i = 0; i < alias.Length; i++)
            {
                int who = i == mine ? 0 : plat[i] == 2 ? Array.IndexOf(Racer, alias[i].Replace(" · BOT", "")) : -1; if (who < 0) continue;
                int p = dnf[i] ? 0 : Points[Mathf.Min(i, Points.Length - 1)]; st.pts[who] += p; st.lastPos[who] = i + 1; if (who == 0) { myPts = p; st.myPos[r] = dnf[i] ? 5 : i + 1; st.myPts[r] = p; }
            }
            Profile.UnlockCircuit(Order[r]);
            if (r >= Rounds - 1)
            {
                st.finished = true; int pos = MyStanding(); st.finalPos = pos; int wins = 0; for (int k = 0; k < Rounds; k++) if (st.myPos[k] == 1) wins++;
                int prize = Mathf.RoundToInt(CupPrize[pos - 1] * Profile.Multiplier()); st.prize = prize; Profile.AddCup(pos, wins == Rounds); Profile.AppendReward(CupName[pos - 1] + " · Copa Caribe", prize);
            }
            Save(); return myPts;
        }
    }
}
