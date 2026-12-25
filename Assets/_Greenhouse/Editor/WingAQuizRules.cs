#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

// Chlorova > UI > 4. Wing C quiz rules (level checks, hints, result board)
// Gives Wing A the same assessment as Wing C:
//  - a short check at the end of every level (quiz1, quiz2) and a final quiz (quiz3), added to the task list,
//  - a hint for every question that points back to the station; wrong answers are tried again,
//  - a first-try score with Wing C's result board (a tick per question),
//  - the hub map is told when Wing A is finished, so the player may leave and visit the other wings,
//  - doing a later level's task first plays a reminder and the task caption says what comes first.
// Then it runs menu 3 again so the boards, quiz board, guide and caption are rebuilt with the new tasks.
// Only Wing A objects are changed. Safe to run again.
public static class WingAQuizRules
{
    static readonly (string id, string label, string after)[] Checks =
    {
        ("quiz1", "Pass the Leaf Explorer check", "chloroplast"),
        ("quiz2", "Pass the Food Factory check",  "equation"),
        ("quiz3", "Pass the final quiz",          "sunshade"),
    };

    static QuizManager.Question Q(string q, string a, string b, string c, int right, string hint) =>
        new QuizManager.Question { question = q, answers = new[] { a, b, c }, correctIndex = right, hint = hint };

    static QuizManager.Round[] Rounds() => new[]
    {
        new QuizManager.Round
        {
            taskId = "quiz1", title = "Level 1 check", endTitle = "Level 1 complete!",
            endText = "Level 2, Food Factory, is open. Follow the star.",
            questions = new[]
            {
                Q("Which leaf layer has the most chloroplasts?", "Upper epidermis", "Palisade mesophyll", "Spongy mesophyll", 1,
                  "Think back to the 4 leaf layers: which layer of tall, tightly packed cells sits just under the top skin?"),
                Q("Where in the cell does photosynthesis happen?", "Chloroplast", "Nucleus", "Vacuole", 0,
                  "Look again at the palisade cell: which green part did you open up next?"),
                Q("What does chlorophyll absorb to power photosynthesis?", "Heat from the soil", "Water from the roots", "Light energy", 2,
                  "Remember the chloroplast: the green pigment in the thylakoids catches something that comes from the Sun."),
            },
        },
        new QuizManager.Round
        {
            taskId = "quiz2", title = "Level 2 check", endTitle = "Level 2 complete!",
            endText = "Level 3, Growing Test, is open. Follow the star.",
            questions = new[]
            {
                Q("Which gas do plants take in for photosynthesis?", "Oxygen", "Carbon dioxide", "Nitrogen", 1,
                  "In the chloroplast factory, which gas went in together with the water?"),
                Q("In the experiment, what happened when the lamp moved closer?", "More oxygen bubbles", "Fewer bubbles", "No change", 0,
                  "Go back to the pondweed in your mind: watch the bubbles as the lamp comes nearer."),
                Q("Which sugar is made during photosynthesis?", "Starch", "Sucrose", "Glucose", 2,
                  "Look at the right-hand side of the equation you built: C6H12O6."),
                Q("Which colour of light gave the fewest bubbles?", "Red", "Green", "Blue", 1,
                  "Try the coloured filters on the lamp again. Leaves look green because chlorophyll reflects that colour instead of using it."),
            },
        },
        new QuizManager.Round
        {
            taskId = "quiz3", title = "Final quiz", endTitle = "Wing A complete!",
            endText = "Well done! You can now visit the other wings.",
            questions = new[]
            {
                Q("Why did the seedlings need water?", "Water makes the leaves heavier", "Water is a raw material for photosynthesis", "Water keeps insects away", 1,
                  "Look at the equation again: what goes in together with carbon dioxide?"),
                Q("In the sun vs shade test, which plant grew better?", "The plant in the sun", "The plant in the shade", "They grew the same", 0,
                  "Think about the time-lapse: which plant had more light to make its food?"),
                Q("Which gas do plants give out during photosynthesis?", "Carbon dioxide", "Nitrogen", "Oxygen", 2,
                  "Remember the bubbles rising from the pondweed."),
                Q("What are the two products of photosynthesis?", "Water and carbon dioxide", "Glucose and oxygen", "Starch and nitrogen", 1,
                  "They are on the right-hand side of the arrow in the equation you built."),
            },
        },
    };

    [MenuItem("Chlorova/UI/4. Wing C quiz rules (level checks, hints, result board)")]
    public static void Run()
    {
        if (Application.isPlaying) { Debug.LogWarning("[WingA] Leave Play mode first."); return; }
        var log = new System.Text.StringBuilder("Wing A quiz rules (Wing C)\n==========================\n");

        var tracker = Object.FindObjectsByType<TaskTracker>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => !OtherWing(t.transform));
        var quiz = Object.FindObjectsByType<QuizManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => !OtherWing(q.transform));
        if (!tracker || !quiz) { Debug.LogError("[WingA] TaskTracker or QuizManager not found."); return; }

        // 1. the level checks become tasks, at the end of each level
        Undo.RecordObject(tracker, "quiz rules");
        for (int L = 0; L < Checks.Length && L < tracker.levels.Count; L++)
        {
            var (id, label, after) = Checks[L];
            var level = tracker.levels[L];
            var ids = (level.taskIds ?? new string[0]).Where(x => !Checks.Any(c => c.id == x)).ToList();
            ids.Add(id);
            level.taskIds = ids.ToArray();
            var t = tracker.tasks.Find(x => x.id == id);
            if (t != null) tracker.tasks.Remove(t); else t = new TaskTracker.Task { id = id };
            t.label = label;
            int at = tracker.tasks.FindIndex(x => x.id == after);
            if (at < 0) at = tracker.tasks.FindLastIndex(x => level.taskIds.Contains(x.id));
            tracker.tasks.Insert(at + 1, t);
            log.AppendLine("Task " + id + " \"" + label + "\" at the end of level " + (L + 1) + " (" + level.title + ")");
        }
        if (!tracker.reminderClip) tracker.reminderClip = quiz.wrongClip;

        // 2. the quiz board is always there; it shows what to finish first until the check is open
        for (int i = tracker.onAllTasksDone.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            var target = tracker.onAllTasksDone.GetPersistentTarget(i);
            if (target == quiz.gameObject || target == quiz || target == quiz.transform)
            {
                UnityEventTools.RemovePersistentListener(tracker.onAllTasksDone, i);
                log.AppendLine("Removed 'show the quiz when all tasks are done' (the board now shows itself)");
            }
        }
        EditorUtility.SetDirty(tracker);
        Undo.RecordObject(quiz.gameObject, "quiz rules");
        quiz.gameObject.SetActive(true);

        // 3. questions with hints, Wing C's timing
        Undo.RecordObject(quiz, "quiz rules");
        quiz.rounds = Rounds();
        quiz.nextDelay = 1.4f;
        quiz.resultSeconds = 6f;
        // the door to Wing B: keep what On Passed already does; only link a DoorGate if nothing is linked yet
        int links = quiz.onPassed.GetPersistentEventCount();
        for (int i = 0; i < links; i++)
        {
            var t = quiz.onPassed.GetPersistentTarget(i);
            log.AppendLine("On Passed already calls " + (t ? t.name + " (" + t.GetType().Name + ")" : "nothing") + "." + quiz.onPassed.GetPersistentMethodName(i));
        }
        var doors = Object.FindObjectsByType<DoorGate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        log.AppendLine("DoorGates in the scene: " + (doors.Length == 0 ? "none" : string.Join(", ", doors.Select(d => d.name))));
        if (links == 0 && doors.Length > 0)
        {
            UnityEventTools.AddVoidPersistentListener(quiz.onPassed, doors[0].Open);   // only Wing A's quiz event changes, the door itself is untouched
            log.AppendLine("Linked On Passed > " + doors[0].name + ".Open");
        }
        EditorUtility.SetDirty(quiz);
        foreach (var r in quiz.rounds) log.AppendLine(r.title + ": " + r.questions.Length + " questions, each with a hint");
        log.AppendLine("Final quiz marks Wing A complete on the hub map");

        // 4. rebuild boards, quiz board (with the result board), guide and caption with the new task list
        WingAMatchWingC.Run();

        EditorSceneManager.MarkAllScenesDirty();
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/WingAQuizRulesReport.txt"), log.ToString()); } catch { }
        Debug.Log("[WingA] Wing C quiz rules applied. Save the scene (Ctrl+S).\n" + log);
    }

    static bool OtherWing(Transform t)
    {
        for (; t; t = t.parent) { var n = t.name.Replace(" ", "").Replace("_", "").ToLowerInvariant(); if (n.StartsWith("wingb") || n.StartsWith("wingc")) return true; }
        return false;
    }
}
#endif
