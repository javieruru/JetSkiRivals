using UnityEngine;
using JetSkiRivals.Net;
using JetSkiRivals.World;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Efectos de la moto: llama del turbo en la tobera trasera (con destello y chispas), chorro de agua (roost), espuma de proa y estela sobre la superficie.
    /// Todo se genera por código; los materiales vienen del prefab. Se alimenta de PlayerSki (velocidad y turbo sincronizados por red).</summary>
    public class SkiFx : MonoBehaviour
    {
        public Material glow, soft;            // aditivo / mezcla normal (shader JetSkiRivals/Particula)
        public Transform nozzle, bow;          // puntos de emisión (hijos de Visual)
        public Color flameColor = new Color(1f, .45f, .05f);
        public bool preview, previewTurbo; public float previewKmh;   // moto de vitrina (sin red)

        ParticleSystem flame, core, sparks, roost, bowSpray, wake; ParticleSystem.Particle[] buf = new ParticleSystem.Particle[160];
        Light flameLight, headLight; PlayerSki ps; Rigidbody rb; float turboK, flick; static Mesh flatQuad; bool built;
        bool mineCache; float lastMineCheck;

        void Start() { ps = GetComponent<PlayerSki>(); rb = GetComponent<Rigidbody>(); Build(); }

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

            // luz de la llama y faro
            var fl = new GameObject("LuzLlama"); fl.transform.SetParent(nz, false); fl.transform.localPosition = new Vector3(0, .1f, -.5f); flameLight = fl.AddComponent<Light>(); flameLight.type = LightType.Point; flameLight.range = 9f; flameLight.intensity = 0f; flameLight.shadows = LightShadows.None; flameLight.color = flameColor;
            var hl = new GameObject("Faro"); hl.transform.SetParent(bw, false); hl.transform.localPosition = new Vector3(0, .55f, .6f); hl.transform.localRotation = Quaternion.Euler(6, 0, 0);
            headLight = hl.AddComponent<Light>(); headLight.type = LightType.Spot; headLight.range = 38f; headLight.spotAngle = 62f; headLight.intensity = 0f; headLight.color = new Color(1f, .96f, .85f); headLight.shadows = LightShadows.None; headLight.enabled = false;
            foreach (var sys in new[] { flame, core, sparks, roost, bowSpray, wake }) sys.Play(true);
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
            var we = wake.emission; we.rateOverTime = onWater ? Mathf.Lerp(0, 45, Mathf.Clamp01(kmh / 40f)) : 0f;
            // destello de la tobera: parpadeo rápido cuando el turbo está encendido
            flick = 0.75f + .25f * Mathf.PerlinNoise(Time.time * 40f, ps != null ? (ps.NetworkObjectId % 97) * .37f : 3f);
            flameLight.intensity = turboK * 6f * flick * (.5f + .5f * TimeOfDay.Night + .35f);
            // faro: solo de noche/atardecer; en calidad baja, solo mi moto
            bool night = TimeOfDay.Night > .3f && !preview; bool allow = Settings.Current.rivalSpray || IsMine();
            headLight.enabled = night && allow; headLight.intensity = Mathf.Lerp(0, 55f, Mathf.Clamp01((TimeOfDay.Night - .3f) * 2f));
        }

        void LateUpdate()
        {
            if (!built) return;
            // los discos de espuma de la estela se posan sobre la ola
            int n = wake.GetParticles(buf); if (n == 0) return;
            for (int i = 0; i < n; i++) { var p = buf[i].position; p.y = WaveField.Height(p.x, p.z) + .04f; buf[i].position = p; }
            wake.SetParticles(buf, n);
        }
    }
}
