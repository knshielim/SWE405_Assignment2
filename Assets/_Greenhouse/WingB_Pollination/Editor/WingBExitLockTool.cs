using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

// Menu: Bloom Lab > 1c. Adds the entrance task board and the exit lock to the open Wing B scene.
// Safe to run again: it skips or updates what is already there.
// SAVE + COMMIT BEFORE RUNNING. If you don't like the result, close the scene without saving.
public static class WingBExitLockTool
{
    // The inside of the Wing B doorway in the WingB_Pollination scene (floor level).
    static readonly Vector3 Doorway = new Vector3(-12.09f, 0.1f, -1.47f);
    static readonly Vector2 WingSize = new Vector2(12f, 20f);
    const string GateGlass = "Assets/_Greenhouse/WingB_Pollination/Materials/Interactive/M_Int_GateGlass.mat";

    [MenuItem("Bloom Lab/1c. Add Entrance Task Board + Exit Lock (open WingB_Pollination first)")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WingB_Pollination") { Say("Open the WingB_Pollination scene first."); return; }

        var tracker = Object.FindFirstObjectByType<BloomTracker>();
        var quiz = Object.FindFirstObjectByType<BloomQuiz>(FindObjectsInactive.Include);
        var wallBoard = Object.FindObjectsByType<BloomTaskBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(b => b.name == "TaskBoard");
        if (!tracker || !quiz || !wallBoard) { Say("Can't find the tracker, quiz or TaskBoard. Run Bloom Lab > 1 first."); return; }
        if (!EditorUtility.DisplayDialog("Bloom Lab", "This changes the open Wing B scene.\n\nDid you commit in GitHub Desktop first?", "Yes, add it", "Cancel")) return;

        var log = new List<string>();
        var root = tracker.transform;                       // WingB_Interactions, so it is exported with the wing

        // 1. Quiz: fifth task, and it appears when the other four are done
        if (!tracker.tasks.Exists(t => t.id == BloomTracker.QuizId))
            tracker.tasks.Add(new BloomTracker.Task { id = BloomTracker.QuizId, label = "Pass the quiz" });
        tracker.quizBoard = quiz.gameObject;
        quiz.gameObject.SetActive(false);
        EditorUtility.SetDirty(tracker);
        AddQuizRow(wallBoard);
        log.Add("Quiz added as task 5. It appears after the other 4 tasks.");

        // 2. Entrance board: a copy of the task board, just inside the door on the left
        if (!root.Find("EntranceBoard"))
        {
            var e = new GameObject("EntranceBoard").transform;
            e.SetParent(root, false);
            e.SetPositionAndRotation(Doorway, Quaternion.identity);
            var copy = Object.Instantiate(wallBoard.gameObject, e, true);
            copy.name = "EntranceTaskBoard";
            copy.transform.position = Doorway + new Vector3(-1.6f, 1.5f, 2.7f);
            copy.transform.rotation = Quaternion.LookRotation(new Vector3(-1.6f, 0f, 2.7f));
            copy.SetActive(false);
            var eb = e.gameObject.AddComponent<EntranceBoard>();
            eb.board = copy;
            eb.wingSize = WingSize;
            log.Add("Entrance task board added.");
        }

        // 3. Bee + second flower: bring them inside if they are outside the walls
        var carrier = Object.FindFirstObjectByType<PollenCarrier>();
        if (carrier && !Inside(carrier.transform.position)) { carrier.transform.position = new Vector3(-8.7f, 1.2f, 4.4f); log.Add("Bee moved inside the wing."); }
        var donor = root.Find("DonorFlower");
        if (donor && !Inside(donor.position)) { donor.position = new Vector3(-10f, 0.1f, 4.4f); log.Add("Second flower moved inside the wing."); }

        // 4. Label lines follow the wing when it is moved into another scene
        foreach (var line in root.GetComponentsInChildren<LineRenderer>(true))
        {
            if (!line.useWorldSpace) continue;
            var pts = new Vector3[line.positionCount];
            line.GetPositions(pts);
            for (int i = 0; i < pts.Length; i++) pts[i] = line.transform.InverseTransformPoint(pts[i]);
            line.useWorldSpace = false;
            line.SetPositions(pts);
        }

        // 5. Teleport floor: cover the whole wing, just above the real floor
        var tele = GameObject.Find("WingB_TeleportFloor");
        if (tele && tele.TryGetComponent(out BoxCollider tc))
        {
            tele.transform.position = Doorway + new Vector3(0f, 0.005f, WingSize.y * 0.5f);
            tc.size = new Vector3(WingSize.x - 0.6f, 0.01f, WingSize.y - 0.6f);
            log.Add("Teleport floor now covers the whole wing.");
        }

        // 6. Exit lock for this scene (NOT exported: the Hub scene has its own gates)
        if (!GameObject.Find("WingB_ExitLock_Test"))
        {
            BuildLock();
            var rig = Object.FindFirstObjectByType<XROrigin>();
            if (rig) rig.transform.SetPositionAndRotation(Doorway + new Vector3(0f, 0f, -2.8f), Quaternion.identity);
            log.Add("Exit lock added. The player now starts outside the door.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root.Find("EntranceBoard").gameObject;
        Say(string.Join("\n", log) + "\n\nNow File > Save, then press Play.");
    }

    static bool Inside(Vector3 p) =>
        Mathf.Abs(p.x - Doorway.x) < WingSize.x * 0.5f && p.z > Doorway.z && p.z < Doorway.z + WingSize.y;

    static void AddQuizRow(BloomTaskBoard board)
    {
        if (board.rows.Exists(r => r.id == BloomTracker.QuizId)) return;
        var last = board.rows[board.rows.Count - 1];
        var label = Object.Instantiate(last.label, last.label.transform.parent);
        var tick = Object.Instantiate(last.tick, last.tick.transform.parent);
        label.name = "Task_quiz"; tick.name = "Tick_quiz";
        label.text = "Pass the quiz";
        label.rectTransform.anchoredPosition += Vector2.down * 62f;
        tick.rectTransform.anchoredPosition += Vector2.down * 62f;
        board.rows.Add(new BloomTaskBoard.Row { id = BloomTracker.QuizId, label = label, tick = tick });

        ((RectTransform)board.transform).sizeDelta = new Vector2(600f, 500f);
        if (board.progressText) board.progressText.rectTransform.anchoredPosition = new Vector2(0f, -215f);
        EditorUtility.SetDirty(board);
    }

    static void BuildLock()
    {
        var root = new GameObject("WingB_ExitLock_Test").transform;
        root.gameObject.AddComponent<GreenhouseProgress>();

        // Somewhere to stand outside the door
        var porch = GameObject.CreatePrimitive(PrimitiveType.Cube);
        porch.name = "TestPorch";
        porch.transform.SetParent(root, false);
        porch.transform.position = Doorway + new Vector3(0f, -0.06f, -2.6f);
        porch.transform.localScale = new Vector3(3f, 0.1f, 3.6f);
        porch.AddComponent<TeleportationArea>();

        var g = new GameObject("Gate_WingB").transform;
        g.SetParent(root, false);
        g.SetPositionAndRotation(new Vector3(Doorway.x, 1.4f, Doorway.z), Quaternion.LookRotation(Vector3.back));   // +Z points out of the wing
        var barrier = new GameObject("Barrier").transform;
        barrier.SetParent(g, false);

        var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
        glass.name = "Glass";
        glass.transform.SetParent(barrier, false);
        glass.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        glass.transform.localScale = new Vector3(2.6f, 3f, 0.05f);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GateGlass);
        if (mat) glass.GetComponent<Renderer>().sharedMaterial = mat;

        var signGo = new GameObject("Sign");
        signGo.transform.SetParent(barrier, false);
        signGo.transform.localPosition = new Vector3(0f, 0.3f, -0.06f);      // on the wing side
        var sign = signGo.AddComponent<TextMeshPro>();
        sign.alignment = TextAlignmentOptions.Center;
        sign.enableAutoSizing = true; sign.fontSizeMin = 0.1f; sign.fontSizeMax = 3f;
        sign.rectTransform.sizeDelta = new Vector2(1.8f, 0.63f);

        var gate = g.gameObject.AddComponent<WingGate>();
        gate.wingId = "B";
        gate.areaSize = new Vector3(WingSize.x, 5f, WingSize.y - 1f);
        gate.barrier = barrier.gameObject;
        gate.blocker = glass.GetComponent<Collider>();
        gate.signText = sign;
        gate.sfx = g.gameObject.AddComponent<AudioSource>();
        gate.sfx.playOnAwake = false;

        // The glass door model has a collider, so it would keep the doorway shut for ever
        var leaf = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(t => t.name == "Glass Door" && Vector3.Distance(t.position, Doorway) < 3f);
        if (leaf) gate.doorLeaf = leaf.parent.gameObject;
    }

    static void Say(string msg) => EditorUtility.DisplayDialog("Bloom Lab", msg, "OK");
}
