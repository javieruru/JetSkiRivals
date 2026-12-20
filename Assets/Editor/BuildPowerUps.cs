using UnityEditor;
using UnityEngine;
using JetSkiRivals.Net;
using JetSkiRivals.Race;

/// <summary>Objetos del modo POWER-UPS: caja de objetos, torpedo, barril explosivo y burbuja de escudo. Se dejan como plantillas desactivadas dentro de «PowerUps»
/// (el objeto de red que reparte los objetos); en la partida se clonan según lo que publica el servidor.</summary>
public static partial class BuildBayScene
{
    static Material Emit(Material m, Color c, float k) { m.SetColor("_EmissionColor", c * k); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; EditorUtility.SetDirty(m); return m; }

    static Material Glass(string name, Color c)
    {
        var m = Lit2(name, c, .9f); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
        m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetShaderPassEnabled("ShadowCaster", false); Emit(m, new Color(c.r, c.g, c.b), .5f); m.SetFloat("_Cull", 2); EditorUtility.SetDirty(m); return m;
    }

    static readonly string[] QMark = { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." };

    static void BuildPowerUps()
    {
        PowerUps.Build(); var root = new GameObject("PowerUps"); root.AddComponent<Unity.Netcode.NetworkObject>(); var pm = root.AddComponent<PowerUpManager>();
        GameObject Tpl(string n) { var g = new GameObject(n); g.transform.SetParent(root.transform, false); return g; }
        void NoStatic(GameObject g) { GameObjectUtility.SetStaticEditorFlags(g, 0); }
        GameObject P(PrimitiveType t, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Quaternion? rot = null) { var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = scale; g.transform.localRotation = rot ?? Quaternion.identity; g.GetComponent<Renderer>().sharedMaterial = m; NoStatic(g); return g; }

        // ---- caja de objetos: cubo arcoíris con «?» ----
        var qTex = MakeTex("Caja_signo.png", 128, (x, y) =>
        {
            bool Glyph(int px, int py) { int gx = Mathf.FloorToInt((px - 34) / 12f), gy = Mathf.FloorToInt((py - 22) / 12f); if (gx < 0 || gx > 4 || gy < 0 || gy > 6) return false; return QMark[6 - gy][gx] == '#'; }
            if (Glyph(x, y)) return Color.white; if (Glyph(x + 3, y - 3)) return new Color(.1f, .08f, .25f);
            bool edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(127 - x, 127 - y)) < 6; if (edge) return new Color(1f, 1f, 1f);
            return Color.HSVToRGB(Mathf.Repeat((x + y) / 256f * 1.0f, 1f), .62f, 1f);
        });
        var boxMat = Lit2("Caja_objetos", Color.white, .65f); boxMat.SetTexture("_BaseMap", qTex); boxMat.SetTexture("_EmissionMap", qTex); Emit(boxMat, Color.white, .55f); EditorUtility.SetDirty(boxMat);
        var box = Tpl("PlantillaCaja"); P(PrimitiveType.Cube, box.transform, "Cubo", Vector3.zero, Vector3.one * 1.6f, boxMat); box.SetActive(false);

        // ---- torpedo ----
        var steel = Lit2("Torpedo_cuerpo", new Color(.36f, .40f, .46f), .75f, .85f); var nose = Lit2("Torpedo_punta", new Color(.92f, .16f, .12f), .6f); var white = Lit2("Torpedo_franja", new Color(.95f, .95f, .95f), .5f);
        var fire = Emit(Lit2("Torpedo_fuego", new Color(1f, .55f, .1f), .2f), new Color(1f, .5f, .08f), 3f);
        var tor = Tpl("PlantillaTorpedo"); var look90 = Quaternion.Euler(90, 0, 0);
        P(PrimitiveType.Capsule, tor.transform, "Cuerpo", Vector3.zero, new Vector3(.56f, 1.0f, .56f), steel, look90);
        P(PrimitiveType.Sphere, tor.transform, "Punta", new Vector3(0, 0, 1.0f), new Vector3(.54f, .54f, .62f), nose);
        P(PrimitiveType.Cylinder, tor.transform, "Franja", new Vector3(0, 0, .25f), new Vector3(.585f, .05f, .585f), white, look90);
        for (int k = 0; k < 3; k++) { var fin = P(PrimitiveType.Cube, tor.transform, "Aleta", Vector3.zero, new Vector3(.05f, .85f, .5f), nose); fin.transform.localPosition = Quaternion.Euler(0, 0, k * 60f) * Vector3.zero + new Vector3(0, 0, -.82f); fin.transform.localRotation = Quaternion.Euler(0, 0, k * 60f); }
        P(PrimitiveType.Sphere, tor.transform, "Fuego", new Vector3(0, 0, -1.15f), new Vector3(.48f, .48f, .8f), fire);
        var tl = new GameObject("Luz"); tl.transform.SetParent(tor.transform, false); tl.transform.localPosition = new Vector3(0, 0, -1.4f); var tlight = tl.AddComponent<Light>(); tlight.type = LightType.Point; tlight.range = 7f; tlight.intensity = 3.5f; tlight.color = new Color(1f, .55f, .15f); tlight.shadows = LightShadows.None;
        tor.SetActive(false);

        // ---- barril explosivo (mina) ----
        var yellow = Lit2("Mina_cuerpo", new Color(1f, .78f, .08f), .5f); var black = Lit2("Mina_franja", new Color(.06f, .06f, .06f), .5f); var red = Emit(Lit2("Mina_luz", new Color(1f, .12f, .08f), .6f), new Color(1f, .1f, .05f), 3f);
        var mine = Tpl("PlantillaBarril");
        P(PrimitiveType.Cylinder, mine.transform, "Cuerpo", Vector3.zero, new Vector3(1.15f, .7f, 1.15f), yellow);
        foreach (float oy in new[] { -.42f, 0f, .42f }) P(PrimitiveType.Cylinder, mine.transform, "Franja", new Vector3(0, oy, 0), new Vector3(1.19f, .09f, 1.19f), black);
        P(PrimitiveType.Cylinder, mine.transform, "Tapa", new Vector3(0, .72f, 0), new Vector3(.55f, .05f, .55f), black);
        P(PrimitiveType.Sphere, mine.transform, "Luz", new Vector3(0, .95f, 0), new Vector3(.42f, .42f, .42f), red);
        for (int k = 0; k < 6; k++) { float a = k * 60f * Mathf.Deg2Rad; var sp = P(PrimitiveType.Cube, mine.transform, "Pua", new Vector3(Mathf.Cos(a) * .62f, 0, Mathf.Sin(a) * .62f), new Vector3(.26f, .2f, .26f), black); sp.transform.localRotation = Quaternion.Euler(0, -k * 60f, 45f); }
        mine.SetActive(false);

        // ---- burbuja del escudo ----
        var glass = Glass("Escudo_burbuja", new Color(.35f, .8f, 1f, .26f)); var sh = Tpl("PlantillaEscudo"); P(PrimitiveType.Sphere, sh.transform, "Burbuja", Vector3.zero, Vector3.one, glass); sh.SetActive(false);

        pm.boxTemplate = box; pm.torpedoTemplate = tor; pm.mineTemplate = mine; pm.shieldTemplate = sh;
        pm.glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FX_Aditivo.mat"); pm.soft = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FX_Normal.mat");
        Debug.Log($"PowerUps: {PowerUps.Boxes.Length} cajas, plantillas de torpedo, barril y escudo (glow={(pm.glow != null)}, soft={(pm.soft != null)})");
    }
}
