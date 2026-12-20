using System.Text;
using UnityEditor;
using UnityEngine;

public static class ProfileSki
{
    [MenuItem("JetSkiRivals/Perfil moto")]
    public static void Run()
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/JetSki/jet-ski.glb");
        var mf = a.GetComponentInChildren<MeshFilter>(); var m = mf.sharedMesh; var v = m.vertices; var tr = mf.transform;
        Debug.Log($"SKIMESH readable={m.isReadable} verts={v.Length} nodeScale={tr.localScale} rot={tr.localRotation.eulerAngles}");
        if (!m.isReadable) return;
        var sb = new StringBuilder("SKIPROFILE z-slice (modelo normalizado, Y arriba)\n");
        for (int i = 0; i < 14; i++)
        {
            float z0 = -0.89f + i * (1.77f / 14), z1 = z0 + 1.77f / 14; float maxY = -9, minY = 9, minX = 9, maxX = -9; int n = 0;
            foreach (var p in v) if (p.z >= z0 && p.z < z1) { n++; maxY = Mathf.Max(maxY, p.y); minY = Mathf.Min(minY, p.y); minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); }
            sb.Append($"z[{z0:F2},{z1:F2}) n={n} y[{minY:F2},{maxY:F2}] x[{minX:F2},{maxX:F2}]\n");
        }
        Debug.Log(sb);
        // vértice más alto (manillar) y su posición
        Vector3 top = v[0]; foreach (var p in v) if (p.y > top.y) top = p; Debug.Log("SKITOP " + top.ToString("F2"));
    }
}
