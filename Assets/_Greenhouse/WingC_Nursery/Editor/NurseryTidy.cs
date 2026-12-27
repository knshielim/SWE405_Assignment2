using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Step 12 of Level 3. Faults that showed in the headset:
/// two pots stood inside each other, the furniture floated 1 to 5 cm above the floor, one corner post flickered
/// against Wing B, the watering can hung over the edge of its rack, and a star covered a label.
/// Changes the open scene only. Safe to run again: it measures first. Does not save the scene.</summary>
public static class NurseryTidy
{
    const string Menu = "Chlorova/Wing C/12 Fix Double Pots And Floor Gaps";
    const float Touch = .0015f;      // how far a leg goes into the floor

    [MenuItem(Menu, true)] static bool CanRun() => !Application.isPlaying;
    [MenuItem(Menu)]
    public static void Run()
    {
        var wing = WingCPhotos.FindWing(); var props = wing ? wing.Find("Nursery Props") : null;
        if (!props) { Debug.LogError("[Wing C] Open a scene with Wing C first."); return; }
        Undo.SetCurrentGroupName("Fix pots and floor gaps");
        float floor = wing.Find("Floor").GetComponent<Renderer>().bounds.max.y;
        int pots = Pots(props), legs = Legs(props, floor), down = Lower(props, floor), corner = Corner(wing); Base(props, floor); Can(wing, props); Star(wing);
        EditorSceneManager.MarkSceneDirty(wing.gameObject.scene); SceneView.RepaintAll();
        Debug.Log($"[Wing C] Tidy: {pots} double pots hidden, {legs} legs reach the floor, {down} things lowered, {corner} corner parts. Press Ctrl+S to keep them.");
    }

    // One pot of each pair stays. The outer ones are terracotta, dark or sage, the inner ones ochre, ivory, coral or blue: two of each in turn.
    static int Pots(Transform props)
    {
        int n = 0, turn = 0;
        foreach (var t in props.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Terracotta Pot"))
        {
            var inner = t.Find("New Pot"); var outer = t.parent.Find("New Pot"); if (!inner || !outer) continue;
            var a = inner.GetComponent<Renderer>(); var b = outer.GetComponent<Renderer>(); if (a.enabled && b.enabled) n += Hide(turn % 4 == 1 || turn % 4 == 2 ? a : b); turn++;
        }
        // the plain stacked pots hold an exact copy of themselves
        foreach (var r in props.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Pot_Only" && r.enabled))
            if (r.transform.parent.TryGetComponent<MeshRenderer>(out var p) && p.enabled && (p.bounds.min - r.bounds.min).sqrMagnitude < 1e-8f && (p.bounds.max - r.bounds.max).sqrMagnitude < 1e-8f) n += Hide(r);
        return n;
    }
    static int Hide(Renderer r) { Undo.RecordObject(r, "Hide pot"); r.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(r); return 1; }

    // Legs and frames grow down to the floor. The top stays, so nothing that stands on them moves.
    static int Legs(Transform props, float floor)
    {
        int n = 0;
        foreach (var r in props.GetComponentsInChildren<MeshRenderer>())
        {
            var t = r.transform; var b = r.bounds; float gap = b.min.y - floor; if (!r.enabled || gap < .001f || gap > .06f || b.size.y < .35f || Vector3.Dot(t.up, Vector3.up) < .9999f) continue;
            var set = t.parent.name; if (!(t.name.StartsWith("Table_Leg") || set == "Utility Sink" || set == "Wash Drying Rack" || set == "Three-Tier Display Shelf" || set == "Ivy Cluster")) continue;
            if (t.childCount > 0) { Debug.LogWarning("[Wing C] Left alone, it carries something: " + set + "/" + t.name, t); continue; }
            Undo.RecordObject(t, "Leg to the floor"); var s = t.localScale; s.y *= (b.size.y + gap + Touch) / b.size.y; t.localScale = s; t.position += Vector3.up * (b.max.y - r.bounds.max.y);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t); n++;
        }
        return n;
    }

    static int Lower(Transform props, float floor)
    {
        int n = 0;
        void Down(float up, params string[] paths)
        {
            var ts = paths.Select(p => props.Find(p)).ToArray(); if (ts.Any(t => !t)) { Debug.LogWarning("[Wing C] Not found: " + string.Join(", ", paths)); return; }
            float gap = ts[0].GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh && f.sharedMesh.vertexCount > 0 && f.GetComponent<Renderer>().enabled).Min(f => { var m = f.transform.localToWorldMatrix; return f.sharedMesh.vertices.Min(v => m.MultiplyPoint3x4(v).y); }) - floor - up;
            if (gap < .001f || gap > .06f) return;
            foreach (var t in ts) { Undo.RecordObject(t, "Down to the floor"); t.position += Vector3.down * gap; PrefabUtility.RecordPrefabInstancePropertyModifications(t); n++; }
        }
        const string prep = "03 Seed Prep Workstation/", show = "01 Growth and Specimen Displays/", shelf = "05 Nursery Shelving/", wash = "06 Wash Station/";
        Down(0, show + "Display Sign 01"); Down(0, show + "Display Sign 02"); Down(0, shelf + "Nursery Sign"); Down(0, shelf + "Nursery Crate");
        Down(0, prep + "Storage Bin 01"); Down(0, prep + "Storage Bin 02"); Down(0, prep + "Storage Bin 03");
        Down(0, prep + "Workbench Crate 01"); Down(0, prep + "Workbench Crate 02", prep + "Workbench Crate 03"); Down(0, prep + "Workbench Crate 04");
        Down(0, wash + "Wash Bucket 01"); Down(0, wash + "Wash Bucket 02"); Down(.001f, "10 Foliage and Entry Details/Entrance Mat");
        return n;
    }

    // The seed cabinet holds the drawers, so it stays where it is and gets a low base.
    static void Base(Transform props, float floor)
    {
        var cabinet = props.Find("04 Potting and Seed Storage/Six-Drawer Seed Cabinet"); var body = cabinet.Find("Cube (1)").GetComponent<MeshRenderer>(); var b = body.bounds; if (cabinet.Find("Base") || b.min.y - floor < .003f) return;
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "Base"; Undo.RegisterCreatedObjectUndo(g, "Cabinet base");
        float high = b.min.y + .004f - (floor - Touch); g.transform.position = new Vector3(b.center.x, floor - Touch + high / 2, b.center.z); g.transform.localScale = new Vector3(b.size.x - .03f, high, b.size.z - .03f);
        g.GetComponent<Renderer>().sharedMaterial = body.sharedMaterial; g.transform.SetParent(cabinet, true); g.isStatic = body.gameObject.isStatic; g.layer = body.gameObject.layer;
    }

    // The watering can hung over the edge of the rack and touched a spray bottle: the bottles go to the empty shelf below, the can moves in.
    static void Can(Transform wing, Transform props)
    {
        var rack = props.Find("06 Wash Station/Wash Drying Rack"); var can = wing.Find("Level 3/Station 3 Care/Watering Can"); float top = rack.Find("Cube (14)").GetComponent<Renderer>().bounds.max.y, below = rack.Find("Cube (13)").GetComponent<Renderer>().bounds.max.y; int n = 0;
        foreach (var name in new[] { "Spray Bottle", "Spray Bottle (1)" }) { var t = rack.Find(name); if (t.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y) < top) continue; Undo.RecordObject(t, "Bottle"); t.position += Vector3.down * (top - below); PrefabUtility.RecordPrefabInstancePropertyModifications(t); n++; }
        if (n > 0) { Undo.RecordObject(can, "Can"); can.position += wing.TransformVector(new Vector3(.11f, 0, -.21f)); PrefabUtility.RecordPrefabInstancePropertyModifications(can); }
    }

    // From its ring the star of station 1 covered the label "Drawer A". The ring stays.
    static void Star(Transform wing)
    {
        const float High = 1.15f; var spot = wing.Find("Level 3").GetComponentInChildren<NurseryMarker>(true).spots.First(x => x.name == "Spot seed"); var at = spot.localPosition; if (at.y > High - .001f) return;
        var ring = spot.GetChild(0); Undo.RecordObject(spot, "Star"); Undo.RecordObject(ring, "Star"); ring.localPosition += Vector3.down * (High - at.y); at.y = High; spot.localPosition = at; EditorUtility.SetDirty(spot); EditorUtility.SetDirty(ring);
    }

    // These parts lie exactly in the parts of Wing B and the hub, in another white. 3 mm larger, and always the same one is in front.
    static int Corner(Transform wing)
    {
        int n = 0;
        foreach (var name in new[] { "Pillar (7)", "Beam (4)", "Roof (3)", "Beam (2)" }) { var t = wing.Find("Skeleton/" + name); if (!t || !NurserySurfaces.SameSize(t)) continue; NurserySurfaces.Shrink(t, -.003f); n++; }
        return n;
    }
}
