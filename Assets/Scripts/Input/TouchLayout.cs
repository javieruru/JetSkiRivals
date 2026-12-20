using System;
using UnityEngine;
using Btn = JetSkiRivals.Inputs.LocalInput.Btn;

namespace JetSkiRivals.Inputs
{
    /// <summary>Diseño personalizado de los botones del celular. Cada sistema de control (CLÁSICO, FLECHAS…) puede tener su propio diseño: qué botones hay,
    /// dónde van y de qué tamaño. Se guarda en «ctl_layout» (PlayerPrefs, JSON), que no se pierde al actualizar el juego.
    /// Las posiciones son fracciones de la pantalla (así sirven en cualquier celular) y los tamaños, unidades «virtuales» (la pantalla mide 720 de alto).</summary>
    public static class TouchLayout
    {
        [Serializable] public class Item { public bool on; public float cx, cy, w, h; public Item Copy() => (Item)MemberwiseClone(); }
        [Serializable] class Sch { public int id; public Item[] it; }
        [Serializable] class Data { public int v = 1; public Sch[] s; }

        static Item[][] custom; static bool loaded;
        static void Load()
        {
            if (loaded) return; loaded = true; custom = new Item[LocalInput.SchemeNames.Length][];
            string js = PlayerPrefs.GetString("ctl_layout", ""); if (string.IsNullOrEmpty(js)) return;
            try
            {
                var d = JsonUtility.FromJson<Data>(js);
                if (d?.s != null) foreach (var s in d.s) if (s != null && s.id >= 0 && s.id < custom.Length && s.it != null && s.it.Length == LocalInput.BtnCount && Valid(s.it)) custom[s.id] = s.it;
            }
            catch (Exception e) { Debug.LogWarning("[JSR] controles: " + e.Message); }
        }
        static bool Valid(Item[] it) { foreach (var i in it) if (i == null || !(i.w > 10 && i.h > 10 && i.cx >= -.1f && i.cx <= 1.1f && i.cy >= -.1f && i.cy <= 1.1f)) return false; return true; }
        static void Save()
        {
            var list = new System.Collections.Generic.List<Sch>(); for (int i = 0; i < custom.Length; i++) if (custom[i] != null) list.Add(new Sch { id = i, it = custom[i] });
            PlayerPrefs.SetString("ctl_layout", list.Count == 0 ? "" : JsonUtility.ToJson(new Data { s = list.ToArray() })); PlayerPrefs.Save();
        }

        /// <summary>Transparencia de los botones (0,2 a 1). 0,7 es el aspecto de siempre. Vale para todos los sistemas.</summary>
        public static float Opacity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat("ctl_alpha", .7f), .2f, 1f);
            set { PlayerPrefs.SetFloat("ctl_alpha", Mathf.Clamp(value, .2f, 1f)); PlayerPrefs.Save(); }
        }
        /// <summary>Multiplicador de opacidad para dibujar (1 = aspecto de siempre).</summary>
        public static float Alpha => Opacity / .7f;

        public static bool IsCustom(int sch) { Load(); return sch >= 0 && sch < custom.Length && custom[sch] != null; }
        public static bool Enabled(Btn b, int sch) { Load(); var c = custom[sch]; return c != null ? c[(int)b].on : LocalInput.DefaultHas(b, sch); }
        public static bool TryRect(Btn b, int sch, float u, float rw, out Rect r)
        {
            Load(); var c = custom[sch]; if (c == null) { r = default; return false; }
            r = Px(c[(int)b], u, rw); return true;
        }
        /// <summary>Rectángulo en píxeles de pantalla (origen arriba a la izquierda). «u» = píxeles por unidad virtual; «rw» = ancho virtual.</summary>
        public static Rect Px(Item it, float u, float rw) => new Rect((it.cx * rw - it.w / 2f) * u, (it.cy * 720f - it.h / 2f) * u, it.w * u, it.h * u);

        /// <summary>Copia para editar: el diseño propio o, si no hay, el de fábrica (con los botones que faltan en un lugar libre).</summary>
        public static Item[] Snapshot(int sch)
        {
            Load(); var r = new Item[LocalInput.BtnCount];
            for (int i = 0; i < r.Length; i++) r[i] = custom[sch] != null ? custom[sch][i].Copy() : Factory((Btn)i, sch);
            return r;
        }
        public static Item[] FactorySnapshot(int sch) { var r = new Item[LocalInput.BtnCount]; for (int i = 0; i < r.Length; i++) r[i] = Factory((Btn)i, sch); return r; }
        static float Rw => Screen.width / Mathf.Max(1f, Screen.height / 720f);
        static Item Factory(Btn b, int sch)
        {
            bool on = LocalInput.DefaultHas(b, sch); float rw = Mathf.Max(1000f, Rw); Rect r = on ? LocalInput.DefaultLayout(b, sch, 1f, rw) : Spare(b, rw);
            return new Item { on = on, cx = r.center.x / rw, cy = r.center.y / 720f, w = r.width, h = r.height };
        }
        /// <summary>Dónde aparece un botón que el sistema no trae de fábrica (el jugador lo agrega).</summary>
        static Rect Spare(Btn b, float rw)
        {
            Rect Rl(float x, float y, float w, float h) => new Rect(x, y, w, h); Rect Rr(float fromRight, float y, float w, float h) => new Rect(rw - fromRight - w, y, w, h);
            switch (b)
            {
                case Btn.Turbo: return Rr(30, 492, 180, 180); case Btn.Brake: return Rr(230, 540, 130, 130); case Btn.Gas: return Rr(390, 520, 150, 150);
                case Btn.Left: return Rl(34, 512, 150, 170); case Btn.Right: return Rl(200, 512, 150, 170); case Btn.Item: return Rr(60, 340, 130, 130);
                case Btn.Back: return Rr(215, 372, 100, 100); default: return Rr(215, 262, 100, 100);
            }
        }

        /// <summary>Guarda el diseño del sistema «sch». Devuelve un aviso si falta algo imprescindible (y no guarda).</summary>
        public static string Commit(int sch, Item[] items)
        {
            Load(); if (sch == 1 && !items[(int)Btn.Left].on && !items[(int)Btn.Right].on) return "En FLECHAS necesitás IZQ y DER para poder girar.";
            var c = new Item[items.Length]; for (int i = 0; i < c.Length; i++) c[i] = items[i].Copy(); custom[sch] = c; Save(); return null;
        }
        public static void Reset(int sch) { Load(); custom[sch] = null; Save(); }
        /// <summary>Solo pruebas: usa un diseño sin guardarlo.</summary>
        public static void SetTemp(int sch, Item[] items) { Load(); custom[sch] = items; }
        public static void ForgetAll() { Load(); for (int i = 0; i < custom.Length; i++) custom[i] = null; PlayerPrefs.DeleteKey("ctl_layout"); }
    }
}
