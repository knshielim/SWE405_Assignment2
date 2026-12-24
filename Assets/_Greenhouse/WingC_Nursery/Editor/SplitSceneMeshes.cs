using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Moves the meshes that are stored inside the open Wing C scene into a few asset files, so the scene
/// stays small and every file is under GitHub's 100 MB limit without Git LFS. Nothing changes in the
/// scene itself: every object keeps using the same mesh. Safe to run again after new objects are added.
/// </summary>
public static class SplitSceneMeshes
{
    const string Folder = "Assets/_Greenhouse/WingC_Nursery/Models/SceneMeshes";
    const int VertsPerFile = 450000;

    [MenuItem("Chlorova/Wing C/6 Move Scene Meshes To Files")]
    static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WingC_Level3") { Debug.LogError("[Wing C] Open WingC_Level3 first."); return; }

        var meshes = new HashSet<Mesh>();
        foreach (var c in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)))
        {
            if (c is MeshFilter f) Add(f.sharedMesh, meshes);
            else if (c is MeshCollider k) Add(k.sharedMesh, meshes);
            else if (c is MonoBehaviour)
            {
                var p = new SerializedObject(c).GetIterator();
                while (p.Next(true)) if (p.propertyType == SerializedPropertyType.ObjectReference) Add(p.objectReferenceValue as Mesh, meshes);
            }
        }
        if (meshes.Count == 0) { Debug.Log("[Wing C] No meshes inside the scene, nothing to move."); return; }

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Greenhouse/WingC_Nursery/Models", "SceneMeshes");
        string file = null; int verts = 0, files = 0;
        foreach (var m in meshes)
        {
            if (file == null || verts > VertsPerFile)
            {
                int n = 1; while (System.IO.File.Exists(file = $"{Folder}/WingC_SceneMeshes_{n}.asset")) n++;
                verts = 0; files++;
                AssetDatabase.CreateAsset(new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(file) }, file);
            }
            m.hideFlags = HideFlags.None;
            AssetDatabase.AddObjectToAsset(m, file); // the same mesh object, so all references stay valid
            verts += m.vertexCount;
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Wing C] Moved {meshes.Count} meshes into {files} files.");
    }

    // Text meshes are rebuilt by TextMeshPro every time and are never saved, so they are left alone.
    static void Add(Mesh m, HashSet<Mesh> list) { if (m && !EditorUtility.IsPersistent(m) && (m.hideFlags & HideFlags.DontSaveInEditor) == 0) list.Add(m); }
}
