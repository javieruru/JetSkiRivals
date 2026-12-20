using UnityEngine;

namespace JetSkiRivals.World
{
    /// <summary>Ajustes guardados del jugador (calidad gráfica, ping en pantalla, hora del día para el modo solo).</summary>
    public static class Settings
    {
        public static readonly string[] QualityNames = { "PATATA", "MUY BAJA", "BAJA", "MEDIA", "ALTA", "ULTRA" };
        public static readonly string[] TodNames = { "Mañana", "Día", "Atardecer", "Noche" };
        static int? quality, tod; static bool? ping; public static int? TodOverride;   // solo pruebas (-tod N): no se guarda
        /// <summary>0 PATATA · 1 MUY BAJA · 2 BAJA · 3 MEDIA · 4 ALTA · 5 ULTRA. Se guarda en «calidad6»; si solo existe la «calidad» vieja (Baja/Media/Alta) se traduce.</summary>
        public static int Quality
        {
            get
            {
                if (quality == null)
                {
                    int def = Application.isMobilePlatform ? 2 : 4;
                    if (PlayerPrefs.HasKey("calidad6")) quality = PlayerPrefs.GetInt("calidad6", def);
                    else if (PlayerPrefs.HasKey("calidad")) quality = new[] { 2, 3, 4 }[Mathf.Clamp(PlayerPrefs.GetInt("calidad"), 0, 2)];
                    else quality = def;
                    quality = Mathf.Clamp(quality.Value, 0, QualityNames.Length - 1);
                }
                return quality.Value;
            }
            set { quality = Mathf.Clamp(value, 0, QualityNames.Length - 1); PlayerPrefs.SetInt("calidad6", quality.Value); PlayerPrefs.Save(); }
        }
        public static int Tod { get { if (TodOverride.HasValue) return TodOverride.Value; if (tod == null) tod = PlayerPrefs.GetInt("hora", 2); return tod.Value; } set { tod = Mathf.Clamp(value, 0, 3); PlayerPrefs.SetInt("hora", tod.Value); PlayerPrefs.Save(); } }
        public static bool ShowPing { get { if (ping == null) ping = PlayerPrefs.GetInt("ping", 1) == 1; return ping.Value; } set { ping = value; PlayerPrefs.SetInt("ping", value ? 1 : 0); PlayerPrefs.Save(); } }

        /// <summary>Un nivel de calidad: resolución interna, sombras, detalle de modelos y texturas, malla del agua, brillo (bloom) y espuma de los rivales.</summary>
        public struct Preset { public float renderScale, shadowDist, lodBias; public int shadowRes, cascades, msaa, texMip, waterSeg; public float waterGrowth; public bool bloom, rivalSpray; }
        public static readonly Preset[] Presets =
        {
            new Preset { renderScale = .50f, shadowDist = 0f,  shadowRes = 256,  cascades = 1, msaa = 1, lodBias = .30f, texMip = 2, waterSeg = 36,  waterGrowth = 1.13f,  bloom = false, rivalSpray = false },   // PATATA: sin sombras, imagen a media resolución, texturas a cuarto
            new Preset { renderScale = .60f, shadowDist = 14f, shadowRes = 512,  cascades = 1, msaa = 1, lodBias = .40f, texMip = 1, waterSeg = 48,  waterGrowth = 1.10f,  bloom = false, rivalSpray = false },   // MUY BAJA
            new Preset { renderScale = .75f, shadowDist = 30f, shadowRes = 1024, cascades = 1, msaa = 1, lodBias = .50f, texMip = 0, waterSeg = 56,  waterGrowth = 1.09f,  bloom = false, rivalSpray = false },   // BAJA
            new Preset { renderScale = .90f, shadowDist = 45f, shadowRes = 1024, cascades = 2, msaa = 1, lodBias = .80f, texMip = 0, waterSeg = 80,  waterGrowth = 1.07f,  bloom = true,  rivalSpray = true },    // MEDIA
            new Preset { renderScale = 1.00f, shadowDist = 60f, shadowRes = 2048, cascades = 3, msaa = 1, lodBias = 1.3f, texMip = 0, waterSeg = 112, waterGrowth = 1.055f, bloom = true,  rivalSpray = true },    // ALTA
            new Preset { renderScale = 1.25f, shadowDist = 90f, shadowRes = 4096, cascades = 4, msaa = 4, lodBias = 2.0f, texMip = 0, waterSeg = 160, waterGrowth = 1.045f, bloom = true,  rivalSpray = true },    // ULTRA: sobremuestreo, sombras lejanas, antialiasing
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
            var cam = Camera.main; if (Application.isPlaying && cam != null)   // ULTRA suaviza los bordes (SMAA); el resto no gasta en eso
            {
                var ac = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (ac != null) ac.antialiasing = Quality >= 5 ? UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing : UnityEngine.Rendering.Universal.AntialiasingMode.None;
            }
            var sun = TimeOfDay.Instance != null ? TimeOfDay.Instance.sun : null; if (Application.isPlaying && sun != null) sun.shadows = p.shadowDist <= 0f ? LightShadows.None : LightShadows.Soft;
            if (WaterSurface.Instance != null) WaterSurface.Instance.Rebuild(Quality);
            TimeOfDay.Instance?.OnQualityChanged();
        }
    }
}
