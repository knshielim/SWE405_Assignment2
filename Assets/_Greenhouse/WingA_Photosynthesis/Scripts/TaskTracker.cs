using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Keeps track of the Wing A tasks and updates every task board (wall board, hand board).
// Other scripts call TaskTracker.Instance.Complete("lamp") etc.
public class TaskTracker : MonoBehaviour
{
    [System.Serializable]
    public class Task { public string id; public string label; [HideInInspector] public bool done; }

    public static TaskTracker Instance { get; private set; }

    public List<Task> tasks = DefaultTasks();

    public static List<Task> DefaultTasks() => new List<Task>
    {
        new Task { id = "watch",       label = "Listen to the welcome message" },
        new Task { id = "posters",     label = "Study 3 info posters" },
        new Task { id = "leaf",        label = "Explore 4 leaf layers" },
        new Task { id = "cell",        label = "Explore 3 parts of a palisade cell" },
        new Task { id = "chloroplast", label = "Explore 3 parts of a chloroplast" },
        new Task { id = "factory",     label = "Run the chloroplast factory" },
        new Task { id = "lamp",        label = "Make the pondweed bubble fast" },
        new Task { id = "equation",    label = "Build the photosynthesis equation" },
        new Task { id = "water",       label = "Water 3 seedlings" },
        new Task { id = "sunshade",    label = "Compare sun vs shade growth" },
    };

    [Header("Simple text list (optional, if you don't use the built boards)")]
    public TMP_Text checklistText;

    [Header("Feedback")]
    public AudioSource sfx;
    public AudioClip taskDoneClip;
    public UnityEvent onAllTasksDone;   // e.g. show the quiz

    public event System.Action<string> TaskCompleted;   // for scripts, e.g. the hand board

    void Awake() { Instance = this; Refresh(); }
    void Start() { Refresh(); }          // boards that registered after Awake

    public void Complete(string id)
    {
        var t = tasks.Find(x => x.id == id);
        if (t == null || t.done) return;
        t.done = true;
        if (sfx && taskDoneClip) sfx.PlayOneShot(taskDoneClip);
        Refresh();
        foreach (var v in TaskBoardView.All) v.Pulse(id);
        TaskCompleted?.Invoke(id);
        if (tasks.TrueForAll(x => x.done)) onAllTasksDone.Invoke();
    }

    public bool IsDone(string id) { var t = tasks.Find(x => x.id == id); return t != null && t.done; }

    void Refresh()
    {
        foreach (var v in TaskBoardView.All) v.Refresh(tasks);

        if (checklistText)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var t in tasks)
                sb.AppendLine(t.done ? "<color=#3B6D11>[x] " + t.label + "</color>" : "[ ] " + t.label);
            checklistText.text = sb.ToString();
        }
    }
}
