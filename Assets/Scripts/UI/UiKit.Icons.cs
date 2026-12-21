using System.Collections.Generic;
using UnityEngine;

namespace JetSkiRivals.UI
{
    /// <summary>Íconos blancos dibujados por código (nada de imágenes externas): se pintan del color que se pida. Sirven para los botones táctiles y para los power-ups.</summary>
    public static partial class UiKit
    {
        static readonly Dictionary<string, Texture2D> icoTex = new Dictionary<string, Texture2D>();

        // ---- formas básicas en el cuadrado [-1, 1] (y hacia arriba) ----
        static bool Poly(float x, float y, params float[] p)
        {
            bool inside = false; int n = p.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }
        static bool Box_(float x, float y, float x0, float y0, float x1, float y1) => x >= x0 && x <= x1 && y >= y0 && y <= y1;
        static bool Ring(float x, float y, float cx, float cy, float r0, float r1) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); return d >= r0 && d <= r1; }
        static bool Seg_(float x, float y, float x0, float y0, float x1, float y1, float w)
        {
            float dx = x1 - x0, dy = y1 - y0, l2 = dx * dx + dy * dy, t = Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / l2); float px = x0 + dx * t - x, py = y0 + dy * t - y; return px * px + py * py <= w * w;
        }
        static bool Star(float x, float y, float r0, float r1)
        {
            var p = new float[20]; for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = i % 2 == 0 ? r1 : r0; p[i * 2] = Mathf.Cos(a) * r; p[i * 2 + 1] = Mathf.Sin(a) * r - .05f; }
            return Poly(x, y, p);
        }

        static bool IcoShape(string n, float x, float y)
        {
            switch (n)
            {
                case "bolt": return Poly(x, y, .35f, 1f, -.55f, -.1f, -.05f, -.1f, -.35f, -1f, .6f, .25f, .05f, .25f);
                case "stop": return Box_(x, y, -.58f, -.58f, .58f, .58f) && !(Mathf.Abs(x) > .46f && Mathf.Abs(y) > .46f);
                case "up": return Poly(x, y, 0f, .92f, .78f, .08f, .36f, .08f, .36f, -.82f, -.36f, -.82f, -.36f, .08f, -.78f, .08f);
                case "left": return Poly(x, y, -.92f, 0f, -.08f, .78f, -.08f, .36f, .82f, .36f, .82f, -.36f, -.08f, -.36f, -.08f, -.78f);
                case "right": return Poly(x, y, .92f, 0f, .08f, .78f, .08f, .36f, -.82f, .36f, -.82f, -.36f, .08f, -.36f, .08f, -.78f);
                case "star": return Star(x, y, .42f, .95f);
                case "rewind": return Poly(x, y, -.05f, .62f, -.05f, -.62f, -.82f, 0f) || Poly(x, y, .82f, .62f, .82f, -.62f, .05f, 0f);
                case "pin": { bool head = Ring(x, y, 0f, .22f, 0f, .56f) || Poly(x, y, -.5f, .02f, .5f, .02f, 0f, -.92f); return head && !Ring(x, y, 0f, .22f, 0f, .2f); }
                case "boost": return Poly(x, y, -.9f, .7f, -.2f, 0f, -.9f, -.7f, -.6f, -.7f, .1f, 0f, -.6f, .7f) || Poly(x, y, .1f, .7f, .8f, 0f, .1f, -.7f, .4f, -.7f, 1.1f, 0f, .4f, .7f) && x < 1f;
                case "torpedo": return (x * x / .8f / .8f + y * y / .34f / .34f < 1f) || Poly(x, y, -.7f, .0f, -.95f, .45f, -.55f, .12f, -.55f, -.12f, -.95f, -.45f);
                case "barrel": return Box_(x, y, -.5f, -.75f, .5f, .7f) && !Box_(x, y, -.55f, .25f, .55f, .38f) && !Box_(x, y, -.55f, -.38f, .55f, -.25f) || Ring(x, y, 0f, .88f, 0f, .12f);
                case "shield": return Poly(x, y, -.72f, .8f, .72f, .8f, .72f, .0f, .0f, -.92f, -.72f, .0f) && !Poly(x, y, -.46f, .56f, .46f, .56f, .46f, .0f, 0f, -.62f, -.46f, .0f);
                case "wave": return Mathf.Abs(y - Mathf.Sin(x * 4f) * .22f - .38f) < .13f || Mathf.Abs(y - Mathf.Sin(x * 4f) * .22f + .1f) < .13f || Mathf.Abs(y - Mathf.Sin(x * 4f) * .22f + .58f) < .13f;
                case "battery": return (Box_(x, y, -.78f, -.46f, .5f, .46f) && !Box_(x, y, -.64f, -.32f, .36f, .32f)) || Box_(x, y, .5f, -.2f, .72f, .2f) || Box_(x, y, -.5f, -.2f, .18f, .2f);
                case "infinity": return Ring(x, y, -.42f, 0f, .24f, .48f) || Ring(x, y, .42f, 0f, .24f, .48f);
                case "ink": return Ring(x, y, 0f, 0f, 0f, .52f) || Ring(x, y, .62f, .45f, 0f, .2f) || Ring(x, y, -.6f, .5f, 0f, .16f) || Ring(x, y, .3f, -.7f, 0f, .18f) || Ring(x, y, -.5f, -.55f, 0f, .12f);
                case "mute": return Poly(x, y, -.85f, .3f, -.45f, .3f, .05f, .78f, .05f, -.78f, -.45f, -.3f, -.85f, -.3f) || (Ring(x, y, .05f, 0f, .5f, .64f) && x > .2f && Mathf.Abs(y) < .55f) || Seg_(x, y, -.8f, -.85f, .85f, .85f, .1f);
                case "prohibit": return Ring(x, y, 0f, 0f, .6f, .85f) || Seg_(x, y, -.6f, -.6f, .6f, .6f, .11f);
                case "coin": return Ring(x, y, 0f, 0f, 0f, .88f) && !Ring(x, y, 0f, 0f, .52f, .62f);
                case "anchor": return Ring(x, y, 0f, .68f, .12f, .28f) || Box_(x, y, -.08f, -.72f, .08f, .52f) || Box_(x, y, -.42f, .22f, .42f, .36f) || (Ring(x, y, 0f, -.12f, .56f, .72f) && y < -.12f);
                case "spiral": { float r = Mathf.Sqrt(x * x + y * y); if (r > .92f) return false; float ang = Mathf.Atan2(y, x) / (2f * Mathf.PI); float f = r * 3.4f - ang; f -= Mathf.Floor(f); return f < .5f; }
                case "triple": return Box_(x, y, -.9f, -.5f, -.46f, .5f) || Box_(x, y, -.22f, -.5f, .22f, .5f) || Box_(x, y, .46f, -.5f, .9f, .5f);
                case "drop": return Ring(x, y, 0f, -.15f, 0f, .55f) || Poly(x, y, -.5f, -.05f, .5f, -.05f, 0f, .9f);
                case "check": return Seg_(x, y, -.7f, 0f, -.2f, -.55f, .16f) || Seg_(x, y, -.2f, -.55f, .75f, .6f, .16f);
                case "heart": return Ring(x, y, -.32f, .3f, 0f, .42f) || Ring(x, y, .32f, .3f, 0f, .42f) || Poly(x, y, -.72f, .12f, .72f, .12f, 0f, -.82f);
            }
            return false;
        }

        public static Texture2D IcoTex(string n)
        {
            if (icoTex.TryGetValue(n, out var t)) return t;
            const int S = 64; t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float a = 0f; for (int sy = 0; sy < 3; sy++) for (int sx = 0; sx < 3; sx++) { float u = (x + (sx + .5f) / 3f) / S * 2f - 1f, v = (y + (sy + .5f) / 3f) / S * 2f - 1f; if (IcoShape(n, u, v)) a += 1f / 9f; }
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
            t.SetPixels(px); t.Apply(); icoTex[n] = t; return t;
        }

        /// <summary>Dibuja el ícono «n» (blanco por dentro) pintado de «c» dentro del cuadrado «r».</summary>
        public static void Icon(Rect r, string n, Color c, bool shadow = true)
        {
            if (Event.current.type != EventType.Repaint) return; var tex = IcoTex(n); var old = GUI.color;
            if (shadow) { GUI.color = new Color(0, 0, 0, .35f * c.a); GUI.DrawTexture(new Rect(r.x + r.width * .035f, r.y + r.height * .05f, r.width, r.height), tex); }
            GUI.color = c; GUI.DrawTexture(r, tex); GUI.color = old;
        }

        /// <summary>Elipse llena (sirve para brillos y sombras).</summary>
        public static void Ellipse(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return; Init(); if (tDisc == null) Disc(Vector2.zero, 1f, c);
            var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, tDisc); GUI.color = old;
        }

        public static string ItemIcon(int id)
        {
            switch (id) { case 1: return "boost"; case 2: return "torpedo"; case 3: return "barrel"; case 4: return "shield"; case 5: return "wave"; case 6: return "battery"; case 7: return "infinity"; case 8: return "ink"; case 9: return "mute"; case 10: return "prohibit"; case 11: return "bolt"; case 12: return "coin"; case 13: return "anchor"; case 14: return "spiral"; case 15: return "triple"; }
            return "star";
        }
    }
}
