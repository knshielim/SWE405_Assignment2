using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Keeps track of the Wing A tasks and shows them on the task board.
// Other scripts call TaskTracker.Instance.Complete("lamp") etc.
public class TaskTracker : MonoBehaviour
{
    [System.Serializable]
    public class Task { public string id; public string label; [HideInInspector] public bool done; }

    [System.Serializable]
    public class Row { public string id; public TMP_Text label; public Image check; }

    public static TaskTracker Instance { get; private set; }

    public List<Task> tasks = DefaultTasks();

    public static List<Task> DefaultTasks() => new List<Task>
    {
        new Task { id = "watch",    label = "Watch the welcome animation" },
        new Task { id = "posters",  label = "Study 4 info posters" },
        new Task { id = "leaf",     label = "Explore 4 leaf layers" },
        new Task { id = "factory",  label = "Run the chloroplast factory" },
        new Task { id = "lamp",     label = "Make the pondweed bubble fast" },
        new Task { id = "equation", label = "Build the photosynthesis equation" },
        new Task { id = "water",    label = "Water 3 seedlings" },
        new Task { id = "sunshade", label = "Compare sun vs shade growth" },
    };

    [Header("Board (filled in by Chlorova > Create Task Board)")]
    public List<Row> rows = new List<Row>();
    public TMP_Text progressText;
    public RectTransform progressFill;
    public Color pendingColor = new Color32(0x2C, 0x2C, 0x2C, 0xFF);
    public Color doneColor = new Color32(0x3B, 0x6D, 0x11, 0xFF);

    [Header("Simple text list (optional, used if there are no rows)")]
    public TMP_Text checklistText;

    [Header("Feedback")]
    public AudioSource sfx;
    public AudioClip taskDoneClip;
    public UnityEvent onAllTasksDone;   // e.g. show the quiz

    void Awake() { Instance = this; Refresh(); }

    public void Complete(string id)
    {
        var t = tasks.Find(x => x.id == id);
        if (t == null || t.done) return;
        t.done = true;
        if (sfx && taskDoneClip) sfx.PlayOneShot(taskDoneClip);
        Refresh();
        var row = rows.Find(r => r.id == id);
        if (row != null && row.label) StartCoroutine(Pulse(row.label.transform.parent));
        if (tasks.TrueForAll(x => x.done)) onAllTasksDone.Invoke();
    }

    public bool IsDone(string id) { var t = tasks.Find(x => x.id == id); return t != null && t.done; }

    void Refresh()
    {
        int done = tasks.FindAll(x => x.done).Count;
        if (progressText) progressText.text = done + " / " + tasks.Count;
        if (progressFill)
        {
            var max = progressFill.anchorMax;
            max.x = tasks.Count == 0 ? 0f : (float)done / tasks.Count;
            progressFill.anchorMax = max;
        }

        foreach (var row in rows)
        {
            var t = tasks.Find(x => x.id == row.id);
            if (t == null) continue;
            if (row.label) { row.label.text = t.label; row.label.color = t.done ? doneColor : pendingColor; }
            if (row.check) row.check.enabled = t.done;
        }

        if (checklistText && rows.Count == 0)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var t in tasks)
                sb.AppendLine(t.done ? "<color=#3B6D11>[x] " + t.label + "</color>" : "[ ] " + t.label);
            checklistText.text = sb.ToString();
        }
    }

    IEnumerator Pulse(Transform target)
    {
        if (!target) yield break;
        var start = target.localScale;
        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            target.localScale = start * (1f + 0.12f * Mathf.Sin(t / 0.4f * Mathf.PI));
            yield return null;
        }
        target.localScale = start;
    }
}
