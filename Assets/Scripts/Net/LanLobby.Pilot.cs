using UnityEngine;
using JetSkiRivals.Gameplay;
using JetSkiRivals.Meta;
using JetSkiRivals.UI;
using K = JetSkiRivals.UI.UiKit.Kind;

namespace JetSkiRivals.Net
{
    /// <summary>Pantalla «Mi piloto»: personajes listos para usar y editor de aspecto (género, piel, peinado, color de pelo, barba, gorra/casco/vincha, lentes, bermuda y altura).
    /// Los cambios se ven en vivo en el piloto de la vitrina y se guardan en el perfil; en carrera viajan a los demás jugadores.</summary>
    public partial class LanLobby
    {
        int pilotTab;

        void PilotMenu(float W, float H)
        {
            float x = 40, y = 40, w = 600, pad = 26; UiKit.Panel(new Rect(x, y, w, H - 80));
            float ix = x + pad, iw = w - pad * 2, cy = y + 18; int look = Profile.Look, old = look;
            UiKit.Label(new Rect(ix, cy, iw, 46), "MI PILOTO", 40, UiKit.Cyan, TextAnchor.MiddleLeft, true, true); cy += 50;

            // ---- personajes ----
            UiKit.Label(new Rect(ix, cy, iw - 150, 20), "PERSONAJES", 14, UiKit.Mute);
            if (UiKit.Button(new Rect(ix + iw - 140, cy - 4, 140, 28), "AL AZAR", K.Ghost, true, 14)) look = PilotLook.Random(new System.Random(System.Environment.TickCount));
            cy += 24; int pi = PilotLook.PresetIndex(look); float cw = (iw - 7 * 6) / 8f;
            for (int i = 0; i < PilotLook.Presets.Length; i++) { if (UiKit.Button(new Rect(ix + i * (cw + 6), cy, cw, 40), PilotLook.Presets[i].name, i == pi ? K.Primary : K.Dark, true, 14)) look = PilotLook.Presets[i].look; }
            cy += 50;

            pilotTab = UiKit.Seg(new Rect(ix, cy, iw, 44), new[] { "CUERPO", "CARA Y PELO", "ROPA" }, pilotTab, 19); cy += 54;
            int g = PilotLook.Get(look, PilotLook.F.Gender);
            if (pilotTab == 0)
            {
                look = SegRow(ix, ref cy, iw, "GÉNERO", PilotLook.GenderName, look, PilotLook.F.Gender);
                look = SegRow(ix, ref cy, iw, "COMPLEXIÓN", PilotLook.BuildName, look, PilotLook.F.Build);
                look = SegRow(ix, ref cy, iw, "ALTURA", PilotLook.HeightName, look, PilotLook.F.Height);
                look = SwatchRow(ix, ref cy, iw, "PIEL", PilotLook.SkinSwatch, PilotLook.SkinName, look, PilotLook.F.Skin);
            }
            else if (pilotTab == 1)
            {
                look = SegRow(ix, ref cy, iw, "PEINADO", PilotLook.HairName, look, PilotLook.F.Hair, 15);
                look = SwatchRow(ix, ref cy, iw, "COLOR DE PELO", PilotLook.HairSwatch, PilotLook.HairColName, look, PilotLook.F.HairCol);
                if (g == 0) look = SegRow(ix, ref cy, iw, "BARBA", new[] { "Sin barba", "Con barba" }, look, PilotLook.F.Beard);
                look = SegRow(ix, ref cy, iw, "LENTES", PilotLook.GlassName, look, PilotLook.F.Glass);
            }
            else
            {
                look = SegRow(ix, ref cy, iw, "ROPA DE ARRIBA", PilotLook.TopName, look, PilotLook.F.Top);
                var sh = new Color[PilotLook.ShortsCol.Length]; for (int i = 0; i < sh.Length; i++) sh[i] = i == 0 ? new Color(.03f, .55f, .62f) : PilotLook.ShortsCol[i];
                look = SwatchRow(ix, ref cy, iw, "BERMUDA", sh, PilotLook.ShortsName, look, PilotLook.F.Shorts);
                look = SegRow(ix, ref cy, iw, "GORRA, CASCO O VINCHA", PilotLook.HatName, look, PilotLook.F.Hat);
                UiKit.Label(new Rect(ix, cy, iw, 40), "El color del chaleco o la remera, la llama del turbo y el color de la moto se eligen en TIENDA Y GARAJE.", 13, UiKit.Mute, TextAnchor.UpperLeft, false, false, true, true);
            }
            if (look != old) { Profile.SetLook(look); if (SkiVitrina.Instance) SkiVitrina.Instance.Refresh(); }
            if (UiKit.Button(new Rect(ix, y + H - 80 - 58, 200, 46), "← VOLVER", K.Ghost, true, 20)) screen = Screen_.Menu;
            string who = pi >= 0 ? PilotLook.Presets[pi].name : "Personalizado";
            UiKit.Label(new Rect(ix + 216, y + H - 80 - 58, iw - 216, 46), $"Piloto: {who}\nSe guarda solo y lo ven los demás en las carreras.", 14, UiKit.Mute, TextAnchor.MiddleLeft, false, false, true, true);
        }

        static int SegRow(float ix, ref float cy, float iw, string title, string[] names, int look, PilotLook.F f, int size = 18)
        {
            UiKit.Label(new Rect(ix, cy, iw, 18), title, 14, UiKit.Mute); cy += 20;
            int cur = PilotLook.Get(look, f); int n = UiKit.Seg(new Rect(ix, cy, iw, 42), names, cur, size); cy += 50;
            return n != cur ? PilotLook.With(look, f, n) : look;
        }

        static int SwatchRow(float ix, ref float cy, float iw, string title, Color[] cols, string[] names, int look, PilotLook.F f)
        {
            int cur = PilotLook.Get(look, f); UiKit.Label(new Rect(ix, cy, iw - 160, 18), title, 14, UiKit.Mute); UiKit.Label(new Rect(ix + iw - 220, cy, 220, 18), names[Mathf.Clamp(cur, 0, names.Length - 1)], 14, UiKit.White, TextAnchor.MiddleRight); cy += 20;
            float sw = (iw - (cols.Length - 1) * 8) / cols.Length;
            for (int i = 0; i < cols.Length; i++)
            {
                var r = new Rect(ix + i * (sw + 8), cy, sw, 42); UiKit.Swatch(r, cols[i], cur == i, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { World.GameAudio.PlayPop(); look = PilotLook.With(look, f, i); }
            }
            cy += 50; return look;
        }
    }
}
