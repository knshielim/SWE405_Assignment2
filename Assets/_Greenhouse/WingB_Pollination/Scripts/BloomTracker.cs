using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Wing B's task list (its own copy of the Wing A idea, so both wings can live in one scene).
// Other Wing B scripts call BloomTracker.Done("parts") etc.
public class BloomTracker : MonoBehaviour
{
    [System.Serializable]
    public class Task { public string id; public string label; [HideInInspector] public bool done; }

    public const string WelcomeId = "welcome";     // the first task: BloomLevel completes it at the Start sign
    public const string FirstQuizId = "quiz1";     // the quiz about the flower's parts, before the bee
    public const string QuizId = "quiz";           // the final quiz, always the last task

    public static BloomTracker Instance { get; private set; }

    // Must-have tasks. If you build an extra (time machine, coconut), add its task here in the Inspector.
    public List<Task> tasks = new List<Task>
    {
        new Task { id = "parts",     label = "Inspect 6 flower parts" },
        new Task { id = "labels",    label = "Label the flower" },
        new Task { id = "pollinate", label = "Be the bee: pollinate the flower" },
        new Task { id = "fruit",     label = "Watch the flower become a fruit" },
        new Task { id = QuizId,      label = "Pass the quiz" },
    };

    [Header("Feedback")]
    public AudioSource sfx;
    public AudioClip taskDoneClip;

    [Header("Quiz")]
    public GameObject quizBoard;                   // hidden at start; appears when every other task is done

    public UnityEvent onAllTasksDone;              // fires after the quiz is passed too
    public event System.Action<string> TaskCompleted;

    void Awake() { Instance = this; }
    void Start() { RefreshBoards(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public static void Done(string id) { if (Instance) Instance.Complete(id); }

    public void Complete(string id)
    {
        var t = tasks.Find(x => x.id == id);
        if (t == null || t.done) return;
        t.done = true;
        if (sfx && taskDoneClip) sfx.PlayOneShot(taskDoneClip);
        RefreshBoards();
        foreach (var b in BloomTaskBoard.All) b.Pulse(id);
        TaskCompleted?.Invoke(id);
        if (quizBoard && !IsDone(QuizId) && tasks.TrueForAll(x => x.done || x.id == QuizId)) quizBoard.SetActive(true);
        if (AllDone) onAllTasksDone.Invoke();
    }

    public bool IsDone(string id) { var t = tasks.Find(x => x.id == id); return t != null && t.done; }
    public bool IsNow(string id) => Current == id;
    public string Current { get { var t = tasks.Find(x => !x.done); return t == null ? "" : t.id; } }   // the next task, "" when all are done
    public int DoneCount => tasks.FindAll(x => x.done).Count;
    public bool AllDone => tasks.TrueForAll(x => x.done);

    void RefreshBoards() { foreach (var b in BloomTaskBoard.All) b.Refresh(tasks); }

    [ContextMenu("Test: Complete next task")]
    void TestNext() { var t = tasks.Find(x => !x.done); if (t != null) Complete(t.id); }
}
