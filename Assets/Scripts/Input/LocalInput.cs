using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using JetSkiRivals.Gameplay;

namespace JetSkiRivals.Inputs
{
    /// <summary>Teclado, mando y táctil traducidos a las mismas órdenes (Cmd). En el celular hay varios sistemas de control para probar (Ajustes → CONTROLES):
    /// CLÁSICO (joystick), FLECHAS (gas manual), INCLINAR (volante con el celular), JOYSTICK (arriba acelera, abajo frena) y MITADES (tocar izquierda/derecha).</summary>
    public static class LocalInput
    {
        public enum Btn { Turbo, Brake, Gas, Left, Right, Item, Back, Reset }
        public const int BtnCount = 8;
        public static readonly string[] SchemeNames = { "CLÁSICO", "FLECHAS", "INCLINAR", "JOYSTICK", "MITADES" };
        public static readonly string[] SchemeInfo =
        {
            "Arrastrá el dedo en la mitad izquierda para girar (joystick). La moto acelera sola. TURBO, FRENO y OBJETO a la derecha.",
            "Flechas IZQ y DER abajo a la izquierda. Acelerás vos con el botón GAS. TURBO, FRENO y OBJETO a la derecha.",
            "Inclinás el celular como un volante. La moto acelera sola. TURBO, FRENO y OBJETO a la derecha.",
            "Joystick completo: izquierda y derecha gira, arriba acelera, abajo frena. TURBO y OBJETO a la derecha.",
            "Tocá y mantené la mitad izquierda o derecha de la pantalla para girar. Acelera sola. FRENO, TURBO y OBJETO en las esquinas.",
        };

        public static bool AutoAccelerate = true;
        public static bool ForceTouch;                    // solo pruebas (-touchui): muestra los controles táctiles y emula el dedo con el ratón
        public static bool Blocked;                       // menú de opciones: bloquea solo la entrada local
        public static int LastRamSide = 1;
        /// <summary>Mirar hacia atrás mientras se mantiene: tecla Q, hombro izquierdo del mando o el botón ATRÁS del celular. Lo lee FollowCamera.</summary>
        public static bool LookBack; public static bool ForceLookBack;   // ForceLookBack: solo pruebas (-lookback)
        public static int ConsumeRam() => 0;              // sin embestidas en carrera (compatibilidad)

        public static bool IsTouchDevice => ForceTouch || Application.isMobilePlatform || (Touchscreen.current != null && Keyboard.current == null);

        // ---- preferencias de control táctil ----
        static int? scheme, sens; static bool? invert;
        public static int Scheme { get { if (scheme == null) scheme = Mathf.Clamp(PlayerPrefs.GetInt("ctl", 0), 0, SchemeNames.Length - 1); return scheme.Value; } set { scheme = Mathf.Clamp(value, 0, SchemeNames.Length - 1); PlayerPrefs.SetInt("ctl", scheme.Value); PlayerPrefs.Save(); ResetTouch(); } }
        public static int TiltSensIndex { get { if (sens == null) sens = Mathf.Clamp(PlayerPrefs.GetInt("ctlsens", 1), 0, 2); return sens.Value; } set { sens = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("ctlsens", sens.Value); PlayerPrefs.Save(); } }
        public static bool TiltInvert { get { if (invert == null) invert = PlayerPrefs.GetInt("ctlinv", 0) == 1; return invert.Value; } set { invert = value; PlayerPrefs.SetInt("ctlinv", value ? 1 : 0); PlayerPrefs.Save(); } }
        static float TiltRange => new[] { .62f, .45f, .30f }[TiltSensIndex];   // inclinación (en g) que equivale a girar a fondo

        // ---- estado táctil ----
        struct Pt { public int id; public Vector2 gui, raw; public bool began; }
        static readonly List<Pt> pts = new List<Pt>();
        static int stickFinger = -1; static Vector2 stickOrigin, stickPos;   // coordenadas del sistema de entrada (origen abajo a la izquierda)
        static readonly bool[] pressed = new bool[8]; static bool pendingUse, pendingReset; static float tiltZero; static bool tiltSensorOn;
        public static Vector2 StickVisualOrigin => stickOrigin; public static Vector2 StickVisualPos => stickPos; public static bool StickActive => stickFinger >= 0;
        public static bool Pressed(Btn b) => pressed[(int)b];
        public static bool ConsumeUse() { bool u = pendingUse; pendingUse = false; return u; }
        /// <summary>«A pista»: R, Y del mando o el botón del celular (te devuelve al centro de la pista si te trabaste).</summary>
        public static bool ConsumeRespawn() { bool u = pendingReset; pendingReset = false; return u; }
        static void ResetTouch() { stickFinger = -1; for (int i = 0; i < pressed.Length; i++) pressed[i] = false; }

        // ---- distribución de los botones (en píxeles de pantalla, origen arriba a la izquierda) ----
        static float U => Screen.height / 720f;
        static float RW => Screen.width / U;                        // ancho «virtual» (alto = 720)

        /// <summary>¿Hay ese botón en el sistema «sch»? Cuenta el diseño propio del jugador (Ajustes → PERSONALIZAR BOTONES) si lo hay.</summary>
        public static bool Has(Btn b, int sch) => TouchLayout.Enabled(b, sch);
        /// <summary>Botones que trae cada sistema de fábrica.</summary>
        public static bool DefaultHas(Btn b, int sch)
        {
            switch (b)
            {
                case Btn.Turbo: case Btn.Item: case Btn.Back: case Btn.Reset: return true;
                case Btn.Brake: return sch != 3;
                case Btn.Gas: case Btn.Left: case Btn.Right: return sch == 1;
            }
            return false;
        }
        public static bool Has(Btn b) => Has(b, Scheme);

        /// <summary>Rectángulo del botón para el esquema «sch» en una pantalla de alto 720·u y ancho virtual «rw» (la vista previa de Ajustes usa u=1, rw=1280).</summary>
        public static Rect Layout(Btn b, int sch, float u, float rw) => TouchLayout.TryRect(b, sch, u, rw, out var cr) ? cr : DefaultLayout(b, sch, u, rw);
        /// <summary>Posición de fábrica del botón.</summary>
        public static Rect DefaultLayout(Btn b, int sch, float u, float rw)
        {
            Rect Rl(float x, float y, float w, float h) => new Rect(x * u, y * u, w * u, h * u);
            Rect Rr(float fromRight, float y, float w, float h) => new Rect((rw - fromRight - w) * u, y * u, w * u, h * u);
            if (b == Btn.Back) return sch == 1 ? Rr(390, 440, 100, 100) : Rr(215, 372, 100, 100);   // al lado de OBJETO, sin tapar nada
            if (b == Btn.Reset) return sch == 1 ? Rr(390, 330, 100, 100) : Rr(215, 262, 100, 100);   // al lado de OBJETO, sin tapar nada
            switch (sch)
            {
                case 1:   // FLECHAS
                    switch (b) { case Btn.Left: return Rl(34, 512, 150, 170); case Btn.Right: return Rl(200, 512, 150, 170); case Btn.Gas: return Rr(30, 492, 190, 190); case Btn.Turbo: return Rr(70, 338, 130, 130); case Btn.Brake: return Rr(250, 552, 130, 130); default: return Rr(250, 400, 120, 120); }
                case 3:   // JOYSTICK
                    switch (b) { case Btn.Turbo: return Rr(30, 492, 180, 180); default: return Rr(60, 340, 130, 130); }
                case 4:   // MITADES
                    switch (b) { case Btn.Brake: return Rl(330, 550, 140, 140); case Btn.Turbo: return Rr(30, 520, 160, 160); default: return Rr(40, 360, 130, 130); }
                default:  // CLÁSICO e INCLINAR
                    switch (b) { case Btn.Turbo: return Rr(30, 492, 180, 180); case Btn.Brake: return Rr(230, 540, 130, 130); default: return Rr(60, 340, 130, 130); }
            }
        }
        public static Rect Layout(Btn b, int sch) => Layout(b, sch, U, RW);
        public static Rect Layout(Btn b) => Layout(b, Scheme);
        public static string Label(Btn b) => b == Btn.Turbo ? "TURBO" : b == Btn.Brake ? "FRENO" : b == Btn.Gas ? "GAS" : b == Btn.Left ? "IZQ" : b == Btn.Right ? "DER" : b == Btn.Back ? "ATRÁS" : b == Btn.Reset ? "A PISTA" : "OBJETO";

        // ---- inclinar ----
        static UnityEngine.InputSystem.Accelerometer Accel
        {
            get
            {
                var a = UnityEngine.InputSystem.Accelerometer.current; if (a == null) return null;
                if (!tiltSensorOn) { InputSystem.EnableDevice(a); tiltSensorOn = true; try { InputSystem.settings.compensateForScreenOrientation = true; } catch { } }
                return a;
            }
        }
        public static bool HasTilt => UnityEngine.InputSystem.Accelerometer.current != null;
        static float TiltRaw() { var a = Accel; return a == null ? 0f : a.acceleration.ReadValue().x; }
        /// <summary>Toma la posición actual del celular como «derecho» (se llama al empezar cada carrera).</summary>
        public static void CalibrateTilt() { tiltZero = TiltRaw(); }
        public static float TiltSteer()
        {
            float v = (TiltRaw() - tiltZero) / TiltRange; if (Mathf.Abs(v) < .06f) v = 0; v = Mathf.Clamp(v, -1f, 1f); return TiltInvert ? -v : v;
        }

        static bool simOn; static readonly List<Pt> simPts = new List<Pt>();
        /// <summary>Prueba automática (-selftouch): inyecta dedos falsos en cada esquema y escribe en el registro lo que entiende el juego.</summary>
        public static void SelfTest()
        {
            bool oldForce = ForceTouch; int oldScheme = Scheme; ForceTouch = true; simOn = true; float H = Screen.height, W = Screen.width;
            Pt At(int id, float gx, float gy, bool began) => new Pt { id = id, gui = new Vector2(gx, gy), raw = new Vector2(gx, H - gy), began = began };
            Pt On(int id, Btn b, int sch, bool began) { var r = Layout(b, sch); return At(id, r.center.x, r.center.y, began); }
            string Run(params Pt[] frame) { simPts.Clear(); simPts.AddRange(frame); JetSkiController.Cmd c = default; pendingUse = false; ReadTouch(ref c); c.throttle = Mathf.Clamp(c.throttle, -1, 1); c.steer = Mathf.Clamp(c.steer, -1, 1); return $"steer={c.steer:0.00} gas={c.throttle:0.00} turbo={(c.turbo ? 1 : 0)} objeto={(pendingUse ? 1 : 0)}"; }
            for (int sch = 0; sch < SchemeNames.Length; sch++)
            {
                Scheme = sch; ResetTouch(); void P(string what, string r) => Debug.Log($"[JSR] TOUCHTEST {SchemeNames[sch]} | {what} -> {r}");
                P("sin tocar", Run());
                if (Has(Btn.Turbo, sch)) { P("dedo en TURBO", Run(On(1, Btn.Turbo, sch, true))); Run(); }
                if (Has(Btn.Brake, sch)) { P("dedo en FRENO", Run(On(1, Btn.Brake, sch, true))); Run(); }
                if (Has(Btn.Gas, sch)) { P("dedo en GAS", Run(On(1, Btn.Gas, sch, true))); Run(); }
                if (Has(Btn.Left, sch)) { P("dedo en IZQ", Run(On(1, Btn.Left, sch, true))); Run(); P("dedo en DER", Run(On(1, Btn.Right, sch, true))); Run(); }
                if (Has(Btn.Item, sch)) { P("toca OBJETO (inicio)", Run(On(1, Btn.Item, sch, true))); P("OBJETO mantenido", Run(On(1, Btn.Item, sch, false))); Run(); }
                if (sch == 0 || sch == 3)
                {
                    float sx = W * .25f, sy = H * .55f; Run(At(2, sx, sy, true)); P("joystick: dedo apoyado", Run(At(2, sx, sy, false)));
                    P("joystick: arrastra a la derecha", Run(At(2, sx + 90 * U, sy, false))); P("joystick: arrastra a la izquierda", Run(At(2, sx - 90 * U, sy, false)));
                    P("joystick: arrastra hacia arriba", Run(At(2, sx, sy - 70 * U, false))); P("joystick: arrastra hacia abajo", Run(At(2, sx, sy + 70 * U, false))); Run();
                    P("TURBO + joystick a la vez", Run(At(2, sx, sy, true), On(3, Btn.Turbo, sch, true))); Run();
                }
                if (sch == 4) { P("toca mitad izquierda", Run(At(1, W * .3f, H * .4f, true))); Run(); P("toca mitad derecha", Run(At(1, W * .7f, H * .4f, true))); Run(); P("dos dedos (izq+der)", Run(At(1, W * .3f, H * .4f, true), At(2, W * .7f, H * .3f, true))); Run(); }
                Run();
            }
            simOn = false; ForceTouch = oldForce; Scheme = oldScheme; ResetTouch();
        }

        /// <summary>Prueba automática (-padtest): agrega un botón GAS e IZQ a CLÁSICO (sin guardar) y comprueba que el juego los entiende; después vuelve al diseño de fábrica.</summary>
        public static void PadSelfTest()
        {
            bool oldForce = ForceTouch; int oldScheme = Scheme; ForceTouch = true; simOn = true; float H = Screen.height;
            Pt At(int id, float gx, float gy, bool began) => new Pt { id = id, gui = new Vector2(gx, gy), raw = new Vector2(gx, H - gy), began = began };
            Pt On(int id, Btn b, bool began) { var r = Layout(b, 0); return At(id, r.center.x, r.center.y, began); }
            string Run(params Pt[] frame) { simPts.Clear(); simPts.AddRange(frame); JetSkiController.Cmd c = default; pendingUse = false; ReadTouch(ref c); c.throttle = Mathf.Clamp(c.throttle, -1, 1); c.steer = Mathf.Clamp(c.steer, -1, 1); return $"steer={c.steer:0.00} gas={c.throttle:0.00} turbo={(c.turbo ? 1 : 0)}"; }
            void P(string what, string r) => Debug.Log($"[JSR] PADTEST {what} -> {r}");
            Scheme = 0; ResetTouch();
            P("CLÁSICO de fábrica: tiene GAS=" + Has(Btn.Gas, 0) + " · sin tocar", Run());
            var it = TouchLayout.Snapshot(0);
            it[(int)Btn.Gas].on = true; it[(int)Btn.Gas].cx = .74f; it[(int)Btn.Gas].cy = .62f; it[(int)Btn.Gas].w = it[(int)Btn.Gas].h = 150f;
            it[(int)Btn.Left].on = true; it[(int)Btn.Left].cx = .10f; it[(int)Btn.Left].cy = .86f; it[(int)Btn.Left].w = 130f; it[(int)Btn.Left].h = 130f;
            it[(int)Btn.Turbo].cx = .30f; it[(int)Btn.Turbo].cy = .50f;   // TURBO mudado de lugar
            TouchLayout.SetTemp(0, it);
            P("con GAS agregado: tiene GAS=" + Has(Btn.Gas, 0) + " · sin tocar (ya no acelera solo)", Run());
            P("dedo en GAS (nuevo lugar)", Run(On(1, Btn.Gas, true))); Run();
            P("dedo en IZQ agregado", Run(On(1, Btn.Left, true))); Run();
            P("dedo en TURBO (lugar nuevo)", Run(On(1, Btn.Turbo, true))); Run();
            var old = Layout(Btn.Turbo, 0); P("TURBO ahora en x=" + (old.center.x / Screen.width).ToString("0.00") + " y=" + (old.center.y / Screen.height).ToString("0.00"), "");
            TouchLayout.SetTemp(0, null);
            P("de vuelta al diseño de fábrica: tiene GAS=" + Has(Btn.Gas, 0) + " · sin tocar (acelera solo)", Run());
            simOn = false; ForceTouch = oldForce; Scheme = oldScheme; ResetTouch();
        }

        static void Gather()
        {
            pts.Clear(); if (simOn) { pts.AddRange(simPts); return; } var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    var ph = t.phase.ReadValue(); bool down = ph == UnityEngine.InputSystem.TouchPhase.Began || ph == UnityEngine.InputSystem.TouchPhase.Moved || ph == UnityEngine.InputSystem.TouchPhase.Stationary; if (!down) continue;
                    Vector2 pos = t.position.ReadValue(); pts.Add(new Pt { id = t.touchId.ReadValue(), raw = pos, gui = new Vector2(pos.x, Screen.height - pos.y), began = ph == UnityEngine.InputSystem.TouchPhase.Began });
                }
            else if (ForceTouch && Mouse.current != null && Mouse.current.leftButton.isPressed)   // pruebas en PC: el ratón hace de dedo
            { Vector2 pos = Mouse.current.position.ReadValue(); pts.Add(new Pt { id = 9999, raw = pos, gui = new Vector2(pos.x, Screen.height - pos.y), began = Mouse.current.leftButton.wasPressedThisFrame }); }
        }

        public static JetSkiController.Cmd Read()
        {
            JetSkiController.Cmd c = default;
            if (Blocked || !Application.isFocused) { stickFinger = -1; for (int i = 0; i < pressed.Length; i++) pressed[i] = false; LookBack = false; return c; }   // liberar entradas al perder foco
            var k = Keyboard.current; var g = Gamepad.current;
            if (k != null)
            {
                c.throttle = (KeyBinds.Held(Btn.Gas) ? 1 : 0) - (KeyBinds.Held(Btn.Brake) ? 1 : 0);
                c.steer = (KeyBinds.Held(Btn.Right) ? 1 : 0) - (KeyBinds.Held(Btn.Left) ? 1 : 0);
                c.turbo = KeyBinds.Held(Btn.Turbo);
                if (KeyBinds.Pressed(Btn.Item)) pendingUse = true;   // usar el objeto (modo power-ups)
                if (KeyBinds.Pressed(Btn.Reset)) pendingReset = true;   // volver a la pista
            }
            if (g != null) { c.throttle += g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue(); c.steer += g.leftStick.x.ReadValue(); c.turbo |= g.buttonSouth.isPressed; if (g.buttonWest.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame) pendingUse = true; if (g.buttonNorth.wasPressedThisFrame) pendingReset = true; }

            bool back = ForceLookBack || (k != null && KeyBinds.Held(Btn.Back)) || (g != null && g.leftShoulder.isPressed);
            if (IsTouchDevice) { ReadTouch(ref c); back |= pressed[(int)Btn.Back]; }
            LookBack = back;
            c.throttle = Mathf.Clamp(c.throttle, -1, 1); c.steer = Mathf.Clamp(c.steer, -1, 1);
            if (Mathf.Abs(c.steer) > 0.3f) LastRamSide = c.steer > 0 ? 1 : -1;
            return c;
        }

        static void ReadTouch(ref JetSkiController.Cmd c)
        {
            Gather(); int sch = Scheme; for (int i = 0; i < pressed.Length; i++) pressed[i] = false;
            float steerT = 0, throttleT = float.NaN; bool halfL = false, halfR = false, stickSeen = false;
            foreach (var p in pts)
            {
                bool onBtn = false;
                foreach (Btn b in System.Enum.GetValues(typeof(Btn)))
                {
                    if (!Has(b, sch) || !Layout(b, sch).Contains(p.gui)) continue;
                    onBtn = true; pressed[(int)b] = true; if (b == Btn.Item && p.began) pendingUse = true; if (b == Btn.Reset && p.began) pendingReset = true;
                }
                if (onBtn) continue;
                if (sch == 0 || sch == 3)   // joystick flotante en la mitad izquierda
                {
                    if (stickFinger == -1 && p.raw.x < Screen.width * .5f) { stickFinger = p.id; stickOrigin = p.raw; }
                    if (p.id == stickFinger)
                    {
                        stickSeen = true; stickPos = p.raw; steerT += Mathf.Clamp((p.raw.x - stickOrigin.x) / (100f * U), -1, 1);
                        if (sch == 3) { float dy = (p.raw.y - stickOrigin.y) / (85f * U); throttleT = Mathf.Abs(dy) < .12f ? 0f : Mathf.Clamp(dy, -1, 1); }
                    }
                }
                else if (sch == 4) { if (p.gui.x < Screen.width * .5f) halfL = true; else halfR = true; }
            }
            if (!stickSeen) stickFinger = -1;
            steerT += (pressed[(int)Btn.Right] ? 1 : 0) - (pressed[(int)Btn.Left] ? 1 : 0);   // IZQ/DER valen en cualquier sistema donde el jugador los haya puesto
            if (sch == 2) steerT += TiltSteer();
            else if (sch == 4) steerT += (halfR ? 1 : 0) - (halfL ? 1 : 0);
            c.steer += steerT; if (pressed[(int)Btn.Turbo]) c.turbo = true;
            bool brake = pressed[(int)Btn.Brake], gasBtn = Has(Btn.Gas, sch);   // con un botón GAS la aceleración es manual (aunque el sistema acelere solo)
            if (sch == 3 && !float.IsNaN(throttleT) && throttleT != 0) c.throttle = throttleT;
            if (brake) c.throttle = -1; else if (pressed[(int)Btn.Gas]) c.throttle = Mathf.Max(c.throttle, 1);
            else if (sch != 3 && AutoAccelerate && !gasBtn && c.throttle >= 0) c.throttle = 1;
        }
    }
}
