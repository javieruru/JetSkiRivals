using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Btn = JetSkiRivals.Inputs.LocalInput.Btn;

namespace JetSkiRivals.Inputs
{
    /// <summary>Teclas del teclado, configurables en PC (Ajustes → CONTROLES). Cada acción tiene dos teclas. Se guardan en «teclas_v1» (PlayerPrefs) y por eso
    /// sobreviven a las actualizaciones. Usa las mismas acciones que los botones del celular (<see cref="LocalInput.Btn"/>).</summary>
    public static class KeyBinds
    {
        public const int Slots = 2;
        // mismo orden que LocalInput.Btn: Turbo, Brake, Gas, Left, Right, Item, Back, Reset
        static readonly Key[][] defaults =
        {
            new[] { Key.LeftShift, Key.None }, new[] { Key.S, Key.DownArrow }, new[] { Key.W, Key.UpArrow }, new[] { Key.A, Key.LeftArrow },
            new[] { Key.D, Key.RightArrow }, new[] { Key.Space, Key.E }, new[] { Key.Q, Key.None }, new[] { Key.R, Key.None },
        };
        /// <summary>Teclas que no se pueden asignar: Esc cancela, Tab es la tabla de posiciones y las de sistema molestan.</summary>
        static readonly HashSet<Key> reserved = new HashSet<Key> { Key.Escape, Key.Tab, Key.LeftMeta, Key.RightMeta, Key.ContextMenu, Key.PrintScreen, Key.ScrollLock, Key.Pause, Key.NumLock, Key.IMESelected, Key.None };

        static Key[][] map; static bool loaded;
        public static string Message = "";   // último aviso (conflicto, tecla no permitida…)

        static void Load()
        {
            if (loaded) return; loaded = true; map = new Key[LocalInput.BtnCount][];
            for (int i = 0; i < map.Length; i++) map[i] = (Key[])defaults[i].Clone();
            string s = PlayerPrefs.GetString("teclas_v1", ""); if (string.IsNullOrEmpty(s)) return;
            try
            {
                foreach (var part in s.Split(';'))
                {
                    var kv = part.Split('='); if (kv.Length != 2 || !System.Enum.TryParse(kv[0], out Btn b)) continue;
                    var ks = kv[1].Split(','); for (int j = 0; j < Slots; j++) map[(int)b][j] = j < ks.Length && System.Enum.TryParse(ks[j], out Key k) && !reserved.Contains(k) ? k : Key.None;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[JSR] teclas: " + e.Message); map = null; loaded = false; PlayerPrefs.DeleteKey("teclas_v1"); Load(); }
        }
        static void Save()
        {
            var sb = new StringBuilder(); for (int i = 0; i < map.Length; i++) { if (i > 0) sb.Append(';'); sb.Append((Btn)i).Append('=').Append(map[i][0]).Append(',').Append(map[i][1]); }
            PlayerPrefs.SetString("teclas_v1", sb.ToString()); PlayerPrefs.Save();
        }

        public static Key Get(Btn b, int slot) { Load(); return map[(int)b][Mathf.Clamp(slot, 0, Slots - 1)]; }
        public static bool IsDefault() { Load(); for (int i = 0; i < map.Length; i++) for (int j = 0; j < Slots; j++) if (map[i][j] != defaults[i][j]) return false; return true; }
        public static void ResetAll() { Load(); for (int i = 0; i < map.Length; i++) map[i] = (Key[])defaults[i].Clone(); PlayerPrefs.DeleteKey("teclas_v1"); PlayerPrefs.Save(); Message = "Teclas restablecidas."; }

        /// <summary>Asigna una tecla. Si ya la usa otra acción, se intercambian (nunca queda una tecla en dos acciones).</summary>
        public static bool Set(Btn b, int slot, Key k)
        {
            Load(); Message = ""; if (reserved.Contains(k)) { Message = k == Key.Tab ? "TAB es la tabla de posiciones: elegí otra tecla." : "Esa tecla no se puede usar."; return false; }
            slot = Mathf.Clamp(slot, 0, Slots - 1); var old = map[(int)b][slot];
            for (int i = 0; i < map.Length; i++) for (int j = 0; j < Slots; j++)
                    if (map[i][j] == k && !(i == (int)b && j == slot)) { map[i][j] = old; Message = $"«{Name(k)}» ya era de {ActionName((Btn)i)}: las intercambié."; }
            map[(int)b][slot] = k; Save(); if (Message == "") Message = $"{ActionName(b)}: {Name(k)}"; return true;
        }
        /// <summary>Quita la tecla del puesto (solo si la acción conserva otra).</summary>
        public static bool Clear(Btn b, int slot)
        {
            Load(); slot = Mathf.Clamp(slot, 0, Slots - 1); int other = 1 - slot; if (map[(int)b][other] == Key.None) { Message = "Cada acción necesita al menos una tecla."; return false; }
            map[(int)b][slot] = Key.None; Save(); Message = $"{ActionName(b)}: quitaste una tecla."; return true;
        }

        // ---- lectura ----
        public static bool Held(Btn b)
        {
            Load(); var kb = Keyboard.current; if (kb == null) return false;
            var ks = map[(int)b]; for (int j = 0; j < Slots; j++) if (ks[j] != Key.None && kb[ks[j]].isPressed) return true; return false;
        }
        public static bool Pressed(Btn b)
        {
            Load(); var kb = Keyboard.current; if (kb == null) return false;
            var ks = map[(int)b]; for (int j = 0; j < Slots; j++) if (ks[j] != Key.None && kb[ks[j]].wasPressedThisFrame) return true; return false;
        }

        // ---- captura de una tecla nueva (Ajustes) ----
        static bool capturing; static Btn capBtn; static int capSlot;
        public static bool Capturing => capturing;
        public static bool IsCapturing(Btn b, int slot) => capturing && capBtn == b && capSlot == slot;
        public static void BeginCapture(Btn b, int slot) { capturing = true; capBtn = b; capSlot = slot; Message = "Apretá la tecla nueva (Esc cancela)."; }
        public static void CancelCapture() { capturing = false; }
        /// <summary>Se llama cada cuadro mientras se ven los Ajustes: si se está esperando una tecla, toma la primera que se apriete.</summary>
        public static void Poll()
        {
            if (!capturing) return; var kb = Keyboard.current; if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { capturing = false; Message = "Cancelado."; return; }
            foreach (var kc in kb.allKeys)
            {
                if (!kc.wasPressedThisFrame) continue; var key = kc.keyCode;
                if (reserved.Contains(key)) { Message = key == Key.Tab ? "TAB es la tabla de posiciones: elegí otra tecla." : "Esa tecla no se puede usar: probá con otra."; continue; }
                Set(capBtn, capSlot, key); capturing = false; return;
            }
        }
        /// <summary>Solo pruebas: asigna sin pasar por el teclado.</summary>
        public static void TestSet(Btn b, int slot, Key k) { Set(b, slot, k); }

        // ---- nombres para mostrar ----
        public static string ActionName(Btn b)
        {
            switch (b)
            {
                case Btn.Gas: return "ACELERAR"; case Btn.Brake: return "FRENAR / MARCHA ATRÁS"; case Btn.Left: return "GIRAR A LA IZQUIERDA"; case Btn.Right: return "GIRAR A LA DERECHA";
                case Btn.Turbo: return "TURBO"; case Btn.Item: return "USAR OBJETO"; case Btn.Back: return "MIRAR ATRÁS (mantener)"; default: return "A PISTA (si te trabaste)";
            }
        }
        public static string Name(Key k)
        {
            switch (k)
            {
                case Key.None: return "—"; case Key.Space: return "ESPACIO"; case Key.LeftShift: return "SHIFT IZQ."; case Key.RightShift: return "SHIFT DER."; case Key.LeftCtrl: return "CTRL IZQ."; case Key.RightCtrl: return "CTRL DER.";
                case Key.LeftAlt: return "ALT IZQ."; case Key.RightAlt: return "ALT DER."; case Key.UpArrow: return "↑"; case Key.DownArrow: return "↓"; case Key.LeftArrow: return "←"; case Key.RightArrow: return "→";
                case Key.Enter: return "ENTER"; case Key.NumpadEnter: return "ENTER NUM."; case Key.Backspace: return "RETROCESO"; case Key.CapsLock: return "BLOQ MAYÚS"; case Key.Comma: return ","; case Key.Period: return ".";
                case Key.Slash: return "/"; case Key.Semicolon: return ";"; case Key.Quote: return "'"; case Key.Minus: return "-"; case Key.Equals: return "="; case Key.Backquote: return "`"; case Key.Backslash: return "\\";
                case Key.LeftBracket: return "["; case Key.RightBracket: return "]"; case Key.Insert: return "INSERT"; case Key.Delete: return "SUPR"; case Key.Home: return "INICIO"; case Key.End: return "FIN";
                case Key.PageUp: return "RE PÁG"; case Key.PageDown: return "AV PÁG";
            }
            string s = k.ToString();
            if (s.StartsWith("Digit")) return s.Substring(5); if (s.StartsWith("Numpad")) return "NUM " + s.Substring(6).Replace("Plus", "+").Replace("Minus", "-").Replace("Multiply", "*").Replace("Divide", "/").Replace("Period", ".");
            return s.ToUpperInvariant();
        }
    }
}
