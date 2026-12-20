using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using JetSkiRivals.Race;
using JetSkiRivals.World;

/// <summary>Extras del circuito: rampas con baranda, plataformas de impulso, monedas, barriles flotantes y faro. Las posiciones salen de TrackFeatures (las mismas que usa la física).</summary>
public static partial class BuildBayScene
{
    // ---- malla de cuña (perfil de rampa) con dos submallas: 0 = superficie (rayas), 1 = costados/fondo ----
    static Mesh Wedge(string name, float len, float wid, float h, float lift, float bottom)
    {
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var top = new List<int>(); var rest = new List<int>(); int N = 12; float hw = wid * .5f, hl = len * .5f;
        float Y(float s) { TrackFeatures.Profile(s, out float hh, out _); return h * hh + lift; }
        void Quad(List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i0 = vs.Count; vs.Add(a); vs.Add(b); vs.Add(c); vs.Add(d); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), hint) >= 0) tri.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 }); else tri.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
        }
        for (int k = 0; k < N; k++)
        {
            float s0 = k / (float)N, s1 = (k + 1) / (float)N, z0 = -hl + s0 * len, z1 = -hl + s1 * len, y0 = Y(s0), y1 = Y(s1);
            Quad(top, new Vector3(-hw, y0, z0), new Vector3(-hw, y1, z1), new Vector3(hw, y1, z1), new Vector3(hw, y0, z0), Vector3.up, new Vector2(-hw / 3f, z0 / 3f), new Vector2(-hw / 3f, z1 / 3f), new Vector2(hw / 3f, z1 / 3f), new Vector2(hw / 3f, z0 / 3f));
            foreach (int sd in new[] { -1, 1 })
                Quad(rest, new Vector3(sd * hw, bottom, z0), new Vector3(sd * hw, bottom, z1), new Vector3(sd * hw, y1, z1), new Vector3(sd * hw, y0, z0), Vector3.right * sd, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }
        Quad(rest, new Vector3(-hw, bottom, -hl), new Vector3(hw, bottom, -hl), new Vector3(hw, Y(0), -hl), new Vector3(-hw, Y(0), -hl), Vector3.back, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        Quad(rest, new Vector3(-hw, bottom, hl), new Vector3(hw, bottom, hl), new Vector3(hw, Y(1), hl), new Vector3(-hw, Y(1), hl), Vector3.forward, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        Quad(rest, new Vector3(-hw, bottom, -hl), new Vector3(hw, bottom, -hl), new Vector3(hw, bottom, hl), new Vector3(-hw, bottom, hl), Vector3.down, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        var m = new Mesh { name = name }; m.SetVertices(vs); m.SetUVs(0, uv); m.subMeshCount = 2; m.SetTriangles(top, 0); m.SetTriangles(rest, 1); m.RecalculateNormals(); m.RecalculateBounds();
        if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
        string path = "Assets/Meshes/" + name + ".asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    static Texture2D MakeTex(string file, int size, System.Func<int, int, Color> f)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) t.SetPixel(x, y, f(x, y));
        t.Apply(); string path = "Assets/Materials/" + file; File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material rampTop, rampSide, rail, padMat, coinMat, barrelMat, ringMat, towerRed, towerWhite, lampGlass; static Mesh railMesh, rampMesh;

    /// <summary>Materiales y mallas de los extras: se crean una sola vez y los comparten todos los circuitos.</summary>
    static void BuildFeatureAssets()
    {
        var stripeTex = MakeTex("Rampa_rayas.png", 64, (x, y) => (((x + y) / 8) % 2 == 0) ? new Color(1f, .5f, .08f) : new Color(.95f, .95f, .92f));
        rampTop = Lit2("Rampa_superficie", Color.white, .35f); rampTop.SetTexture("_BaseMap", stripeTex); EditorUtility.SetDirty(rampTop);
        rampSide = Lit2("Rampa_costado", new Color(.92f, .93f, .95f), .3f); rail = Lit2("Rampa_baranda", new Color(.12f, .35f, .75f), .4f);
        var chevTex = MakeTex("Impulso_flechas.png", 256, (x, y) =>
        {
            float xn = x / 255f, yn = y / 255f; bool edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(255 - x, 255 - y)) < 7; float t = (yn + Mathf.Abs(xn - .5f) * 1.15f) * 3f; bool band = (t - Mathf.Floor(t)) < .46f;
            return (edge || band) ? new Color(.35f, 1f, 1f) : new Color(.03f, .09f, .16f);
        });
        padMat = Lamp(Lit2("Impulso_plataforma", Color.white, .5f), new Color(.2f, .9f, 1f)); padMat.SetTexture("_BaseMap", chevTex); padMat.SetTexture("_EmissionMap", chevTex); EditorUtility.SetDirty(padMat);
        coinMat = Lamp(Lit2("Moneda", new Color(1f, .78f, .12f), .8f, .6f), new Color(1f, .7f, .1f));
        barrelMat = Lit2("Barril_rojo", new Color(.85f, .12f, .1f), .45f); ringMat = Lit2("Barril_aro", new Color(.95f, .95f, .95f), .4f);
        towerRed = Lit2("Faro_rojo", new Color(.85f, .1f, .1f), .35f); towerWhite = Lit2("Faro_blanco", new Color(.95f, .95f, .95f), .35f); lampGlass = Lamp(Lit2("Faro_luz", new Color(1f, .9f, .6f), .9f), new Color(1f, .85f, .4f));
        railMesh = Wedge("Rampa_baranda", TrackFeatures.RampLen, .5f, TrackFeatures.RampH, .55f, -1.2f); rampMesh = Wedge("Rampa", TrackFeatures.RampLen, TrackFeatures.RampWid, TrackFeatures.RampH, 0f, -1.2f);
    }

    static void BuildFeatures(Transform parent, Material white, Material orange, Vector3 lighthousePos)
    {
        TrackFeatures.Build(); var root = new GameObject("Extras").transform; root.SetParent(parent, false);
        void NoStatic(GameObject g) { GameObjectUtility.SetStaticEditorFlags(g, 0); }

        // ---- rampas ----
        for (int i = 0; i < TrackFeatures.Ramps.Length; i++)
        {
            var q = TrackFeatures.Ramps[i]; var g = new GameObject("Rampa_" + (i + 1)); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(q.c, Quaternion.LookRotation(q.f, Vector3.up)); g.AddComponent<RampSolid>();
            var body = new GameObject("Cuerpo"); body.transform.SetParent(g.transform, false); body.AddComponent<MeshFilter>().sharedMesh = rampMesh; body.AddComponent<MeshRenderer>().sharedMaterials = new[] { rampTop, rampSide };
            foreach (int sd in new[] { -1, 1 })
            {
                var r = new GameObject("Baranda"); r.transform.SetParent(g.transform, false); r.transform.localPosition = new Vector3(sd * (TrackFeatures.RampWid * .5f + .25f), 0, 0);
                r.AddComponent<MeshFilter>().sharedMesh = railMesh; r.AddComponent<MeshRenderer>().sharedMaterials = new[] { rail, rail }; var mc = r.AddComponent<MeshCollider>(); mc.sharedMesh = railMesh; mc.convex = true;
                // baliza en el borde de la rampa
                var pole = Prim(PrimitiveType.Cylinder, g.transform, "Mastil", r.transform.position + q.f * (TrackFeatures.RampLen * .5f - .4f) + Vector3.up * (TrackFeatures.RampH + 2.2f), new Vector3(.16f, 2.2f, .16f), white); NoStatic(pole);
                var ball = Prim(PrimitiveType.Sphere, g.transform, "Luz", pole.transform.position + Vector3.up * 2.35f, new Vector3(.7f, .7f, .7f), orange); NoStatic(ball);
            }
            var wall = new GameObject("MuroSalida"); wall.transform.SetParent(g.transform, false); var bc = wall.AddComponent<BoxCollider>();   // por detrás nadie sube: pared bajo el borde (el vuelo pasa por encima)
            float wh = TrackFeatures.RampH - .8f + 1.2f; bc.center = new Vector3(0, -1.2f + wh * .5f, TrackFeatures.RampLen * .5f - .3f); bc.size = new Vector3(TrackFeatures.RampWid, wh, .6f);
        }

        // ---- plataformas de impulso (flotan con las olas) ----
        var floaters = new List<Transform>(); var offs = new List<float>(); var tilts = new List<bool>();
        for (int i = 0; i < TrackFeatures.Pads.Length; i++)
        {
            var q = TrackFeatures.Pads[i]; var g = new GameObject("Impulso_" + (i + 1)); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(q.c + Vector3.up * .1f, Quaternion.LookRotation(q.f, Vector3.up)); NoStatic(g);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "Flechas"; Object.DestroyImmediate(quad.GetComponent<Collider>()); quad.transform.SetParent(g.transform, false);
            quad.transform.localRotation = Quaternion.Euler(90, 0, 0); quad.transform.localScale = new Vector3(TrackFeatures.PadWid, TrackFeatures.PadLen, 1); quad.GetComponent<Renderer>().sharedMaterial = padMat; NoStatic(quad);
            floaters.Add(g.transform); offs.Add(.12f); tilts.Add(true);
        }

        // ---- barriles flotantes: collider quieto (para el choque) y cuerpo visual que sube y baja con la ola ----
        for (int i = 0; i < TrackFeatures.Barrels.Length; i++)
        {
            var p = TrackFeatures.Barrels[i]; var g = new GameObject("Barril_" + (i + 1)); g.transform.SetParent(root, false); g.transform.position = new Vector3(p.x, 0, p.z); NoStatic(g);
            var cc = g.AddComponent<CapsuleCollider>(); cc.radius = .75f; cc.height = 3.2f; cc.center = new Vector3(0, .4f, 0);
            var vis = new GameObject("Visual"); vis.transform.SetParent(g.transform, false); vis.transform.rotation = Quaternion.Euler(0, i * 53f, 0); NoStatic(vis);
            var body = Prim(PrimitiveType.Cylinder, vis.transform, "Cuerpo", vis.transform.position, new Vector3(1.0f, .95f, 1.0f), barrelMat); NoStatic(body);
            foreach (float oy in new[] { -.55f, .55f }) { var ring = Prim(PrimitiveType.Cylinder, vis.transform, "Aro", vis.transform.position + Vector3.up * oy, new Vector3(1.04f, .06f, 1.04f), ringMat); NoStatic(ring); }
            floaters.Add(vis.transform); offs.Add(.5f); tilts.Add(true);
        }

        // ---- monedas ----
        var coinRoot = new GameObject("Monedas"); coinRoot.transform.SetParent(root, false); var coins = new Transform[TrackFeatures.Coins.Length];
        for (int i = 0; i < coins.Length; i++)
        {
            var c = new GameObject("Moneda_" + i); c.transform.SetParent(coinRoot.transform, false); c.transform.position = TrackFeatures.Coins[i]; NoStatic(c);
            float d = TrackFeatures.CoinValue[i] > 1 ? 1.35f : 1.1f;
            var disc = Prim(PrimitiveType.Cylinder, c.transform, "Disco", c.transform.position, new Vector3(d, .07f, d), coinMat); disc.transform.localRotation = Quaternion.Euler(0, 0, 90); NoStatic(disc); coins[i] = c.transform;
        }

        // ---- faro en la isla central ----
        var lh = new GameObject("Faro").transform; lh.SetParent(root, false); Vector3 bp = lighthousePos;
        float[] dia = { 5.0f, 4.5f, 4.0f, 3.6f, 3.2f }; float yy = bp.y;
        for (int k = 0; k < 5; k++) { Prim(PrimitiveType.Cylinder, lh, "Torre", new Vector3(bp.x, yy + 2f, bp.z), new Vector3(dia[k], 2f, dia[k]), k % 2 == 0 ? towerWhite : towerRed); yy += 4f; }
        Prim(PrimitiveType.Cylinder, lh, "Mirador", new Vector3(bp.x, yy + .15f, bp.z), new Vector3(4.8f, .15f, 4.8f), towerRed);
        Prim(PrimitiveType.Cylinder, lh, "Linterna", new Vector3(bp.x, yy + 1.35f, bp.z), new Vector3(2.5f, 1.05f, 2.5f), lampGlass);
        Prim(PrimitiveType.Sphere, lh, "Cupula", new Vector3(bp.x, yy + 2.5f, bp.z), new Vector3(3.2f, 1.7f, 3.2f), towerRed);

        var view = root.gameObject.AddComponent<TrackFeaturesView>(); view.coinObjs = coins; view.floaters = floaters.ToArray(); view.floatOffset = offs.ToArray(); view.floatTilt = tilts.ToArray();
        Debug.Log($"Extras de {TrackData.Names[TrackData.Current]}: {TrackFeatures.Ramps.Length} rampas, {TrackFeatures.Pads.Length} plataformas de impulso, {coins.Length} monedas, {TrackFeatures.Barrels.Length} barriles");
        for (int i = 0; i < TrackFeatures.Ramps.Length; i++) { int ri = TrackFeatures.Ramps[i].idx; Debug.Log($"  rampa {i + 1}: arco {TrackData.Cum[ri]:F0} m, centro {TrackFeatures.Ramps[i].c}, giro de la pista (-17 m..+40 m): {Vector3.Angle(TrackData.Tan[TrackData.Wrap(ri - 10)], TrackData.Tan[TrackData.Ahead(ri, 40f)]):F1} grados"); }
        for (int i = 0; i < TrackFeatures.Pads.Length; i++) Debug.Log($"  impulso {i + 1}: arco {TrackData.Cum[TrackFeatures.Pads[i].idx]:F0} m, centro {TrackFeatures.Pads[i].c}");
    }
}
