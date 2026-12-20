using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildPlayers
{
    /// <summary>URP elige qué assets de render y qué variantes de shader conservar según la plataforma ACTIVA del editor al empezar la compilación.
    /// Si se compila otra plataforma sin haberla activado antes (BuildPlayer la cambia por dentro, demasiado tarde), se descartan las variantes que
    /// esa plataforma necesita y el juego sale con pantalla blanca/negra. Por eso hay que abrir Unity con «-buildTarget Win64» o «-buildTarget Android».</summary>
    static bool PlataformaActiva(BuildTarget t)
    {
        if (EditorUserBuildSettings.activeBuildTarget == t) return true;
        string msg = $"La plataforma activa es {EditorUserBuildSettings.activeBuildTarget} y esta compilación es para {t}. Cambiá la plataforma primero (File > Build Profiles) o abrí Unity con -buildTarget {(t == BuildTarget.Android ? "Android" : "Win64")}.";
        if (Application.isBatchMode) { Debug.LogError("BUILD CANCELADA: " + msg); EditorApplication.Exit(2); } else EditorUtility.DisplayDialog("Jet Ski Rivals", msg, "OK");
        return false;
    }

    /// <summary>La versión sale de version.txt (la misma que se publica en GitHub). Android necesita además un código de versión que siempre suba: 1.2.3 → 10203.</summary>
    static void AplicarVersion()
    {
        string v = System.IO.File.Exists("version.txt") ? System.IO.File.ReadAllText("version.txt").Trim() : "0.0.1"; var p = v.Split('.'); int Num(int i) => p.Length > i && int.TryParse(p[i], out var n) ? n : 0;
        AplicarIcono.Aplicar(); PlayerSettings.bundleVersion = v; PlayerSettings.Android.bundleVersionCode = Num(0) * 10000 + Num(1) * 100 + Num(2); Debug.Log($"VERSION {v} (código Android {PlayerSettings.Android.bundleVersionCode})");
    }

    [MenuItem("JetSkiRivals/Compilar Windows x64 (desarrollo)")]
    public static void Windows()
    {
        if (!PlataformaActiva(BuildTarget.StandaloneWindows64)) return;
        PlayerSettings.companyName = "JetSkiRivals"; PlayerSettings.productName = "Jet Ski Rivals";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.jetskirivals.game");
        PlayerSettings.runInBackground = true; AplicarVersion();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Bahia.unity" }, locationPathName = "Builds/Windows/JetSkiRivals.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
        Debug.Log("BUILD " + r.summary.result + " " + r.summary.totalErrors + " errores");
        if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    [MenuItem("JetSkiRivals/Compilar Windows x64 (versión final)")]
    public static void WindowsRelease()
    {
        if (!PlataformaActiva(BuildTarget.StandaloneWindows64)) return;
        PlayerSettings.companyName = "JetSkiRivals"; PlayerSettings.productName = "Jet Ski Rivals"; PlayerSettings.runInBackground = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; AplicarVersion();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Bahia.unity" }, locationPathName = "Builds/Release/JetSkiRivals.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
        Debug.Log("BUILD " + r.summary.result + " " + r.summary.totalErrors + " errores");
        if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    [MenuItem("JetSkiRivals/Compilar Android ARM64 (APK de prueba)")]
    public static void Android()
    {
        if (!PlataformaActiva(BuildTarget.Android)) return;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.jetskirivals.game");
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; AplicarVersion();
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Bahia.unity" }, locationPathName = "Builds/Android/JetSkiRivals.apk", target = BuildTarget.Android, options = BuildOptions.None });
        Debug.Log("BUILD " + r.summary.result + " " + r.summary.totalErrors + " errores");
        if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
