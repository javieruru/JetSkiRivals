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
        public static Preset Current => Presets[Quality];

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
