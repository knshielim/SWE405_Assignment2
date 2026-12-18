using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Wing B's task list (its own copy of the Wing A idea, so both wings can live in one scene).
// Other Wing B scripts call BloomTracker.Done("parts") etc.
public class BloomTracker : MonoBehaviour
{
    [System.Serializable]
    public class Task { public string id; public string label; [HideInInspector] public bool done; }

    public static BloomTracker Instance { get; private set; }

    public List<Task> tasks = new List<Task>
    {
        new Task { id = "welcome",   label = "Listen to the Bloom Lab welcome" },
        new Task { id = "parts",     label = "Inspect 6 flower parts" },
        new Task { id = "labels",    label = "Label the flower" },
        new Task { id = "pollinate", label = "Be the bee: pollinate the flower" },
        new Task { id = "fruit",     label = "Watch the flower become a fruit" },
        new Task { id = "wind",      label = "Send a wind seed home" },
        new Task { id = "animal",    label = "Send an animal seed home" },
        new Task { id = "water",     label = "Send a water seed home" },
    };

    [Header("Feedback")]
    public AudioSource sfx;
    public AudioClip taskDoneClip;

    public UnityEvent onAllTasksDone;              // e.g. raise the quiz board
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
        if (AllDone) onAllTasksDone.Invoke();
    }

    public bool IsDone(string id) { var t = tasks.Find(x => x.id == id); return t != null && t.done; }
    public bool AllDone => tasks.TrueForAll(x => x.done);

    void RefreshBoards() { foreach (var b in BloomTaskBoard.All) b.Refresh(tasks); }

    [ContextMenu("Test: Complete next task")]
    void TestNext() { var t = tasks.Find(x => !x.done); if (t != null) Complete(t.id); }
}
