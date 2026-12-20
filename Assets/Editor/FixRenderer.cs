using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class FixRenderer
{
    [MenuItem("JetSkiRivals/Quitar SSAO de los renderers")]
    public static void Run()
    {
        foreach (var path in new[] { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" })
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path); if (rd == null) continue;
            var so = new SerializedObject(rd); var feats = so.FindProperty("m_RendererFeatures"); var map = so.FindProperty("m_RendererFeatureMap"); int removed = 0;
            for (int i = feats.arraySize - 1; i >= 0; i--)
            {
                var f = feats.GetArrayElementAtIndex(i).objectReferenceValue;
                if (f is ScreenSpaceAmbientOcclusion) { Object.DestroyImmediate(f, true); feats.DeleteArrayElementAtIndex(i); if (feats.arraySize > i) feats.DeleteArrayElementAtIndex(i); map.DeleteArrayElementAtIndex(i); removed++; }
            }
            so.ApplyModifiedProperties(); EditorUtility.SetDirty(rd); Debug.Log($"RENDERER {path}: SSAO quitados {removed}, features restantes {feats.arraySize}");
        }
        AssetDatabase.SaveAssets();
    }
}
