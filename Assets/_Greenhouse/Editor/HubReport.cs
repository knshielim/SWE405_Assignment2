#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

// Chlorova > Hub > Report (read only): lists the hub progress, wing gates and popup in the open scene.
public static class HubReport
{
    // which scripts each wing runs in the combined scene (to see how Wings B and C finish)
    [MenuItem("Chlorova/Hub/Wing Scripts Report (read only)")]
    public static void Scripts()
    {
        var sb = new System.Text.StringBuilder("Wing scripts\n============\n");
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var n = root.name.ToLowerInvariant();
            if (!(n.StartsWith("wingb") || n.StartsWith("wingc") || n.StartsWith("wing b") || n.StartsWith("wing c"))) continue;
            var counts = root.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m)
                .Select(m => m.GetType()).Where(t => !t.Namespace?.StartsWith("UnityEngine") ?? true)
                .GroupBy(t => t.FullName).OrderBy(g => g.Key).Select(g => g.Key + " x" + g.Count());
            sb.AppendLine(root.name + " (active " + root.activeSelf + "): " + string.Join(", ", counts));
        }
        // anything in the whole project that calls GreenhouseProgress for B or C
        var types = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } })
            .Where(t => t.Name.StartsWith("Bloom") || t.Name.StartsWith("Nursery") || t.Name.Contains("WingB") || t.Name.Contains("WingC")).Select(t => t.Name).OrderBy(x => x);
        sb.AppendLine("Wing B / C script types in the project: " + string.Join(", ", types));
        var text = sb.ToString();
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/WingScriptsReport.txt"), text); } catch { }
        Debug.Log(text);
    }

    [MenuItem("Chlorova/Hub/Wing A Positions (read only)")]
    public static void Positions()
    {
        var sb = new System.Text.StringBuilder("Wing A positions\n================\n");
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("TP_")).OrderBy(t => t.name))
            sb.AppendLine(t.name + " " + t.position.ToString("F2") + " fwd " + t.forward.ToString("F2"));
        foreach (var n in new[] { "Quiz_Canvas", "WingA/Door", "Greenhouse_Progress/Gate Wing A", "TaskBoard_Canvas" })
        { var g = GameObject.Find(n); sb.AppendLine(n + ": " + (g ? g.transform.position.ToString("F2") + " fwd " + g.transform.forward.ToString("F2") : "not found")); }
        foreach (var ns in Object.FindObjectsByType<NarrationStation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine("NarrationStation " + ns.name + " " + ns.transform.position.ToString("F2"));
        var text = sb.ToString();
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/WingAPositions.txt"), text); } catch { }
        Debug.Log(text);
    }

    [MenuItem("Chlorova/Hub/Report (read only)")]
    public static void Run()
    {
        var sb = new System.Text.StringBuilder("Hub report\n==========\n");
        string Path(Transform t) { var s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }

        foreach (var p in Object.FindObjectsByType<GreenhouseProgress>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine("GreenhouseProgress: " + Path(p.transform) + " active=" + p.gameObject.activeInHierarchy + " wings=" + string.Join(", ", p.wings.Select(w => w.id + ":" + w.displayName))
                          + " onWingCompleted=" + p.onWingCompleted.GetPersistentEventCount() + " onAllComplete=" + p.onAllComplete.GetPersistentEventCount());
        foreach (var g in Object.FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine("WingGate " + g.wingId + ": " + Path(g.transform) + " active=" + g.gameObject.activeInHierarchy + " pos=" + g.transform.position + " rotY=" + g.transform.eulerAngles.y
                          + " area=" + g.areaSize + " startsAfter=" + g.areaStartsAfter + " barrier=" + (g.barrier ? g.barrier.name : "-") + " blocker=" + (g.blocker ? g.blocker.name : "-"));
        foreach (var c in Object.FindObjectsByType<CompletionPopup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine("CompletionPopup: " + Path(c.transform) + " panel=" + (c.panel ? Path(c.panel.transform) : "-") + " title=" + (c.titleText ? "yes" : "-") + " detail=" + (c.detailText ? "yes" : "-") + " confetti=" + (c.confetti ? "yes" : "-") + " clip=" + (c.celebrateClip ? c.celebrateClip.name : "-"));

        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var rs = root.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { sb.AppendLine("Root " + root.name + " pos=" + root.transform.position); continue; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine("Root " + root.name + " active=" + root.activeSelf + " bounds centre=" + b.center + " size=" + b.size);
        }
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var n = t.name.ToLowerInvariant();
            if ((n.Contains("door") || n.Contains("entrance") || n.Contains("gate") || n.Contains("doorway")) && t.parent && t.parent.name.IndexOf("door", System.StringComparison.OrdinalIgnoreCase) < 0)
                sb.AppendLine("Door-like: " + Path(t) + " pos=" + t.position);
        }
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (origin) sb.AppendLine("XR Origin start: " + origin.transform.position);

        var text = sb.ToString();
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/HubReport.txt"), text); } catch { }
        Debug.Log(text);
    }
}
#endif
