using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Windows 빌드 자동화
public static class BuildScript
{
    public const string ProductName = "Chrono Survivors";
    private const string OutputDir = "Builds/Windows";
    private static readonly string[] GameScenes = { "Assets/Scenes/MainScene.unity" };

    [MenuItem("Chrono/Build/Windows (Release)")]
    public static void BuildWindowsRelease() => BuildWindows(false);

    [MenuItem("Chrono/Build/Windows (Development)")]
    public static void BuildWindowsDevelopment() => BuildWindows(true);

    public static void BuildWindowsCI()
    {
        bool ok = BuildWindows(false);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    [MenuItem("Chrono/Apply PC Player Settings")]
    public static void ApplyPcPlayerSettings()
    {
        PlayerSettings.productName = ProductName;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.visibleInBackground = true;
        PlayerSettings.forceSingleInstance = true;
        PlayerSettings.usePlayerLog = true;
        AssetDatabase.SaveAssets();
        Debug.Log("[BuildScript] PC player settings applied.");
    }

    public static bool BuildWindows(bool development)
    {
        ApplyPcPlayerSettings();

        string[] scenes = GameScenes.Where(File.Exists).ToArray();
        if (scenes.Length == 0)
        {
            Debug.LogError("[BuildScript] Game scene not found: " + string.Join(", ", GameScenes));
            return false;
        }
        EditorBuildSettings.scenes = scenes.Select(s => new EditorBuildSettingsScene(s, true)).ToArray();

        string folder = development ? OutputDir + "-Dev" : OutputDir;
        string exePath = Path.Combine(folder, ProductName + ".exe");

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildScript] Build succeeded: {exePath} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0}s)");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(exePath);
            return true;
        }

        Debug.LogError($"[BuildScript] Build failed: {summary.result}, errors: {summary.totalErrors}");
        return false;
    }
}
