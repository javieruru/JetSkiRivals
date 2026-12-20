using System.Collections.Generic;
using UnityEngine;

namespace JetSkiRivals.UI
{
    /// <summary>Kit visual para IMGUI: paneles de cristal, botones con brillo y animación al pasar el dedo/ratón, píldoras, barras y selectores.
    /// Todas las texturas se generan por código (esquinas redondeadas con borde suave), así que no depende de ningún asset externo.</summary>
    public static partial class UiKit
    {
        public static readonly Color Ink = new Color(.03f, .07f, .12f), Cyan = new Color(.20f, .88f, .98f), Orange = new Color(1f, .56f, .10f), Gold = new Color(1f, .82f, .22f),
            Good = new Color(.32f, .92f, .52f), Bad = new Color(1f, .36f, .32f), Mute = new Color(.72f, .81f, .90f), White = Color.white;
        public enum Kind { Primary, Orange, Ghost, Dark }

        static bool ready; static Texture2D tGhostS, tDarkS, tPanel, tPanelSoft, tBtnA, tBtnAH, tBtnB, tBtnBH, tGhost, tGhostH, tDark, tDarkH, tPill, tBar, tCard, tCardSel, tOff;
        static GUIStyle sGhostS, sDarkS, sPanel, sPanelSoft, sBtnA, sBtnAH, sBtnB, sBtnBH, sGhost, sGhostH, sDark, sDarkH, sPill, sBar, sCard, sCardSel, sOff;
        static readonly Dictionary<int, GUIStyle> txt = new Dictionary<int, GUIStyle>(); static readonly Dictionary<int, float> hov = new Dictionary<int, float>();
        const int R = 22;

        static Texture2D Round(Color top, Color bottom, Color border, float bw, bool gloss, int size = 64, float radius = R)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color[size * size]; float r = radius * size / (size == 64 ? 64f : 32f);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float px_ = x + .5f, py_ = y + .5f; float cx = Mathf.Clamp(px_, r, size - r), cy = Mathf.Clamp(py_, r, size - r); float d = Mathf.Sqrt((px_ - cx) * (px_ - cx) + (py_ - cy) * (py_ - cy)) - r;   // <0 dentro
                float a = Mathf.Clamp01(.5f - d); if (a <= 0) { px[y * size + x] = Color.clear; continue; }
                float k = y / (float)(size - 1); var c = Color.Lerp(bottom, top, k);
                if (gloss && k > .52f) { float gk = (k - .52f) * .22f; c = new Color(Mathf.Lerp(c.r, 1, gk), Mathf.Lerp(c.g, 1, gk), Mathf.Lerp(c.b, 1, gk), c.a); }   // brillo superior
                float edge = bw > 0 ? Mathf.Clamp01(1f - (-d) / bw) : 0f; if (edge > 0 && border.a > 0) { float e = edge * border.a; c = new Color(Mathf.Lerp(c.r, border.r, e), Mathf.Lerp(c.g, border.g, e), Mathf.Lerp(c.b, border.b, e), Mathf.Max(c.a, e)); }
                px[y * size + x] = new Color(c.r, c.g, c.b, c.a * a);
            }
            t.SetPixels(px); t.Apply(); return t;
        }
        static Color A(float r, float g, float b, float a) => new Color(r, g, b, a);

        static GUIStyle St(Texture2D t) => new GUIStyle { normal = { background = t }, border = new RectOffset(R, R, R, R), padding = new RectOffset(10, 10, 6, 6) };

        static void Init()
        {
            if (ready) return;
            tPanel = Round(A(.08f, .15f, .23f, .90f), A(.02f, .05f, .09f, .94f), A(1, 1, 1, .20f), 1.6f, false);
            tPanelSoft = Round(A(.08f, .15f, .23f, .55f), A(.02f, .05f, .09f, .62f), A(1, 1, 1, .12f), 1.4f, false);
            tBtnA = Round(A(.22f, .86f, .98f, 1), A(.04f, .46f, .78f, 1), A(1, 1, 1, .55f), 1.8f, true); tBtnAH = Round(A(.45f, .95f, 1f, 1), A(.10f, .60f, .92f, 1), A(1, 1, 1, .9f), 2.2f, true);
            tBtnB = Round(A(1f, .68f, .20f, 1), A(.92f, .34f, .04f, 1), A(1, 1, 1, .55f), 1.8f, true); tBtnBH = Round(A(1f, .80f, .38f, 1), A(1f, .45f, .08f, 1), A(1, 1, 1, .9f), 2.2f, true);
            tGhost = Round(A(1, 1, 1, .06f), A(1, 1, 1, .03f), A(1, 1, 1, .35f), 1.6f, false); tGhostH = Round(A(1, 1, 1, .20f), A(1, 1, 1, .10f), A(.5f, .95f, 1f, .9f), 2f, false);
            tDark = Round(A(.12f, .2f, .3f, .85f), A(.05f, .09f, .15f, .9f), A(1, 1, 1, .18f), 1.6f, false); tDarkH = Round(A(.2f, .32f, .46f, .95f), A(.08f, .14f, .22f, .95f), A(.5f, .95f, 1f, .8f), 2f, false);
            tGhostS = Round(A(1, 1, 1, .06f), A(1, 1, 1, .03f), A(1, 1, 1, .35f), 1.4f, false, 32, 10); tDarkS = Round(A(.12f, .2f, .3f, .85f), A(.05f, .09f, .15f, .9f), A(1, 1, 1, .18f), 1.4f, false, 32, 10);
            tPill = Round(A(.02f, .05f, .09f, .78f), A(.02f, .05f, .09f, .78f), A(1, 1, 1, .22f), 1.4f, false);
            tBar = Round(A(1, 1, 1, 1), A(.82f, .82f, .82f, 1), A(1, 1, 1, 0), 0f, true, 32, 10);
            tCard = Round(A(.09f, .17f, .26f, .90f), A(.03f, .07f, .12f, .94f), A(1, 1, 1, .16f), 1.5f, false); tCardSel = Round(A(.10f, .26f, .36f, .94f), A(.03f, .12f, .20f, .96f), A(.25f, .9f, 1f, 1f), 2.6f, false);
            tOff = Round(A(.07f, .09f, .12f, .7f), A(.05f, .06f, .08f, .75f), A(1, 1, 1, .08f), 1.2f, false);
            sPanel = St(tPanel); sPanelSoft = St(tPanelSoft); sBtnA = St(tBtnA); sBtnAH = St(tBtnAH); sBtnB = St(tBtnB); sBtnBH = St(tBtnBH); sGhost = St(tGhost); sGhostH = St(tGhostH); sDark = St(tDark); sDarkH = St(tDarkH);
            sGhostS = new GUIStyle { normal = { background = tGhostS }, border = new RectOffset(10, 10, 10, 10) }; sDarkS = new GUIStyle { normal = { background = tDarkS }, border = new RectOffset(10, 10, 10, 10) }; sPill = St(tPill); sBar = new GUIStyle { normal = { background = tBar }, border = new RectOffset(10, 10, 10, 10) }; sCard = St(tCard); sCardSel = St(tCardSel); sOff = St(tOff); ready = true;
        }

        // ---------- sonido al pasar el ratón ----------
        static int hovPrev, hovCur, hovFrame = -1;
        /// <summary>Una vez por cuadro (en el repintado), antes de dibujar los controles.</summary>
        public static void BeginFrame() { if (Event.current.type == EventType.Repaint && hovFrame != Time.frameCount) { hovFrame = Time.frameCount; hovPrev = hovCur; hovCur = 0; } }
        static void HoverCheck(Rect r, int id)
        {
            if (Event.current.type != EventType.Repaint || !r.Contains(Event.current.mousePosition)) return;
            hovCur = id; if (hovCur != hovPrev) World.GameAudio.PlayHover();
        }

        // ---------- texto ----------
        public static GUIStyle Txt(int size, bool bold = true, bool italic = false, TextAnchor al = TextAnchor.MiddleLeft)
        {
            int key = size * 1000 + (bold ? 100 : 0) + (italic ? 10 : 0) + (int)al; if (txt.TryGetValue(key, out var s)) return s;
            s = new GUIStyle { fontSize = size, fontStyle = bold ? (italic ? FontStyle.BoldAndItalic : FontStyle.Bold) : (italic ? FontStyle.Italic : FontStyle.Normal), alignment = al, wordWrap = false, clipping = TextClipping.Overflow, richText = true }; txt[key] = s; return s;
        }
        public static void Label(Rect r, string t, int size = 22, Color? col = null, TextAnchor al = TextAnchor.MiddleLeft, bool bold = true, bool italic = false, bool shadow = true, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint) return; Init(); var st = Txt(size, bold, italic, al); st.wordWrap = wrap; var c = col ?? White;
            if (shadow) { st.normal.textColor = new Color(0, 0, 0, .55f * c.a); st.Draw(new Rect(r.x + 1.5f, r.y + 2f, r.width, r.height), t, false, false, false, false); }
            st.normal.textColor = c; st.Draw(r, t, false, false, false, false); st.wordWrap = false;
        }

        // ---------- contenedores ----------
        public static void Panel(Rect r, bool soft = false) { Init(); if (Event.current.type == EventType.Repaint) (soft ? sPanelSoft : sPanel).Draw(r, GUIContent.none, false, false, false, false); }
        public static void Card(Rect r, bool selected, bool owned = true) { Init(); if (Event.current.type == EventType.Repaint) (!owned ? sOff : selected ? sCardSel : sCard).Draw(r, GUIContent.none, false, false, false, false); }
        public static void Pill(Rect r, string text, int size = 22, Color? col = null, TextAnchor al = TextAnchor.MiddleCenter)
        { Init(); if (Event.current.type == EventType.Repaint) sPill.Draw(r, GUIContent.none, false, false, false, false); Label(new Rect(r.x + 14, r.y, r.width - 28, r.height), text, size, col ?? White, al); }

        public static void Bar(Rect r, float v, Color fill, bool glow = true)
        {
            Init(); if (Event.current.type != EventType.Repaint) return; sPill.Draw(r, GUIContent.none, false, false, false, false);
            v = Mathf.Clamp01(v); if (v <= .005f) return; var f = new Rect(r.x + 3, r.y + 3, Mathf.Max(r.height - 6, (r.width - 6) * v), r.height - 6);
            var old = GUI.color; GUI.color = fill; sBar.Draw(f, GUIContent.none, false, false, false, false); GUI.color = old;
        }

        // ---------- botones ----------
        public static bool Button(Rect r, string text, Kind kind = Kind.Primary, bool enabled = true, int size = 26, string sub = null)
        {
            Init(); int id = text.GetHashCode() * 31 + (int)r.x * 7 + (int)r.y * 13; bool inside = enabled && r.Contains(Event.current.mousePosition);
            if (enabled) HoverCheck(r, id); hov.TryGetValue(id, out float h); if (Event.current.type == EventType.Repaint) { h = Mathf.MoveTowards(h, inside ? 1f : 0f, Time.unscaledDeltaTime * 7f); hov[id] = h; }
            if (Event.current.type == EventType.Repaint)
            {
                bool small = r.height < 46; GUIStyle n = kind == Kind.Primary ? sBtnA : kind == Kind.Orange ? sBtnB : kind == Kind.Ghost ? (small ? sGhostS : sGhost) : (small ? sDarkS : sDark), hv = kind == Kind.Primary ? sBtnAH : kind == Kind.Orange ? sBtnBH : kind == Kind.Ghost ? sGhostH : sDarkH;
                float g = h * 3f; var rr = new Rect(r.x - g, r.y - g * .6f, r.width + g * 2, r.height + g * 1.2f);
                var old = GUI.color; if (!enabled) GUI.color = new Color(1, 1, 1, .35f);
                (h > .5f ? hv : n).Draw(rr, GUIContent.none, false, false, false, false); GUI.color = old;
                var tc = enabled ? (kind == Kind.Ghost || kind == Kind.Dark ? White : new Color(.02f, .07f, .12f)) : new Color(1, 1, 1, .45f);
                var s2 = Txt(size, true, kind == Kind.Primary || kind == Kind.Orange, TextAnchor.MiddleCenter); s2.normal.textColor = tc;
                if (sub == null) s2.Draw(r, text, false, false, false, false); else { s2.Draw(new Rect(r.x, r.y - 9, r.width, r.height), text, false, false, false, false); var ss = Txt(Mathf.Max(13, size - 11), false, false, TextAnchor.MiddleCenter); ss.normal.textColor = tc * .85f; ss.Draw(new Rect(r.x, r.y + size * .55f, r.width, r.height), sub, false, false, false, false); }
            }
            bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none); if (clicked) World.GameAudio.PlayClick(); return clicked;
        }

        /// <summary>Selector segmentado (p. ej. 1 · 3 · 5 vueltas). Devuelve el índice elegido.</summary>
        public static int Seg(Rect r, string[] labels, int sel, int size = 22)
        {
            Init(); if (Event.current.type == EventType.Repaint) sPill.Draw(r, GUIContent.none, false, false, false, false);
            float w = (r.width - 8) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                var cell = new Rect(r.x + 4 + i * w, r.y + 4, w, r.height - 8); bool on = i == sel; bool inside = cell.Contains(Event.current.mousePosition);
                if (Event.current.type == EventType.Repaint) { if (on) { var old = GUI.color; GUI.color = Color.white; sBtnA.Draw(cell, GUIContent.none, false, false, false, false); GUI.color = old; } else if (inside) sGhostH.Draw(cell, GUIContent.none, false, false, false, false); }
                Label(cell, labels[i], size, on ? new Color(.02f, .07f, .12f) : White, TextAnchor.MiddleCenter, true, false, !on);
                HoverCheck(cell, (int)(r.x * 13 + r.y * 17) * 31 + i * 101 + labels[i].GetHashCode()); if (GUI.Button(cell, GUIContent.none, GUIStyle.none)) { if (sel != i) World.GameAudio.PlayPop(); sel = i; }
            }
            return sel;
        }

        /// <summary>Puntos de nivel (● ● ○ ○ ○).</summary>
        public static void Pips(Rect r, int level, int max, Color c)
        {
            if (Event.current.type != EventType.Repaint) return; Init(); float w = (r.width - (max - 1) * 6) / max;
            for (int i = 0; i < max; i++) { var cell = new Rect(r.x + i * (w + 6), r.y, w, r.height); var old = GUI.color; GUI.color = i < level ? c : new Color(1, 1, 1, .16f); sBar.Draw(cell, GUIContent.none, false, false, false, false); GUI.color = old; }
        }

        public static void Swatch(Rect r, Color c, bool selected, bool owned)
        {
            if (Event.current.type != EventType.Repaint) return; Init(); HoverCheck(r, (int)(r.x * 19 + r.y * 23) + 7); (selected ? sCardSel : sCard).Draw(r, GUIContent.none, false, false, false, false);
            var inner = new Rect(r.x + 9, r.y + 9, r.width - 18, r.height - 18); var old = GUI.color; GUI.color = owned ? c : c * new Color(.5f, .5f, .5f, .8f); sBar.Draw(inner, GUIContent.none, false, false, false, false); GUI.color = old;
        }

        static Texture2D shade;
        /// <summary>Degradado oscuro a la izquierda para que el menú se lea sobre el mar.</summary>
        public static void LeftShade(Rect r, float strength = .78f)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (shade == null) { shade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 128; i++) { float k = 1f - i / 127f; shade.SetPixel(i, 0, new Color(.01f, .03f, .07f, k * k * (3f - 2f * k) * 1f)); } shade.Apply(); }
            var old = GUI.color; GUI.color = new Color(1, 1, 1, strength / .78f); GUI.DrawTexture(r, shade); GUI.color = old;
        }
        public static void TopShade(Rect r, float a = .5f)
        {
            if (Event.current.type != EventType.Repaint) return; var old = GUI.color; GUI.color = new Color(0, 0, 0, a); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old;
        }

        static GUIStyle fieldStyle;
        static string FieldPc(Rect r, string text, int maxLen, int size, TextAnchor al)
        {
            Init(); if (fieldStyle == null) { fieldStyle = new GUIStyle(GUI.skin.textField) { fontStyle = FontStyle.Bold, padding = new RectOffset(18, 18, 6, 6) }; fieldStyle.normal.background = fieldStyle.focused.background = fieldStyle.hover.background = fieldStyle.active.background = null; fieldStyle.normal.textColor = fieldStyle.focused.textColor = fieldStyle.hover.textColor = White; }
            fieldStyle.fontSize = size; fieldStyle.alignment = al; if (Event.current.type == EventType.Repaint) sPill.Draw(r, GUIContent.none, false, false, false, false);
            return GUI.TextField(r, text, maxLen, fieldStyle);
        }

        public static string Money(int v) => v.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("es-AR"));
    }
}
