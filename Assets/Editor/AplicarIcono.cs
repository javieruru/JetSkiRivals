using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

/// <summary>Ícono del juego (el que eligió el usuario): se incrusta en el .exe (acceso directo, barra de tareas) y en el APK (pantalla de inicio del celular).</summary>
public static class AplicarIcono
{
    const string Icono = "Assets/Art/Icono/JSR_Icono.png", Fondo = "Assets/Art/Icono/JSR_Adaptive_Fondo.png", Frente = "Assets/Art/Icono/JSR_Adaptive_Frente.png";

    static Texture2D Cargar(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter; if (imp == null) return null;
        if (imp.textureType != TextureImporterType.Default || !imp.isReadable || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed)
        {
            imp.textureType = TextureImporterType.Default; imp.isReadable = true; imp.mipmapEnabled = false; imp.npotScale = TextureImporterNPOTScale.None; imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static void Aplicar()
    {
        var tex = Cargar(Icono); if (tex == null) { Debug.LogWarning("ICONO: falta " + Icono + " (se usa el ícono por defecto de Unity)"); return; }
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);   // Windows: ícono por defecto (se incrusta en el .exe)
        var fondo = Cargar(Fondo); var frente = Cargar(Frente); var android = UnityEditor.Build.NamedBuildTarget.Android;
        // Android (Unity 6 solo usa el ícono adaptativo y de ahí saca el clásico y el redondo): fondo azul + imagen al 62 % (no se recorta con ninguna máscara)
        if (fondo != null && frente != null) { var ad = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive); foreach (var i in ad) i.SetTextures(fondo, frente); PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, ad); }
        Debug.Log("ICONO aplicado: " + Icono + " (Windows + Android adaptativo)");
    }
}
