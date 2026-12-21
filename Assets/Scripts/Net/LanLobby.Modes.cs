using UnityEngine;
using JetSkiRivals.Race;
using JetSkiRivals.UI;
using K = JetSkiRivals.UI.UiKit.Kind;

namespace JetSkiRivals.Net
{
    /// <summary>Modos de juego: NORMAL, TURBO (cajas que llenan el turbo) y POWER-UPS (15 objetos que se prenden y apagan a gusto).</summary>
    public partial class LanLobby
    {
        static readonly string[] ModeNames = { "NORMAL", "TURBO", "POWER-UPS" };
        int puMaskAtOpen;

        void OpenPuPicker() { puPick = true; puMaskAtOpen = pMask; World.GameAudio.PlayPop(); }

        void ClosePuPicker()
        {
            puPick = false; PlayerPrefs.SetInt("pumask", pMask); PlayerPrefs.Save();
            var rs = RoomState.Instance;
            if (InSession && NM.IsServer && rs != null && rs.ItemMask.Value != pMask) { rs.ItemMask.Value = pMask; HostChanged($"Power-ups: {PowerUps.CountOn(pMask)} de 15 prendidos"); }
        }

        /// <summary>Pantalla para elegir qué power-ups hay en el modo POWER-UPS: tocá un objeto para prenderlo o apagarlo (tiene que quedar al menos uno).</summary>
        void PowerUpPicker(float W, float H)
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { ClosePuPicker(); Event.current.Use(); return; }
            float x = 40, y = 24, w = Mathf.Min(W - 80, 1180), ph = H - 48, pad = 28; UiKit.Panel(new Rect(x, y, w, ph));
            float ix = x + pad, iw = w - pad * 2, cy = y + 14;
            UiKit.Label(new Rect(ix, cy, 420, 48), "POWER-UPS", 40, UiKit.Gold, TextAnchor.MiddleLeft, true, true);
            UiKit.Label(new Rect(ix + 330, cy + 6, iw - 330, 36), $"{PowerUps.CountOn(pMask)} de 15 prendidos  ·  tocá un objeto para prenderlo o apagarlo", 16, UiKit.Mute, TextAnchor.MiddleRight, false); cy += 54;
            int cols = 3, rows = 5; float gap = 10, cw = (iw - gap * (cols - 1)) / cols, ch = Mathf.Min(94f, (ph - 14 - 54 - 74 - gap * (rows - 1)) / rows);
            for (int n = 0; n < 15; n++)
            {
                int id = n + 1; bool on = PowerUps.On(pMask, id); var r = new Rect(ix + (n % cols) * (cw + gap), cy + (n / cols) * (ch + gap), cw, ch); var col = PowerUps.Col(id);
                UiKit.Card(r, on, true);
                UiKit.Disc(new Vector2(r.x + 38, r.center.y), 28, new Color(col.r, col.g, col.b, on ? .30f : .10f)); UiKit.Icon(new Rect(r.x + 14, r.center.y - 24, 48, 48), UiKit.ItemIcon(id), on ? col : new Color(col.r, col.g, col.b, .28f));
                UiKit.Label(new Rect(r.x + 74, r.y + 6, cw - 160, 28), PowerUps.Name(id), 21, on ? UiKit.White : UiKit.Mute, TextAnchor.MiddleLeft, true);
                UiKit.Label(new Rect(r.x + 74, r.y + 33, cw - 150, ch - 36), PowerUps.Info[id], 12, UiKit.Mute, TextAnchor.UpperLeft, false, false, false, true);
                var tg = new Rect(r.xMax - 70, r.center.y - 17, 58, 34); UiKit.Pill(tg, on ? "SÍ" : "NO", 17, on ? UiKit.Good : UiKit.Bad);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (on && PowerUps.CountOn(pMask) <= 1) { World.GameAudio.PlayDeny(); message = "Tiene que quedar al menos un power-up prendido."; } else { pMask ^= 1 << n; World.GameAudio.PlayPop(); } }
            }
            float by = y + ph - 62, bw = (iw - 3 * 12) / 4;
            if (UiKit.Button(new Rect(ix, by, bw, 48), "TODOS", K.Dark, true, 19)) pMask = PowerUps.AllMask;
            int attack = 0; foreach (int i in new[] { 2, 3, 5, 8, 9, 10, 11, 13, 14, 15 }) attack |= 1 << (i - 1);
            if (UiKit.Button(new Rect(ix + (bw + 12), by, bw, 48), "SOLO ATAQUE", K.Dark, true, 19)) pMask = attack;
            int turbo = (1 << 5) | (1 << 6) | (1 << 0); if (UiKit.Button(new Rect(ix + (bw + 12) * 2, by, bw, 48), "SOLO TURBO", K.Dark, true, 19)) pMask = turbo;
            if (UiKit.Button(new Rect(ix + (bw + 12) * 3, by, bw, 48), "LISTO", K.Orange, true, 22)) ClosePuPicker();
        }
    }
}
