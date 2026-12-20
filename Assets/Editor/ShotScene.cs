using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using JetSkiRivals.World;

/// <summary>Renderiza la bahía desde varios ángulos y para cada hora del día, sin compilar el juego (iteración rápida del agua/cielo).</summary>
public static class ShotScene
{
    static string Arg(string n, string d) { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return d; }

    public static void Run()
    {
        Directory.CreateDirectory("Screenshots"); JetSkiRivals.Race.TrackFeatures.Build(); JetSkiRivals.Race.PowerUps.Build();
        EditorSceneManager.OpenScene("Assets/Scenes/Bahia.unity");
        var tod = Object.FindFirstObjectByType<TimeOfDay>(); var ws = Object.FindFirstObjectByType<WaterSurface>(); var cam = Camera.main;
        typeof(TimeOfDay).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tod, null);
        ws.Rebuild(2); WaveField.Time = double.Parse(Arg("-t", "11"));
        string views = Arg("-views", "juego,bajo,alto"); int W = 960, H = 540;
        if (Arg("-pilotos", "0") == "1")
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MotoJugador.prefab"); var ski = (GameObject)PrefabUtility.InstantiatePrefab(pf); ski.transform.position = new Vector3(0, WaveField.Height(0, -40) + .4f, -40);
            tod.SetImmediate(int.Parse(Arg("-tod", "1"))); if (tod.probe) tod.probe.RenderProbe(); typeof(TimeOfDay).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tod, null);
            var sv = ski.GetComponentInChildren<JetSkiRivals.Gameplay.SkiVisual>(); var pr = ski.GetComponentInChildren<JetSkiRivals.Gameplay.PilotRigs>(); sv.Apply(0); sv.ApplyVest(JetSkiRivals.Meta.Profile.VestCol[0]);
            foreach (var ik in ski.GetComponentsInChildren<JetSkiRivals.Gameplay.RiderIK>(true)) ik.GetType().GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ik, null);
            int tw = 480, th = 420, n = JetSkiRivals.Meta.PilotLook.Presets.Length; string mode = Arg("-modo", "cara"); var sheet = new Texture2D(tw * 4, th * ((n + 3) / 4), TextureFormat.RGB24, false);
            for (int i = 0; i < n; i++)
            {
                int look = i < n ? JetSkiRivals.Meta.PilotLook.Presets[i].look : 0; string lk = Arg("-look", ""); if (lk != "") look = int.Parse(lk) + 0 * i;
                pr.Apply(look);
                if (Arg("-solovest", "0") == "1") { var rgS = pr.rigs[JetSkiRivals.Meta.PilotLook.Get(look, JetSkiRivals.Meta.PilotLook.F.Gender)]; rgS.body.enabled = false; }
                if (Arg("-noik", "0") != "1") foreach (var ik in ski.GetComponentsInChildren<JetSkiRivals.Gameplay.RiderIK>(false)) ik.GetType().GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ik, null);
                Transform head = null; foreach (var t in ski.GetComponentsInChildren<Transform>(false)) if (t.name == "Head") head = t;
                Vector3 c = head.position + Vector3.up * (mode == "cara" ? .02f : -.25f); Vector3 dir = mode == "cara" ? new Vector3(.55f, .12f, 1f) : mode == "lado" ? new Vector3(1f, .1f, .1f) : new Vector3(-.5f, .35f, -1f);
                cam.transform.position = c + dir.normalized * (mode == "cara" ? 1.05f : 2.4f); cam.transform.LookAt(c); cam.fieldOfView = mode == "cara" ? 30 : 38; ws.transform.position = new Vector3(c.x, 0, c.z); Shader.SetGlobalFloat("_JSRWaveTime", (float)WaveField.Time);
                var rt = new RenderTexture(tw, th, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(tw, th, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, tw, th), 0, 0); tex.Apply();
                sheet.SetPixels((i % 4) * tw, (((n + 3) / 4) - 1 - i / 4) * th, tw, th, tex.GetPixels()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
            }
            File.WriteAllBytes($"Screenshots/pilotos_{mode}.png", sheet.EncodeToPNG()); Debug.Log("SHOT pilotos_" + mode); return;
        }
        if (Arg("-moto", "0") == "1")
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MotoJugador.prefab"); var ski = (GameObject)PrefabUtility.InstantiatePrefab(pf); ski.transform.position = new Vector3(0, WaveField.Height(0, -40) + .4f, -40);
            foreach (var ik in ski.GetComponentsInChildren<JetSkiRivals.Gameplay.RiderIK>()) { ik.GetType().GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ik, null); ik.GetType().GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ik, null); }
            tod.SetImmediate(int.Parse(Arg("-tod", "1"))); if (tod.probe) tod.probe.RenderProbe(); typeof(TimeOfDay).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tod, null);
            Vector3 c = ski.transform.position + Vector3.up * .3f; var dirs = new[] { new Vector3(1, .25f, 0), new Vector3(.8f, .35f, .9f), new Vector3(-.8f, .35f, -1f), new Vector3(0, 1.4f, -.7f) }; float[] dist = { 5.2f, 5f, 5f, 4.6f };
            var sheet = new Texture2D(W * 2, H * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < 4; i++)
            {
                cam.transform.position = c + dirs[i].normalized * dist[i]; cam.transform.LookAt(c); cam.fieldOfView = 40; ws.transform.position = new Vector3(c.x, 0, c.z); Shader.SetGlobalFloat("_JSRWaveTime", (float)WaveField.Time);
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
                sheet.SetPixels((i % 2) * W, (1 - i / 2) * H, W, H, t.GetPixels()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
            }
            File.WriteAllBytes("Screenshots/moto_marea.png", sheet.EncodeToPNG()); Debug.Log("SHOT moto_marea"); return;
        }
        foreach (var v in views.Split(','))
        {
            Vector3 pos, look; float fov = 60;
            switch (v)
            {
                case "bajo": pos = new Vector3(0, 0.9f, 70); look = new Vector3(40, 0.2f, 74); break;
                case "alto": pos = new Vector3(-20, 18, 40); look = new Vector3(30, 0, 80); fov = 70; break;
                case "rampa": { var q = JetSkiRivals.Race.TrackFeatures.Ramps[int.Parse(Arg("-n", "0"))]; pos = q.c - q.f * 22f + q.r * 7f + Vector3.up * 3.2f; look = q.c + q.f * 6f + Vector3.up * 1.2f; fov = 62; break; }
                case "rampalado": { var q = JetSkiRivals.Race.TrackFeatures.Ramps[int.Parse(Arg("-n", "0"))]; pos = q.c + q.r * 20f - q.f * 4f + Vector3.up * 2.2f; look = q.c + q.f * 5f + Vector3.up * 2f; fov = 58; break; }
                case "impulso": { var q = JetSkiRivals.Race.TrackFeatures.Pads[int.Parse(Arg("-n", "0"))]; pos = q.c - q.f * 18f + Vector3.up * 3.5f; look = q.c + q.f * 2f; fov = 60; break; }
                case "barriles": { var b = JetSkiRivals.Race.TrackFeatures.Barrels[int.Parse(Arg("-n", "0"))]; var d = (JetSkiRivals.Race.TrackData.Pts[JetSkiRivals.Race.TrackData.NearestGlobal(b)] - b).normalized; pos = b + d * 12f + Vector3.up * 3.5f + Vector3.Cross(d, Vector3.up) * 5f; look = b + Vector3.up * .5f; fov = 58; break; }
                case "faro": pos = new Vector3(-40, 8, 118); look = new Vector3(10, 11, 150); fov = 60; break;
                case "objetos":
                {
                    JetSkiRivals.Race.PowerUps.Build(); var b = JetSkiRivals.Race.PowerUps.Boxes[1]; var pm = Object.FindFirstObjectByType<JetSkiRivals.Net.PowerUpManager>(); var f = JetSkiRivals.Race.TrackData.Tan[JetSkiRivals.Race.TrackData.NearestGlobal(b)]; f.y = 0; f.Normalize(); var r = new Vector3(f.z, 0, -f.x);
                    var tpls = new[] { pm.boxTemplate, pm.torpedoTemplate, pm.mineTemplate, pm.shieldTemplate }; float[] off = { -4.5f, -1.5f, 1.5f, 4.5f };
                    for (int k = 0; k < 4; k++) { var g = Object.Instantiate(tpls[k]); g.SetActive(true); var p0 = b + r * off[k]; g.transform.position = new Vector3(p0.x, WaveField.Height(p0.x, p0.z) + (k == 0 ? 1.6f : k == 3 ? 1.1f : .7f), p0.z); g.transform.rotation = Quaternion.LookRotation(k == 1 ? f : (f + r * .6f).normalized); if (k == 3) g.transform.localScale = Vector3.one * 2.4f; }
                    pos = b - f * 11f + r * 1.5f + Vector3.up * 3.4f; look = b + Vector3.up * 1f; fov = 52; break;
                }
                case "muelle": pos = new Vector3(-9, 2.6f, -9); look = new Vector3(0, 0.8f, 6); break;
                default: pos = new Vector3(-26, 2.4f, 59); look = new Vector3(20, 0.3f, 63); break;
            }
            var sheet = new Texture2D(W * 2, H * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < 4; i++)
            {
                tod.SetImmediate(i); if (tod.probe) tod.probe.RenderProbe(); typeof(TimeOfDay).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tod, null);
                ws.SendMessage("LateUpdate"); cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov; ws.transform.position = new Vector3(pos.x, 0, pos.z);
                Shader.SetGlobalFloat("_JSRWaveTime", (float)WaveField.Time);
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
                sheet.SetPixels((i % 2) * W, (1 - i / 2) * H, W, H, t.GetPixels()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
            }
            File.WriteAllBytes($"Screenshots/horas_{v}.png", sheet.EncodeToPNG()); Debug.Log("SHOT horas_" + v);
        }
    }
}
