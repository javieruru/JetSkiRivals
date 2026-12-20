#if JSR_REY_OLA   // Modo reservado para más adelante; no forma parte de la carrera por circuito (no se compila).
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

namespace JetSkiRivals.Net
{
    /// <summary>Rey de la Ola. El servidor (anfitrión) decide corona, embestidas, tiempos y resultado; los clientes solo dibujan.</summary>
    public class KingOfTheWave : NetworkBehaviour
    {
        public static KingOfTheWave Instance;
        public static readonly Vector3 CrownCenter = new Vector3(0, 1.4f, 40f);
        public const float RamCooldown = 4f, ProtectSeconds = 2f, RamWindow = 0.5f, PickupRadius = 2.6f, StealRadius = 2.5f, TieHold = 3f;

        public static bool FreeMode;   // MODO LIBRE: sin corona, sin rivales, sin cronómetro
        public NetworkVariable<int> CarrierSlot = new NetworkVariable<int>(-1);
        public NetworkVariable<bool> Overtime = new NetworkVariable<bool>();

        public class Row { public string alias; public int plat, diff, steals; public float poss; public bool disc, winner; }
        public static List<Row> Results = new List<Row>();

        readonly List<Row> departed = new List<Row>();
        readonly HashSet<int> tiedSlots = new HashSet<int>();
        float holdT, lessThanTwoT, pubT; GameObject crownGo; TrailRenderer trail;

        void Awake() { Instance = this; BuildCrown(); }
        public override void OnNetworkSpawn() { Instance = this; }

        void BuildCrown()
        {
            crownGo = new GameObject("Corona");
            var gold = new Material(Shader.Find("Universal Render Pipeline/Lit")); gold.SetColor("_BaseColor", new Color(1f, .8f, .15f)); gold.SetFloat("_Metallic", .9f); gold.SetFloat("_Smoothness", .8f);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.transform.SetParent(crownGo.transform, false); ring.transform.localScale = new Vector3(.9f, .18f, .9f); Destroy(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = gold;
            for (int i = 0; i < 5; i++)
            {
                var sp = GameObject.CreatePrimitive(PrimitiveType.Cube); sp.transform.SetParent(crownGo.transform, false); Destroy(sp.GetComponent<Collider>());
                float a = i * Mathf.PI * 2 / 5; sp.transform.localPosition = new Vector3(Mathf.Cos(a) * .38f, .3f, Mathf.Sin(a) * .38f); sp.transform.localScale = new Vector3(.14f, .4f, .14f); sp.transform.localRotation = Quaternion.Euler(0, 45, 0); sp.GetComponent<Renderer>().sharedMaterial = gold;
            }
            trail = crownGo.AddComponent<TrailRenderer>(); trail.time = 1.6f; trail.widthMultiplier = .5f; trail.material = gold; trail.emitting = false; trail.startColor = new Color(1, .85f, .2f, .9f); trail.endColor = new Color(1, .85f, .2f, 0);
            crownGo.SetActive(false);
        }

        public static PlayerSki BySlot(int slot) { foreach (var p in PlayerSki.Registry.All) if (p != null && p.Slot.Value == slot) return p; return null; }
        public PlayerSki Carrier => CarrierSlot.Value < 0 ? null : BySlot(CarrierSlot.Value);

        void Update()   // visual local
        {
            var rs = RoomState.Instance; bool show = rs != null && rs.Phase.Value >= 1 && !FreeMode;
            if (crownGo.activeSelf != show) crownGo.SetActive(show);
            if (!show) return;
            var c = Carrier;
            Vector3 target = c != null ? c.transform.position + Vector3.up * 2.1f : CrownCenter + Vector3.up * Mathf.Sin(Time.time * 2f) * .25f;
            if (c != null && !trail.emitting) { trail.Clear(); trail.emitting = true; } else if (c == null) trail.emitting = false;
            crownGo.transform.position = Vector3.Lerp(crownGo.transform.position, target, c != null ? 0.35f : 1f);
            crownGo.transform.Rotate(0, 90 * Time.deltaTime, 0);
        }

        // ---------------- servidor ----------------
        public void ResetRound()
        {
            if (!IsServer) return;
            CarrierSlot.Value = -1; Overtime.Value = false; departed.Clear(); tiedSlots.Clear(); holdT = 0; lessThanTwoT = 0;
            foreach (var p in PlayerSki.Registry.All) if (p != null) p.ServerResetStats();
        }

        public bool TryRam(PlayerSki s, int side)
        {
            var rs = RoomState.Instance; if (!IsServer || rs == null || rs.Phase.Value != 2 || !rs.CanDrive) return false;
            double now = NetworkManager.ServerTime.Time; if (now < s.RamReadyAt.Value) return false;
            side = side < 0 ? -1 : 1; s.RamReadyAt.Value = now + RamCooldown; s.ramWindowEnd = now + RamWindow; s.ramSide = side;
            s.Ctl.Impulse(s.transform.right * side * 11f);
            return true;
        }

        void FixedUpdate()
        {
            var rs = RoomState.Instance; if (!IsServer || rs == null || FreeMode) return;
            if (rs.Phase.Value >= 1 && rs.Phase.Value <= 2) { if (PlayerSki.Registry.All.Count < 2) { lessThanTwoT += Time.fixedDeltaTime; if (lessThanTwoT > 1.5f) Cancel(rs); } else lessThanTwoT = 0; }
            if (rs.Phase.Value != 2 || !rs.CanDrive) return;
            double now = NetworkManager.ServerTime.Time; float dt = Time.fixedDeltaTime;
            var skis = PlayerSki.Registry.All; var carrier = Carrier;
            if (CarrierSlot.Value >= 0 && carrier == null) CarrierSlot.Value = -1;

            if (carrier == null)
            {
                foreach (var s in skis)
                {
                    if (s == null || !Eligible(s)) continue;
                    var d = s.transform.position - CrownCenter; d.y = 0;
                    if (d.magnitude < PickupRadius) { Take(s, now, false); carrier = s; break; }
                }
            }
            else
            {
                carrier.possServer += dt;
                if (Overtime.Value) { holdT += dt; if (holdT >= TieHold) { EndRound(carrier.Slot.Value); return; } }
                if (now >= carrier.ProtectedUntil.Value)
                    foreach (var s in skis)
                    {
                        if (s == null || s == carrier || now > s.ramWindowEnd || !Eligible(s)) continue;
                        var d = carrier.transform.position - s.transform.position; d.y = 0;
                        if (d.magnitude < StealRadius && Vector3.Dot(d.normalized, s.transform.right * s.ramSide) > .35f) { Take(s, now, true); break; }   // solo cuenta la embestida lateral
                    }
            }
            pubT += dt; if (pubT >= .25f) { pubT = 0; foreach (var s in skis) if (s != null) s.Possession.Value = s.possServer; }
            if (!Overtime.Value && now >= rs.RoundEnd.Value) FinishOrTie(rs);
        }

        bool Eligible(PlayerSki s) => !Overtime.Value || tiedSlots.Contains(s.Slot.Value);

        void Take(PlayerSki s, double now, bool steal)
        {
            string from = steal && Carrier != null ? Carrier.Alias.Value.ToString() : null;
            CarrierSlot.Value = s.Slot.Value; s.ProtectedUntil.Value = now + ProtectSeconds; s.ramWindowEnd = 0; holdT = 0;
            if (steal) { s.Steals.Value++; RoomState.Instance?.NoticeRpc($"¡{s.Alias.Value} le robó la corona a {from}!"); }
            else RoomState.Instance?.NoticeRpc($"{s.Alias.Value} tomó la corona");
        }

        void FinishOrTie(RoomState rs)
        {
            float max = 0; foreach (var s in PlayerSki.Registry.All) if (s != null && s.possServer > max) max = s.possServer;
            tiedSlots.Clear(); foreach (var s in PlayerSki.Registry.All) if (s != null && s.possServer >= max - 0.05f) tiedSlots.Add(s.Slot.Value);
            if (tiedSlots.Count > 1)   // empate por el primer puesto: gana quien sostenga 3 s seguidos
            { Overtime.Value = true; CarrierSlot.Value = -1; holdT = 0; rs.NoticeRpc("¡Desempate! Gana quien tenga la corona 3 segundos seguidos"); }
            else EndRound(-1);
        }

        void EndRound(int winnerSlot)
        {
            var rs = RoomState.Instance; if (rs == null || rs.Phase.Value == 3) return;
            var rows = new List<Row>(departed);
            foreach (var s in PlayerSki.Registry.All) if (s != null) { s.Possession.Value = s.possServer; rows.Add(new Row { alias = s.Alias.Value.ToString(), plat = s.Platform.Value, diff = s.Difficulty.Value, poss = s.possServer, steals = s.Steals.Value, winner = s.Slot.Value == winnerSlot }); }
            rows.Sort((a, b) => a.winner != b.winner ? (a.winner ? -1 : 1) : a.poss != b.poss ? b.poss.CompareTo(a.poss) : b.steals.CompareTo(a.steals));
            var sb = new StringBuilder(); foreach (var r in rows) sb.Append($"{r.alias}|{r.plat}|{r.diff}|{r.poss:F1}|{r.steals}|{(r.disc ? 1 : 0)}|{(r.winner ? 1 : 0)};");
            rs.Phase.Value = 3; foreach (var p in PlayerSki.Registry.All) if (p != null) { p.Ctl.cmd = default; p.Ready.Value = false; }
            ResultsRpc(sb.ToString());
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ResultsRpc(string raw)
        {
            Results = new List<Row>();
            foreach (var part in raw.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var f = part.Split('|'); if (f.Length < 7) continue;
                float.TryParse(f[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float poss); int.TryParse(f[1], out int pl); int.TryParse(f[2], out int df); int.TryParse(f[4], out int st);
                Results.Add(new Row { alias = f[0], plat = pl, diff = df, poss = poss, steals = st, disc = f[5] == "1", winner = f[6] == "1" });
            }
        }

        /// <summary>Un participante sale (desconexión). La corona vuelve al centro y su registro queda «Desconectado».</summary>
        public void OnSkiGone(PlayerSki s)
        {
            var rs = RoomState.Instance; if (!IsServer || rs == null || !rs.IsSpawned || NetworkManager.ShutdownInProgress || rs.Phase.Value < 1 || rs.Phase.Value > 2) return;
            if (!s.IsBot) departed.Add(new Row { alias = s.Alias.Value.ToString(), plat = s.Platform.Value, poss = s.possServer, steals = s.Steals.Value, disc = true });
            if (CarrierSlot.Value == s.Slot.Value) { CarrierSlot.Value = -1; holdT = 0; rs.NoticeRpc("El portador se fue: la corona vuelve al centro"); }
            tiedSlots.Remove(s.Slot.Value);
        }

        void Cancel(RoomState rs) { lessThanTwoT = 0; rs.NoticeRpc("Quedó una sola moto: ronda cancelada. Volvés al muelle."); rs.ServerBackToPier(); }
    }
}

#endif
