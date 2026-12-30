using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Greenhouse > 6. Make Wing B Look Like Wing A
// Gives Wing B the same door swing, closed door sign and task board as Wing A.
// Wing A is only copied from, never changed. Wing B's old boards are switched off, not deleted. It can be run again.
// Greenhouse > 7. Make Wing C's Door Like Wings A and B
// Wing C's door swings shut and gets the same sign, instead of the red glass. Nothing else in Wing C changes. It can be run again.
public static class MatchWingALook
{
    const string MainScene = "Assets/_Greenhouse/Scenes/SWE405_Greenhouse.unity";
    const string Entrance = "Task Board (entrance)", Inside = "Task Board (inside)";
    const string EaselName = "Task Board Easel";
    const string Step = "Make Wing B Look Like Wing A", StepC = "Make Wing C's Door Like Wings A and B";

    [MenuItem("Greenhouse/6. Make Wing B Look Like Wing A")]
    static void Run()
    {
        if (Application.isPlaying) { Say("Stop Play mode first."); return; }
        var scene = SceneManager.GetActiveScene();
        if (scene.path != MainScene) { Say("Open SWE405_Greenhouse first."); return; }

        // Find everything first, so nothing is half done when something is missing
        var gates = All<WingGate>(scene);
        var gateA = gates.FirstOrDefault(g => g.wingId == "A");
        var gateB = gates.FirstOrDefault(g => g.wingId == "B");
        var signA = gateA && gateA.barrier ? gateA.barrier.transform.Find("Door Sign") : null;
        var viewA = All<TaskBoardView>(scene).FirstOrDefault(v => v.name == "TaskBoard_Canvas" && v.transform.parent && v.transform.parent.name == "TaskBoard");
        var tracker = All<BloomTracker>(scene).FirstOrDefault();
        var entrance = All<EntranceBoard>(scene).FirstOrDefault();
        var oldBoard = All<BloomTaskBoard>(scene).FirstOrDefault(b => b.name == "TaskBoard");
        // Wing C has a "Task Board Easel" too, so look for ours only inside Wing B
        var oldEasel = oldBoard ? oldBoard.transform.parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == EaselName) : null;
        string missing = !signA ? "Wing A's door sign" : !viewA ? "Wing A's task board" : !gateB || !gateB.door || !gateB.barrier ? "Wing B's door"
                       : !tracker ? "Wing B's task list" : !entrance || !oldBoard || !oldEasel ? "Wing B's old task boards" : null;
        if (missing != null) { Say("I can't find " + missing + ".\n\nNothing was changed."); return; }

        Door(gateA, gateB);
        Sign(gateB, signA, new Vector3(0f, signA.position.y - gateB.transform.position.y, 0.14f));      // 8 cm in front of the shut door

        // Entrance: beside the way in, turned to the door
        var way = entrance.transform;
        var place = way.TransformPoint(new Vector3(-3f, 0f, 2.9f));
        Board(viewA, tracker, oldBoard.transform.parent, Entrance, place, place - way.TransformPoint(new Vector3(0f, 0f, 0.9f)));

        // Only one board. An earlier version of this tool put a second one further inside.
        var second = oldBoard.transform.parent.Find(Inside);
        if (second) Undo.DestroyObjectImmediate(second.gameObject);

        foreach (var old in new[] { entrance.gameObject, oldBoard.gameObject, oldEasel.gameObject })
        {
            Undo.RecordObject(old, Step);
            old.SetActive(false);
        }
        // An earlier version of this tool switched off Wing C's board by mistake. Switch it on again.
        foreach (var other in All<Transform>(scene).Where(t => t.name == EaselName && !t.IsChildOf(oldBoard.transform.parent) && !t.gameObject.activeSelf))
        {
            Undo.RecordObject(other.gameObject, Step);
            other.gameObject.SetActive(true);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Say("Done: Wing B now has Wing A's door swing, door sign and one task board.\n\nNot saved yet. Press Ctrl+S, then press Play and test it.");
    }

    [MenuItem("Greenhouse/7. Make Wing C's Door Like Wings A and B")]
    static void WingC()
    {
        if (Application.isPlaying) { Say("Stop Play mode first."); return; }
        var scene = SceneManager.GetActiveScene();
        if (scene.path != MainScene) { Say("Open SWE405_Greenhouse first."); return; }

        var gates = All<WingGate>(scene);
        var a = gates.FirstOrDefault(g => g.wingId == "A");
        var c = gates.FirstOrDefault(g => g.wingId == "C");
        var signA = a && a.barrier ? a.barrier.transform.Find("Door Sign") : null;
        var wing = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "WingC");
        var porch = wing ? wing.transform.Find("Door") : null;
        var leaf = porch ? porch.Find("Door") : null;
        var bottom = porch ? porch.Find("Frame (5)") : null;                 // the panel at the bottom of the door
        string missing = !a || !a.door || !a.door.porch || !signA ? "Wing A's door" : !c || !c.barrier ? "Wing C's gate" : !leaf || !bottom ? "Wing C's door" : null;
        if (missing != null) { Say("I can't find " + missing + ".\n\nNothing was changed."); return; }

        // Someone left the door open by hand. In its prefab it is shut, and from there it can swing.
        foreach (var part in new[] { leaf, bottom })
        {
            var shut = PrefabUtility.GetCorrespondingObjectFromSource(part);
            if (!shut) { Say("Wing C's door is not a prefab any more.\n\nNothing was changed."); return; }
            Undo.RecordObject(part, StepC);
            part.localPosition = shut.localPosition;
            part.localRotation = shut.localRotation;
            PrefabUtility.RecordPrefabInstancePropertyModifications(part);
        }

        // The same place in the doorway as Wing A's gate. The two wings stand opposite each other.
        Undo.RecordObject(c.transform, StepC);
        c.transform.position = porch.TransformPoint(a.door.porch.InverseTransformPoint(a.transform.position));
        c.transform.rotation = porch.rotation * Quaternion.Inverse(a.door.porch.rotation) * a.transform.rotation;

        var door = c.GetComponent<WingDoor>();
        if (!door) door = Undo.AddComponent<WingDoor>(c.gameObject);
        Undo.RecordObject(door, StepC);
        door.parts = new[] { leaf, bottom };
        door.porch = porch;
        door.hinge = a.door.hinge;
        door.openAngle = a.door.openAngle;
        door.seconds = a.door.seconds;
        door.solidWhenOpen = true;                                           // it was solid before, too
        EditorUtility.SetDirty(door);

        Undo.RecordObject(c, StepC);
        c.door = door;
        c.areaStartsAfter = a.areaStartsAfter;
        c.closeClip = a.closeClip; c.openClip = a.openClip; c.blockedClip = a.blockedClip;
        Sign(c, signA, signA.localPosition);

        EditorSceneManager.MarkSceneDirty(scene);
        Say("Done: Wing C's door now shuts like the doors of Wings A and B, with the same sign and no red glass.\n\nNot saved yet. Press Ctrl+S, then press Play and test it.");
    }

    static void Door(WingGate a, WingGate b)
    {
        Undo.RecordObject(b.door, Step);
        b.door.openAngle = -90f;                                    // into the wing, like Wing A
        b.door.hinge.z = 14.91f;                                    // the middle of the door's thickness, like Wing A
        b.door.seconds = a.door ? a.door.seconds : 1.2f;
        b.door.solidWhenOpen = true;
        EditorUtility.SetDirty(b.door);

        Undo.RecordObject(b, Step);
        b.areaStartsAfter = 1.42f;                                  // the door closes when the player is as far in as in Wing A
        b.closeClip = a.closeClip; b.openClip = a.openClip; b.blockedClip = a.blockedClip;
        EditorUtility.SetDirty(b);
    }

    static void Sign(WingGate gate, Transform signA, Vector3 place)
    {
        var barrier = gate.barrier.transform;
        var before = barrier.Find("Door Sign");
        if (before) Undo.DestroyObjectImmediate(before.gameObject);

        var label = barrier.Find("Label");
        if (!label) label = barrier.Find("Sign");
        if (label) { Undo.RecordObject(label.gameObject, Step); label.gameObject.SetActive(false); }
        var glass = barrier.Find("Glass");
        var pane = glass ? glass.GetComponent<MeshRenderer>() : null;
        if (pane) { Undo.RecordObject(pane, Step); pane.enabled = false; }      // Wing A shows the door itself. The glass stays solid.

        var sign = Object.Instantiate(signA.gameObject, barrier, false);
        sign.name = "Door Sign";
        sign.SetActive(true);
        Undo.RegisterCreatedObjectUndo(sign, Step);
        sign.transform.localPosition = place;

        Undo.RecordObject(gate, Step);
        gate.signText = sign.transform.Find("Message").GetComponent<TMP_Text>();
        gate.closedMessage = "Finish all the Wing " + gate.wingId + " tasks\nand it opens again.";
        gate.signText.text = gate.closedMessage;
        EditorUtility.SetDirty(gate);
    }

    // A copy of Wing A's board on its easel, with Wing B's tasks.
    static void Board(TaskBoardView viewA, BloomTracker tracker, Transform parent, string name, Vector3 place, Vector3 look)
    {
        var before = parent.Find(name);
        if (before) Undo.DestroyObjectImmediate(before.gameObject);

        var from = viewA.transform.parent;
        var root = new GameObject(name).transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, Step);
        root.SetPositionAndRotation(from.position, from.rotation);
        root.localScale = from.lossyScale;

        // The wooden frame and the easel: looks only, with one solid box for the board
        foreach (var r in from.GetComponentsInChildren<MeshRenderer>())
        {
            var shape = r.GetComponent<MeshFilter>();
            if (!r.enabled || !shape || !shape.sharedMesh || r.transform.IsChildOf(viewA.transform)) continue;
            var piece = new GameObject(r.name, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            piece.transform.localScale = r.transform.lossyScale;
            piece.transform.SetParent(root, true);
            var mesh = shape.sharedMesh;
            if (!EditorUtility.IsPersistent(mesh)) { mesh = Object.Instantiate(mesh); mesh.hideFlags = HideFlags.None; }     // so it is saved with the scene
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            if (!r.name.StartsWith("Board")) continue;
            var box = piece.AddComponent<BoxCollider>();
            box.center = shape.sharedMesh.bounds.center; box.size = shape.sharedMesh.bounds.size;
        }

        var canvas = Object.Instantiate(viewA.gameObject, root, false);
        canvas.name = "Board Canvas";
        Fill(canvas, tracker);

        // Turn it on the spot until the paper faces the reader
        var turn = Quaternion.AngleAxis(Vector3.SignedAngle(Flat(viewA.transform.forward), Flat(look), Vector3.up), Vector3.up);
        root.SetPositionAndRotation(new Vector3(place.x, from.position.y, place.z), turn * from.rotation);
        root.SetParent(parent, true);
    }

    static void Fill(GameObject canvas, BloomTracker tracker)
    {
        var view = canvas.GetComponent<TaskBoardView>();
        Color pending = view.pendingColor, done = view.doneColor;
        Object.DestroyImmediate(view);

        var paper = canvas.transform.Find("Paper");
        var sample = Object.Instantiate(paper.Find("Row_watch").gameObject, paper, false);
        var tip = paper.Find("Row_quiz1/Optional Tip");
        if (tip) tip.SetParent(sample.transform.parent, false);
        foreach (var old in paper.Cast<Transform>().Where(t => t.name.StartsWith("Row_") && t.gameObject != sample).ToList()) Object.DestroyImmediate(old.gameObject);

        var board = canvas.AddComponent<BloomTaskBoard>();
        board.pendingColor = pending; board.doneColor = done;
        float top = ((RectTransform)sample.transform).anchoredPosition.y;
        for (int i = 0; i < tracker.tasks.Count; i++)
        {
            var task = tracker.tasks[i];
            var row = (RectTransform)Object.Instantiate(sample, paper, false).transform;
            row.name = "Row_" + task.id;
            row.gameObject.SetActive(i < 4);
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, top - 104f * i);
            var label = row.Find("Label").GetComponent<TMP_Text>();
            label.text = task.label; label.color = pending;
            var check = row.Find("Box/Inner/Check").GetComponent<Image>();
            check.enabled = true; check.gameObject.SetActive(false);
            var bar = row.Find("Highlight").GetComponent<Image>();
            bar.enabled = i == 0;
            board.rows.Add(new BloomTaskBoard.Row { id = task.id, label = label, check = check.gameObject, row = row, highlight = bar });
            if (task.id == BloomTracker.FirstQuizId && tip)
            {
                tip.SetParent(row, false);
                tip.GetComponent<TMP_Text>().text = "Optional: read the info panels around the wing";
            }
        }
        Object.DestroyImmediate(sample);
        foreach (var n in new[] { "Line 5", "Line 6" }) { var line = paper.Find(n); if (line) line.gameObject.SetActive(false); }

        var title = paper.Find("Title").GetComponent<TMP_Text>();
        title.enableAutoSizing = true; title.fontSizeMax = title.fontSize; title.fontSizeMin = 36f;
        title.text = "Wing B \u00B7 Flower & Pollination";
        board.levelText = paper.Find("Level").GetComponent<TMP_Text>();
        board.levelText.text = "Level 1 of 2 \u00B7 " + board.levelTitles[0];
        board.progressText = paper.Find("Progress").GetComponent<TMP_Text>();
        board.progressText.text = "0 / 4";
        board.progressBar = (RectTransform)paper.Find("Track/Fill");
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }
    static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
    static void Say(string text) { Debug.Log("[Greenhouse] " + text); EditorUtility.DisplayDialog(Step, text, "OK"); }
}
