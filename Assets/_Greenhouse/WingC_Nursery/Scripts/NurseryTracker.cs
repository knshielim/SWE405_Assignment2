using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Level 3 task list. Adapted from Wing A's TaskTracker (and Wing B's BloomTracker): every wing keeps its own list,
// so all wings can be in one scene. New here: the tasks are done in order and Current says which one is next.
public class NurseryTracker : MonoBehaviour
{
    [System.Serializable]
    public class Task { public string id; public string label; [HideInInspector] public bool done; }

    public static NurseryTracker Instance { get; private set; }

    public List<Task> tasks = new List<Task>
    {
        new Task { id = "welcome", label = "Hear the welcome" },
        new Task { id = "seed",    label = "Choose the right seed" },
        new Task { id = "soil",    label = "Choose the right soil" },
        new Task { id = "plant",   label = "Plant the seed" },
        new Task { id = "water",   label = "Give the right amount of water" },
        new Task { id = "lamp",    label = "Switch on the grow lamp" },
        new Task { id = "order",   label = "Put the growth stages in order" },
        new Task { id = "quiz",    label = "Pass the quiz" },
    };

    public AudioSource sfx;
    public AudioClip taskDoneClip;
    public UnityEvent onAllTasksDone;
    public event System.Action<string> TaskCompleted;

    void Awake() { Instance = this; }
    void Start() { RefreshBoards(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public string Current { get { var t = tasks.Find(x => !x.done); return t == null ? "" : t.id; } }
    public int DoneCount => tasks.FindAll(x => x.done).Count;
    public bool IsDone(string id) { var t = tasks.Find(x => x.id == id); return t != null && t.done; }

    public void Complete(string id)
    {
        if (id != Current) return;                 // in order only
        tasks.Find(x => x.id == id).done = true;
        if (sfx && taskDoneClip) sfx.PlayOneShot(taskDoneClip);
        RefreshBoards();
        foreach (var b in NurseryTaskBoard.All) b.Pulse(id);
        TaskCompleted?.Invoke(id);
        if (Current == "") onAllTasksDone.Invoke();
    }

    void RefreshBoards() { foreach (var b in NurseryTaskBoard.All) b.Refresh(tasks, Current); }
}
