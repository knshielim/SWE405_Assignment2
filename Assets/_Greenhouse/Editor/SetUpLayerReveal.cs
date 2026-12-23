#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Chlorova > Assembly Room > Set Up Layer Reveal
// 1. Duplicate the greenhouse model (e.g. LeafCrossSection), drag the copy into the AssemblyRoom_,
//    place and scale it where you want it.
// 2. Select the copy and click this menu.
// It makes the copy display-only (no grabbing / colliders / info scripts), adds LayerReveal,
// links the room's AssemblyChecker, and fills one entry per slot, guessing each layer by name.
// Check the Inspector: any entry with an empty Layer, drag the right child in by hand.
public static class SetUpLayerReveal
{
    [MenuItem("Chlorova/Assembly Room/Set Up Layer Reveal")]
    static void Run()
    {
        var go = Selection.activeGameObject;
        if (!go) { EditorUtility.DisplayDialog("Layer reveal", "Select your copy of the model (inside the AssemblyRoom_) first.", "OK"); return; }
        var room = go.transform;
        while (room && !room.name.StartsWith("AssemblyRoom_")) room = room.parent;
        if (!room) { EditorUtility.DisplayDialog("Layer reveal", "Put the model copy inside the AssemblyRoom_ first, then select it.", "OK"); return; }
        var checker = room.GetComponent<AssemblyChecker>();
        var area = room.Find("PartsArea");
        if (!checker) { EditorUtility.DisplayDialog("Layer reveal", "This room has no AssemblyChecker.", "OK"); return; }

        // Turn off the old demo if there is one
        var oldDemo = room.Find("LayerDemo");
        if (oldDemo) { Undo.RecordObject(oldDemo.gameObject, "Hide demo"); oldDemo.gameObject.SetActive(false); }

        Strip(go);

        var reveal = go.GetComponent<LayerReveal>();
        if (!reveal) reveal = Undo.AddComponent<LayerReveal>(go);
        Undo.RecordObject(reveal, "Layer reveal");
        reveal.checker = checker;
        if (!reveal.sfx) { reveal.sfx = Undo.AddComponent<AudioSource>(go); reveal.sfx.playOnAwake = false; }

        var list = new List<LayerReveal.Entry>();
        int found = 0;
        foreach (var slot in checker.slots)
        {
            var e = new LayerReveal.Entry { slotId = slot.expectedId };
            e.layer = Guess(go.transform, slot.expectedId, area);
            if (e.layer) found++;
            else Debug.LogWarning($"[LayerReveal] Couldn't guess the layer for '{slot.expectedId}'. Drag it into the entry by hand.");
            list.Add(e);
        }
        reveal.entries = list.ToArray();
        EditorUtility.SetDirty(reveal);
        Debug.Log($"[LayerReveal] {go.name}: {found}/{list.Count} layers linked. They'll be hidden in Play until placed.");
    }

    // 1st try: the same name as the layer inside the matching part (e.g. Part_Cuticle/Cuticle -> "Cuticle")
    // 2nd try: a child whose name contains the id words (e.g. "upper_epidermis" -> "UpperEpidermis")
    static GameObject Guess(Transform model, string id, Transform area)
    {
        if (area)
            foreach (Transform part in area)
            {
                var m = part.GetComponentInChildren<Molecule>(true);
                if (!m || m.moleculeId != id) continue;
                string inner = (part.childCount > 0 && !part.GetComponent<Renderer>()) ? part.GetChild(0).name : part.name;
                var hit = FindDeep(model, inner);
                if (hit) return hit.gameObject;
            }

        string key = id.Replace("_", "").ToLower();
        Transform best = null;
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t == model) continue;
            string n = t.name.Replace(" ", "").Replace("_", "").ToLower();
            if (n.Contains(key) || key.Contains(n) && n.Length > 4)
                if (!best || Depth(t) < Depth(best)) best = t;     // prefer the top-most match (the whole layer)
        }
        return best ? best.gameObject : null;
    }

    static int Depth(Transform t) { int d = 0; for (; t.parent; t = t.parent) d++; return d; }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t != root && t.name == name) return t;
        return null;
    }

    static void Strip(GameObject g)
    {
        foreach (var t in g.GetComponentsInChildren<Transform>(true))
        {
            var mbs = t.GetComponents<MonoBehaviour>();
            for (int i = mbs.Length - 1; i >= 0; i--)
            {
                if (!mbs[i] || mbs[i] is LayerReveal) continue;
                string ns = mbs[i].GetType().Namespace ?? "";
                // KEEP ProBuilder (it owns the mesh: removing it deletes the shape) and TextMeshPro
                if (ns.StartsWith("UnityEngine.ProBuilder") || ns.StartsWith("TMPro")) continue;
                Undo.DestroyObjectImmediate(mbs[i]);
            }
        }
        foreach (var c in g.GetComponentsInChildren<Joint>(true)) Undo.DestroyObjectImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Collider>(true)) Undo.DestroyObjectImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Rigidbody>(true)) Undo.DestroyObjectImmediate(c);
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
    }
}
#endif
