#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Fixes "Concave Mesh Colliders are not supported when used with dynamic Rigidbody GameObjects".
//
// Chlorova > Fix Colliders > Make Grabbable Parts Kinematic (whole scene)
//   Every Rigidbody that has a concave Mesh Collider under it becomes kinematic (no gravity).
//   Parts stay where you let go, which suits the assembly rooms and the equation signs.
//
// Chlorova > Fix Colliders > Simplify Selected (one Box Collider)
//   For heavy parts (Palisade Layer, Vascular Bundles, Grana, Guard Cells...):
//   removes all the little child colliders and puts ONE box around the whole part.
//   Much lighter for the Quest, and easier to grab.
public static class FixPartColliders
{
    [MenuItem("Chlorova/Fix Colliders/Make Grabbable Parts Kinematic (whole scene)")]
    static void MakeKinematic()
    {
        int count = 0;
        foreach (var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rb.isKinematic) continue;
            bool concave = false;
            foreach (var mc in rb.GetComponentsInChildren<MeshCollider>(true))
                if (!mc.convex && mc.GetComponentInParent<Rigidbody>(true) == rb) { concave = true; break; }
            // Anything inside an assembly room's PartsArea or the equation pieces is always fixed
            for (var t = rb.transform; t && !concave; t = t.parent)
                if (t.name == "PartsArea" || t.name == "EquationPieces") concave = true;
            if (!concave) continue;

            Undo.RecordObject(rb, "Make kinematic");
            rb.isKinematic = true;
            rb.useGravity = false;
            EditorUtility.SetDirty(rb);

            // Velocity Tracking doesn't move kinematic bodies well: switch to Instantaneous
            var grab = rb.GetComponent<XRGrabInteractable>();
            if (grab && grab.movementType == XRBaseInteractable.MovementType.VelocityTracking)
            {
                Undo.RecordObject(grab, "Movement type");
                grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
                EditorUtility.SetDirty(grab);
            }
            count++;
            Debug.Log($"[FixColliders] Kinematic: {Path(rb.transform)}", rb);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[FixColliders] Made {count} Rigidbodies kinematic. Save the scene (Ctrl+S).");
    }

    static string Path(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

    [MenuItem("Chlorova/Fix Colliders/Simplify Selected (one Box Collider)")]
    static void Simplify()
    {
        var picks = Selection.gameObjects;
        if (picks.Length == 0) { EditorUtility.DisplayDialog("Simplify colliders", "Select one or more parts (e.g. Part_PalisadeLayer) first.", "OK"); return; }

        foreach (var root in picks)
        {
            var t = root.transform;

            // Bounds of all renderers, in the part's local space
            var rends = root.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) { Debug.LogWarning($"[FixColliders] {root.name} has no renderers, skipped."); continue; }
            bool first = true; Bounds local = default;
            foreach (var r in rends)
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = t.InverseTransformPoint(corner);
                    if (first) { local = new Bounds(p, Vector3.zero); first = false; } else local.Encapsulate(p);
                }
            }

            // Remove every collider on the part and its children
            var removed = new List<Collider>(root.GetComponentsInChildren<Collider>(true));
            foreach (var c in removed) Undo.DestroyObjectImmediate(c);

            var box = Undo.AddComponent<BoxCollider>(root);
            box.center = local.center;
            box.size = local.size;

            var grab = root.GetComponent<XRGrabInteractable>();
            if (grab)
            {
                Undo.RecordObject(grab, "Colliders");
                grab.colliders.Clear();
                grab.colliders.Add(box);
                EditorUtility.SetDirty(grab);
            }
            Debug.Log($"[FixColliders] {root.name}: replaced {removed.Count} colliders with 1 Box Collider.");
        }
    }
}
#endif
