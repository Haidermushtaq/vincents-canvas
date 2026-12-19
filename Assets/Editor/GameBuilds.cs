using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Editor helper: menu "Vincent's Canvas > Build Mac App" (and WebGL).
// Builds the Game scene into the Builds folder (ignored by git).
public static class GameBuilds
{
    static readonly string[] Scenes = { "Assets/Scenes/Game.unity" };

    [MenuItem("Vincent's Canvas/Build Mac App")]
    public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/Mac/Vincents Canvas.app");

    [MenuItem("Vincent's Canvas/Build WebGL")]
    public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/WebGL");

    static void Build(BuildTarget target, string path)
    {
        var options = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = path,
            target = target,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        if (s.result == BuildResult.Succeeded)
            Debug.Log($"[Vincent's Canvas] Build succeeded: {path} ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:F0}s)");
        else
            Debug.LogError($"[Vincent's Canvas] Build {s.result}: {s.totalErrors} errors. See the Console.");
    }
}
