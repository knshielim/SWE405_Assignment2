#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Chlorova > Assembly Room > Repair Slot Ids (all rooms)
//  - Every AssemblyChecker slot gets its Expected Id back from its slot's name (Slot_nucleus -> "nucleus")
//  - LayerReveal entries in the same room get the same ids (same order)
//  - Lists every part's Molecule id and says which ones don't match any slot
public static class RepairSlotIds
{
    [MenuItem("Chlorova/Assembly Room/Repair Slot Ids (all rooms)")]
    static void Repair()
    {
        foreach (var checker in Object.FindObjectsByType<AssemblyChecker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(checker, "Repair ids");
            var ids = new HashSet<string>();
            for (int i = 0; i < checker.slots.Length; i++)
            {
                var s = checker.slots[i];
                if (!s.socket) { Debug.LogWarning($"[Repair] {checker.name} slot {i} has no Socket."); continue; }
                var slotObj = s.socket.transform.parent;
                if (slotObj && slotObj.name.StartsWith("Slot_"))
                {
                    string id = slotObj.name.Substring(5);
                    if (s.expectedId != id) Debug.Log($"[Repair] {checker.name}: slot {i} id '{s.expectedId}' -> '{id}'");
                    s.expectedId = id;
                }
                ids.Add(s.expectedId);
            }
            EditorUtility.SetDirty(checker);

            // LayerReveal in this room
            foreach (var r in checker.GetComponentsInChildren<LayerReveal>(true))
            {
                Undo.RecordObject(r, "Repair ids");
                r.checker = checker;
                for (int i = 0; i < r.entries.Length && i < checker.slots.Length; i++)
                    r.entries[i].slotId = checker.slots[i].expectedId;
                EditorUtility.SetDirty(r);
            }

            // Check the parts
            var area = checker.transform.Find("PartsArea");
            if (!area) continue;
            foreach (Transform part in area)
            {
                if (part.name == "PartsTable") continue;
                // remove extra interactables INSIDE the part (left over from the greenhouse model);
                // only the part itself should be grabbable, otherwise the slot may grab the inner piece
                if (part.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>())
                {
                    foreach (var xi in part.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>(true))
                    {
                        if (xi.transform == part) continue;
                        Debug.Log($"[Repair] Removed extra {xi.GetType().Name} on {part.name}/{xi.name}");
                        Undo.DestroyObjectImmediate(xi);
                    }
                }
                else Debug.LogWarning($"[Repair] {part.name} has no XR Grab Interactable on itself (only on a piece inside?). Put one on {part.name}.", part);
                var m = part.GetComponentInChildren<Molecule>(true);
                if (!m) { Debug.LogWarning($"[Repair] {checker.name}/{part.name} has NO Molecule component.", part); continue; }
                if (ids.Contains(m.moleculeId)) Debug.Log($"[Repair] OK  {part.name} = '{m.moleculeId}'");
                else Debug.LogWarning($"[Repair] MISMATCH  {part.name} has id '{m.moleculeId}', but the slots want one of: {string.Join(", ", ids)}", m);
            }
        }
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[Repair] Done. Fix any MISMATCH lines (click one to select that part), then Ctrl+S.");
    }
}
#endif
