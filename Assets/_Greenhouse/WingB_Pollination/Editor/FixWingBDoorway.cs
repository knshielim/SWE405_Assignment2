using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Greenhouse > 5. Fix Wing B Doorway
// The player's body lifts a little when it walks (to climb steps), so invisible shapes above a door can stop it.
// In Wing A the glass above the door and the middle pillar behind it are not solid. This makes Wing B the same. Nothing changes how it looks.
public static class FixWingBDoorway
{
    const string MainScene = "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity";

    [MenuItem("Greenhouse/5. Fix Wing B Doorway")]
    static void Fix()
    {
        if (Application.isPlaying) { WhatBlocksMe(); return; }
        var scene = SceneManager.GetActiveScene();
        if (scene.path != MainScene) { Say("Open SWE405_Greenhouse first."); return; }

        var gate = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WingGate>(true)).FirstOrDefault(g => g.wingId == "B");
        var wing = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "WingB");
        if (!gate || !gate.door || !gate.door.porch || !wing) { Say("I can't find Wing B's door in this scene.\n\nNothing was changed."); return; }

        var above = new List<Transform>();
        foreach (Transform t in gate.door.porch)
            for (int i = 10; i <= 16; i++) if (t.name == "Panel (" + i + ")") above.Add(t);
        var pillar = wing.transform.Find("Skeleton/Pillar (4)");
        if (pillar) above.Add(pillar);

        // The closed door says the same and sounds the same as in the other wings
        Undo.RecordObject(gate, "Fix Wing B Doorway");
        gate.closedMessage = "Finish all the Wing B tasks\nand it opens again.";
        var like = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WingGate>(true)).FirstOrDefault(x => x.wingId == "A");
        if (like) { gate.closeClip = like.closeClip; gate.openClip = like.openClip; gate.blockedClip = like.blockedClip; }
        EditorUtility.SetDirty(gate);
        EditorSceneManager.MarkSceneDirty(scene);

        int off = 0;
        foreach (var c in above.SelectMany(t => t.GetComponents<Collider>()).Where(c => c.enabled))
        {
            Undo.RecordObject(c, "Fix Wing B Doorway");
            c.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            off++;
        }

        // Look at the whole way through, except what opens by itself when Play starts
        Physics.SyncTransforms();
        var g0 = gate.transform;
        var floor = g0.position; floor.y = 0f;
        var hits = Physics.OverlapBox(floor + Vector3.up * 1.45f, new Vector3(0.22f, 1.05f, 1.3f), Quaternion.LookRotation(Vector3.ProjectOnPlane(g0.forward, Vector3.up)), ~0, QueryTriggerInteraction.Ignore);
        var left = hits.Where(c => !(c is CharacterController) && c != gate.blocker
                                && !(gate.barrier && c.transform.IsChildOf(gate.barrier.transform))
                                && !gate.door.parts.Any(p => p && c.transform.IsChildOf(p)))
                       .Select(c => (c.transform.parent ? c.transform.parent.name + "/" : "") + c.name).Distinct().ToList();

        Say("Parts above the door that no longer block the player: " + off + "\n\n"
            + (left.Count == 0 ? "The way into Wing B is free." : "Still in the way:\n" + string.Join("\n", left.Take(12)))
            + "\n\nNot saved yet. Press Ctrl+S, then press Play and walk in.");
    }

    // While playing: what is solid right around the player, and what Wing B's door is doing.
    static void WhatBlocksMe()
    {
        var body = Object.FindFirstObjectByType<CharacterController>();
        if (!body) { Say("There is no player in this scene."); return; }
        var feet = body.transform.position;
        var solid = Physics.OverlapCapsule(feet + Vector3.up * 0.75f, feet + Vector3.up * 2.1f, 0.45f, ~0, QueryTriggerInteraction.Ignore)
            .Where(c => c != body && !c.transform.IsChildOf(body.transform))
            .Select(c => (c.transform.parent ? c.transform.parent.name + "/" : "") + c.name).Distinct().Take(15).ToList();
        var gate = Object.FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(g => g.wingId == "B");
        var progress = GreenhouseProgress.Instance;
        Say("Solid things around you:\n" + (solid.Count == 0 ? "none" : string.Join("\n", solid))
            + "\n\nYou are at " + feet.ToString("F2")
            + "\nUnfinished wing you are in: " + (progress ? progress.ActiveWing ?? "none" : "no progress system")
            + "\nWing B gate: " + (!gate ? "missing" : (gate.isActiveAndEnabled ? "on" : "OFF") + ", glass " + (gate.barrier && gate.barrier.activeInHierarchy ? "closed" : "open")));
    }

    static void Say(string text) { Debug.Log("[Greenhouse] " + text); EditorUtility.DisplayDialog("Wing B doorway", text, "OK"); }
}
