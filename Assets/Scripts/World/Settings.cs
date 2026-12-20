using UnityEngine;

namespace JetSkiRivals.World
{
    /// <summary>Ajustes guardados del jugador (calidad gráfica, ping en pantalla, hora del día para el modo solo).</summary>
    public static class Settings
    {
        public static readonly string[] QualityNames = { "MUY PATATA", "PATATA", "MUY BAJA", "BAJA", "MEDIA", "ALTA", "ULTRA", "MUY ULTRA" };
        /// <summary>Para quién es cada nivel (sale en Ajustes, junto al nombre).</summary>
        public static readonly string[] QualityHints = { "para el celular más viejo", "para celulares lentos", "celulares básicos", "celulares normales", "equilibrado", "PC o celular potente", "PC potente", "solo PC muy potente" };
        public static readonly string[] TodNames = { "Mañana", "Día", "Atardecer", "Noche" };
        static int? quality, tod; static bool? ping; public static int? TodOverride;   // solo pruebas (-tod N): no se guarda
        /// <summary>0 MUY PATATA · 1 PATATA · 2 MUY BAJA · 3 BAJA · 4 MEDIA · 5 ALTA · 6 ULTRA · 7 MUY ULTRA. Se guarda en «calidad8»; si solo existe «calidad6» (6 niveles, sin MUY PATATA ni MUY ULTRA) o la «calidad» vieja (Baja/Media/Alta) se traduce.</summary>
        public static int Quality
        {
            get
            {
                if (quality == null)
                {
                    int def = DefaultQuality();
                    if (PlayerPrefs.HasKey("calidad8")) quality = PlayerPrefs.GetInt("calidad8", def);
                    else if (PlayerPrefs.HasKey("calidad6")) quality = PlayerPrefs.GetInt("calidad6", def - 1) + 1;   // los 6 niveles de antes quedan en el medio de los 8
                    else if (PlayerPrefs.HasKey("calidad")) quality = new[] { 3, 4, 5 }[Mathf.Clamp(PlayerPrefs.GetInt("calidad"), 0, 2)];
                    else quality = def;
                    quality = Mathf.Clamp(quality.Value, 0, QualityNames.Length - 1);
                }
                return quality.Value;
            }
            set { quality = Mathf.Clamp(value, 0, QualityNames.Length - 1); PlayerPrefs.SetInt("calidad8", quality.Value); PlayerPrefs.Save(); }
        }
        /// <summary>Calidad de la primera vez: PC → ALTA. Celular → según la memoria (≤ 1,6 GB: MUY PATATA · ≤ 2,6 GB: PATATA · ≤ 3,6 GB: MUY BAJA · el resto: BAJA).</summary>
        static int DefaultQuality()
        {
            if (!Application.isMobilePlatform) return 5;
            int mb = SystemInfo.systemMemorySize; return mb <= 0 ? 3 : mb <= 1600 ? 0 : mb <= 2600 ? 1 : mb <= 3600 ? 2 : 3;
        }
        public static int Tod { get { if (TodOverride.HasValue) return TodOverride.Value; if (tod == null) tod = PlayerPrefs.GetInt("hora", 2); return tod.Value; } set { tod = Mathf.Clamp(value, 0, 3); PlayerPrefs.SetInt("hora", tod.Value); PlayerPrefs.Save(); } }
        static bool? fps; public static bool ShowFps { get { if (fps == null) fps = PlayerPrefs.GetInt("fps", 0) == 1; return fps.Value; } set { fps = value; PlayerPrefs.SetInt("fps", value ? 1 : 0); PlayerPrefs.Save(); } }
        // cámara y vista: distancia (0 cerca · 1 normal · 2 lejos), efectos de cámara (vibración, líneas de velocidad, campo de visión) y nombres sobre las motos
        public static readonly string[] CamDistNames = { "CERCA", "NORMAL", "LEJOS" };
        static int? camDist; static bool? camFx, names;
        public static int CamDist { get { if (camDist == null) camDist = Mathf.Clamp(PlayerPrefs.GetInt("camdist", 1), 0, 2); return camDist.Value; } set { camDist = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("camdist", camDist.Value); PlayerPrefs.Save(); } }
        public static bool CamFx { get { if (camFx == null) camFx = PlayerPrefs.GetInt("camfx", 1) == 1; return camFx.Value; } set { camFx = value; PlayerPrefs.SetInt("camfx", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool ShowNames { get { if (names == null) names = PlayerPrefs.GetInt("names", 1) == 1; return names.Value; } set { names = value; PlayerPrefs.SetInt("names", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool ShowPing { get { if (ping == null) ping = PlayerPrefs.GetInt("ping", 1) == 1; return ping.Value; } set { ping = value; PlayerPrefs.SetInt("ping", value ? 1 : 0); PlayerPrefs.Save(); } }

        /// <summary>Un nivel de calidad: resolución interna, sombras, detalle de modelos y texturas, malla del agua, brillo (bloom) y espuma de los rivales.</summary>
        public struct Preset { public float renderScale, shadowDist, lodBias; public int shadowRes, cascades, msaa, texMip, waterSeg; public float waterGrowth; public bool bloom, rivalSpray, smaa; }
        public static readonly Preset[] Presets =
        {
            new Preset { renderScale = .35f, shadowDist = 0f,  shadowRes = 256,  cascades = 1, msaa = 1, lodBias = .15f, texMip = 3, waterSeg = 24,  waterGrowth = 1.18f,  bloom = false, rivalSpray = false },   // MUY PATATA: sin sombras, imagen a un tercio de resolución, texturas a un octavo, agua casi plana
            new Preset { renderScale = .50f, shadowDist = 0f,  shadowRes = 256,  cascades = 1, msaa = 1, lodBias = .30f, texMip = 2, waterSeg = 36,  waterGrowth = 1.13f,  bloom = false, rivalSpray = false },   // PATATA: sin sombras, imagen a media resolución, texturas a cuarto
            new Preset { renderScale = .60f, shadowDist = 14f, shadowRes = 512,  cascades = 1, msaa = 1, lodBias = .40f, texMip = 1, waterSeg = 48,  waterGrowth = 1.10f,  bloom = false, rivalSpray = false },   // MUY BAJA
            new Preset { renderScale = .75f, shadowDist = 30f, shadowRes = 1024, cascades = 1, msaa = 1, lodBias = .50f, texMip = 0, waterSeg = 56,  waterGrowth = 1.09f,  bloom = false, rivalSpray = false },   // BAJA
            new Preset { renderScale = .90f, shadowDist = 45f, shadowRes = 1024, cascades = 2, msaa = 1, lodBias = .80f, texMip = 0, waterSeg = 80,  waterGrowth = 1.07f,  bloom = true,  rivalSpray = true },    // MEDIA
            new Preset { renderScale = 1.00f, shadowDist = 60f, shadowRes = 2048, cascades = 3, msaa = 1, lodBias = 1.3f, texMip = 0, waterSeg = 112, waterGrowth = 1.055f, bloom = true,  rivalSpray = true },    // ALTA
            new Preset { renderScale = 1.25f, shadowDist = 90f, shadowRes = 4096, cascades = 4, msaa = 4, lodBias = 2.0f, texMip = 0, waterSeg = 160, waterGrowth = 1.045f, bloom = true,  rivalSpray = true, smaa = true },    // ULTRA: sobremuestreo, sombras lejanas, antialiasing
            new Preset { renderScale = 1.50f, shadowDist = 140f, shadowRes = 4096, cascades = 4, msaa = 4, lodBias = 3.0f, texMip = 0, waterSeg = 220, waterGrowth = 1.035f, bloom = true,  rivalSpray = true, smaa = true },   // MUY ULTRA: sobremuestreo a 1,5×, sombras muy lejanas, agua con la malla más fina
        };
        /// <summary>El nivel de calidad elegido con las opciones personalizadas de Ajustes → GRÁFICOS encima (resolución interna, sombras, brillo).</summary>
        public static Preset Current
        {
            get
            {
                var p = Presets[Quality]; int rp = RenderPctValue; if (rp > 0) p.renderScale = rp / 100f;
                if (ShadowsIdx == 1) p.shadowDist = 0f; if (BloomIdx == 1) p.bloom = false; return p;
            }
        }

        // ---------------- opciones personalizables (Ajustes) ----------------
        static int GetI(ref int? cache, string key, int def, int max) { if (cache == null) cache = Mathf.Clamp(PlayerPrefs.GetInt(key, def), 0, max); return cache.Value; }
        static void SetI(ref int? cache, string key, int v, int max) { cache = Mathf.Clamp(v, 0, max); PlayerPrefs.SetInt(key, cache.Value); PlayerPrefs.Save(); }
        static int? iRender, iShadow, iBloom, iFps, iVsync, iFov, iMode;
        /// <summary>Resolución interna: 0 AUTO (la que trae la calidad) · 50 · 75 · 100 · 125 %.</summary>
        public static readonly string[] RenderNames = { "AUTO", "50%", "75%", "100%", "125%" }; static readonly int[] renderVals = { 0, 50, 75, 100, 125 };
        public static int RenderIdx { get => GetI(ref iRender, "opt_render", 0, 4); set => SetI(ref iRender, "opt_render", value, 4); }
        public static int RenderPctValue => renderVals[RenderIdx];
        /// <summary>Sombras: 0 AUTO (según la calidad) · 1 NO.</summary>
        public static int ShadowsIdx { get => GetI(ref iShadow, "opt_shadow", 0, 1); set => SetI(ref iShadow, "opt_shadow", value, 1); }
        /// <summary>Brillo (bloom): 0 AUTO · 1 NO.</summary>
        public static int BloomIdx { get => GetI(ref iBloom, "opt_bloom", 0, 1); set => SetI(ref iBloom, "opt_bloom", value, 1); }
        /// <summary>Límite de cuadros por segundo: AUTO deja lo que decida el sistema.</summary>
        public static readonly string[] FpsNames = { "AUTO", "30", "60", "90", "120" }; static readonly int[] fpsVals = { -1, 30, 60, 90, 120 };
        public static int FpsIdx { get => GetI(ref iFps, "opt_fps", 0, 4); set { SetI(ref iFps, "opt_fps", value, 4); ApplyDisplay(false); } }
        /// <summary>Sincronización vertical (PC): 0 AUTO (como viene) · 1 NO · 2 SÍ.</summary>
        public static readonly string[] VsyncNames = { "AUTO", "NO", "SÍ" };
        public static int VsyncIdx { get => GetI(ref iVsync, "opt_vsync", 0, 2); set { SetI(ref iVsync, "opt_vsync", value, 2); ApplyDisplay(false); } }
        /// <summary>Campo de visión de la cámara: cerrado · normal · amplio (suma grados al valor de siempre).</summary>
        public static readonly string[] FovNames = { "CERRADO", "NORMAL", "AMPLIO" }; static readonly float[] fovOff = { -6f, 0f, 8f };
        public static int FovIdx { get => GetI(ref iFov, "opt_fov", 1, 2); set => SetI(ref iFov, "opt_fov", value, 2); }
        public static float FovOffset => fovOff[FovIdx];
        /// <summary>Que la pantalla del celular no se apague mientras jugás (si no tocás nada, por ejemplo con INCLINAR).</summary>
        public static bool KeepAwake { get => PlayerPrefs.GetInt("opt_awake", 1) == 1; set { PlayerPrefs.SetInt("opt_awake", value ? 1 : 0); PlayerPrefs.Save(); ApplyDisplay(false); } }

        // ---- ventana y resolución (PC) ----
        public static readonly string[] ModeNames = { "VENTANA", "SIN BORDES", "PANTALLA COMPLETA" };
        static readonly FullScreenMode[] modes = { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen };
        public static bool HasDisplayChoice => PlayerPrefs.HasKey("pant_modo");
        public static int ModeIdx { get { if (iMode == null) { int d = Screen.fullScreenMode == FullScreenMode.Windowed ? 0 : Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 2 : 1; iMode = Mathf.Clamp(PlayerPrefs.GetInt("pant_modo", d), 0, 2); } return iMode.Value; } }
        /// <summary>Resoluciones distintas que ofrece el monitor (de menor a mayor).</summary>
        public static System.Collections.Generic.List<Vector2Int> Resolutions()
        {
            var l = new System.Collections.Generic.List<Vector2Int>();
            foreach (var r in Screen.resolutions) { var v = new Vector2Int(r.width, r.height); if (v.x >= 800 && v.y >= 450 && !l.Contains(v)) l.Add(v); }
            var cur = new Vector2Int(Screen.width, Screen.height); if (l.Count == 0 || (!l.Contains(cur) && Screen.fullScreenMode == FullScreenMode.Windowed)) l.Add(cur);
            l.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y)); return l;
        }
        /// <summary>Cambia la ventana (modo y tamaño) y lo guarda para la próxima vez.</summary>
        public static void SetDisplay(int mode, int w, int h)
        {
            iMode = Mathf.Clamp(mode, 0, 2); PlayerPrefs.SetInt("pant_modo", iMode.Value); PlayerPrefs.SetInt("pant_w", w); PlayerPrefs.SetInt("pant_h", h); PlayerPrefs.Save();
            Screen.SetResolution(w, h, modes[iMode.Value]);
        }
        /// <summary>Aplica lo guardado: límite de cuadros, sincronización vertical, pantalla encendida y, al abrir el juego, el modo y tamaño de ventana que eligió el jugador.</summary>
        public static void ApplyDisplay(bool atStart = true)
        {
            Application.targetFrameRate = fpsVals[FpsIdx];
            if (VsyncIdx != 0 && !Application.isMobilePlatform) QualitySettings.vSyncCount = VsyncIdx == 2 ? 1 : 0;
            if (Application.isMobilePlatform) Screen.sleepTimeout = KeepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            if (atStart && !Application.isMobilePlatform && HasDisplayChoice && !HasCmdResolution())
            {
                int w = PlayerPrefs.GetInt("pant_w", Screen.width), h = PlayerPrefs.GetInt("pant_h", Screen.height); Screen.SetResolution(Mathf.Max(640, w), Mathf.Max(360, h), modes[ModeIdx]);
            }
        }
        static bool HasCmdResolution() { foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-screen-width" || a == "-screen-height" || a == "-screen-fullscreen") return true; return false; }

        /// <summary>Aplica la calidad: resolución interna, sombras, nitidez, detalle de los modelos, malla del agua y posprocesado.</summary>
        public static void ApplyQuality()
        {
            var p = Current;
            QualitySettings.lodBias = p.lodBias; QualitySettings.maximumLODLevel = 0; QualitySettings.globalTextureMipmapLimit = p.texMip;
            QualitySettings.shadowDistance = p.shadowDist; QualitySettings.shadows = p.shadowDist <= 0f ? ShadowQuality.Disable : p.shadowDist < 35f ? ShadowQuality.HardOnly : ShadowQuality.All;
            if (Application.isPlaying && UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)   // solo en el juego (en el editor tocaría el asset guardado)
            {
                urp.renderScale = p.renderScale; urp.shadowDistance = p.shadowDist; urp.mainLightShadowmapResolution = p.shadowRes; urp.shadowCascadeCount = p.cascades; urp.msaaSampleCount = p.msaa;
            }
            var cam = Camera.main; if (Application.isPlaying && cam != null)   // ULTRA y MUY ULTRA suavizan los bordes (SMAA); el resto no gasta en eso
            {
                var ac = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (ac != null) ac.antialiasing = p.smaa ? UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing : UnityEngine.Rendering.Universal.AntialiasingMode.None;
            }
            var sun = TimeOfDay.Instance != null ? TimeOfDay.Instance.sun : null; if (Application.isPlaying && sun != null) sun.shadows = p.shadowDist <= 0f ? LightShadows.None : LightShadows.Soft;
            if (WaterSurface.Instance != null) WaterSurface.Instance.Rebuild(Quality);
            TimeOfDay.Instance?.OnQualityChanged();
        }
    }
}
