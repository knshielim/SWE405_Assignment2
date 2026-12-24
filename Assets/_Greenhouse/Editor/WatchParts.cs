#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class WatchParts
{
    [MenuItem("Chlorova/Assembly Room/Debug: Watch Parts")]
    static void Add()
    {
        int n = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name != "PartsArea") continue;
            foreach (Transform p in t)
            {
                if (p.name == "PartsTable" || p.GetComponent<PartWatcher>()) continue;
                Undo.AddComponent<PartWatcher>(p.gameObject); n++;
            }
        }
        Debug.Log($"[Watch] Watching {n} parts. Press Play, then copy the [Watch] lines from the Console.");
    }

    [MenuItem("Chlorova/Assembly Room/Debug: Stop Watching Parts")]
    static void Remove()
    {
        foreach (var w in Object.FindObjectsByType<PartWatcher>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Undo.DestroyObjectImmediate(w);
    }
}
#endif
