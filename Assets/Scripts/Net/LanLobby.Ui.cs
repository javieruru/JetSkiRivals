using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using JetSkiRivals.Bots;
using JetSkiRivals.Gameplay;
using JetSkiRivals.Inputs;
using JetSkiRivals.Race;
using JetSkiRivals.Meta;
using JetSkiRivals.UI;
using JetSkiRivals.World;
using K = JetSkiRivals.UI.UiKit.Kind;

namespace JetSkiRivals.Net
{
    /// <summary>Pantallas nuevas: menú principal con moto de vitrina, carrera/contrarreloj, LAN, tienda y garaje, ajustes y sala previa.</summary>
    public partial class LanLobby
    {
        public GameObject vitrina;           // moto de exhibición (la fija BuildBayScene)
        int shopTab, shopFx; bool confirmReset; float confirmUntil; float coinShown = -1;
        readonly string[] lapLabels = { "1", "3", "5" }; readonly int[] lapVals = { 1, 3, 5 };
        static string Cn(int v) => UiKit.Money(v);
        static string Gold(string s) => "<color=#FFD21F>" + s + "</color>";

        void ShowroomUpdate()
        {
            if (vitrina != null) { bool want = !InSession; if (vitrina.activeSelf != want) vitrina.SetActive(want); var v = vitrina.GetComponent<SkiVitrina>(); if (v) { v.colorIndex = colorPref; v.turboPreview = screen == Screen_.Shop && shopFx == 1; } }
            MenuCamera.Mode = screen == Screen_.Piloto ? 3 : screen == Screen_.Shop ? (shopFx == 1 ? 2 : 1) : 0;
        }

        void CoinsPill(float W)
        {
            if (coinShown < 0) coinShown = Profile.Coins; coinShown = Mathf.MoveTowards(coinShown, Profile.Coins, Mathf.Max(8f, Mathf.Abs(Profile.Coins - coinShown) * 3f) * Time.unscaledDeltaTime);
            UiKit.Pill(new Rect(W - 250, 20, 226, 50), Gold("●") + "  " + Cn(Mathf.RoundToInt(coinShown)), 26, UiKit.White, TextAnchor.MiddleCenter);
        }

        void DrawMenus(float W, float H)
        {
            ShowroomUpdate(); if (screen == Screen_.Menu || screen == Screen_.Jugar) UiKit.NavyShade(new Rect(0, 0, Mathf.Max(W * .5f, 640), H)); else UiKit.LeftShade(new Rect(0, 0, Mathf.Max(W * .62f, 700), H)); CoinsPill(W);
            switch (screen)
            {
                case Screen_.Menu: MainMenu(W, H); break;
                case Screen_.Solo: SoloMenu(W, H); break;
                case Screen_.Lan: LanMenu(W, H); break;
                case Screen_.Shop: ShopMenu(W, H); break;
                case Screen_.Settings: SettingsMenu(W, H); break;
                case Screen_.Piloto: PilotMenu(W, H); break;
                case Screen_.Controls: ControlsMenu(W, H); break;
                case Screen_.Logros: LogrosMenu(W, H); break;
                case Screen_.Misiones: MisionesMenu(W, H); break;
                case Screen_.Jugar: JugarMenu(W, H); break;
                case Screen_.Copa: CopaMenu(W, H); break;
            }
            if (screen == Screen_.Menu || screen == Screen_.Solo || screen == Screen_.Jugar) TimePicker(W, H);
        }

        void TimePicker(float W, float H)
        {
            float w = Mathf.Min(560, W - 80), x = W - w - 30, y0 = H - 118;
            if (screen == Screen_.Solo) { float pw = Mathf.Min(W - 80, 1120); x = 40 + 30 + 500 + 34; w = 40 + pw - 30 - x; y0 = H - 144; }   // dentro del panel, bajo el selector de circuito
            UiKit.Label(new Rect(x, y0, w, 24), "HORA DEL DÍA", 16, UiKit.Mute, TextAnchor.MiddleLeft);
            int sel = UiKit.Seg(new Rect(x, y0 + 26, w, 54), Settings.TodNames, Settings.Tod, 19); if (sel != Settings.Tod) Settings.Tod = sel;
        }

        // ---------------------------------------------------------------- principal
        int menuSel; Screen_ menuSelScreen = (Screen_)(-1); Vector2 menuMouse; string menuKeys = ""; float menuKeyAt = 5f;

        /// <summary>Teclas del menú: ↑ ↓ (o W S) mueven la selección y Enter/Espacio la acepta. Devuelve true en el evento en que se aprieta Enter.</summary>
        bool MenuNav(int n)
        {
            if (menuSelScreen != screen) { menuSelScreen = screen; menuSel = 0; }
            var e = Event.current;
            if (menuKeys.Length > 0 && e.type == EventType.Repaint && Time.unscaledTime > menuKeyAt && !Updater.ModalOn)   // solo pruebas (-menukeys de): d = abajo, u = arriba, e = Enter
            {
                char k = menuKeys[0]; menuKeys = menuKeys.Substring(1); menuKeyAt = Time.unscaledTime + 1.3f;
                if (k == 'd') menuSel = (menuSel + 1) % n; else if (k == 'u') menuSel = (menuSel + n - 1) % n; else if (k == 'e') return true; return false;
            }
            if (Updater.ModalOn || e.type != EventType.KeyDown) return false;
            switch (e.keyCode)
            {
                case KeyCode.DownArrow: case KeyCode.S: menuSel = (menuSel + 1) % n; World.GameAudio.PlayHover(); e.Use(); return false;
                case KeyCode.UpArrow: case KeyCode.W: menuSel = (menuSel + n - 1) % n; World.GameAudio.PlayHover(); e.Use(); return false;
                case KeyCode.Return: case KeyCode.KeypadEnter: case KeyCode.Space: e.Use(); return true;
            }
            return false;
        }
        /// <summary>Con el ratón/dedo, el botón bajo el puntero pasa a ser el seleccionado (solo si el puntero se movió).</summary>
        void HoverSel(int i, Rect r) { if (Event.current.type == EventType.Repaint && Event.current.mousePosition != menuMouse && r.Contains(Event.current.mousePosition)) menuSel = i; }

        void MainMenu(float W, float H)
        {
            bool pick = MenuNav(4); int hit = -1;
            UiKit.Logo(34, 26);
            string[] names = { "JUGAR", "GARAJE", "AJUSTES", "SALIR" }; int[] ico = { UiKit.IcoNone, UiKit.IcoSki, UiKit.IcoGear, UiKit.IcoExit };
            float[] ys = { 236, 332, 415, 498 }, hs = { 70, 64, 64, 64 }, ws = { 400, 392, 392, 392 }, xs = { 20, 24, 27, 30 };
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(xs[i], ys[i], ws[i], hs[i]); HoverSel(i, r);
                if (UiKit.Slant(r, names[i], menuSel == i, ico[i], i == 0 ? 50 : 38)) { menuSel = i; hit = i; }
            }
            if (pick) hit = menuSel;
            switch (hit) { case 0: screen = Screen_.Jugar; break; case 1: screen = Screen_.Shop; shopFx = 0; break; case 2: screen = Screen_.Settings; break; case 3: Application.Quit(); break; }
            RightStack(W);
            UiKit.ScreenTitle(new Rect(W - 250 - 330, 20, 310, 50), "MENÚ PRINCIPAL");
            if (!Application.isMobilePlatform) UiKit.KeyHint(46, H - 78, "ENTER", "SELECCIONAR");
            UiKit.Label(new Rect(46, H - 36, 760, 24), $"Piloto: {alias}   ·   Carreras {Profile.Races}   ·   Victorias {Profile.Wins}   ·   Mejor vuelta {(Profile.BestLap > 0 ? Tm(Profile.BestLap) : "—")}", 15, UiKit.Mute, TextAnchor.MiddleLeft, false);
            UiKit.Label(new Rect(W - 230, H - 30, 200, 22), "v" + Updater.LocalVersion, 14, UiKit.Mute, TextAnchor.MiddleRight, false);
            UpdateStatusLine(W, H);
            if (Event.current.type == EventType.Repaint) menuMouse = Event.current.mousePosition;
        }

        /// <summary>Elegir cómo jugar: carrera contra bots, multijugador LAN o contrarreloj.</summary>
        void JugarMenu(float W, float H)
        {
            bool pick = MenuNav(5); int hit = -1;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape && !Updater.ModalOn) { screen = Screen_.Menu; Event.current.Use(); return; }
            UiKit.Logo(34, 26);
            string[] names = { "CARRERA", "CAMPEONATO", "MULTIJUGADOR LAN", "CONTRARRELOJ", "VOLVER" };
            string[] subs = { "4 circuitos · contra bots", Championship.Started && !Championship.Finished ? $"Copa Caribe · carrera {Championship.Round + 1} de {Championship.Rounds}" : "Copa Caribe · 4 carreras con puntos", "Windows ↔ Android en la misma Wi-Fi", "Vos solo contra el reloj", null };
            float[] ys = { 214, 292, 370, 448, 536 }, hs = { 74, 74, 74, 74, 56 }, ws = { 450, 450, 450, 450, 300 }, xs = { 20, 23, 26, 29, 34 };
            for (int i = 0; i < 5; i++)
            {
                var r = new Rect(xs[i], ys[i], ws[i], hs[i]); HoverSel(i, r);
                if (UiKit.Slant(r, names[i], menuSel == i, UiKit.IcoNone, i == 4 ? 30 : i == 2 ? 30 : 34, subs[i])) { menuSel = i; hit = i; }
            }
            if (pick) hit = menuSel;
            switch (hit) { case 0: screen = Screen_.Solo; break; case 1: screen = Screen_.Copa; break; case 2: screen = Screen_.Lan; OpenLan(); break; case 3: StartPractice(0); break; case 4: screen = Screen_.Menu; break; }
            RightStack(W);
            UiKit.ScreenTitle(new Rect(W - 250 - 330, 20, 310, 50), "JUGAR");
            if (!Application.isMobilePlatform) { UiKit.KeyHint(46, H - 78, "ENTER", "SELECCIONAR"); UiKit.KeyHint(380, H - 78, "ESC", "VOLVER"); }
            if (Event.current.type == EventType.Repaint) menuMouse = Event.current.mousePosition;
        }

        /// <summary>Pila de accesos a la derecha (debajo de las monedas): bono diario, misiones, logros y mi piloto.</summary>
        void RightStack(float W)
        {
            float x = W - 250, y = 78, h = 44, g = 8, w = 232; int nm = Profile.MissionsToClaim, nl = Profile.LogrosToClaim;
            if (Profile.DailyAvailable)
            {
                if (UiKit.Slant(new Rect(x, y, w, h), "BONO DIARIO  +" + Cn(Profile.DailyAmount()), false, UiKit.IcoNone, 17, null, true)) { int a = Profile.ClaimDaily(); World.GameAudio.PlayPop(); message = $"¡Bono diario! +{Cn(a)} monedas · racha de {Profile.Streak} día{(Profile.Streak == 1 ? "" : "s")}"; }
            }
            else UiKit.Slant(new Rect(x, y, w, h), "BONO: volvé mañana", false, UiKit.IcoNone, 16, null, false, false);
            y += h + g;
            if (UiKit.Slant(new Rect(x - 4, y, w, h), nm > 0 ? $"MISIONES  ({nm})" : "MISIONES", false, UiKit.IcoNone, 17, null, nm > 0)) screen = Screen_.Misiones; y += h + g;
            if (UiKit.Slant(new Rect(x - 8, y, w, h), nl > 0 ? $"LOGROS  ({nl})" : "LOGROS", false, UiKit.IcoNone, 17, null, nl > 0)) screen = Screen_.Logros; y += h + g;
            if (UiKit.Slant(new Rect(x - 12, y, w, h), "MI PILOTO", false, UiKit.IcoNone, 17)) screen = Screen_.Piloto;
        }

        // ---------------------------------------------------------------- misiones diarias y semanales
        void MisionesMenu(float W, float H)
        {
            float x = 40, y = 40, w = Mathf.Min(W - 80, 1100), pad = 28; UiKit.Panel(new Rect(x, y, w, H - 80));
            float ix = x + pad, iw = w - pad * 2, cy = y + 16;
            UiKit.Label(new Rect(ix, cy, iw, 46), "MISIONES", 38, UiKit.Gold, TextAnchor.MiddleLeft, true, true);
            UiKit.Label(new Rect(ix + 260, cy + 8, iw - 260, 30), "Cumplí las misiones, reclamá y ganá monedas extra" + (Profile.D_HasMult ? "  (ya con tu multiplicador)" : ""), 14, UiKit.Mute, TextAnchor.MiddleRight, false);
            float cw = (iw - 14) / 2, top = cy + 56;
            for (int col = 0; col < 2; col++)
            {
                bool wk = col == 1; float cx = ix + col * (cw + 14), yy = top;
                UiKit.Label(new Rect(cx, yy, cw * .5f, 28), wk ? "DE LA SEMANA" : "DE HOY", 20, wk ? UiKit.Cyan : UiKit.Orange, TextAnchor.MiddleLeft, true);
                UiKit.Label(new Rect(cx + cw * .4f, yy + 3, cw * .6f, 24), "se renueva en " + Profile.TimeLeft(wk), 13, UiKit.Mute, TextAnchor.MiddleRight, false); yy += 34;
                for (int i = 0; i < Profile.MissionSlots; i++)
                {
                    Profile.Mission(wk, i, out string txt, out int cur, out int goal, out int rew); bool claimed = Profile.MissionClaimed(wk, i), done = cur >= goal;
                    var cr = new Rect(cx, yy, cw, 78); UiKit.Card(cr, done && !claimed);
                    UiKit.Label(new Rect(cr.x + 14, cr.y + 6, cw - 150, 28), txt, 19, claimed ? UiKit.Good : done ? UiKit.Gold : UiKit.White, TextAnchor.MiddleLeft, false);
                    if (Event.current.type == EventType.Repaint)
                    {
                        var br0 = new Rect(cr.x + 14, cr.y + 48, cw - 210, 8); var oc = GUI.color; GUI.color = new Color(0, 0, 0, .45f); GUI.DrawTexture(br0, Texture2D.whiteTexture);
                        GUI.color = claimed ? UiKit.Good : wk ? UiKit.Cyan : UiKit.Orange; GUI.DrawTexture(new Rect(br0.x, br0.y, br0.width * Mathf.Clamp01(cur / (float)goal), br0.height), Texture2D.whiteTexture); GUI.color = oc;
                    }
                    UiKit.Label(new Rect(cr.xMax - 188, cr.y + 41, 66, 22), Cn(cur) + " / " + Cn(goal), 12, UiKit.Mute, TextAnchor.MiddleRight, false);
                    var br = new Rect(cr.xMax - 112, cr.y + 12, 100, 54);
                    if (claimed) UiKit.Button(br, "LISTO", K.Ghost, false, 18);
                    else if (done) { if (UiKit.Button(br, "+" + Cn(rew) + " ●", K.Orange, true, 20, "RECLAMAR")) { int a = Profile.ClaimMission(wk, i); World.GameAudio.PlayPop(); message = $"¡Misión cumplida! +{Cn(a)} monedas"; } }
                    else UiKit.Button(br, "+" + Cn(rew) + " ●", K.Dark, false, 18);
                    yy += 84;
                }
                // premio extra por completar las 3
                var bc = new Rect(cx, yy + 2, cw, 70); bool bcl = Profile.BonusClaimed(wk), bok = Profile.BonusCanClaim(wk); UiKit.Card(bc, bok);
                UiKit.Label(new Rect(bc.x + 14, bc.y + 6, cw - 150, 28), wk ? "¡Las 3 de la semana!" : "¡Las 3 de hoy!", 19, bcl ? UiKit.Good : bok ? UiKit.Gold : UiKit.White, TextAnchor.MiddleLeft, false);
                UiKit.Label(new Rect(bc.x + 14, bc.y + 36, cw - 150, 22), "Premio extra al cobrar las 3 misiones", 12, UiKit.Mute, TextAnchor.MiddleLeft, false);
                var bb = new Rect(bc.xMax - 112, bc.y + 8, 100, 54);
                if (bcl) UiKit.Button(bb, "LISTO", K.Ghost, false, 18);
                else if (bok) { if (UiKit.Button(bb, "+" + Cn(Profile.BonusReward(wk)) + " ●", K.Orange, true, 20, "RECLAMAR")) { int a = Profile.ClaimBonus(wk); World.GameAudio.PlayPop(); message = $"¡Premio extra! +{Cn(a)} monedas"; } }
                else UiKit.Button(bb, "+" + Cn(Profile.BonusReward(wk)) + " ●", K.Dark, false, 18);
            }
            if (UiKit.Button(new Rect(ix, y + H - 80 - 62, 200, 46), "← VOLVER", K.Ghost, true, 20)) screen = Screen_.Menu;
        }

        // ---------------------------------------------------------------- logros
        void LogrosMenu(float W, float H)
        {
            float x = 40, y = 40, w = Mathf.Min(W - 80, 1100), pad = 28; UiKit.Panel(new Rect(x, y, w, H - 80));
            float ix = x + pad, iw = w - pad * 2, cy = y + 16;
            UiKit.Label(new Rect(ix, cy, iw, 46), "LOGROS", 38, UiKit.Gold, TextAnchor.MiddleLeft, true, true);
            UiKit.Label(new Rect(ix + 220, cy + 8, iw - 220, 30), $"Carreras {Profile.Races}   ·   Victorias {Profile.Wins}   ·   Podios {Profile.Podiums}   ·   Saltos {Profile.Jumps}   ·   Mejor vuelta {(Profile.BestLap > 0 ? Tm(Profile.BestLap) : "—")}", 15, UiKit.Mute, TextAnchor.MiddleRight, false); cy += 58;
            int n = Profile.LogroCount, rows = (n + 1) / 2; float cw = (iw - 14) / 2, ch = n > 12 ? 62 : 72;
            for (int i = 0; i < n; i++)
            {
                var cr = new Rect(ix + (i % 2) * (cw + 14), cy + (i / 2) * (ch + 6), cw, ch); bool done = Profile.LogroDone(i), claimed = Profile.LogroClaimed(i); Profile.LogroProgress(i, out int cur, out int goal);
                UiKit.Card(cr, done && !claimed);
                UiKit.Label(new Rect(cr.x + 14, cr.y + (ch > 66 ? 4 : 1), cw - 170, 26), Profile.LogroName[i], 19, claimed ? UiKit.Good : done ? UiKit.Gold : UiKit.White);
                UiKit.Label(new Rect(cr.x + 14, cr.y + (ch > 66 ? 30 : 26), cw - 170, 20), Profile.LogroDesc[i], 12, UiKit.Mute, TextAnchor.MiddleLeft, false);
                if (goal > 1)
                {
                    if (Event.current.type == EventType.Repaint)
                    {
                        var br0 = new Rect(cr.x + 14, cr.y + ch - 15, cw - 300, 6); var oc = GUI.color; GUI.color = new Color(0, 0, 0, .45f); GUI.DrawTexture(br0, Texture2D.whiteTexture);
                        GUI.color = claimed ? UiKit.Good : UiKit.Cyan; GUI.DrawTexture(new Rect(br0.x, br0.y, br0.width * Mathf.Clamp01(cur / (float)goal), br0.height), Texture2D.whiteTexture); GUI.color = oc;
                    }
                    UiKit.Label(new Rect(cr.x + cw - 280, cr.y + ch - 22, 156, 20), cur + " / " + goal, 12, UiKit.Mute, TextAnchor.MiddleLeft, false);
                }
                var br = new Rect(cr.xMax - 118, cr.y + (ch - 48) / 2, 106, 48);
                if (claimed) UiKit.Button(br, "LISTO", K.Ghost, false, 18);
                else if (done) { if (UiKit.Button(br, "+" + Profile.LogroReward[i] + " ●", K.Orange, true, 20, "RECLAMAR")) { int a = Profile.ClaimLogro(i); World.GameAudio.PlayPop(); message = $"¡Logro «{Profile.LogroName[i]}»! +{a} monedas"; } }
                else UiKit.Button(br, "+" + Profile.LogroReward[i] + " ●", K.Dark, false, 18);
            }
            if (UiKit.Button(new Rect(ix, y + H - 80 - 62, 200, 46), "← VOLVER", K.Ghost, true, 20)) screen = Screen_.Menu;
        }

        /// <summary>Línea chica abajo a la derecha del menú: se ve que el juego revisa la versión y los archivos al abrir (y el resultado).</summary>
        void UpdateStatusLine(float W, float H)
        {
            if (Updater.State == Updater.St.Idle || Updater.ModalOn) return;
            string t; Color c = UiKit.Mute;
            switch (Updater.State)
            {
                case Updater.St.Checking: t = Updater.Status + (Updater.Progress > .01f ? "  " + Mathf.RoundToInt(Updater.Progress * 100f) + " %" : ""); c = UiKit.Cyan; break;
                case Updater.St.UpToDate: t = Updater.Status; c = UiKit.Good; break;
                case Updater.St.Error: t = Updater.Status; c = UiKit.Bad; break;
                case Updater.St.Available: t = Updater.Status; c = UiKit.Gold; break;
                default: return;
            }
            UiKit.Label(new Rect(W - 780, H - 30, 540, 22), t, 14, c, TextAnchor.MiddleRight, false);
        }

        // ---------------------------------------------------------------- carrera en solitario
        void SoloMenu(float W, float H)
        {
            float x = 40, y = 40, w = Mathf.Min(W - 80, 1120), pad = 30; UiKit.Panel(new Rect(x, y, w, H - 80));
            float lw = 500, ix = x + pad, iw = lw, cy = y + 20;
            UiKit.Label(new Rect(ix, cy, iw, 54), "CARRERA", 44, UiKit.Cyan, TextAnchor.MiddleLeft, true, true); cy += 50;
            UiKit.Label(new Rect(ix, cy, iw, 24), "Contra bots · sin Wi-Fi ni permisos", 16, UiKit.Mute, TextAnchor.MiddleLeft, false); cy += 32;
            UiKit.Label(new Rect(ix, cy, iw, 22), "VUELTAS", 15, UiKit.Mute); cy += 22; int li = System.Array.IndexOf(lapVals, pLaps); li = UiKit.Seg(new Rect(ix, cy, iw, 46), lapLabels, li < 0 ? 1 : li, 22); pLaps = lapVals[li]; cy += 54;
            UiKit.Label(new Rect(ix, cy, iw, 22), "RIVALES", 15, UiKit.Mute); cy += 22; pBots = 1 + UiKit.Seg(new Rect(ix, cy, iw, 46), new[] { "1 BOT", "2 BOTS", "3 BOTS" }, Mathf.Clamp(pBots, 1, 3) - 1, 21); cy += 54;
            UiKit.Label(new Rect(ix, cy, iw, 22), "MODO  ·  POWER-UPS: cajas con torpedos, barriles, escudos…", 15, UiKit.Mute); cy += 22; int md = UiKit.Seg(new Rect(ix, cy, iw, 46), new[] { "CARRERA", "POWER-UPS" }, pItems ? 1 : 0, 21); if ((md == 1) != pItems) { pItems = md == 1; PlayerPrefs.SetInt("items", pItems ? 1 : 0); } cy += 54;
            UiKit.Label(new Rect(ix, cy, iw, 22), "DIFICULTAD (los rivales también compran mejoras)", 15, UiKit.Mute); cy += 22;
            var labs = new string[4]; for (int i = 0; i < 4; i++) labs[i] = BotProfile.Label((BotDifficulty)i); pDiff = (BotDifficulty)UiKit.Seg(new Rect(ix, cy, iw, 46), labs, (int)pDiff, 20); cy += 56;
            float sc = pLaps <= 1 ? .6f : pLaps >= 5 ? 1.5f : 1f;
            UiKit.Pill(new Rect(ix, cy, iw, 44), "Premio por ganar:  " + Gold("● " + Cn(Mathf.RoundToInt(350 * sc))) + (pLaps == 1 ? "   (carrera corta)" : pLaps == 5 ? "   (carrera larga ×1,5)" : ""), 19, UiKit.White, TextAnchor.MiddleCenter); cy += 54;
            bool open = Profile.OwnsCircuit(pCircuit);
            if (UiKit.Button(new Rect(ix, cy, iw, 66), open ? "A LA PARRILLA" : "CIRCUITO BLOQUEADO", K.Orange, open, 32)) StartPractice(pBots); cy += 76;
            float hw = (iw - 12) / 2;
            if (UiKit.Button(new Rect(ix, cy, hw, 48), "CONTRARRELOJ", K.Dark, open, 20)) StartPractice(0);
            if (UiKit.Button(new Rect(ix + hw + 12, cy, hw, 48), "← VOLVER", K.Ghost, true, 20)) screen = Screen_.Jugar;
            // ---- columna derecha: circuito ----
            float rx = ix + lw + 34, rw = x + w - pad - rx; int ns = CircuitPicker(new Rect(rx, y + 20, rw, H - 80 - 40), pCircuit); if (ns != pCircuit) SetCircuit(ns, true);
        }

        /// <summary>Selector de circuito: mapa grande del elegido (con su largo, estilo y tu mejor vuelta) y un botón por circuito. Los bloqueados se pueden mirar pero no correr.</summary>
        int CircuitPicker(Rect r, int sel)
        {
            float cy = r.y;
            UiKit.Label(new Rect(r.x, cy, r.width, 26), "CIRCUITO", 15, UiKit.Mute); cy += 26;
            var names = new string[TrackData.CircuitCount]; for (int i = 0; i < names.Length; i++) names[i] = TrackData.Names[i];
            sel = UiKit.Seg(new Rect(r.x, cy, r.width, 46), names, sel, r.width < 460 ? 15 : 17); cy += 56;
            bool open = Profile.OwnsCircuit(sel); float mh = Mathf.Min(300, r.height - 56 - 140);
            var mr = new Rect(r.x, cy, r.width, mh); UiKit.Card(mr, false); DrawCircuitMap(new Rect(mr.x, mr.y + 6, mr.width, mr.height - 12), sel, open ? 1f : .35f);
            if (!open) UiKit.Label(mr, "BLOQUEADO", 46, UiKit.Gold, TextAnchor.MiddleCenter, true, true);
            cy += mh + 10;
            UiKit.Label(new Rect(r.x, cy, r.width, 40), TrackData.Names[sel], 36, UiKit.White, TextAnchor.MiddleLeft, true, true); cy += 40;
            UiKit.Label(new Rect(r.x, cy, r.width, 24), $"{Mathf.RoundToInt(TrackData.LengthOf(sel))} m  ·  {TrackData.GatesOf(sel)} puertas  ·  {TrackData.Style[sel]}", 16, UiKit.Mute, TextAnchor.MiddleLeft, false); cy += 28;
            if (open) { float bl = Profile.BestLapOf(sel); UiKit.Label(new Rect(r.x, cy, r.width, 24), bl > 0 ? "Tu mejor vuelta:  " + Gold(Tm(bl)) : "Todavía no corriste acá.", 16, UiKit.White, TextAnchor.MiddleLeft, false); }
            else UiKit.Label(new Rect(r.x, cy, r.width, 48), $"Se desbloquea al correr la carrera {System.Array.IndexOf(Championship.Order, sel) + 1} de la Copa Caribe.", 16, UiKit.Gold, TextAnchor.UpperLeft, false, false, true, true);
            return sel;
        }

        /// <summary>Dibuja el trazado de un circuito dentro de «r» (sirve para el selector y para la copa).</summary>
        static void DrawCircuitMap(Rect r, int id, float alpha = 1f, float line = 3.6f)
        {
            var p = TrackData.Preview(id); Vector2 mn = new Vector2(1e9f, 1e9f), mx = new Vector2(-1e9f, -1e9f); foreach (var v in p) { mn = Vector2.Min(mn, v); mx = Vector2.Max(mx, v); }
            Vector2 sz = mx - mn; float pd = Mathf.Min(r.width, r.height) * .1f + 8f; float k = Mathf.Min((r.width - pd * 2) / sz.x, (r.height - pd * 2) / sz.y); Vector2 off = new Vector2(r.x + (r.width - sz.x * k) / 2, r.y + (r.height - sz.y * k) / 2);
            for (int i = 0; i < p.Length; i++) UiKit.Disc(new Vector2(off.x + (p[i].x - mn.x) * k, off.y + (mx.y - p[i].y) * k), line + 3.2f, new Color(.2f, .55f, .85f, .45f * alpha));
            for (int i = 0; i < p.Length; i++) UiKit.Disc(new Vector2(off.x + (p[i].x - mn.x) * k, off.y + (mx.y - p[i].y) * k), line, new Color(1f, 1f, 1f, .92f * alpha));
            UiKit.Disc(new Vector2(off.x + (p[0].x - mn.x) * k, off.y + (mx.y - p[0].y) * k), line + 3.5f, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, alpha));
        }

        // ---------------------------------------------------------------- copa (campeonato)
        bool copaResetArmed;
        void CopaMenu(float W, float H)
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape && !Updater.ModalOn) { screen = Screen_.Jugar; Event.current.Use(); return; }
            float x = 40, y = 40, w = Mathf.Min(W - 80, 1120), pad = 30, ph = H - 80; UiKit.Panel(new Rect(x, y, w, ph));
            float ix = x + pad, cy = y + 16, lw = 560;
            UiKit.Label(new Rect(ix, cy, w - pad * 2, 52), "COPA CARIBE", 46, UiKit.Gold, TextAnchor.MiddleLeft, true, true); cy += 50;
            UiKit.Label(new Rect(ix, cy, lw, 24), $"{Championship.Rounds} carreras · {Championship.LapsPerRace} vueltas cada una · puntos 10-6-4-2", 16, UiKit.Mute, TextAnchor.MiddleLeft, false); cy += 36;
            // ---- izquierda: las 4 carreras ----
            int round = Championship.Round; bool started = Championship.Started, fin = Championship.Finished; float rowH = 84;
            for (int i = 0; i < Championship.Rounds; i++)
            {
                int c = Championship.Order[i]; var rr = new Rect(ix, cy + i * (rowH + 8), lw, rowH); bool cur = started && !fin && i == round, done = started && (fin || i < round);
                UiKit.Card(rr, cur); DrawCircuitMap(new Rect(rr.x + 4, rr.y + 4, 120, rowH - 8), c, 1f, 2.4f);
                UiKit.Label(new Rect(rr.x + 134, rr.y + 6, 270, 32), $"{i + 1}.  {TrackData.Names[c]}", 26, done ? UiKit.Good : cur ? UiKit.Gold : UiKit.White, TextAnchor.MiddleLeft, true, true);
                UiKit.Label(new Rect(rr.x + 134, rr.y + 40, 280, 22), $"{Mathf.RoundToInt(TrackData.LengthOf(c))} m · {TrackData.Style[c]}", 14, UiKit.Mute, TextAnchor.MiddleLeft, false);
                if (!Profile.OwnsCircuit(c)) UiKit.Label(new Rect(rr.x + 134, rr.y + 58, 280, 20), "Se desbloquea al correrla", 13, UiKit.Gold, TextAnchor.MiddleLeft, false);
                if (done) { int mp = Championship.MyPos(i); UiKit.Label(new Rect(rr.xMax - 140, rr.y + 8, 128, 36), mp >= 1 && mp <= 4 ? mp + "º" : "—", 30, mp == 1 ? UiKit.Gold : UiKit.White, TextAnchor.MiddleRight, true, true); UiKit.Label(new Rect(rr.xMax - 140, rr.y + 46, 128, 24), "+" + Championship.MyPts(i) + " pts", 17, UiKit.Mute, TextAnchor.MiddleRight, false); }
                else if (cur) UiKit.Label(new Rect(rr.xMax - 160, rr.y, 148, rowH), "SIGUIENTE", 17, UiKit.Gold, TextAnchor.MiddleRight);
            }
            // ---- derecha: tabla y premios ----
            float rx = ix + lw + 30, rw = x + w - pad - rx, ry = y + 70;
            UiKit.Label(new Rect(rx, ry, rw, 24), "CLASIFICACIÓN", 15, UiKit.Mute); ry += 26; var ord = Championship.Standing();
            for (int i = 0; i < ord.Length; i++)
            {
                int who = ord[i]; var rr = new Rect(rx, ry + i * 46, rw, 42); bool me = who == 0; UiKit.Card(rr, me && started);
                UiKit.Label(new Rect(rr.x + 12, rr.y, 40, rr.height), (i + 1) + "º", 22, i == 0 && started ? UiKit.Gold : UiKit.White, TextAnchor.MiddleLeft);
                UiKit.Label(new Rect(rr.x + 56, rr.y, rw - 170, rr.height), me ? (alias.Length > 0 ? alias : "TÚ") : Championship.Racer[who] + " · BOT", 20, me ? UiKit.Cyan : UiKit.White, TextAnchor.MiddleLeft, me, false, true);
                UiKit.Label(new Rect(rr.xMax - 110, rr.y, 98, rr.height), Championship.Pts(who) + " pts", 20, UiKit.White, TextAnchor.MiddleRight);
            }
            ry += 4 * 46 + 10;
            UiKit.Label(new Rect(rx, ry, rw, 24), "PREMIOS DE LA COPA", 15, UiKit.Mute); ry += 26;
            for (int i = 0; i < 4; i++) { UiKit.Label(new Rect(rx, ry, rw - 120, 26), $"{i + 1}º  ·  {Championship.CupName[i]}", 17, UiKit.White, TextAnchor.MiddleLeft, false); UiKit.Label(new Rect(rx + rw - 140, ry, 140, 26), "+" + Cn(Mathf.RoundToInt(Championship.CupPrize[i] * Profile.Multiplier())) + " ●", 17, UiKit.Gold, TextAnchor.MiddleRight); ry += 27; }
            UiKit.Label(new Rect(rx, ry + 2, rw, 24), $"Tus copas:  oro {Profile.CupsGold}  ·  plata {Profile.CupsSilver}  ·  bronce {Profile.CupsBronze}", 15, UiKit.Mute, TextAnchor.MiddleLeft, false); ry += 30;
            // ---- abajo: botones ----
            float by = y + ph - 28 - 66, bx = ix;
            if (fin)
            {
                int fp = Championship.FinalPos; UiKit.Label(new Rect(ix, by - 42, lw, 36), fp == 1 ? "¡CAMPEÓN DE LA COPA!" : $"Terminaste {fp}º en la copa", 26, fp == 1 ? UiKit.Gold : UiKit.White, TextAnchor.MiddleLeft, true, true);
                if (UiKit.Button(new Rect(rx, by, rw, 66), "NUEVA COPA", K.Orange, true, 28)) { Championship.Reset(); }
            }
            else if (!started)
            {
                UiKit.Label(new Rect(rx, by - 78, rw, 22), "DIFICULTAD DE LOS RIVALES", 15, UiKit.Mute); var labs = new string[4]; for (int i = 0; i < 4; i++) labs[i] = BotProfile.Label((BotDifficulty)i);
                pDiff = (BotDifficulty)UiKit.Seg(new Rect(rx, by - 54, rw, 46), labs, (int)pDiff, 19);
                if (UiKit.Button(new Rect(rx, by + 2, rw, 64), "EMPEZAR LA COPA", K.Orange, true, 28)) { Championship.Begin((int)pDiff); StartCupRace(); }
            }
            else
            {
                if (UiKit.Button(new Rect(rx, by, rw, 66), $"CONTINUAR · CARRERA {round + 1} DE {Championship.Rounds}", K.Orange, true, 26, TrackData.Names[Championship.CurrentCircuit])) { copaResetArmed = false; StartCupRace(); }
                if (UiKit.Button(new Rect(rx, by - 52, rw, 42), copaResetArmed ? "¿SEGURO? SE PIERDE EL AVANCE" : "REINICIAR LA COPA", K.Dark, true, 17)) { if (copaResetArmed) { Championship.Reset(); copaResetArmed = false; } else copaResetArmed = true; }
            }
            if (UiKit.Button(new Rect(bx, by + 10, 200, 46), "← VOLVER", K.Ghost, true, 20)) screen = Screen_.Jugar;
            if (Event.current.type == EventType.Repaint) menuMouse = Event.current.mousePosition;
        }

        // ---------------------------------------------------------------- LAN
        void LanMenu(float W, float H)
        {
            float x = 40, y = 40, w = 640, pad = 30; UiKit.Panel(new Rect(x, y, w, H - 80));
            float ix = x + pad, iw = w - pad * 2, cy = y + 24;
            UiKit.Label(new Rect(ix, cy, iw, 54), "MULTIJUGADOR LAN", 42, UiKit.Cyan, TextAnchor.MiddleLeft, true, true); cy += 56;
            if (!LocalNetworkPermission.Granted())
            {
                UiKit.Label(new Rect(ix, cy, iw, 110), "El permiso de red local permite encontrar salas en tu Wi-Fi. Sin él no se puede jugar en LAN, pero CARRERA y CONTRARRELOJ siguen disponibles.", 20, UiKit.White, TextAnchor.UpperLeft, false, false, true, true); cy += 120;
                if (UiKit.Button(new Rect(ix, cy, iw, 60), "PERMITIR", K.Primary, true, 26)) LocalNetworkPermission.Request(_ => OpenLan()); cy += 72;
                if (UiKit.Button(new Rect(ix, cy, iw, 52), "ABRIR AJUSTES", K.Dark, true, 22)) LocalNetworkPermission.OpenSettings(); cy += 64;
            }
            else
            {
                if (UiKit.Button(new Rect(ix, cy, iw, 70), "CREAR SALA", K.Orange, true, 30, $"«{roomName}» · IP {LocalIp} · puerto {Port()}")) StartHost(); cy += 80;
                if (ips.Count > 1 && UiKit.Button(new Rect(ix, cy, 240, 34), "Cambiar interfaz de red", K.Ghost, true, 16)) ipIndex++;
                cy += 42;
                UiKit.Label(new Rect(ix, cy, 300, 26), "SALAS EN TU WI-FI", 16, UiKit.Mute); if (UiKit.Button(new Rect(ix + iw - 150, cy - 4, 150, 34), "ACTUALIZAR", K.Ghost, true, 16)) { discovery?.Dispose(); OpenLan(); } cy += 34;
                int shown = 0;
                if (discovery != null) foreach (var r in discovery.GetRooms())
                {
                    if (shown >= 3) break; shown++; bool open = r.Joinable; string st = r.state == "lobby" ? (open ? "Disponible" : "Llena") : "En partida";   // con bots, la persona ocupa el lugar de un bot
                    var cr = new Rect(ix, cy, iw, 66); UiKit.Card(cr, false, open);
                    UiKit.Label(new Rect(cr.x + 18, cr.y + 6, iw - 200, 30), r.room, 22, open ? UiKit.White : UiKit.Mute); UiKit.Label(new Rect(cr.x + 18, cr.y + 34, iw - 200, 26), $"{r.mode} · {r.map} · {r.humans + r.bots}/{r.slots}" + (r.bots > 0 ? $" ({r.bots} bots)" : "") + $" · {st}" + (r.pingMs >= 0 ? $" · ~{r.pingMs} ms" : ""), 15, UiKit.Mute, TextAnchor.MiddleLeft, false);
                    if (UiKit.Button(new Rect(cr.xMax - 150, cr.y + 11, 132, 44), "ENTRAR", K.Primary, open && !connecting, 20)) { ip = r.hostIp; portText = r.port.ToString(); Join(); }
                    cy += 72;
                }
                if (shown == 0) { UiKit.Label(new Rect(ix, cy, iw, 40), discovery == null ? "Buscando…" : "No hay salas todavía. Creá una o unite por IP.", 18, UiKit.Mute, TextAnchor.MiddleLeft, false); cy += 46; }
                cy = Mathf.Max(cy, y + 420); UiKit.Label(new Rect(ix, cy, iw, 24), "UNIRME POR IP", 16, UiKit.Mute); cy += 26;
                ip = UiKit.Field(new Rect(ix, cy, 270, 52), ip, 15, 22, TextAnchor.MiddleLeft, UiKit.FieldMode.Ip, "IP DEL ANFITRIÓN  (ej. 192.168.0.10)"); portText = UiKit.Field(new Rect(ix + 282, cy, 110, 52), portText, 5, 22, TextAnchor.MiddleCenter, UiKit.FieldMode.Number, "PUERTO  (normalmente 7777)");
                if (UiKit.Button(new Rect(ix + 404, cy, iw - 404, 52), connecting ? "CANCELAR" : "UNIRME", connecting ? K.Dark : K.Primary, true, 22)) { if (connecting) { NM.Shutdown(); connecting = false; message = ""; } else Join(); }
                cy += 66;
            }
            if (UiKit.Button(new Rect(ix, H - 40 - 62, 200, 48), "← VOLVER", K.Ghost, true, 20)) { Leave(); screen = Screen_.Jugar; }
        }

        // ---------------------------------------------------------------- tienda y garaje
        static string Kmh(float ms) => Mathf.RoundToInt(ms * 3.6f) + " km/h";
        static string Sec(float s) => s.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("es-AR")) + " s";
        static string StatText(int i, int lv)
        {
            switch (i)
            {
                case 0: return Kmh(JetSkiController.BaseMax * (1 + .04f * lv)) + " máx.";
                case 1: return "Turbo dura " + Sec(1f / (JetSkiController.BaseDrain / (1 + .2f * lv)));
                case 2: return "Recarga completa en " + Sec(1f / (JetSkiController.BaseRegen * (1 + .25f * lv)));
                default: return "Giro " + Mathf.RoundToInt(JetSkiController.BaseTurn * (1 + .04f * lv)) + " °/s";
            }
        }

        void ShopMenu(float W, float H)
        {
            float x = 40, y = 40, w = 620, pad = 28; UiKit.Panel(new Rect(x, y, w, H - 80));
            float ix = x + pad, iw = w - pad * 2, cy = y + 22;
            UiKit.Label(new Rect(ix, cy, iw, 46), "TIENDA Y GARAJE", 36, UiKit.Orange, TextAnchor.MiddleLeft, true, true); cy += 50;
            shopTab = UiKit.Seg(new Rect(ix, cy, iw, 48), new[] { "MEJORAS", "ESTILO", "EXTRAS" }, shopTab, 21); cy += 58;
            if (shopTab == 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    var cr = new Rect(ix, cy, iw, 98); UiKit.Card(cr, false); int lv = Profile.Level(i); int cost = Profile.UpgradeCost(i);
                    UiKit.Label(new Rect(cr.x + 18, cr.y + 5, 300, 30), Profile.UpgName[i], 23, UiKit.White);
                    UiKit.Label(new Rect(cr.x + 18, cr.y + 33, iw - 190, 20), Profile.UpgDesc[i], 13, UiKit.Mute, TextAnchor.MiddleLeft, false);
                    UiKit.Pips(new Rect(cr.x + 18, cr.y + 58, 170, 9), lv, Profile.MaxLv, UiKit.Cyan);
                    UiKit.Label(new Rect(cr.x + 18, cr.y + 70, iw - 190, 22), StatText(i, lv) + (lv < Profile.MaxLv ? "  →  " + StatText(i, lv + 1) : "  ·  NIVEL MÁXIMO"), 15, lv < Profile.MaxLv ? UiKit.Good : UiKit.Gold, TextAnchor.MiddleLeft, true);
                    var br = new Rect(cr.xMax - 164, cr.y + 19, 148, 60);
                    if (cost < 0) UiKit.Button(br, "MÁXIMO", K.Ghost, false, 20);
                    else if (UiKit.Button(br, Cn(cost) + " ●", Profile.Coins >= cost ? K.Orange : K.Dark, true, 24, "COMPRAR"))
                    { if (Buy(Profile.BuyUpgrade(i), false)) message = $"¡{Profile.UpgName[i]} nivel {Profile.Level(i)}!"; else message = $"Te faltan {Cn(cost - Profile.Coins)} monedas. ¡Ganá carreras!"; }
                    cy += 104;
                }
            }
            else if (shopTab == 2)
            {
                // ---- multiplicador de monedas ----
                int ml = Profile.MultLevel, mc = Profile.MultiplierCost(); var cr = new Rect(ix, cy, iw, 98); UiKit.Card(cr, false);
                UiKit.Label(new Rect(cr.x + 18, cr.y + 5, 360, 30), "Multiplicador de monedas", 23, UiKit.White);
                UiKit.Label(new Rect(cr.x + 18, cr.y + 33, iw - 190, 20), "Cada carrera y cada bono diario dan un 20 % más por nivel.", 13, UiKit.Mute, TextAnchor.MiddleLeft, false);
                UiKit.Pips(new Rect(cr.x + 18, cr.y + 58, 170, 9), ml, Profile.MaxLv, UiKit.Gold);
                UiKit.Label(new Rect(cr.x + 18, cr.y + 70, iw - 190, 22), "x" + Profile.Multiplier(ml).ToString("0.0") + (ml < Profile.MaxLv ? "  →  x" + Profile.Multiplier(ml + 1).ToString("0.0") : "  ·  NIVEL MÁXIMO"), 15, ml < Profile.MaxLv ? UiKit.Good : UiKit.Gold, TextAnchor.MiddleLeft, true);
                var mb = new Rect(cr.xMax - 164, cr.y + 19, 148, 60);
                if (mc < 0) UiKit.Button(mb, "MÁXIMO", K.Ghost, false, 20);
                else if (UiKit.Button(mb, Cn(mc) + " ●", Profile.Coins >= mc ? K.Orange : K.Dark, true, 24, "COMPRAR"))
                { if (Buy(Profile.BuyMultiplier(), false)) message = $"¡Multiplicador x{Profile.Multiplier().ToString("0.0")}!"; else message = $"Te faltan {Cn(mc - Profile.Coins)} monedas. ¡Ganá carreras!"; }
                cy += 108;
                // ---- estela de espuma ----
                UiKit.Label(new Rect(ix, cy, iw, 24), "COLOR DE LA ESTELA DE ESPUMA", 15, UiKit.Mute); cy += 26;
                float ww = (iw - 4 * 10) / 5; for (int i = 0; i < 5; i++)
                {
                    var r = new Rect(ix + i * (ww + 10), cy, ww, 54); bool own = Profile.OwnsWake(i); UiKit.Swatch(r, Profile.WakeCol[i], Profile.Wake == i, own);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (Buy(Profile.BuyWake(i), own)) message = own ? "Estela: " + Profile.WakeName[i] : "¡Compraste la estela " + Profile.WakeName[i] + "!"; else message = $"Te faltan {Cn(Profile.WakeCost[i] - Profile.Coins)} monedas."; }
                    UiKit.Label(new Rect(r.x - 6, r.yMax + 2, r.width + 12, 22), own ? (Profile.Wake == i ? "EQUIPADA" : "TENÉS") : Cn(Profile.WakeCost[i]) + " ●", 13, own ? UiKit.Good : UiKit.Gold, TextAnchor.MiddleCenter);
                }
                cy += 96;
                UiKit.Label(new Rect(ix, cy, iw, 60), "La estela blanca que dejás en el agua se ve del color que elijas, también para los demás jugadores.", 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
            }
            else
            {
                UiKit.Label(new Rect(ix, cy, iw, 24), "COLOR DE LA MOTO (gratis)", 15, UiKit.Mute); cy += 26;
                float sw = (iw - 3 * 10) / 4; for (int i = 0; i < 4; i++) { var r = new Rect(ix + i * (sw + 10), cy, sw, 54); UiKit.Swatch(r, SkiVisual.Team[i], colorPref == i, true); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { colorPref = i; PlayerPrefs.SetInt("color", i); World.GameAudio.PlayPop(); } } cy += 68;
                UiKit.Label(new Rect(ix, cy, iw, 24), "LLAMA DEL TURBO", 15, UiKit.Mute); cy += 26;
                float fw = (iw - 4 * 10) / 5; for (int i = 0; i < 5; i++)
                {
                    var r = new Rect(ix + i * (fw + 10), cy, fw, 54); bool own = Profile.OwnsFlame(i); UiKit.Swatch(r, Profile.FlameCol[i], Profile.Flame == i, own);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (Buy(Profile.BuyFlame(i), own)) message = own ? "Llama: " + Profile.FlameName[i] : "¡Compraste la llama " + Profile.FlameName[i] + "!"; else message = $"Te faltan {Cn(Profile.FlameCost[i] - Profile.Coins)} monedas."; }
                    UiKit.Label(new Rect(r.x - 6, r.yMax + 2, r.width + 12, 22), own ? (Profile.Flame == i ? "EQUIPADA" : "TENÉS") : Cn(Profile.FlameCost[i]) + " ●", 13, own ? UiKit.Good : UiKit.Gold, TextAnchor.MiddleCenter);
                }
                cy += 96;
                UiKit.Label(new Rect(ix, cy, iw, 24), "CHALECO DEL PILOTO", 15, UiKit.Mute); cy += 26;
                for (int i = 0; i < 5; i++)
                {
                    var r = new Rect(ix + i * (fw + 10), cy, fw, 54); bool own = Profile.OwnsVest(i); UiKit.Swatch(r, Profile.VestCol[i], Profile.Vest == i, own);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (Buy(Profile.BuyVest(i), own)) message = own ? "Chaleco: " + Profile.VestName[i] : "¡Compraste el chaleco " + Profile.VestName[i] + "!"; else message = $"Te faltan {Cn(Profile.VestCost[i] - Profile.Coins)} monedas."; }
                    UiKit.Label(new Rect(r.x - 6, r.yMax + 2, r.width + 12, 22), own ? (Profile.Vest == i ? "EQUIPADO" : "TENÉS") : Cn(Profile.VestCost[i]) + " ●", 13, own ? UiKit.Good : UiKit.Gold, TextAnchor.MiddleCenter);
                }
                cy += 96;
                if (UiKit.Button(new Rect(ix, cy, iw, 56), shopFx == 1 ? "■ DEJAR DE PROBAR EL TURBO" : "▶ PROBAR EL TURBO", shopFx == 1 ? K.Orange : K.Primary, true, 22)) shopFx = 1 - shopFx;
            }
            if (UiKit.Button(new Rect(ix, y + H - 80 - 62, 200, 46), "← VOLVER", K.Ghost, true, 20)) { screen = Screen_.Menu; shopFx = 0; }
            UiKit.Label(new Rect(ix + 216, y + H - 80 - 62, iw - 216, 46), "Las mejoras valen en carrera y en LAN (si el anfitrión las permite).", 14, UiKit.Mute, TextAnchor.MiddleLeft, false, false, true, true);
        }

        // ---------------------------------------------------------------- ajustes
        void SettingsMenu(float W, float H)
        {
            float x = 40, y = 82, ph = H - 122, pw = Mathf.Min(W - 80, 1100), pad = 30; UiKit.Panel(new Rect(x, y, pw, ph));
            float ix = x + pad, iw = 480, cy = y + 14;
            UiKit.Label(new Rect(ix, cy, iw, 54), "AJUSTES", 44, UiKit.Cyan, TextAnchor.MiddleLeft, true, true); cy += 58;
            UiKit.Label(new Rect(ix, cy, iw, 22), "ALIAS", 15, UiKit.Mute); cy += 24; alias = UiKit.Field(new Rect(ix, cy, iw, 50), alias, 16, 26, TextAnchor.MiddleLeft, UiKit.FieldMode.Text, "TU ALIAS (nombre en las carreras)"); roomName = "Sala de " + alias; PlayerPrefs.SetString(hostPrefsKey, alias); cy += 62;
            QualityPicker(ix, ref cy, iw);
            float tw = (iw - 28) / 3;
            UiKit.Label(new Rect(ix, cy, tw, 22), "PING", 15, UiKit.Mute); UiKit.Label(new Rect(ix + tw + 14, cy, tw, 22), "FPS", 15, UiKit.Mute); UiKit.Label(new Rect(ix + (tw + 14) * 2, cy, tw, 22), "SONIDO", 15, UiKit.Mute); cy += 24;
            showPingHud = UiKit.Seg(new Rect(ix, cy, tw, 50), new[] { "NO", "SÍ" }, showPingHud ? 1 : 0, 21) == 1; Settings.ShowPing = showPingHud;
            { bool v = UiKit.Seg(new Rect(ix + tw + 14, cy, tw, 50), new[] { "NO", "SÍ" }, Settings.ShowFps ? 1 : 0, 21) == 1; if (v != Settings.ShowFps) Settings.ShowFps = v; }
            bool snd = UiKit.Seg(new Rect(ix + (tw + 14) * 2, cy, tw, 50), new[] { "NO", "SÍ" }, GameAudio.Enabled ? 1 : 0, 21) == 1; if (snd != GameAudio.Enabled) GameAudio.Enabled = snd; cy += 58;
            UiKit.Label(new Rect(ix, cy, iw, 22), "MÚSICA", 15, UiKit.Mute); cy += 24; int ml = UiKit.Seg(new Rect(ix, cy, iw, 50), new[] { "NO", "BAJA", "MEDIA", "ALTA" }, GameMusic.Level, 20); if (ml != GameMusic.Level) GameMusic.Level = ml; cy += 58;
            UiKit.Label(new Rect(ix, cy, iw, 22), "PROGRESO", 15, UiKit.Mute); cy += 24;
            if (confirmReset && Time.unscaledTime > confirmUntil) confirmReset = false;
            if (UiKit.Button(new Rect(ix, cy, iw, 54), confirmReset ? "TOCÁ DE NUEVO PARA BORRAR TODO" : "REINICIAR MONEDAS Y MEJORAS", confirmReset ? K.Orange : K.Dark, true, 19))
            { if (confirmReset) { Profile.ResetAll(); confirmReset = false; message = "Progreso reiniciado."; } else { confirmReset = true; confirmUntil = Time.unscaledTime + 4f; } }
            if (UiKit.Button(new Rect(ix, y + ph - 66, 200, 48), "← VOLVER", K.Ghost, true, 20)) { PlayerPrefs.Save(); screen = Screen_.Menu; }

            // ---- columna derecha: controles del celular (las actualizaciones no se tocan acá: el juego las revisa solo al abrir) ----
            float rx = ix + iw + 40, rw = pw - pad * 2 - iw - 40, ry = y + 18;
            UiKit.Label(new Rect(rx, ry, rw, 22), "CONTROLES DEL CELULAR", 15, UiKit.Mute); ry += 26;
            var card = new Rect(rx, ry, rw, 104); UiKit.Card(card, false);
            UiKit.Label(new Rect(card.x + 16, card.y + 6, rw - 32, 30), LocalInput.SchemeNames[LocalInput.Scheme], 24, UiKit.Cyan);
            UiKit.Label(new Rect(card.x + 16, card.y + 38, rw - 32, 62), LocalInput.SchemeInfo[LocalInput.Scheme], 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true); ry += 112;
            if (UiKit.Button(new Rect(rx, ry, rw, 54), "ELEGIR Y PROBAR CONTROLES", K.Primary, true, 21)) screen = Screen_.Controls; ry += 70;
            UiKit.Label(new Rect(rx, ry, rw, 22), "CÁMARA", 15, UiKit.Mute); ry += 24;
            { int cd = UiKit.Seg(new Rect(rx, ry, rw, 50), Settings.CamDistNames, Settings.CamDist, 20); if (cd != Settings.CamDist) Settings.CamDist = cd; } ry += 58;
            float hw2 = (rw - 14) / 2;
            UiKit.Label(new Rect(rx, ry, hw2, 22), "EFECTOS DE CÁMARA", 15, UiKit.Mute); UiKit.Label(new Rect(rx + hw2 + 14, ry, hw2, 22), "NOMBRES EN CARRERA", 15, UiKit.Mute); ry += 24;
            { bool v = UiKit.Seg(new Rect(rx, ry, hw2, 50), new[] { "NO", "SÍ" }, Settings.CamFx ? 1 : 0, 21) == 1; if (v != Settings.CamFx) Settings.CamFx = v; }
            { bool v = UiKit.Seg(new Rect(rx + hw2 + 14, ry, hw2, 50), new[] { "NO", "SÍ" }, Settings.ShowNames ? 1 : 0, 21) == 1; if (v != Settings.ShowNames) Settings.ShowNames = v; } ry += 58;
            UiKit.Label(new Rect(rx, ry, rw, 44), "Efectos: vibración a toda velocidad, líneas de velocidad y campo de visión que se abre.", 13, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
        }

        /// <summary>Calidad gráfica: ◄ nombre ► y debajo los 8 niveles (se puede tocar cualquiera). Desde MUY PATATA (celulares viejos) hasta MUY ULTRA (PC muy potente).</summary>
        void QualityPicker(float ix, ref float cy, float iw)
        {
            int n = Settings.QualityNames.Length, q = Settings.Quality;
            UiKit.Label(new Rect(ix, cy, iw, 22), "CALIDAD GRÁFICA   ·   " + Settings.QualityHints[q], 15, UiKit.Mute); cy += 24;
            float bw = 56, gap = 8;
            if (UiKit.Button(new Rect(ix, cy, bw, 50), "◄", K.Dark, q > 0, 22)) q--;
            if (UiKit.Button(new Rect(ix + iw - bw, cy, bw, 50), "►", K.Dark, q < n - 1, 22)) q++;
            var mid = new Rect(ix + bw + gap, cy, iw - (bw + gap) * 2, 50); UiKit.Card(mid, false);
            UiKit.Label(mid, Settings.QualityNames[q], 25, q >= 6 ? UiKit.Orange : q <= 1 ? UiKit.Gold : UiKit.Cyan, TextAnchor.MiddleCenter, true, true); cy += 56;
            float sw = (iw - (n - 1) * 4) / n;
            for (int i = 0; i < n; i++) if (UiKit.Button(new Rect(ix + i * (sw + 4), cy, sw, 18), "", i == q ? K.Orange : i < q ? K.Primary : K.Dark, true, 10)) q = i;
            cy += 28;
            if (q != Settings.Quality) { Settings.Quality = q; Settings.ApplyQuality(); }
        }

        // ---------------------------------------------------------------- ventana de actualización (centro de la pantalla, bloquea todo lo demás)
        void UpdateModal(float W, float H)
        {
            var st = Updater.State; bool started = Updater.ApplyStarted, err = st == Updater.St.Error, done = st == Updater.St.Done, android = Application.platform == RuntimePlatform.Android;
            if (Event.current.type == EventType.Repaint) { var old = GUI.color; GUI.color = new Color(0, 0, 0, .8f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = old; }
            float extra = Updater.NeedText != "" && !android ? 14 : 0, pw = Mathf.Min(W - 40, 780), ph = (started ? 440 : Updater.CanDismiss ? 400 : 380) + extra; var r = new Rect((W - pw) / 2, (H - ph) / 2, pw, ph); UiKit.Panel(r); UiKit.Panel(r);   // dos capas: bien opaca
            float ix = r.x + 36, iw = r.width - 72, cy = r.y + 24;
            UiKit.Label(new Rect(ix, cy, iw, 56), Updater.NewVersion ? "¡HAY UNA VERSIÓN NUEVA!" : "HAY ARCHIVOS DISTINTOS", 46, UiKit.Orange, TextAnchor.MiddleCenter, true, true); cy += 62;
            UiKit.Label(new Rect(ix, cy, iw, 30), Updater.NewVersion ? $"Versión {Updater.LatestVersion}   ·   la tuya es la {Updater.LocalVersion}" : $"{Updater.Differences} archivo(s) no coinciden con la versión {Updater.LatestVersion} de GitHub", 20, UiKit.White, TextAnchor.MiddleCenter, false); cy += 40;
            bool nueva = Updater.NewVersion;
            string need = Updater.NeedText;   // «7 archivos (2 nuevos) · 12,4 MB»: solo se bajan los archivos que faltan o son distintos
            string info = android ? "Se descarga el APK y se abre el instalador de Android: tocá «Instalar»."
                : need != "" ? (nueva ? "Se bajan solo los archivos que cambiaron" : "Se reemplazan solo los archivos distintos") + $" ({need}).\nEl juego se cierra un momento y se vuelve a abrir."
                : nueva ? "Se descarga e instala sola: el juego se cierra un momento y se vuelve a abrir." : "Se actualizan los archivos: el juego se cierra un momento y se vuelve a abrir.";
            UiKit.Label(new Rect(ix, cy, iw, 70), info + (nueva ? "\nSi no actualizás, no vas a poder jugar en LAN con los que ya tienen la versión nueva." : "\nSi no actualizás, el juego puede fallar o no conectar por LAN con otros."), 16, UiKit.Mute, TextAnchor.UpperCenter, false, false, false, true); cy += need != "" && !android ? 84 : 70;
            if (!started)
            {
                if (UiKit.Button(new Rect(ix + 40, cy, iw - 80, 74), "ACTUALIZAR AHORA", K.Orange, true, 34)) Updater.Apply();
                if (Updater.AutoOn && nueva)
                {
                    if (Updater.AutoAt < 0f) Updater.AutoAt = Time.unscaledTime + 8f; float left = Updater.AutoAt - Time.unscaledTime;
                    UiKit.Label(new Rect(ix, cy + 82, iw, 28), $"Se actualiza sola en {Mathf.Max(0, Mathf.CeilToInt(left))} s…", 18, UiKit.Gold, TextAnchor.MiddleCenter, true);
                    if (left <= 0f) Updater.Apply();
                }
                if (Updater.CanDismiss && UiKit.Button(new Rect(ix + 120, cy + 84, iw - 240, 40), "MÁS TARDE", K.Ghost, true, 16)) Updater.Dismiss();   // solo con la misma versión: una versión nueva no se puede saltear
                return;
            }
            // al tocar ACTUALIZAR: abajo aparece la barra de progreso con el porcentaje en el medio
            var btn = new Rect(ix + 40, cy, iw - 80, 56); if (!err && !done) UiKit.Button(btn, "ACTUALIZANDO…", K.Dark, false, 24); cy += 66;
            UiKit.Label(new Rect(ix, cy, iw, 44), Updater.Status, 15, err ? UiKit.Bad : done ? UiKit.Gold : UiKit.White, TextAnchor.MiddleCenter, false, false, false, true); cy += 50;
            var bar = new Rect(ix, cy, iw, 44); UiKit.Bar(bar, Updater.Progress, err ? UiKit.Bad : UiKit.Cyan);
            UiKit.Label(bar, Mathf.RoundToInt(Mathf.Clamp01(Updater.Progress) * 100f) + " %", 26, UiKit.White, TextAnchor.MiddleCenter, true, false, true); cy += 58;
            if (err)
            {
                float bw = (iw - 16) / 2;
                if (UiKit.Button(new Rect(ix, cy, bw, 52), "REINTENTAR", K.Orange, !Updater.IsBusy, 22)) Updater.Apply();
                if (UiKit.Button(new Rect(ix + bw + 16, cy, bw, 52), "SEGUIR SIN ACTUALIZAR", K.Ghost, true, 16)) Updater.Dismiss();
            }
        }

        // ---------------------------------------------------------------- controles táctiles
        static readonly string[] SchemeShort = { "Joystick a la izquierda · acelera sola", "Flechas IZQ/DER · botón GAS", "Volante: inclinás el celular", "Joystick: arriba acelera, abajo frena", "Tocar mitad izquierda o derecha" };
        void ControlsMenu(float W, float H)
        {
            float x = 40, y = 82, ph = H - 122, pw = Mathf.Min(W - 80, 1120), pad = 30; UiKit.Panel(new Rect(x, y, pw, ph));
            float lx = x + pad, lw = 410, cy = y + 12; int cur = LocalInput.Scheme;
            UiKit.Label(new Rect(lx, cy, lw, 50), "CONTROLES", 42, UiKit.Cyan, TextAnchor.MiddleLeft, true, true); cy += 50;
            UiKit.Label(new Rect(lx, cy, lw, 22), "ELEGÍ UN SISTEMA Y PROBALO", 15, UiKit.Mute); cy += 24;
            for (int i = 0; i < LocalInput.SchemeNames.Length; i++)
            {
                var cr = new Rect(lx, cy, lw, 60); UiKit.Card(cr, i == cur);
                UiKit.Label(new Rect(cr.x + 16, cr.y + 2, lw - 32, 30), LocalInput.SchemeNames[i], 22, i == cur ? UiKit.Cyan : UiKit.White); UiKit.Label(new Rect(cr.x + 16, cr.y + 31, lw - 32, 26), SchemeShort[i], 14, UiKit.Mute, TextAnchor.MiddleLeft, false);
                if (GUI.Button(cr, GUIContent.none, GUIStyle.none)) { LocalInput.Scheme = i; World.GameAudio.PlayPop(); if (i == 2) LocalInput.CalibrateTilt(); }
                cy += 66;
            }
            float by = y + ph - 58;
            if (UiKit.Button(new Rect(lx, by - 64, lw, 54), "PROBAR EN CONTRARRELOJ", K.Orange, true, 21)) { pItems = false; StartPractice(0); }
            if (UiKit.Button(new Rect(lx, by, 200, 46), "← VOLVER", K.Ghost, true, 20)) screen = Screen_.Settings;

            // vista previa de la pantalla del celular
            float rx = lx + lw + 36, rw = pw - pad * 2 - lw - 36, ry = y + 16; float k = rw / 1280f; var pv = new Rect(rx, ry, rw, 720f * k); UiKit.Card(pv, false);
            UiKit.Label(new Rect(pv.x, pv.y + 6, pv.width, 22), "ASÍ SE VE EN TU PANTALLA", 13, UiKit.Mute, TextAnchor.MiddleCenter, false);
            Color Tint(LocalInput.Btn b) => b == LocalInput.Btn.Turbo ? UiKit.Orange : b == LocalInput.Btn.Brake ? UiKit.Bad : b == LocalInput.Btn.Item ? UiKit.Gold : b == LocalInput.Btn.Gas ? UiKit.Good : UiKit.Cyan;
            if (cur == 0 || cur == 3) { var z = new Rect(pv.x + 8, pv.y + pv.height * .25f, pv.width * .42f, pv.height * .5f); UiKit.Card(z, false, false); UiKit.Label(z, cur == 0 ? "ARRASTRÁ\n(izq. / der.)" : "ARRASTRÁ\narriba = gas · abajo = freno", 14, UiKit.Mute, TextAnchor.MiddleCenter, false, false, false); }
            if (cur == 4) { var zl = new Rect(pv.x + 8, pv.y + pv.height * .2f, pv.width * .5f - 12, pv.height * .45f); var zr = new Rect(pv.x + pv.width * .5f + 4, zl.y, zl.width, zl.height); UiKit.Card(zl, false, false); UiKit.Card(zr, false, false); UiKit.Label(zl, "GIRA A LA\nIZQUIERDA", 14, UiKit.Mute, TextAnchor.MiddleCenter, false, false, false); UiKit.Label(zr, "GIRA A LA\nDERECHA", 14, UiKit.Mute, TextAnchor.MiddleCenter, false, false, false); }
            if (cur == 2) UiKit.Label(new Rect(pv.x + 8, pv.y + pv.height * .3f, pv.width * .5f, 80), "INCLINÁ EL CELULAR\ncomo un volante", 15, UiKit.Mute, TextAnchor.MiddleCenter, false, false, false);
            foreach (LocalInput.Btn b in System.Enum.GetValues(typeof(LocalInput.Btn)))
            {
                if (!LocalInput.Has(b, cur)) continue; var l = LocalInput.Layout(b, cur, 1f, 1280f); var rr = new Rect(pv.x + l.x * k, pv.y + l.y * k, l.width * k, l.height * k);
                UiKit.PadVisual(rr, b == LocalInput.Btn.Item ? "OBJETO" : LocalInput.Label(b), false, Tint(b));
            }
            ry = pv.yMax + 10;
            UiKit.Label(new Rect(rx, ry, rw, 60), LocalInput.SchemeInfo[cur], 15, UiKit.White, TextAnchor.UpperLeft, false, false, false, true); ry += 62;
            if (cur == 2)
            {
                float hw = (rw - 14) / 2;
                UiKit.Label(new Rect(rx, ry, hw, 20), "SENSIBILIDAD", 14, UiKit.Mute); UiKit.Label(new Rect(rx + hw + 14, ry, hw, 20), "INVERTIR GIRO", 14, UiKit.Mute); ry += 22;
                LocalInput.TiltSensIndex = UiKit.Seg(new Rect(rx, ry, hw, 44), new[] { "BAJA", "MEDIA", "ALTA" }, LocalInput.TiltSensIndex, 17);
                LocalInput.TiltInvert = UiKit.Seg(new Rect(rx + hw + 14, ry, hw, 44), new[] { "NO", "SÍ" }, LocalInput.TiltInvert ? 1 : 0, 18) == 1; ry += 52;
                if (UiKit.Button(new Rect(rx, ry, hw, 44), "CALIBRAR AHORA", K.Dark, true, 17)) LocalInput.CalibrateTilt();
                if (LocalInput.HasTilt) { UiKit.Bar(new Rect(rx + hw + 14, ry + 10, hw, 24), .5f + LocalInput.TiltSteer() * .5f, UiKit.Cyan); } else UiKit.Label(new Rect(rx + hw + 14, ry, hw, 44), "Sin sensor (en el celular sí)", 14, UiKit.Gold, TextAnchor.MiddleLeft, false, false, false, true);
            }
            else UiKit.Label(new Rect(rx, ry, rw, 44), "Durante la carrera podés cambiar de sistema con el botón CONTROL (arriba a la derecha).", 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, false, true);
        }

        // ---------------------------------------------------------------- sala previa a la carrera
        void DrawLobby(float W, float H, List<PlayerSki> skis, PlayerSki me, bool host, RoomState rs)
        {
            float pw = Mathf.Min(1120, W - 40), ph = H - 40; var pr = new Rect(20, 20, pw, ph); UiKit.Panel(pr);
            float colW = (pw - 90) / 2, lx = pr.x + 30, rx = lx + colW + 30, cy = pr.y + 22;
            UiKit.Label(new Rect(lx, cy, pw - 60, 44), host ? $"{roomName}" : "Sala de " + (skis.Count > 0 ? skis[0].Alias.Value.ToString() : ""), 34, UiKit.Cyan, TextAnchor.MiddleLeft, true, true);
            if (host) UiKit.Label(new Rect(rx, cy + 6, colW, 32), $"IP {LocalIp}  ·  puerto {Port()}", 20, UiKit.Mute, TextAnchor.MiddleRight, false);
            cy += 54; float top = cy;
            // ---- columna izquierda: pilotos ----
            UiKit.Label(new Rect(lx, cy, colW, 24), "PILOTOS", 15, UiKit.Mute); cy += 26;
            foreach (var s in skis)
            {
                var rr = new Rect(lx, cy, colW, 50); UiKit.Card(rr, s == me);
                var old = GUI.color; GUI.color = SkiVisual.Team[Mathf.Clamp(s.ColorIndex.Value, 0, 3)]; if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(rr.x + 14, rr.y + 15, 20, 20), Texture2D.whiteTexture); GUI.color = old;
                string nm = (!s.IsBot && s.OwnerClientId == NetworkManager.ServerClientId ? "♛ " : "") + s.Alias.Value; string tag = s.Platform.Value == 0 ? "PC" : s.Platform.Value == 1 ? "CELULAR" : "BOT " + BotProfile.Label((BotDifficulty)s.Difficulty.Value).ToUpper();
                UiKit.Label(new Rect(rr.x + 46, rr.y, colW - 250, 50), nm, 22, UiKit.White); UiKit.Label(new Rect(rr.x + colW - 280, rr.y, 120, 50), tag, 14, UiKit.Mute, TextAnchor.MiddleLeft);
                string ping; Color pc = UiKit.Mute; if (s.IsBot) ping = "IA"; else if (s.OwnerClientId == NetworkManager.ServerClientId) ping = "local"; else if (s.PingMs.Value < 0) ping = "midiendo…"; else { ping = s.PingMs.Value + " ms"; pc = PingTracker.ColorFor(PingTracker.BandFor(s.PingMs.Value)); }
                UiKit.Label(new Rect(rr.x + colW - 164, rr.y, 80, 50), ping, 17, pc, TextAnchor.MiddleRight); if (s.Ready.Value) UiKit.Label(new Rect(rr.xMax - 72, rr.y, 64, 50), "LISTO", 15, UiKit.Good, TextAnchor.MiddleRight);
                cy += 56;
            }
            cy += 8;
            if (me != null)
            {
                UiKit.Label(new Rect(lx, cy, colW, 22), "TU COLOR", 15, UiKit.Mute); cy += 24; float sw = (colW - 30) / 4;
                for (int i = 0; i < 4; i++) { var r = new Rect(lx + i * (sw + 10), cy, sw, 46); UiKit.Swatch(r, SkiVisual.Team[i], colorPref == i, true); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { colorPref = i; PlayerPrefs.SetInt("color", i); me.SetColorServerRpc(i); } }
                cy += 52;
            }
            // ---- columna derecha: reglas ----
            float ry = top; UiKit.Label(new Rect(rx, ry, colW, 24), "CARRERA · Circuito " + TrackData.Names[Mathf.Clamp(rs != null ? rs.Circuit.Value : 0, 0, TrackData.CircuitCount - 1)], 15, UiKit.Mute); ry += 26;
            if (host && me != null)
            {
                UiKit.Label(new Rect(rx, ry, 140, 46), "Vueltas", 19, UiKit.White); int lp = rs.Laps.Value; int li = System.Array.IndexOf(lapVals, lp); int nli = UiKit.Seg(new Rect(rx + 140, ry, colW - 140, 46), lapLabels, li < 0 ? 1 : li, 21);
                if (nli != li) { rs.Laps.Value = lapVals[nli]; pLaps = lapVals[nli]; HostChanged("Vueltas: " + lapVals[nli]); } ry += 54;
                UiKit.Label(new Rect(rx, ry, 140, 46), "Circuito", 19, UiKit.White); int ci = rs.Circuit.Value; var cn = new string[TrackData.CircuitCount]; for (int q = 0; q < cn.Length; q++) cn[q] = TrackData.Names[q]; int nci = UiKit.Seg(new Rect(rx + 140, ry, colW - 140, 46), cn, ci, 14);
                if (nci != ci) { if (Profile.OwnsCircuit(nci)) { SetCircuit(nci); rs.ServerSetCircuit(nci); HostChanged("Circuito: " + TrackData.Names[nci]); } else message = "Circuito bloqueado: corré la Copa Caribe para abrirlo."; } ry += 54;
                UiKit.Label(new Rect(rx, ry, 140, 46), "Hora", 19, UiKit.White); int ti = UiKit.Seg(new Rect(rx + 140, ry, colW - 140, 46), Settings.TodNames, rs.TimeOfDay.Value, 15);
                if (ti != rs.TimeOfDay.Value) { rs.TimeOfDay.Value = ti; Settings.Tod = ti; HostChanged("Hora del día: " + Settings.TodNames[ti]); } ry += 54;
                UiKit.Label(new Rect(rx, ry, 190, 46), "Mejoras tienda", 19, UiKit.White); int ui = UiKit.Seg(new Rect(rx + 190, ry, colW - 190, 46), new[] { "NO", "SÍ" }, rs.UpgradesOn.Value ? 1 : 0, 20);
                if ((ui == 1) != rs.UpgradesOn.Value) { rs.UpgradesOn.Value = ui == 1; HostChanged(ui == 1 ? "Mejoras de la tienda: activadas" : "Mejoras de la tienda: desactivadas (todos iguales)"); } ry += 54;
                UiKit.Label(new Rect(rx, ry, 120, 46), "Modo", 19, UiKit.White); int mo = UiKit.Seg(new Rect(rx + 120, ry, colW - 120, 46), new[] { "CARRERA", "POWER-UPS" }, rs.ItemsOn.Value ? 1 : 0, 18);
                if ((mo == 1) != rs.ItemsOn.Value) { rs.ItemsOn.Value = mo == 1; pItems = mo == 1; HostChanged(mo == 1 ? "Modo POWER-UPS: cajas con objetos" : "Modo carrera clásica"); } ry += 54;
                UiKit.Label(new Rect(rx, ry, 120, 46), "Bots", 19, UiKit.White); int bm = UiKit.Seg(new Rect(rx + 120, ry, colW - 120, 46), new[] { "SIN BOTS", "MANUAL", "COMPLETAR" }, (int)bots.Mode, 15);
                if (bm != (int)bots.Mode) { bots.Mode = (BotMode)bm; if (bots.Mode != BotMode.Manual) bots.Rebalance(); HostChanged(bots.Mode == BotMode.Sin ? "Bots desactivados" : bots.Mode == BotMode.Manual ? "Bots en modo manual" : "La sala se completa con bots"); } ry += 54;
                if (bots.Mode != BotMode.Sin)
                {
                    float hw = (colW - 10) / 2;
                    if (UiKit.Button(new Rect(rx, ry, hw, 42), "+ AGREGAR BOT", K.Dark, true, 17) && bots.AddBot(bots.DefaultDifficulty)) HostChanged("El anfitrión agregó un bot");
                    if (UiKit.Button(new Rect(rx + hw + 10, ry, hw, 42), "– QUITAR BOT", K.Dark, true, 17) && bots.RemoveBot()) HostChanged("El anfitrión quitó un bot"); ry += 48;
                    var botList = new List<PlayerSki>(bots.Bots()); if (botList.Count > 0)
                    {
                        float bwid = (colW - 8 * (botList.Count - 1)) / botList.Count;   // los bots van en una sola fila: tocar uno cambia su dificultad
                        for (int q = 0; q < botList.Count; q++) { var bt = botList[q]; if (UiKit.Button(new Rect(rx + q * (bwid + 8), ry, bwid, 36), $"{bt.Alias.Value.ToString().Replace(" · BOT", "")}: {BotProfile.Label((BotDifficulty)bt.Difficulty.Value)}", K.Ghost, true, 14)) { var nd = (BotDifficulty)(((int)bt.Difficulty.Value + 1) % 4); bots.SetDifficulty(bt, nd); HostChanged($"{bt.Alias.Value} ahora es {BotProfile.Label(nd)}"); } }
                        ry += 40; UiKit.Label(new Rect(rx, ry - 2, colW, 18), "Tocá un bot para cambiar su dificultad", 12, UiKit.Mute, TextAnchor.MiddleLeft, false); ry += 18;
                    }
                }
            }
            else if (rs != null)
            {
                UiKit.Pill(new Rect(rx, ry, colW, 44), $"{TrackData.Names[Mathf.Clamp(rs.Circuit.Value, 0, TrackData.CircuitCount - 1)]}  ·  {rs.Laps.Value} vueltas  ·  {Settings.TodNames[Mathf.Clamp(rs.TimeOfDay.Value, 0, 3)]}  ·  mejoras {(rs.UpgradesOn.Value ? "SÍ" : "NO")}  ·  {(rs.ItemsOn.Value ? "POWER-UPS" : "carrera")}", 18, UiKit.White, TextAnchor.MiddleCenter);
            }
            // ---- botones de abajo ----
            float by = pr.yMax - 28 - 66;
            if (me != null)
            {
                if (host)
                {
                    string wait = ""; foreach (var s in skis) if (!s.IsBot && s.OwnerClientId != NetworkManager.ServerClientId && !s.Ready.Value) wait = "Esperando a " + s.Alias.Value; bool can = skis.Count >= 2 && wait == "";
                    if (UiKit.Button(new Rect(rx, by, colW, 66), "INICIAR CARRERA", K.Orange, can, 30)) rs.ServerStart();
                    string info = skis.Count < 2 ? "Estás solo: agregá un bot o esperá a un amigo." : wait; if (info != "") UiKit.Label(new Rect(rx, by - 30, colW, 26), info, 17, UiKit.Gold, TextAnchor.MiddleCenter);
                }
                else if (UiKit.Button(new Rect(rx, by, colW, 66), me.Ready.Value ? "CANCELAR LISTO" : "¡LISTO!", me.Ready.Value ? K.Dark : K.Orange, true, 30)) me.SetReadyServerRpc(!me.Ready.Value);
            }
            if (UiKit.Button(new Rect(lx, by + 8, 250, 50), "SALIR DE LA SALA", K.Ghost, true, 19)) Leave();
        }
    }
}
