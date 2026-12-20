using System.Threading.Tasks;
using UnityEngine;

namespace JetSkiRivals.World
{
    /// <summary>Música original generada por código (sin archivos ni licencias): tres temas que se sintetizan una sola vez en un hilo aparte y se mezclan con fundido.
    /// Menú (tropical relajado) · Carrera de día (house luminoso) · Carrera de atardecer/noche (synthwave).</summary>
    public static class GameMusic
    {
        public enum Track { None = -1, Menu = 0, Dia = 1, Noche = 2 }
        public const int SR = 22050;
        static readonly float[] Gain = { 0f, .22f, .40f, .65f };
        static readonly float[][] pcm = new float[3][]; static readonly AudioClip[] clip = new AudioClip[3]; static readonly Task[] job = new Task[3]; static readonly AudioSource[] src = new AudioSource[3];
        static Track want = Track.None; static float duck = 1f; static GameObject host;

        public static int Level { get => Mathf.Clamp(PlayerPrefs.GetInt("musica", 2), 0, 3); set { PlayerPrefs.SetInt("musica", Mathf.Clamp(value, 0, 3)); } }
        public static string Status(int i) => job[i] == null ? "sin generar" : job[i].IsFaulted ? "ERROR" : job[i].IsCompleted ? "lista" : "generando";

        public static void Play(Track t, float duckLevel = 1f)
        {
            want = t; duck = duckLevel; if (t == Track.None) return;
            int i = (int)t; if (job[i] == null) { int k = i; job[i] = Task.Run(() => { try { pcm[k] = Render(k); } catch (System.Exception e) { Debug.LogError("Música " + k + ": " + e); throw; } }); }
        }

        /// <summary>Se llama cada cuadro desde el controlador de sonido.</summary>
        public static void Tick(GameObject h)
        {
            host = h; float master = Gain[Level] * duck * (GameAudio.Enabled ? 1f : 0f);
            for (int i = 0; i < 3; i++)
            {
                if (clip[i] == null && job[i] != null && job[i].IsCompleted && pcm[i] != null)
                {
                    var c = AudioClip.Create("musica" + i, pcm[i].Length / 2, 2, SR, false); c.SetData(pcm[i], 0); clip[i] = c; pcm[i] = null;
                    var s = host.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; src[i] = s;
                }
                var a = src[i]; if (a == null) continue;
                float target = want == (Track)i ? master : 0f; a.volume = Mathf.MoveTowards(a.volume, target, Time.unscaledDeltaTime * (target > a.volume ? .55f : .7f) * Mathf.Max(.35f, Gain[3]));
                if (a.volume > .001f) { if (!a.isPlaying) a.Play(); } else if (a.isPlaying) a.Stop();
            }
        }

        // =================================================================== síntesis ===================================================================
        sealed class Mix { public float[] L, R; public int n; public Mix(int n) { this.n = n; L = new float[n]; R = new float[n]; } }

        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        static float Noise(int k) { uint x = (uint)k * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u; x = (x >> 22) ^ x; return x / 2147483648f - 1f; }
        static void Add(Mix m, int s0, int i, float v, float pan)
        {
            int idx = (s0 + i) % m.n; float a = (pan + 1f) * Mathf.PI * .25f; m.L[idx] += v * Mathf.Cos(a) * 1.4142f; m.R[idx] += v * Mathf.Sin(a) * 1.4142f;
        }
        static int S(float sec) => (int)(sec * SR);

        static void Kick(Mix m, float at, float vol)
        {
            int s0 = S(at), len = S(.34f);
            for (int i = 0; i < len; i++) { float t = i / (float)SR; float ph = 6.2832f * (44f * t + 105f * (1f - Mathf.Exp(-t * 34f)) / 34f); float v = Mathf.Sin(ph) * Mathf.Exp(-t * 9f) + Noise(s0 + i) * Mathf.Exp(-t * 140f) * .22f; Add(m, s0, i, v * vol, 0); }
        }
        static void Snare(Mix m, float at, float vol, float pan = 0)
        {
            int s0 = S(at), len = S(.30f);
            for (int i = 0; i < len; i++) { float t = i / (float)SR; float v = Noise(s0 * 3 + i) * Mathf.Exp(-t * 19f) * .55f + Mathf.Sin(6.2832f * 188f * t) * Mathf.Exp(-t * 32f) * .5f; Add(m, s0, i, v * vol, pan); }
        }
        static void Clap(Mix m, float at, float vol, float pan = 0)
        {
            int s0 = S(at), len = S(.28f);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SR; float n = Noise(s0 * 5 + i) - Noise(s0 * 5 + i - 1) * .6f; float burst = 0f; for (int b = 0; b < 3; b++) { float tb = t - b * .011f; if (tb > 0) burst += Mathf.Exp(-tb * 70f); }
                Add(m, s0, i, (n * (burst * .45f + Mathf.Exp(-t * 13f) * .35f)) * vol, pan);
            }
        }
        static void Hat(Mix m, float at, float vol, bool open, float pan)
        {
            int s0 = S(at), len = S(open ? .26f : .06f); float k = open ? 15f : 78f;
            for (int i = 0; i < len; i++) { float t = i / (float)SR; float v = (Noise(s0 * 11 + i) - Noise(s0 * 11 + i - 1)) * .5f * Mathf.Exp(-t * k) * Mathf.Min(1f, t / .0015f); Add(m, s0, i, v * vol, pan); }
        }
        static void Bass(Mix m, float at, float len, int midi, float vol, float dark)
        {
            int s0 = S(at), n = S(len + .07f); float f = Hz(midi);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float ph = 6.2832f * f * t; float v = 0; for (int k = 1; k <= 6; k++) v += Mathf.Sin(k * ph) / k * Mathf.Exp(-(k - 1) * t * dark);
                v = v * .6f + Mathf.Sin(ph * .5f) * .55f; float env = Mathf.Min(1f, t / .004f) * Mathf.Exp(-t * 1.5f) * (t < len ? 1f : Mathf.Max(0f, 1f - (t - len) / .07f)); Add(m, s0, i, v * env * vol, 0);
            }
        }
        static void Pad(Mix m, float at, float len, int midi, float vol, float pan, float attack = .35f, float rel = .6f)
        {
            int s0 = S(at), n = S(len + rel); float f = Hz(midi);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float env = Mathf.Min(1f, t / attack) * (t < len ? 1f : Mathf.Max(0f, 1f - (t - len) / rel)); float a = 0, b = 0;
                for (int h = 1; h <= 3; h++) { float amp = 1f / (h * h * .8f); a += Mathf.Sin(6.2832f * f * .9965f * h * t) * amp; b += Mathf.Sin(6.2832f * f * 1.0035f * h * t + 1.1f) * amp; }
                float va = a * env * vol, vb = b * env * vol; Add(m, s0, i, va, Mathf.Clamp(pan - .55f, -1, 1)); Add(m, s0, i, vb, Mathf.Clamp(pan + .55f, -1, 1));
            }
        }
        static void Stab(Mix m, float at, float len, int midi, float vol, float pan)
        {
            int s0 = S(at), n = S(len + .12f); float f = Hz(midi);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float ph = 6.2832f * f * t; float v = 0; for (int k = 1; k <= 7; k++) v += Mathf.Sin(k * ph + k) / k * Mathf.Exp(-(k - 1) * t * 6f);
                float env = Mathf.Min(1f, t / .006f) * Mathf.Exp(-t * 7f) * (t < len ? 1f : Mathf.Max(0f, 1f - (t - len) / .12f)); Add(m, s0, i, v * env * vol, pan);
            }
        }
        static void Pluck(Mix m, float at, int midi, float vol, float pan, float decay = 7f)
        {
            int s0 = S(at), n = S(Mathf.Min(1.3f, 5f / decay + .1f)); float f = Hz(midi);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float ph = 6.2832f * f * t; float v = Mathf.Sin(ph) + .38f * Mathf.Sin(2f * ph) * Mathf.Exp(-t * 11f) + .16f * Mathf.Sin(3f * ph) * Mathf.Exp(-t * 16f);
                Add(m, s0, i, v * Mathf.Exp(-t * decay) * Mathf.Min(1f, t / .002f) * vol, pan);
            }
        }
        static void Marimba(Mix m, float at, int midi, float vol, float pan)
        {
            int s0 = S(at), n = S(.9f); float f = Hz(midi);
            for (int i = 0; i < n; i++) { float t = i / (float)SR; float v = Mathf.Sin(6.2832f * f * t) * Mathf.Exp(-t * 5.2f) + Mathf.Sin(6.2832f * f * 3.97f * t) * Mathf.Exp(-t * 32f) * .33f; Add(m, s0, i, v * Mathf.Min(1f, t / .001f) * vol, pan); }
        }
        static void Lead(Mix m, float at, float len, int midi, float vol, float pan, bool square)
        {
            int s0 = S(at), n = S(len + .18f); float f = Hz(midi);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float ph = 6.2832f * f * t + .3f * Mathf.Sin(6.2832f * 5.4f * t) * Mathf.Min(1f, t / .35f); float v = 0;
                if (square) for (int k = 1; k <= 9; k += 2) v += Mathf.Sin(k * ph) / k; else for (int k = 1; k <= 8; k++) v += Mathf.Sin(k * ph) / k * .75f;
                float env = Mathf.Min(1f, t / .02f) * (t < len ? 1f - .25f * (t / len) : Mathf.Max(0f, (1f - .25f) * (1f - (t - len) / .18f))); Add(m, s0, i, v * env * vol, pan);
            }
        }

        // ---------- ayudas de composición ----------
        sealed class Rng { uint s; public Rng(uint seed) { s = seed * 2654435761u + 1; } public float F() { s = s * 1664525u + 1013904223u; return (s >> 8) / 16777216f; } public int I(int n) => (int)(F() * n); }
        static bool InChord(int note, int[] chord) { foreach (var c in chord) if (((note - c) % 12 + 12) % 12 == 0) return true; return false; }
        /// <summary>Frase de 2 compases: devuelve (tiempo en pulsos, nota) con paseo aleatorio por la escala y notas del acorde en los tiempos fuertes.</summary>
        static (float, int)[] Phrase(Rng r, int[] scale, int[][] chords2, float[][] rhythms, int start)
        {
            var list = new System.Collections.Generic.List<(float, int)>(); int idx = start;
            for (int bar = 0; bar < 2; bar++)
            {
                var rh = rhythms[r.I(rhythms.Length)];
                foreach (float off in rh)
                {
                    int step = r.I(5) - 2; if (step == 0) step = r.F() < .5f ? 1 : -1; idx = Mathf.Clamp(idx + step, 0, scale.Length - 1);
                    if (off < .01f) { for (int d = 0; d < 4; d++) { int j = Mathf.Clamp(idx + (d % 2 == 0 ? d / 2 : -(d / 2 + 1)), 0, scale.Length - 1); if (InChord(scale[j], chords2[bar])) { idx = j; break; } } }
                    list.Add((bar * 4 + off, scale[idx]));
                }
            }
            return list.ToArray();
        }

        static float[] Finish(Mix m, float wet, float peak, float gain)
        {
            int n = m.n;
            // reverb tipo Schroeder sobre la mezcla, en dos vueltas para que el final se funda con el principio (bucle sin cortes)
            int[] cd = { 563, 631, 709, 797 }; float[] fb = { .80f, .79f, .78f, .77f };
            var mono = new float[n * 2]; for (int p = 0; p < 2; p++) for (int i = 0; i < n; i++) mono[p * n + i] = (m.L[i] + m.R[i]) * .5f;
            var wetL = new float[n * 2]; var wetR = new float[n * 2];
            for (int c = 0; c < 4; c++)
            {
                var buf = new float[cd[c]]; int w = 0; float damp = 0;
                for (int i = 0; i < n * 2; i++) { float d = buf[w]; damp += (d - damp) * .45f; buf[w] = mono[i] + damp * fb[c]; w = (w + 1) % buf.Length; if (c % 2 == 0) wetL[i] += d * .25f; else wetR[i] += d * .25f; }
            }
            var o = new float[n * 2]; float pk = 1e-5f;
            for (int i = 0; i < n; i++) { float l = m.L[i] + wetL[n + i] * wet * 2f, r = m.R[i] + wetR[n + i] * wet * 2f; o[2 * i] = l; o[2 * i + 1] = r; pk = Mathf.Max(pk, Mathf.Abs(l), Mathf.Abs(r)); }
            float g = peak / pk * gain; for (int i = 0; i < o.Length; i++) { float x = o[i] * g; o[i] = x / (1f + Mathf.Abs(x) * .35f); }   // limitador suave
            return o;
        }

        /// <summary>Solo pruebas del editor: genera un tema completo (estéreo intercalado) en el hilo actual.</summary>
        public static float[] RenderTrack(int track) => Render(track);
        static float[] Render(int track) => track == 0 ? RenderMenu() : track == 1 ? RenderDia() : RenderNoche();

        // ---------------------------------------------------------- Menú: tropical relajado (88 BPM, La menor) ----------------------------------------------------------
        static float[] RenderMenu()
        {
            const float bpm = 88f; float beat = 60f / bpm, bar = beat * 4; int bars = 16; var m = new Mix(S(bar * bars));
            int[] roots = { 45, 41, 48, 43 }; int[][] ch = { new[] { 57, 60, 64, 67 }, new[] { 53, 57, 60, 64 }, new[] { 52, 55, 59, 64 }, new[] { 55, 59, 62, 64 } };
            int[] scale = { 64, 67, 69, 72, 74, 76, 79, 81 }; var rng = new Rng(11);
            float[][] rhA = { new[] { 0f, .75f, 1.5f, 3f }, new[] { .5f, 1.5f, 2f, 3.5f }, new[] { 0f, 1f, 2.5f } }, rhB = { new[] { 0f, .5f, 1f, 1.75f, 2.5f, 3f }, new[] { 0f, .75f, 1.5f, 2f, 2.75f, 3.5f } };
            var pA0 = Phrase(rng, scale, new[] { ch[0], ch[1] }, rhA, 3); var pA1 = Phrase(rng, scale, new[] { ch[2], ch[3] }, rhA, 4); var pB0 = Phrase(rng, scale, new[] { ch[0], ch[1] }, rhB, 4); var pB1 = Phrase(rng, scale, new[] { ch[2], ch[3] }, rhB, 5);
            for (int b = 0; b < bars; b++)
            {
                float t0 = b * bar; int[] chord = ch[b % 4]; int root = roots[b % 4]; bool secB = b >= 8;
                for (int k = 0; k < chord.Length; k++) Pad(m, t0, bar + .15f, chord[k], .06f, (k - 1.5f) * .3f);
                Bass(m, t0, beat * 1.5f, root, .55f, 3f); Bass(m, t0 + beat * 2f, beat * .5f, root, .35f, 3f); Bass(m, t0 + beat * 2.5f, beat * .45f, root + 12, .28f, 3f); Bass(m, t0 + beat * 3.5f, beat * .45f, root + 7, .25f, 3f);
                Kick(m, t0, .5f); Kick(m, t0 + beat * 2.5f, .36f); if (b % 4 == 3) Kick(m, t0 + beat * 3.75f, .25f);
                Snare(m, t0 + beat, .17f); Snare(m, t0 + beat * 3, .20f);
                for (int h = 0; h < 8; h++) Hat(m, t0 + h * beat * .5f, h % 2 == 0 ? .08f : .045f, false, h % 4 < 2 ? -.3f : .3f); Hat(m, t0 + beat * 3.5f, .06f, true, .2f);
                for (int s = 0; s < 16; s++) if (s % 4 != 0) Hat(m, t0 + s * beat * .25f, .018f, false, s % 2 == 0 ? .5f : -.5f);
                var ph = (b % 4 < 2) ? (secB ? pB0 : pA0) : (secB ? pB1 : pA1); int pb = (b % 2) * 4; bool lastOfLoop = b % 8 == 7;
                foreach (var (off, note) in ph) { if (off < pb || off >= pb + 4) continue; int nn = note + (secB && off % 4 > 2.9f && b % 4 == 3 ? 12 : 0); float tt = t0 + (off - pb) * beat; Marimba(m, tt, nn, secB ? .17f : .15f, -.25f); Marimba(m, tt + beat * .75f, nn, .05f, .45f); }
                if (secB) for (int k = 0; k < chord.Length; k++) Pluck(m, t0 + beat * (k * .5f + 1.5f * ((b % 2))), chord[k] + 12, .05f, k % 2 == 0 ? .5f : -.5f, 9f);
                if (lastOfLoop) { for (int s = 0; s < 4; s++) Snare(m, t0 + beat * (3f + s * .25f), .10f + s * .03f, 0); }
            }
            return Finish(m, .22f, .85f, 1f);
        }

        // ---------------------------------------------------------- Carrera de día: house luminoso (124 BPM, Do mayor) ----------------------------------------------------------
        static float[] RenderDia()
        {
            const float bpm = 124f; float beat = 60f / bpm, bar = beat * 4; int bars = 16; var m = new Mix(S(bar * bars));
            int[] roots = { 36, 43, 45, 41 }; int[][] ch = { new[] { 60, 64, 67 }, new[] { 59, 62, 67 }, new[] { 60, 64, 69 }, new[] { 60, 65, 69 } };
            int[] scale = { 72, 74, 76, 79, 81, 84 }; var rng = new Rng(23); float[][] rh = { new[] { 0f, .75f, 1.5f, 2f, 3f }, new[] { 0f, .5f, 1.5f, 2.5f, 3.25f }, new[] { .5f, 1f, 2f, 2.75f } };
            var hk0 = Phrase(rng, scale, new[] { ch[0], ch[1] }, rh, 2); var hk1 = Phrase(rng, scale, new[] { ch[2], ch[3] }, rh, 3);
            for (int b = 0; b < bars; b++)
            {
                float t0 = b * bar; int[] chord = ch[b % 4]; int root = roots[b % 4];
                if (b >= 1) for (int q = 0; q < 4; q++) Kick(m, t0 + q * beat, .62f);
                if (b >= 2) { Clap(m, t0 + beat, .24f); Clap(m, t0 + beat * 3, .26f); }
                for (int q = 0; q < 4; q++) Hat(m, t0 + (q + .5f) * beat, .09f, true, .25f);
                for (int s = 0; s < 16; s++) if (b >= 1) Hat(m, t0 + s * beat * .25f, s % 4 == 2 ? .0f : (s % 2 == 1 ? .05f : .03f), false, s % 2 == 0 ? -.35f : .35f);
                if (b >= 1) { Bass(m, t0 + beat * .5f, beat * .4f, root, .5f, 4f); Bass(m, t0 + beat * 1.5f, beat * .4f, root, .5f, 4f); Bass(m, t0 + beat * 2.5f, beat * .4f, root + 12, .42f, 4f); Bass(m, t0 + beat * 3.5f, beat * .4f, root + 7, .42f, 4f); }
                for (int k = 0; k < chord.Length; k++) { Pad(m, t0, bar, chord[k] - 12, .045f, (k - 1) * .35f, .5f, .8f); if (b >= 2) { Stab(m, t0, beat * .35f, chord[k], .07f, (k - 1) * .5f); Stab(m, t0 + beat * 1.5f, beat * .3f, chord[k], .05f, (k - 1) * .5f); Stab(m, t0 + beat * 3f, beat * .3f, chord[k], .055f, (k - 1) * .5f); } }
                if (b >= 4) for (int s = 0; s < 16; s++) { int[] arp = { chord[0], chord[1], chord[2], chord[0] + 12 }; Pluck(m, t0 + s * beat * .25f, arp[s % 4] + (s / 4 % 2 == 1 ? 12 : 0), s % 4 == 0 ? .07f : .045f, s % 2 == 0 ? -.45f : .45f, 12f); }
                if (b >= 8) { var ph = b % 4 < 2 ? hk0 : hk1; int pb = (b % 2) * 4; foreach (var (off, note) in ph) { if (off < pb || off >= pb + 4) continue; float tt = t0 + (off - pb) * beat; Lead(m, tt, beat * .45f, note, .10f, -.1f, false); Lead(m, tt + beat * .75f, beat * .3f, note, .035f, .5f, false); } }
                if (b == 7 || b == 15) for (int s = 0; s < 8; s++) Snare(m, t0 + beat * 2f + s * beat * .25f, .08f + s * .02f);
            }
            return Finish(m, .16f, .85f, 1f);
        }

        // ---------------------------------------------------------- Carrera de atardecer / noche: synthwave (112 BPM, La menor) ----------------------------------------------------------
        static float[] RenderNoche()
        {
            const float bpm = 112f; float beat = 60f / bpm, bar = beat * 4; int bars = 16; var m = new Mix(S(bar * bars));
            int[] roots = { 45, 41, 48, 43 }; int[][] ch = { new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 55, 60, 64 }, new[] { 55, 59, 62 } };
            int[] scale = { 69, 72, 74, 76, 79, 81 }; var rng = new Rng(37); float[][] rh = { new[] { 0f, 1.5f, 2f }, new[] { 0f, 1f, 2.5f }, new[] { .5f, 2f, 3f } };
            var l0 = Phrase(rng, scale, new[] { ch[0], ch[1] }, rh, 2); var l1 = Phrase(rng, scale, new[] { ch[2], ch[3] }, rh, 3);
            for (int b = 0; b < bars; b++)
            {
                float t0 = b * bar; int[] chord = ch[b % 4]; int root = roots[b % 4];
                for (int q = 0; q < 4; q++) Kick(m, t0 + q * beat, .55f); Clap(m, t0 + beat, .30f, 0); Clap(m, t0 + beat * 3, .32f, 0); Snare(m, t0 + beat, .12f); Snare(m, t0 + beat * 3, .14f);
                for (int h = 0; h < 8; h++) Hat(m, t0 + h * beat * .5f, h % 2 == 1 ? .08f : .04f, false, h % 2 == 0 ? -.3f : .3f); Hat(m, t0 + beat * 3.5f, .07f, true, .3f);
                for (int s = 0; s < 16; s++) { int[] oc = { 0, 0, 12, 0 }; Bass(m, t0 + s * beat * .25f, beat * .22f, root + oc[s % 4], .30f, 5f); }
                for (int k = 0; k < chord.Length; k++) Pad(m, t0, bar, chord[k], .055f, (k - 1) * .5f, .6f, 1f);
                if (b >= 2) for (int s = 0; s < 16; s++) Pluck(m, t0 + s * beat * .25f, chord[(s / 2) % 3] + 12 + ((s % 8) >= 4 ? 12 : 0), .05f, s % 2 == 0 ? .5f : -.5f, 10f);
                if ((b >= 4 && b < 8) || b >= 12) { var ph = b % 4 < 2 ? l0 : l1; int pb = (b % 2) * 4; foreach (var (off, note) in ph) { if (off < pb || off >= pb + 4) continue; float tt = t0 + (off - pb) * beat; Lead(m, tt, beat * 1.4f, note, .10f, 0f, true); Lead(m, tt + beat * .75f, beat * .8f, note, .035f, .55f, true); } }
                if (b % 4 == 3) for (int s = 0; s < 4; s++) Snare(m, t0 + beat * 3f + s * beat * .25f, .09f + s * .03f);
            }
            return Finish(m, .26f, .85f, 1f);
        }
    }
}
