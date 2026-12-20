using UnityEngine;

namespace JetSkiRivals.UI
{
    /// <summary>Estilo del menú principal: botones inclinados (paralelogramos), logo en cursiva blanca con trazo naranja, íconos y degradado azul marino.
    /// Todo se dibuja por código (texturas generadas al abrir el menú), sin assets externos.</summary>
    public static partial class UiKit
    {
        public static readonly Color SlantOrange = new Color(1f, .36f, .16f), SlantNavy = new Color(.035f, .115f, .25f);
        public const int IcoSki = 0, IcoGear = 1, IcoExit = 2, IcoNone = -1;

        const int SW = 128, SH = 64, SK = 16, CAP = 24;   // textura del paralelogramo: 128x64 con 16 px de inclinación; los extremos de 24 px no se estiran
        static Texture2D tSlant, tIcoSki, tIcoGear, tIcoExit, tChev, tSwoosh, tBlade, tNavy; static bool slantReady;

        delegate bool InsideFn(float x, float y);

        static Texture2D Bake(int w, int h, InsideFn inside, float topV = 1f, float botV = 1f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var px = new Color32[w * h]; const int ss = 4;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int n = 0; for (int j = 0; j < ss; j++) for (int i = 0; i < ss; i++) if (inside(x + (i + .5f) / ss, y + (j + .5f) / ss)) n++;
                    float v = Mathf.Lerp(botV, topV, (y + .5f) / h); byte c = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
                    px[y * w + x] = new Color32(c, c, c, (byte)Mathf.RoundToInt(255f * n / (ss * ss)));
                }
            t.SetPixels32(px); t.Apply(false, true); return t;
        }

        static float SegD(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy, t = l2 < 1e-4f ? 0 : Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / l2); float cx = ax + dx * t - px, cy = ay + dy * t - py; return Mathf.Sqrt(cx * cx + cy * cy);
        }
        static bool PolyIn(float x, float y, float[] p)
        {
            bool c = false; for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2) if ((p[i + 1] > y) != (p[j + 1] > y) && x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i]) c = !c; return c;
        }

        static void EnsureSlant()
        {
            if (slantReady) return; slantReady = true;
            tSlant = Bake(SW, SH, (x, y) => { float k = SK * (y / SH); return x >= k && x <= SW - SK + k; }, 1f, .80f);
            // engranaje de 8 dientes con agujero
            tIcoGear = Bake(96, 96, (x, y) => { float dx = x - 48, dy = y - 48, r = Mathf.Sqrt(dx * dx + dy * dy); if (r < 15f) return false; return r <= (Mathf.Cos(8f * Mathf.Atan2(dy, dx)) > -.15f ? 44f : 34f); });
            // puerta abierta con flecha hacia afuera (coordenadas de diseño con Y hacia abajo)
            tIcoExit = Bake(96, 96, (x, y) =>
            {
                float yd = 96 - y; const float t = 4.8f;
                return SegD(x, yd, 50, 16, 18, 16) <= t || SegD(x, yd, 18, 16, 18, 80) <= t || SegD(x, yd, 18, 80, 50, 80) <= t || SegD(x, yd, 36, 48, 82, 48) <= t || SegD(x, yd, 64, 28, 84, 48) <= t || SegD(x, yd, 84, 48, 64, 68) <= t;
            });
            tChev = Bake(64, 96, (x, y) => { float yd = 96 - y; return SegD(x, yd, 18, 16, 46, 48) <= 6.5f || SegD(x, yd, 46, 48, 18, 80) <= 6.5f; });
            // moto de agua de perfil: casco, asiento, consola con parabrisas, manubrio y tres rayas de agua
            float[] hull = { 6, 50, 12, 40, 40, 38, 70, 34, 100, 36, 122, 44, 110, 52, 84, 58, 30, 58 }, seat = { 32, 39, 42, 25, 63, 25, 74, 37 }, wind = { 72, 36, 80, 14, 89, 14, 93, 36 };
            tIcoSki = Bake(128, 72, (x, y) =>
            {
                float yd = 72 - y; return PolyIn(x, yd, hull) || PolyIn(x, yd, seat) || PolyIn(x, yd, wind) || SegD(x, yd, 82, 14, 100, 9) <= 2.6f || SegD(x, yd, 6, 65, 30, 65) <= 2.2f || SegD(x, yd, 42, 67, 84, 67) <= 2.2f || SegD(x, yd, 96, 65, 120, 65) <= 2.2f;
            });
            // trazo naranja afilado bajo «RIVALS»
            tSwoosh = Bake(512, 24, (x, y) => { float yd = 24 - y, s = x / 512f, yc = 15f - 6f * s, th = .8f + 5.2f * Mathf.Pow(Mathf.Sin(Mathf.PI * s), .8f); return Mathf.Abs(yd - yc) <= th; });
            // cuchilla naranja que sale de «SKI»
            tBlade = Bake(192, 56, (x, y) => { float yd = 56 - y; float ax = 2, ay = 52, bx = 190, by = 6, dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (yd - ay) * dy) / (dx * dx + dy * dy)); float th = .6f + 3.6f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, .7f)); return SegD(x, yd, ax, ay, bx, by) <= th; });
            tNavy = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 256; i++) { float k = i / 255f, a = k < .58f ? .97f : .97f * (1f - Mathf.SmoothStep(0f, 1f, (k - .58f) / .42f)); tNavy.SetPixel(i, 0, new Color(.025f, .09f, .21f, a)); }
            tNavy.Apply();
        }

        /// <summary>Degradado azul marino a la izquierda (el del menú principal).</summary>
        public static void NavyShade(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return; EnsureSlant(); GUI.DrawTexture(r, tNavy);
        }

        static void DrawSlant(Rect r, Color c)
        {
            float cap = CAP * r.height / SH; var old = GUI.color; GUI.color = c;
            // el centro es macizo en toda su altura: se solapa 1,5 px con cada extremo para que no quede una línea por el redondeo
            GUI.DrawTextureWithTexCoords(new Rect(r.x + cap - 1.5f, r.y, r.width - cap * 2 + 3f, r.height), tSlant, new Rect(CAP / (float)SW, 0, (SW - CAP * 2) / (float)SW, 1));
            GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, cap, r.height), tSlant, new Rect(0, 0, CAP / (float)SW, 1));
            GUI.DrawTextureWithTexCoords(new Rect(r.xMax - cap, r.y, cap, r.height), tSlant, new Rect((SW - CAP) / (float)SW, 0, CAP / (float)SW, 1));
            GUI.color = old;
        }

        static void DrawIcon(int icon, Rect box, Color c)
        {
            var t = icon == IcoSki ? tIcoSki : icon == IcoGear ? tIcoGear : tIcoExit; float a = t.width / (float)t.height, bw = box.width, bh = box.height;
            float w = Mathf.Min(bw, bh * a), h = w / a; var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(box.x + (bw - w) / 2, box.y + (bh - h) / 2, w, h), t); GUI.color = old;
        }

        /// <summary>Botón inclinado del menú. «selected» lo pinta naranja con la flecha ›. Devuelve true al tocarlo/clic.</summary>
        public static bool Slant(Rect r, string text, bool selected, int icon = IcoNone, int size = 34, string sub = null, bool highlight = false, bool enabled = true)
        {
            Init(); EnsureSlant(); int id = text.GetHashCode() * 17 + (int)r.x * 5 + (int)r.y * 11; bool inside = enabled && r.Contains(Event.current.mousePosition);
            if (enabled) HoverCheck(r, id); hov.TryGetValue(id, out float h); if (Event.current.type == EventType.Repaint) { h = Mathf.MoveTowards(h, inside ? 1f : 0f, Time.unscaledDeltaTime * 8f); hov[id] = h; }
            if (Event.current.type == EventType.Repaint)
            {
                float push = selected ? 5f : 0f; var rr = new Rect(r.x + push, r.y, r.width, r.height);
                DrawSlant(new Rect(rr.x + 3, rr.y + 5, rr.width, rr.height), new Color(0, 0, 0, .35f));   // sombra
                Color fill = selected ? SlantOrange : highlight ? new Color(.95f, .42f, .12f) : Color.Lerp(SlantNavy, new Color(.07f, .22f, .43f), h * .8f); fill.a = enabled ? (selected || highlight ? 1f : .93f) : .55f;
                DrawSlant(rr, fill);
                float hh = rr.height; var tc = enabled ? White : new Color(1, 1, 1, .5f);
                float tx = rr.x + hh * (icon >= 0 ? 1.95f : .85f);
                if (icon >= 0) DrawIcon(icon, new Rect(rr.x + hh * .6f, rr.y + hh * .2f, hh * 1.15f, hh * .6f), tc);
                if (sub == null) Label(new Rect(tx, rr.y, rr.width - (tx - rr.x) - hh, hh), text, size, tc, TextAnchor.MiddleLeft, true, true);
                else { Label(new Rect(tx, rr.y + 2, rr.width - (tx - rr.x) - hh, hh * .62f), text, size, tc, TextAnchor.MiddleLeft, true, true); Label(new Rect(tx, rr.y + hh * .55f, rr.width - (tx - rr.x) - hh, hh * .36f), sub, Mathf.Max(12, size / 2 - 1), selected ? new Color(1, .93f, .88f) : Mute, TextAnchor.MiddleLeft, false, false); }
                if (selected) { var old = GUI.color; GUI.color = White; float ch = hh * .58f; GUI.DrawTexture(new Rect(rr.xMax - hh * 1.05f, rr.y + (hh - ch) / 2, ch * (64f / 96f), ch), tChev); GUI.color = old; }
            }
            bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none); if (clicked) World.GameAudio.PlayClick(); return clicked;
        }

        /// <summary>Logo «JET SKI RIVALS» en cursiva blanca con el trazo naranja.</summary>
        public static void Logo(float x, float y)
        {
            if (Event.current.type != EventType.Repaint) return; Init(); EnsureSlant();
            Label(new Rect(x, y, 560, 90), "JET SKI", 74, White, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(x - 4, y + 52, 640, 130), "RIVALS", 106, White, TextAnchor.MiddleLeft, true, true);
            var old = GUI.color; GUI.color = SlantOrange;
            GUI.DrawTexture(new Rect(x + 6, y + 150, 440, 20), tSwoosh); GUI.DrawTexture(new Rect(x + 318, y + 2, 150, 42), tBlade); GUI.color = old;
        }

        /// <summary>Etiqueta de pantalla arriba a la derecha («MENÚ PRINCIPAL»).</summary>
        public static void ScreenTitle(Rect r, string t) => Label(r, t, 27, White, TextAnchor.MiddleRight, true, true);

        /// <summary>«ENTER  SELECCIONAR» abajo a la izquierda (solo con teclado).</summary>
        public static void KeyHint(float x, float y, string key, string what)
        {
            if (Event.current.type != EventType.Repaint) return; Init();
            float kw = key.Length * 11f + 26f; sGhostS.Draw(new Rect(x, y, kw, 30), GUIContent.none, false, false, false, false);
            Label(new Rect(x, y, kw, 30), key, 15, White, TextAnchor.MiddleCenter, true, false, false); Label(new Rect(x + kw + 14, y, 300, 30), what, 20, White, TextAnchor.MiddleLeft, true, true);
        }
    }
}
