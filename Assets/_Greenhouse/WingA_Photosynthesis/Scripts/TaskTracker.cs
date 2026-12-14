using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Keeps track of the Wing A tasks and shows them on a checklist (wrist tablet or wall board).
// Call TaskTracker.Instance.Complete("lamp") etc. from other scripts.
public class TaskTracker : MonoBehaviour
{
    [System.Serializable]
    public class Task { public string id; public string label; [HideInInspector] public bool done; }

    public static TaskTracker Instance { get; private set; }

    public List<Task> tasks = new List<Task>
    {
        new Task { id = "leaf",     label = "Explore the leaf layers" },
        new Task { id = "factory",  label = "Run the photosynthesis factory" },
        new Task { id = "lamp",     label = "Make the pondweed bubble faster" },
        new Task { id = "equation", label = "Build the photosynthesis equation" },
        new Task { id = "water",    label = "Water the thirsty plants" },
        new Task { id = "sunshade", label = "Compare sun vs shade growth" },
    };

    public TMP_Text checklistText;
    public AudioSource sfx;
    public AudioClip taskDoneClip;
    public UnityEvent onAllTasksDone;   // e.g. unlock the quiz

    void Awake() { Instance = this; Refresh(); }

    public void Complete(string id)
    {
        var t = tasks.Find(x => x.id == id);
        if (t == null || t.done) return;
        t.done = true;
        if (sfx && taskDoneClip) sfx.PlayOneShot(taskDoneClip);
        Refresh();
        if (tasks.TrueForAll(x => x.done)) onAllTasksDone.Invoke();
    }

    public bool IsDone(string id) { var t = tasks.Find(x => x.id == id); return t != null && t.done; }

    void Refresh()
    {
        if (!checklistText) return;
        var sb = new System.Text.StringBuilder("<b>Wing A tasks</b>\n");
        foreach (var t in tasks) sb.AppendLine((t.done ? "<color=#3BA55C>✔</color> " : "○ ") + t.label);
        checklistText.text = sb.ToString();
    }
}
