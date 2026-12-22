using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes the Wing C (Level 3) work scene: copies the main scene file, then removes the parts
/// that belong to the other wings from the copy. The main scene is only read, never saved.
/// </summary>
public static class CreateWingCLevel3Scene
{
    const string MainScene = "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity";
    const string WorkScene = "Assets/_Greenhouse/WingC_Nursery/Scenes/WingC_Level3.unity";

    // Top-level objects that are not needed while working on Wing C.
    static readonly string[] Remove =
    {
        "WingA", "WingA Props", "WingB", "WingB_Root", "Hub", "Porch",
        "Third Person Walkthrough - Recording", "Cinematic Showcase - Wing C and Front Grounds",
    };

    [MenuItem("Chlorova/Wing C/Create Level 3 Scene")]
    static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Wing C", "Stop Play mode first.", "OK");
            return;
        }
        if (File.Exists(WorkScene))
        {
            EditorUtility.DisplayDialog("Wing C", "WingC_Level3 already exists, so nothing was changed.", "OK");
            return;
        }
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var open = EditorSceneManager.GetSceneAt(i);
            if (!open.isDirty) continue;
            bool discard = EditorUtility.DisplayDialog("Wing C",
                $"'{open.name}' has unsaved changes. Continuing closes it WITHOUT saving them.",
                "Continue without saving", "Cancel");
            if (!discard) return;
        }

        if (!AssetDatabase.CopyAsset(MainScene, WorkScene))
        {
            Debug.LogError("[Wing C] Could not copy the main scene.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(WorkScene, OpenSceneMode.Single);
        if (scene.path != WorkScene)
        {
            Debug.LogError("[Wing C] The work scene did not open, so nothing was removed.");
            return;
        }

        int removed = 0;
        foreach (var root in scene.GetRootGameObjects().Where(r => Remove.Contains(r.name)))
        {
            // Keep the sun if it sits inside a group that is about to be removed.
            foreach (var sun in root.GetComponentsInChildren<Light>(true).Where(l => l.type == LightType.Directional))
            {
                var copy = new GameObject("Sun (" + sun.name + ")");
                copy.transform.SetPositionAndRotation(sun.transform.position, sun.transform.rotation);
                EditorUtility.CopySerialized(sun, copy.AddComponent<Light>());
                copy.SetActive(sun.gameObject.activeInHierarchy);
            }
            Object.DestroyImmediate(root);
            removed++;
        }

        var wing = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "WingC");
        bool saved = EditorSceneManager.SaveScene(scene);
        if (wing != null)
        {
            Selection.activeGameObject = wing;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        }
        Debug.Log($"[Wing C] WingC_Level3 ready. Removed {removed} of {Remove.Length} groups, WingC found: {wing != null}, saved: {saved}.");
    }
}
