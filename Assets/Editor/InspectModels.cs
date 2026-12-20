using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Renderiza vistas de los modelos importados para revisar escala/orientación (sin abrir el editor gráfico).</summary>
public static class InspectModels
{
    [MenuItem("JetSkiRivals/Inspeccionar modelos")]
    public static void Run()
    {
        Directory.CreateDirectory("Screenshots");
        Shot("Assets/Art/JetSki/Entrada/model.glb", "Screenshots/insp_usuario.png");
    }

    static void Shot(string path, string png)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { Debug.LogError("NO CARGA " + path); return; }
        var go = Object.Instantiate(asset); var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        Debug.Log($"INSP {path}: tamaño {b.size} centro {b.center} renders {rs.Length} mats {rs[0].sharedMaterials.Length}");
        var sun = new GameObject("sol").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(40, 30, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.gray;
        var cam = new GameObject("cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.6f, .8f, .95f);
        var tex = new Texture2D(1800, 600, TextureFormat.RGB24, false);
        float d = b.size.magnitude * 1.1f; Vector3[] dirs = { Vector3.forward, Vector3.right, Vector3.up + Vector3.back * .01f };
        for (int i = 0; i < 3; i++)
        {
            cam.transform.position = b.center + dirs[i] * d; cam.transform.LookAt(b.center);
            var rt = new RenderTexture(600, 600, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(600, 600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 600, 600), 0, 0); t.Apply(); tex.SetPixels(i * 600, 0, 600, 600, t.GetPixels()); RenderTexture.active = null;
        }
        File.WriteAllBytes(png, tex.EncodeToPNG()); Object.DestroyImmediate(go); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(sun.gameObject);
    }
}
