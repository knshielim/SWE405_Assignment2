// Wing B - make copied flower beds look natural (Editor only).
// Select one or more flower beds (or just some flowers/tools), then:
// Tools > Wing B > Randomize Flowers and Tools (selected). Click again for a new random look. Ctrl+Z undoes it.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class WingBRandomizeBeds
{
    static bool GetBounds(Transform t, out Bounds b)
    {
        b = new Bounds(); bool has = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        return has;
    }

    // From a selected bed, collect the small things in it (flowers, trowels...), not the planter box itself.
    static void Collect(Transform sel, List<Transform> outList)
    {
        if (!GetBounds(sel, out var bed)) return;
        if (Mathf.Max(bed.size.x, bed.size.z) < 0.6f) { outList.Add(sel); return; }   // a single flower or tool was selected
        Collect(sel, outList, bed);
    }

    static void Collect(Transform sel, List<Transform> outList, Bounds bed)
    {
        if (!GetBounds(sel, out var all)) return;
        float big = Mathf.Max(all.size.x, all.size.z);
        foreach (Transform c in sel)
        {
            if (!GetBounds(c, out var cb)) continue;
            // small AND starting at soil level or higher (so the planter's legs and corner posts are skipped)
            if (Mathf.Max(cb.size.x, cb.size.z) < big * 0.3f && cb.min.y > bed.min.y + bed.size.y * 0.3f) outList.Add(c);
            else if (c.childCount > 0)
                Collect(c, outList, bed);                       // e.g. a "Flowers" group inside the bed
        }
    }

    [MenuItem("Tools/Wing B/Randomize Flowers and Tools (selected)")]
    static void Randomize()
    {
        var items = new List<Transform>();
        foreach (var s in Selection.transforms) Collect(s, items);
        if (items.Count == 0)
        {
            EditorUtility.DisplayDialog("Wing B", "Select one or more flower beds first.", "OK");
            return;
        }
        Undo.SetCurrentGroupName("Randomize flowers"); int g = Undo.GetCurrentGroup();
        var rng = new System.Random();
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        foreach (var t in items)
        {
            if (!GetBounds(t, out var before)) continue;
            Undo.RecordObject(t, "Randomize flowers");
            float floorY = before.min.y;
            Vector3 baseC = new Vector3(before.center.x, floorY, before.center.z);

            // turn around the stem, lean a little, change size a little
            t.RotateAround(baseC, Vector3.up, R(0f, 360f));
            Vector3 leanAxis = Quaternion.Euler(0, R(0f, 360f), 0) * Vector3.forward;
            t.RotateAround(baseC, leanAxis, R(-6f, 6f));
            t.localScale *= R(0.85f, 1.15f);

            // small slide inside the soil (3 cm), then keep the bottom where it was
            t.position += new Vector3(R(-0.03f, 0.03f), 0, R(-0.03f, 0.03f));
            if (GetBounds(t, out var after))
            {
                Vector3 c = new Vector3(after.center.x, after.min.y, after.center.z);
                t.position += new Vector3(baseC.x - c.x, floorY - c.y, baseC.z - c.z) + new Vector3(R(-0.03f, 0.03f), 0, R(-0.03f, 0.03f));
            }
        }
        Undo.CollapseUndoOperations(g);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(items[0].gameObject.scene);
        Debug.Log("Wing B: randomized " + items.Count + " flowers/tools.");
    }

    static readonly string[] ToolWords = { "trowel", "shovel", "spade", "fork", "rake", "tool", "hoe", "watering" };
    static bool IsTool(Transform t)
    {
        string n = t.name.ToLower();
        foreach (var w in ToolWords) if (n.Contains(w)) return true;
        return false;
    }

    static GameObject Copy(Transform src, Transform parent)
    {
        GameObject go = null;
        var asset = PrefabUtility.GetCorrespondingObjectFromSource(src.gameObject);
        if (asset != null && PrefabUtility.IsOutermostPrefabInstanceRoot(src.gameObject))
            go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        if (go == null) go = Object.Instantiate(src.gameObject, parent);
        go.name = src.name;
        go.transform.rotation = src.rotation;
        go.transform.localScale = src.localScale;
        go.transform.position = src.position;
        Undo.RegisterCreatedObjectUndo(go, "Mix flowers");
        return go;
    }

    // Bigger shuffle: swaps some flowers for other kinds (taken from all selected beds)
    // and re-plants everything in new spots along each bed.
    [MenuItem("Tools/Wing B/Mix and Replant Flower Beds (selected)")]
    static void MixReplant()
    {
        var beds = new List<Transform>();
        foreach (var s in Selection.transforms) if (GetBounds(s, out var b) && Mathf.Max(b.size.x, b.size.z) >= 0.6f) beds.Add(s);
        if (beds.Count == 0) { EditorUtility.DisplayDialog("Wing B", "Select one or more whole flower beds first.", "OK"); return; }

        var bedItems = new List<List<Transform>>();
        var pool = new List<Transform>();
        foreach (var bed in beds)
        {
            var items = new List<Transform>(); Collect(bed, items);
            bedItems.Add(items);
            foreach (var it in items) if (!IsTool(it)) pool.Add(it);
        }
        var poolCopy = new List<Transform>(pool);   // keep sources alive while we copy

        Undo.SetCurrentGroupName("Mix flower beds"); int g = Undo.GetCurrentGroup();
        var rng = new System.Random();
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        int swapped = 0, moved = 0;
        var toDelete = new List<GameObject>();

        for (int bi = 0; bi < beds.Count; bi++)
        {
            var bed = beds[bi]; var items = bedItems[bi];
            if (items.Count == 0) continue;

            // planter box = bed without its flowers/tools
            Bounds box = new Bounds(); bool has = false;
            var itemRenderers = new HashSet<Renderer>();
            foreach (var it in items) foreach (var r in it.GetComponentsInChildren<Renderer>()) itemRenderers.Add(r);
            foreach (var r in bed.GetComponentsInChildren<Renderer>())
            {
                if (itemRenderers.Contains(r) || r is ParticleSystemRenderer) continue;
                if (!has) { box = r.bounds; has = true; } else box.Encapsulate(r.bounds);
            }
            if (!has) continue;

            // soil height = middle value of the flowers' bottoms
            var bottoms = new List<float>();
            foreach (var it in items) if (!IsTool(it) && GetBounds(it, out var ib)) bottoms.Add(ib.min.y);
            bottoms.Sort();
            float soilY = bottoms.Count > 0 ? bottoms[bottoms.Count / 2] : box.max.y - 0.05f;

            // 1) swap about 40% of the flowers for a random other kind
            var final = new List<Transform>();
            foreach (var it in items)
            {
                if (!IsTool(it) && poolCopy.Count > 1 && rng.NextDouble() < 0.4)
                {
                    var src = poolCopy[rng.Next(poolCopy.Count)];
                    if (src != it && src.name != it.name)
                    {
                        var c = Copy(src, it.parent);
                        final.Add(c.transform); toDelete.Add(it.gameObject); swapped++;
                        continue;
                    }
                }
                final.Add(it);
            }

            // 2) re-plant along the bed in a new shuffled order
            bool alongX = box.size.x >= box.size.z;
            float m = 0.12f;
            float lenMin = (alongX ? box.min.x : box.min.z) + m, lenMax = (alongX ? box.max.x : box.max.z) - m;
            float wid = Mathf.Max(0f, (alongX ? box.size.z : box.size.x) * 0.5f - m);
            float mid = alongX ? box.center.z : box.center.x;
            for (int i = final.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = final[i]; final[i] = final[j]; final[j] = tmp; }
            float step = (lenMax - lenMin) / final.Count;
            for (int i = 0; i < final.Count; i++)
            {
                var t = final[i];
                if (!GetBounds(t, out var before)) continue;
                Undo.RecordObject(t, "Mix flower beds");
                bool tool = IsTool(t);
                float bottom = tool ? before.min.y : soilY;
                Vector3 pivotC = new Vector3(before.center.x, before.min.y, before.center.z);
                t.RotateAround(pivotC, Vector3.up, R(0f, 360f));
                if (!tool)
                {
                    t.RotateAround(pivotC, Quaternion.Euler(0, R(0f, 360f), 0) * Vector3.forward, R(-7f, 7f));
                    t.localScale *= R(0.8f, 1.2f);
                }
                float along = lenMin + step * (i + 0.5f) + R(-0.4f, 0.4f) * step;
                float across = mid + R(-wid, wid);
                if (GetBounds(t, out var after))
                {
                    Vector3 target = alongX ? new Vector3(along, bottom, across) : new Vector3(across, bottom, along);
                    t.position += target - new Vector3(after.center.x, after.min.y, after.center.z);
                }
                moved++;
            }
        }
        foreach (var go in toDelete) Undo.DestroyObjectImmediate(go);
        Undo.CollapseUndoOperations(g);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(beds[0].gameObject.scene);
        EditorUtility.DisplayDialog("Wing B", "Re-planted " + moved + " flowers/tools in " + beds.Count + " bed(s), swapped " + swapped + " flowers for other kinds.\n\nClick again for a new mix. Ctrl+Z undoes it.", "OK");
    }
}
