using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Editor helper: menu "Vincent's Canvas > Build Mac App" (and Windows, WebGL, Android APK).
// Command line APK: Unity -batchmode -quit -projectPath . -executeMethod GameBuilds.BuildAndroidCI
// Builds the Game scene into the Builds folder (ignored by git).
public static class GameBuilds
{
    static readonly string[] Scenes = { "Assets/Scenes/Game.unity" };

    // Shown on the main menu and in the app stores' version fields. Raise both for each release.
    const string Version = "1.1";
    const int AndroidVersionCode = 2;

    [MenuItem("Vincent's Canvas/Build Mac App")]
    public static void BuildMac() => _ = Build(BuildTarget.StandaloneOSX, "Builds/Mac/Vincents Canvas.app");

    [MenuItem("Vincent's Canvas/Build Windows App")]
    public static void BuildWindows() => _ = Build(BuildTarget.StandaloneWindows64, "Builds/Windows/VincentsCanvas.exe");

    // For batch mode: exits with an error code if the build fails
    public static void BuildWindowsCI()
    {
        if (!Build(BuildTarget.StandaloneWindows64, "Builds/Windows/VincentsCanvas.exe")) EditorApplication.Exit(1);
    }

    [MenuItem("Vincent's Canvas/Build WebGL")]
    public static void BuildWebGL() => _ = Build(BuildTarget.WebGL, "Builds/WebGL");

    [MenuItem("Vincent's Canvas/Build Android APK")]
    public static void BuildAndroid()
    {
        PrepareAndroid();
        Build(BuildTarget.Android, "Builds/Android/VincentsCanvas.apk");
    }

    // For batch mode: exits with an error code if the build fails
    public static void BuildAndroidCI()
    {
        PrepareAndroid();
        if (!Build(BuildTarget.Android, "Builds/Android/VincentsCanvas.apk")) EditorApplication.Exit(1);
    }

    static void PrepareAndroid()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = false;   // plain .apk, not .aab
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.vincentscanvas.game");
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }

    static bool Build(BuildTarget target, string path)
    {
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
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
        return s.result == BuildResult.Succeeded;
    }
}
