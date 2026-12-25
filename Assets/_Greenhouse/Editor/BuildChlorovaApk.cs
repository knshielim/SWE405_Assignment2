#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Chlorova > Build > Build APK (Quest)
// Builds the enabled scenes in Build Profiles for Android into DriveUpload/Chlorova.apk
// and writes the result to DriveUpload/BuildResult.txt.
public static class BuildChlorovaApk
{
    [MenuItem("Chlorova/Build/Build APK (Quest)")]
    public static void Build()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) scenes = new[] { "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity" };
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../DriveUpload"));
        Directory.CreateDirectory(dir);
        var apk = Path.Combine(dir, "Chlorova.apk");
        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = apk,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        var s = report.summary;
        var text = $"Result: {s.result}\nScenes: {string.Join(", ", scenes)}\nOutput: {apk}\nSize: {s.totalSize / (1024 * 1024)} MB\nTime: {s.totalTime}\nErrors: {s.totalErrors}  Warnings: {s.totalWarnings}\n";
        foreach (var step in report.steps)
            foreach (var m in step.messages)
                if (m.type == LogType.Error || m.type == LogType.Exception) text += "ERROR: " + m.content + "\n";
        File.WriteAllText(Path.Combine(dir, "BuildResult.txt"), text);
        Debug.Log("[Build] " + s.result + " -> " + apk);
    }
}
#endif
