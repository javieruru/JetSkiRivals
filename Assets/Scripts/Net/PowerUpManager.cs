using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using JetSkiRivals.Gameplay;
using JetSkiRivals.Race;
using JetSkiRivals.World;

namespace JetSkiRivals.Net
{
    /// <summary>Un torpedo (kind 2) o un barril soltado (kind 3) en el agua. El servidor lo simula; todos lo dibujan desde la lista de red.</summary>
    public struct Hazard : INetworkSerializable, IEquatable<Hazard>
    {
        public int id; public byte kind, owner; public Vector3 pos; public float yaw;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref id); s.SerializeValue(ref kind); s.SerializeValue(ref owner); s.SerializeValue(ref pos); s.SerializeValue(ref yaw); }
        public bool Equals(Hazard o) => id == o.id && kind == o.kind && owner == o.owner && pos == o.pos && Mathf.Approximately(yaw, o.yaw);
    }

    /// <summary>Modo POWER-UPS. Servidor: reparte objetos al pasar por las cajas, ejecuta los 5 objetos (impulso, torpedo, barril, escudo, oleada) y los golpes.
    /// Todos: dibujan cajas, torpedos, barriles y escudos, y reproducen sonidos y efectos. Las plantillas visuales las deja el constructor de escena.</summary>
    public class PowerUpManager : NetworkBehaviour
    {
        public static PowerUpManager Instance;
        public static float FlashUntil; public static Color FlashCol = Color.red;
        /// <summary>Efectos que sufre ESTE jugador (hasta cuándo, con el reloj del dispositivo): tinta en la pantalla, sin sonido, sin mejoras, giro al revés, frenado.</summary>
        public static float BlindUntil, DeafUntil, BasicUntil, DizzyUntil, AnchorUntil;
        public static void ClientDebuff(int kind, float secs)
        {
            float t = Time.realtimeSinceStartup + secs;
            switch (kind)
            {
                case PowerUps.Blind: BlindUntil = t; TrackFeaturesView.Banner("¡CEGUERA! No ves nada", PowerUps.Col(8), 1.8f); FlashUntil = Time.realtimeSinceStartup + .5f; FlashCol = new Color(.1f, .05f, .2f); break;
                case PowerUps.Deaf: DeafUntil = t; TrackFeaturesView.Banner("¡SORDERA! Sin sonido", PowerUps.Col(9), 1.8f); break;
                case PowerUps.Basic: BasicUntil = t; TrackFeaturesView.Banner("¡BÁSICO! Perdés tus mejoras", PowerUps.Col(10), 1.8f); FlashUntil = Time.realtimeSinceStartup + .5f; FlashCol = new Color(.5f, .6f, .75f); break;
                case PowerUps.Dizzy: DizzyUntil = t; TrackFeaturesView.Banner("¡MAREO! Dirección al revés", PowerUps.Col(14), 1.8f); FlashUntil = Time.realtimeSinceStartup + .5f; FlashCol = new Color(1f, .4f, .8f); break;
                case PowerUps.Anchor: AnchorUntil = t; TrackFeaturesView.Banner("¡ANCLA! Casi parado", PowerUps.Col(13), 1.8f); FlashUntil = Time.realtimeSinceStartup + .5f; FlashCol = new Color(.3f, .45f, .9f); break;
            }
        }
        public static void ClearClientDebuffs() { BlindUntil = DeafUntil = BasicUntil = DizzyUntil = AnchorUntil = 0f; }
        bool wasDeaf;

        public NetworkVariable<int> BoxMask = new NetworkVariable<int>();   // bit i = la caja i está sin reponer
        public NetworkList<Hazard> Hazards;
        public GameObject boxTemplate, torpedoTemplate, mineTemplate, shieldTemplate;
        public Material glow, soft;

        // ---------------- servidor ----------------
        class Srv { public int id, kind, owner, target, idx; public float speed, life, age; public Vector3 pos; public float yaw; }
        class Ghost { public Collider[] a, b; public double until; }
        readonly List<Ghost> ghosts = new List<Ghost>();
        // solo pruebas (-giveitem N -giveat S -noghost): le da un objeto al humano a los S segundos de la largada y registra qué pasa
        public static int TestItem, TestAt = 3; public static bool NoGhost; bool testFired; PlayerSki testMe; double testUntil, testNext;
        readonly List<Srv> srv = new List<Srv>(); double[] boxBack; readonly System.Random rng = new System.Random(); int nextId = 1; float pubT;

        void Awake() { Instance = this; Hazards = new NetworkList<Hazard>(); PowerUps.Build(); }
        public override void OnNetworkSpawn() { Instance = this; if (IsServer) boxBack = new double[PowerUps.Boxes.Length]; }
        public override void OnNetworkDespawn() { ClearClientDebuffs(); RestoreVolume(); }
        void RestoreVolume() { if (!wasDeaf) return; wasDeaf = false; AudioListener.volume = GameAudio.Enabled ? GameAudio.MasterVolume : 0f; }

        public void ServerReset()
        {
            if (!IsServer || !IsSpawned) return;
            srv.Clear(); Hazards.Clear(); BoxMask.Value = 0; if (boxBack != null) Array.Clear(boxBack, 0, boxBack.Length);
            ClearGhosts(); testFired = false; testMe = null;
        }

        static PlayerSki FindSlot(int slot) { foreach (var s in PlayerSki.Registry.All) if (s != null && s.Slot.Value == slot) return s; return null; }
        int IndexOf(int id) { for (int i = 0; i < Hazards.Count; i++) if (Hazards[i].id == id) return i; return -1; }

        // ---- oleada: quien la tira pasa «a través» de los frenados unos segundos (si no, choca por detrás con los que acaba de frenar y pierde velocidad él) ----
        void AddGhost(PlayerSki x, PlayerSki y, double until)
        {
            if (NoGhost || x == null || y == null) return; var ca = x.GetComponentsInChildren<Collider>(); var cb = y.GetComponentsInChildren<Collider>();
            foreach (var p in ca) foreach (var q in cb) if (p != null && q != null) Physics.IgnoreCollision(p, q, true);
            ghosts.Add(new Ghost { a = ca, b = cb, until = until });
        }
        static void SetGhost(Ghost g, bool ignore) { foreach (var p in g.a) foreach (var q in g.b) if (p != null && q != null) Physics.IgnoreCollision(p, q, ignore); }
        void ClearGhosts() { foreach (var g in ghosts) SetGhost(g, false); ghosts.Clear(); }

        /// <summary>A quién va el torpedo: el que va justo adelante del que lo tira; si no hay, o si lo perdió, el rival en carrera más cercano.</summary>
        PlayerSki PickTarget(PlayerSki owner, Vector3 from, bool firstChoiceAhead)
        {
            if (firstChoiceAhead && owner != null) foreach (var o in PlayerSki.Registry.All) if (o != null && o != owner && !o.finishedServer && o.RaceRank.Value == owner.RaceRank.Value - 1) return o;
            PlayerSki best = null; float bd = float.MaxValue;
            foreach (var o in PlayerSki.Registry.All)
            {
                if (o == null || o == owner || o.finishedServer) continue; var d = o.transform.position - from; d.y = 0; if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = o; }
            }
            return best;
        }

        void TestStep(RoomState rs, double now, List<PlayerSki> skis)
        {
            if (TestItem != 0 && !testFired && now > rs.GoTime.Value + TestAt)
            {
                foreach (var s in skis) if (s != null && !s.finishedServer && (testMe == null || s.RaceRank.Value > testMe.RaceRank.Value)) testMe = s;   // el último de la carrera (así tiene a todos adelante)
                if (testMe != null) { testFired = true; testMe.Item.Value = TestItem; testMe.ItemAt.Value = now; testUntil = now + 8; testNext = 0; Debug.Log($"[JSR] PRUEBA doy {PowerUps.Name(TestItem)} a {testMe.Alias.Value} (puesto {testMe.RaceRank.Value}/{skis.Count})"); ServerUse(testMe); }
            }
            if (testMe == null || now > testUntil || now < testNext) return; testNext = now + .25;
            var sb = new System.Text.StringBuilder($"[JSR] PRUEBA t={testUntil - now:0.0} {testMe.Alias.Value}: puesto {testMe.RaceRank.Value} v={testMe.SpeedKmh / 3.6f:0.0}m/s");
            foreach (var o in skis) if (o != null && o != testMe) sb.Append($" | {o.Alias.Value} p{o.RaceRank.Value} v={o.SpeedKmh / 3.6f:0.0} d={(o.transform.position - testMe.transform.position).magnitude:0.0}");
            foreach (var h in srv) if (h.kind == PowerUps.Torpedo) { var tg = h.target >= 0 ? FindSlot(h.target) : null; sb.Append($" || TORPEDO edad={h.age:0.0} v={h.speed:0.0} -> {(tg != null ? tg.Alias.Value.ToString() : "?")} d={(tg != null ? (tg.transform.position - h.pos).magnitude : -1f):0.0}"); }
            Debug.Log(sb.ToString());
        }

        void FixedUpdate()
        {
            if (!IsServer || !IsSpawned) return; var rs = RoomState.Instance; if (rs == null) return;
            if (!(rs.BoxesOn && rs.Phase.Value == 2 && rs.CanDrive)) { if (rs.Phase.Value != 2 && (srv.Count > 0 || Hazards.Count > 0 || BoxMask.Value != 0 || ghosts.Count > 0)) ServerReset(); return; }
            double now = NetworkManager.ServerTime.Time; float dt = Time.fixedDeltaTime; var skis = PlayerSki.Registry.All; var boxes = PowerUps.Boxes;
            for (int gi = ghosts.Count - 1; gi >= 0; gi--) if (now > ghosts[gi].until) { SetGhost(ghosts[gi], false); ghosts.RemoveAt(gi); }
            TestStep(rs, now, skis);

            // --- cajas: se reponen a los pocos segundos; quien pasa sin objeto se lleva uno ---
            int mask = BoxMask.Value, nm = mask; bool turboMode = rs.Mode.Value == 1; int itemMask = rs.ItemMask.Value;
            for (int i = 0; i < boxes.Length; i++) if ((nm & (1 << i)) != 0 && now >= boxBack[i]) nm &= ~(1 << i);
            float r2 = PowerUps.BoxRadius * PowerUps.BoxRadius;
            foreach (var s in skis)
            {
                if (s == null || s.finishedServer || (!turboMode && s.Item.Value != 0)) continue; var sp = s.transform.position;
                for (int i = 0; i < boxes.Length; i++)
                {
                    if ((nm & (1 << i)) != 0) continue; var b = boxes[i]; float dx = b.x - sp.x, dz = b.z - sp.z; if (dx * dx + dz * dz > r2) continue;
                    nm |= 1 << i; boxBack[i] = now + PowerUps.BoxRespawn; FxRpc(7, b, s.Slot.Value);
                    if (turboMode) { s.Ctl.RefillTurbo(); FxRpc(11, b, s.Slot.Value); Debug.Log($"[JSR] CAJA DE TURBO {s.Alias.Value}: turbo lleno"); break; }   // modo TURBO: la caja llena todo el turbo
                    s.Item.Value = PowerUps.Roll(Mathf.Max(1, s.RaceRank.Value) - 1, skis.Count, rng, itemMask); s.ItemAt.Value = now + PowerUps.RevealSecs;
                    Debug.Log($"[JSR] OBJETO {s.Alias.Value} recibe {PowerUps.Name(s.Item.Value)} (puesto {s.RaceRank.Value}/{skis.Count})"); break;
                }
            }
            if (nm != mask) BoxMask.Value = nm;

            // --- torpedos y barriles ---
            pubT += dt; bool pub = pubT >= 1f / 15f; if (pub) pubT = 0f;
            for (int k = srv.Count - 1; k >= 0; k--)
            {
                var h = srv[k]; h.life -= dt; h.age += dt; bool dead = h.life <= 0f; PlayerSki owner = FindSlot(h.owner);
                if (h.kind == PowerUps.Torpedo)
                {
                    var tgt = h.target >= 0 ? FindSlot(h.target) : null;
                    if (tgt == null || tgt.finishedServer) { tgt = PickTarget(owner, h.pos, false); h.target = tgt != null ? tgt.Slot.Value : -1; }   // perdió a su objetivo: busca al más cercano
                    if (tgt == null) { dead = true; Debug.Log($"[JSR] TORPEDO sin nadie a quien perseguir (edad {h.age:0.0}s)"); }
                    else
                    {
                        Vector3 to = tgt.transform.position - h.pos; to.y = 0; float dist = to.magnitude;
                        Vector3 tv = tgt.transform.forward * (tgt.SpeedKmh / 3.6f); tv.y = 0;
                        // va siempre más rápido que su objetivo y, si tarda, acelera: no puede quedarse atrás ni dando vueltas
                        float need = Mathf.Max(PowerUps.TorpedoSpeed, tv.magnitude + PowerUps.TorpedoOver) + Mathf.Max(0f, h.age - 3f) * PowerUps.TorpedoRamp;
                        h.speed = Mathf.MoveTowards(h.speed, Mathf.Min(need, 95f), 70f * dt);
                        Vector3 want = to + tv * Mathf.Clamp(dist / Mathf.Max(h.speed, 1f), 0f, 1.1f);   // apunta adelante de la moto, donde va a estar
                        float turn = PowerUps.TorpedoTurn * (1f + 5f * Mathf.Clamp01(1f - dist / 30f)) + Mathf.Max(0f, h.age - 4f) * 60f;   // de cerca gira cerrado: no orbita alrededor
                        var fw = Quaternion.Euler(0, h.yaw, 0) * Vector3.forward; want.y = 0; float ang = Vector3.SignedAngle(fw, want, Vector3.up); h.yaw += Mathf.Clamp(ang, -turn * dt, turn * dt);
                        fw = Quaternion.Euler(0, h.yaw, 0) * Vector3.forward; h.pos += fw * h.speed * dt; h.pos.y = WaveField.Height(h.pos.x, h.pos.z) + .7f;
                        foreach (var s in skis)
                        {
                            if (s == null || s == owner || s.finishedServer) continue; bool isT = s == tgt;
                            var d = s.transform.position - h.pos; d.y = 0; float rr = isT ? PowerUps.TorpedoHit * 1.4f : PowerUps.TorpedoHit; if (d.sqrMagnitude > rr * rr) continue;
                            if (s.Ctl.Immune && !s.Shield.Value) { if (isT) { FxRpc(9, h.pos, s.Slot.Value); dead = true; Debug.Log($"[JSR] TORPEDO llegó a {s.Alias.Value} pero estaba protegido (edad {h.age:0.0}s)"); break; } continue; }   // llegó a una moto que acababa de recibir un golpe: explota ahí, no se queda dando vueltas
                            HitSki(s, h.pos, owner, "torpedo"); dead = true; Debug.Log($"[JSR] TORPEDO impacto a los {h.age:0.0}s"); break;
                        }
                    }
                }
                else if (h.age >= PowerUps.MineArm || owner == null)
                {
                    foreach (var s in skis)
                    {
                        if (s == null || s.finishedServer || s.Ctl.Immune && !s.Shield.Value) continue;
                        var d = s.transform.position - h.pos; d.y = 0; if (d.sqrMagnitude > PowerUps.MineHit * PowerUps.MineHit) continue;
                        HitSki(s, h.pos, owner, "barril"); dead = true; break;
                    }
                }
                if (dead && h.life <= 0f && h.kind == PowerUps.Torpedo) Debug.Log("[JSR] TORPEDO se acabó el tiempo sin llegar");
                int li = IndexOf(h.id);
                if (dead) { srv.RemoveAt(k); if (li >= 0) Hazards.RemoveAt(li); }
                else if (pub && h.kind == PowerUps.Torpedo && li >= 0) Hazards[li] = new Hazard { id = h.id, kind = (byte)h.kind, owner = (byte)h.owner, pos = h.pos, yaw = h.yaw };
            }
        }

        void HitSki(PlayerSki victim, Vector3 at, PlayerSki by, string what)
        {
            if (victim.Shield.Value) { victim.Shield.Value = false; victim.shieldEnd = 0; FxRpc(6, at, victim.Slot.Value); Debug.Log($"[JSR] GOLPE {what} bloqueado por el escudo de {victim.Alias.Value}"); return; }
            if (!victim.Ctl.Hit(PowerUps.StunSecs)) return;
            Credit(by);
            FxRpc(5, at, victim.Slot.Value); Debug.Log($"[JSR] GOLPE {what} de {(by != null ? by.Alias.Value.ToString() : "?")} a {victim.Alias.Value}");
        }

        static void Credit(PlayerSki by) { if (by != null && !by.IsBot) by.StatRpc(1, 0); }

        /// <summary>Un escudo frena el efecto de un rival: se rompe y listo.</summary>
        bool Blocked(PlayerSki o)
        {
            if (!o.Shield.Value) return false;
            o.Shield.Value = false; o.shieldEnd = 0; FxRpc(6, o.transform.position, o.Slot.Value); return true;
        }

        void DropBarrel(PlayerSki s, float back, float side)
        {
            var tr = s.transform; var pos = tr.position - tr.forward * back + tr.right * side; pos.y = WaveField.Height(pos.x, pos.z) + .3f;
            var h = new Srv { id = nextId++, kind = PowerUps.Barrel, owner = s.Slot.Value, target = -1, life = PowerUps.MineLife, pos = pos, yaw = 0 };
            srv.Add(h); Hazards.Add(new Hazard { id = h.id, kind = (byte)h.kind, owner = (byte)s.Slot.Value, pos = pos, yaw = 0 }); FxRpc(2, pos, s.Slot.Value);
        }

        /// <summary>Usa el objeto de una moto (persona o bot). Solo servidor.</summary>
        public void ServerUse(PlayerSki s)
        {
            if (!IsServer || !IsSpawned || s == null) return; var rs = RoomState.Instance; if (rs == null || !rs.HandItems || rs.Phase.Value != 2 || !rs.CanDrive || s.finishedServer) return;
            int it = s.Item.Value; double now = NetworkManager.ServerTime.Time; if (it == 0 || now < s.ItemAt.Value) return;
            int slot = s.Slot.Value; var tr = s.transform;
            switch (it)
            {
                case PowerUps.Boost: s.Ctl.PadBoost(PowerUps.BoostSecs); FxRpc(0, tr.position, slot); break;
                case PowerUps.Torpedo:
                {
                    PlayerSki tgt = PickTarget(s, tr.position, true);
                    var pos = tr.position + tr.forward * 3.2f; pos.y = WaveField.Height(pos.x, pos.z) + .7f;
                    var h = new Srv { id = nextId++, kind = PowerUps.Torpedo, owner = slot, target = tgt != null ? tgt.Slot.Value : -1, speed = PowerUps.TorpedoSpeed, life = PowerUps.TorpedoLife, pos = pos, yaw = tr.eulerAngles.y, idx = TrackData.NearestGlobal(pos) };
                    srv.Add(h); Hazards.Add(new Hazard { id = h.id, kind = (byte)h.kind, owner = (byte)slot, pos = pos, yaw = h.yaw }); FxRpc(1, pos, slot); break;
                }
                case PowerUps.Barrel: DropBarrel(s, 4.8f, 0f); break;
                case PowerUps.Triple: DropBarrel(s, 4.8f, -1.6f); DropBarrel(s, 8.6f, 1.6f); DropBarrel(s, 12.4f, -1.2f); break;
                case PowerUps.Shield: s.Shield.Value = true; s.shieldEnd = now + PowerUps.ShieldSecs; FxRpc(3, tr.position, slot); break;
                case PowerUps.Storm:
                    FxRpc(4, tr.position, slot);
                    foreach (var o in PlayerSki.Registry.All)
                    {
                        if (o == null || o == s || o.finishedServer || o.RaceRank.Value >= s.RaceRank.Value) continue;   // solo los que van delante
                        if (o.Shield.Value) { o.Shield.Value = false; o.shieldEnd = 0; FxRpc(6, o.transform.position, o.Slot.Value); } else { o.Ctl.Slow(PowerUps.SlowSecs); FxRpc(8, o.transform.position, o.Slot.Value); Credit(s); }
                        AddGhost(s, o, now + PowerUps.GhostSecs);
                    }
                    break;
                case PowerUps.Recharge: s.Ctl.RefillTurbo(); FxRpc(11, tr.position, slot); break;
                case PowerUps.FreeTurbo: s.Ctl.GiveFreeTurbo(PowerUps.FreeTurboSecs); FxRpc(12, tr.position, slot); break;
                case PowerUps.Blind: case PowerUps.Deaf: case PowerUps.Dizzy: case PowerUps.Anchor:
                {
                    var t = PickTarget(s, tr.position, true); FxRpc(13, tr.position, slot);
                    if (t != null && !Blocked(t))
                    {
                        float secs = it == PowerUps.Blind ? PowerUps.BlindSecs : it == PowerUps.Deaf ? PowerUps.DeafSecs : it == PowerUps.Dizzy ? PowerUps.DizzySecs : PowerUps.AnchorSecs;
                        if (it == PowerUps.Dizzy) t.Ctl.MakeDizzy(secs); else if (it == PowerUps.Anchor) t.Ctl.Slow(secs, PowerUps.AnchorK);
                        t.DebuffRpc(it, secs); Credit(s);
                    }
                    break;
                }
                case PowerUps.Basic:
                    FxRpc(13, tr.position, slot);
                    foreach (var o in PlayerSki.Registry.All)
                    {
                        if (o == null || o == s || o.finishedServer || o.RaceRank.Value >= s.RaceRank.Value) continue;   // los que van delante
                        if (Blocked(o)) continue; o.basicEnd = now + PowerUps.BasicSecs; o.DebuffRpc(PowerUps.Basic, PowerUps.BasicSecs); Credit(s);
                    }
                    break;
                case PowerUps.Bolt:
                    foreach (var o in PlayerSki.Registry.All)
                    {
                        if (o == null || o == s || o.finishedServer || o.RaceRank.Value != 1) continue;   // el que va primero
                        FxRpc(10, o.transform.position, o.Slot.Value); HitSki(o, o.transform.position, s, "rayo");
                    }
                    break;
                case PowerUps.Coins: { int n = rng.Next(40, 121); FxRpc(7, tr.position, slot); if (!s.IsBot) s.StatRpc(2, n); break; }
            }
            Debug.Log($"[JSR] OBJETO {s.Alias.Value} usa {PowerUps.Name(it)}"); s.Item.Value = 0; if (!s.IsBot) s.StatRpc(0, 0);
        }

        // ---------------- clientes: efectos ----------------
        static PlayerSki LocalSki() { foreach (var s in PlayerSki.Registry.All) if (s != null && !s.IsBot && s.IsOwner) return s; return null; }

        static void SoundAt(AudioClip c, Vector3 p, bool mine, float vol)
        {
            if (!Application.isPlaying) return; if (mine) { GameAudio.Play(c, vol); return; }
            var cam = Camera.main; float d = cam != null ? Vector3.Distance(cam.transform.position, p) : 30f; float v = vol * Mathf.Clamp01(1.2f - d / 70f); if (v > .02f) GameAudio.Play(c, v);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FxRpc(int what, Vector3 pos, int slot)
        {
            var me = LocalSki(); bool mine = me != null && me.Slot.Value == slot;
            switch (what)
            {
                case 0: SoundAt(GameAudio.Boost, pos, mine, .9f); if (mine) TrackFeaturesView.Banner("¡IMPULSO!", PowerUps.Col(1), 1.0f); break;
                case 1: SoundAt(GameAudio.Launch, pos, mine, .9f); break;
                case 2: SoundAt(GameAudio.Splash, pos, mine, .5f); break;
                case 3: SoundAt(GameAudio.ShieldOn, pos, mine, .8f); if (mine) TrackFeaturesView.Banner("¡ESCUDO!", PowerUps.Col(4), 1.0f); break;
                case 4: SoundAt(GameAudio.Storm, pos, true, .85f); break;
                case 5: Burst(pos, new Color(1f, .55f, .15f), true); SoundAt(GameAudio.Boom, pos, mine, 1f); if (mine) { FlashUntil = Time.realtimeSinceStartup + .55f; FlashCol = new Color(1f, .25f, .1f); TrackFeaturesView.Banner("¡TE DIERON!", UI.UiKit.Bad, 1.5f); } break;
                case 6: Burst(pos, new Color(.45f, .8f, 1f), false); SoundAt(GameAudio.ShieldHit, pos, mine, .9f); if (mine) TrackFeaturesView.Banner("¡TE SALVÓ EL ESCUDO!", PowerUps.Col(4), 1.4f); break;
                case 7: Burst(pos, new Color(1f, .95f, .5f), false, .5f); if (mine) GameAudio.Play(GameAudio.Pickup, .9f); break;
                case 9: Burst(pos, new Color(1f, .55f, .15f), true, .7f); SoundAt(GameAudio.Boom, pos, mine, .7f); break;
                case 8: if (mine) { FlashUntil = Time.realtimeSinceStartup + .6f; FlashCol = new Color(.6f, .35f, 1f); TrackFeaturesView.Banner("¡OLEADA! Vas más lento", PowerUps.Col(5), 1.6f); } break;
                case 10: Burst(pos, new Color(1f, .95f, .5f), true, 1.2f); SoundAt(GameAudio.Boom, pos, mine, 1f); if (mine) { FlashUntil = Time.realtimeSinceStartup + .6f; FlashCol = new Color(1f, .95f, .5f); TrackFeaturesView.Banner("¡RAYO! Te pegó el rayo", UI.UiKit.Bad, 1.5f); } break;
                case 11: Burst(pos, new Color(1f, .55f, .12f), false, .6f); if (mine) { GameAudio.Play(GameAudio.Boost, .8f); TrackFeaturesView.Banner("¡TURBO LLENO!", PowerUps.Col(6), 1.4f); } break;
                case 12: if (mine) { GameAudio.Play(GameAudio.Boost, .8f); TrackFeaturesView.Banner("¡TURBO INFINITO!  5 s", PowerUps.Col(7), 1.8f); } break;
                case 13: SoundAt(GameAudio.Launch, pos, mine, .6f); break;
            }
        }

        void Burst(Vector3 pos, Color c, bool fire, float scale = 1f)
        {
            if (glow == null || soft == null) return; var go = new GameObject("Explosion"); go.transform.position = pos + Vector3.up * .3f;
            ParticleSystem Make(Material m, Color col, float life, float speed, float size, int n, float grav)
            {
                var g = new GameObject("p"); g.transform.SetParent(go.transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = p.main; main.loop = false; main.playOnAwake = false; main.duration = .2f; main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life); main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed); main.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size); main.startColor = col; main.gravityModifier = grav; main.maxParticles = 80; main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = p.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)n) });
                var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = .4f;
                var col2 = p.colorOverLifetime; col2.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }); col2.color = gr;
                var szo = p.sizeOverLifetime; szo.enabled = true; szo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, 1.7f)));
                var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; p.Play(); return p;
            }
            if (fire) Make(glow, c, .7f, 11f * scale, 1.5f * scale, 36, 0f);
            Make(glow, Color.Lerp(c, Color.white, .35f), .45f, 8f * scale, .9f * scale, 22, 0f);
            Make(soft, new Color(.95f, 1f, 1f, .55f), 1.1f, 9f * scale, .9f * scale, 34, 1.4f);
            Destroy(go, 3f);
        }

        // ---------------- clientes: dibujo ----------------
        GameObject[] boxObjs; readonly Dictionary<int, GameObject> hazVis = new Dictionary<int, GameObject>(); readonly List<int> gone = new List<int>();
        int lastItem; bool revealed; float nextTick;

        // sordera: baja todo el volumen mientras dura; si termina la carrera se restaura enseguida
        MaterialPropertyBlock turboTint; int tintMode = -1;
        void ClientEffectsUpdate(RoomState rs, int phase)
        {
            bool deaf = phase == 2 && Time.realtimeSinceStartup < DeafUntil;
            if (!deaf && phase != 2) ClearClientDebuffs();
            if (deaf != wasDeaf) { wasDeaf = deaf; AudioListener.volume = GameAudio.Enabled ? GameAudio.MasterVolume * (deaf ? .05f : 1f) : 0f; }
            if (boxObjs != null && tintMode != rs.Mode.Value)   // las cajas del modo TURBO son naranjas
            {
                tintMode = rs.Mode.Value; if (turboTint == null) turboTint = new MaterialPropertyBlock(); turboTint.Clear(); if (tintMode == 1) { turboTint.SetColor("_BaseColor", new Color(1f, .55f, .12f)); turboTint.SetColor("_EmissionColor", new Color(1f, .5f, .1f) * .9f); }
                foreach (var go in boxObjs) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { if (tintMode == 1) r.SetPropertyBlock(turboTint); else r.SetPropertyBlock(null); }
            }
        }

        void EnsureBoxes()
        {
            if (boxObjs != null || boxTemplate == null) return;
            boxObjs = new GameObject[PowerUps.Boxes.Length];
            for (int i = 0; i < boxObjs.Length; i++) { var g = Instantiate(boxTemplate, transform); g.name = "Caja_" + i; g.SetActive(false); boxObjs[i] = g; }
        }

        void Update()
        {
            var rs = RoomState.Instance; if (rs == null || !IsSpawned) return; bool on = rs.BoxesOn; int phase = rs.Phase.Value; bool show = on && (phase == 1 || phase == 2); float t = Time.time, dt = Time.deltaTime;
            EnsureBoxes(); ClientEffectsUpdate(rs, phase);
            if (boxObjs != null)
            {
                int mask = BoxMask.Value;
                for (int i = 0; i < boxObjs.Length; i++)
                {
                    var go = boxObjs[i]; bool vis = show && (mask & (1 << i)) == 0; if (go.activeSelf != vis) go.SetActive(vis); if (!vis) continue;
                    var b = PowerUps.Boxes[i]; go.transform.position = new Vector3(b.x, WaveField.Height(b.x, b.z) + 1.5f + Mathf.Sin(t * 2f + i) * .18f, b.z); go.transform.rotation = Quaternion.Euler(18f, t * 70f + i * 37f, 12f);
                }
            }
            // torpedos y barriles
            if (!show) { foreach (var kv in hazVis) if (kv.Value) Destroy(kv.Value); hazVis.Clear(); }
            else
            {
                gone.Clear(); foreach (var kv in hazVis) gone.Add(kv.Key);
                for (int i = 0; i < Hazards.Count; i++)
                {
                    var h = Hazards[i]; gone.Remove(h.id);
                    if (!hazVis.TryGetValue(h.id, out var go) || go == null) { var tpl = h.kind == PowerUps.Torpedo ? torpedoTemplate : mineTemplate; if (tpl == null) continue; go = Instantiate(tpl, transform); go.SetActive(true); go.transform.position = h.pos; go.transform.rotation = Quaternion.Euler(0, h.yaw, 0); hazVis[h.id] = go; }
                    if (h.kind == PowerUps.Torpedo) { go.transform.position = Vector3.Lerp(go.transform.position, h.pos, 1f - Mathf.Exp(-22f * dt)); go.transform.rotation = Quaternion.Slerp(go.transform.rotation, Quaternion.Euler(0, h.yaw, 0), 1f - Mathf.Exp(-22f * dt)); }
                    else { go.transform.position = new Vector3(h.pos.x, WaveField.Height(h.pos.x, h.pos.z) + .45f + Mathf.Sin(t * 2.4f + h.id) * .07f, h.pos.z); go.transform.rotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + h.id) * 7f, t * 25f, Mathf.Cos(t * 1.3f + h.id) * 7f); }
                }
                foreach (int id in gone) { if (hazVis[id]) Destroy(hazVis[id]); hazVis.Remove(id); }
            }
            // escudos (burbuja alrededor de la moto)
            if (shieldTemplate != null)
                foreach (var s in PlayerSki.Registry.All)
                {
                    if (s == null) continue; var sh = s.transform.Find("Escudo"); bool want = show && s.Shield.Value;
                    if (want && sh == null) { var g = Instantiate(shieldTemplate, s.transform); g.name = "Escudo"; g.transform.localPosition = new Vector3(0, .5f, 0); g.transform.localRotation = Quaternion.identity; g.SetActive(true); sh = g.transform; }
                    else if (!want && sh != null) Destroy(sh.gameObject);
                    if (sh != null) { float k = 1f + Mathf.Sin(t * 5f) * .03f; bool fading = s.IsServer && NetworkManager.ServerTime.Time > s.shieldEnd - 1.5f; sh.localScale = Vector3.one * (5f * k) * (fading && Mathf.Repeat(t, .3f) < .15f ? .9f : 1f); }
                }
            // sonidos del objeto propio (ruleta y listo)
            var me = LocalSki(); if (me != null && show)
            {
                int it = me.Item.Value; double now = NetworkManager.ServerTime.Time;
                if (it != lastItem) { revealed = false; lastItem = it; }
                if (it != 0 && now < me.ItemAt.Value) { if (t >= nextTick) { nextTick = t + .09f; GameAudio.Play(GameAudio.Tick, .35f, 1.2f + Mathf.Repeat(t * 3f, 1f) * .4f); } }
                else if (it != 0 && !revealed) { revealed = true; GameAudio.Play(GameAudio.Chime, .55f, 1.3f); }
            }
            else { lastItem = 0; revealed = false; }
        }
    }
}
