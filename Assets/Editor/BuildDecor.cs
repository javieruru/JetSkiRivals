using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using JetSkiRivals.Race;

/// <summary>Decorado de cada circuito, con la idea de las cuatro escenas de referencia: CARIBE = islas tropicales con arcos de roca y chozas, MANGLAR = acantilados de selva con cascadas,
/// LAGUNA = puerto con yates y pueblo mediterráneo en la colina, ARRECIFE = playa con ciudad al fondo. Todo sale de formas simples (cubos, esferas, conos) generadas con una semilla fija:
/// cada circuito es siempre igual y el anfitrión, los clientes y las pruebas ven lo mismo. Nada del decorado tiene física (solo las islas del interior, que ya tenían).</summary>
public static partial class BuildBayScene
{
    static int decorCount;
    static Mesh coneMesh;
    static Material dGrass, dJungle, dJungle2, dRockA, dRockB, dRockC, dThatch, dWood, dHull, dNavy, dGlass, dTerra, dWallA, dWallB, dWallC, dCypress, dPink, dFall, dFoam, dArch, dStone;
    static Material[] dUmb, dBuild;

    static Mesh MakeCone()
    {
        const int N = 20; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float a = i / (float)N * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a); var nn = new Vector3(c, .5f, s).normalized;
            v.Add(new Vector3(c * .5f, -.5f, s * .5f)); n.Add(nn); uv.Add(new Vector2(i / (float)N, 0));
            v.Add(new Vector3(0, .5f, 0)); n.Add(nn); uv.Add(new Vector2(i / (float)N, 1));
        }
        for (int i = 0; i < N; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
        int bc = v.Count; v.Add(new Vector3(0, -.5f, 0)); n.Add(Vector3.down); uv.Add(new Vector2(.5f, .5f));
        for (int i = 0; i <= N; i++) { float a = i / (float)N * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(a) * .5f, -.5f, Mathf.Sin(a) * .5f)); n.Add(Vector3.down); uv.Add(new Vector2(.5f, .5f)); }
        for (int i = 0; i < N; i++) t.AddRange(new[] { bc, bc + 2 + i, bc + 1 + i });
        var m = new Mesh { name = "Cono" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
        if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
        const string path = "Assets/Meshes/Cono.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    static Material Flat(string name, Color c, float s = .22f, float m = 0f) => Lit2("D_" + name, c, s, m);

    static void BuildDecorAssets()
    {
        coneMesh = MakeCone();
        dGrass = Flat("Pasto", new Color(.30f, .74f, .26f), .12f); dJungle = Flat("Selva", new Color(.13f, .55f, .20f), .12f); dJungle2 = Flat("Selva2", new Color(.24f, .68f, .24f), .12f);
        dRockA = Flat("RocaA", new Color(.74f, .68f, .58f), .1f); dRockB = Flat("RocaB", new Color(.55f, .52f, .50f), .1f); dRockC = Flat("RocaC", new Color(.80f, .60f, .42f), .1f);
        dThatch = Flat("Paja", new Color(.80f, .62f, .26f), .05f); dWood = Flat("Madera", new Color(.46f, .29f, .15f), .15f);
        dHull = Flat("Casco", new Color(.97f, .97f, .96f), .55f, .05f); dNavy = Flat("Azul", new Color(.06f, .13f, .34f), .5f); dGlass = Flat("Vidrio", new Color(.10f, .22f, .32f), .92f, .35f);
        dTerra = Flat("Teja", new Color(.78f, .33f, .19f), .1f); dWallA = Flat("MuroA", new Color(.96f, .88f, .73f), .1f); dWallB = Flat("MuroB", new Color(.96f, .72f, .56f), .1f); dWallC = Flat("MuroC", new Color(.98f, .96f, .90f), .1f);
        dCypress = Flat("Cipres", new Color(.06f, .28f, .12f), .1f); dPink = Flat("Rosa", new Color(.96f, .46f, .62f), .3f); dStone = Flat("Piedra", new Color(.72f, .68f, .62f), .08f);
        dFall = Flat("Cascada", new Color(.88f, .97f, 1f), .8f); dFall.SetColor("_EmissionColor", new Color(.28f, .42f, .55f)); dFall.EnableKeyword("_EMISSION"); dFall.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        dFoam = Flat("Espuma", new Color(.97f, 1f, 1f), .6f); dFoam.SetColor("_EmissionColor", new Color(.20f, .26f, .30f)); dFoam.EnableKeyword("_EMISSION");
        dUmb = new[] { Flat("SombrillaR", new Color(.92f, .18f, .16f), .3f), Flat("SombrillaA", new Color(1f, .78f, .15f), .3f), Flat("SombrillaB", new Color(.15f, .5f, .95f), .3f), Flat("SombrillaW", new Color(.97f, .97f, .97f), .3f) };
        // arco de salida: azul con flechas blancas
        var arrows = MakeTex("Arco_flechas.png", 128, (x, y) => { float xn = x / 127f, yn = y / 127f; float t = (yn + Mathf.Abs(xn - .5f) * 1.1f) * 2f; bool band = (t - Mathf.Floor(t)) < .36f; bool edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(127 - x, 127 - y)) < 5; return (band || edge) ? new Color(.96f, .98f, 1f) : new Color(.07f, .32f, .86f); });
        dArch = Flat("ArcoSalida", Color.white, .55f); dArch.SetTexture("_BaseMap", arrows); dArch.SetTextureScale("_BaseMap", new Vector2(5, 1)); EditorUtility.SetDirty(dArch);
        // fachadas con ventanas (se encienden de noche)
        var wall = MakeTex("Ventanas_pared.png", 64, (x, y) => { int cx = x % 16, cy = y % 16; bool pane = cx >= 3 && cx <= 12 && cy >= 4 && cy <= 12; return pane ? new Color(.28f, .42f, .56f) : Color.white; });
        var emi = MakeTex("Ventanas_luz.png", 64, (x, y) => { int cx = x % 16, cy = y % 16; int hx = x / 16, hy = y / 16; int hsh = (hx * 73856093 ^ hy * 19349663) & 0x7fffffff; bool lit = hsh % 100 < 36; bool pane = cx >= 4 && cx <= 11 && cy >= 5 && cy <= 11 && lit; return pane ? new Color(1f, .9f - (hsh % 7) * .04f, .6f + (hsh % 5) * .06f) : Color.black; });
        var tints = new[] { new Color(.62f, .80f, .95f), new Color(.95f, .90f, .80f), new Color(.98f, .78f, .64f), new Color(.80f, .90f, .96f), new Color(.72f, .86f, .78f) };
        dBuild = new Material[tints.Length];
        for (int i = 0; i < tints.Length; i++)
        {
            var m = Lamp(Lit2("D_Edificio" + i, tints[i], .55f, .1f), new Color(.62f, .5f, .28f)); m.SetTexture("_BaseMap", wall); m.SetTextureScale("_BaseMap", new Vector2(3, 8 + i)); m.SetTexture("_EmissionMap", emi); m.SetTextureScale("_EmissionMap", new Vector2(3, 8 + i)); dBuild[i] = m; EditorUtility.SetDirty(m);
        }
    }

    // ---------- ayudas de construcción (posiciones y escalas locales a la pieza) ----------
    static Transform Piece(Transform parent, string name, Vector3 pos, float yaw, float s = 1f)
    { var g = new GameObject(name).transform; g.SetParent(parent, false); g.position = pos; g.rotation = Quaternion.Euler(0, yaw, 0); g.localScale = Vector3.one * s; return g; }

    static GameObject L(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default, bool shadow = true)
    {
        var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler);
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic); decorCount++; return g;
    }

    static GameObject LCone(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default, bool shadow = true)
    {
        var g = new GameObject("Cono"); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler);
        g.AddComponent<MeshFilter>().sharedMesh = coneMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic); decorCount++; return g;
    }

    static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static Material Pick(System.Random r, params Material[] m) => m[r.Next(m.Length)];

    // ---------- piezas ----------
    static void Palm(Transform p, Vector3 b, float h, System.Random r, bool shadow = true)
    {
        var q = Quaternion.Euler(Rf(r, -8, 8), 0, Rf(r, -8, 8)); Vector3 top = b + q * (Vector3.up * h);
        L(PrimitiveType.Cylinder, p, b + q * (Vector3.up * h * .5f), new Vector3(.42f, h * .5f, .42f), mTrunk, q.eulerAngles, shadow);
        float a0 = r.Next(360); int n = 7;
        for (int i = 0; i < n; i++) { var rot = Quaternion.Euler(Rf(r, 12, 26), a0 + i * 360f / n, 0); L(PrimitiveType.Cube, p, top + rot * Vector3.forward * 1.6f + Vector3.up * .15f, new Vector3(.7f, .08f, 3.5f), i % 2 == 0 ? mLeaf : dJungle2, rot.eulerAngles, false); }
        L(PrimitiveType.Sphere, p, top + Vector3.down * .25f + Vector3.right * .25f, new Vector3(.5f, .5f, .5f), dWood, default, false);
    }

    static void Hut(Transform p, Vector3 b, float yaw)
    {
        var g = Piece(p, "Choza", b, yaw);
        L(PrimitiveType.Cylinder, g, new Vector3(0, .25f, 0), new Vector3(5.6f, .25f, 5.6f), dWood);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) L(PrimitiveType.Cylinder, g, new Vector3(sx * 2f, 1.5f, sz * 2f), new Vector3(.2f, 1.3f, .2f), dWood);
        L(PrimitiveType.Cube, g, new Vector3(0, 1.35f, 2f), new Vector3(4f, 1.7f, .14f), dWood);
        LCone(g, new Vector3(0, 3.75f, 0), new Vector3(7.2f, 2.9f, 7.2f), dThatch);
    }

    static void Dock(Transform p, Vector3 b, float yaw, float len)
    {
        var g = Piece(p, "Muelle", b, yaw); L(PrimitiveType.Cube, g, new Vector3(0, .35f, len * .5f), new Vector3(2.2f, .25f, len), dWood);
        for (float z = 1f; z < len; z += 4f) foreach (int sx in new[] { -1, 1 }) L(PrimitiveType.Cylinder, g, new Vector3(sx * 1.05f, -.2f, z), new Vector3(.22f, 1.1f, .22f), dWood);
    }

    static void RockArch(Transform p, Vector3 pos, float yaw, float s, System.Random r)
    {
        var g = Piece(p, "ArcoRoca", pos, yaw, s); float R = 12f, yc = 10f;
        foreach (int sd in new[] { -1, 1 })
        {
            for (int k = 0; k < 3; k++) L(PrimitiveType.Cube, g, new Vector3(sd * R + Rf(r, -.8f, .8f), 1.5f + k * 4.6f, Rf(r, -.6f, .6f)), new Vector3(7.5f - k * 1.2f, 5.8f, 9f - k), k % 2 == 0 ? dRockA : dRockB, new Vector3(0, Rf(r, -12, 12), Rf(r, -4, 4)));
            L(PrimitiveType.Sphere, g, new Vector3(sd * (R + 2.5f), 0f, 1f), new Vector3(10f, 5f, 9f), dRockC);
        }
        for (int i = 0; i <= 8; i++)
        {
            float t = i / 8f * Mathf.PI; var pos2 = new Vector3(Mathf.Cos(t) * R, yc + Mathf.Sin(t) * R * .85f, 0);
            L(PrimitiveType.Cube, g, pos2, new Vector3(6.6f, 5.6f, 9.5f), i % 2 == 0 ? dRockA : dRockC, new Vector3(0, 0, t * Mathf.Rad2Deg - 90f));
        }
        float top = yc + R * .85f + 3.4f; L(PrimitiveType.Sphere, g, new Vector3(0, top - 1f, 0), new Vector3(R * 1.5f, 4f, 9f), dGrass);
        Palm(g, new Vector3(-3f, top, 0), 6f, r); Palm(g, new Vector3(4f, top, 1f), 5f, r);
    }

    static void Cliff(Transform p, Vector3 pos, float yaw, float w, float h, bool fall, System.Random r)
    {
        var g = Piece(p, "Acantilado", pos, yaw); int n = Mathf.Max(2, Mathf.CeilToInt(w / 15f)); float cw = w / n; int fallAt = fall ? r.Next(n) : -1;
        for (int i = 0; i < n; i++)
        {
            float x = -w * .5f + (i + .5f) * cw, hh = h * Rf(r, .65f, 1.15f), dep = Rf(r, 26, 40); var rock = i % 3 == 0 ? dRockA : i % 3 == 1 ? dRockB : dRockC;
            L(PrimitiveType.Cube, g, new Vector3(x, hh * .5f - 2f, Rf(r, -2, 2)), new Vector3(cw * 1.2f, hh, dep), rock, new Vector3(0, Rf(r, -6, 6), 0), false);
            for (int sb = 0; sb < 3; sb++) L(PrimitiveType.Cube, g, new Vector3(x + Rf(r, -1, 1), hh * (.2f + sb * .27f), -dep * .5f + .4f), new Vector3(cw * Rf(r, 1.0f, 1.28f), Rf(r, 1.2f, 2.6f), 1.6f), Pick(r, dRockA, dRockC), new Vector3(0, Rf(r, -3, 3), 0), false);
            L(PrimitiveType.Sphere, g, new Vector3(x, hh - 1.5f, Rf(r, -1, 1)), new Vector3(cw * 1.35f, 8f, dep * .9f), i % 2 == 0 ? dJungle : dJungle2, default, false);
            for (int k = 0; k < 2; k++)   // árboles de selva en la cima
            {
                float tx = x + Rf(r, -cw * .4f, cw * .4f), tz = Rf(r, -dep * .25f, dep * .25f), th = Rf(r, 7, 11);
                L(PrimitiveType.Cylinder, g, new Vector3(tx, hh + 1.5f + th * .4f, tz), new Vector3(.9f, th * .4f, .9f), dWood, default, false); L(PrimitiveType.Sphere, g, new Vector3(tx, hh + th * .9f, tz), new Vector3(7.5f, 6f, 7.5f), Pick(r, dJungle, dJungle2), default, false);
            }
            if (i == fallAt)
            {
                float zf = -(dep * .5f) - .1f - 0.0f; float fh = hh * .88f;
                L(PrimitiveType.Cube, g, new Vector3(x, hh - fh * .5f - 1.5f, zf - .2f), new Vector3(3.4f, fh, .9f), dFall, default, false);
                L(PrimitiveType.Cube, g, new Vector3(x + 2.9f, hh - fh * .32f - 1.5f, zf - .1f), new Vector3(1.3f, fh * .62f, .7f), dFall, default, false);
                L(PrimitiveType.Sphere, g, new Vector3(x, .4f, zf - 2.2f), new Vector3(9f, 3.2f, 7f), dFoam, default, false); L(PrimitiveType.Sphere, g, new Vector3(x + 1.5f, 2.2f, zf - 2.0f), new Vector3(6f, 4.2f, 4.5f), dFoam, default, false);
            }
        }
    }

    static void Yacht(Transform p, Vector3 pos, float yaw, float s, Material stripe = null)
    {
        var g = Piece(p, "Yate", pos, yaw, s);
        L(PrimitiveType.Cube, g, new Vector3(0, .9f, -.5f), new Vector3(5f, 2.3f, 15f), dHull); L(PrimitiveType.Cube, g, new Vector3(0, .9f, 7f), new Vector3(3.5f, 2.3f, 3.5f), dHull, new Vector3(0, 45, 0));
        L(PrimitiveType.Cube, g, new Vector3(0, 1.45f, -.5f), new Vector3(5.06f, .4f, 15.06f), stripe != null ? stripe : dNavy);
        L(PrimitiveType.Cube, g, new Vector3(0, 3.1f, -2f), new Vector3(4.2f, 1.9f, 8f), dHull); L(PrimitiveType.Cube, g, new Vector3(0, 3.35f, -2f), new Vector3(4.26f, .7f, 7.2f), dGlass);
        L(PrimitiveType.Cube, g, new Vector3(0, 4.8f, -3f), new Vector3(3.5f, 1.5f, 5f), dHull); L(PrimitiveType.Cube, g, new Vector3(0, 5.05f, -3f), new Vector3(3.56f, .6f, 4.3f), dGlass);
        L(PrimitiveType.Cylinder, g, new Vector3(0, 6.9f, -3.5f), new Vector3(.12f, 1.4f, .12f), dHull); L(PrimitiveType.Cube, g, new Vector3(0, 7.3f, -3.5f), new Vector3(1.6f, .12f, .12f), dHull);
    }

    static void Sailboat(Transform p, Vector3 pos, float yaw, float s)
    {
        var g = Piece(p, "Velero", pos, yaw, s);
        L(PrimitiveType.Cube, g, new Vector3(0, .6f, 0), new Vector3(2.4f, 1.3f, 6.5f), dHull); L(PrimitiveType.Cube, g, new Vector3(0, .6f, 3.4f), new Vector3(1.7f, 1.3f, 1.7f), dHull, new Vector3(0, 45, 0));
        L(PrimitiveType.Cube, g, new Vector3(0, 1.0f, 0), new Vector3(2.46f, .25f, 6.56f), dNavy);
        L(PrimitiveType.Cylinder, g, new Vector3(0, 5.2f, .4f), new Vector3(.14f, 4.6f, .14f), dHull);
        LCone(g, new Vector3(0, 5.4f, -.1f), new Vector3(3.4f, 8.2f, .09f), dHull, default, false); LCone(g, new Vector3(0, 3.6f, 1.9f), new Vector3(1.8f, 4.4f, .07f), dTerra, new Vector3(0, 0, 0), false);
    }

    static void Villa(Transform p, Vector3 pos, float yaw, float w, float h, float d, Material wall)
    {
        var g = Piece(p, "Casa", pos, yaw); L(PrimitiveType.Cube, g, new Vector3(0, h * .5f, 0), new Vector3(w, h, d), wall, default, false);
        foreach (int sd in new[] { -1, 1 }) L(PrimitiveType.Cube, g, new Vector3(sd * w * .26f, h + w * .13f, 0), new Vector3(w * .62f, .3f, d * 1.1f), dTerra, new Vector3(0, 0, -sd * 28f), false);
        for (int i = -1; i <= 1; i += 2) L(PrimitiveType.Cube, g, new Vector3(i * w * .25f, h * .55f, -d * .5f - .05f), new Vector3(w * .16f, h * .35f, .12f), dGlass, default, false);
    }

    static void Cypress(Transform p, Vector3 b, float h) { LCone(p, b + Vector3.up * h * .5f, new Vector3(h * .24f, h, h * .24f), dCypress, default, false); }

    static void Tower(Transform p, Vector3 pos, float yaw, float w, float h, float d, System.Random r)
    {
        var g = Piece(p, "Edificio", pos, yaw); var m = dBuild[r.Next(dBuild.Length)];
        L(PrimitiveType.Cube, g, new Vector3(0, h * .5f - 1f, 0), new Vector3(w, h, d), m, default, false);
        if (h > 55f && r.Next(2) == 0) L(PrimitiveType.Cube, g, new Vector3(0, h + 5f, 0), new Vector3(w * .6f, 12f, d * .6f), dBuild[r.Next(dBuild.Length)], default, false);
        else L(PrimitiveType.Cube, g, new Vector3(w * .15f, h + .6f, 0), new Vector3(w * .35f, 2.4f, d * .4f), dNavy, default, false);
        if (h > 70f) L(PrimitiveType.Cylinder, g, new Vector3(0, h + (h > 55f ? 14f : 4f), 0), new Vector3(.4f, 7f, .4f), dHull, default, false);
    }

    static void BeachSlab(Transform p, Vector3 pos, float yaw, float len, float wid, System.Random r, bool towerHere)
    {
        var g = Piece(p, "Playa", pos, yaw); L(PrimitiveType.Cube, g, new Vector3(0, -.35f, 0), new Vector3(len, 1.8f, wid), dStone == null ? mSand : mSand, default, false);
        L(PrimitiveType.Cube, g, new Vector3(0, .02f, -wid * .5f - .6f), new Vector3(len * 1.02f, .12f, 2.6f), dFoam, default, false);
        int nu = 3; for (int i = 0; i < nu; i++)
        {
            float x = -len * .5f + (i + .5f) * len / nu + Rf(r, -3, 3), z = Rf(r, -wid * .3f, wid * .15f); var m = dUmb[r.Next(dUmb.Length)];
            L(PrimitiveType.Cylinder, g, new Vector3(x, 1.5f, z), new Vector3(.09f, 1.1f, .09f), dHull, default, false); LCone(g, new Vector3(x, 2.85f, z), new Vector3(3.2f, .95f, 3.2f), m, default, false);
        }
        if (towerHere) { L(PrimitiveType.Cube, g, new Vector3(len * .3f, 2.4f, 0), new Vector3(2.2f, 2.8f, 2.2f), dPink, default, false); L(PrimitiveType.Cube, g, new Vector3(len * .3f, 4.3f, 0), new Vector3(3.2f, .35f, 3.2f), dHull, default, false); L(PrimitiveType.Cube, g, new Vector3(len * .3f, 3.2f, -1.15f), new Vector3(1.5f, .8f, .1f), dGlass, default, false); }
        else Palm(g, new Vector3(len * .3f, .6f, wid * .2f), Rf(r, 7, 10), r, false);
    }

    static void Islet(Transform p, Vector3 pos, float d, System.Random r, bool palms)
    {
        var g = Piece(p, "Cayo", pos, 0); L(PrimitiveType.Sphere, g, new Vector3(0, -1.4f, 0), new Vector3(d, 4.8f, d * Rf(r, .6f, .9f)), mSand, new Vector3(0, r.Next(180), 0), false);
        L(PrimitiveType.Sphere, g, new Vector3(0, .5f, 0), new Vector3(d * .55f, 1.8f, d * .4f), dGrass, default, false);
        if (palms) for (int i = 0; i < 3; i++) Palm(g, new Vector3(Rf(r, -d * .18f, d * .18f), 1.2f, Rf(r, -d * .12f, d * .12f)), Rf(r, 5, 8), r, false);
    }

    // ---------- islas del interior (con colisión, como siempre) ----------
    static void DecoIsland(Transform root, Vector3 c, float dx, float dz, System.Random r, int id, int idx)
    {
        var b = Prim(PrimitiveType.Sphere, root, "Isla", c + Vector3.down * 1.2f, new Vector3(dx, 5.5f, dz), mSand, true); var mc = b.AddComponent<MeshCollider>(); mc.convex = true; Object.DestroyImmediate(b.GetComponent<SphereCollider>());
        L(PrimitiveType.Sphere, root, c + Vector3.up * .9f, new Vector3(dx * .58f, 2.4f, dz * .58f), id == 1 ? dJungle : dGrass);
        for (int k = 0; k < 4; k++) { float a = Rf(r, 0, 6.28f); L(PrimitiveType.Sphere, root, c + new Vector3(Mathf.Cos(a) * dx * .46f, .4f, Mathf.Sin(a) * dz * .46f), new Vector3(Rf(r, 3, 5), Rf(r, 2, 3.4f), Rf(r, 3, 5)), Pick(r, dRockA, dRockB, dRockC)); }
        int np = Mathf.Clamp(Mathf.RoundToInt(dx * dz / 120f), 4, 9);
        for (int k = 0; k < np; k++) { float a = Rf(r, 0, 6.28f), rr = Rf(r, .05f, .3f); var pb = c + new Vector3(Mathf.Cos(a) * dx * rr, 1.8f, Mathf.Sin(a) * dz * rr); if (id == 1) JungleTree(root, pb, Rf(r, 8, 13), r); else Palm(root, pb, Rf(r, 5, 8.5f), r); }
        if (id == 0 || id == 3) { if (idx < 2) { Hut(root, c + new Vector3(dx * .12f, 1.95f, -dz * .02f), Rf(r, 0, 360)); Dock(root, c + new Vector3(dx * .35f, .1f, dz * .22f), Rf(r, 60, 120), 12f); } }
        if (id == 2 && idx == 1) { Villa(root, c + new Vector3(0, 1.9f, 0), 20f, 9f, 6f, 8f, dWallA); Cypress(root, c + new Vector3(6f, 1.8f, 3f), 9f); Cypress(root, c + new Vector3(-5f, 1.8f, 4f), 7f); }
        if (id == 2 && idx != 1) { Yacht(root, c + new Vector3(dx * .5f + 14f, 0, 0), 90f + idx * 25f, 1f); }
    }

    static void JungleTree(Transform p, Vector3 b, float h, System.Random r)
    {
        L(PrimitiveType.Cylinder, p, b + Vector3.up * h * .45f, new Vector3(.8f, h * .45f, .8f), dWood, default, false);
        L(PrimitiveType.Sphere, p, b + Vector3.up * h * .95f, new Vector3(h * .6f, h * .42f, h * .6f), Pick(r, dJungle, dJungle2), default, false);
    }

    // ---------- anillos alrededor del circuito ----------
    static Vector2 TrackCentroid() { var pts = TrackData.Pts; float x = 0, z = 0; foreach (var q in pts) { x += q.x; z += q.z; } return new Vector2(x / pts.Length, z / pts.Length); }

    /// <summary>Puntos alrededor del circuito: para cada ángulo, el primer lugar fuera del lazo a «margin» metros de la pista, más «extra». Se deja libre el mar frente al muelle.</summary>
    static List<(Vector3 p, float ang, Vector3 inward)> RingPoints(float stepDeg, float margin, float extra, float extraVar, System.Random r)
    {
        var res = new List<(Vector3, float, Vector3)>(); var c = TrackCentroid(); var cen = new Vector3(c.x, 0, c.y);
        for (float a = 0; a < 360f; a += stepDeg)
        {
            float rad = a * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad)); bool found = false; Vector3 pt = default;
            for (float rr = 20f; rr < 900f; rr += 5f) { pt = cen + dir * rr; if (!InsideLoop(pt) && Clearance(pt) >= margin) { found = true; break; } }
            if (!found) continue; pt += dir * (extra + Rf(r, 0, extraVar)); pt.y = 0;
            if (pt.z < 70f && Mathf.Abs(pt.x) < 230f) continue;   // frente al muelle y a la parrilla: mar abierto
            res.Add((pt, a, -dir));
        }
        return res;
    }
    static float YawToward(Vector3 from, Vector3 to) { var d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

    static void BuildDecor(int id, Transform root, List<Vector4> isl, List<Vector3> rks)
    {
        decorCount = 0; var r = new System.Random(900 + id * 13); var dec = new GameObject("Decorado").transform; dec.SetParent(root, false); var cen2 = TrackCentroid(); var cen = new Vector3(cen2.x, 0, cen2.y);
        for (int i = 0; i < isl.Count; i++) { var v = isl[i]; DecoIsland(dec, new Vector3(v.x, 0, v.y), v.z, v.w, r, id, i); }
        foreach (var rp in rks) { var rk = Prim(PrimitiveType.Sphere, dec, "Roca", rp + Vector3.down * 1f, new Vector3(14 + Mathf.Abs(rp.x % 5), 9, 12), Pick(r, dRockA, dRockB), true); rk.transform.rotation = Quaternion.Euler(0, rp.x, 0); L(PrimitiveType.Sphere, dec, rp + new Vector3(3, 2.8f, 0), new Vector3(6, 3, 5), dGrass); }
        switch (id)
        {
            case 0:   // CARIBE: islas tropicales, arcos de roca y chozas
            {
                var ring = RingPoints(11f, 62f, 8f, 60f, r); int k = 0;
                foreach (var q in ring)
                {
                    float yaw = YawToward(q.p, cen) + 180f; int t = k++ % 4;
                    if (t == 0) RockArch(dec, q.p, yaw, Rf(r, 1.3f, 1.9f), r);
                    else if (t == 1) { DecoIslandFree(dec, q.p, Rf(r, 46, 70), Rf(r, 30, 46), r, k); }
                    else if (t == 2) { var g = Piece(dec, "RocaIsla", q.p, yaw); L(PrimitiveType.Sphere, g, new Vector3(0, 1f, 0), new Vector3(30, 15, 22), dRockA, new Vector3(0, 30, 0), false); L(PrimitiveType.Sphere, g, new Vector3(2, 7f, 0), new Vector3(21, 8, 16), dJungle2, default, false); Palm(g, new Vector3(0, 9f, 0), 8, r, false); Palm(g, new Vector3(5, 8f, 2), 7, r, false); Palm(g, new Vector3(-5, 8f, -2), 6, r, false); L(PrimitiveType.Sphere, g, new Vector3(-14, .2f, 3), new Vector3(14, 6, 11), dRockC, default, false); }
                    else DecoIslandFree(dec, q.p, Rf(r, 34, 50), Rf(r, 24, 34), r, k + 1);
                }
                var mid = RingPoints(20f, 150f, 20f, 90f, r); foreach (var q in mid) { if (k++ % 2 == 0) RockArch(dec, q.p, YawToward(q.p, cen) + 180f, Rf(r, 1.5f, 2.1f), r); else DecoIslandFree(dec, q.p, Rf(r, 56, 84), Rf(r, 36, 52), r, k); }
                break;
            }
            case 1:   // MANGLAR: acantilados de selva con cascadas y arcos de piedra
            {
                var ring = RingPoints(9f, 82f, 26f, 40f, r); int k = 0;
                foreach (var q in ring)
                {
                    float yaw = YawToward(q.p, cen) + 180f; k++;
                    Cliff(dec, q.p, yaw, Rf(r, 52, 74), Rf(r, 28, 52), k % 3 == 0, r);
                    if (k % 7 == 3) RockArch(dec, q.p + q.inward * 60f, yaw, Rf(r, .9f, 1.2f), r);
                    if (k % 4 == 1) { var inn = q.p + q.inward * Rf(r, 60, 95); Islet(dec, inn, Rf(r, 22, 32), r, true); }
                }
                break;
            }
            case 2:   // LAGUNA: puerto con yates, veleros y un pueblo de casas en la colina
            {
                var ring = RingPoints(10f, 80f, 30f, 55f, r); int k = 0; var villaMats = new[] { dWallA, dWallB, dWallC };
                foreach (var q in ring)
                {
                    float yaw = YawToward(q.p, cen) + 180f; k++; var g = Piece(dec, "Colina", q.p, yaw);
                    float w = Rf(r, 74, 104), hh = Rf(r, 15, 24); L(PrimitiveType.Sphere, g, new Vector3(0, hh * .12f, 18), new Vector3(w, hh * 2f, 62), dGrass, default, false);
                    L(PrimitiveType.Cube, g, new Vector3(0, .6f, -14), new Vector3(w * .86f, 2.4f, 3.2f), dStone, default, false);   // muro del puerto
                    int nv = 9 + r.Next(6);
                    for (int i = 0; i < nv; i++)
                    {
                        float fx = Rf(r, -.42f, .42f), fz = Rf(r, -.2f, .9f); float x = fx * w, z = 18 + fz * 24; float e = 1f - (x / (w * .5f)) * (x / (w * .5f)) - ((z - 18f) / 31f) * ((z - 18f) / 31f); if (e < .12f) continue;
                        float y = hh * .12f + hh * Mathf.Sqrt(e) - .7f; Villa(g, new Vector3(x, y, z), Rf(r, -25, 25), Rf(r, 9, 13), Rf(r, 5, 8), Rf(r, 7, 10), villaMats[r.Next(3)]);
                        if (i % 2 == 0) Cypress(g, new Vector3(x + Rf(r, -8, 8), hh * .12f + hh * Mathf.Sqrt(Mathf.Max(.02f, e - .05f)) - .8f, z + Rf(r, -7, -2)), Rf(r, 8, 13));
                    }
                    for (int i = 0; i < (k % 3 == 0 ? 2 : 1); i++) { Vector3 yp = q.p + q.inward * Rf(r, 24, 48) + new Vector3(Rf(r, -28, 28), 0, Rf(r, -14, 14)); Yacht(dec, yp, Rf(r, 0, 360), Rf(r, .9f, 1.25f), i == 0 ? dTerra : dNavy); }
                    if (k % 2 == 0) { Vector3 sp = q.p + q.inward * Rf(r, 55, 100) + new Vector3(Rf(r, -30, 30), 0, Rf(r, -20, 20)); Sailboat(dec, sp, Rf(r, 0, 360), Rf(r, .9f, 1.2f)); }
                }
                break;
            }
            default:   // ARRECIFE: playa con sombrillas y la ciudad al fondo
            {
                var ring = RingPoints(7f, 88f, 24f, 18f, r); int k = 0;
                foreach (var q in ring)
                {
                    float yaw = YawToward(q.p, cen) + 180f; k++; BeachSlab(dec, q.p, yaw, 52f, 30f, r, k % 6 == 0);
                    var tang = Quaternion.Euler(0, yaw, 0) * Vector3.right; var outw = -q.inward;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float w = Rf(r, 20, 34), hgt = r.Next(8) == 0 ? Rf(r, 85, 120) : Rf(r, 22, 64); Tower(dec, q.p + outw * Rf(r, 58, 84) + tang * s * Rf(r, 10, 22), yaw + Rf(r, -6, 6), w, hgt, Rf(r, 20, 30), r);
                    }
                    if (k % 3 == 0) { var low = q.p + outw * 32f + tang * Rf(r, -14, 14); Villa(dec, low, yaw + 180f, 16, 9, 12, dWallC); }
                }
                break;
            }
        }
        // cayos lejanos para que el horizonte no quede vacío
        var far = RingPoints(30f, 260f, 20f, 160f, r); foreach (var q in far) Islet(dec, q.p, Rf(r, 22, 40), r, id != 3);
        Debug.Log($"Decorado de {TrackData.Names[id]}: {decorCount} piezas");
    }

    static void DecoIslandFree(Transform root, Vector3 c, float dx, float dz, System.Random r, int seed)
    {
        var g = Piece(root, "Isla", c, 0); L(PrimitiveType.Sphere, g, new Vector3(0, -1.2f, 0), new Vector3(dx, 5.5f, dz), mSand, new Vector3(0, seed * 37 % 180, 0), false); L(PrimitiveType.Sphere, g, new Vector3(0, .9f, 0), new Vector3(dx * .58f, 2.4f, dz * .58f), dGrass, default, false);
        int np = Mathf.Clamp(Mathf.RoundToInt(dx * dz / 150f), 4, 8); for (int k = 0; k < np; k++) { float a = Rf(r, 0, 6.28f), rr = Rf(r, .05f, .3f); Palm(g, new Vector3(Mathf.Cos(a) * dx * rr, 1.8f, Mathf.Sin(a) * dz * rr), Rf(r, 5, 9), r, false); }
        if (seed % 2 == 0) { Hut(g, new Vector3(dx * .12f, 1.95f, 0), Rf(r, 0, 360)); Dock(g, new Vector3(dx * .36f, .1f, dz * .2f), Rf(r, 60, 120), 12f); }
        for (int k = 0; k < 3; k++) { float a = Rf(r, 0, 6.28f); L(PrimitiveType.Sphere, g, new Vector3(Mathf.Cos(a) * dx * .46f, .4f, Mathf.Sin(a) * dz * .46f), new Vector3(Rf(r, 3, 5), Rf(r, 2, 3.4f), Rf(r, 3, 5)), Pick(r, dRockA, dRockB, dRockC), default, false); }
    }
}
