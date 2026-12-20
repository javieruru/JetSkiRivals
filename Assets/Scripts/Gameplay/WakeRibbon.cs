using System.Collections.Generic;
using UnityEngine;
using JetSkiRivals.World;

namespace JetSkiRivals.Gameplay
{
    /// <summary>Estela blanca de verdad: una cinta de espuma que queda sobre el agua detrás de la moto, siguiendo cada curva. Con velocidad se vuelve más ancha, más blanca y más larga (hasta unos 5 s de recorrido),
    /// y se abre en V como la que deja un casco. En el aire no hay espuma: la cinta se corta y se vuelve a pegar al caer. La cinta se apoya en la altura real de las olas (WaveField).
    /// Se dibuja con el shader «JetSkiRivals/Estela» (Resources/JSRFx). Cada moto tiene la suya; es una malla chica que se rearma en cada fotograma.</summary>
    public class WakeRibbon : MonoBehaviour
    {
        const int Max = 110; const float Step = .05f;
        struct P { public Vector3 pos, right; public float t, str, spd; }
        readonly List<P> pts = new List<P>(Max + 2);
        Mesh mesh; GameObject go; Material mat; float acc;
        Vector3[] vert = new Vector3[(Max + 2) * 2]; Color32[] col = new Color32[(Max + 2) * 2]; Vector2[] uv = new Vector2[(Max + 2) * 2]; int[] tri = new int[(Max + 1) * 6];

        /// <summary>Las fija SkiFx cada fotograma: velocidad 0..1, si está sobre el agua, intensidad extra (turbo, aterrizaje) y si se dibuja.</summary>
        [HideInInspector] public Color32 tint = new Color32(255, 255, 255, 255);   // color de la estela (tienda)
        [HideInInspector] public float spd01, boost; [HideInInspector] public bool onWater, visible = true; [HideInInspector] public float strengthScale = 1f;
        float lastLand;

        static Material shared;
        public static Material Mat { get { if (shared != null) return shared; var sh = Shader.Find("JetSkiRivals/Estela"); if (sh == null) return null; return shared = new Material(sh) { name = "Estela", renderQueue = 3000 }; } }

        void Awake()
        {
            mat = Mat; if (mat == null) { enabled = false; return; }
            go = new GameObject("EstelaCinta"); go.layer = gameObject.layer;
            var mf = go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            mesh = new Mesh { name = "Estela" }; mesh.MarkDynamic(); mf.sharedMesh = mesh;
            for (int i = 0; i < Max + 1; i++) { int a = i * 2; int k = i * 6; tri[k] = a; tri[k + 1] = a + 2; tri[k + 2] = a + 1; tri[k + 3] = a + 1; tri[k + 4] = a + 2; tri[k + 5] = a + 3; }
        }

        void OnDestroy() { if (go != null) Destroy(go); if (mesh != null) Destroy(mesh); }
        void OnDisable() { if (go != null) go.SetActive(false); }
        void OnEnable() { if (go != null) go.SetActive(true); }

        /// <summary>Un golpe fuerte de espuma (aterrizaje): los puntos recientes se ponen a toda fuerza.</summary>
        public void Splash(float amount) { lastLand = Time.time; for (int i = Mathf.Max(0, pts.Count - 6); i < pts.Count; i++) { var p = pts[i]; p.str = Mathf.Max(p.str, Mathf.Clamp01(amount)); pts[i] = p; } }

        Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }

        void LateUpdate()
        {
            if (mesh == null) return;
            if (!visible) { mesh.Clear(); pts.Clear(); return; }
            float dt = Time.deltaTime; float now = Time.time; var f = Flat(transform.forward); var r = new Vector3(f.z, 0, -f.x);
            acc += dt; if (acc > .25f) acc = .25f;
            while (acc >= Step)
            {
                acc -= Step;
                float s = onWater ? Mathf.Clamp01((spd01 - .06f) * 1.5f) * (.75f + .25f * boost) * strengthScale : 0f;
                pts.Add(new P { pos = transform.position - f * 1.25f, right = r, t = now, str = s, spd = spd01 });
                if (pts.Count > Max) pts.RemoveAt(0);
            }
            float life = Mathf.Lerp(1.6f, 4.8f, spd01);
            while (pts.Count > 0 && now - pts[0].t > life * 1.2f) pts.RemoveAt(0);
            int n = pts.Count; if (n < 1) { mesh.Clear(); return; }

            // cinta: del punto vivo (en la moto, edad 0) hasta el más viejo
            int vi = 0; float sNow = onWater ? Mathf.Clamp01((spd01 - .06f) * 1.5f) * (.75f + .25f * boost) * strengthScale : 0f;
            void Put(Vector3 pos, Vector3 right, float age01, float ageS, float str, float sp)
            {
                float half = (.45f + .35f * sp + ageS * (.5f + 1.5f * sp)) * .5f * (1f + .5f * boost); half = Mathf.Min(half, 7f);
                var a = pos - right * half; var b = pos + right * half;
                a.y = WaveField.Height(a.x, a.z) + .08f; b.y = WaveField.Height(b.x, b.z) + .08f;
                byte al = (byte)(Mathf.Clamp01(str) * 255f);
                vert[vi] = a; uv[vi] = new Vector2(-1f, age01); col[vi] = new Color32(tint.r, tint.g, tint.b, al); vi++;
                vert[vi] = b; uv[vi] = new Vector2(1f, age01); col[vi] = new Color32(tint.r, tint.g, tint.b, al); vi++;
            }
            Put(transform.position - f * 1.1f, r, 0f, 0f, sNow, spd01);
            int count = 1;
            for (int i = n - 1; i >= 0 && count < Max + 1; i--)
            {
                var p = pts[i]; float age = now - p.t; float a01 = Mathf.Clamp01(age / (life * 1.2f));
                Put(p.pos, p.right, a01, age, p.str * (1f - a01 * .25f), p.spd); count++;
            }
            if (count < 2) { mesh.Clear(); return; }
            mesh.Clear(); mesh.SetVertices(vert, 0, vi); mesh.SetUVs(0, uv, 0, vi); mesh.SetColors(col, 0, vi);   // Clear: si hay menos vértices que el cuadro anterior, Unity se queja de los arreglos viejos
            mesh.SetTriangles(tri, 0, (count - 1) * 6, 0, false); mesh.bounds = new Bounds(transform.position, new Vector3(400, 40, 400));
        }
    }
}
