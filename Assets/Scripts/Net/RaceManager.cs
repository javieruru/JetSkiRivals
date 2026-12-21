using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using JetSkiRivals.Race;

namespace JetSkiRivals.Net
{
    /// <summary>Carrera por circuito. El servidor (anfitrión) cuenta puertas, vueltas, tiempos y posiciones; los clientes solo dibujan lo publicado.</summary>
    public class RaceManager : NetworkBehaviour
    {
        public static RaceManager Instance;
        public const float EndAfterFirst = 25f, HardCap = 480f, QuickEnd = 4.5f;     // tras el primero en llegar quedan 25 s; tope de carrera 8 min

        public class Row { public string alias; public int plat, diff; public float time, best; public bool dnf, disc; }
        public static List<Row> Results = new List<Row>();

        readonly List<Row> departed = new List<Row>();
        int finishedCount; double firstFinishAt = -1; float rankT;

        void Awake() { Instance = this; TrackData.Build(); }
        public override void OnNetworkSpawn() { Instance = this; }

        // ---------------- servidor ----------------
        public void ResetRound()
        {
            if (!IsServer) return;
            finishedCount = 0; firstFinishAt = -1; departed.Clear(); PowerUpManager.Instance?.ServerReset();
            foreach (var p in PlayerSki.Registry.All) if (p != null) p.ServerResetRace();
        }

        public void PlaceOnGrid()
        {
            if (!IsServer) return;
            foreach (var p in PlayerSki.Registry.All)
            {
                if (p == null) continue;
                TrackData.GridSlot(Mathf.Clamp(p.Slot.Value, 0, NetProtocol.MaxSlots - 1), out var pos, out var rot); p.ServerPlaceAt(pos, rot);
            }
            UpdateRanks();   // orden inicial de la parrilla (por cercanía a la primera puerta)
        }

        void FixedUpdate()
        {
            var rs = RoomState.Instance; if (!IsServer || rs == null || rs.Phase.Value < 1 || rs.Phase.Value > 2) return;
            double now = NetworkManager.ServerTime.Time; var skis = PlayerSki.Registry.All;
            if (!rs.CanDrive)
            {
                // cuenta regresiva: todas las motos tienen que estar quietas en su puesto de la parrilla. Si alguna quedó en otro lado (muelle, llegada tardía), se la vuelve a poner
                foreach (var s in skis)
                {
                    if (s == null) continue;
                    TrackData.GridSlot(Mathf.Clamp(s.Slot.Value, 0, NetProtocol.MaxSlots - 1), out var gp, out var gr); var d = s.transform.position - gp; d.y = 0;
                    if (rs.Phase.Value == 1 && d.sqrMagnitude > 2.5f * 2.5f) { Debug.Log($"[JSR] PARRILLA corregida: {s.Alias.Value} estaba a {d.magnitude:F0} m de su puesto"); s.ServerPlaceAt(gp, gr); }
                    s.prevRacePos = s.transform.position;
                }
                return;
            }
            int laps = Mathf.Max(1, rs.Laps.Value);
            foreach (var s in skis)
            {
                if (s == null) continue; var pos = s.transform.position;
                s.trackIdx = TrackData.Nearest(pos, s.trackIdx, 40);
                float lat = Mathf.Abs(TrackData.Lateral(pos, s.trackIdx));
                if (lat > TrackData.OffTrackStart) { var rb = s.GetComponent<Rigidbody>(); rb.AddForce(-rb.linearVelocity * Mathf.Clamp01((lat - TrackData.OffTrackStart) / 12f) * 1.4f, ForceMode.Acceleration); }   // fuera de pista el agua frena
                if (Race.TrackFeatures.InPad(pos)) s.Ctl.PadBoost(Race.TrackFeatures.BoostSecs);   // plataforma de impulso
                if (!s.finishedServer) CheckGate(s, pos, now, laps, rs);
                s.prevRacePos = pos;
            }
            rankT += Time.fixedDeltaTime; if (rankT >= 0.2f) { rankT = 0; UpdateRanks(); }
            bool all = skis.Count > 0; foreach (var s in skis) if (s != null && !s.finishedServer) all = false;
            // si ya llegaron TODAS las personas (aunque falten bots) la carrera termina a los pocos segundos: ganás sin tener que esperar ni frenar
            int humans = 0; bool humansDone = true; double lastHuman = 0; foreach (var s in skis) if (s != null && !s.IsBot) { humans++; if (!s.finishedServer) humansDone = false; else lastHuman = System.Math.Max(lastHuman, s.finishedAtServer); }
            bool quick = humans > 0 && humansDone && now - lastHuman > QuickEnd;
            if (rs.Phase.Value == 2 && (all || quick || (firstFinishAt >= 0 && now - firstFinishAt > EndAfterFirst) || now - rs.GoTime.Value > HardCap)) EndRace(rs);
        }

        void CheckGate(PlayerSki s, Vector3 pos, double now, int laps, RoomState rs)
        {
            int n = TrackData.GateCount; int g = (s.gatesServer + 1) % n;
            Vector3 gp = TrackData.GatePos[g], f = TrackData.GateFwd[g];
            float d0 = Vector3.Dot(s.prevRacePos - gp, f), d1 = Vector3.Dot(pos - gp, f);
            if (!(d0 < 0 && d1 >= 0)) return;
            Vector3 hit = Vector3.Lerp(s.prevRacePos, pos, d0 / (d0 - d1));
            if (Mathf.Abs(Vector3.Dot(hit - gp, TrackData.GateRight[g])) > TrackData.GateHalf) return;
            s.gatesServer++; s.RaceGates.Value = s.gatesServer;
            if (g != 0) return;                                           // la meta es la puerta 0: cierra la vuelta
            double lapStart = s.LapStart.Value; float lap = (float)(now - lapStart);
            if (s.BestLap.Value < 0 || lap < s.BestLap.Value) s.BestLap.Value = lap;
            s.LapStart.Value = now;
            if (s.gatesServer >= laps * n)
            {
                s.finishedServer = true; s.finishedAtServer = now; s.FinishTime.Value = (float)(now - rs.GoTime.Value); s.RaceRank.Value = ++finishedCount;
                if (firstFinishAt < 0) { firstFinishAt = now; rs.NoticeRpc($"¡{s.Alias.Value} ganó la carrera!"); }
            }
        }

        static int Compare(PlayerSki a, PlayerSki b)
        {
            if (a.finishedServer != b.finishedServer) return a.finishedServer ? -1 : 1;
            if (a.finishedServer) return a.FinishTime.Value.CompareTo(b.FinishTime.Value);
            if (a.gatesServer != b.gatesServer) return b.gatesServer.CompareTo(a.gatesServer);
            int n = TrackData.GateCount; float da = (a.transform.position - TrackData.GatePos[(a.gatesServer + 1) % n]).sqrMagnitude, db = (b.transform.position - TrackData.GatePos[(b.gatesServer + 1) % n]).sqrMagnitude;
            return da.CompareTo(db);
        }

        void UpdateRanks()
        {
            var l = new List<PlayerSki>(); foreach (var s in PlayerSki.Registry.All) if (s != null) l.Add(s);
            l.Sort(Compare); for (int i = 0; i < l.Count; i++) if (l[i].RaceRank.Value != i + 1) l[i].RaceRank.Value = i + 1;
        }

        void EndRace(RoomState rs)
        {
            if (rs.Phase.Value == 3) return;
            UpdateRanks();
            var l = new List<PlayerSki>(); foreach (var s in PlayerSki.Registry.All) if (s != null) l.Add(s);
            l.Sort(Compare); var rows = new List<Row>();
            foreach (var s in l) rows.Add(new Row { alias = s.Alias.Value.ToString(), plat = s.Platform.Value, diff = s.Difficulty.Value, time = s.finishedServer ? s.FinishTime.Value : -1, best = s.BestLap.Value, dnf = !s.finishedServer });
            rows.AddRange(departed);
            var sb = new StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var r in rows) sb.Append($"{r.alias}|{r.plat}|{r.diff}|{r.time.ToString("F2", ci)}|{r.best.ToString("F2", ci)}|{(r.dnf ? 1 : 0)}|{(r.disc ? 1 : 0)};");
            rs.Phase.Value = 3; foreach (var p in PlayerSki.Registry.All) if (p != null) { p.Ctl.cmd = default; p.Ready.Value = false; }
            ResultsRpc(sb.ToString());
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ResultsRpc(string raw)
        {
            Results = new List<Row>(); var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var part in raw.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var f = part.Split('|'); if (f.Length < 7) continue;
                float.TryParse(f[3], System.Globalization.NumberStyles.Float, ci, out float t); float.TryParse(f[4], System.Globalization.NumberStyles.Float, ci, out float b); int.TryParse(f[1], out int pl); int.TryParse(f[2], out int df);
                Results.Add(new Row { alias = f[0], plat = pl, diff = df, time = t, best = b, dnf = f[5] == "1", disc = f[6] == "1" });
            }
            GiveReward();
            if (!IsServer) return;
            var sb = new StringBuilder("RESULTADOS"); int i = 1; foreach (var r in Results) sb.Append($" | {i++}. {r.alias} {(r.dnf ? "NO TERMINÓ" : r.time.ToString("F2", ci) + "s")} mejor={r.best.ToString("F2", ci)}{(r.disc ? " (desconectado)" : "")}");
            sb.Append($" | saltitos de ola={JetSkiRivals.Gameplay.JetSkiController.TotalHops}"); UnityEngine.Debug.Log("[JSR] " + sb);
        }

        /// <summary>Premio en monedas de MI carrera (cada dispositivo guarda el suyo). Se entrega una sola vez por carrera.</summary>
        void GiveReward()
        {
            PlayerSki me = null; foreach (var s in PlayerSki.Registry.All) if (s != null && !s.IsBot && s.IsOwner) { me = s; break; }
            if (me == null || Results == null) { Meta.Profile.Last = default; return; }
            int total = Results.Count; int rank = Mathf.Max(1, me.RaceRank.Value); bool dnf = me.FinishTime.Value < 0f; float mine = me.BestLap.Value; bool fastest = mine > 0;
            foreach (var r in Results) if (r.best > 0 && r.best < mine - 0.005f) fastest = false;
            int laps = RoomState.Instance ? RoomState.Instance.Laps.Value : 3;
            int circ = RoomState.Instance ? RoomState.Instance.Circuit.Value : 0;
            var rw = Meta.Profile.AwardRace(rank, total, dnf, fastest, mine, laps, World.TrackFeaturesView.Collected, circ, RoomState.Instance ? RoomState.Instance.Mode.Value : 0);
            if (Meta.Championship.Racing && IsServer && !dnfAll(Results))
            {
                var al = new string[total]; var pl = new int[total]; var dn = new bool[total]; int mi = 0; for (int i = 0; i < total; i++) { al[i] = Results[i].alias; pl[i] = Results[i].plat; dn[i] = Results[i].dnf; if (Results[i].plat != 2 && !Results[i].disc) mi = i; }
                int round = Meta.Championship.Round; int pts = Meta.Championship.RecordRace(al, pl, dn, mi);
                UnityEngine.Debug.Log($"[JSR] COPA carrera {round + 1}/{Meta.Championship.Rounds} ({TrackData.Names[circ]}): +{pts} puntos · tabla TÚ {Meta.Championship.Pts(0)} · Rayo {Meta.Championship.Pts(1)} · Coral {Meta.Championship.Pts(2)} · Tiburón {Meta.Championship.Pts(3)}{(Meta.Championship.Finished ? $" · COPA TERMINADA puesto {Meta.Championship.FinalPos} premio +{Meta.Championship.Prize}" : "")}");
            }
            UnityEngine.Debug.Log($"[JSR] PREMIO {(IsServer ? "anfitrión" : "cliente")} pos={rank}/{total} +{rw.total} monedas (saldo {Meta.Profile.Coins})");
        }

        static bool dnfAll(System.Collections.Generic.List<Row> r) { foreach (var x in r) if (!x.dnf) return false; return true; }

        /// <summary>Un participante sale (desconexión): queda en la tabla como «Desconectado».</summary>
        public void OnSkiGone(PlayerSki s)
        {
            var rs = RoomState.Instance; if (!IsServer || rs == null || !rs.IsSpawned || NetworkManager.ShutdownInProgress || rs.Phase.Value < 1 || rs.Phase.Value > 2) return;
            if (!s.IsBot) departed.Add(new Row { alias = s.Alias.Value.ToString(), plat = s.Platform.Value, time = s.finishedServer ? s.FinishTime.Value : -1, best = s.BestLap.Value, dnf = !s.finishedServer, disc = true });
        }
    }
}
