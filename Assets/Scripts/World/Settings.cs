using UnityEngine;

namespace JetSkiRivals.World
{
    /// <summary>Ajustes guardados del jugador (calidad gráfica, ping en pantalla, hora del día para el modo solo).</summary>
    public static class Settings
    {
        public static readonly string[] QualityNames = { "Baja", "Media", "Alta" };
        public static readonly string[] TodNames = { "Mañana", "Día", "Atardecer", "Noche" };
        static int? quality, tod; static bool? ping; public static int? TodOverride;   // solo pruebas (-tod N): no se guarda
        public static int Quality { get { if (quality == null) quality = PlayerPrefs.GetInt("calidad", Application.isMobilePlatform ? 0 : 2); return quality.Value; } set { quality = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("calidad", quality.Value); PlayerPrefs.Save(); } }
        public static int Tod { get { if (TodOverride.HasValue) return TodOverride.Value; if (tod == null) tod = PlayerPrefs.GetInt("hora", 2); return tod.Value; } set { tod = Mathf.Clamp(value, 0, 3); PlayerPrefs.SetInt("hora", tod.Value); PlayerPrefs.Save(); } }
        public static bool ShowPing { get { if (ping == null) ping = PlayerPrefs.GetInt("ping", 1) == 1; return ping.Value; } set { ping = value; PlayerPrefs.SetInt("ping", value ? 1 : 0); PlayerPrefs.Save(); } }

        /// <summary>Aplica la calidad: sombras, nitidez, nivel de detalle de los modelos, malla del agua y posprocesado.</summary>
        public static void ApplyQuality()
        {
            int q = Quality;
            QualitySettings.lodBias = q == 0 ? 0.45f : q == 1 ? 0.8f : 1.5f; QualitySettings.shadowDistance = q == 0 ? 30f : q == 1 ? 45f : 70f;
            QualitySettings.shadows = q == 0 ? ShadowQuality.HardOnly : ShadowQuality.All; QualitySettings.maximumLODLevel = 0;
            if (WaterSurface.Instance != null) WaterSurface.Instance.Rebuild(q);
            TimeOfDay.Instance?.OnQualityChanged();
        }
    }
}
