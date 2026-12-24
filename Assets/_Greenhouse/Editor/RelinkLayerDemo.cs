#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Chlorova > Assembly Room > Relink Layer Demo   (select the LayerDemo, or anything in its room)
// Use after you replace / move pieces by hand inside LayerDemo > Spinner > Stack:
//   - each child named "Demo_<slot id>" (e.g. Demo_palisade) becomes that slot's piece
//   - copies are stripped to display-only (no grabbing, colliders, rigidbody, Molecule)
//   - where the pieces are NOW is saved as the finished ("closed up") layout
public static class RelinkLayerDemo
{
    [MenuItem("Chlorova/Assembly Room/Relink Layer Demo")]
    static void Relink()
    {
        var go = Selection.activeGameObject;
        LayerDemo demo = go ? go.GetComponentInParent<LayerDemo>(true) : null;
        if (!demo && go)
        {
            var r = go.transform;
            while (r && !r.name.StartsWith("AssemblyRoom_")) r = r.parent;
            if (r) demo = r.GetComponentInChildren<LayerDemo>(true);
        }
        if (!demo || !demo.checker) { EditorUtility.DisplayDialog("Relink demo", "Select the LayerDemo (or anything in its room) first.", "OK"); return; }

        var stack = demo.transform.Find("Spinner/Stack");
        if (!stack) { EditorUtility.DisplayDialog("Relink demo", "LayerDemo has no Spinner/Stack. Build it once first.", "OK"); return; }

        Undo.RecordObject(demo, "Relink demo");
        int n = demo.checker.slots.Length;
        if (demo.pieces == null || demo.pieces.Length != n) demo.pieces = new Transform[n];
        if (demo.assembledPositions == null || demo.assembledPositions.Length != n) demo.assembledPositions = new Vector3[n];

        int found = 0;
        for (int i = 0; i < n; i++)
        {
            var piece = stack.Find("Demo_" + demo.checker.slots[i].expectedId);
            demo.pieces[i] = piece;
            if (!piece) { Debug.LogWarning($"[LayerDemo] No child called Demo_{demo.checker.slots[i].expectedId} in Stack."); continue; }
            Strip(piece.gameObject);
            demo.assembledPositions[i] = piece.localPosition;
            found++;
        }
        EditorUtility.SetDirty(demo);
        Debug.Log($"[LayerDemo] Relinked {found}/{n} pieces. Their current spots are the finished layout.");
    }

    static void Strip(GameObject g)
    {
        foreach (var t in g.GetComponentsInChildren<Transform>(true))
        {
            var mbs = t.GetComponents<MonoBehaviour>();
            for (int i = mbs.Length - 1; i >= 0; i--) if (mbs[i]) Undo.DestroyObjectImmediate(mbs[i]);
        }
        foreach (var c in g.GetComponentsInChildren<Joint>(true)) Undo.DestroyObjectImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Collider>(true)) Undo.DestroyObjectImmediate(c);
        foreach (var c in g.GetComponentsInChildren<Rigidbody>(true)) Undo.DestroyObjectImmediate(c);
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
    }
}
#endif
