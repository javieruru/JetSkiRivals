using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class InspectMarea
{
    public static void Run()
    {
        Directory.CreateDirectory("Screenshots");
        const string path = "Assets/Art/JetSki/Marea/MAREA_R300.fbx";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (asset == null) { Debug.LogError("NO CARGA " + path); return; }
        var go = Object.Instantiate(asset); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
        foreach (var r0 in go.GetComponentsInChildren<Renderer>()) if (r0.name.StartsWith("Suelo")) Object.DestroyImmediate(r0.gameObject);
        var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        int tris = 0; foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) tris += mf.sharedMesh.triangles.Length / 3; foreach (var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>()) tris += sk.sharedMesh.triangles.Length / 3;
        Debug.Log($"MAREA raiz rot {go.transform.rotation.eulerAngles} scale {go.transform.localScale} tamaño {b.size:F2} centro {b.center:F2} min {b.min:F2} max {b.max:F2} renders {rs.Length} tris {tris}");
        var seen = new System.Collections.Generic.Dictionary<string, int>(); var sb = new StringBuilder();
        foreach (var r in rs) foreach (var m in r.sharedMaterials) { if (m == null) continue; seen[m.name] = (seen.ContainsKey(m.name) ? seen[m.name] : 0) + 1; }
        var done = new System.Collections.Generic.HashSet<string>();
        foreach (var r in rs) foreach (var m in r.sharedMaterials)
        {
            if (m == null || !done.Add(m.name)) continue; Color c = m.HasProperty("_Color") ? m.GetColor("_Color") : (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.magenta);
            Debug.Log($"MAREA mat '{m.name}' shader {m.shader.name} color {c} usos {seen[m.name]} metal {(m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1):F2} smooth {(m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : -1):F2} tex {(m.HasProperty("_MainTex") && m.GetTexture("_MainTex") ? m.GetTexture("_MainTex").name : "-")}");
        }
        // piezas grandes con su material, para ubicar capó/asiento/casco
        var list = new System.Collections.Generic.List<Renderer>(rs); list.Sort((x, y) => y.bounds.size.sqrMagnitude.CompareTo(x.bounds.size.sqrMagnitude));
        for (int i = 0; i < Mathf.Min(22, list.Count); i++) { var r = list[i]; Debug.Log($"MAREA pieza '{r.name}' mat '{(r.sharedMaterial ? r.sharedMaterial.name : "-")}' centro {r.bounds.center:F2} tam {r.bounds.size:F2}"); }
        int tFine = 0, tMid = 0, tBig = 0, nFine = 0, nMid = 0, nBig = 0; var byName = new System.Collections.Generic.Dictionary<string, Vector2Int>();
        foreach (var r in rs)
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf == null) continue; int t = mf.sharedMesh.triangles.Length / 3; float mx = Mathf.Max(r.bounds.size.x, Mathf.Max(r.bounds.size.y, r.bounds.size.z));
            if (mx < 0.07f) { tFine += t; nFine++; } else if (mx < 0.25f) { tMid += t; nMid++; } else { tBig += t; nBig++; }
            string key = System.Text.RegularExpressions.Regex.Replace(r.name, @"[\. ]?\d+$", ""); key = System.Text.RegularExpressions.Regex.Replace(key, @"\.\d+$", ""); byName[key] = byName.ContainsKey(key) ? new Vector2Int(byName[key].x + 1, byName[key].y + t) : new Vector2Int(1, t);
        }
        Debug.Log($"MAREA tamanos: finas(<7cm) {nFine} piezas {tFine} tris | medias(<25cm) {nMid} piezas {tMid} tris | grandes {nBig} piezas {tBig} tris");
        var keys = new System.Collections.Generic.List<string>(byName.Keys); keys.Sort((x, y) => byName[y].y.CompareTo(byName[x].y));
        for (int i = 0; i < Mathf.Min(25, keys.Count); i++) Debug.Log($"MAREA grupo '{keys[i]}' x{byName[keys[i]].x} tris {byName[keys[i]].y}");
        var sun = new GameObject("sol").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(40, 30, 0); sun.intensity = 1.2f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .55f, .55f);
        var cam = new GameObject("cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.6f, .8f, .95f);
        var tex = new Texture2D(2400, 600, TextureFormat.RGB24, false); float d = b.size.magnitude * 1.0f;
        Vector3[] dirs = { new Vector3(1, .35f, -1).normalized, Vector3.right, Vector3.up + Vector3.back * .01f, new Vector3(-1, .3f, 1).normalized };
        for (int i = 0; i < 4; i++)
        {
            cam.transform.position = b.center + dirs[i] * d; cam.transform.LookAt(b.center);
            var rt = new RenderTexture(600, 600, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(600, 600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 600, 600), 0, 0); t.Apply(); tex.SetPixels(i * 600, 0, 600, 600, t.GetPixels()); RenderTexture.active = null;
        }
        File.WriteAllBytes("Screenshots/insp_marea.png", tex.EncodeToPNG());
    }
}
