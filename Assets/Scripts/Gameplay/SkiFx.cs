using UnityEngine;
using JetSkiRivals.Net;
using JetSkiRivals.World;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Efectos de la moto: llama del turbo en la tobera trasera (con destello y chispas), chorro de agua (roost), espuma de proa y estela sobre la superficie.
    /// Además hay agua con física: gotas con gravedad que salen de la proa, de los costados al derrapar y del chorro trasero; al tocar el agua abren una onda (aro blanco que crece);
    /// al aterrizar de un salto sale una corona de agua con bruma y ondas; y una estela blanca continua (WakeRibbon) que se ensancha y se alarga con la velocidad.
    /// Todo se genera por código; los materiales vienen del prefab. Se alimenta de PlayerSki (velocidad y turbo sincronizados por red).</summary>
    public class SkiFx : MonoBehaviour
    {
        public Material glow, soft;            // aditivo / mezcla normal (shader JetSkiRivals/Particula)
        public Transform nozzle, bow;          // puntos de emisión (hijos de Visual)
        public Color flameColor = new Color(1f, .45f, .05f);
        public bool preview, previewTurbo; public float previewKmh;   // moto de vitrina (sin red)

        ParticleSystem flame, core, sparks, roost, bowSpray, wake; ParticleSystem.Particle[] buf = new ParticleSystem.Particle[160];
        ParticleSystem drops, puffs, ripples; ParticleSystem.Particle[] dbuf = new ParticleSystem.Particle[420]; WakeRibbon ribbon;
        Light flameLight, headLight; PlayerSki ps; Rigidbody rb; float turboK, flick; static Mesh flatQuad; bool built;
        bool mineCache; float lastMineCheck;
        Vector3 vel, lastPos; bool posInit; bool wasFin; float celebT, celebAcc; float hopPeak, airT, minVy, accBow, accStern, accSide, accMist; static Material rippleMat;
        /// <summary>Sacudón de cámara (0..1): lo sube un aterrizaje fuerte de mi moto y lo baja FollowCamera.</summary>
        public static float CamKick;
        public static bool LogHops; public static string ShotAirPath;   // solo pruebas: -hoplog y -shotair <png>

        void Start() { ps = GetComponent<PlayerSki>(); rb = GetComponent<Rigidbody>(); Build(); }

        Color32 wakeTint = new Color32(255, 255, 255, 255);
        /// <summary>Color de la estela de espuma (elegido en la tienda; viaja por red con las demás mejoras).</summary>
        public void SetWakeColor(Color c) { wakeTint = c; if (ribbon != null) ribbon.tint = wakeTint; }
        public void SetFlameColor(Color c)
        {
            flameColor = c; if (!built) return;
            var m = flame.main; m.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(c, Color.white, .25f), c);
            var m2 = sparks.main; m2.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(c, Color.white, .6f), c);
            flameLight.color = c;
        }

        static Mesh FlatQuad()
        {
            if (flatQuad != null) return flatQuad;
            flatQuad = new Mesh { name = "QuadPlano" };
            flatQuad.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, .5f) };
            flatQuad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            flatQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 }; flatQuad.RecalculateNormals(); flatQuad.RecalculateBounds(); return flatQuad;
        }

        ParticleSystem MakePS(string name, Transform parent, Vector3 lp, Quaternion lr, Material mat, bool worldSpace = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = lp; go.transform.localRotation = lr;
            var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main; m.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local; m.playOnAwake = false; m.loop = true; m.maxParticles = 200;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var e = p.emission; e.rateOverTime = 0; return p;
        }

        void Build()
        {
            if (glow == null || soft == null) return;
            Transform nz = nozzle ? nozzle : transform, bw = bow ? bow : transform; var back = Quaternion.LookRotation(Vector3.back, Vector3.up);

            // llama principal: estela alargada con degradado blanco→color→transparente
            flame = MakePS("Llama", nz, Vector3.zero, back, glow, false);
            var m = flame.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.2f, .36f); m.startSpeed = new ParticleSystem.MinMaxCurve(8f, 13f); m.startSize = new ParticleSystem.MinMaxCurve(.5f, .85f);
            m.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(flameColor, Color.white, .25f), flameColor);
            var sh = flame.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = .07f;
            var col = flame.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, .35f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(.0f, 0f), new GradientAlphaKey(.95f, .12f), new GradientAlphaKey(0f, 1f) }); col.color = g;
            var sz = flame.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, .7f), new Keyframe(.3f, 1f), new Keyframe(1, .15f)));
            var fr = flame.GetComponent<ParticleSystemRenderer>(); fr.renderMode = ParticleSystemRenderMode.Stretch; fr.lengthScale = 4.5f; fr.velocityScale = .15f;
            var fe = flame.emission; fe.rateOverTime = 0;

            // núcleo blanco brillante (pequeño y rápido)
            core = MakePS("Nucleo", nz, Vector3.zero, back, glow, false);
            var cm = core.main; cm.startLifetime = new ParticleSystem.MinMaxCurve(.07f, .12f); cm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 8f); cm.startSize = new ParticleSystem.MinMaxCurve(.22f, .34f); cm.startColor = new Color(1f, 1f, 1f, .9f);
            var cs = core.shape; cs.shapeType = ParticleSystemShapeType.Cone; cs.angle = 2f; cs.radius = .03f;
            var cr = core.GetComponent<ParticleSystemRenderer>(); cr.renderMode = ParticleSystemRenderMode.Stretch; cr.lengthScale = 2.2f;

            // chispas
            sparks = MakePS("Chispas", nz, Vector3.zero, back, glow);
            var sm = sparks.main; sm.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .7f); sm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 12f); sm.startSize = new ParticleSystem.MinMaxCurve(.05f, .1f); sm.gravityModifier = .6f;
            sm.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(flameColor, Color.white, .6f), flameColor);
            var ss = sparks.shape; ss.shapeType = ParticleSystemShapeType.Cone; ss.angle = 16f; ss.radius = .06f;
            var sc = sparks.colorOverLifetime; sc.enabled = true; var g2 = new Gradient(); g2.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }); sc.color = g2;
            var sr = sparks.GetComponent<ParticleSystemRenderer>(); sr.renderMode = ParticleSystemRenderMode.Stretch; sr.lengthScale = 3f;

            // chorro de agua (roost) tras la tobera
            roost = MakePS("Chorro", nz, Vector3.zero, Quaternion.LookRotation(new Vector3(0, .35f, -1f), Vector3.up), soft);
            var rm = roost.main; rm.startLifetime = new ParticleSystem.MinMaxCurve(.55f, 1.0f); rm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8f); rm.startSize = new ParticleSystem.MinMaxCurve(.18f, .45f); rm.gravityModifier = .9f;
            rm.startColor = new ParticleSystem.MinMaxGradient(new Color(.95f, 1f, 1f, .32f), new Color(.8f, .93f, 1f, .2f));
            var rs = roost.shape; rs.shapeType = ParticleSystemShapeType.Cone; rs.angle = 14f; rs.radius = .15f;
            var rc = roost.colorOverLifetime; rc.enabled = true; var g3 = new Gradient(); g3.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(.0f, 0f), new GradientAlphaKey(1f, .12f), new GradientAlphaKey(0f, 1f) }); rc.color = g3;
            var rsz = roost.sizeOverLifetime; rsz.enabled = true; rsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, 1.6f)));

            // espuma de proa a los costados
            bowSpray = MakePS("EspumaProa", bw, Vector3.zero, Quaternion.LookRotation(Vector3.up, Vector3.forward), soft);
            var bm = bowSpray.main; bm.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .8f); bm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f); bm.startSize = new ParticleSystem.MinMaxCurve(.2f, .5f); bm.gravityModifier = 1.2f; bm.startColor = new Color(1f, 1f, 1f, .5f);
            var bs = bowSpray.shape; bs.shapeType = ParticleSystemShapeType.Box; bs.scale = new Vector3(.9f, .05f, .1f); bs.rotation = Vector3.zero;
            var bv = bowSpray.velocityOverLifetime; bv.enabled = true; bv.space = ParticleSystemSimulationSpace.Local; bv.x = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f); bv.y = new ParticleSystem.MinMaxCurve(0f, 0f); bv.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var bc = bowSpray.colorOverLifetime; bc.enabled = true; bc.color = g3;

            // estela: discos de espuma planos sobre la superficie (se ajustan a la altura de la ola)
            wake = MakePS("Estela", transform, new Vector3(0, -.3f, -1.8f), Quaternion.identity, soft);
            var wm = wake.main; wm.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 3.6f); wm.startSpeed = 0; wm.startSize = new ParticleSystem.MinMaxCurve(.9f, 1.5f); wm.startColor = new Color(.95f, 1f, 1f, .5f); wm.maxParticles = 150;
            var ws = wake.shape; ws.shapeType = ParticleSystemShapeType.Box; ws.scale = new Vector3(.7f, .01f, .2f);
            var wc = wake.colorOverLifetime; wc.enabled = true; var g4 = new Gradient(); g4.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.75f, .08f), new GradientAlphaKey(0f, 1f) }); wc.color = g4;
            var wsz = wake.sizeOverLifetime; wsz.enabled = true; wsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, 2.6f)));
            var wr = wake.GetComponent<ParticleSystemRenderer>(); wr.renderMode = ParticleSystemRenderMode.Mesh; wr.mesh = FlatQuad(); wr.alignment = ParticleSystemRenderSpace.World;

            // --- agua con física: gotas (gravedad real), bruma de espuma y ondas que se abren donde cae el agua ---
            drops = MakePS("Gotas", transform, Vector3.zero, Quaternion.identity, soft);
            var dm = drops.main; dm.startLifetime = 2f; dm.startSpeed = 0f; dm.startSize = .08f; dm.gravityModifier = 1f; dm.maxParticles = 420; dm.startColor = new Color(1f, 1f, 1f, .85f);
            var dsh = drops.shape; dsh.enabled = false;
            var dcl = drops.colorOverLifetime; dcl.enabled = true; var g5 = new Gradient(); g5.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.9f, .7f), new GradientAlphaKey(0f, 1f) }); dcl.color = g5;
            var dr = drops.GetComponent<ParticleSystemRenderer>(); dr.renderMode = ParticleSystemRenderMode.Stretch; dr.lengthScale = 1.7f; dr.velocityScale = .03f;

            puffs = MakePS("Bruma", transform, Vector3.zero, Quaternion.identity, soft);
            var pm = puffs.main; pm.startLifetime = 1.2f; pm.startSpeed = 0f; pm.startSize = 1.2f; pm.gravityModifier = -.04f; pm.maxParticles = 160; pm.startColor = new Color(1f, 1f, 1f, .35f);
            var psh = puffs.shape; psh.enabled = false;
            var pcl = puffs.colorOverLifetime; pcl.enabled = true; var g6 = new Gradient(); g6.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.9f, .15f), new GradientAlphaKey(0f, 1f) }); pcl.color = g6;
            var psz = puffs.sizeOverLifetime; psz.enabled = true; psz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, .45f), new Keyframe(1, 1.5f)));
            var plv = puffs.limitVelocityOverLifetime; plv.enabled = true; plv.limit = .2f; plv.dampen = .06f;

            if (rippleMat == null) { var rs2 = Shader.Find("JetSkiRivals/Onda"); if (rs2 != null) rippleMat = new Material(rs2) { name = "Onda", renderQueue = 3010 }; }
            ripples = MakePS("Ondas", transform, Vector3.zero, Quaternion.identity, rippleMat != null ? rippleMat : soft);
            var om = ripples.main; om.startLifetime = 1.2f; om.startSpeed = 0f; om.startSize = 1f; om.maxParticles = 150; om.startColor = new Color(1f, 1f, 1f, .7f);
            var osh = ripples.shape; osh.enabled = false;
            var ocl = ripples.colorOverLifetime; ocl.enabled = true; var g7 = new Gradient(); g7.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .08f), new GradientAlphaKey(0f, 1f) }); ocl.color = g7;
            var osz = ripples.sizeOverLifetime; osz.enabled = true; osz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, .12f), new Keyframe(.35f, .6f), new Keyframe(1, 1f)));
            var orr = ripples.GetComponent<ParticleSystemRenderer>(); orr.renderMode = ParticleSystemRenderMode.Mesh; orr.mesh = FlatQuad(); orr.alignment = ParticleSystemRenderSpace.World;
            ribbon = gameObject.GetComponent<WakeRibbon>(); if (ribbon == null) ribbon = gameObject.AddComponent<WakeRibbon>();

            // luz de la llama y faro
            var fl = new GameObject("LuzLlama"); fl.transform.SetParent(nz, false); fl.transform.localPosition = new Vector3(0, .1f, -.5f); flameLight = fl.AddComponent<Light>(); flameLight.type = LightType.Point; flameLight.range = 9f; flameLight.intensity = 0f; flameLight.shadows = LightShadows.None; flameLight.color = flameColor;
            var hl = new GameObject("Faro"); hl.transform.SetParent(bw, false); hl.transform.localPosition = new Vector3(0, .55f, .6f); hl.transform.localRotation = Quaternion.Euler(6, 0, 0);
            headLight = hl.AddComponent<Light>(); headLight.type = LightType.Spot; headLight.range = 38f; headLight.spotAngle = 62f; headLight.intensity = 0f; headLight.color = new Color(1f, .96f, .85f); headLight.shadows = LightShadows.None; headLight.enabled = false;
            foreach (var sys in new[] { flame, core, sparks, roost, bowSpray, wake, drops, puffs, ripples }) sys.Play(true);
            built = true; SetFlameColor(flameColor);
        }

        bool IsMine() { if (Time.unscaledTime > lastMineCheck + 1f) { lastMineCheck = Time.unscaledTime; mineCache = ps != null && ps.IsOwner && !ps.IsBot; } return mineCache; }

        void Update()
        {
            if (!built || (ps == null && !preview)) return;
            float kmh = ps != null ? ps.SpeedKmh : previewKmh; float spd = Mathf.Clamp01(kmh / 80f); bool turbo = ps != null ? ps.TurboOn.Value : previewTurbo; turboK = Mathf.MoveTowards(turboK, turbo ? 1f : 0f, Time.deltaTime * (turbo ? 6f : 3f));
            bool onWater = rb == null || rb.isKinematic || (GetComponent<JetSkiController>() is var c && (c.inWater || c.airHeight < .5f));
            var fe = flame.emission; fe.rateOverTime = turboK > .05f ? 140f * turboK : 0f;
            var ce = core.emission; ce.rateOverTime = turboK > .05f ? 90f * turboK : 0f;
            var se = sparks.emission; se.rateOverTime = turboK > .05f ? 70f * turboK : 0f;
            var fm = flame.main; fm.startSizeMultiplier = .8f + .5f * Mathf.Sin(Time.time * 55f) * .2f + .35f * turboK;
            var re = roost.emission; re.rateOverTime = onWater ? Mathf.Lerp(0, 150, spd) + 40f * turboK : 0f;
            var rm = roost.main; rm.startSpeedMultiplier = .8f + spd * .9f + turboK * .4f;
            var be = bowSpray.emission; be.rateOverTime = onWater ? Mathf.Lerp(0, 110, spd * spd) : 0f;
            var we = wake.emission; we.rateOverTime = onWater ? Mathf.Lerp(0, 45, Mathf.Clamp01(kmh / 40f)) * (ribbon != null && ribbon.visible ? .35f : 1f) : 0f;   // la cinta ya hace de estela: quedan pocos discos
            // destello de la tobera: parpadeo rápido cuando el turbo está encendido
            flick = 0.75f + .25f * Mathf.PerlinNoise(Time.time * 40f, ps != null ? (ps.NetworkObjectId % 97) * .37f : 3f);
            flameLight.intensity = turboK * 6f * flick * (.5f + .5f * TimeOfDay.Night + .35f);
            // faro: solo de noche/atardecer; en calidad baja, solo mi moto
            bool night = TimeOfDay.Night > .3f && !preview; bool allow = Settings.Current.rivalSpray || IsMine();
            headLight.enabled = night && allow; headLight.intensity = Mathf.Lerp(0, 55f, Mathf.Clamp01((TimeOfDay.Night - .3f) * 2f));
            UpdateSplash(Time.deltaTime, kmh, spd);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }
        static int Cnt(ref float acc, float rate, float dt) { acc += rate * dt; int n = (int)acc; acc -= n; return Mathf.Min(n, 40); }

        /// <summary>Cuánto salpica según la calidad gráfica (MUY PATATA: nada; MUY ULTRA: lo máximo) y de quién es la moto (las rivales, menos y solo desde MEDIA).</summary>
        float SplashFactor(bool mine)
        {
            float[] f = { 0f, .3f, .5f, .7f, .9f, 1.1f, 1.35f, 1.7f }; float x = f[Mathf.Clamp(Settings.Quality, 0, f.Length - 1)];
            if (!mine) x = Settings.Current.rivalSpray ? x * .6f : 0f; return x;
        }

        /// <summary>Un estallido de fuegos artificiales sobre y delante de la moto: gotas de colores que salen en esfera y caen con gravedad.</summary>
        void Firework(Vector3 pos, Vector3 fwd, Vector3 right, float qf)
        {
            var c = pos + Vector3.up * Random.Range(5f, 9f) + right * Random.Range(-7f, 7f) + fwd * Random.Range(3f, 16f); var col = Color.HSVToRGB(Random.value, .75f, 1f); int n = Mathf.RoundToInt(30 * Mathf.Clamp(qf, .4f, 1.6f));
            for (int i = 0; i < n; i++)
            {
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * .8f + .1f;
                drops.Emit(new ParticleSystem.EmitParams { position = c, velocity = d.normalized * Random.Range(3.5f, 8f), startSize = Random.Range(.16f, .28f), startLifetime = Random.Range(1.3f, 2.1f), startColor = Color.Lerp(col, Color.white, Random.value * .35f) }, 1);
            }
            Puff(c, Vector3.zero, 1.3f, .35f);
        }

        void Drop(Vector3 p, Vector3 v, float size, float life = 2f)
        { drops.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = life, startColor = new Color(1f, 1f, 1f, Random.Range(.6f, .95f)) }, 1); }
        void Puff(Vector3 p, Vector3 v, float size, float alpha)
        { puffs.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = Random.Range(.8f, 1.5f), startColor = new Color(1f, 1f, 1f, alpha) }, 1); }
        void Ring(Vector3 p, float size, float life)
        { ripples.Emit(new ParticleSystem.EmitParams { position = new Vector3(p.x, WaveField.Height(p.x, p.z) + .07f, p.z), startSize = size, startLifetime = life, startColor = new Color(1f, 1f, 1f, Random.Range(.5f, .8f)) }, 1); }

        /// <summary>El agua que sale cuando la moto pasa: proa (más si sube una ola), derrape de costado, chorro trasero y bruma a toda velocidad. Las gotas son partículas con gravedad;
        /// LateUpdate las hace chocar con la superficie de las olas.</summary>
        void UpdateSplash(float dt, float kmh, float spd)
        {
            if (ribbon == null) return;
            if (preview || ps == null || dt <= 0f || dt > .25f) { ribbon.visible = false; return; }
            var pos = transform.position; if (!posInit) { lastPos = pos; posInit = true; }
            var vv = (pos - lastPos) / dt; lastPos = pos; if (vv.magnitude < 90f) vel = Vector3.Lerp(vel, vv, 1f - Mathf.Exp(-14f * dt));
            bool mine = IsMine(); float qf = SplashFactor(mine); ribbon.visible = qf > .01f; if (qf <= .01f) { airT = 0; return; }
            var fwd = Flat(transform.forward); var right = new Vector3(fwd.z, 0, -fwd.x);
            ribbon.tint = wakeTint;
            // llegada a la meta: fuegos artificiales (más y más tiempo para el ganador)
            bool fin = ps.FinishTime.Value >= 0f; if (fin && !wasFin) celebT = ps.RaceRank.Value == 1 ? 5.5f : ps.RaceRank.Value <= 3 ? 2.6f : 0f; wasFin = fin;
            if (celebT > 0f) { celebT -= dt; celebAcc += dt; if (celebAcc > (ps.RaceRank.Value == 1 ? .22f : .4f)) { celebAcc = 0f; Firework(pos, fwd, right, qf); } }
            float wy = WaveField.Height(pos.x, pos.z); bool air = pos.y - wy > .82f;   // .82 = un saltito sobre la ola ya levanta agua
            ribbon.spd01 = spd; ribbon.onWater = !air; ribbon.boost = turboK;
            if (air) { airT += dt; minVy = Mathf.Min(minVy, vel.y); }
            else { if (airT > .15f) { if (mine && airT > .75f) Meta.Profile.AddJump(); if (LogHops && ps.IsOwner) Debug.Log($"[JSR] SALTITO aire={airT:0.00}s caida={-minVy:0.0}m/s propia={mine}"); Land(pos, Mathf.Clamp01(-minVy / 12f + airT * .25f), qf, mine); } airT = 0f; minVy = 0f; }
            if (LogHops && ps.IsOwner) { hopPeak = Mathf.Max(hopPeak, pos.y - wy); if (!air && hopPeak > .8f) { Debug.Log($"[JSR] pico sobre la ola={hopPeak:0.00} m (umbral .86)"); hopPeak = 0f; } if (!air && pos.y - wy < .7f) hopPeak = 0f; }
            if (air && ps.IsOwner && ShotAirPath != null && airT > .12f) { ScreenCapture.CaptureScreenshot(ShotAirPath); Debug.Log("[JSR] CAPTURA en el aire " + ShotAirPath); ShotAirPath = null; }
            if (air || spd < .1f) return;

            float sp2 = spd * spd;
            // proa: abre dos abanicos de gotas; si va subiendo una ola, el agua salta mucho más alto
            var bowP = bow ? bow.position : pos + fwd * 1.1f; bowP.y = WaveField.Height(bowP.x, bowP.z);
            float slope = (WaveField.Height(bowP.x + fwd.x * 1.6f, bowP.z + fwd.z * 1.6f) - bowP.y) / 1.6f, climb = Mathf.Clamp(slope - .04f, 0f, .5f);
            int nb = Cnt(ref accBow, qf * (20f + 230f * sp2) * (1f + climb * 8f) * (1f + .4f * turboK), dt);
            for (int i = 0; i < nb; i++)
            {
                float side = Random.value < .5f ? -1f : 1f; var p = bowP + right * side * Random.Range(.05f, .45f) + Vector3.up * .05f;
                var v = vel * .4f + right * side * Random.Range(1.2f, 3.2f + 3.5f * spd) + Vector3.up * Random.Range(1.5f, 3.5f + 4f * spd + climb * 14f) + fwd * Random.Range(0f, 2f);
                Drop(p, v, Random.Range(.04f, .1f));
            }
            if (climb > .1f && Random.value < climb * 5f * qf * dt * 20f) Puff(bowP + Vector3.up * .3f, vel * .3f + Vector3.up * 1.5f, Random.Range(.8f, 1.5f), .4f);
            // derrape: el agua sale por el costado hacia donde resbala la moto
            float lat = Vector3.Dot(vel, right);
            if (Mathf.Abs(lat) > 1.6f)
            {
                float side = Mathf.Sign(lat); int ns = Cnt(ref accSide, qf * Mathf.Clamp01((Mathf.Abs(lat) - 1.6f) / 6f) * (40f + 260f * spd), dt);
                for (int i = 0; i < ns; i++)
                {
                    var p = pos + right * side * .45f + fwd * Random.Range(-.8f, .9f); p.y = WaveField.Height(p.x, p.z) + .05f;
                    Drop(p, vel * .45f + right * side * Random.Range(2f, 5f + Mathf.Abs(lat) * .6f) + Vector3.up * Random.Range(2f, 5f), Random.Range(.06f, .15f));
                }
            }
            // chorro trasero: gotas que salen hacia atrás y arriba (el «rooster tail»)
            var nz = nozzle ? nozzle.position : pos - fwd * 1.2f;
            int nsn = Cnt(ref accStern, qf * (6f + 200f * sp2) * (1f + .6f * turboK), dt);
            for (int i = 0; i < nsn; i++)
            {
                var v = vel * .15f - fwd * Random.Range(1.5f, 4f + 6f * spd) + Vector3.up * Random.Range(2.5f, 5f + 5f * spd) + right * Random.Range(-1.3f, 1.3f);
                Drop(nz + right * Random.Range(-.2f, .2f), v, Random.Range(.06f, .16f));
            }
            // bruma de espuma a alta velocidad
            if (spd > .45f)
            {
                int nm = Cnt(ref accMist, qf * (spd - .45f) * 55f * (1f + turboK), dt);
                for (int i = 0; i < nm; i++) Puff(nz - fwd * Random.Range(.2f, 1.5f) + Vector3.up * .2f + right * Random.Range(-.5f, .5f), vel * .2f + Vector3.up * Random.Range(.4f, 1.4f) - fwd * Random.Range(0f, 2f), Random.Range(1f, 2.1f), Random.Range(.16f, .32f));
            }
        }

        /// <summary>Aterrizaje de un salto: corona de gotas que salen en todas direcciones, bruma, ondas que se abren y espuma en la estela. Cuanto más cae, más grande.</summary>
        void Land(Vector3 pos, float mag, float qf, bool mine)
        {
            mag = Mathf.Clamp01(mag); float wy = WaveField.Height(pos.x, pos.z); var c = new Vector3(pos.x, wy + .1f, pos.z);
            int n = Mathf.RoundToInt((22f + 100f * mag) * qf);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * 6.2832f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Drop(c + d * Random.Range(.25f, .9f), d * Random.Range(2f, 5f + 6f * mag) + Vector3.up * Random.Range(3f, 6f + 7f * mag) + vel * .25f, Random.Range(.05f, .13f), 2.2f);
            }
            int np = Mathf.RoundToInt((5f + 10f * mag) * qf);
            for (int i = 0; i < np; i++) { float a = Random.value * 6.2832f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Puff(c + d * Random.Range(.3f, 1f) + Vector3.up * .2f, d * Random.Range(1f, 3.5f) + Vector3.up * Random.Range(.5f, 2f), Random.Range(1.1f, 2.4f + mag), Random.Range(.3f, .5f)); }
            for (int i = 0; i < 3 + Mathf.RoundToInt(mag * 3f); i++) Ring(c + new Vector3(Random.Range(-.3f, .3f), 0, Random.Range(-.3f, .3f)), Random.Range(2f, 3.2f + 4f * mag) * (1f + i * .15f), 1.0f + i * .18f);
            ribbon.Splash(.55f + .45f * mag); if (mine) CamKick = Mathf.Max(CamKick, .3f + .7f * mag);
        }

        void LateUpdate()
        {
            if (!built) return;
            // los discos de espuma de la estela se posan sobre la ola
            int n = wake.GetParticles(buf);
            if (n > 0) { for (int i = 0; i < n; i++) { var p = buf[i].position; p.y = WaveField.Height(p.x, p.z) + .04f; buf[i].position = p; } wake.SetParticles(buf, n); }
            // gotas: al tocar la superficie de la ola desaparecen y (a veces) dejan una onda
            if (drops != null && drops.particleCount > 0)
            {
                int m = drops.GetParticles(dbuf); bool hit = false; int rings = 3;
                for (int i = 0; i < m; i++)
                {
                    var q = dbuf[i]; if (q.velocity.y > -.3f || q.startLifetime - q.remainingLifetime < .08f) continue;   // todavía subiendo (o recién nacida)
                    if (q.position.y > WaveField.Height(q.position.x, q.position.z) + .02f) continue;
                    dbuf[i].remainingLifetime = 0f; hit = true; if (rings > 0 && Random.value < .3f) { rings--; Ring(q.position, Random.Range(.35f, .75f), Random.Range(.8f, 1.2f)); }
                }
                if (hit) drops.SetParticles(dbuf, m);
            }
        }
    }
}
