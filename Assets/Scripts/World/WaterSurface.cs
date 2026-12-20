using UnityEngine;

namespace JetSkiRivals.World
{
    /// <summary>Superficie del agua: un disco de malla (fina cerca, gruesa lejos) que sigue a la cámara. Las olas las calcula el shader en el mundo, por eso el movimiento de la malla no se nota.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaterSurface : MonoBehaviour
    {
        public static WaterSurface Instance;
        public int segments = 96; public float growth = 1.06f, firstRadius = 4f; public int rings = 118;
        Mesh mesh;

        void Awake() { Instance = this; }
        void OnEnable() { Instance = this; Rebuild(Settings.Quality); }

        public void Rebuild(int quality)
        {
            var pr = Settings.Presets[Mathf.Clamp(quality, 0, Settings.Presets.Length - 1)]; int seg = pr.waterSeg; float gr = pr.waterGrowth; int rg = Mathf.CeilToInt(Mathf.Log(4000f / firstRadius) / Mathf.Log(gr));
            var verts = new Vector3[1 + rg * seg]; verts[0] = Vector3.zero; float r = firstRadius;
            for (int j = 0; j < rg; j++) { for (int s = 0; s < seg; s++) { float a = s * Mathf.PI * 2f / seg; verts[1 + j * seg + s] = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); } r *= gr; }
            var tris = new System.Collections.Generic.List<int>();
            for (int s = 0; s < seg; s++) { int a = 1 + s, b = 1 + (s + 1) % seg; tris.Add(0); tris.Add(a); tris.Add(b); }   // sentido horario visto desde arriba = cara frontal en Unity
            for (int j = 0; j < rg - 1; j++) for (int s = 0; s < seg; s++)
            {
                int a = 1 + j * seg + s, b = 1 + j * seg + (s + 1) % seg, c = 1 + (j + 1) * seg + s, d = 1 + (j + 1) * seg + (s + 1) % seg;
                tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
            }
            if (mesh == null) mesh = new Mesh { name = "AguaDisco" }; mesh.Clear(); mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; mesh.vertices = verts; mesh.triangles = tris.ToArray();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(9000, 200, 9000)); GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void Update() { WaveField.Tick(); Shader.SetGlobalFloat("_JSRWaveTime", (float)(WaveField.Time % 100000.0)); }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            var p = cam.transform.position; transform.position = new Vector3(Mathf.Round(p.x * 0.5f) * 2f, 0, Mathf.Round(p.z * 0.5f) * 2f);   // salto de 2 m: sin deslizamiento de vértices
        }
    }
}
