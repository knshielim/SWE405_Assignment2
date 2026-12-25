using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The main scene stored thousands of identical copies of the same few hundred meshes.
/// This saves each different mesh once in an asset file and points every object at that one copy.
/// No object is added, removed or moved. Safe to run again if the scene grows.
/// </summary>
public static class ShrinkMainScene
{
    const string ScenePath = "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity";
    const string Folder = "Assets/_Greenhouse/Scenes/SceneMeshes";
    const int VertsPerFile = 300000;

    static readonly Dictionary<Mesh, string> hashes = new Dictionary<Mesh, string>();

    [MenuItem("Chlorova/Shrink Main Scene (share identical meshes)")]
    static void Menu()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath) { Debug.LogError("[Shrink] Open the main scene first."); return; }
        Shrink();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    // Command line: record, shrink, record, save. The report folder comes from -shrinkReport.
    public static void BatchShrink()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Snapshot("1_before.txt");
        Shrink();
        Snapshot("2_after.txt");
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("[Shrink] Scene was not saved.");
        AssetDatabase.SaveAssets();
    }

    // Command line, in a new Unity process: read the saved scene back, and save a copy to see if it grows again.
    public static void BatchVerify()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        Snapshot("3_reopened.txt");
        string copy = "Assets/_Greenhouse/Scenes/ShrinkTest_Temp.unity";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, copy, true);
        Debug.Log($"[Shrink] Saved again as a copy: {new FileInfo(copy).Length / 1e6:F1} MB");
        AssetDatabase.DeleteAsset(copy);
    }

    static void Shrink()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder).Replace('\\', '/'), Path.GetFileName(Folder));

        // Meshes that an earlier run already stored.
        var shared = new Dictionary<string, Mesh>();
        foreach (var f in Directory.GetFiles(Folder, "*.asset"))
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/')).OfType<Mesh>()) shared[Hash(m)] = m;

        string file = null; int verts = 0, stored = 0, links = 0, oldLinks = 0;
        Mesh Shared(Mesh m)
        {
            string h = Hash(m);
            if (shared.TryGetValue(h, out var s)) return s;
            if (file == null || verts > VertsPerFile)
            {
                int n = 1; while (File.Exists(file = $"{Folder}/MainScene_Meshes_{n}.asset")) n++;
                verts = 0;
                AssetDatabase.CreateAsset(new Mesh { name = Path.GetFileNameWithoutExtension(file) }, file);
            }
            var copy = Object.Instantiate(m);
            copy.name = $"Shared_{h.Substring(0, 10)}"; copy.hideFlags = HideFlags.None;
            AssetDatabase.AddObjectToAsset(copy, file);
            verts += m.vertexCount; stored++;
            return shared[h] = copy;
        }

        var roots = scene.GetRootGameObjects();
        foreach (var c in roots.SelectMany(g => g.GetComponentsInChildren<Component>(true)))
        {
            if (!c || c is Transform) continue;
            var so = new SerializedObject(c); var p = so.GetIterator(); bool changed = false;
            while (p.Next(true))
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue is Mesh m && InScene(m))
                { p.objectReferenceValue = Shared(m); changed = true; links++; }
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Prefab instances can also keep links for parts that are no longer visible in the scene.
        foreach (var root in roots.SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).Where(PrefabUtility.IsOutermostPrefabInstanceRoot).ToList())
        {
            var mods = PrefabUtility.GetPropertyModifications(root);
            if (mods == null) continue;
            bool changed = false;
            foreach (var mod in mods) if (mod.objectReference is Mesh m && InScene(m)) { mod.objectReference = Shared(m); changed = true; oldLinks++; }
            if (changed) PrefabUtility.SetPropertyModifications(root, mods);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[Shrink] Stored {stored} different meshes, changed {links} links on objects and {oldLinks} leftover prefab links.");
    }

    // Text meshes are rebuilt by TextMeshPro and never saved, so they are left alone.
    static bool InScene(Mesh m) => m && !EditorUtility.IsPersistent(m) && (m.hideFlags & HideFlags.DontSaveInEditor) == 0;

    static string Hash(Mesh m)
    {
        if (hashes.TryGetValue(m, out var h)) return h;
        string json = EditorJsonUtility.ToJson(m);
        // The name and hide flags differ between copies of the same shape, so they are left out.
        json = System.Text.RegularExpressions.Regex.Replace(json, "^(.{0,400}?)\"m_Name\":\"[^\"]*\"", "$1");
        json = System.Text.RegularExpressions.Regex.Replace(json, "^(.{0,400}?)\"m_ObjectHideFlags\":\\d+", "$1");
        using (var md5 = MD5.Create()) h = string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes(json)).Select(b => b.ToString("x2")));
        return hashes[m] = h;
    }

    // One line per object and component: place in the hierarchy, transform, mesh content, materials.
    static void Snapshot(string name)
    {
        var args = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(args, "-shrinkReport");
        string dir = args[i + 1]; Directory.CreateDirectory(dir);
        using (var w = new StreamWriter(Path.Combine(dir, name)))
        {
            void Visit(Transform t, string path)
            {
                var g = t.gameObject;
                w.WriteLine($"{path}|{g.activeSelf}|{t.localPosition:F4}|{t.localRotation:F4}|{t.localScale:F4}");
                foreach (var c in g.GetComponents<Component>())
                {
                    string extra = "";
                    if (c is MeshFilter f) extra = MeshId(f.sharedMesh);
                    else if (c is MeshCollider k) extra = MeshId(k.sharedMesh) + " " + k.convex;
                    else if (c is Renderer r) extra = r.enabled + " " + string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "none"));
                    w.WriteLine($"{path}#{(c ? c.GetType().Name : "MISSING SCRIPT")}|{extra}");
                }
                for (int n = 0; n < t.childCount; n++) Visit(t.GetChild(n), $"{path}/{n}:{t.GetChild(n).name}");
            }
            foreach (var g in EditorSceneManager.GetActiveScene().GetRootGameObjects()) Visit(g.transform, g.transform.GetSiblingIndex() + ":" + g.name);
        }
        Debug.Log("[Shrink] Snapshot " + name);
    }

    static string MeshId(Mesh m)
    {
        if (!m) return "NO MESH";
        if ((m.hideFlags & HideFlags.DontSaveInEditor) != 0) return "generated";
        string p = AssetDatabase.GetAssetPath(m);
        return p == "" || p.StartsWith(Folder) ? Hash(m) : p + ":" + m.name;
    }
}
