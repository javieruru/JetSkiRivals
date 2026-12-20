using System.Collections.Generic;
using UnityEngine;

namespace JetSkiRivals.UI
{
    /// <summary>Teclado propio en pantalla para celulares. El teclado del sistema de Android tapaba el campo de la IP: acá el campo y las teclas
    /// van juntos arriba de la pantalla, así que siempre se ve lo que escribís. En PC se sigue usando el campo normal con el teclado físico.</summary>
    public static partial class UiKit
    {
        public enum FieldMode { Text, Ip, Number }

        /// <summary>Fuerza el teclado propio aunque no sea un celular (solo pruebas: -touchui).</summary>
        public static bool ForceScreenKeys, TestAutoOpen;   // TestAutoOpen: solo pruebas (-openfield), abre el teclado en el primer campo de IP
        public static bool UseScreenKeys => ForceScreenKeys || Inputs.LocalInput.IsTouchDevice;
        public static bool EditorOpen => edOpen;

        static bool edOpen, edUpper = true; static int edId, edMax; static string edText = "", edTitle = ""; static FieldMode edMode; static float edOpenedAt;
        static readonly Dictionary<int, string> edResult = new Dictionary<int, string>();

        /// <summary>Campo de texto. En celular muestra el texto y, al tocarlo, abre el teclado propio; en PC es un campo normal.</summary>
        public static string Field(Rect r, string text, int maxLen = 16, int size = 24, TextAnchor al = TextAnchor.MiddleLeft, FieldMode mode = FieldMode.Text, string title = null)
        {
            if (!UseScreenKeys) return FieldPc(r, text, maxLen, size, al);
            Init(); int id = (int)(r.x * 31f + r.y * 17f + r.width * 7f) + size * 3 + (int)mode;
            if (edResult.TryGetValue(id, out var res)) { edResult.Remove(id); text = res; }
            if (TestAutoOpen && !edOpen && mode == FieldMode.Ip) { TestAutoOpen = false; Open(id, text, maxLen, mode, title ?? "IP DEL ANFITRIÓN"); }
            if (Event.current.type == Repaint_) { sPill.Draw(r, GUIContent.none, false, false, false, false); Label(new Rect(r.x + 18, r.y, r.width - 36, r.height), text, size, White, al, true, false, false); }
            if (!edOpen && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Open(id, text, maxLen, mode, title ?? (mode == FieldMode.Ip ? "IP DEL ANFITRIÓN" : mode == FieldMode.Number ? "NÚMERO" : "TEXTO")); World.GameAudio.PlayClick(); }
            return text;
        }
        const EventType Repaint_ = EventType.Repaint;

        static void Open(int id, string text, int maxLen, FieldMode mode, string title)
        {
            edOpen = true; edId = id; edText = text ?? ""; edMax = maxLen; edMode = mode; edTitle = title; edUpper = edText.Length == 0; edOpenedAt = Time.unscaledTime;
        }
        static void Close(bool ok) { if (ok) edResult[edId] = edText; edOpen = false; }

        static bool Allowed(char c) => edMode == FieldMode.Ip ? (c >= '0' && c <= '9') || c == '.' : edMode == FieldMode.Number ? (c >= '0' && c <= '9') : !char.IsControl(c);
        static void Add(char c)
        {
            if (!Allowed(c) || edText.Length >= edMax) return; edText += c;
            if (edMode == FieldMode.Text) edUpper = false;
        }
        static void Back() { if (edText.Length > 0) edText = edText.Substring(0, edText.Length - 1); if (edMode == FieldMode.Text && edText.Length == 0) edUpper = true; }

        /// <summary>Se dibuja encima de todo y bloquea lo de abajo. Lo llama el menú al final de OnGUI.</summary>
        public static void DrawEditor(float W, float H)
        {
            if (!edOpen) return; Init(); var ev = Event.current;
            if (ev.type == EventType.Repaint) { var old = GUI.color; GUI.color = new Color(0, 0, 0, .74f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = old; }
            // teclado físico (PC o celular con teclado)
            if (ev.type == EventType.KeyDown && Time.unscaledTime - edOpenedAt > .1f)
            {
                if (ev.keyCode == KeyCode.Escape) { Close(false); ev.Use(); return; }
                if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { Close(true); ev.Use(); return; }
                if (ev.keyCode == KeyCode.Backspace) { Back(); ev.Use(); }
                else if (ev.character != 0 && ev.character != '\n' && ev.character != '\r' && ev.character != '\b') { Add(ev.character); ev.Use(); }
            }
            bool text = edMode == FieldMode.Text; int cols = text ? 10 : 4, rows = text ? 5 : 4;
            float pw = Mathf.Min(W - 24, text ? 900 : 640), headH = 128f, gap = 8f, pad = 24f;
            float kh = Mathf.Clamp((H - 28 - headH - pad - (rows - 1) * gap) / rows, 40f, 62f);
            float ph = headH + rows * kh + (rows - 1) * gap + pad; var pr = new Rect((W - pw) / 2, Mathf.Max(8, Mathf.Min(14, (H - ph) / 2)), pw, ph); Panel(pr);
            Label(new Rect(pr.x + 24, pr.y + 12, pw - 48, 30), edTitle, 18, Mute, TextAnchor.MiddleLeft);
            var box = new Rect(pr.x + 24, pr.y + 46, pw - 48, 62); Pill(box, "", 8);
            string shown = edText + (Time.unscaledTime % 1f < .6f ? "|" : " "); Label(new Rect(box.x + 18, box.y, box.width - 36, box.height), shown, text ? 32 : 40, White, TextAnchor.MiddleLeft, true, false, false);
            float kx = pr.x + 20, ky = pr.y + headH, kw = (pw - 40 - (cols - 1) * gap) / cols;
            Rect Cell(int row, int col, int span = 1) => new Rect(kx + col * (kw + gap), ky + row * (kh + gap), kw * span + gap * (span - 1), kh);
            if (!text)
            {
                string[][] k = { new[] { "1", "2", "3", "←" }, new[] { "4", "5", "6", "LIMPIAR" }, new[] { "7", "8", "9", edMode == FieldMode.Ip ? "." : "" } };
                for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++) { string s = k[r][c]; if (s == "") continue; Key(Cell(r, c), s, s == "←" || s == "LIMPIAR" ? Kind.Ghost : Kind.Dark, s == "LIMPIAR" ? 17 : 34); }
                Key(Cell(3, 0), "0", Kind.Dark, 34); if (UiKit.Button(Cell(3, 1, 2), "CANCELAR", Kind.Ghost, true, 22)) Close(false); if (UiKit.Button(Cell(3, 3), "OK", Kind.Orange, true, 30)) Close(true);
            }
            else
            {
                string[] rowsStr = { "1234567890", "QWERTYUIOP", "ASDFGHJKLÑ", "ZXCVBNM.-_" };
                for (int r = 0; r < 4; r++) for (int c = 0; c < 10; c++)
                {
                    char ch = rowsStr[r][c]; string lab = char.IsLetter(ch) ? (edUpper ? ch.ToString() : ch.ToString().ToLowerInvariant()) : ch.ToString();
                    if (UiKit.Button(Cell(r, c), lab, Kind.Dark, true, 26)) Add(lab[0]);
                }
                if (UiKit.Button(Cell(4, 0, 2), edUpper ? "ABC" : "abc", edUpper ? Kind.Primary : Kind.Ghost, true, 22)) edUpper = !edUpper;
                if (UiKit.Button(Cell(4, 2, 3), "ESPACIO", Kind.Dark, true, 20)) Add(' ');
                if (UiKit.Button(Cell(4, 5, 1), "←", Kind.Ghost, true, 28)) Back();
                if (UiKit.Button(Cell(4, 6, 2), "CANCELAR", Kind.Ghost, true, 18)) Close(false);
                if (UiKit.Button(Cell(4, 8, 2), "OK", Kind.Orange, true, 28)) Close(true);
            }
        }

        static void Key(Rect r, string label, Kind kind, int size)
        {
            if (UiKit.Button(r, label, kind, true, size))
            {
                if (label == "←") Back(); else if (label == "LIMPIAR") edText = ""; else Add(label[0]);
            }
        }

        // ---------- piezas visuales para los controles táctiles (solo dibujan; los toques los lee LocalInput) ----------
        static Texture2D tDisc;
        public static void Disc(Vector2 c, float radius, Color col)
        {
            if (Event.current.type != EventType.Repaint) return; Init(); if (tDisc == null) tDisc = Round(A(1, 1, 1, 1), A(1, 1, 1, 1), A(1, 1, 1, 0), 0f, false, 64, 32f);
            var old = GUI.color; GUI.color = col; GUI.DrawTexture(new Rect(c.x - radius, c.y - radius, radius * 2, radius * 2), tDisc); GUI.color = old;
        }
        /// <summary>Botón táctil. «k» multiplica la opacidad (1 = aspecto de siempre; viene de Ajustes → TRANSPARENCIA).</summary>
        public static void PadVisual(Rect r, string label, bool pressed, Color tint, float k = 1f)
        {
            if (Event.current.type != EventType.Repaint) return; Init(); var old = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((pressed ? .95f : .62f) * k)); sPill.Draw(r, GUIContent.none, false, false, false, false);
            GUI.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01((pressed ? .92f : .42f) * k)); sBar.Draw(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), GUIContent.none, false, false, false, false); GUI.color = old;
            Label(r, label, Mathf.Clamp((int)(r.height * .2f), 15, 30), new Color(1, 1, 1, Mathf.Clamp01(.35f + k * .65f)), TextAnchor.MiddleCenter, true, false, true);
        }

        // ---------- puntero (ratón o dedo) leído directo del sistema de entrada: sirve igual en PC y en el celular ----------
        /// <summary>Posición del puntero en coordenadas de la interfaz (alto 720 si la pantalla lo permite), si está apretado y si recién se apretó.</summary>
        public static Vector2 PointerGui(out bool down, out bool began)
        {
            var p = UnityEngine.InputSystem.Pointer.current; down = began = false; if (p == null) return new Vector2(-9999, -9999);
            float sc = Mathf.Max(1f, Screen.height / 720f); Vector2 px = p.position.ReadValue(); down = p.press.isPressed; began = p.press.wasPressedThisFrame;
            return new Vector2(px.x / sc, (Screen.height - px.y) / sc);
        }
        static int sliderActive;
        /// <summary>Deslizador horizontal: se arrastra con el dedo o el ratón. Devuelve el valor entre «min» y «max»; «text» va escrito dentro de la barra.</summary>
        public static float Slider(Rect r, float v, float min, float max, string text = null)
        {
            Init(); int id = 1000 + (int)(r.x * 13f + r.y * 17f + r.width * 5f); float t = Mathf.InverseLerp(min, max, v);
            var g = PointerGui(out bool down, out bool began); float kw = 30f;
            if (began && r.Contains(g) && !EditorOpen) sliderActive = id;
            if (sliderActive == id) { if (!down) sliderActive = 0; else { t = Mathf.Clamp01((g.x - r.x - kw / 2f) / Mathf.Max(1f, r.width - kw)); v = Mathf.Lerp(min, max, t); } }
            if (Event.current.type == EventType.Repaint)
            {
                var track = new Rect(r.x, r.y + r.height / 2f - 13f, r.width, 26f); sPill.Draw(track, GUIContent.none, false, false, false, false);
                float fx = r.x + kw / 2f + (r.width - kw) * t; var fill = new Rect(track.x + 3, track.y + 3, Mathf.Max(8f, fx - track.x - 3), track.height - 6);
                var old = GUI.color; GUI.color = new Color(Cyan.r, Cyan.g, Cyan.b, .75f); sBar.Draw(fill, GUIContent.none, false, false, false, false);
                GUI.color = sliderActive == id ? Orange : White; sBar.Draw(new Rect(fx - kw / 2f, r.y + 4, kw, r.height - 8), GUIContent.none, false, false, false, false); GUI.color = old;
            }
            if (text != null) Label(new Rect(r.x, r.y, r.width, r.height), text, 16, White, TextAnchor.MiddleCenter, true, false, true);
            return v;
        }
    }
}
