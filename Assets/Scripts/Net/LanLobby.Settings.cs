using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using JetSkiRivals.Inputs;
using JetSkiRivals.Meta;
using JetSkiRivals.UI;
using JetSkiRivals.World;
using K = JetSkiRivals.UI.UiKit.Kind;

namespace JetSkiRivals.Net
{
    /// <summary>Ajustes con pestañas (GENERAL · GRÁFICOS · SONIDO · PANTALLA · CÁMARA · CONTROLES), teclas configurables en PC y editor de botones táctiles para el celular.</summary>
    public partial class LanLobby
    {
        int setTab;
        static readonly string[] SetTabs = { "GENERAL", "GRÁFICOS", "SONIDO", "PANTALLA", "CÁMARA", "CONTROLES" };
        static readonly string[] NoSi = { "NO", "SÍ" };
        static Rect OptRow(float x, float y, float w, string label) { UiKit.Label(new Rect(x, y, w, 22), label, 15, UiKit.Mute); return new Rect(x, y + 24, w, 48); }

        void SettingsMenu(float W, float H)
        {
            float x = 40, y = 82, ph = H - 122, pw = Mathf.Min(W - 80, 1120), pad = 28; UiKit.Panel(new Rect(x, y, pw, ph));
            float tx = x + pad, tw = 196; UiKit.Label(new Rect(tx, y + 8, tw + 60, 48), "AJUSTES", 40, UiKit.Cyan, TextAnchor.MiddleLeft, true, true);
            float th = Mathf.Clamp((ph - 64 - 66 - 5 * 6) / 6f, 36f, 52f);
            for (int i = 0; i < SetTabs.Length; i++)
                if (UiKit.Button(new Rect(tx, y + 62 + i * (th + 6), tw, th), SetTabs[i], i == setTab ? K.Primary : K.Dark, true, 19)) { setTab = i; KeyBinds.CancelCapture(); confirmReset = false; resetKeysArmed = false; }
            if (UiKit.Button(new Rect(tx, y + ph - 62, tw, 46), "← VOLVER", K.Ghost, true, 20)) { PlayerPrefs.Save(); KeyBinds.CancelCapture(); screen = Screen_.Menu; }
            float cx = tx + tw + 34, cw = x + pw - pad - cx, cy = y + 12;
            UiKit.Label(new Rect(cx, cy, cw, 44), SetTabs[setTab], 32, UiKit.Cyan, TextAnchor.MiddleLeft, true, true); cy += 50;
            switch (setTab)
            {
                case 0: TabGeneral(cx, cy, cw); break;
                case 1: TabGraphics(cx, cy, cw); break;
                case 2: TabSound(cx, cy, cw); break;
                case 3: TabScreen(cx, cy, cw); break;
                case 4: TabCamera(cx, cy, cw); break;
                default: TabControls(cx, cy, cw, H); break;
            }
        }

        // ------------------------------------------------------------ GENERAL
        void TabGeneral(float cx, float cy, float cw)
        {
            float hw = (cw - 16) / 2;
            var r = OptRow(cx, cy, cw, "ALIAS  ·  tu nombre en las carreras"); alias = UiKit.Field(r, alias, 16, 26, TextAnchor.MiddleLeft, UiKit.FieldMode.Text, "TU ALIAS (nombre en las carreras)"); roomName = "Sala de " + alias; PlayerPrefs.SetString(hostPrefsKey, alias); cy += 80;
            r = OptRow(cx, cy, hw, "PING EN PANTALLA"); showPingHud = UiKit.Seg(r, NoSi, showPingHud ? 1 : 0, 21) == 1; Settings.ShowPing = showPingHud;
            r = OptRow(cx + hw + 16, cy, hw, "FPS EN PANTALLA"); { bool v = UiKit.Seg(r, NoSi, Settings.ShowFps ? 1 : 0, 21) == 1; if (v != Settings.ShowFps) Settings.ShowFps = v; } cy += 80;
            UiKit.Label(new Rect(cx, cy, cw, 22), "PROGRESO", 15, UiKit.Mute); cy += 24;
            if (confirmReset && Time.unscaledTime > confirmUntil) confirmReset = false;
            if (UiKit.Button(new Rect(cx, cy, cw, 54), confirmReset ? "TOCÁ DE NUEVO PARA BORRAR TODO" : "REINICIAR MONEDAS Y MEJORAS", confirmReset ? K.Orange : K.Dark, true, 19))
            { if (confirmReset) { Profile.ResetAll(); confirmReset = false; message = "Progreso reiniciado."; } else { confirmReset = true; confirmUntil = Time.unscaledTime + 4f; } }
            cy += 70;
            UiKit.Label(new Rect(cx, cy, cw, 24), $"Jet Ski Rivals {Application.version}  ·  {(Application.isMobilePlatform ? "Android" : "Windows")}", 17, UiKit.White, TextAnchor.MiddleLeft, true, false, true);
            UiKit.Label(new Rect(cx, cy + 26, cw, 44), "Tus ajustes, tus teclas y el diseño de tus botones se guardan solos y siguen ahí cuando actualizás el juego.", 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
        }

        // ------------------------------------------------------------ GRÁFICOS
        void TabGraphics(float cx, float cy, float cw)
        {
            QualityPicker(cx, ref cy, cw);
            UiKit.Label(new Rect(cx, cy, cw, 24), "PERSONALIZAR  ·  se suma a la calidad que elegiste", 16, UiKit.Gold); cy += 28;
            var r = OptRow(cx, cy, cw, "RESOLUCIÓN INTERNA  ·  menos = más fluido, más = más nítido"); int ri = UiKit.Seg(r, Settings.RenderNames, Settings.RenderIdx, 20); if (ri != Settings.RenderIdx) { Settings.RenderIdx = ri; Settings.ApplyQuality(); } cy += 78;
            float hw = (cw - 16) / 2;
            r = OptRow(cx, cy, hw, "SOMBRAS"); int si = UiKit.Seg(r, new[] { "AUTO", "NO" }, Settings.ShadowsIdx, 20); if (si != Settings.ShadowsIdx) { Settings.ShadowsIdx = si; Settings.ApplyQuality(); }
            r = OptRow(cx + hw + 16, cy, hw, "BRILLO (BLOOM)"); int bi = UiKit.Seg(r, new[] { "AUTO", "NO" }, Settings.BloomIdx, 20); if (bi != Settings.BloomIdx) { Settings.BloomIdx = bi; Settings.ApplyQuality(); }
            cy += 78;
            if (Settings.RenderIdx != 0 || Settings.ShadowsIdx != 0 || Settings.BloomIdx != 0)
            { if (UiKit.Button(new Rect(cx, cy, 300, 42), "VOLVER TODO A AUTO", K.Ghost, true, 17)) { Settings.RenderIdx = 0; Settings.ShadowsIdx = 0; Settings.BloomIdx = 0; Settings.ApplyQuality(); } }
        }

        // ------------------------------------------------------------ SONIDO
        void TabSound(float cx, float cy, float cw)
        {
            float hw = (cw - 16) / 2;
            var r = OptRow(cx, cy, hw, "SONIDO"); bool snd = UiKit.Seg(r, NoSi, GameAudio.Enabled ? 1 : 0, 21) == 1; if (snd != GameAudio.Enabled) GameAudio.Enabled = snd;
            r = OptRow(cx + hw + 16, cy, hw, "MÚSICA"); int ml = UiKit.Seg(r, new[] { "NO", "BAJA", "MEDIA", "ALTA" }, GameMusic.Level, 17); if (ml != GameMusic.Level) GameMusic.Level = ml; cy += 80;
            r = OptRow(cx, cy, cw, $"VOLUMEN GENERAL  ·  {Mathf.RoundToInt(GameAudio.MasterVolume * 100)}%");
            float vv = UiKit.Slider(r, GameAudio.MasterVolume * 100f, 0f, 100f); if (Mathf.Abs(vv / 100f - GameAudio.MasterVolume) > .004f) GameAudio.MasterVolume = vv / 100f; cy += 84;
            UiKit.Label(new Rect(cx, cy, cw, 60), "El volumen general sube o baja todo: efectos y música. La música tiene además su propio nivel.", 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
        }

        // ------------------------------------------------------------ PANTALLA
        int dispMode = -1, dispRes = -1;
        void TabScreen(float cx, float cy, float cw)
        {
            var r = OptRow(cx, cy, cw, "LÍMITE DE CUADROS POR SEGUNDO (FPS)  ·  AUTO deja lo que decida el sistema"); int fi = UiKit.Seg(r, Settings.FpsNames, Settings.FpsIdx, 20); if (fi != Settings.FpsIdx) Settings.FpsIdx = fi; cy += 80;
            if (Application.isMobilePlatform)
            {
                r = OptRow(cx, cy, cw * .5f, "PANTALLA SIEMPRE ENCENDIDA"); bool aw = UiKit.Seg(r, NoSi, Settings.KeepAwake ? 1 : 0, 21) == 1; if (aw != Settings.KeepAwake) Settings.KeepAwake = aw; cy += 80;
                UiKit.Label(new Rect(cx, cy, cw, 60), "Con INCLINAR no tocás la pantalla y el celular podría apagarla en plena carrera: dejala en SÍ.", 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
                return;
            }
            var res = Settings.Resolutions();
            if (dispMode < 0) dispMode = Settings.ModeIdx;
            if (dispRes < 0 || dispRes >= res.Count) { dispRes = res.Count - 1; for (int i = 0; i < res.Count; i++) if (res[i].x == Screen.width && res[i].y == Screen.height) dispRes = i; }
            r = OptRow(cx, cy, cw, "MODO DE VENTANA"); dispMode = UiKit.Seg(r, Settings.ModeNames, dispMode, 20); cy += 80;
            UiKit.Label(new Rect(cx, cy, cw, 22), "RESOLUCIÓN  ·  ahora: " + Screen.width + " × " + Screen.height, 15, UiKit.Mute); cy += 24;
            float bw = 56, aw2 = 170;
            if (UiKit.Button(new Rect(cx, cy, bw, 48), "◄", K.Dark, dispRes > 0, 22)) dispRes--;
            if (UiKit.Button(new Rect(cx + cw - aw2 - bw - 8 - 8, cy, bw, 48), "►", K.Dark, dispRes < res.Count - 1, 22)) dispRes++;
            var mid = new Rect(cx + bw + 8, cy, cw - aw2 - bw * 2 - 32, 48); UiKit.Card(mid, false); UiKit.Label(mid, res[dispRes].x + " × " + res[dispRes].y, 24, UiKit.Cyan, TextAnchor.MiddleCenter, true, true);
            if (UiKit.Button(new Rect(cx + cw - aw2, cy, aw2, 48), "APLICAR", K.Orange, true, 21)) { Settings.SetDisplay(dispMode, res[dispRes].x, res[dispRes].y); message = "Pantalla: " + res[dispRes].x + " × " + res[dispRes].y + " · " + Settings.ModeNames[dispMode]; }
            cy += 62;
            r = OptRow(cx, cy, cw * .5f, "SINCRONIZACIÓN VERTICAL (VSYNC)"); int vs = UiKit.Seg(r, Settings.VsyncNames, Settings.VsyncIdx, 20); if (vs != Settings.VsyncIdx) Settings.VsyncIdx = vs;
        }

        // ------------------------------------------------------------ CÁMARA
        void TabCamera(float cx, float cy, float cw)
        {
            var r = OptRow(cx, cy, cw, "DISTANCIA DE LA CÁMARA"); int cd = UiKit.Seg(r, Settings.CamDistNames, Settings.CamDist, 20); if (cd != Settings.CamDist) Settings.CamDist = cd; cy += 80;
            r = OptRow(cx, cy, cw, "CAMPO DE VISIÓN  ·  amplio = ves más a los costados"); int fv = UiKit.Seg(r, Settings.FovNames, Settings.FovIdx, 20); if (fv != Settings.FovIdx) Settings.FovIdx = fv; cy += 80;
            float hw = (cw - 16) / 2;
            r = OptRow(cx, cy, hw, "EFECTOS DE CÁMARA"); { bool v = UiKit.Seg(r, NoSi, Settings.CamFx ? 1 : 0, 21) == 1; if (v != Settings.CamFx) Settings.CamFx = v; }
            r = OptRow(cx + hw + 16, cy, hw, "NOMBRES EN CARRERA"); { bool v = UiKit.Seg(r, NoSi, Settings.ShowNames ? 1 : 0, 21) == 1; if (v != Settings.ShowNames) Settings.ShowNames = v; } cy += 80;
            UiKit.Label(new Rect(cx, cy, cw, 44), "Efectos: vibración a toda velocidad, líneas de velocidad y campo de visión que se abre.", 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
        }

        // ------------------------------------------------------------ CONTROLES
        bool resetKeysArmed;
        static readonly LocalInput.Btn[] KeyRows = { LocalInput.Btn.Gas, LocalInput.Btn.Brake, LocalInput.Btn.Left, LocalInput.Btn.Right, LocalInput.Btn.Turbo, LocalInput.Btn.Item, LocalInput.Btn.Back, LocalInput.Btn.Reset };
        void TabControls(float cx, float cy, float cw, float H)
        {
            if (LocalInput.IsTouchDevice) { TabControlsTouch(cx, cy, cw); return; }
            // ---- teclado: cada acción con dos teclas que se pueden cambiar ----
            float c1 = cw * .46f, c2 = cw * .24f, rh = 40, gap = 5;
            UiKit.Label(new Rect(cx, cy, c1, 22), "ACCIÓN", 14, UiKit.Mute); UiKit.Label(new Rect(cx + c1, cy, c2, 22), "TECLA 1", 14, UiKit.Mute, TextAnchor.MiddleCenter); UiKit.Label(new Rect(cx + c1 + c2 + 8, cy, c2, 22), "TECLA 2", 14, UiKit.Mute, TextAnchor.MiddleCenter); cy += 24;
            foreach (var b in KeyRows)
            {
                UiKit.Label(new Rect(cx + 4, cy, c1 - 8, rh), KeyBinds.ActionName(b), 16, UiKit.White, TextAnchor.MiddleLeft, true, false, true);
                for (int s = 0; s < KeyBinds.Slots; s++)
                {
                    float bx = cx + c1 + s * (c2 + 8), bwid = s == 1 && KeyBinds.Get(b, 1) != Key.None ? c2 - 44 : c2; bool cap = KeyBinds.IsCapturing(b, s);
                    if (UiKit.Button(new Rect(bx, cy, bwid, rh), cap ? "APRETÁ UNA TECLA…" : KeyBinds.Name(KeyBinds.Get(b, s)), cap ? K.Orange : K.Dark, true, cap ? 14 : 17)) { if (cap) KeyBinds.CancelCapture(); else KeyBinds.BeginCapture(b, s); }
                    if (s == 1 && KeyBinds.Get(b, 1) != Key.None && UiKit.Button(new Rect(bx + bwid + 4, cy, 40, rh), "✕", K.Ghost, true, 16)) { KeyBinds.CancelCapture(); KeyBinds.Clear(b, 1); }
                }
                cy += rh + gap;
            }
            cy += 4; float bh = 46;
            if (resetKeysArmed && Time.unscaledTime > confirmUntil) resetKeysArmed = false;
            if (UiKit.Button(new Rect(cx, cy, cw * .48f, bh), resetKeysArmed ? "TOCÁ DE NUEVO PARA RESTABLECER" : "RESTABLECER TECLAS", resetKeysArmed ? K.Orange : K.Dark, !KeyBinds.IsDefault(), 17))
            { if (resetKeysArmed) { KeyBinds.CancelCapture(); KeyBinds.ResetAll(); resetKeysArmed = false; } else { resetKeysArmed = true; confirmUntil = Time.unscaledTime + 4f; } }
            if (UiKit.Button(new Rect(cx + cw * .52f, cy, cw * .48f, bh), "PROBAR EN CONTRARRELOJ", K.Orange, true, 17)) { pItems = false; StartPractice(0); }
            cy += bh + 6;
            UiKit.Label(new Rect(cx, cy, cw, 24), KeyBinds.Message, 15, UiKit.Gold, TextAnchor.MiddleLeft, true, false, true); cy += 26;
            UiKit.Label(new Rect(cx, cy, cw, 40), "Mando: stick izquierdo gira · gatillos aceleran y frenan · A turbo · X o RB objeto · Y a pista · LB mirar atrás. (El mando no se cambia.)", 13, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
        }

        void TabControlsTouch(float cx, float cy, float cw)
        {
            int sch = LocalInput.Scheme; float hw = (cw - 16) / 2;
            var card = new Rect(cx, cy, cw, 104); UiKit.Card(card, false);
            UiKit.Label(new Rect(card.x + 16, card.y + 6, cw - 32, 30), LocalInput.SchemeNames[sch] + (TouchLayout.IsCustom(sch) ? "   ·   diseño PERSONALIZADO ✔" : "   ·   diseño original"), 22, UiKit.Cyan);
            UiKit.Label(new Rect(card.x + 16, card.y + 38, cw - 32, 62), LocalInput.SchemeInfo[sch], 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true); cy += 114;
            if (UiKit.Button(new Rect(cx, cy, hw, 54), "ELEGIR Y PROBAR", K.Primary, true, 20)) screen = Screen_.Controls;
            if (UiKit.Button(new Rect(cx + hw + 16, cy, hw, 54), "PERSONALIZAR BOTONES", K.Orange, true, 19)) OpenPadEdit(sch, Screen_.Settings);
            cy += 70;
            var r = OptRow(cx, cy, cw, $"TRANSPARENCIA DE LOS BOTONES  ·  {Mathf.RoundToInt(TouchLayout.Opacity * 100)}%");
            float ov = UiKit.Slider(r, TouchLayout.Opacity * 100f, 20f, 100f); if (Mathf.Abs(ov / 100f - TouchLayout.Opacity) > .004f) TouchLayout.Opacity = ov / 100f; cy += 84;
            UiKit.Label(new Rect(cx, cy, cw, 90), "En PERSONALIZAR BOTONES movés cada botón con el dedo, le cambiás el tamaño y agregás los que quieras (por ejemplo un GAS en otro lado). Cada sistema guarda su propio diseño y se mantiene al actualizar el juego.", 14, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
        }

        // ============================================================ EDITOR DE BOTONES TÁCTILES
        Screen_ padBack = Screen_.Settings; int padScheme, padSel = -1, padDrag = -1; Vector2 padOff; TouchLayout.Item[] padItems; float padOpacity = .7f, padArmUntil, padMsgUntil; string padMsg = "";
        const float PadBar = 152f;

        void OpenPadEdit(int sch, Screen_ back)
        {
            padScheme = Mathf.Clamp(sch, 0, LocalInput.SchemeNames.Length - 1); padBack = back; padItems = TouchLayout.Snapshot(padScheme); padSel = -1; padDrag = -1; padOpacity = TouchLayout.Opacity; padArmUntil = 0; padMsg = ""; screen = Screen_.PadEdit;
        }
        void PadMsg(string m) { padMsg = m; padMsgUntil = Time.unscaledTime + 3.5f; }
        static Color PadTint(LocalInput.Btn b) => b == LocalInput.Btn.Turbo ? UiKit.Orange : b == LocalInput.Btn.Brake ? UiKit.Bad : b == LocalInput.Btn.Item ? UiKit.Gold : b == LocalInput.Btn.Gas ? UiKit.Good : UiKit.Cyan;

        /// <summary>Arrastre con el dedo o el ratón (lee el puntero del sistema de entrada: así anda igual en PC y en el celular).</summary>
        void PadEditPointer()
        {
            if (padItems == null) return; var p = Pointer.current; if (p == null) return;
            Vector2 px = p.position.ReadValue(); bool down = p.press.isPressed, began = p.press.wasPressedThisFrame; float sw = Screen.width, sh = Screen.height, u = sh / 720f, rw = sw / u;
            Vector2 gp = new Vector2(px.x, sh - px.y);   // píxeles, origen arriba a la izquierda
            if (began && gp.y / scale > PadBar)
            {
                padSel = -1; padDrag = -1;
                for (int i = padItems.Length - 1; i >= 0; i--)
                {
                    var it = padItems[i]; if (!it.on) continue;
                    if (TouchLayout.Px(it, u, rw).Contains(gp)) { padSel = i; padDrag = i; padOff = new Vector2(it.cx * sw - gp.x, it.cy * sh - gp.y); break; }
                }
            }
            if (padDrag >= 0)
            {
                if (!down) { padDrag = -1; return; }
                PadMoveTo(padDrag, gp.x + padOff.x, gp.y + padOff.y);
            }
        }
        /// <summary>Mueve el botón «i» a (x, y) en píxeles de pantalla, sin dejarlo salir ni meterse bajo la barra de herramientas.</summary>
        void PadMoveTo(int i, float x, float y)
        {
            var it = padItems[i]; float sw = Screen.width, sh = Screen.height, u = sh / 720f, hw = it.w * u / 2f, hh = it.h * u / 2f;
            x = Mathf.Clamp(x, hw, sw - hw); y = Mathf.Clamp(y, PadBar * scale + hh, sh - hh); it.cx = x / sw; it.cy = y / sh;
        }

        void PadSave()
        {
            string err = TouchLayout.Commit(padScheme, padItems); if (err != null) { PadMsg(err); return; }
            TouchLayout.Opacity = padOpacity; message = "Diseño guardado: " + LocalInput.SchemeNames[padScheme] + "."; screen = padBack;
        }

        /// <summary>Prueba automática (-paddrag): arrastra botones con un ratón falso, agrega un GAS, cambia su tamaño y guarda el diseño de CLÁSICO.</summary>
        System.Collections.IEnumerator PadDragTest()
        {
            var ms = Mouse.current; if (ms == null) { Debug.Log("[JSR] PADDRAG sin ratón"); yield break; }
            yield return null; yield return null; OpenPadEdit(0, Screen_.Settings); yield return null;
            float sw = Screen.width, sh = Screen.height, u = sh / 720f, rw = sw / u;
            void Pos(Vector2 gp, bool down) { InputSystem.QueueStateEvent(ms, new MouseState { position = new Vector2(gp.x, sh - gp.y), buttons = (ushort)(down ? 1 : 0) }); }
            System.Collections.IEnumerator Drag(int bi, Vector2 toFrac)
            {
                var from = TouchLayout.Px(padItems[bi], u, rw).center; var to = new Vector2(toFrac.x * sw, toFrac.y * sh);
                Pos(from, true); yield return null; for (int i = 1; i <= 4; i++) { Pos(Vector2.Lerp(from, to, i / 4f), true); yield return null; } Pos(to, false); yield return null; yield return null;
            }
            var t = (int)LocalInput.Btn.Turbo; var g = (int)LocalInput.Btn.Gas;
            Debug.Log($"[JSR] PADDRAG TURBO antes: cx={padItems[t].cx:0.00} cy={padItems[t].cy:0.00} elegido={padSel}");
            yield return Drag(t, new Vector2(.30f, .45f));
            Debug.Log($"[JSR] PADDRAG TURBO después de arrastrarlo a (0,30 ; 0,45): cx={padItems[t].cx:0.00} cy={padItems[t].cy:0.00} elegido={padSel}");
            padItems[g].on = true; padSel = g; PadMoveTo(g, padItems[g].cx * sw, padItems[g].cy * sh);
            Debug.Log($"[JSR] PADDRAG GAS agregado en cx={padItems[g].cx:0.00} cy={padItems[g].cy:0.00}");
            yield return Drag(g, new Vector2(.80f, .55f));
            Debug.Log($"[JSR] PADDRAG GAS arrastrado a (0,80 ; 0,55): cx={padItems[g].cx:0.00} cy={padItems[g].cy:0.00}");
            yield return Drag(t, new Vector2(-.5f, -.5f));
            Debug.Log($"[JSR] PADDRAG TURBO arrastrado fuera de la pantalla (se limita): cx={padItems[t].cx:0.00} cy={padItems[t].cy:0.00} (borde de la barra = {PadBar * scale / sh:0.00})");
            yield return Drag(t, new Vector2(.30f, .45f));
            padItems[g].w = padItems[g].h = 210f; PadMoveTo(g, padItems[g].cx * sw, padItems[g].cy * sh);
            PadSave(); yield return null;
            Debug.Log($"[JSR] PADDRAG guardado: personalizado={TouchLayout.IsCustom(0)} pantalla={screen} json={PlayerPrefs.GetString("ctl_layout", "").Length} caracteres · GAS en CLÁSICO ahora: {LocalInput.Has(LocalInput.Btn.Gas, 0)}");
        }

        static readonly int[] PadChipOrder = { 2, 1, 3, 4, 0, 5, 6, 7 };
        void PadGhost(Rect r, string t)
        {
            if (Event.current.type != EventType.Repaint) return; var old = GUI.color; GUI.color = new Color(1, 1, 1, .22f); UiKit.Panel(r, true); GUI.color = old;
            UiKit.Label(r, t, 13, new Color(1, 1, 1, .45f), TextAnchor.MiddleCenter, false, false, false);
        }

        void PadEditMenu(float W, float H)
        {
            if (padItems == null) OpenPadEdit(LocalInput.Scheme, Screen_.Settings);
            UiKit.TopShade(new Rect(0, 0, W, H), .30f);
            if (Event.current.type == EventType.Repaint)
            {
                var old = GUI.color; GUI.color = new Color(1, 1, 1, .06f);
                for (int i = 1; i < 6; i++) GUI.DrawTexture(new Rect(W * i / 6f - .5f, 0, 1, H), Texture2D.whiteTexture);
                for (int j = 1; j < 4; j++) GUI.DrawTexture(new Rect(0, H * j / 4f - .5f, W, 1), Texture2D.whiteTexture);
                GUI.color = old;
            }
            // lo que ya ocupa la pantalla durante la carrera (solo como guía)
            PadGhost(new Rect(14, 14, 150, 74), "POSICIÓN"); PadGhost(new Rect(14, 96, 280, 132), "RIVALES"); PadGhost(new Rect(W / 2 - 150, 12, 300, 74), "VUELTA"); PadGhost(new Rect(W - 205, 112, 190, 150), "MINIMAPA");
            PadGhost(new Rect(W / 2 - 146, H - 150, 292, 136), "VELOCIDAD · TURBO"); PadGhost(new Rect(W / 2 - 146, H - 194, 150, 36), "MONEDAS"); PadGhost(new Rect(W - 206, 8, 192, 42), "SALIR"); PadGhost(new Rect(W - 310, 56, 296, 44), "CONTROL · TABLA");
            float u = Screen.height / 720f, rw = Screen.width / u, k = padOpacity / .7f;
            for (int i = 0; i < padItems.Length; i++)
            {
                var it = padItems[i]; if (!it.on) continue; var px = TouchLayout.Px(it, u, rw); var rr = new Rect(px.x / scale, px.y / scale, px.width / scale, px.height / scale);
                if (i == padSel) UiKit.Card(new Rect(rr.x - 9, rr.y - 9, rr.width + 18, rr.height + 18), true);
                UiKit.PadVisual(rr, LocalInput.Label((LocalInput.Btn)i), i == padDrag, PadTint((LocalInput.Btn)i), k);
            }

            // ---- barra de herramientas ----
            UiKit.TopShade(new Rect(0, 0, W, PadBar), .74f);
            UiKit.Label(new Rect(18, 6, W - 560, 40), "PERSONALIZAR  ·  " + LocalInput.SchemeNames[padScheme], 28, UiKit.Cyan, TextAnchor.MiddleLeft, true, true);
            float bx = W - 18;
            if (UiKit.Button(new Rect(bx - 150, 8, 150, 44), "GUARDAR", K.Primary, true, 21)) PadSave(); bx -= 160;
            bool armed = Time.unscaledTime < padArmUntil;
            if (UiKit.Button(new Rect(bx - 190, 8, 190, 44), armed ? "¿SEGURO?" : "RESTABLECER", armed ? K.Orange : K.Dark, true, 19))
            {
                if (armed) { TouchLayout.Reset(padScheme); padItems = TouchLayout.Snapshot(padScheme); padSel = padDrag = -1; padArmUntil = 0; PadMsg("Diseño original restaurado."); } else padArmUntil = Time.unscaledTime + 3f;
            }
            bx -= 200;
            if (UiKit.Button(new Rect(bx - 130, 8, 130, 44), "CANCELAR", K.Ghost, true, 19)) screen = padBack;
            UiKit.Label(new Rect(18, 44, W - 36, 24), "Tocá un botón y arrastralo para moverlo. Los de abajo agregan o sacan botones. GUARDAR lo deja para siempre.", 14, UiKit.Mute, TextAnchor.MiddleLeft, false, false, true);
            float cw = (W - 36 - 7 * 6) / 8f;
            for (int n = 0; n < PadChipOrder.Length; n++)
            {
                int bi = PadChipOrder[n]; var it = padItems[bi]; string lab = LocalInput.Label((LocalInput.Btn)bi);
                if (UiKit.Button(new Rect(18 + n * (cw + 6), 72, cw, 38), (it.on ? "✔ " : "+ ") + lab, it.on ? K.Primary : K.Dark, true, cw < 118 ? 14 : 16))
                {
                    if (it.on) { it.on = false; if (padSel == bi) padSel = -1; } else { it.on = true; padSel = bi; PadMoveTo(bi, it.cx * Screen.width, it.cy * Screen.height); }
                }
            }
            // tamaño del botón elegido y transparencia
            float ry = 116, lw = Mathf.Min(520, W * .56f);
            if (padSel >= 0 && padItems[padSel].on)
            {
                var it = padItems[padSel]; float size = Mathf.Max(it.w, it.h);
                UiKit.Label(new Rect(18, ry, 150, 30), "TAMAÑO · " + LocalInput.Label((LocalInput.Btn)padSel), 14, UiKit.Gold, TextAnchor.MiddleLeft, true, false, true);
                float ns = UiKit.Slider(new Rect(172, ry, lw - 280, 30), size, 70f, 320f);
                if (Mathf.Abs(ns - size) > 1f) { float f = ns / size; it.w *= f; it.h *= f; PadMoveTo(padSel, it.cx * Screen.width, it.cy * Screen.height); }
                if (UiKit.Button(new Rect(172 + lw - 270, ry - 1, 96, 32), "QUITAR", K.Dark, true, 14)) { it.on = false; padSel = -1; }
            }
            else UiKit.Label(new Rect(18, ry, lw, 30), "Tocá un botón para cambiarle el tamaño.", 14, UiKit.Mute, TextAnchor.MiddleLeft, false, false, true);
            float tx = W - 18 - 330;
            UiKit.Label(new Rect(tx, ry, 120, 30), "TRANSPARENCIA", 13, UiKit.Mute, TextAnchor.MiddleLeft, true, false, true);
            padOpacity = UiKit.Slider(new Rect(tx + 124, ry, 150, 30), padOpacity * 100f, 20f, 100f) / 100f;
            UiKit.Label(new Rect(tx + 278, ry, 52, 30), Mathf.RoundToInt(padOpacity * 100) + "%", 14, UiKit.White, TextAnchor.MiddleLeft, true, false, true);
            if (Time.unscaledTime < padMsgUntil) UiKit.Pill(new Rect(W / 2 - 280, PadBar + 10, 560, 42), padMsg, 18, new Color(1f, .9f, .4f));
        }
    }
}
