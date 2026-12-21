using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using JetSkiRivals.Gameplay;

/// <summary>Arma la moto (MAREA R300) y deja el prefab visual listo; el piloto lo genera PilotRigs en tiempo de ejecución.</summary>
public static class ModelAssembler
{
    const string SkiGlb = "Assets/Art/JetSki/Entrada/model.glb", PilotDir = "Assets/Art/Pilot/";

    static Texture2D SavePng(Texture2D t, string path, bool normal = false, bool srgb = true)
    {
        File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; imp.sRGBTexture = srgb; imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Mat(string path, Color c, float smooth, float metal = 0, Texture2D baseMap = null, Texture2D normal = null, Texture2D metalMap = null, bool clip = false)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool create = m == null; if (create) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        if (baseMap) m.SetTexture("_BaseMap", baseMap);
        if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        if (metalMap) { m.SetTexture("_MetallicGlossMap", metalMap); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); }
        if (clip) { m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0); m.renderQueue = 2450; }
        if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Tex(string name, bool normal = false)
    {
        string p = PilotDir + "Textures/" + name; var imp = (TextureImporter)AssetImporter.GetAtPath(p);
        if (imp != null) { imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; imp.sRGBTexture = !normal; imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    const string MareaFbx = "Assets/Art/JetSki/Marea/MAREA_R300.fbx", MareaGen = "Assets/Art/JetSki/Marea/Generated/";
    struct Piece { public Mesh mesh; public int sub; public Matrix4x4 m; public string id; public float size; public string name; }

    static Texture2D GrainNormal()
    {
        string path = MareaGen + "grano_normal.png"; var ex = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (ex != null) return ex;
        const int N = 256; var h = new float[N, N]; var rnd = new System.Random(11);
        for (int k = 0; k < 3; k++) { int cells = 16 << k; var g = new float[cells + 1, cells + 1]; for (int y = 0; y <= cells; y++) for (int x = 0; x <= cells; x++) g[x, y] = (float)rnd.NextDouble();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float fx = x * cells / (float)N, fy = y * cells / (float)N; int ix = (int)fx, iy = (int)fy; float tx = fx - ix, ty = fy - iy; int jx = (ix + 1) % cells, jy = (iy + 1) % cells;
                h[x, y] += Mathf.Lerp(Mathf.Lerp(g[ix, iy], g[jx, iy], tx), Mathf.Lerp(g[ix, jy], g[jx, jy], tx), ty) / (1 << k); } }
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false); var px = new Color[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float dx = h[(x + 1) % N, y] - h[(x + N - 1) % N, y], dy = h[x, (y + 1) % N] - h[x, (y + N - 1) % N]; var n = new Vector3(-dx * 2.2f, -dy * 2.2f, 1f).normalized; px[y * N + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1); }
        t.SetPixels(px); t.Apply(); Directory.CreateDirectory(MareaGen); return SavePng(t, path, true, false);
    }

    static Material MareaMat(string id, Material src)
    {
        Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.gray);
        float smooth = .5f, metal = 0f; bool grain = false; Texture2D n = null;
        switch (id)
        {
            case "01": smooth = .9f; metal = .35f; break;                                   // pintura perlada del equipo
            case "02": smooth = .78f; break;                                                // blanco cerámico
            case "03": smooth = .5f; metal = .3f; break;                                    // grafito satinado
            case "04": smooth = .12f; grain = true; break;                                  // goma antideslizante
            case "05": smooth = .32f; grain = true; break;                                  // asiento con microtextura
            case "06": smooth = .78f; metal = 1f; break;                                    // aluminio cepillado
            case "07": smooth = .62f; metal = 1f; break;                                    // acero pavonado
            case "08": smooth = .55f; break;                                                // amarillo eléctrico
            case "09": smooth = .97f; c = new Color(c.r * .5f, c.g * .6f, c.b * .7f, 1f); break;   // cristal del instrumental
            case "10": smooth = .6f; break;                                                 // LCD
            case "11": smooth = .38f; metal = .25f; grain = true; break;                    // composite técnico
        }
        if (grain) n = GrainNormal();
        var m = Mat($"Assets/Materials/Marea_{id}.mat", c, smooth, metal, null, n);
        if (grain) { m.SetTextureScale("_BumpMap", new Vector2(5, 5)); m.SetFloat("_BumpScale", id == "04" ? 1.6f : .9f); }
        if (id == "10") { m.SetColor("_EmissionColor", new Color(0f, .85f, 1f) * 1.6f); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        if (id == "01") m.SetColor("_BaseColor", SkiVisual.Team[0]);
        EditorUtility.SetDirty(m); return m;
    }

    /// <summary>Agrupa los vértices en una rejilla de «cell» metros: reduce triángulos para los LOD lejanos y móviles.</summary>
    static Mesh Cluster(Mesh src, float cell, string name)
    {
        var v = src.vertices; var nrm = src.normals; var tri = src.triangles; var map = new Dictionary<long, int>(); var remap = new int[v.Length];
        var pos = new List<Vector3>(); var nn = new List<Vector3>(); var cnt = new List<int>(); var first = new List<Vector3>();
        for (int i = 0; i < v.Length; i++)
        {
            long ix = Mathf.FloorToInt(v[i].x / cell) + 1048576, iy = Mathf.FloorToInt(v[i].y / cell) + 1048576, iz = Mathf.FloorToInt(v[i].z / cell) + 1048576; long key = ix << 42 | iy << 21 | iz;
            if (!map.TryGetValue(key, out int id)) { id = pos.Count; map[key] = id; pos.Add(Vector3.zero); nn.Add(Vector3.zero); cnt.Add(0); first.Add(nrm[i]); }
            pos[id] += v[i]; nn[id] += nrm[i]; cnt[id]++; remap[i] = id;
        }
        for (int i = 0; i < pos.Count; i++) { pos[i] /= cnt[i]; nn[i] = nn[i].sqrMagnitude < .01f ? first[i] : nn[i].normalized; }
        var nt = new List<int>(); for (int t = 0; t < tri.Length; t += 3) { int a = remap[tri[t]], b = remap[tri[t + 1]], c = remap[tri[t + 2]]; if (a != b && b != c && a != c) { nt.Add(a); nt.Add(b); nt.Add(c); } }
        var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(pos); m.SetNormals(nn); m.SetTriangles(nt, 0); m.RecalculateBounds(); return m;
    }

    static Mesh SaveMesh(Mesh m) { Directory.CreateDirectory(MareaGen); string p = MareaGen + m.name + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return AssetDatabase.LoadAssetAtPath<Mesh>(p); }

    /// <summary>Construye la MAREA R300: sin el suelo de estudio, mallas fusionadas por material, tres LOD, proa hacia +Z.</summary>
    static void BuildMarea(Transform visual, float y0, List<Renderer> paint)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(MareaFbx); if (imp != null && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(MareaFbx); var inst = Object.Instantiate(src);
        foreach (var r0 in inst.GetComponentsInChildren<Renderer>(true)) if (r0.name.StartsWith("Suelo")) Object.DestroyImmediate(r0.gameObject);
        var M0 = Matrix4x4.TRS(new Vector3(0, y0, 0.06f), Quaternion.Euler(0, 90, 0), Vector3.one);   // proa −X → +Z, y centrado
        var pieces = new List<Piece>(); var mats = new Dictionary<string, Material>(); int srcTris = 0, cordTris = 0;
        foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var b = r.bounds.size; float size = Mathf.Max(b.x, Mathf.Max(b.y, b.z));
            var sm = r.sharedMaterials; for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
            {
                var mat = sm[Mathf.Min(s, sm.Length - 1)]; if (mat == null) continue; string id = mat.name.Length >= 2 ? mat.name.Substring(0, 2) : "00"; if (!char.IsDigit(id[0])) continue;   // descarta el material de estudio
                if (!mats.ContainsKey(id)) mats[id] = MareaMat(id, mat);
                int t = (int)(mf.sharedMesh.GetIndexCount(s) / 3); srcTris += t;
                if (r.name.Contains("Cordón") || r.name.Contains("Cordon")) { cordTris += t; continue; }   // cable espiral: 61 mil triángulos para una pieza minúscula
                pieces.Add(new Piece { mesh = mf.sharedMesh, sub = s, m = M0 * r.transform.localToWorldMatrix, id = id, size = size, name = r.name });
            }
        }
        Object.DestroyImmediate(inst);
        var body = new GameObject("Cuerpo").transform; body.SetParent(visual, false); var lods = new Renderer[3][]; var lodTris = new int[3]; float[] minSize = { 0f, .07f, .25f }; float[] cell = { 0f, .014f, .05f };
        var groups = new SortedDictionary<string, List<Piece>>(); foreach (var pc in pieces) { if (!groups.ContainsKey(pc.id)) groups[pc.id] = new List<Piece>(); groups[pc.id].Add(pc); }
        for (int L = 0; L < 3; L++)
        {
            var go = new GameObject("LOD" + L).transform; go.SetParent(body, false); var list = new List<Renderer>();
            foreach (var kv in groups)
            {
                var ci = new List<CombineInstance>(); foreach (var pc in kv.Value) if (pc.size >= minSize[L]) ci.Add(new CombineInstance { mesh = pc.mesh, subMeshIndex = pc.sub, transform = pc.m });
                if (ci.Count == 0) continue;
                var mesh = new Mesh { name = $"Marea_L{L}_{kv.Key}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.CombineMeshes(ci.ToArray(), true, true, false);
                if (L > 0) mesh = Cluster(mesh, cell[L], $"Marea_L{L}_{kv.Key}"); else mesh.RecalculateBounds();
                mesh = SaveMesh(mesh); lodTris[L] += mesh.triangles.Length / 3;
                var part = new GameObject("M" + kv.Key); part.transform.SetParent(go, false); part.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = part.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[kv.Key]; mr.receiveShadows = true; list.Add(mr);
                if (kv.Key == "01") paint.Add(mr);
            }
            lods[L] = list.ToArray();
        }
        var lg = body.gameObject.AddComponent<LODGroup>(); lg.fadeMode = LODFadeMode.None;
        lg.SetLODs(new[] { new LOD(.2f, lods[0]), new LOD(.07f, lods[1]), new LOD(.022f, lods[2]) }); lg.RecalculateBounds();
        Debug.Log($"MAREA integrada: {srcTris} tris originales → LOD0 {lodTris[0]} | LOD1 {lodTris[1]} | LOD2 {lodTris[2]} (cordón espiral omitido: {cordTris}); {mats.Count} materiales, renderers por LOD {lods[0].Length}/{lods[1].Length}/{lods[2].Length}");
    }

    static Material FxMat(string name, bool additive, float soft, float core)
    {
        string path = $"Assets/Materials/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool create = m == null; if (create) m = new Material(Shader.Find("JetSkiRivals/Particula"));
        m.SetFloat("_Dst", additive ? 1 : 10); m.SetFloat("_Soft", soft); m.SetFloat("_Core", core); if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m;
    }


    public static Transform Build(Transform skiRoot)
    {
        var visual = new GameObject("Visual").transform; visual.SetParent(skiRoot, false);
        const float Y0 = -0.78f;   // línea de flotación a ~33 cm del fondo del casco: cubierta ~60 cm sobre el agua

        // ---- moto: MAREA R300 del usuario (proa +Z). El color de equipo pinta la pintura perlada (material 01) ----
        var paint = new List<Renderer>(); BuildMarea(visual, Y0, paint);
        var sv = visual.gameObject.AddComponent<SkiVisual>(); sv.hood = paint.ToArray(); sv.stripe = new Renderer[0]; sv.root = skiRoot;

        // ---- puntos de contacto (coordenadas locales de la moto, proa +Z) ----
        Transform T(string n, Vector3 p) { var g = new GameObject(n).transform; g.SetParent(visual, false); g.localPosition = p; return g; }
        var seat = T("AsientoCadera", new Vector3(0, 0.33f, -0.30f)); var gripL = T("ManoIzq", new Vector3(-0.40f, 0.50f, 0.44f)); var gripR = T("ManoDer", new Vector3(0.40f, 0.50f, 0.44f));
        var footL = T("PieIzq", new Vector3(-0.38f, 0.17f, -0.55f)); var footR = T("PieDer", new Vector3(0.38f, 0.17f, -0.55f));

        // ---- piloto: personaje de dibujos armado en el momento por PilotRigs (el «look» elige cuerpo, ropa, peinado y accesorios) ----
        var pr = visual.gameObject.AddComponent<PilotRigs>(); pr.seat = seat; pr.gripL = gripL; pr.gripR = gripR; pr.footL = footL; pr.footR = footR; sv.pilot = pr; sv.vest = new Renderer[0];

        // ---- efectos: llama del turbo en la tobera trasera, chorro, espuma de proa, estela y faro ----
        skiRoot.gameObject.AddComponent<SkiAudio>();
        var fx = skiRoot.gameObject.AddComponent<SkiFx>(); fx.glow = FxMat("FX_Aditivo", true, 1.5f, 1.2f); fx.soft = FxMat("FX_Normal", false, 1.1f, 0f);
        fx.nozzle = T("Tobera", new Vector3(0, -0.34f, -1.86f)); fx.nozzle.localRotation = Quaternion.identity; fx.bow = T("ProaAgua", new Vector3(0, -0.34f, 1.70f));
        return visual;
    }
}
