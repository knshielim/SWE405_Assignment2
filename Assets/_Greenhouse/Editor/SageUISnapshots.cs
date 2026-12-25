#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Testing helpers for the Wing A task levels.
//   Chlorova > UI > Test > Complete Next Task (Play mode)
//   Chlorova > UI > Test > Snapshot Boards (Edit mode only, small and light on the graphics card)
public static class SageUISnapshots
{
    [MenuItem("Chlorova/UI/Test/Complete Next Task (Play mode)")]
    public static void CompleteNext()
    {
        var tr = TaskTracker.Instance;
        if (!Application.isPlaying || !tr) { Debug.LogWarning("[SageUI] Enter Play mode first."); return; }
        var t = tr.tasks.Find(x => !x.done);
        if (t == null) { Debug.Log("[SageUI] All tasks done."); return; }
        tr.Complete(t.id);
        Debug.Log("[SageUI] Completed '" + t.id + "'. Now level " + (tr.CurrentLevel + 1) + " of " + tr.LevelCount + (tr.AllDone ? " (all done)" : ""));
    }

    [MenuItem("Chlorova/UI/Test/Snapshot Boards (Edit mode)")]
    public static void Boards()
    {
        if (Application.isPlaying) { Debug.LogWarning("[SageUI] Only in Edit mode."); return; }
        foreach (var v in Object.FindObjectsByType<TaskBoardView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!v.GetComponent<HandBoardToggle>()) Shot((RectTransform)v.transform, "task_board_v2");
        foreach (var q in Object.FindObjectsByType<QuizManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Shot((RectTransform)q.transform, "quiz_board_v2");
    }

    static void Shot(RectTransform r, string name)
    {
        bool wasOn = r.gameObject.activeSelf; r.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        var c = new Vector3[4]; r.GetWorldCorners(c);
        var center = (c[0] + c[2]) / 2; float h = (c[1] - c[0]).magnitude, w = (c[3] - c[0]).magnitude;
        var go = new GameObject("_Snap") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = Mathf.Max(h, w) * 0.55f; cam.nearClipPlane = 0.01f; cam.farClipPlane = 3f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.94f, .92f, .86f);
        go.transform.position = center - r.forward * 1.2f; go.transform.rotation = Quaternion.LookRotation(r.forward, r.up);
        var rt = new RenderTexture(900, 900, 24); cam.targetTexture = rt; cam.aspect = 1;
        var req = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(900, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        var dir = Path.Combine(Application.dataPath, "../DriveUpload/UISnapshots"); Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        r.gameObject.SetActive(wasOn);
    }
}
#endif
