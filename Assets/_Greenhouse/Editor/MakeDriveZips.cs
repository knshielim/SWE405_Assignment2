#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Chlorova > Build > Make Drive Zips
// Writes Chlorova_BigFiles_v2.zip (the files too big for GitHub) and Chlorova_FullProject_v2.zip
// (the whole project without Library/Temp/_Recovery). If Google Drive for desktop is installed
// (G:/My Drive/Chlorova), they go straight there with the APK and README, and Drive uploads them;
// otherwise they go to DriveUpload next to Assets.
public static class MakeDriveZips
{
    static readonly string[] BigFiles =
    {
        "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity",
        "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity.meta",
        "Assets/_Greenhouse/WingA_Photosynthesis/Prefabs/Big",
        "Assets/_Greenhouse/WingA_Photosynthesis/Prefabs/Big.meta",
        "Assets/_Greenhouse/WingC_Nursery/Prefabs/WingC.prefab",
        "Assets/_Greenhouse/WingC_Nursery/Prefabs/WingC.prefab.meta",
        "Assets/_Greenhouse/WingC_Nursery/Scenes/WingC_Work.unity",
        "Assets/_Greenhouse/WingC_Nursery/Scenes/WingC_Work.unity.meta",
    };

    static readonly string[] FullRoots = { "Assets", "Packages", "ProjectSettings", ".gitignore", ".gitattributes" };
    static readonly string[] Skip = { "Assets/_Recovery", "Assets/Resources" };

    [MenuItem("Chlorova/Build/Make Drive Zips")]
    public static void Make()
    {
        AssetDatabase.SaveAssets();
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string local = Path.Combine(root, "DriveUpload");
        string outDir = DriveFolder() ?? local;
        Directory.CreateDirectory(outDir);
        var log = new System.Text.StringBuilder();
        try
        {
            Zip(root, Path.Combine(outDir, "Chlorova_BigFiles_v2.zip"), BigFiles, false, log);
            Zip(root, Path.Combine(outDir, "Chlorova_FullProject_v2.zip"), FullRoots, true, log);
        }
        catch (Exception e) { log.AppendLine("FAILED: " + e); Debug.LogError("[Zips] " + e); }
        finally { EditorUtility.ClearProgressBar(); }
        // the APK and the team notes travel with the zips
        if (outDir != local)
            foreach (var f in new[] { "Chlorova.apk", "README_FOR_TEAM.txt" })
            {
                string src = Path.Combine(local, f);
                if (!File.Exists(src)) continue;
                                File.Copy(src, Path.Combine(outDir, f), true);
                log.AppendLine("copied " + f);
            }
        log.AppendLine("Saved in: " + outDir);
        File.WriteAllText(Path.Combine(local, "ZipResult.txt"), log.ToString());
        Debug.Log("[Zips] done\n" + log);
    }

    // Google Drive for desktop shows My Drive as a drive letter (G: by default)
    static string DriveFolder()
    {
        foreach (var d in DriveInfo.GetDrives())
        {
            try { var p = Path.Combine(d.RootDirectory.FullName, "My Drive", "Chlorova"); if (Directory.Exists(p)) return p; }
            catch { }
        }
        return null;
    }

    static void Zip(string root, string zipPath, string[] items, bool skipSome, System.Text.StringBuilder log)
    {
        var files = items.SelectMany(i =>
        {
            string p = Path.Combine(root, i);
            if (File.Exists(p)) return new[] { p };
            if (Directory.Exists(p)) return Directory.GetFiles(p, "*", SearchOption.AllDirectories);
            log.AppendLine("missing: " + i);
            return new string[0];
        }).Select(f => f.Replace('\\', '/')).Distinct().ToList();
        string r = root.Replace('\\', '/').TrimEnd('/') + "/";
        if (skipSome) files = files.Where(f => !Skip.Any(s => f.StartsWith(r + s + "/") || f == r + s + ".meta")).ToList();

        string tmp = zipPath + ".tmp";
        if (File.Exists(tmp)) File.Delete(tmp);
        long bytes = 0;
        using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
        {
            for (int i = 0; i < files.Count; i++)
            {
                string rel = files[i].Substring(r.Length);
                if (i % 50 == 0) EditorUtility.DisplayProgressBar("Making " + Path.GetFileName(zipPath), rel, (float)i / files.Count);
                zip.CreateEntryFromFile(files[i], rel, System.IO.Compression.CompressionLevel.Fastest);
                bytes += new FileInfo(files[i]).Length;
            }
        }
        if (File.Exists(zipPath)) File.Delete(zipPath);
        File.Move(tmp, zipPath);
        log.AppendLine($"{Path.GetFileName(zipPath)}: {files.Count} files, {bytes / (1024 * 1024)} MB before compression, {new FileInfo(zipPath).Length / (1024 * 1024)} MB zipped");
    }
}
#endif
