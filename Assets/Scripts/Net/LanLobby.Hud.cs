using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using JetSkiRivals.Bots;
using JetSkiRivals.Gameplay;
using JetSkiRivals.Inputs;
using JetSkiRivals.Meta;
using JetSkiRivals.Race;
using JetSkiRivals.UI;
using JetSkiRivals.World;
using K = JetSkiRivals.UI.UiKit.Kind;

namespace JetSkiRivals.Net
{
    public partial class LanLobby
    {
        static string Mmss(float s) { s = Mathf.Max(0, s); return $"{(int)(s / 60)}:{(int)(s % 60):00}"; }
        static string Tm(float s) { if (s < 0) return "—"; int m = (int)(s / 60); return $"{m}:{s - m * 60:00.00}"; }

        int hudGates = -1; string banner = ""; float bannerUntil, wrongWayT; Color bannerCol = new Color(1f, .85f, .2f);

        static void Dot(Vector2 p, float size, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(p.x - size / 2, p.y - size / 2, size, size), Texture2D.whiteTexture); GUI.color = old; }

        /// <summary>Rayas blancas que salen de los bordes hacia el centro cuando vas muy rápido (más con turbo): sensación de velocidad. No tapan el centro de la pantalla.</summary>
        void DrawSpeedLines(float W, float H, float kmh, bool turbo)
        {
            if (Event.current.type != EventType.Repaint) return; float k = Mathf.Clamp01((kmh - 62f) / 50f) * (turbo ? 1f : .75f); if (k <= .02f) return;
            var old = GUI.matrix; var oldc = GUI.color; var c = new Vector3(W / 2f, H / 2f, 0f); float R = Mathf.Sqrt(W * W + H * H) * .5f; int n = 26;
            for (int i = 0; i < n; i++)
            {
                float seed = i * 12.9898f, ang = (i / (float)n) * 360f + Mathf.Sin(seed) * 6f; float ph = (Time.unscaledTime * (1.6f + (i % 5) * .35f) + (seed * 7.13f % 1f + 1f)) % 1f;
                float r0 = R * (.58f + .42f * ph * ph), len = R * (.10f + .12f * k) * (.6f + (i % 3) * .25f);
                GUI.matrix = old * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, ang), Vector3.one); GUI.color = new Color(1f, 1f, 1f, k * .22f * (1f - ph * .5f));
                GUI.DrawTexture(new Rect(r0, -1.2f, len, 2.4f), Texture2D.whiteTexture);
            }
            GUI.matrix = old; GUI.color = oldc;
        }

        /// <summary>HUD de carrera: no tapa el centro de la pantalla. Posición, vueltas, tiempos, velocidad/turbo, minimapa y flecha a la próxima puerta.</summary>
        void DrawRound(float W, float H, List<PlayerSki> skis, PlayerSki me)
        {
            var rs = RoomState.Instance; if (rs == null) return; TrackData.Build();
            int laps = Mathf.Max(1, rs.Laps.Value), N = TrackData.GateCount; double now = NM.ServerTime.Time;
            if (LocalInput.LookBack || LocalInput.ForceLookBack) UiKit.Label(new Rect(W / 2 - 130, 146, 260, 26), "◄  MIRANDO ATRÁS", 17, UiKit.Gold, TextAnchor.MiddleCenter, true);
            else if (me != null && Settings.CamFx) DrawSpeedLines(W, H, me.SpeedKmh, me.TurboOn.Value);
            if (me != null && me.FinishTime.Value < 0f && !(LocalInput.LookBack || LocalInput.ForceLookBack))
            {
                // aviso de un rival pegado por detrás (con Q mirás hacia atrás)
                float near = 99f; foreach (var o in skis) { if (o == null || o == me || o.FinishTime.Value >= 0f) continue; var rel = me.transform.InverseTransformPoint(o.transform.position); if (rel.z < -2f && rel.z > -22f && Mathf.Abs(rel.x) < 7f) near = Mathf.Min(near, -rel.z); }
                if (near < 99f) UiKit.Label(new Rect(W / 2 - 170, 146, 340, 26), $"¡RIVAL ATRÁS!  {Mathf.RoundToInt(near)} m", 18, Mathf.PingPong(Time.unscaledTime * 3f, 1f) > .5f ? UiKit.Bad : UiKit.Gold, TextAnchor.MiddleCenter, true);
            }
            var order = new List<PlayerSki>(skis); order.Sort((a, b) => (a.RaceRank.Value == 0 ? 9 : a.RaceRank.Value).CompareTo(b.RaceRank.Value == 0 ? 9 : b.RaceRank.Value));
            // --- posición y clasificación (arriba a la izquierda) ---
            float y = 14;
            if (me != null)
            {
                int rk = Mathf.Max(1, me.RaceRank.Value); UiKit.Panel(new Rect(14, y, 150, 74), true);
                UiKit.Label(new Rect(26, y, 84, 74), rk.ToString(), 64, rk == 1 ? UiKit.Gold : UiKit.White, TextAnchor.MiddleRight, true, true); UiKit.Label(new Rect(112, y + 6, 50, 36), "º", 32, UiKit.Mute, TextAnchor.MiddleLeft); UiKit.Label(new Rect(112, y + 38, 50, 30), "/ " + skis.Count, 20, UiKit.Mute, TextAnchor.MiddleLeft);
                y += 82;
            }
            float lh = 30; UiKit.Panel(new Rect(14, y, 280, 12 + order.Count * lh), true);
            for (int i = 0; i < order.Count; i++)
            {
                var s = order[i]; bool fin = s.FinishTime.Value >= 0; int lap = Mathf.Min(laps, s.RaceGates.Value / N + 1); string info = fin ? Tm(s.FinishTime.Value) : $"V{lap}/{laps}"; bool mine = s == me; float ry = y + 6 + i * lh;
                Dot(new Vector2(30, ry + lh / 2), 12, SkiVisual.Team[Mathf.Clamp(s.ColorIndex.Value, 0, 3)]);
                UiKit.Label(new Rect(44, ry, 170, lh), $"{(s.RaceRank.Value == 0 ? "-" : s.RaceRank.Value.ToString())}. {s.Alias.Value}", 18, mine ? UiKit.Cyan : UiKit.White, TextAnchor.MiddleLeft, mine, false, true); UiKit.Label(new Rect(210, ry, 76, lh), info, 16, UiKit.Mute, TextAnchor.MiddleRight, false);
            }
            double raceT = now - rs.GoTime.Value;
            if (Time.realtimeSinceStartup < PowerUpManager.FlashUntil) { float fa = Mathf.Clamp01((PowerUpManager.FlashUntil - Time.realtimeSinceStartup) / .6f) * .38f; var fc = PowerUpManager.FlashCol; var oc = GUI.color; GUI.color = new Color(fc.r, fc.g, fc.b, fa); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = oc; }
            float ix0 = W >= 1100 ? 304 : W / 2 + 160;
            if (rs.HandItems && me != null) DrawItemSlot(me, ix0, 14);
            else if (rs.Mode.Value == 1) UiKit.Pill(new Rect(ix0, 14, W >= 1100 ? 178 : 236, 40), "NARANJA = TURBO LLENO", 13, PowerUps.Col(6));
            if (rs.BoxesOn && me != null) DrawEffectChips(ix0, rs.HandItems ? 150f : 60f);
            DrawBlindOverlay(W, H);
            if (me != null)
            {
                int gates = me.RaceGates.Value, lapNow = Mathf.Min(laps, gates / N + 1); bool fin = me.FinishTime.Value >= 0;
                if (hudGates != gates) { if (hudGates >= 0 && !fin) { if (gates / N != hudGates / N) { World.GameAudio.Play(World.GameAudio.Tick, .9f); banner = lapNow == laps ? "¡ÚLTIMA VUELTA!" : $"VUELTA {lapNow}"; bannerCol = new Color(1f, .85f, .2f); bannerUntil = Time.realtimeSinceStartup + 2.2f; } } hudGates = gates; }
                if (fin && !finSnd) { finSnd = true; World.GameAudio.Play(World.GameAudio.Chime, 1f); } if (!fin) finSnd = false;
                if (fin) { int rk = me.RaceRank.Value; bool alone = skis.Count <= 1; banner = alone ? "¡META!  " + Tm(me.FinishTime.Value) : rk == 1 ? "¡GANASTE!  " + Tm(me.FinishTime.Value) : $"¡META!  {rk}º puesto"; bannerCol = !alone && rk == 1 ? UiKit.Gold : UiKit.Good; bannerUntil = Time.realtimeSinceStartup + .5f; }
                UiKit.Pill(new Rect(W / 2 - 150, 12, 300, 74), "", 10); UiKit.Label(new Rect(W / 2 - 150, 12, 300, 38), $"VUELTA {lapNow}/{laps}", 28, UiKit.Gold, TextAnchor.MiddleCenter, true, true);
                UiKit.Label(new Rect(W / 2 - 150, 46, 300, 36), Tm(fin ? me.FinishTime.Value : (float)Mathf.Max(0, (float)raceT)), 26, UiKit.White, TextAnchor.MiddleCenter);
                if (Time.realtimeSinceStartup < bannerUntil) UiKit.Label(new Rect(W / 2 - 360, H * .22f, 720, 70), banner, 52, bannerCol, TextAnchor.MiddleCenter, true, true);
                // --- velocímetro y turbo (abajo a la izquierda) ---
                float bx = LocalInput.IsTouchDevice ? W / 2 - 146 : 14, by = H - 150; UiKit.Panel(new Rect(bx, by, 292, 136), true);
                UiKit.Label(new Rect(bx + 18, by + 4, 170, 60), Mathf.RoundToInt(me.SpeedKmh).ToString(), 52, UiKit.White, TextAnchor.MiddleRight, true, true); UiKit.Label(new Rect(bx + 192, by + 22, 90, 36), "km/h", 20, UiKit.Mute, TextAnchor.MiddleLeft);
                bool tOn = me.TurboOn.Value, tLock = me.TurboLocked.Value; var tc = tLock ? new Color(.55f, .6f, .68f) : tOn ? Color.Lerp(UiKit.Orange, UiKit.Gold, Mathf.PingPong(Time.time * 4f, 1f)) : UiKit.Cyan;
                UiKit.Bar(new Rect(bx + 16, by + 70, 260, 26), me.TurboLevel.Value, tc); UiKit.Label(new Rect(bx + 16, by + 70, 260, 26), tLock ? "RECARGANDO · soltá y apretá de nuevo" : tOn ? "¡TURBO!" : "TURBO", tLock ? 13 : 15, new Color(.02f, .07f, .12f), TextAnchor.MiddleCenter, true, false, false);
                float lapT = (float)(now - me.LapStart.Value); if (fin || raceT < 0) lapT = 0;
                UiKit.Label(new Rect(bx + 16, by + 102, 270, 26), $"Vuelta {Tm(lapT)}    Mejor {Tm(me.BestLap.Value)}", 16, UiKit.Mute, TextAnchor.MiddleLeft, false);
                if (!fin && raceT > 3) { int idx = TrackData.NearestGlobal(me.transform.position); bool wrong = me.SpeedKmh > 8f && Vector3.Dot(me.transform.forward, TrackData.Tan[idx]) < -.3f; wrongWayT = wrong ? wrongWayT + Time.deltaTime : 0; }
                if (wrongWayT > 1.2f) UiKit.Label(new Rect(W / 2 - 300, H * .36f, 600, 70), "¡CONTRAMANO!", 54, UiKit.Bad, TextAnchor.MiddleCenter, true, true);
                if (!fin) DrawGateMarker(W, H, me, N);
                if (Time.realtimeSinceStartup < World.TrackFeaturesView.BannerUntil) UiKit.Label(new Rect(W / 2 - 360, H * .31f, 720, 60), World.TrackFeaturesView.BannerText, 40, World.TrackFeaturesView.BannerCol, TextAnchor.MiddleCenter, true, true);
                UiKit.Pill(new Rect(bx, by - 44, 150, 36), "", 8); UiKit.Label(new Rect(bx, by - 44, 150, 36), Gold("●") + "  " + World.TrackFeaturesView.Collected, 22, UiKit.White, TextAnchor.MiddleCenter, true);
            }
            DrawMinimap(W, skis, me);
        }

        /// <summary>Marca la próxima puerta: encima de ella si está a la vista; si no, una flecha en el borde de la pantalla.</summary>
        void DrawGateMarker(float W, float H, PlayerSki me, int N)
        {
            var cam = Camera.main; if (cam == null) return; int g = (me.RaceGates.Value + 1) % N;
            Vector3 world = TrackData.GatePos[g] + Vector3.up * 6f; Vector3 sp = cam.WorldToScreenPoint(world); bool behind = sp.z < 0;
            Vector2 gp = new Vector2(sp.x, Screen.height - sp.y) / scale; bool off = behind || gp.x < 30 || gp.x > W - 30 || gp.y < 30 || gp.y > H - 30;
            float dist = (TrackData.GatePos[g] - me.transform.position).magnitude; gp.y = Mathf.Max(gp.y, 150f);   // por debajo del cartel de vuelta
            if (!off)
            {
                UiKit.Label(new Rect(gp.x - 90, gp.y - 44, 180, 36), g == 0 ? "META" : "PUERTA " + g, 22, UiKit.Cyan, TextAnchor.MiddleCenter, true, true);
                UiKit.Label(new Rect(gp.x - 90, gp.y - 12, 180, 36), "▼", 30, UiKit.Cyan, TextAnchor.MiddleCenter); UiKit.Label(new Rect(gp.x - 90, gp.y + 22, 180, 28), $"{Mathf.RoundToInt(dist)} m", 18, UiKit.White, TextAnchor.MiddleCenter);
            }
            else
            {
                Vector2 c = new Vector2(W / 2, H / 2), d = gp - c; if (behind) d = -d; d.Normalize(); Vector2 p = c + d * Mathf.Min(W, H) * .42f;
                float rot = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; var m = GUI.matrix; GUIUtility.RotateAroundPivot(rot, p); UiKit.Label(new Rect(p.x - 25, p.y - 25, 50, 50), "➤", 32, UiKit.Cyan, TextAnchor.MiddleCenter); GUI.matrix = m;
            }
        }

        void DrawMinimap(float W, List<PlayerSki> skis, PlayerSki me)
        {
            TrackData.Bounds2D(out var mn, out var mx); float bw = 190, bh = 150; var box = new Rect(W - bw - 14, 112, bw, bh); UiKit.Panel(box, true);
            Vector2 size = mx - mn; float k = Mathf.Min((bw - 24) / size.x, (bh - 24) / size.y); Vector2 off = new Vector2(box.x + (bw - size.x * k) / 2, box.y + (bh - size.y * k) / 2);
            System.Func<Vector3, Vector2> map = p => new Vector2(off.x + (p.x - mn.x) * k, off.y + (mx.y - p.z) * k);
            UiKit.Label(new Rect(box.x - 40, box.yMax + 1, bw + 40, 20), (Championship.Racing ? $"COPA {Championship.Round + 1}/{Championship.Rounds} · " : "") + TrackData.Names[TrackData.Current], 13, UiKit.Mute, TextAnchor.MiddleRight, true);
            for (int i = 0; i < TrackData.Pts.Length; i += 3) Dot(map(TrackData.Pts[i]), 3f, new Color(1, 1, 1, .7f));
            TrackFeatures.Build(); foreach (var z in TrackFeatures.Pads) Dot(map(z.c), 6f, new Color(.3f, .95f, 1f)); foreach (var z in TrackFeatures.Ramps) Dot(map(z.c), 7f, new Color(1f, .5f, .1f));
            if (RoomState.Instance != null && RoomState.Instance.BoxesOn) { PowerUps.Build(); var bc = RoomState.Instance.Mode.Value == 1 ? new Color(1f, .6f, .15f, .95f) : new Color(1f, 1f, .55f, .95f); foreach (var b in PowerUps.Boxes) Dot(map(b), 3.5f, bc); }
            Dot(map(TrackData.GatePos[0]), 8f, UiKit.Gold);
            foreach (var s in skis) { bool mine = s == me; Dot(map(s.transform.position), mine ? 13f : 9f, mine ? Color.white : Color.black); Dot(map(s.transform.position), mine ? 9f : 6f, SkiVisual.Team[Mathf.Clamp(s.ColorIndex.Value, 0, 3)]); }
        }

        static void Box(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

        /// <summary>Modo power-ups: el objeto que llevo en la mano (la ruleta gira un instante al agarrar una caja).</summary>
        void DrawItemSlot(PlayerSki me, float x, float y)
        {
            double now = NM.ServerTime.Time; int it = me.Item.Value; bool rolling = it != 0 && now < me.ItemAt.Value; var r = new Rect(x, y, 96, 96); UiKit.Card(r, it != 0 && !rolling);
            if (it == 0) { UiKit.Label(new Rect(r.x, r.y + 18, r.width, 26), "OBJETO", 16, UiKit.Mute, TextAnchor.MiddleCenter); UiKit.Label(new Rect(r.x, r.y + 44, r.width, 40), "Pasá por\nuna caja", 14, UiKit.Mute, TextAnchor.MiddleCenter, false, false, false); }
            else
            {
                int show = rolling ? 1 + ((int)(Time.time * 14f) % 15) : it; var pc = PowerUps.Col(show); string pn = rolling ? "..." : PowerUps.Name(it);
                UiKit.Disc(new Vector2(r.center.x, r.y + 36), 29, new Color(pc.r, pc.g, pc.b, .25f)); UiKit.Icon(new Rect(r.x + 24, r.y + 12, r.width - 48, 48), UiKit.ItemIcon(show), pc);
                UiKit.Label(new Rect(r.x, r.y + 64, r.width, 28), pn, pn.Length > 8 ? 13 : 17, pc, TextAnchor.MiddleCenter);
                if (!rolling) UiKit.Label(new Rect(r.x - 10, r.yMax + 1, r.width + 20, 22), LocalInput.IsTouchDevice ? "tocá OBJETO" : "ESPACIO / E", 14, UiKit.Mute, TextAnchor.MiddleCenter, false);
            }
            if (me.Shield.Value) UiKit.Pill(new Rect(x, y + 98, 160, 30), "ESCUDO ACTIVO", 14, PowerUps.Col(4));
            if (me.Stunned.Value) UiKit.Pill(new Rect(x, y + 98, 160, 30), "¡GOLPEADO!", 15, UiKit.Bad);
        }

        /// <summary>Efectos de power-ups que me afectan ahora (cada uno con los segundos que quedan).</summary>
        void DrawEffectChips(float x, float y)
        {
            float t = Time.realtimeSinceStartup; void Chip(string txt, float until, int id) { float left = until - t; if (left <= 0f) return; UiKit.Pill(new Rect(x, y, 170, 30), $"{txt}  {Mathf.CeilToInt(left)} s", 14, PowerUps.Col(id)); y += 34; }
            Chip("SIN MEJORAS", PowerUpManager.BasicUntil, 10); Chip("MAREO", PowerUpManager.DizzyUntil, 14); Chip("ANCLA", PowerUpManager.AnchorUntil, 13); Chip("SORDERA", PowerUpManager.DeafUntil, 9); Chip("CEGUERA", PowerUpManager.BlindUntil, 8);
        }

        /// <summary>CEGUERA: manchas de tinta que tapan la pantalla (se van aclarando al final).</summary>
        void DrawBlindOverlay(float W, float H)
        {
            float left = PowerUpManager.BlindUntil - Time.realtimeSinceStartup; if (left <= 0f || Event.current.type != EventType.Repaint) return;
            float a = Mathf.Clamp01(left / 1.2f); var old = GUI.color; GUI.color = new Color(.05f, .03f, .12f, .42f * a); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = old;
            for (int i = 0; i < 11; i++)
            {
                float fx = Mathf.Abs(Mathf.Sin(i * 12.9898f + 1.3f)), fy = Mathf.Abs(Mathf.Sin(i * 78.233f + .7f)), fr = .5f + Mathf.Abs(Mathf.Sin(i * 4.1f)) * .6f;
                float grow = Mathf.Clamp01((PowerUps.BlindSecs - left) / .35f + .35f); float rad = Mathf.Min(W, H) * .22f * fr * Mathf.Min(1f, grow);
                var c = new Vector2(W * (.08f + .84f * fx), H * (.1f + .8f * fy)); UiKit.Disc(c, rad, new Color(.07f, .04f, .16f, .93f * a)); UiKit.Disc(c + new Vector2(rad * .25f, -rad * .3f), rad * .18f, new Color(.4f, .3f, .6f, .35f * a));
            }
        }

        bool finSnd; float podiumCoins = -1;

        /// <summary>Tabla acumulada de la copa, debajo de los resultados del podio.</summary>
        void DrawCupStanding(Rect r)
        {
            UiKit.Card(r, false); int round = Championship.Round; bool fin = Championship.Finished;
            UiKit.Label(new Rect(r.x + 16, r.y + 6, r.width - 32, 26), $"COPA CARIBE  ·  carrera {round + 1} de {Championship.Rounds}  ·  {TrackData.Names[Championship.Order[round]]}", 15, UiKit.Gold, TextAnchor.MiddleLeft);
            var ord = Championship.Standing(); float rh = Mathf.Min(30f, (r.height - 70) / 4f);
            for (int i = 0; i < ord.Length; i++)
            {
                int who = ord[i]; bool me = who == 0; float yy = r.y + 36 + i * rh;
                UiKit.Label(new Rect(r.x + 16, yy, 40, rh), (i + 1) + "º", 18, i == 0 ? UiKit.Gold : UiKit.White, TextAnchor.MiddleLeft);
                UiKit.Label(new Rect(r.x + 56, yy, r.width - 230, rh), me ? "Vos" : Championship.Racer[who] + " · BOT", 18, me ? UiKit.Cyan : UiKit.White, TextAnchor.MiddleLeft, me, false, true);
                UiKit.Label(new Rect(r.xMax - 170, yy, 154, rh), Championship.Pts(who) + " pts" + (me ? $"   +{Championship.MyPts(round)}" : ""), 18, me ? UiKit.Good : UiKit.White, TextAnchor.MiddleRight);
            }
            string foot = fin ? (Championship.FinalPos == 1 ? "¡Ganaste la copa!" : $"Terminaste {Championship.FinalPos}º en la copa") + $"  ·  premio +{Cn(Championship.Prize)}" : "Siguiente: " + TrackData.Names[Championship.Order[Mathf.Min(round + 1, Championship.Rounds - 1)]];
            UiKit.Label(new Rect(r.x + 16, r.yMax - 30, r.width - 32, 26), foot, 16, fin ? UiKit.Gold : UiKit.Mute, TextAnchor.MiddleLeft);
        }
        /// <summary>Resultados: tabla, premio en monedas con desglose y botones. El premio ya se guardó (RaceManager.GiveReward).</summary>
        void DrawPodium(float W, float H, bool host, PlayerSki me, List<PlayerSki> skis)
        {
            float pw = Mathf.Min(980, W - 40), ph = Mathf.Min(560, H - 40); var r = new Rect(W / 2 - pw / 2, H / 2 - ph / 2, pw, ph); UiKit.Panel(r);
            float lx = r.x + 30, tw = pw * .57f, cy = r.y + 20;
            UiKit.Label(new Rect(lx, cy, pw - 60, 52), "¡CARRERA TERMINADA!", 40, UiKit.Gold, TextAnchor.MiddleLeft, true, true); cy += 62;
            UiKit.Label(new Rect(lx, cy, 50, 26), "#", 15, UiKit.Mute); UiKit.Label(new Rect(lx + 50, cy, 220, 26), "PILOTO", 15, UiKit.Mute); UiKit.Label(new Rect(lx + 340, cy, 110, 26), "TIEMPO", 15, UiKit.Mute); UiKit.Label(new Rect(lx + 455, cy, 130, 26), "MEJOR VUELTA", 15, UiKit.Mute); cy += 28;
            int pos = 1; foreach (var row in RaceManager.Results)
            {
                var rr = new Rect(lx - 6, cy, tw + 40, 40); bool win = pos == 1 && !row.dnf; if (win) UiKit.Card(rr, true);
                var col = win ? UiKit.Gold : UiKit.White; string nm = row.alias + (row.plat == 2 ? $" ({BotProfile.Label((BotDifficulty)row.diff)})" : "") + (row.disc ? " · desconectado" : "");
                UiKit.Label(new Rect(lx, cy, 50, 40), row.dnf ? "-" : pos.ToString(), 22, col, TextAnchor.MiddleLeft); UiKit.Label(new Rect(lx + 50, cy, 290, 40), nm, 19, col, TextAnchor.MiddleLeft, true, false, true);
                UiKit.Label(new Rect(lx + 340, cy, 110, 40), row.dnf ? "No terminó" : Tm(row.time), 20, col, TextAnchor.MiddleLeft, false); UiKit.Label(new Rect(lx + 455, cy, 130, 40), Tm(row.best), 20, col, TextAnchor.MiddleLeft, false);
                cy += 44; pos++;
            }
            if (Championship.Racing) DrawCupStanding(new Rect(lx - 6, r.y + 300, tw + 14, ph - 320));
            else if (Profile.Last.xp > 0)
            {
                var xr = new Rect(lx - 6, r.y + ph - 128, tw + 14, 96); UiKit.Card(xr, Profile.Last.levelUps > 0); Profile.XpInLevel(out int xcur, out int xneed);
                UiKit.Label(new Rect(xr.x + 18, xr.y + 6, 220, 32), "NIVEL " + Profile.Last.level, 26, UiKit.Gold, TextAnchor.MiddleLeft, true, true);
                UiKit.Label(new Rect(xr.x + 150, xr.y + 8, xr.width - 168, 28), Profile.Last.levelUps > 0 ? "¡SUBISTE DE NIVEL!  +" + Profile.Last.xp + " XP" : "+" + Profile.Last.xp + " XP en esta carrera", 18, Profile.Last.levelUps > 0 ? UiKit.Good : UiKit.White, TextAnchor.MiddleRight);
                UiKit.Bar(new Rect(xr.x + 18, xr.y + 48, xr.width - 36, 20), xcur / (float)xneed, UiKit.Cyan); UiKit.Label(new Rect(xr.x + 18, xr.y + 48, xr.width - 36, 20), $"{xcur} / {xneed} XP", 14, UiKit.White, TextAnchor.MiddleCenter, true, false, false);
            }
            // --- premio ---
            float px = r.x + pw * .60f + 20, pwid = pw * .40f - 50, py = r.y + 86; var rw = Profile.Last;
            UiKit.Card(new Rect(px, py, pwid, 330), false); UiKit.Label(new Rect(px + 20, py + 10, pwid - 40, 30), "TU PREMIO", 16, UiKit.Mute);
            if (rw.lines != null && rw.lines.Length > 0)
            {
                float yy = py + 44; for (int i = 0; i < rw.lines.Length; i++) { UiKit.Label(new Rect(px + 20, yy, pwid - 120, 28), rw.lines[i], 16, UiKit.White, TextAnchor.MiddleLeft, false); UiKit.Label(new Rect(px + pwid - 110, yy, 90, 28), "+" + Cn(rw.amounts[i]), 18, UiKit.Gold, TextAnchor.MiddleRight); yy += 30; }
                if (rw.recordLap) { UiKit.Label(new Rect(px + 20, yy, pwid - 40, 26), "¡Nueva mejor vuelta personal!", 15, UiKit.Good, TextAnchor.MiddleLeft); yy += 28; }
                if (podiumCoins < 0) podiumCoins = 0; podiumCoins = Mathf.MoveTowards(podiumCoins, rw.total, Mathf.Max(30f, rw.total * .6f) * Time.unscaledDeltaTime);
                UiKit.Label(new Rect(px + 20, py + 232, pwid - 40, 56), Gold("●") + " +" + Cn(Mathf.RoundToInt(podiumCoins)), 44, UiKit.White, TextAnchor.MiddleCenter, true, true);
                UiKit.Label(new Rect(px + 20, py + 292, pwid - 40, 28), "Saldo: " + Cn(Profile.Coins) + " monedas", 18, UiKit.Mute, TextAnchor.MiddleCenter, false);
            }
            else UiKit.Label(new Rect(px + 20, py + 60, pwid - 40, 60), "Sin premio en esta carrera.", 18, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
            // --- botones ---
            float by = r.yMax - 28 - 60, bw = (pwid - 12) / 2;
            if (me != null)
            {
                if (host)
                {
                    string wait = ""; foreach (var s in skis) if (!s.IsBot && s.OwnerClientId != NetworkManager.ServerClientId && !s.Ready.Value) wait = "Esperando a " + s.Alias.Value;
                    if (practice && Championship.Racing)
                    {
                        if (!Championship.Finished) { if (UiKit.Button(new Rect(px, by - 66, pwid, 56), "SIGUIENTE CARRERA", K.Orange, true, 24, TrackData.Names[Championship.Order[Mathf.Min(Championship.Round + 1, Championship.Rounds - 1)]])) NextCupRace(); }
                        else UiKit.Label(new Rect(px, by - 66, pwid, 56), Championship.FinalPos == 1 ? "¡CAMPEÓN!" : "COPA TERMINADA", 26, UiKit.Gold, TextAnchor.MiddleCenter, true, true);
                    }
                    else if (UiKit.Button(new Rect(px, by - 66, pwid, 56), "REVANCHA", K.Orange, wait == "", 26)) { podiumCoins = -1; RoomState.Instance.ServerRematch(); }
                    if (wait != "") UiKit.Label(new Rect(px, by - 94, pwid, 26), wait, 16, UiKit.Gold, TextAnchor.MiddleCenter);
                    if (!practice && UiKit.Button(new Rect(px, by, bw, 52), "AL MUELLE", K.Dark, true, 17)) { podiumCoins = -1; RoomState.Instance.ServerBackToPier(); }
                }
                else if (UiKit.Button(new Rect(px, by - 66, pwid, 56), me.Ready.Value ? "CANCELAR REVANCHA" : "REVANCHA", me.Ready.Value ? K.Dark : K.Orange, true, 24)) me.SetReadyServerRpc(!me.Ready.Value);
            }
            if (UiKit.Button(new Rect(host && !practice ? px + bw + 12 : px, by, host && !practice ? bw : pwid, 52), "SALIR", K.Ghost, true, 17)) { podiumCoins = -1; Leave(); }
        }
    }
}
