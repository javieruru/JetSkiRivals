using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using JetSkiRivals.Net;

namespace JetSkiRivals.World
{
    /// <summary>Hora del día: Mañana, Día, Atardecer, Noche. Mezcla suavemente luz, cielo, nubes, estrellas, agua, niebla, olas, posprocesado y luces nocturnas.
    /// En LAN manda el anfitrión (RoomState.TimeOfDay); en solitario, el ajuste guardado.</summary>
    public class TimeOfDay : MonoBehaviour
    {
        public static TimeOfDay Instance;
        public static float Night;            // 0 día .. 1 noche (para luces de las motos)

        [Serializable]
        public struct Preset
        {
            public float lightElev, lightAzim, sunElev, sunAzim, moonElev, moonAzim, moon;
            public Color lightColor; public float lightIntensity;
            public Color skyTop, skyHorizon, skyBottom, sunColor, ambSky, ambEq, ambGround, cloudLight, cloudDark, waterDeep, waterShallow;
            public float sunGlow, cloudCover, stars, fog, waveAmp, bloom, exposure, lamps, saturation;

            public static Preset Lerp(Preset a, Preset b, float t)
            {
                Preset r = default; float L(float x, float y) => Mathf.Lerp(x, y, t); Color C(Color x, Color y) => Color.Lerp(x, y, t);
                r.lightElev = L(a.lightElev, b.lightElev); r.lightAzim = Mathf.LerpAngle(a.lightAzim, b.lightAzim, t); r.sunElev = L(a.sunElev, b.sunElev); r.sunAzim = Mathf.LerpAngle(a.sunAzim, b.sunAzim, t);
                r.moonElev = L(a.moonElev, b.moonElev); r.moonAzim = Mathf.LerpAngle(a.moonAzim, b.moonAzim, t); r.moon = L(a.moon, b.moon);
                r.lightColor = C(a.lightColor, b.lightColor); r.lightIntensity = L(a.lightIntensity, b.lightIntensity);
                r.skyTop = C(a.skyTop, b.skyTop); r.skyHorizon = C(a.skyHorizon, b.skyHorizon); r.skyBottom = C(a.skyBottom, b.skyBottom); r.sunColor = C(a.sunColor, b.sunColor);
                r.ambSky = C(a.ambSky, b.ambSky); r.ambEq = C(a.ambEq, b.ambEq); r.ambGround = C(a.ambGround, b.ambGround); r.cloudLight = C(a.cloudLight, b.cloudLight); r.cloudDark = C(a.cloudDark, b.cloudDark);
                r.waterDeep = C(a.waterDeep, b.waterDeep); r.waterShallow = C(a.waterShallow, b.waterShallow);
                r.sunGlow = L(a.sunGlow, b.sunGlow); r.cloudCover = L(a.cloudCover, b.cloudCover); r.stars = L(a.stars, b.stars); r.fog = L(a.fog, b.fog); r.waveAmp = L(a.waveAmp, b.waveAmp);
                r.bloom = L(a.bloom, b.bloom); r.exposure = L(a.exposure, b.exposure); r.lamps = L(a.lamps, b.lamps); r.saturation = L(a.saturation, b.saturation); return r;
            }
        }

        static Color Hex(float r, float g, float b) => new Color(r, g, b);
        public static readonly Preset[] Presets =
        {
            // 0 · MAÑANA: sol bajo y cálido, cielo rosado-celeste
            new Preset { lightElev = 14, lightAzim = 80, sunElev = 14, sunAzim = 80, moonElev = -30, moonAzim = 260, moon = 0, lightColor = Hex(1f, .78f, .55f), lightIntensity = 1.1f,
                skyTop = Hex(.18f, .42f, .92f), skyHorizon = Hex(1f, .78f, .58f), skyBottom = Hex(.45f, .55f, .65f), sunColor = Hex(1f, .75f, .45f), ambSky = Hex(.45f, .55f, .75f), ambEq = Hex(.75f, .65f, .6f), ambGround = Hex(.2f, .3f, .35f),
                cloudLight = Hex(1f, .85f, .75f), cloudDark = Hex(.55f, .5f, .62f), waterDeep = Hex(.01f, .28f, .42f), waterShallow = Hex(.12f, .62f, .68f),
                sunGlow = 1f, cloudCover = .3f, stars = 0, fog = .0011f, waveAmp = .85f, bloom = .35f, exposure = 0f, lamps = 0, saturation = 12 },
            // 1 · DÍA
            new Preset { lightElev = 58, lightAzim = 40, sunElev = 58, sunAzim = 40, moonElev = -30, moonAzim = 220, moon = 0, lightColor = Hex(1f, .96f, .88f), lightIntensity = 1.3f,
                skyTop = Hex(.10f, .38f, .88f), skyHorizon = Hex(.66f, .82f, .97f), skyBottom = Hex(.35f, .5f, .62f), sunColor = Hex(1f, .95f, .8f), ambSky = Hex(.55f, .68f, .9f), ambEq = Hex(.7f, .75f, .8f), ambGround = Hex(.25f, .35f, .4f),
                cloudLight = Hex(1f, 1f, 1f), cloudDark = Hex(.62f, .68f, .78f), waterDeep = Hex(0f, .27f, .42f), waterShallow = Hex(.08f, .62f, .7f),
                sunGlow = .7f, cloudCover = .5f, stars = 0, fog = .0009f, waveAmp = .8f, bloom = .25f, exposure = 0f, lamps = 0, saturation = 15 },
            // 2 · ATARDECER: sol naranja casi en el horizonte
            new Preset { lightElev = 5, lightAzim = 255, sunElev = 5, sunAzim = 255, moonElev = -30, moonAzim = 75, moon = 0, lightColor = Hex(1f, .5f, .2f), lightIntensity = 1.15f,
                skyTop = Hex(.16f, .18f, .42f), skyHorizon = Hex(1f, .42f, .12f), skyBottom = Hex(.28f, .15f, .22f), sunColor = Hex(1f, .55f, .2f), ambSky = Hex(.35f, .3f, .5f), ambEq = Hex(.8f, .45f, .3f), ambGround = Hex(.15f, .12f, .15f),
                cloudLight = Hex(1f, .55f, .3f), cloudDark = Hex(.35f, .2f, .4f), waterDeep = Hex(.03f, .08f, .2f), waterShallow = Hex(.45f, .3f, .32f),
                sunGlow = 1.6f, cloudCover = .55f, stars = 0, fog = .0014f, waveAmp = .9f, bloom = .6f, exposure = .1f, lamps = .25f, saturation = 18 },
            // 3 · NOCHE: luna, estrellas, boyas y puertas encendidas
            new Preset { lightElev = 38, lightAzim = 200, sunElev = -35, sunAzim = 255, moonElev = 38, moonAzim = 200, moon = 1, lightColor = Hex(.45f, .55f, .95f), lightIntensity = .35f,
                skyTop = Hex(.005f, .012f, .05f), skyHorizon = Hex(.04f, .07f, .17f), skyBottom = Hex(.01f, .02f, .05f), sunColor = Hex(.1f, .1f, .1f), ambSky = Hex(.05f, .08f, .18f), ambEq = Hex(.06f, .09f, .17f), ambGround = Hex(.02f, .03f, .05f),
                cloudLight = Hex(.12f, .15f, .28f), cloudDark = Hex(.03f, .04f, .08f), waterDeep = Hex(.004f, .03f, .08f), waterShallow = Hex(.03f, .12f, .21f),
                sunGlow = 0f, cloudCover = .35f, stars = 1f, fog = .0012f, waveAmp = .7f, bloom = .9f, exposure = .35f, lamps = 1f, saturation = 5 }
        };

        public Light sun; public Material water, sky; public Volume post; public ReflectionProbe probe; public Material[] lampMaterials; public Color[] lampColors;
        int current = -1, target = -1; Preset from, to; float blend = 1; Preset live; Bloom bloom; ColorAdjustments adj; float probeAt;

        void Awake() { Instance = this; }
        void Start()
        {
            if (post != null) { post.profile.TryGet(out bloom); post.profile.TryGet(out adj); }
            Settings.ApplyQuality(); int first = WantedIndex(); SetImmediate(first);
        }

        int WantedIndex() { var rs = RoomState.Instance; return rs != null && rs.IsSpawned ? Mathf.Clamp(rs.TimeOfDay.Value, 0, 3) : Settings.Tod; }

        public void SetImmediate(int i) { current = target = i; live = Presets[i]; blend = 1; Apply(live); probeAt = Application.isPlaying ? Time.time + .15f : 0; }
        public void OnQualityChanged() { if (bloom != null) bloom.active = Settings.Current.bloom; }

        void Update()
        {
            int want = WantedIndex();
            if (want != target) { from = live; to = Presets[want]; target = want; blend = 0; }
            if (blend < 1) { blend = Mathf.Min(1, blend + Time.unscaledDeltaTime / 2.4f); live = Preset.Lerp(from, to, Mathf.SmoothStep(0, 1, blend)); if (blend >= 1) current = target; probeAt = Time.time + .1f; }
            Apply(live);
            if (probe != null && probeAt > 0 && Time.time >= probeAt) { probeAt = 0; probe.RenderProbe(); }
        }

        static Vector3 Dir(float elev, float azim) { float e = elev * Mathf.Deg2Rad, a = azim * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a)); }

        void Apply(Preset p)
        {
            Vector3 ld = Dir(p.lightElev, p.lightAzim), sd = Dir(p.sunElev, p.sunAzim), md = Dir(p.moonElev, p.moonAzim);
            if (sun != null) { sun.transform.rotation = Quaternion.LookRotation(-ld); sun.color = p.lightColor; sun.intensity = p.lightIntensity; }
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = p.ambSky; RenderSettings.ambientEquatorColor = p.ambEq; RenderSettings.ambientGroundColor = p.ambGround;
            RenderSettings.fog = false;   // la niebla la calcula el shader del agua; los modelos no la necesitan
            Shader.SetGlobalVector("_JSRSkyTop", p.skyTop); Shader.SetGlobalVector("_JSRSkyHorizon", p.skyHorizon); Shader.SetGlobalVector("_JSRSkyBottom", p.skyBottom);
            Shader.SetGlobalVector("_JSRSunDir", new Vector4(sd.x, sd.y, sd.z, p.sunGlow)); Shader.SetGlobalVector("_JSRSunColor", p.sunColor);
            Shader.SetGlobalVector("_JSRMoonDir", new Vector4(md.x, md.y, md.z, p.moon)); Shader.SetGlobalVector("_JSRLightDir", new Vector4(ld.x, ld.y, ld.z, 0));
            Shader.SetGlobalVector("_JSRLightColor", p.lightColor * p.lightIntensity); Shader.SetGlobalVector("_JSRCloudLight", p.cloudLight); Shader.SetGlobalVector("_JSRCloudDark", p.cloudDark);
            Shader.SetGlobalFloat("_JSRCloudCover", p.cloudCover); Shader.SetGlobalFloat("_JSRStars", p.stars); Shader.SetGlobalFloat("_JSRWaveAmp", p.waveAmp); Shader.SetGlobalFloat("_JSRFog", p.fog); Shader.SetGlobalFloat("_JSRNight", p.moon);
            WaveField.Amp = p.waveAmp; Night = p.lamps;
            if (water != null) { water.SetColor("_Deep", p.waterDeep); water.SetColor("_Shallow", p.waterShallow); }
            if (bloom != null) { bloom.intensity.value = p.bloom; }
            if (adj != null) { adj.postExposure.value = p.exposure; adj.saturation.value = p.saturation; }
            if (lampMaterials != null) for (int i = 0; i < lampMaterials.Length; i++) if (lampMaterials[i] != null) { lampMaterials[i].EnableKeyword("_EMISSION"); lampMaterials[i].SetColor("_EmissionColor", (lampColors != null && i < lampColors.Length ? lampColors[i] : Color.white) * (p.lamps * 3.2f + 0.02f)); }
        }
    }
}
