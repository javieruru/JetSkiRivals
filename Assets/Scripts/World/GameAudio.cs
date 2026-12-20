using UnityEngine;

namespace JetSkiRivals.World
{
    /// <summary>Sonido sintetizado por código (sin archivos externos ni licencias): motor, chorro de agua, turbo, oleaje, clics y avisos de carrera.</summary>
    public static class GameAudio
    {
        const int SR = 22050;
        static AudioClip engine, rush, whoosh, click, beepLo, beepHi, chime, tick, waves, hover, coin, deny, pop, whine, roar, backfire, splash; static AudioSource ui, amb; static GameObject host;

        public static bool Enabled { get => PlayerPrefs.GetInt("sonido", 1) == 1; set { PlayerPrefs.SetInt("sonido", value ? 1 : 0); AudioListener.volume = value ? MasterVolume : 0f; } }
        /// <summary>Volumen general (0 a 1), Ajustes → SONIDO. Vale para efectos y música.</summary>
        public static float MasterVolume { get => Mathf.Clamp01(PlayerPrefs.GetFloat("volgen", 1f)); set { PlayerPrefs.SetFloat("volgen", Mathf.Clamp01(value)); if (Enabled) AudioListener.volume = Mathf.Clamp01(value); } }

        static AudioClip Make(string name, float secs, System.Func<float, int, float> f, int rate = SR)
        {
            int n = Mathf.RoundToInt(secs * rate); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)rate, i), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c;
        }
        static float Hash(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u; x = (x >> 22) ^ x; return x / 2147483648f - 1f; }

        public static AudioClip Engine => engine != null ? engine : engine = Make("motor", 1f, (t, i) =>
        {
            const float f0 = 58f; float s = 0; float[] a = { 1f, .62f, .5f, .34f, .26f, .18f, .12f, .09f }; for (int k = 1; k <= 8; k++) s += a[k - 1] * Mathf.Sin(2 * Mathf.PI * k * f0 * t + k * 1.3f);
            float am = 1f + .38f * Mathf.Sin(2 * Mathf.PI * 29f * t); float hiss = (Mathf.Sin(2 * Mathf.PI * 2311f * t) + Mathf.Sin(2 * Mathf.PI * 3407f * t + 1f) + Mathf.Sin(2 * Mathf.PI * 4799f * t + 2f)) * .05f;
            return (s * .22f) * am + hiss;
        });

        public static AudioClip Rush { get { if (rush != null) return rush; float lp = 0; int n = SR * 2, fade = SR / 8; var raw = new float[n]; for (int i = 0; i < n; i++) { lp += (Hash(i * 7 + 3) - lp) * .18f; raw[i] = lp * 1.6f; }
                for (int i = 0; i < fade; i++) { float k = i / (float)fade; raw[i] = Mathf.Lerp(raw[n - fade + i], raw[i], k); }   // empalme sin corte
                var c = AudioClip.Create("agua", n - fade, 1, SR, false); var d = new float[n - fade]; System.Array.Copy(raw, d, n - fade); c.SetData(d, 0); return rush = c; } }

        public static AudioClip Whoosh => whoosh != null ? whoosh : whoosh = Make("turbo", 1.3f, (t, i) =>
        {
            float env = Mathf.Min(1f, t / .08f) * Mathf.Exp(-t * 2.6f); float lp = 0; float a = Mathf.Lerp(.03f, .45f, Mathf.Min(1f, t / .5f));
            lp = Hash(i) * a + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(120f, 420f, Mathf.Min(1f, t / .6f)) * t) * .35f; return lp * env * .9f;
        });
        public static AudioClip Click => click != null ? click : click = Make("clic", .06f, (t, i) => Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(900f, 600f, t / .06f) * t) * Mathf.Exp(-t * 60f) * .6f);
        public static AudioClip BeepLo => beepLo != null ? beepLo : beepLo = Make("pip", .2f, (t, i) => Mathf.Sin(2 * Mathf.PI * 520f * t) * Mathf.Min(1f, t / .01f) * Mathf.Exp(-t * 9f) * .7f);
        public static AudioClip BeepHi => beepHi != null ? beepHi : beepHi = Make("ya", .5f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 880f * t) + .5f * Mathf.Sin(2 * Mathf.PI * 1320f * t)) * Mathf.Min(1f, t / .01f) * Mathf.Exp(-t * 4.5f) * .5f);
        public static AudioClip Chime => chime != null ? chime : chime = Make("meta", .9f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 784f * t) + Mathf.Sin(2 * Mathf.PI * 1175f * Mathf.Max(0, t - .12f)) * (t > .12f ? 1 : 0) + .6f * Mathf.Sin(2 * Mathf.PI * 1568f * Mathf.Max(0, t - .24f)) * (t > .24f ? 1 : 0)) * Mathf.Exp(-t * 4f) * .35f);
        public static AudioClip Tick => tick != null ? tick : tick = Make("vuelta", .18f, (t, i) => Mathf.Sin(2 * Mathf.PI * 1040f * t) * Mathf.Exp(-t * 22f) * .5f);
        public static AudioClip Waves { get { if (waves != null) return waves; const int R = 11025; int n = R * 8; var d = new float[n]; float lp = 0; for (int i = 0; i < n; i++) { float t = i / (float)R; lp += (Hash(i * 13 + 5) - lp) * .06f; float swell = .45f + .55f * (.5f + .5f * Mathf.Sin(2 * Mathf.PI * t / 8f)); d[i] = lp * 2.2f * swell; }
                int fade = R / 4; for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[i] = Mathf.Lerp(d[n - fade + i], d[i], k); } var c = AudioClip.Create("oleaje", n - fade, 1, R, false); var o = new float[n - fade]; System.Array.Copy(d, o, n - fade); c.SetData(o, 0); return waves = c; } }


        public static AudioClip Hover => hover != null ? hover : hover = Make("hover", .06f, (t, i) => (Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(1500f, 2100f, t / .06f) * t) + .35f * Mathf.Sin(2 * Mathf.PI * 3200f * t)) * Mathf.Min(1f, t / .003f) * Mathf.Exp(-t * 52f) * .30f);
        public static AudioClip Coin => coin != null ? coin : coin = Make("monedas", .6f, (t, i) => { float a = Mathf.Sin(2 * Mathf.PI * 1319f * t) * Mathf.Exp(-t * 9f); float t2 = Mathf.Max(0, t - .09f); float b = t > .09f ? (Mathf.Sin(2 * Mathf.PI * 1760f * t2) + .3f * Mathf.Sin(2 * Mathf.PI * 3520f * t2)) * Mathf.Exp(-t2 * 7f) : 0f; return (a + b) * .38f; });
        public static AudioClip Deny => deny != null ? deny : deny = Make("error", .28f, (t, i) => (Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 150f * t)) + Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 142f * t))) * .5f * Mathf.Exp(-t * 11f) * Mathf.Min(1f, t / .004f) * .32f);
        public static AudioClip Pop => pop != null ? pop : pop = Make("pop", .09f, (t, i) => Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(520f, 940f, t / .09f) * t) * Mathf.Exp(-t * 30f) * Mathf.Min(1f, t / .004f) * .55f);
        public static AudioClip Whine => whine != null ? whine : whine = Make("turbina", 1f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 1200f * t) * .5f + Mathf.Sin(2 * Mathf.PI * 1800f * t + 1f) * .3f + Mathf.Sin(2 * Mathf.PI * 2400f * t + 2f) * .14f) * (1f + .28f * Mathf.Sin(2 * Mathf.PI * 63f * t)) * .4f);
        public static AudioClip Roar { get { if (roar != null) return roar; float lp = 0; int n = SR * 2, fade = SR / 8; var raw = new float[n]; for (int i = 0; i < n; i++) { float t = i / (float)SR; lp += (Hash(i * 5 + 1) - lp) * .13f; raw[i] = (lp * 1.5f + Mathf.Sin(2 * Mathf.PI * 92f * t) * .20f * (1f + .5f * Mathf.Sin(2 * Mathf.PI * 22f * t)) + Mathf.Sin(2 * Mathf.PI * 138f * t) * .10f) * .8f; }
                for (int i = 0; i < fade; i++) { float k = i / (float)fade; raw[i] = Mathf.Lerp(raw[n - fade + i], raw[i], k); }
                var c = AudioClip.Create("rugido", n - fade, 1, SR, false); var d = new float[n - fade]; System.Array.Copy(raw, d, n - fade); c.SetData(d, 0); return roar = c; } }
        public static AudioClip Backfire => backfire != null ? backfire : backfire = Make("petardeo", .22f, (t, i) => { float v = Hash(i * 3 + 9) * Mathf.Exp(-t * 26f) * .75f + Mathf.Sin(2 * Mathf.PI * 82f * t) * Mathf.Exp(-t * 28f) * .7f; float t2 = Mathf.Max(0, t - .085f); if (t > .085f) v += Hash(i * 3 + 91) * Mathf.Exp(-t2 * 40f) * .5f; return v * .7f; });
        public static AudioClip Splash { get { if (splash != null) return splash; float lp = 0, lp2 = 0; return splash = Make("chapoteo", .75f, (t, i) => { lp += (Hash(i * 9 + 4) - lp) * .22f; lp2 += (lp - lp2) * .3f; return (lp * .9f + lp2 * 1.6f) * Mathf.Min(1f, t / .006f) * Mathf.Exp(-t * 6.5f) * 1.1f + Mathf.Sin(2 * Mathf.PI * 62f * t) * Mathf.Exp(-t * 14f) * .35f; }); } }

        // ---- modo power-ups ----
        static AudioClip pickup, launch, shieldOn, shieldHit, boom, storm;
        /// <summary>Caja de objetos: arpegio ascendente.</summary>
        public static AudioClip Pickup => pickup != null ? pickup : pickup = Make("caja", .5f, (t, i) => { float s = 0; float[] f = { 659f, 880f, 1175f, 1568f }; for (int k = 0; k < 4; k++) { float tt = t - k * .07f; if (tt > 0) s += (Mathf.Sin(2 * Mathf.PI * f[k] * tt) + .3f * Mathf.Sin(2 * Mathf.PI * f[k] * 2f * tt)) * Mathf.Exp(-tt * 8f); } return s * .24f; });
        /// <summary>Lanzamiento del torpedo: soplido que baja de tono.</summary>
        public static AudioClip Launch { get { if (launch != null) return launch; float lp = 0; return launch = Make("torpedo", .6f, (t, i) => { lp += (Hash(i * 5 + 8) - lp) * Mathf.Lerp(.35f, .08f, t / .6f); float ph = 2 * Mathf.PI * (880f * t - 640f * t * t); float env = Mathf.Min(1f, t / .01f) * Mathf.Exp(-t * 4.2f); return (lp * 1.3f + Mathf.Sin(ph) * .35f) * env * .8f; }); } }
        /// <summary>Escudo activado: destello que sube.</summary>
        public static AudioClip ShieldOn => shieldOn != null ? shieldOn : shieldOn = Make("escudo", .6f, (t, i) => { float f = Mathf.Lerp(520f, 1400f, Mathf.Min(1f, t / .35f)); float env = Mathf.Min(1f, t / .02f) * Mathf.Exp(-Mathf.Max(0, t - .2f) * 6f); return (Mathf.Sin(2 * Mathf.PI * f * t) + .5f * Mathf.Sin(2 * Mathf.PI * f * 1.5f * t) + .25f * Mathf.Sin(2 * Mathf.PI * f * 2.01f * t)) * (1f + .35f * Mathf.Sin(2 * Mathf.PI * 22f * t)) * env * .22f; });
        /// <summary>El escudo aguanta un golpe: vidrio que se rompe.</summary>
        public static AudioClip ShieldHit { get { if (shieldHit != null) return shieldHit; float lp = 0; return shieldHit = Make("escudoroto", .5f, (t, i) => { lp += (Hash(i * 3 + 2) - lp) * .6f; float s = 0; float[] f = { 1760f, 2349f, 3136f, 4186f }; for (int k = 0; k < 4; k++) s += Mathf.Sin(2 * Mathf.PI * f[k] * t + k) * Mathf.Exp(-t * (14f + k * 6f)); return (s * .22f + (Hash(i * 7 + 1) - lp) * Mathf.Exp(-t * 22f) * .5f) * Mathf.Min(1f, t / .002f); }); } }
        /// <summary>Explosión de torpedo o barril.</summary>
        public static AudioClip Boom { get { if (boom != null) return boom; float lp = 0, lp2 = 0; return boom = Make("explosion", .95f, (t, i) => { lp += (Hash(i * 13 + 7) - lp) * .12f; lp2 += (lp - lp2) * .25f; float thump = Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(95f, 38f, Mathf.Min(1f, t / .4f)) * t) * Mathf.Exp(-t * 5.5f); return (lp2 * 2.4f * Mathf.Exp(-t * 4.2f) + thump * .8f + lp * .5f * Mathf.Exp(-t * 14f)) * Mathf.Min(1f, t / .003f) * .85f; }); } }
        /// <summary>Oleada: rugido grave que sube y baja.</summary>
        public static AudioClip Storm { get { if (storm != null) return storm; float lp = 0; return storm = Make("oleada", 1.1f, (t, i) => { lp += (Hash(i * 17 + 3) - lp) * .05f; float swell = Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 1.1f)); float tone = Mathf.Sin(2 * Mathf.PI * (70f + 40f * swell) * t) * .35f; return (lp * 3.2f + tone) * swell * .8f; }); } }

        public class AudioDriver : MonoBehaviour { void Update() { GameMusic.Tick(gameObject); } }
        static float lastHoverAt;
        public static void PlayHover() { if (!Application.isPlaying || Application.isMobilePlatform || Time.unscaledTime - lastHoverAt < .05f) return; lastHoverAt = Time.unscaledTime; Play(Hover, .7f, Random.Range(.97f, 1.05f)); }
        static AudioClip boost, jump;
        /// <summary>Plataforma de impulso: barrido ascendente con soplido.</summary>
        public static AudioClip Boost { get { if (boost != null) return boost; float lp = 0; return boost = Make("impulso", .8f, (t, i) => { lp += (Hash(i * 11 + 2) - lp) * .12f; float ph = 2 * Mathf.PI * (240f * t + 775f * t * t); float env = Mathf.Min(1f, t / .04f) * Mathf.Exp(-Mathf.Max(0, t - .25f) * 4.5f); return (Mathf.Sin(ph) * .34f + Mathf.Sin(ph * 2f) * .1f + lp * 1.1f) * env * .8f; }); } }
        /// <summary>Despegue de rampa: «uiiip» corto que sube.</summary>
        public static AudioClip Jump { get { if (jump != null) return jump; float lp = 0; return jump = Make("salto", .42f, (t, i) => { lp += (Hash(i * 7 + 6) - lp) * .2f; float ph = 2 * Mathf.PI * (190f * t + 420f * t * t); float env = Mathf.Min(1f, t / .02f) * Mathf.Exp(-t * 5.5f); return (Mathf.Sin(ph) * .42f + lp * .5f) * env; }); } }
        public static void PlayBoost() { if (Application.isPlaying) Play(Boost, .9f); }
        public static void PlayJump() { if (Application.isPlaying) Play(Jump, .8f); }
        public static void PlayCoin() { if (Application.isPlaying) Play(Coin, .9f); }
        public static void PlayDeny() { if (Application.isPlaying) Play(Deny, .9f); }
        public static void PlayPop() { if (Application.isPlaying) Play(Pop, .8f); }

        public static void Init()
        {
            if (host != null) return; host = new GameObject("Sonido"); Object.DontDestroyOnLoad(host); AudioListener.volume = Enabled ? MasterVolume : 0f;
            ui = host.AddComponent<AudioSource>(); ui.playOnAwake = false; ui.spatialBlend = 0; amb = host.AddComponent<AudioSource>(); amb.clip = Waves; amb.loop = true; amb.volume = .3f; amb.spatialBlend = 0; amb.Play(); host.AddComponent<AudioDriver>();
        }
        public static void Play(AudioClip c, float vol = 1f, float pitch = 1f) { Init(); ui.pitch = pitch; ui.PlayOneShot(c, vol); }
        public static void PlayClick() { if (Application.isPlaying) Play(Click, .8f); }
        public static void SetAmbient(float v) { Init(); amb.volume = Mathf.MoveTowards(amb.volume, v, Time.unscaledDeltaTime * .5f); }
    }
}
