using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using JetSkiRivals.Gameplay;

/// <summary>Arma la moto (CC0, Mint) y el piloto (CC0, Quaternius) con ropa generada, y deja el prefab visual listo.</summary>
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

    /// <summary>Estampado tropical procedural (bermudas): base turquesa con hojas y flores.</summary>
    static Texture2D PrintTexture()
    {
        var t = new Texture2D(512, 512, TextureFormat.RGBA32, false); var rnd = new System.Random(7);
        var bg = new Color(.03f, .55f, .62f); var px = new Color[512 * 512]; for (int i = 0; i < px.Length; i++) px[i] = bg;
        Color[] pal = { new Color(1f, .45f, .1f), new Color(1f, .85f, .2f), new Color(.95f, .95f, .95f), new Color(.1f, .75f, .35f), new Color(.95f, .25f, .45f) };
        for (int k = 0; k < 70; k++)
        {
            int cx = rnd.Next(512), cy = rnd.Next(512); float rad = 14 + rnd.Next(22); var col = pal[rnd.Next(pal.Length)]; float ang = (float)rnd.NextDouble() * 6.28f; bool leaf = rnd.Next(3) == 0;
            for (int y = -45; y <= 45; y++) for (int x = -45; x <= 45; x++)
            {
                float ux = x * Mathf.Cos(ang) + y * Mathf.Sin(ang), uy = -x * Mathf.Sin(ang) + y * Mathf.Cos(ang);
                bool inside = leaf ? (ux * ux) / (rad * rad * 1.6f) + (uy * uy) / (rad * rad * .2f) < 1 : (ux * ux + uy * uy) < rad * rad * (.55f + .45f * Mathf.Cos(5 * Mathf.Atan2(uy, ux)) * Mathf.Cos(5 * Mathf.Atan2(uy, ux)));
                if (inside) px[((cy + y + 512) % 512) * 512 + (cx + x + 512) % 512] = leaf ? new Color(.1f, .7f, .3f) : col;
            }
        }
        t.SetPixels(px); t.Apply(); Directory.CreateDirectory(PilotDir + "Generated"); return SavePng(t, PilotDir + "Generated/estampado_bermudas.png");
    }

    static Mesh Garment(SkinnedMeshRenderer body, System.Func<Vector3, string, bool> keep, float offset, string assetName, float zLo = float.NaN, float zHi = float.NaN, string[] banned = null)
    {
        var m = body.sharedMesh; var v = m.vertices; var n = m.normals; var uv = m.uv; var bw = m.boneWeights; var tri = m.triangles; var bones = body.bones;
        var ok = new bool[v.Length]; var bad = new bool[v.Length]; bool clamp = !float.IsNaN(zLo);
        for (int i = 0; i < v.Length; i++)
        {
            int bi = bw[i].boneIndex0; float w = bw[i].weight0; if (bw[i].weight1 > w) { bi = bw[i].boneIndex1; w = bw[i].weight1; }
            ok[i] = keep(v[i], bones[bi].name); bad[i] = false; if (banned != null) foreach (var bb in banned) if (bones[bi].name.Contains(bb)) bad[i] = true;
        }
        var map = new int[v.Length]; for (int i = 0; i < map.Length; i++) map[i] = -1; var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nuv = new List<Vector2>(); var nbw = new List<BoneWeight>(); var nt = new List<int>();
        for (int t = 0; t < tri.Length; t += 3)
        {
            if (clamp)
            {
                bool any = false, none = true; for (int k = 0; k < 3; k++) { int i = tri[t + k]; if (ok[i]) any = true; if (bad[i] || v[i].z < zLo - .12f || v[i].z > zHi + .12f) none = false; }
                if (!(any && none)) continue;
            }
            else if (!(ok[tri[t]] && ok[tri[t + 1]] && ok[tri[t + 2]])) continue;
            for (int k = 0; k < 3; k++) { int i = tri[t + k]; if (map[i] < 0) { map[i] = nv.Count; var pv = v[i]; if (clamp) pv.z = Mathf.Clamp(pv.z, zLo, zHi); nv.Add(pv + n[i] * offset); nn.Add(n[i]); nuv.Add(uv[i]); nbw.Add(bw[i]); } nt.Add(map[i]); }
        }
        // descarta fragmentos sueltos: se sueldan los vértices por posición y solo quedan las piezas grandes
        if (clamp && nt.Count > 0)
        {
            var key = new Dictionary<Vector3Int, int>(); var uf = new int[nv.Count]; for (int i = 0; i < uf.Length; i++) uf[i] = i;
            System.Func<int, int> find = null; find = x => uf[x] == x ? x : (uf[x] = find(uf[x]));
            for (int i = 0; i < nv.Count; i++) { var k = new Vector3Int(Mathf.RoundToInt(nv[i].x * 400f), Mathf.RoundToInt(nv[i].y * 400f), Mathf.RoundToInt(nv[i].z * 400f)); if (key.TryGetValue(k, out int j)) uf[find(i)] = find(j); else key[k] = i; }
            for (int t = 0; t < nt.Count; t += 3) { uf[find(nt[t + 1])] = find(nt[t]); uf[find(nt[t + 2])] = find(nt[t]); }
            var cnt = new Dictionary<int, int>(); for (int t = 0; t < nt.Count; t += 3) { int r = find(nt[t]); cnt[r] = cnt.TryGetValue(r, out int c) ? c + 1 : 1; }
            int best = 0; foreach (var kv in cnt) best = Mathf.Max(best, kv.Value);
            var nt2 = new List<int>(); for (int t = 0; t < nt.Count; t += 3) if (cnt[find(nt[t])] >= best * .25f) { nt2.Add(nt[t]); nt2.Add(nt[t + 1]); nt2.Add(nt[t + 2]); }
            Debug.Log($"ROPA {assetName}: {cnt.Count} piezas, se descartan {(nt.Count - nt2.Count) / 3} triángulos sueltos"); nt = nt2;
        }
        var g = new Mesh { name = assetName }; g.SetVertices(nv); g.SetNormals(nn); g.SetUVs(0, nuv); g.boneWeights = nbw.ToArray(); g.bindposes = m.bindposes; g.SetTriangles(nt, 0); g.RecalculateBounds();
        Directory.CreateDirectory(PilotDir + "Generated"); string path = PilotDir + "Generated/" + assetName + ".asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(g, path);
        Debug.Log($"ROPA {assetName}: {nv.Count} vértices, {nt.Count / 3} triángulos");
        return g;
    }

    static GameObject AddSkinned(Transform parent, string name, SkinnedMeshRenderer like, Mesh mesh, Material mat)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); var r = go.AddComponent<SkinnedMeshRenderer>();
        r.sharedMesh = mesh; r.sharedMaterial = mat; r.bones = like.bones; r.rootBone = like.rootBone; r.localBounds = like.localBounds; r.updateWhenOffscreen = false; return go;
    }

    // ======================= MAREA R300 (modelo del usuario) =======================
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


    // =========================================================== pilotos ===========================================================
    static float maleH;

    struct HairSrc { public SkinnedMeshRenderer smr; public Mesh mesh; public Matrix4x4 headBind; public string matName; }

    static HairSrc AddHair(GameObject pilot, SkinnedMeshRenderer bodyR, string fbxFile, string goName, Material mat, bool addRenderer = true)
    {
        var res = new HairSrc(); var hairFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PilotDir + fbxFile); if (hairFbx == null) { Debug.LogWarning("Falta " + fbxFile); return res; }
        var h = Object.Instantiate(hairFbx); var hs = h.GetComponentInChildren<SkinnedMeshRenderer>(); var byName = new Dictionary<string, Transform>(); foreach (var bn in bodyR.bones) byName[bn.name] = bn;
        var hb = new Transform[hs.bones.Length]; res.headBind = Matrix4x4.identity; for (int i = 0; i < hb.Length; i++) { byName.TryGetValue(hs.bones[i].name, out hb[i]); if (hs.bones[i].name == "Head") res.headBind = hs.sharedMesh.bindposes[i]; }
        res.mesh = hs.sharedMesh; res.matName = hs.sharedMaterial != null ? hs.sharedMaterial.name : "?";
        if (addRenderer)
        {
            var go = new GameObject(goName); go.transform.SetParent(pilot.transform, false); var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = hs.sharedMesh; r.bones = hb; r.rootBone = bodyR.rootBone; r.sharedMaterial = mat; r.localBounds = bodyR.localBounds; go.SetActive(false); res.smr = r;
        }
        Object.DestroyImmediate(h); return res;
    }

    static Mesh Shell(string name, Mesh src, Matrix4x4 bind, System.Func<Vector3, float> lo, float hi, float off)
    {
        var v = src.vertices; var n = src.normals; var tri = src.triangles; var lov = new float[v.Length]; for (int i = 0; i < v.Length; i++) lov[i] = lo(v[i]);
        var map = new int[v.Length]; for (int i = 0; i < map.Length; i++) map[i] = -1; var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<int>();
        for (int t = 0; t < tri.Length; t += 3)
        {
            bool any = false, near = true; for (int k = 0; k < 3; k++) { int i = tri[t + k]; if (v[i].z >= lov[i] && v[i].z <= hi) any = true; if (v[i].z < lov[i] - .08f || v[i].z > hi + .08f) near = false; }
            if (!(any && near)) continue;
            for (int k = 0; k < 3; k++) { int i = tri[t + k]; if (map[i] < 0) { map[i] = nv.Count; var pv = v[i]; pv.z = Mathf.Clamp(pv.z, lov[i], hi); nv.Add(bind.MultiplyPoint3x4(pv + n[i] * off)); nn.Add(bind.MultiplyVector(n[i]).normalized); } nt.Add(map[i]); }
        }
        var m = new Mesh { name = name }; m.SetVertices(nv); m.SetNormals(nn); m.SetTriangles(nt, 0); m.RecalculateBounds(); return SavePilotMesh(m);
    }
    static Mesh SavePilotMesh(Mesh m)
    {
        Directory.CreateDirectory(PilotDir + "Generated"); string path = PilotDir + "Generated/" + m.name + ".asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); return m;
    }

    sealed class MB
    {
        public List<Vector3> v = new List<Vector3>(); public List<int> t = new List<int>(); Matrix4x4 bind;
        public MB(Matrix4x4 b) { bind = b; }
        int P(Vector3 p) { v.Add(bind.MultiplyPoint3x4(p)); return v.Count - 1; }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int i = P(a), j = P(b), k = P(c), l = P(d); t.AddRange(new[] { i, j, k, i, k, l }); }
        public void Bar(Vector3 p0, Vector3 p1, float w, float h, Vector3 up)
        {
            Vector3 d = (p1 - p0).normalized, s = Vector3.Cross(d, up).normalized * w, u = Vector3.Cross(s, d).normalized * h;
            Vector3[] c = { p0 - s - u, p0 + s - u, p0 + s + u, p0 - s + u, p1 - s - u, p1 + s - u, p1 + s + u, p1 - s + u };
            Quad(c[0], c[1], c[2], c[3]); Quad(c[5], c[4], c[7], c[6]); Quad(c[4], c[0], c[3], c[7]); Quad(c[1], c[5], c[6], c[2]); Quad(c[3], c[2], c[6], c[7]); Quad(c[4], c[5], c[1], c[0]);
        }
        public void Disc(Vector3 c, Vector3 ax, Vector3 ay, float rx, float ry, int seg = 20)
        {
            int ci = P(c); int first = v.Count; for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2 / seg; P(c + ax * Mathf.Cos(a) * rx + ay * Mathf.Sin(a) * ry); }
            for (int i = 0; i < seg; i++) { t.Add(ci); t.Add(first + i); t.Add(first + (i + 1) % seg); }
        }
        public void Ring(Vector3 c, Vector3 ax, Vector3 ay, float rx, float ry, float w, int seg = 20)
        {
            for (int i = 0; i < seg; i++) { float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; Vector3 p0 = c + ax * Mathf.Cos(a0) * rx + ay * Mathf.Sin(a0) * ry, p1 = c + ax * Mathf.Cos(a1) * rx + ay * Mathf.Sin(a1) * ry; Bar(p0, p1, w, w, Vector3.Cross(ax, ay)); }
        }
        public Mesh Build(string name) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return SavePilotMesh(m); }
    }

    static GameObject Rigid(Transform parent, string name, Mesh mesh, Material mat)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.SetActive(false); return go;
    }

    static PilotRigs.Rig BuildRig(Transform visual, bool female, Material hair1, Material hair2, Material print, Material solid, Transform seat, Transform gripL, Transform gripR, Transform footL, Transform footR)
    {
        string g = female ? "Female" : "Male", tag = female ? "F" : "M";
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(PilotDir + $"Superhero_{g}_FullBody.fbx");
        var pilot = Object.Instantiate(fbx); pilot.name = "Piloto" + tag; pilot.transform.SetParent(visual, false); pilot.transform.localRotation = Quaternion.Euler(0, 180, 0);
        SkinnedMeshRenderer bodyR = null, eyesR = null, browR = null; int best = -1;
        foreach (var sm in pilot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string n = sm.name.ToLowerInvariant(); Debug.Log($"PILOTO {tag}: malla '{sm.name}' vértices {sm.sharedMesh.vertexCount} límites {sm.sharedMesh.bounds.size}");
            if (n.Contains("eyebrow")) browR = sm; else if (n.Contains("eye")) eyesR = sm; else if (sm.sharedMesh.vertexCount > best) { best = sm.sharedMesh.vertexCount; bodyR = sm; }
        }
        float h = bodyR.sharedMesh.bounds.size.z; if (!female) maleH = h; float ratio = maleH > 0 ? h / maleH : 1f; float baseScale = female ? .93f / ratio * .955f : .93f;
        pilot.transform.localScale = Vector3.one * baseScale; Debug.Log($"PILOTO {tag}: altura {h:F3} escala {baseScale:F3}");
        var skinL = Mat($"Assets/Materials/Piloto{tag}PielClara.mat", Color.white, .35f, 0, Tex(female ? "T_Superhero_Female_Light.png" : "T_Superhero_Male_Ligh.png"), Tex($"T_Superhero_{g}_Normal.png", true));
        var skinD = Mat($"Assets/Materials/Piloto{tag}PielOscura.mat", Color.white, .35f, 0, Tex(female ? "T_Superhero_Female_Dark.png" : "T_Superhero_Male_Dark.png"), Tex($"T_Superhero_{g}_Normal.png", true));
        bodyR.sharedMaterial = skinL; if (eyesR) eyesR.localBounds = bodyR.localBounds; if (browR) browR.localBounds = bodyR.localBounds; if (eyesR) eyesR.sharedMaterial = Mat("Assets/Materials/PilotoOjos.mat", Color.white, .8f, 0, Tex("T_Eye_Brown.png")); if (browR) browR.sharedMaterial = hair1;

        var rig = new PilotRigs.Rig { root = pilot, body = bodyR, brows = browR, skinLight = skinL, skinDark = skinD, shortsPrint = print, shortsSolid = solid, baseScale = baseScale, skinGain = female ? 1.14f : 1f };
        // ---- peinados (se re-vinculan al mismo esqueleto por nombre de hueso) ----
        string[] files = { null, female ? "Hair_BuzzedFemale.fbx" : "Hair_Buzzed.fbx", "Hair_SimpleParted.fbx", "Hair_Long.fbx", "Hair_Buns.fbx" }; string[] gos = { null, "Rapado", "Peinado", "Largo", "Rodetes" };
        HairSrc buzz = default;
        for (int i = 1; i < files.Length; i++)
        {
            var hsrc = AddHair(pilot, bodyR, files[i], "Pelo_" + gos[i], hair1); Debug.Log($"PILOTO {tag}: peinado {gos[i]} usa material '{hsrc.matName}'");
            if (hsrc.smr != null) { if (hsrc.matName.Contains("2")) hsrc.smr.sharedMaterial = hair2; rig.hair[i] = hsrc.smr; }
            if (i == 1) buzz = hsrc;
        }
        if (!female) { var bs = AddHair(pilot, bodyR, "Hair_Beard.fbx", "Barba", hair1); if (bs.matName.Contains("2") && bs.smr) bs.smr.sharedMaterial = hair2; rig.beard = bs.smr; Debug.Log($"PILOTO {tag}: barba usa '{bs.matName}'"); }

        // ---- ropa generada sobre el cuerpo ----
        float q = ratio;
        var shortsMesh = Garment(bodyR, (p, bn) => p.z > .60f * q && p.z < 1.02f * q && !bn.Contains("foot") && !bn.Contains("ball") && !bn.Contains("calf"), 0.010f, "Bermudas" + tag, .60f * q, 1.02f * q, new[] { "foot", "ball", "calf", "spine" });
        var vestMesh = Garment(bodyR, (p, bn) => p.z > 1.03f * q && p.z < 1.42f * q && (bn.StartsWith("spine") || bn == "pelvis" || (bn.StartsWith("clavicle") && Mathf.Abs(p.x) < .15f * q)), 0.022f, "Chaleco" + tag, 1.03f * q, 1.42f * q, new[] { "upperarm", "lowerarm", "hand", "neck", "head", "thigh", "calf", "foot" });
        rig.shorts = AddSkinned(pilot.transform, "Bermudas", bodyR, shortsMesh, print).GetComponent<SkinnedMeshRenderer>();
        rig.vest = AddSkinned(pilot.transform, "Chaleco", bodyR, vestMesh, Mat("Assets/Materials/Chaleco.mat", new Color(1f, .38f, .05f), .3f)).GetComponent<SkinnedMeshRenderer>();

        // ---- accesorios rígidos en el hueso de la cabeza: se construyen a partir del cráneo del pelo rapado y de la posición de los ojos ----
        Transform head = null; foreach (var tr in pilot.GetComponentsInChildren<Transform>(true)) if (tr.name == "Head") head = tr;
        if (buzz.mesh != null && eyesR != null && head != null)
        {
            var bb = buzz.mesh.bounds; var eb = eyesR.sharedMesh.bounds; Vector3 hc = bb.center, ec = eb.center; Vector3 f = ec - hc; f.z = 0; f.Normalize(); Vector3 rg = new Vector3(f.y, -f.x, 0), up = Vector3.forward;
            float zE = ec.z, zTop = bb.max.z; Debug.Log($"PILOTO {tag}: cabeza centro {hc} ojos {ec} adelante {f} zTop {zTop:F3}");
            // ojos izquierdo y derecho
            Vector3 eL = Vector3.zero, eR = Vector3.zero; int nL = 0, nR = 0; foreach (var vv in eyesR.sharedMesh.vertices) { if (Vector3.Dot(vv - ec, rg) > 0) { eL += vv; nL++; } else { eR += vv; nR++; } } eL /= Mathf.Max(1, nL); eR /= Mathf.Max(1, nR);
            float rad = 0; int cnt = 0; foreach (var vv in buzz.mesh.vertices) if (Mathf.Abs(vv.z - (zE + .04f)) < .012f) { var d = vv - hc; d.z = 0; rad += d.magnitude; cnt++; } rad = cnt > 0 ? rad / cnt : .085f; Debug.Log($"PILOTO {tag}: radio de cabeza {rad:F3}");
            Matrix4x4 bind = buzz.headBind; var shellMat = Mat($"Assets/Materials/Casco.mat", Color.white, .70f, .15f); shellMat.SetFloat("_Cull", 0);
            var capMat = Mat("Assets/Materials/Gorra.mat", Color.white, .30f); capMat.SetFloat("_Cull", 0); var bandMat = Mat("Assets/Materials/Vincha.mat", Color.white, .20f); bandMat.SetFloat("_Cull", 0);
            var glassMat = Mat("Assets/Materials/Lentes.mat", new Color(.01f, .014f, .02f), .9f, .35f); glassMat.SetFloat("_Cull", 0); foreach (var mm in new[] { shellMat, capMat, bandMat, glassMat }) EditorUtility.SetDirty(mm);
            // casco: cráneo + nuca y orejas, abierto por delante
            var helmet = Shell("Casco" + tag, buzz.mesh, bind, p => { float back = Vector3.Dot(p - hc, f); return zE + .02f - .095f * Mathf.Clamp01(-back / .05f); }, 9f, .030f);
            rig.hats[2] = Rigid(head, "Casco", helmet, shellMat);
            // gorra: casquete + visera
            var capM = Shell("Gorra" + tag, buzz.mesh, bind, p => zE + .042f, 9f, .022f); rig.hats[1] = Rigid(head, "Gorra", capM, capMat);
            var visor = new MB(bind); float rv = rad + .026f; Vector3 ctr = new Vector3(hc.x, hc.y, zE + .045f);
            for (int a = -70; a < 70; a += 10)
            {
                float a0 = a * Mathf.Deg2Rad, a1 = (a + 10) * Mathf.Deg2Rad; Vector3 d0 = f * Mathf.Cos(a0) + rg * Mathf.Sin(a0), d1 = f * Mathf.Cos(a1) + rg * Mathf.Sin(a1);
                float ext0 = .085f * (1f - Mathf.Abs(a) / 120f), ext1 = .085f * (1f - Mathf.Abs(a + 10) / 120f);
                visor.Quad(ctr + d0 * (rv - .01f), ctr + d1 * (rv - .01f), ctr + d1 * (rv + ext1) - up * .016f, ctr + d0 * (rv + ext0) - up * .016f);
            }
            var visorGo = Rigid(rig.hats[1].transform, "Visera", visor.Build("Visera" + tag), capMat); visorGo.SetActive(true);
            // vincha
            var band = Shell("Vincha" + tag, buzz.mesh, bind, p => zE + .040f, zE + .082f, .016f); rig.hats[3] = Rigid(head, "Vincha", band, bandMat);
            // lentes deportivos (visor envolvente) y redondos
            Vector3 fc = (eL + eR) * .5f; float sep = (eL - eR).magnitude; Debug.Log($"PILOTO {tag}: separación de ojos {sep:F3}");
            var sp = new MB(bind); float rr = (fc - hc).magnitude + .026f; Vector3 c0 = new Vector3(hc.x, hc.y, zE + .004f);
            for (int a = -96; a < 96; a += 6)
            {
                float a0 = a * Mathf.Deg2Rad, a1 = (a + 6) * Mathf.Deg2Rad; float am = Mathf.Abs(a + 3f);
                float hh, zc; if (am < 8f) { hh = .0035f; zc = .011f; } else if (am < 62f) { hh = Mathf.Lerp(.020f, .015f, (am - 8f) / 54f); zc = 0f; } else { hh = .0035f; zc = .007f; }
                Vector3 d0 = f * Mathf.Cos(a0) + rg * Mathf.Sin(a0), d1 = f * Mathf.Cos(a1) + rg * Mathf.Sin(a1);
                sp.Quad(c0 + d0 * rr + up * (zc - hh), c0 + d1 * rr + up * (zc - hh), c0 + d1 * rr + up * (zc + hh), c0 + d0 * rr + up * (zc + hh));
            }
            rig.glasses[1] = Rigid(head, "LentesDeportivos", sp.Build("LentesDep" + tag), glassMat);
            var rd = new MB(bind); float zf = (fc - hc).magnitude + .030f - 0f; Vector3 lc = hc + f * Vector3.Dot(fc - hc, f) + f * .034f; lc.z = zE;
            foreach (int sgn in new[] { -1, 1 })
            {
                Vector3 c = lc + rg * (sep * .5f) * sgn; rd.Disc(c, rg, up, .031f, .027f); rd.Ring(c, rg, up, .033f, .029f, .0035f);
                Vector3 side = c + rg * .034f * sgn; Vector3 back = hc + rg * (rad + .004f) * sgn + new Vector3(0, 0, zE - hc.z + .006f) + f * (-.02f); rd.Bar(side, back, .0035f, .0035f, up);
            }
            rd.Bar(lc + rg * (sep * .5f - .033f), lc - rg * (sep * .5f - .033f), .0035f, .0035f, up);
            rig.glasses[2] = Rigid(head, "LentesRedondos", rd.Build("LentesRed" + tag), glassMat);
        }
        else Debug.LogWarning($"PILOTO {tag}: sin accesorios (buzz {buzz.mesh != null}, ojos {eyesR != null}, cabeza {head != null})");

        var ik = pilot.AddComponent<RiderIK>(); ik.visualRoot = visual; ik.seat = seat; ik.gripL = gripL; ik.gripR = gripR; ik.footL = footL; ik.footR = footR;
        return rig;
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

        // ---- pilotos: hombre y mujer, con peinados, barba, gorra, casco, vincha y lentes (el «look» activa y tiñe las piezas) ----
        var hair1 = Mat("Assets/Materials/PilotoPelo.mat", Color.white, .2f, 0, Tex("T_Hair_1_BaseColor.png"), Tex("T_Hair_1_Normal.png", true), null, true);
        var hair2 = Mat("Assets/Materials/PilotoPelo2.mat", Color.white, .2f, 0, Tex("T_Hair_2_BaseColor.png"), Tex("T_Hair_2_Normal.png", true), null, true);
        var print = Mat("Assets/Materials/Bermudas.mat", Color.white, .25f, 0, PrintTexture()); var solid = Mat("Assets/Materials/BermudasLisas.mat", Color.white, .25f);
        maleH = 0; var rigM = BuildRig(visual, false, hair1, hair2, print, solid, seat, gripL, gripR, footL, footR); var rigF = BuildRig(visual, true, hair1, hair2, print, solid, seat, gripL, gripR, footL, footR);
        rigF.root.SetActive(false);
        var pr = visual.gameObject.AddComponent<PilotRigs>(); pr.rigs = new[] { rigM, rigF }; sv.pilot = pr; sv.vest = pr.VestRenderers();

        // ---- efectos: llama del turbo en la tobera trasera, chorro, espuma de proa, estela y faro ----
        skiRoot.gameObject.AddComponent<SkiAudio>();
        var fx = skiRoot.gameObject.AddComponent<SkiFx>(); fx.glow = FxMat("FX_Aditivo", true, 1.5f, 1.2f); fx.soft = FxMat("FX_Normal", false, 1.1f, 0f);
        fx.nozzle = T("Tobera", new Vector3(0, -0.34f, -1.86f)); fx.nozzle.localRotation = Quaternion.identity; fx.bow = T("ProaAgua", new Vector3(0, -0.34f, 1.70f));
        return visual;
    }
}
