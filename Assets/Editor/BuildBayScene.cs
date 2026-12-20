using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using JetSkiRivals.Gameplay;
using JetSkiRivals.World;

public static partial class BuildBayScene
{
    const string PierDir = "Assets/Art/Pier/";
    static Texture2D Tex(string n, bool linear = false) { var p = PierDir + "textures/" + n; return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }

    static void FixTextureImport(string name, bool normal, bool srgb)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(PierDir + "textures/" + name);
        if (imp == null) return;
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; imp.sRGBTexture = srgb;
        imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
    }

    static Material Lit(string path, Color c, float smooth, float metal = 0)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        AssetDatabase.CreateAsset(m, path); return m;
    }

    [MenuItem("JetSkiRivals/Construir escena Bahia")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Materials");
        foreach (var part in new[] { "planks", "poles" })
        {
            FixTextureImport($"modular_wooden_pier_{part}_diff_1k.png", false, true);
            FixTextureImport($"modular_wooden_pier_{part}_nor_gl_1k.png", true, false);
            FixTextureImport($"modular_wooden_pier_{part}_rough_1k.png", false, false);
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var light = new GameObject("Sol").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.15f; light.shadows = LightShadows.Soft; light.shadowStrength = .9f;
        light.transform.rotation = Quaternion.Euler(50, -30, 0); RenderSettings.sun = light;

        // Agua con olas (shader propio), cielo procedural y posprocesado
        var waterMat = new Material(Shader.Find("JetSkiRivals/Agua")); AssetDatabase.DeleteAsset("Assets/Materials/Agua.mat"); AssetDatabase.CreateAsset(waterMat, "Assets/Materials/Agua.mat");
        var water = new GameObject("Agua"); water.AddComponent<MeshFilter>(); var wr = water.AddComponent<MeshRenderer>(); wr.sharedMaterial = waterMat; wr.shadowCastingMode = ShadowCastingMode.Off; wr.receiveShadows = false; water.AddComponent<WaterSurface>();
        var skyMat = new Material(Shader.Find("JetSkiRivals/Cielo")); AssetDatabase.DeleteAsset("Assets/Materials/Cielo.mat"); AssetDatabase.CreateAsset(skyMat, "Assets/Materials/Cielo.mat"); RenderSettings.skybox = skyMat;
        var vol = BuildPostFx();

        // Muelle (CC0 Poly Haven)
        var pierAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PierDir + "modular_wooden_pier_1k.fbx");
        if (pierAsset != null)
        {
            var pier = (GameObject)PrefabUtility.InstantiatePrefab(pierAsset); pier.name = "Muelle"; pier.transform.position = new Vector3(0, 0.3f, 12);
            foreach (var r in pier.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string part = (mats[i] != null && mats[i].name.ToLower().Contains("pole")) ? "poles" : "planks";
                    var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    m.SetTexture("_BaseMap", Tex($"modular_wooden_pier_{part}_diff_1k.png"));
                    m.SetTexture("_BumpMap", Tex($"modular_wooden_pier_{part}_nor_gl_1k.png")); m.EnableKeyword("_NORMALMAP");
                    m.SetFloat("_Smoothness", .25f);
                    AssetDatabase.CreateAsset(m, $"Assets/Materials/Muelle_{part}_{r.transform.GetSiblingIndex()}_{r.name}_{i}.mat"); mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            // colisión simple (caja) para bots y motos; el muelle real queda como visual
            var bnd = new Bounds(); bool first = true;
            foreach (var rr in pier.GetComponentsInChildren<Renderer>()) { if (first) { bnd = rr.bounds; first = false; } else bnd.Encapsulate(rr.bounds); }
            var cgo = new GameObject("ColisionMuelle"); cgo.transform.SetParent(pier.transform, true); cgo.transform.position = bnd.center;
            var cbx = cgo.AddComponent<BoxCollider>(); cbx.size = bnd.size;
        }

        // MOTO TEMPORAL como prefab de red (reemplazar por Jet Ski RWB CC BY cuando se descargue)
        Directory.CreateDirectory("Assets/Prefabs");
        var ski = new GameObject("MotoJugador");
        var rb = ski.AddComponent<Rigidbody>(); rb.mass = 350; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        var col = ski.AddComponent<BoxCollider>(); col.size = new Vector3(1.2f, .7f, 3.4f); col.center = new Vector3(0, -.2f, 0);
        ModelAssembler.Build(ski.transform);
        ski.AddComponent<Unity.Netcode.NetworkObject>(); ski.AddComponent<Unity.Netcode.Components.NetworkTransform>();
        ski.AddComponent<Unity.Netcode.Components.NetworkRigidbody>();
        ski.AddComponent<JetSkiController>(); ski.AddComponent<JetSkiRivals.Net.PlayerSki>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(ski, "Assets/Prefabs/MotoJugador.prefab"); Object.DestroyImmediate(ski);

        var net = new GameObject("Red");
        var nm = net.AddComponent<Unity.Netcode.NetworkManager>(); var utp = net.AddComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
        nm.NetworkConfig = new Unity.Netcode.NetworkConfig { NetworkTransport = utp, PlayerPrefab = prefab, ProtocolVersion = (ushort)JetSkiRivals.Net.NetProtocol.Version, ConnectionApproval = true };
        net.AddComponent<JetSkiRivals.Net.PingService>(); var lobbyComp = net.AddComponent<JetSkiRivals.Net.LanLobby>();
        var carrera = new GameObject("Carrera"); carrera.AddComponent<Unity.Netcode.NetworkObject>(); carrera.AddComponent<JetSkiRivals.Net.RaceManager>();
        var room = new GameObject("EstadoSala"); room.AddComponent<Unity.Netcode.NetworkObject>(); room.AddComponent<JetSkiRivals.Net.RoomState>();

        BuildCircuit(); BuildPowerUps();
        var probeGo = new GameObject("Reflejos"); probeGo.transform.position = new Vector3(0, 6, 120); var probe = probeGo.AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.resolution = 128; probe.size = new Vector3(4000, 300, 4000); probe.boxProjection = false; probe.cullingMask = 0; probe.clearFlags = ReflectionProbeClearFlags.Skybox; probe.importance = 1;
        var amb = new GameObject("Ambiente"); var tod = amb.AddComponent<TimeOfDay>(); tod.sun = light; tod.water = waterMat; tod.sky = skyMat; tod.post = vol; tod.probe = probe; tod.lampMaterials = lampMats.ToArray(); tod.lampColors = lampCols.ToArray();

        var cam = new GameObject("Camara"); cam.tag = "MainCamera"; var c = cam.AddComponent<Camera>(); c.fieldOfView = 65; c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = .15f; c.farClipPlane = 4000f; var acd = cam.AddComponent<UniversalAdditionalCameraData>(); acd.renderPostProcessing = true; acd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cam.transform.position = new Vector3(0, 3f, -12); cam.transform.LookAt(new Vector3(0, 1, 6)); cam.AddComponent<FollowCamera>(); cam.AddComponent<JetSkiRivals.UI.MenuCamera>(); cam.AddComponent<AudioListener>();
        // moto de vitrina del menú: copia sin red del prefab, lejos del muelle y del circuito
        var vit = Object.Instantiate(prefab); vit.name = "MotoVitrina";
        foreach (var t in new System.Type[] { typeof(Unity.Netcode.Components.NetworkRigidbody), typeof(Unity.Netcode.Components.NetworkTransform), typeof(JetSkiRivals.Net.PlayerSki), typeof(Unity.Netcode.NetworkObject), typeof(JetSkiRivals.Gameplay.JetSkiController), typeof(BoxCollider), typeof(Rigidbody) })
            foreach (var comp in vit.GetComponents(t)) Object.DestroyImmediate(comp);
        vit.transform.position = new Vector3(0, .4f, -46); vit.transform.rotation = Quaternion.identity; vit.AddComponent<SkiVitrina>(); lobbyComp.vitrina = vit;

        Directory.CreateDirectory("Assets/Scenes"); EditorSceneManager.SaveScene(scene, "Assets/Scenes/Bahia.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Bahia.unity", true) };
        Debug.Log("Escena Bahia creada. Muelle cargado: " + (pierAsset != null));
        Shot(c, "Assets/../Screenshots/bahia_frente.png"); Overview(c, "Assets/../Screenshots/circuito_vista_aerea.png");
    }

    static readonly System.Collections.Generic.List<Material> lampMats = new System.Collections.Generic.List<Material>(); static readonly System.Collections.Generic.List<Color> lampCols = new System.Collections.Generic.List<Color>();
    static Material Lamp(Material m, Color glow) { m.SetColor("_EmissionColor", glow * 0.02f); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; lampMats.Add(m); lampCols.Add(glow); EditorUtility.SetDirty(m); return m; }

    static Volume BuildPostFx()
    {
        const string path = "Assets/Settings/JSRPostFX.asset"; AssetDatabase.DeleteAsset(path); var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, path);
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var bl = prof.Add<Bloom>(true); bl.threshold.Override(1.0f); bl.intensity.Override(.3f); bl.scatter.Override(.65f); bl.highQualityFiltering.Override(false);
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(.22f); vg.smoothness.Override(.4f);
        var ca = prof.Add<ColorAdjustments>(true); ca.saturation.Override(12f); ca.contrast.Override(8f); ca.postExposure.Override(0f);
        foreach (var comp in prof.components) AssetDatabase.AddObjectToAsset(comp, prof); EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        var v = new GameObject("PostFX").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = prof; return v;
    }

    static Material Lit2(string name, Color c, float smooth = .5f, float metal = 0) { string path = "Assets/Materials/" + name + ".mat"; AssetDatabase.DeleteAsset(path); return Lit(path, c, smooth, metal); }

    static GameObject Prim(PrimitiveType t, Transform parent, string name, Vector3 pos, Vector3 scale, Material m, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false); g.transform.position = pos; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>()); GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic); return g;
    }

    /// <summary>Circuito «Caribe»: boyas de borde (rojas a la izquierda, verdes a la derecha), puertas de control numeradas, arco de meta a cuadros, islas y palmeras (provisionales, generadas por código).</summary>
    static void BuildCircuit()
    {
        JetSkiRivals.Race.TrackData.Build(); var root = new GameObject("Circuito").transform;
        var red = Lamp(Lit2("Boya_roja", new Color(.92f, .12f, .1f), .6f), new Color(1f, .1f, .08f)); var green = Lamp(Lit2("Boya_verde", new Color(.1f, .75f, .25f), .6f), new Color(.1f, 1f, .25f)); var white = Lit2("Boya_blanca", new Color(.95f, .95f, .95f), .5f);
        var orange = Lamp(Lit2("Puerta_naranja", new Color(1f, .45f, .05f), .45f), new Color(1f, .5f, .08f)); var sand = Lit2("Isla_arena", new Color(.93f, .84f, .55f), .15f); var grass = Lit2("Isla_pasto", new Color(.2f, .6f, .22f), .2f);
        var trunk = Lit2("Palma_tronco", new Color(.45f, .3f, .15f), .15f); var leaf = Lit2("Palma_hoja", new Color(.1f, .55f, .15f), .25f); var rock = Lit2("Roca", new Color(.42f, .42f, .44f), .2f);
        // textura a cuadros para la meta
        var ck = new Texture2D(16, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; for (int y = 0; y < 2; y++) for (int x = 0; x < 16; x++) ck.SetPixel(x, y, ((x + y) % 2 == 0) ? Color.white : Color.black); ck.Apply();
        File.WriteAllBytes("Assets/Materials/Cuadros.png", ck.EncodeToPNG()); AssetDatabase.ImportAsset("Assets/Materials/Cuadros.png"); var cki = (TextureImporter)AssetImporter.GetAtPath("Assets/Materials/Cuadros.png"); cki.filterMode = FilterMode.Point; cki.SaveAndReimport();
        var chk = Lamp(Lit2("Meta_cuadros", Color.white, .3f), new Color(.8f, .85f, 1f)); chk.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materials/Cuadros.png")); chk.SetTextureScale("_BaseMap", new Vector2(6, 1)); EditorUtility.SetDirty(chk);

        // boyas de borde
        var pts = JetSkiRivals.Race.TrackData.Pts; var rgt = JetSkiRivals.Race.TrackData.Right; float acc = 0, hw = JetSkiRivals.Race.TrackData.HalfWidth; int nb = 0;
        for (int i = 0; i < pts.Length; i++)
        {
            acc += (pts[(i + 1) % pts.Length] - pts[i]).magnitude; if (acc < 15f) continue; acc = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                var m = side < 0 ? red : green; Vector3 p = pts[i] + rgt[i] * hw * side;
                Prim(PrimitiveType.Sphere, root, "Boya", p + Vector3.up * .15f, new Vector3(1.3f, 1.3f, 1.3f), m); Prim(PrimitiveType.Cylinder, root, "Asta", p + Vector3.up * 1.4f, new Vector3(.1f, 1.2f, .1f), white); nb++;
            }
        }
        // puertas de control
        int n = JetSkiRivals.Race.TrackData.GateCount;
        for (int g = 0; g < n; g++)
        {
            Vector3 gp = JetSkiRivals.Race.TrackData.GatePos[g], f = JetSkiRivals.Race.TrackData.GateFwd[g], r = JetSkiRivals.Race.TrackData.GateRight[g]; float span = hw + 2.5f; bool start = g == 0;
            var gate = new GameObject(start ? "Meta" : "Puerta_" + g).transform; gate.SetParent(root, false);
            foreach (int side in new[] { -1, 1 }) Prim(PrimitiveType.Cylinder, gate, "Poste", gp + r * span * side + Vector3.up * 3.6f, new Vector3(.7f, 3.6f, .7f), start ? white : orange);
            var beam = Prim(PrimitiveType.Cube, gate, "Viga", gp + Vector3.up * 7f, new Vector3(span * 2f, start ? 1.4f : .7f, .5f), start ? chk : orange); beam.transform.rotation = Quaternion.LookRotation(f, Vector3.up);
            foreach (int dir in new[] { 1 })   // un solo cartel, legible al acercarse
            {
                var tgo = new GameObject("Numero"); tgo.transform.SetParent(gate, false); tgo.transform.position = gp + Vector3.up * (start ? 10.4f : 9.2f) + f * .1f * dir; tgo.transform.rotation = Quaternion.LookRotation(f * dir, Vector3.up);
                var tm = tgo.AddComponent<TextMesh>(); tm.text = start ? "META" : g.ToString(); tm.anchor = TextAnchor.MiddleCenter; tm.fontSize = 100; tm.characterSize = start ? .5f : .3f; tm.color = start ? Color.white : new Color(1f, .8f, .3f);
            }
        }
        // islas dentro del circuito y palmeras
        var rnd = new System.Random(11); var isl = new[] { new Vector4(10, 150, 34, 24), new Vector4(-75, 150, 22, 16), new Vector4(100, 150, 26, 18) };
        foreach (var v in isl)
        {
            var c = new Vector3(v.x, 0, v.y);
            var b = Prim(PrimitiveType.Sphere, root, "Isla", c + Vector3.down * 1.2f, new Vector3(v.z, 5.5f, v.w), sand, true); var mc = b.AddComponent<MeshCollider>(); mc.convex = true; Object.DestroyImmediate(b.GetComponent<SphereCollider>());
            Prim(PrimitiveType.Sphere, root, "Pasto", c + Vector3.up * 0.9f, new Vector3(v.z * .55f, 2.2f, v.w * .55f), grass);
            for (int k = 0; k < 4; k++)
            {
                float a = (float)rnd.NextDouble() * 6.28f, rr = (float)rnd.NextDouble() * .22f; Vector3 pb = c + new Vector3(Mathf.Cos(a) * v.z * rr, 1.8f, Mathf.Sin(a) * v.w * rr); float h = 4f + (float)rnd.NextDouble() * 2f;
                var t = Prim(PrimitiveType.Cylinder, root, "Palmera", pb + Vector3.up * h / 2f, new Vector3(.35f, h / 2f, .35f), trunk); t.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 12 - 6, 0, (float)rnd.NextDouble() * 12 - 6);
                for (int L = 0; L < 7; L++) { var lf = Prim(PrimitiveType.Cube, root, "Hoja", pb + Vector3.up * (h + .2f), new Vector3(.5f, .08f, 3.4f), leaf); lf.transform.rotation = Quaternion.Euler(-18, L * 51f, 0); lf.transform.position = pb + Vector3.up * (h + .1f) + lf.transform.forward * 1.5f; }
            }
        }
        foreach (var rp in new[] { new Vector3(-210, 0, 100), new Vector3(215, 0, 60), new Vector3(40, 0, 300), new Vector3(-110, 0, 285), new Vector3(240, 0, 200), new Vector3(-230, 0, 210) })
        { var rk = Prim(PrimitiveType.Sphere, root, "Roca", rp + Vector3.down * 1f, new Vector3(14 + rp.x % 5, 9, 12), rock, true); rk.transform.rotation = Quaternion.Euler(0, rp.x, 0); }
        BuildFeatures(root, white, orange);
        Debug.Log($"Circuito: {n} puertas, {nb} boyas de borde, largo {JetSkiRivals.Race.TrackData.Length:F0} m");
    }

    static void Overview(Camera c, string path)
    {
        c.orthographic = true; c.orthographicSize = 135; c.transform.position = new Vector3(10, 300, 150); c.transform.rotation = Quaternion.Euler(90, 0, 0);
        var rt = new RenderTexture(1600, 900, 24); c.targetTexture = rt; c.Render();
        RenderTexture.active = rt; var t = new Texture2D(1600, 900); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = null; c.orthographic = false;
    }

    static void Shot(Camera c, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        c.transform.position = new Vector3(5, 2.2f, -6); c.transform.LookAt(new Vector3(0, 1, 6));
        var rt = new RenderTexture(1280, 720, 24); c.targetTexture = rt; c.Render();
        RenderTexture.active = rt; var t = new Texture2D(1280, 720); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = null;
    }
}
