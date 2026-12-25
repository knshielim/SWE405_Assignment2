#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Chlorova > Test > Run Wing A Logic Test (Play mode)
// Walks through Wing A the way a player would, without a headset, and writes a pass / fail report to DriveUpload/WingAPlayTest.txt:
// levels and task order, the HUD caption, the guide, the coloured filters, every level check (a wrong answer first, then right),
// the celebration and the "Wing A complete" report to the hub.
public static class WingAPlayTest
{
    static System.Text.StringBuilder log; static int pass, fail;

    [MenuItem("Chlorova/Test/Run Wing A Logic Test (Play mode)")]
    static void Run()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Enter Play mode first."); return; }
        var host = new GameObject("_WingATest").AddComponent<Runner>();
        host.StartCoroutine(Test(host));
    }

    class Runner : MonoBehaviour { }

    static void Check(bool ok, string what) { if (ok) pass++; else fail++; log.AppendLine((ok ? "PASS  " : "FAIL  ") + what); }

    static IEnumerator Test(Runner host)
    {
        log = new System.Text.StringBuilder("Wing A logic test\n=================\n"); pass = fail = 0;
        var tr = TaskTracker.Instance;
        var quiz = Object.FindFirstObjectByType<QuizManager>(FindObjectsInactive.Include);
        var lamp = Object.FindFirstObjectByType<LampBubbles>();
        var hud = Object.FindFirstObjectByType<WingAHud>();
        var guide = Object.FindFirstObjectByType<WingAGuide>();
        Check(tr && quiz && lamp, "TaskTracker, QuizManager and LampBubbles are in the scene");
        if (!tr || !quiz) { Finish(); yield break; }
        Check(tr.tasks.Count == 14, "14 tasks (11 station tasks + 3 checks): " + string.Join(", ", tr.tasks.Select(t => t.id)));
        Check(tr.CurrentTask != null && tr.CurrentTask.id == "watch", "first task is the welcome");
        yield return new WaitForSeconds(0.5f);
        Check(quiz.Current == null && quiz.questionText.text.Contains("Level 1"), "quiz board waits: \"" + Flat(quiz.questionText.text) + " / " + Flat(quiz.feedbackText.text) + "\"");

        // doing a Level 2 task early still counts, and the caption says what comes first
        tr.Complete("factory"); yield return null;
        Check(tr.IsDone("factory") && tr.CurrentTask.id == "watch", "a Level 2 task done early counts, current task stays the welcome");

        // level 1
        foreach (var id in new[] { "watch", "posters", "leaf", "cell", "chloroplast" }) { tr.Complete(id); yield return null; }
        yield return new WaitForSeconds(0.3f);
        Check(tr.CurrentTask.id == "quiz1", "after the Level 1 stations the current task is the Level 1 check");
        Check(quiz.Current != null && quiz.Current.taskId == "quiz1", "the Level 1 check opened on the quiz board");
        yield return AnswerRound(quiz, 1);
        yield return new WaitForSeconds(quiz.resultSeconds + 0.5f);
        Check(tr.IsDone("quiz1") && tr.CurrentLevel == 1, "Level 1 complete, Level 2 open");

        // coloured filters at the lamp
        if (lamp)
        {
            var filters = Object.FindObjectsByType<LightFilter>(FindObjectsSortMode.None);
            Check(filters.Length == 3, "3 coloured filters on the table");
            if (!lamp.lampOn) lamp.ToggleLamp();
            lamp.SetCO2(1f);
            yield return new WaitForSeconds(0.5f);
            float white = Rate(lamp);
            foreach (var f in filters.OrderBy(f => f.colourName))
            {
                lamp.SetFilter(f);
                yield return new WaitForSeconds(lamp.minSecondsPerColour + 0.4f);
                log.AppendLine("      " + f.colourName + " light: " + Flat(lamp.readout ? lamp.readout.text : "") );
            }
            var green = filters.First(f => f.colourName == "Green");
            lamp.SetFilter(green); yield return new WaitForSeconds(0.3f);
            Check(Rate(lamp) < white * 0.3f, "green light gives far fewer bubbles than white (" + Rate(lamp).ToString("0.0") + " vs " + white.ToString("0.0") + ")");
            lamp.SetFilter(null);
            Check(tr.IsDone("colour"), "testing red, blue and green completes \"Test red, blue and green light\"");
        }
        foreach (var id in new[] { "lamp", "colour", "equation" }) { tr.Complete(id); yield return null; }
        yield return new WaitForSeconds(0.3f);
        Check(quiz.Current != null && quiz.Current.taskId == "quiz2", "the Level 2 check opened");
        Check(quiz.Current != null && quiz.Current.questions.Length == 4, "the Level 2 check has 4 questions (with the light colour question)");
        yield return AnswerRound(quiz, 2);
        yield return new WaitForSeconds(quiz.resultSeconds + 0.5f);

        // level 3 and the final quiz
        foreach (var id in new[] { "water", "sunshade" }) { tr.Complete(id); yield return null; }
        yield return new WaitForSeconds(0.3f);
        if (guide) { var next = typeof(WingAGuide).GetMethod("Next", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(guide, null) as WingAGuide.Spot; Check(next != null && next == guide.quiz, "the guide star points at the quiz board for the final quiz"); }
        Check(quiz.Current != null && quiz.Current.taskId == "quiz3", "the final quiz opened");
        bool wasDone = GreenhouseProgress.Instance && GreenhouseProgress.Instance.IsComplete("A");
        yield return AnswerRound(quiz, 3);
        yield return new WaitForSeconds(1f);
        Check(quiz.Passed && tr.AllDone, "all tasks done and the final quiz passed");
        Check(!GreenhouseProgress.Instance || (!wasDone && GreenhouseProgress.Instance.IsComplete("A")), "Wing A reported complete to the hub" + (GreenhouseProgress.Instance ? " (score " + GreenhouseProgress.Instance.Get("A").score + ")" : " (no hub in scene)"));
        var screen = Object.FindFirstObjectByType<WingCompleteScreen>(FindObjectsInactive.Include);
        Check(!screen || (screen.panel && screen.panel.activeInHierarchy && screen.titleText.text.Contains("Wing A")), "\"Wing A complete!\" screen is showing");
        var gate = Object.FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(g => g.wingId == "A");
        Check(!gate || !gate.barrier || !gate.barrier.activeSelf, "Wing A's gate is open after finishing");
        Finish();
    }

    static float Rate(LampBubbles l) { var ps = l.bubbles.FirstOrDefault(p => p); return ps ? ps.emission.rateOverTime.constant : 0f; }
    static string Flat(string s) => (s ?? "").Replace("\n", " ");

    // first question: a wrong answer, check the hint, then the right one; the others right straight away
    static IEnumerator AnswerRound(QuizManager quiz, int level)
    {
        var r = quiz.Current; if (r == null) yield break;
        for (int q = 0; q < r.questions.Length; q++)
        {
            yield return new WaitForSeconds(0.2f);
            var Q = r.questions[q];
            if (q == 0)
            {
                int wrong = (Q.correctIndex + 1) % 3;
                quiz.answerButtons[wrong].onClick.Invoke();
                yield return new WaitForSeconds(0.2f);
                Check(quiz.hintTag && quiz.hintTag.activeSelf && quiz.feedbackText.text == Q.hint && !quiz.answerButtons[wrong].interactable,
                      "level " + level + ": a wrong answer shows the hint and that answer can't be picked again");
                Check(quiz.Current == r && quiz.progressText.text.StartsWith("1 /"), "level " + level + ": the same question stays to try again");
            }
            quiz.answerButtons[Q.correctIndex].onClick.Invoke();
            yield return new WaitForSeconds(quiz.nextDelay + 0.3f);
        }
        Check(quiz.endBoard && quiz.endBoard.activeSelf && quiz.endScore.text == (r.questions.Length - 1) + " / " + r.questions.Length,
              "level " + level + ": result board shows the first-try score " + (quiz.endScore ? quiz.endScore.text : "?"));
        var cel = Object.FindFirstObjectByType<WingACelebration>();
        Check(!cel || !cel.leaves || cel.leaves.particleCount > 0, "level " + level + ": leaves and petals burst above the board");
    }

    static void Finish()
    {
        log.AppendLine($"\n{pass} passed, {fail} failed");
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/WingAPlayTest.txt"), log.ToString()); } catch { }
        Debug.Log(log.ToString());
    }
}
#endif
