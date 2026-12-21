using System;
using UnityEngine;

namespace JetSkiRivals.Meta
{
    /// <summary>Perfil del jugador: monedas, mejoras de la moto y cosméticos. Se guarda en este dispositivo (PlayerPrefs).</summary>
    public static class Profile
    {
        public const int MaxLv = 5, StartCoins = 250;
        public const int NUpg = 6;   // 0 velocidad · 1 aceleración · 2 turbo duración · 3 turbo recarga · 4 turbo potencia · 5 manejo
        public static readonly string[] UpgName = { "Velocidad máxima", "Aceleración", "Turbo · duración", "Turbo · recarga", "Turbo · potencia", "Manejo" };
        public static readonly string[] UpgDesc =
        {
            "+4 % de velocidad máxima por nivel (con y sin turbo).",
            "+6 % de aceleración por nivel: arrancás y salís de las curvas antes.",
            "El turbo dura un 20 % más por nivel.",
            "El turbo se recarga un 25 % más rápido por nivel.",
            "El turbo acelera más y llega un 3 % más rápido por nivel.",
            "+4 % de giro por nivel: más agarre en las curvas."
        };
        static readonly int[] cost = { 200, 400, 700, 1100, 1600 };

        public const int NStyle = 8;   // cada cosmético tiene 8 opciones (3 bits en el paquete de red)
        public static readonly string[] FlameName = { "Fuego", "Azul eléctrico", "Verde ácido", "Violeta", "Blanco hielo", "Turquesa", "Rosa chicle", "Oro" };
        public static readonly Color[] FlameCol = { new Color(1f, .45f, .05f), new Color(.15f, .55f, 1f), new Color(.30f, 1f, .20f), new Color(.72f, .25f, 1f), new Color(.85f, .95f, 1f), new Color(.1f, 1f, .85f), new Color(1f, .4f, .75f), new Color(1f, .8f, .2f) };
        public static readonly int[] FlameCost = { 0, 300, 300, 450, 600, 500, 700, 1000 };
        public static readonly string[] VestName = { "Naranja", "Blanco", "Negro", "Rosa", "Dorado", "Celeste", "Lima", "Violeta" };
        public static readonly Color[] VestCol = { new Color(1f, .38f, .05f), new Color(.92f, .94f, .96f), new Color(.08f, .08f, .1f), new Color(1f, .3f, .62f), new Color(.95f, .72f, .15f), new Color(.35f, .8f, 1f), new Color(.55f, .95f, .25f), new Color(.6f, .35f, .95f) };
        public static readonly int[] VestCost = { 0, 250, 250, 350, 600, 300, 350, 500 };

        [Serializable] class Data
        {
            public int coins = StartCoins; public int[] lv = new int[NUpg]; public int flame, vest, ownF = 1, ownV = 1; public int look = PilotLook.Presets[0].look; public int races, wins, podiums; public float bestLap = -1f; public int earned;
            public int mult, wake, ownW = 1, jumps, perfect, dailyDay = -1, streak, maxStreak, ach;
            // v1.3: experiencia, monedas recogidas, turbo usado (s), objetos usados, golpes dados, circuitos y modos ganados (bits), velocidad máxima, nivel de datos
            public int xp, picks, itemsUsed, hits, winC, winM, maxKmh, ver; public float turboSecs;
            // circuitos: desbloqueados (bits; Caribe y Manglar de entrada), mejor vuelta de cada uno, copas del campeonato (oro, plata, bronce) y copas perfectas (4 victorias)
            public int ownC = 3, cupG, cupS, cupB, cupPerf; public float[] bestC = { -1f, -1f, -1f, -1f };
            // misiones del día y de la semana: contadores del período, qué premios ya se cobraron (bits 0-2 misiones, bit 3 bono de las 3) y de qué día/semana son
            public int dayKey = -1, dRaces, dWins, dPod, dJumps, dPick, dPerf, dEarn, dClaim, weekKey = -1, wRaces, wWins, wPod, wJumps, wPick, wPerf, wEarn, wClaim;   // multiplicador de monedas, estela, contadores, bono diario y logros cobrados
        }
        static Data d; static Data D { get { if (d == null) Load(); RollPeriods(); return d; } }
        static int cachedTick = int.MinValue, cachedDay;
        /// <summary>Días desde el 1/1/2020 (hora local). Se recalcula como mucho una vez por segundo.</summary>
        static int Today { get { int t = Environment.TickCount; if (t - cachedTick > 1000 || t < cachedTick) { cachedTick = t; cachedDay = (int)(DateTime.Now.Date - new DateTime(2020, 1, 1)).TotalDays; } return cachedDay; } }
        static int WeekKey => (Today + 2) / 7;   // el 1/1/2020 fue miércoles: las semanas empiezan el lunes
        /// <summary>Si cambió el día o la semana, las misiones se renuevan (contadores y premios cobrados en cero).</summary>
        static void RollPeriods()
        {
            bool ch = false;
            if (d.dayKey != Today) { d.dayKey = Today; d.dRaces = d.dWins = d.dPod = d.dJumps = d.dPick = d.dPerf = d.dEarn = d.dClaim = 0; ch = true; }
            if (d.weekKey != WeekKey) { d.weekKey = WeekKey; d.wRaces = d.wWins = d.wPod = d.wJumps = d.wPick = d.wPerf = d.wEarn = d.wClaim = 0; ch = true; }
            if (ch) { PlayerPrefs.SetString("perfil_v1", JsonUtility.ToJson(d)); PlayerPrefs.Save(); }
        }
        public static bool Dirty;

        static void Load()
        {
            try { d = JsonUtility.FromJson<Data>(PlayerPrefs.GetString("perfil_v1", "")); } catch { d = null; }
            if (d == null) d = new Data();
            if (d.lv == null || d.lv.Length != NUpg)   // el perfil viejo tenía 4 mejoras (motor, turbo dur., turbo rec., manejo): el «motor» cuenta para velocidad y aceleración
            {
                var o = d.lv; var n = new int[NUpg]; if (o != null && o.Length == 4) { n[0] = o[0]; n[1] = o[0]; n[2] = o[1]; n[3] = o[2]; n[5] = o[3]; } d.lv = n;
            }
            if (d.bestC == null || d.bestC.Length != 4) d.bestC = new[] { -1f, -1f, -1f, -1f }; if (d.bestLap > 0 && d.bestC[0] <= 0) d.bestC[0] = d.bestLap;   // el récord anterior era del Caribe
            d.ownC |= 3;
        }
        public static void Save() { PlayerPrefs.SetString("perfil_v1", JsonUtility.ToJson(D)); PlayerPrefs.Save(); }

        public static int Coins => D.coins;
        public static int Level(int i) => D.lv[Mathf.Clamp(i, 0, NUpg - 1)]; public static int[] Levels => D.lv;
        public static int Look => PilotLook.Sanitize(D.look); public static void SetLook(int l) { D.look = PilotLook.Sanitize(l); Save(); }
        public static int Flame => D.flame; public static int Vest => D.vest;
        public static int Races => D.races; public static int Wins => D.wins; public static int Podiums => D.podiums; public static int Earned => D.earned; public static float BestLap => D.bestC[0];   // récord del Caribe (el de siempre)
        // ---- circuitos y copas ----
        public static bool OwnsCircuit(int c) => (D.ownC & (1 << Mathf.Clamp(c, 0, 3))) != 0;
        public static bool UnlockCircuit(int c) { if (OwnsCircuit(c)) return false; D.ownC |= 1 << c; Save(); return true; }
        public static float BestLapOf(int c) => D.bestC[Mathf.Clamp(c, 0, 3)];
        public static int CupsGold => D.cupG; public static int CupsSilver => D.cupS; public static int CupsBronze => D.cupB; public static int CupsPerfect => D.cupPerf;
        public static void AddCup(int pos, bool perfect) { if (pos == 1) D.cupG++; else if (pos == 2) D.cupS++; else if (pos == 3) D.cupB++; if (perfect) D.cupPerf++; Save(); }
        /// <summary>Suma una línea más (con monedas) al premio de la última carrera: el premio gordo de la copa.</summary>
        public static void AppendReward(string line, int amount)
        {
            if (amount <= 0) return; D.coins += amount; D.earned += amount; D.dEarn += amount; D.wEarn += amount; Save();
            var l = new System.Collections.Generic.List<string>(Last.lines ?? new string[0]); var a = new System.Collections.Generic.List<int>(Last.amounts ?? new int[0]); l.Add(line); a.Add(amount);
            Last = new Reward { total = Last.total + amount, lines = l.ToArray(), amounts = a.ToArray(), recordLap = Last.recordLap, xp = Last.xp, level = Last.level, levelUps = Last.levelUps };
        }
        /// <summary>Vuelta rapidísima: menos de 35 s en el Caribe o, en los otros circuitos, el tiempo equivalente por metro.</summary>
        static bool FastLap() { for (int c = 0; c < 4; c++) if (D.bestC[c] > 0 && D.bestC[c] / Race.TrackData.LengthOf(c) * 839f < 35f) return true; return false; }

        // ---- extras de la tienda: multiplicador de monedas y estela de color ----
        public static readonly int[] MultCost = { 500, 900, 1500, 2400, 3600 };
        public static int MultLevel => D.mult; public static float Multiplier(int lv) => 1f + .2f * lv; public static float Multiplier() => Multiplier(D.mult);
        public static int MultiplierCost() => D.mult >= MaxLv ? -1 : MultCost[D.mult];
        public static bool BuyMultiplier() { int c = MultiplierCost(); if (c < 0 || D.coins < c) return false; D.coins -= c; D.mult++; Save(); return true; }
        public static readonly string[] WakeName = { "Blanca", "Celeste", "Dorada", "Rosa", "Verde lima", "Violeta", "Roja", "Turquesa" };
        public static readonly Color[] WakeCol = { Color.white, new Color(.55f, .88f, 1f), new Color(1f, .85f, .35f), new Color(1f, .6f, .82f), new Color(.7f, 1f, .45f), new Color(.75f, .55f, 1f), new Color(1f, .5f, .45f), new Color(.35f, 1f, .88f) };
        public static readonly int[] WakeCost = { 0, 250, 400, 400, 300, 400, 400, 350 };
        public static int Wake => Mathf.Clamp(D.wake, 0, NStyle - 1); public static bool OwnsWake(int i) => (D.ownW & (1 << i)) != 0;
        public static bool BuyWake(int i) { if (OwnsWake(i)) { D.wake = i; Save(); return true; } if (D.coins < WakeCost[i]) return false; D.coins -= WakeCost[i]; D.ownW |= 1 << i; D.wake = i; Save(); return true; }

        public static bool OwnsFlame(int i) => (D.ownF & (1 << i)) != 0; public static bool OwnsVest(int i) => (D.ownV & (1 << i)) != 0;

        public static int UpgradeCost(int i) { int l = D.lv[i]; return l >= MaxLv ? -1 : cost[l]; }
        public static bool BuyUpgrade(int i) { int c = UpgradeCost(i); if (c < 0 || D.coins < c) return false; D.coins -= c; D.lv[i]++; Save(); return true; }
        public static bool BuyFlame(int i) { if (OwnsFlame(i)) { D.flame = i; Save(); return true; } if (D.coins < FlameCost[i]) return false; D.coins -= FlameCost[i]; D.ownF |= 1 << i; D.flame = i; Save(); return true; }
        public static bool BuyVest(int i) { if (OwnsVest(i)) { D.vest = i; Save(); return true; } if (D.coins < VestCost[i]) return false; D.coins -= VestCost[i]; D.ownV |= 1 << i; D.vest = i; Save(); return true; }
        public static void ResetAll() { d = new Data(); Save(); }
        public static void Give(int coins) { D.coins += coins; D.earned += Mathf.Max(0, coins); Save(); }

        // ---- envío por red: 6 mejoras (3 bits cada una) | llama | chaleco | estela ----
        public static int Pack() => Pack(D.lv, D.flame, D.vest, Wake);
        public static int Pack(int[] lv, int fl, int vs, int wk = 0)
        {
            int p = 0; for (int i = 0; i < NUpg; i++) p |= ((lv != null && i < lv.Length ? lv[i] : 0) & 7) << (3 * i);
            return p | (fl & 7) << 18 | (vs & 7) << 21 | (wk & 7) << 24;
        }
        public static int Sanitize(int p) { var l = new int[NUpg]; UnpackLv(p, l); return Pack(l, UnpackFlame(p), UnpackVest(p), UnpackWake(p)); }
        public static void UnpackLv(int p, int[] lv) { for (int i = 0; i < NUpg && i < lv.Length; i++) lv[i] = Mathf.Min(p >> (3 * i) & 7, MaxLv); }
        public static int UnpackFlame(int p) => Mathf.Min(p >> 18 & 7, NStyle - 1);
        public static int UnpackVest(int p) => Mathf.Min(p >> 21 & 7, NStyle - 1);
        public static int UnpackWake(int p) => Mathf.Min(p >> 24 & 7, NStyle - 1);

        // ---- bono diario con racha ----
        public static bool DailyAvailable => D.dailyDay != Today;
        public static int Streak => D.streak; public static int MaxStreak => D.maxStreak;
        /// <summary>Monedas del bono de hoy: 100 el primer día y +25 por cada día seguido (hasta 7 días), con el multiplicador de monedas.</summary>
        public static int DailyAmount() { int st = D.dailyDay == Today - 1 ? D.streak : 0; return Mathf.RoundToInt((100 + 25 * Mathf.Min(st, 6)) * Multiplier()); }
        public static int ClaimDaily()
        {
            if (!DailyAvailable) return 0; int a = DailyAmount(); D.streak = D.dailyDay == Today - 1 ? D.streak + 1 : 1; D.maxStreak = Mathf.Max(D.maxStreak, D.streak); D.dailyDay = Today;
            D.coins += a; D.earned += a; Save(); return a;
        }

        // ---- contadores y logros ----
        public static int Jumps => D.jumps; public static int Perfect => D.perfect;
        public static void AddJump() { D.jumps++; D.dJumps++; D.wJumps++; if (D.jumps % 5 == 0) Save(); }
        public static void AddPerfect() { D.perfect++; D.dPerf++; D.wPerf++; Save(); }
        public static void AddItemUsed() { D.itemsUsed++; Save(); }
        public static void AddHit() { D.hits++; Save(); }
        /// <summary>Segundos de turbo usados (se guarda con la carrera).</summary>
        public static void AddTurboTime(float dt) { D.turboSecs += dt; }
        public static void NoteSpeed(float kmh) { if (kmh > D.maxKmh && kmh < 250f) D.maxKmh = (int)kmh; }
        public static int ItemsUsed => D.itemsUsed; public static int Hits => D.hits; public static int TrackCoins => D.picks; public static int MaxKmh => D.maxKmh;

        // ---- nivel de piloto (experiencia): cada carrera da XP y cada nivel nuevo da monedas ----
        public static int XpToLevelUp(int level) => 80 + 40 * level;                       // XP para pasar del nivel «level» al siguiente
        public static int LevelReward(int level) => 100 + 25 * level;                      // monedas al llegar a ese nivel
        public static int PilotXp => D.xp;
        public static int LevelOf(int xp) { int l = 1; while (l < 200 && xp >= XpToLevelUp(l)) { xp -= XpToLevelUp(l); l++; } return l; }
        public static int PilotLevel => LevelOf(D.xp);
        /// <summary>XP ganada dentro del nivel actual y XP que pide el siguiente.</summary>
        public static void XpInLevel(out int cur, out int need) { int xp = D.xp, l = 1; while (l < 200 && xp >= XpToLevelUp(l)) { xp -= XpToLevelUp(l); l++; } cur = xp; need = XpToLevelUp(l); }
        public static readonly string[] LogroName =
        {
            "Primera carrera", "Primera victoria", "Subí al podio", "Campeón", "Veterano", "Ahorrista", "Vuelta de campeón", "Arranque perfecto", "Saltador", "Constante", "Con estilo", "Al máximo", "Campeón de la copa", "Copa perfecta",
            "Recolector", "Dueño del mar", "Piloto del turbo", "Jugador de objetos", "Puntería", "Veterano total", "Leyenda", "Millonario", "Coleccionista", "Mecánico", "Taller completo", "Racha de fuego", "Volador", "Más rápido que el viento", "Todo terreno", "Nivel 10"
        };
        public static readonly string[] LogroDesc =
        {
            "Terminá una carrera.", "Ganá una carrera contra bots.", "Terminá entre los 3 primeros 5 veces.", "Ganá 10 carreras.", "Corré 25 carreras.", "Ganá 5.000 monedas en total.",
            "Vuelta bajo 35 s (Caribe; en otros, proporcional).", "Apretá el turbo justo en el «¡YA!».", "Hacé 25 saltos.", "Reclamá el bono diario 3 días seguidos.", "Comprá una llama, un chaleco o una estela.", "Subí una mejora (o el multiplicador) al nivel 5.", "Terminá primero la Copa Caribe.", "Ganá las 4 carreras de la Copa Caribe.",
            "Recogé 500 monedas en las pistas.", "Ganá una carrera en cada uno de los 4 circuitos.", "Usá el turbo 3 minutos en total.", "Usá 25 power-ups.", "Golpeá a 10 rivales con power-ups.", "Corré 100 carreras.", "Ganá 50 carreras.", "Ganá 25.000 monedas en total.",
            "Tené todas las llamas, chalecos y estelas.", "Subí 3 mejoras al nivel 5.", "Comprá 20 niveles de mejoras en total.", "Reclamá el bono diario 7 días seguidos.", "Hacé 200 saltos.", "Superá los 140 km/h.", "Ganá en los 3 modos: normal, turbo y power-ups.", "Llegá al nivel 10 de piloto."
        };
        public static readonly int[] LogroReward = { 50, 100, 150, 400, 250, 300, 200, 100, 150, 120, 100, 300, 500, 800, 150, 400, 200, 200, 250, 600, 900, 700, 600, 400, 500, 350, 300, 300, 500, 500 };
        public static int LogroCount => LogroName.Length;
        static int Pop(int v) { int n = 0; while (v != 0) { n += v & 1; v >>= 1; } return n; }
        static int SumLv() { int n = 0; foreach (int l in D.lv) n += l; return n; }
        static int MaxedCount() { int n = 0; foreach (int l in D.lv) if (l >= MaxLv) n++; return n; }
        static readonly int AllStyles = (1 << NStyle) - 1;
        /// <summary>Avance del logro i: actual y objetivo (los de «sí o no» van 0/1).</summary>
        public static void LogroProgress(int i, out int cur, out int goal)
        {
            switch (i)
            {
                case 0: goal = 1; cur = D.races; break; case 1: goal = 1; cur = D.wins; break; case 2: goal = 5; cur = D.podiums; break; case 3: goal = 10; cur = D.wins; break;
                case 4: goal = 25; cur = D.races; break; case 5: goal = 5000; cur = D.earned; break; case 6: goal = 1; cur = FastLap() ? 1 : 0; break;
                case 7: goal = 1; cur = D.perfect; break; case 8: goal = 25; cur = D.jumps; break; case 9: goal = 3; cur = D.maxStreak; break;
                case 10: goal = 1; cur = (D.ownF > 1 || D.ownV > 1 || D.ownW > 1) ? 1 : 0; break;
                case 11: goal = 1; cur = (D.mult >= MaxLv || MaxedCount() > 0) ? 1 : 0; break;
                case 12: goal = 1; cur = D.cupG; break; case 13: goal = 1; cur = D.cupPerf; break;
                case 14: goal = 500; cur = D.picks; break; case 15: goal = 4; cur = Pop(D.winC & 15); break; case 16: goal = 180; cur = (int)D.turboSecs; break;
                case 17: goal = 25; cur = D.itemsUsed; break; case 18: goal = 10; cur = D.hits; break; case 19: goal = 100; cur = D.races; break; case 20: goal = 50; cur = D.wins; break;
                case 21: goal = 25000; cur = D.earned; break; case 22: goal = 1; cur = ((D.ownF & AllStyles) == AllStyles && (D.ownV & AllStyles) == AllStyles && (D.ownW & AllStyles) == AllStyles) ? 1 : 0; break;
                case 23: goal = 3; cur = MaxedCount(); break; case 24: goal = 20; cur = SumLv(); break; case 25: goal = 7; cur = D.maxStreak; break; case 26: goal = 200; cur = D.jumps; break;
                case 27: goal = 140; cur = D.maxKmh; break; case 28: goal = 3; cur = Pop(D.winM & 7); break; case 29: goal = 10; cur = PilotLevel; break;
                default: goal = 1; cur = 0; break;
            }
            cur = Mathf.Min(cur, goal);
        }
        public static bool LogroDone(int i) { LogroProgress(i, out int c, out int g); return c >= g; }
        public static bool LogroClaimed(int i) => (D.ach & (1 << i)) != 0;
        public static bool LogroCanClaim(int i) => LogroDone(i) && !LogroClaimed(i);
        public static int LogrosToClaim { get { int n = 0; for (int i = 0; i < LogroCount; i++) if (LogroCanClaim(i)) n++; return n; } }
        public static int ClaimLogro(int i) { if (!LogroCanClaim(i)) return 0; D.ach |= 1 << i; D.coins += LogroReward[i]; D.earned += LogroReward[i]; Save(); return LogroReward[i]; }

        // ---- misiones diarias y semanales ----
        struct Mis { public string text; public int stat, goal, reward; public Mis(string t, int st, int g, int r) { text = t; stat = st; goal = g; reward = r; } }   // stat: 0 carreras · 1 victorias · 2 podios · 3 saltos · 4 monedas de la pista · 5 arranques perfectos · 6 monedas ganadas
        static readonly Mis[] DailyPool =
        {
            new Mis("Terminá 3 carreras", 0, 3, 120), new Mis("Ganá 1 carrera", 1, 1, 150), new Mis("Hacé 5 saltos", 3, 5, 100), new Mis("Subí al podio 2 veces", 2, 2, 140),
            new Mis("Recogé 30 monedas en la pista", 4, 30, 110), new Mis("Hacé un arranque perfecto", 5, 1, 130), new Mis("Ganá 400 monedas en carreras", 6, 400, 120)
        };
        static readonly Mis[] WeeklyPool =
        {
            new Mis("Ganá 5 carreras", 1, 5, 600), new Mis("Terminá 15 carreras", 0, 15, 500), new Mis("Subí al podio 8 veces", 2, 8, 550), new Mis("Hacé 40 saltos", 3, 40, 450),
            new Mis("Ganá 3.000 monedas en carreras", 6, 3000, 500), new Mis("Hacé 3 arranques perfectos", 5, 3, 500), new Mis("Recogé 150 monedas en la pista", 4, 150, 450)
        };
        public const int MissionSlots = 3, DailyBonus = 80, WeeklyBonus = 400;
        static int[] pickD, pickW; static int pickDKey = -1, pickWKey = -1;
        /// <summary>Las 3 misiones de hoy (o de la semana): se eligen al azar pero con el día/semana como semilla, así son las mismas todo el período y en todos los celulares.</summary>
        static int[] Picks(bool weekly)
        {
            int key = weekly ? WeekKey : Today;
            if (weekly ? pickWKey != key : pickDKey != key)
            {
                var pool = weekly ? WeeklyPool : DailyPool; var rnd = new System.Random(weekly ? key * 104729 + 7 : key * 7919 + 13); var idx = new System.Collections.Generic.List<int>(); for (int i = 0; i < pool.Length; i++) idx.Add(i);
                var r = new int[MissionSlots]; for (int i = 0; i < MissionSlots; i++) { int k = rnd.Next(idx.Count); r[i] = idx[k]; idx.RemoveAt(k); }
                if (weekly) { pickW = r; pickWKey = key; } else { pickD = r; pickDKey = key; }
            }
            return weekly ? pickW : pickD;
        }
        static int StatValue(bool weekly, int stat)
        {
            var x = D;
            switch (stat) { case 0: return weekly ? x.wRaces : x.dRaces; case 1: return weekly ? x.wWins : x.dWins; case 2: return weekly ? x.wPod : x.dPod; case 3: return weekly ? x.wJumps : x.dJumps; case 4: return weekly ? x.wPick : x.dPick; case 5: return weekly ? x.wPerf : x.dPerf; default: return weekly ? x.wEarn : x.dEarn; }
        }
        static int ClaimMask(bool weekly) => weekly ? D.wClaim : D.dClaim;
        /// <summary>Datos de la misión «slot» (0-2): texto, avance, objetivo y monedas que da (ya con el multiplicador).</summary>
        public static void Mission(bool weekly, int slot, out string text, out int cur, out int goal, out int reward)
        {
            var m = (weekly ? WeeklyPool : DailyPool)[Picks(weekly)[slot]]; text = m.text; goal = m.goal; cur = Mathf.Min(StatValue(weekly, m.stat), goal); reward = Mathf.RoundToInt(m.reward * Multiplier());
        }
        /// <summary>Solo pruebas (-missiondone): completa las misiones del día y deja las semanales a la mitad.</summary>
        public static void DebugFillMissions() { var x = D; x.dRaces = x.dWins = x.dPod = x.dJumps = x.dPick = x.dPerf = x.dEarn = 9999; x.wRaces = 8; x.wWins = 2; x.wPod = 4; x.wJumps = 20; x.wPick = 70; x.wPerf = 1; x.wEarn = 1500; Save(); }
        public static bool MissionClaimed(bool weekly, int slot) => (ClaimMask(weekly) & (1 << slot)) != 0;
        public static bool MissionDone(bool weekly, int slot) { Mission(weekly, slot, out _, out int c, out int g, out _); return c >= g; }
        public static bool MissionCanClaim(bool weekly, int slot) => MissionDone(weekly, slot) && !MissionClaimed(weekly, slot);
        public static int ClaimMission(bool weekly, int slot)
        {
            if (!MissionCanClaim(weekly, slot)) return 0; Mission(weekly, slot, out _, out _, out _, out int a);
            if (weekly) D.wClaim |= 1 << slot; else D.dClaim |= 1 << slot; D.coins += a; D.earned += a; Save(); return a;
        }
        public static int BonusReward(bool weekly) => Mathf.RoundToInt((weekly ? WeeklyBonus : DailyBonus) * Multiplier());
        public static bool BonusClaimed(bool weekly) => (ClaimMask(weekly) & 8) != 0;
        public static bool BonusCanClaim(bool weekly) { int m = ClaimMask(weekly); return (m & 7) == 7 && (m & 8) == 0; }
        public static int ClaimBonus(bool weekly) { if (!BonusCanClaim(weekly)) return 0; int a = BonusReward(weekly); if (weekly) D.wClaim |= 8; else D.dClaim |= 8; D.coins += a; D.earned += a; Save(); return a; }
        public static bool D_HasMult => D.mult > 0;
        public static int MissionsToClaim { get { int n = 0; for (int w = 0; w < 2; w++) { for (int i = 0; i < MissionSlots; i++) if (MissionCanClaim(w == 1, i)) n++; if (BonusCanClaim(w == 1)) n++; } return n; } }
        /// <summary>«5 h 12 min» hasta que se renuevan las misiones (medianoche; el lunes para las semanales).</summary>
        public static string TimeLeft(bool weekly)
        {
            var now = DateTime.Now; var next = now.Date.AddDays(1); if (weekly) { int add = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7; next = now.Date.AddDays(add == 0 ? 7 : add); }
            var t = next - now; return t.TotalHours >= 24 ? $"{(int)t.TotalDays} d {t.Hours} h" : $"{(int)t.TotalHours} h {t.Minutes:00} min";
        }

        // ---- premios ----
        public struct Reward { public int total; public string[] lines; public int[] amounts; public bool recordLap; public int xp, level, levelUps; }
        public static Reward Last;
        static readonly int[] byRank = { 350, 220, 140, 90 };

        /// <summary>Calcula, entrega y guarda el premio de una carrera. rank 1..total; total==1 es contrarreloj.</summary>
        public static Reward AwardRace(int rank, int total, bool dnf, bool fastestLap, float myBestLap, int laps, int pickups = 0, int circuit = 0, int mode = 0)
        {
            var lines = new System.Collections.Generic.List<string>(); var amts = new System.Collections.Generic.List<int>();
            float scale = laps <= 1 ? .6f : laps >= 5 ? 1.5f : 1f; bool record = false;
            void Add(string t, float v) { int a = Mathf.RoundToInt(v * scale); if (a <= 0) return; lines.Add(t); amts.Add(a); }
            if (dnf) Add("No terminaste · participación", 20);
            else if (total <= 1) Add("Contrarreloj completada", 100);
            else Add($"Posición {rank}º de {total}", byRank[Mathf.Clamp(rank - 1, 0, 3)]);
            if (!dnf && fastestLap && total > 1) Add("Vuelta más rápida de la carrera", 50);
            int cc = Mathf.Clamp(circuit, 0, 3); if (!dnf && myBestLap > 0 && (D.bestC[cc] < 0 || myBestLap < D.bestC[cc] - 0.005f)) { if (D.bestC[cc] > 0) Add("Récord personal de vuelta", 60); D.bestC[cc] = myBestLap; if (cc == 0) D.bestLap = myBestLap; record = true; }
            if (pickups > 0) { lines.Add($"Monedas recogidas en el circuito"); amts.Add(pickups); }
            int sum = 0; foreach (var a in amts) sum += a;
            if (D.mult > 0 && sum > 0) { int bonus = Mathf.RoundToInt(sum * (Multiplier() - 1f)); if (bonus > 0) { lines.Add($"Multiplicador de monedas  x{Multiplier().ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}"); amts.Add(bonus); sum += bonus; } }
            // experiencia: se gana en cada carrera (más si ganás o si jugás con power-ups); cada nivel nuevo regala monedas
            int xpBase = dnf ? 10 : total <= 1 ? 40 : new[] { 120, 80, 55, 35 }[Mathf.Clamp(rank - 1, 0, 3)];
            int xp = Mathf.RoundToInt(xpBase * scale) + pickups / 4 + (mode > 0 && !dnf ? 15 : 0); int lvBefore = LevelOf(D.xp); D.xp += xp; int lvAfter = LevelOf(D.xp);
            for (int L = lvBefore + 1; L <= lvAfter; L++) { int ra = LevelReward(L); lines.Add($"¡Subiste al nivel {L}!"); amts.Add(ra); sum += ra; }
            D.picks += pickups; if (!dnf && rank == 1 && total > 1) { D.winC |= 1 << Mathf.Clamp(circuit, 0, 3); D.winM |= 1 << Mathf.Clamp(mode, 0, 2); }
            if (!dnf) { D.dRaces++; D.wRaces++; if (rank == 1 && total > 1) { D.dWins++; D.wWins++; } if (rank <= 3 && total > 1) { D.dPod++; D.wPod++; } }
            D.dEarn += sum; D.wEarn += sum; D.dPick += pickups; D.wPick += pickups;
            D.coins += sum; D.earned += sum; D.races++; if (!dnf && rank == 1 && total > 1) D.wins++; if (!dnf && rank <= 3 && total > 1) D.podiums++; Save();
            Last = new Reward { total = sum, lines = lines.ToArray(), amounts = amts.ToArray(), recordLap = record, xp = xp, level = lvAfter, levelUps = lvAfter - lvBefore }; return Last;
        }
    }
}
