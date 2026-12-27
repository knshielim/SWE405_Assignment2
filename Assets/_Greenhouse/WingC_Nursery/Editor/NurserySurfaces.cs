using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Step 8 of Level 3: surfaces that lay exactly on top of each other flickered (floor edge, glass, table planks).
/// Moves one of the two a few millimetres. Also sets the texts of station 1. Changes the open scene only, not the prefab,
/// materials or meshes. Safe to run again: a part that no longer stands where the prefab has it is left alone. Does not save the scene.</summary>
public static class NurserySurfaces
{
    const string Menu = "Chlorova/Wing C/8 Fix Flicker And Station 1 Text";
    const float Edge = .004f, Plank = .0035f, Beam = .006f;

    [MenuItem(Menu, true)] static bool CanRun() => !Application.isPlaying;
    [MenuItem(Menu)]
    static void Run()
    {
        var wing = WingCPhotos.FindWing(); var root = wing ? wing.Find(BuildNurseryObjects.RootName) : null;
        if (!root) { Debug.LogError("[Wing C] Open WingC_Level3 first."); return; }
        Undo.SetCurrentGroupName("Fix flicker");
        var all = wing.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.transform.IsChildOf(root)).Select(r => r.transform).ToArray();
        int skipped = 0;
        Transform[] Pick(System.Func<Transform, bool> ok) { var a = all.Where(ok).ToArray(); var b = a.Where(Untouched).ToArray(); skipped += a.Length - b.Length; return b; }

        var beams = Pick(t => t.parent.name == "Skeleton" && new[] { "Beam (4)", "Beam (5)", "Beam (6)", "Beam (7)" }.Contains(t.name));
        var step = Pick(t => t.parent.name == "Door" && t.parent.parent == wing && t.name == "Floor (1)");
        var planks = Pick(t => (t.name == "Table_Top (4)" || t.name == "Table_Top (5)") && Uses(t, "M_Wood"));
        var glass = Pick(t => Uses(t, "Glass") || Uses(t, "M_Glass"));
        var rest = Pick(t => t.parent.name == "Potting Workbench" && t.name == "Table_Leg_Front_Right (4)" || t.parent.name == "Greenhouse Climate Gauge" && t.name == "Board");

        // the sides of the door step and the ends of the short beams
        var ends = all.Where(t => (t.parent.name == "Skeleton" && (t.name == "Beam (6)" || t.name == "Beam (7)") || t.parent.name == "Door" && t.parent.parent == wing && t.name == "Floor (1)") && SameSize(t)).ToArray();

        foreach (var t in beams) Move(t, Beam);
        foreach (var t in step) Move(t, -Plank);
        foreach (var t in planks) Move(t, -Plank);
        int bent = 0;
        foreach (var t in glass.Concat(rest)) bent += Shrink(t, Edge);
        foreach (var t in ends) bent += Shrink(t, Edge * 2);      // further in than the glass beside it
        int texts = Texts(root);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene); SceneView.RepaintAll();
        Debug.Log($"[Wing C] Flicker: {beams.Length} beams, {step.Length} door step, {planks.Length} planks, {glass.Length} glass, {rest.Length} other, {ends.Length} ends; {skipped} already moved; {bent} children out of place; {texts} texts. Press Ctrl+S to keep them.");
    }

    // Found with the flicker scan of 25 Dec. Safe to run again: it measures first, and only moves what still overlaps.
    public static void Overlaps(Transform wing, Transform root)
    {
        int n = 0; var tank = root.Find("Soil Tank");
        var soil = tank.Find("Subsoil and Gravel").GetComponent<MeshFilter>(); soil.sharedMesh = BuildNurseryObjects.Soil().Bake("Subsoil and Gravel Fixed"); EditorUtility.SetDirty(soil);
        var water = tank.Find("Soil Water").GetComponent<MeshRenderer>(); water.sortingOrder = -1; EditorUtility.SetDirty(water);      // always before the glass, or its colour jumps

        // the board across the end of a table sticks into the planks on top of it
        foreach (var beam in wing.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Table_Top (8)"))
        {
            float low = float.MaxValue; foreach (Transform t in beam.transform.parent) if (t.name.StartsWith("Table_Top") && t != beam.transform && t.TryGetComponent<MeshRenderer>(out var plank) && plank.bounds.max.y > beam.bounds.max.y + .005f && plank.bounds.Intersects(beam.bounds)) low = Mathf.Min(low, plank.bounds.min.y);
            float deep = beam.bounds.max.y - low; if (deep > -.0005f && deep < .04f) { Move(beam.transform, -deep - .002f); n++; Debug.Log($"[Wing C] {beam.transform.parent.name}: board lowered {(deep + .002f) * 1000:F1} mm"); }
        }

        // the climate board hangs in front of its pillar, not in it
        var board = root.Find("Part 2 Stations/Station 5 Air/Climate Board");
        if (board)
        {
            float back = board.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Climate Board" || r.name == "Edge").Min(r => In(root, r.bounds).min.x);
            foreach (var r in wing.Find("Skeleton").GetComponentsInChildren<MeshRenderer>())
            {
                var b = In(root, r.bounds); var o = In(root, board.GetComponent<MeshRenderer>().bounds); if (!b.Intersects(o) || b.max.x > o.max.x + .3f) continue;
                float by = b.max.x + .004f - back; if (by <= 0 || by > .25f) continue; board.localPosition += Vector3.right * by; back += by; n++; Debug.Log($"[Wing C] climate board {by * 1000:F0} mm away from {r.name}");
            }
        }
        Debug.Log($"[Wing C] overlaps fixed: {n}");
    }
    static Bounds In(Transform space, Bounds b) { var c = space.InverseTransformPoint(b.center); var s = space.InverseTransformVector(b.size); return new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z))); }

    static bool Uses(Transform t, string material) => t.GetComponent<MeshRenderer>().sharedMaterials.Any(m => m && m.name == material);
    static bool Untouched(Transform t)
    {
        var src = PrefabUtility.GetCorrespondingObjectFromSource(t);
        return !src || (src.localPosition - t.localPosition).sqrMagnitude < 1e-10f && (src.localScale - t.localScale).sqrMagnitude < 1e-10f;
    }
    public static bool SameSize(Transform t) { var src = PrefabUtility.GetCorrespondingObjectFromSource(t); return !src || (src.localScale - t.localScale).sqrMagnitude < 1e-10f; }
    static void Move(Transform t, float up) { Undo.RecordObject(t, "Fix flicker"); t.position += Vector3.up * up; PrefabUtility.RecordPrefabInstancePropertyModifications(t); }

    // Makes a part a little smaller around its own middle. Its children keep their place and size.
    public static int Shrink(Transform t, float edge)
    {
        var mesh = t.GetComponent<MeshFilter>().sharedMesh; if (!mesh) return 0;
        var kids = t.Cast<Transform>().ToArray(); var before = kids.Select(k => k.localToWorldMatrix).ToArray();
        Undo.RecordObject(t, "Fix flicker"); foreach (var k in kids) Undo.RecordObject(k, "Fix flicker");
        var middle = t.TransformPoint(mesh.bounds.center); var old = t.localScale; var s = old;
        for (int i = 0; i < 3; i++) { float size = mesh.bounds.size[i] * Mathf.Abs(t.lossyScale[i]); if (size > 1e-4f) s[i] *= 1f - 2f * Mathf.Min(edge, size * .25f) / size; }
        t.localScale = s; t.position += middle - t.TransformPoint(mesh.bounds.center);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        int bad = 0;
        for (int n = 0; n < kids.Length; n++)
        {
            var k = kids[n]; k.position = before[n].GetColumn(3);
            var turned = Matrix4x4.Rotate(k.localRotation); var ks = k.localScale;      // which of the parent's axes each of the child's axes follows
            for (int i = 0; i < 3; i++) { int axis = 0; for (int a = 1; a < 3; a++) if (Mathf.Abs(turned[a, i]) > Mathf.Abs(turned[axis, i])) axis = a; ks[i] *= old[axis] / s[axis]; }
            k.localScale = ks; PrefabUtility.RecordPrefabInstancePropertyModifications(k);
            var now = k.localToWorldMatrix; for (int i = 0; i < 16; i++) if (Mathf.Abs(now[i] - before[n][i]) > 1e-3f) { bad++; Debug.LogWarning("[Wing C] Child moved: " + t.name + "/" + k.name, k); break; }
        }
        return bad;
    }

    // ---- station 1: what to look for has to be clear without sound
    public const string SignText = "Find the striped seed", CardTitle = "Sunflower Seed", CardHint = "Black and white stripes";
    public const float CardSize = 1.25f;

    static int Texts(Transform root)
    {
        int n = 0;
        void Set(TMP_Text t, string text, float size = 0) { Undo.RecordObject(t, "Station 1 text"); if (t.text != text) n++; t.text = text; if (size > 0) { t.enableAutoSizing = false; t.fontSize = size; } EditorUtility.SetDirty(t); }
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) if (t.text == "Find the right seed" || t.text == "Choose the right seed") Set(t, SignText);
        var card = root.Find("Station 1 Choose/Seed Wanted Card"); var lines = card.GetComponentsInChildren<TMP_Text>(true).OrderByDescending(t => t.transform.localPosition.y).ToArray();
        Set(lines[0], CardTitle, .6f); Set(lines[1], CardHint, .5f);
        Undo.RecordObject(card, "Station 1 text"); card.localScale = Vector3.one * CardSize;
        var tracker = root.GetComponentInChildren<NurseryTracker>(true); Undo.RecordObject(tracker, "Station 1 text"); tracker.tasks.Find(t => t.id == "seed").label = SignText; EditorUtility.SetDirty(tracker);
        return n;
    }
}
