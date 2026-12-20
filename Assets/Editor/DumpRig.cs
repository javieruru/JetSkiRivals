using System.Text;
using UnityEditor;
using UnityEngine;

public static class DumpRig
{
    [MenuItem("JetSkiRivals/Volcar esqueleto")]
    public static void Run()
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Pilot/Superhero_Male_FullBody.fbx");
        var sb = new StringBuilder(); Walk(a.transform, 0, sb); Debug.Log("RIG\n" + sb);
        foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>()) Debug.Log($"SMR {smr.name} verts {smr.sharedMesh.vertexCount} tris {smr.sharedMesh.triangles.Length / 3} subm {smr.sharedMesh.subMeshCount} mats {string.Join(",", System.Array.ConvertAll(smr.sharedMaterials, m => m ? m.name : "null"))} bones {smr.bones.Length}");
        var t = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/JetSki/jet-ski.glb"); foreach (var o in t) if (o is Texture2D tx) Debug.Log($"TEX {tx.name} {tx.width}x{tx.height} readable={tx.isReadable} fmt={tx.format}");
        foreach (var o in t) if (o is Material m) Debug.Log("MAT " + m.name + " shader " + m.shader.name);
    }
    static void Walk(Transform t, int d, StringBuilder sb) { sb.Append(new string(' ', d * 2)).Append(t.name).Append("  pos ").Append(t.localPosition.ToString("F2")).Append('\n'); foreach (Transform c in t) Walk(c, d + 1, sb); }
}
