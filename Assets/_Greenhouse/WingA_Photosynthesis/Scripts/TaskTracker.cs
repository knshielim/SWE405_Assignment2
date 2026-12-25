using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Keeps track of the Wing A tasks and updates every task board (wall board, hand board).
// Other scripts call TaskTracker.Instance.Complete("lamp") etc.
// The tasks are grouped into 3 levels. The boards show the current level only;
// the next level opens once every task of the current one is done.
public class TaskTracker : MonoBehaviour
{
    [System.Serializable]
    public class Task { public string id; public string label; [HideInInspector] public bool done; }

    [System.Serializable]
    public class Level { public string title; public string[] taskIds; }

    public static TaskTracker Instance { get; private set; }

    public List<Task> tasks = DefaultTasks();
    public List<Level> levels = DefaultLevels();

    public static List<Task> DefaultTasks() => new List<Task>
    {
        new Task { id = "watch",       label = "Listen to the welcome message" },
        new Task { id = "posters",     label = "Solve 3 info posters" },
        new Task { id = "leaf",        label = "Headset: build a leaf" },
        new Task { id = "cell",        label = "Headset: build a palisade cell" },
        new Task { id = "chloroplast", label = "Headset: build a chloroplast" },
        new Task { id = "factory",     label = "Run the chloroplast factory" },
        new Task { id = "lamp",        label = "Make the pondweed bubble fast" },
        new Task { id = "equation",    label = "Build the photosynthesis equation" },
        new Task { id = "rack",        label = "Move 3 pale plants into the light" },
        new Task { id = "water",       label = "Water 3 seedlings until they flower" },
        new Task { id = "sunshade",    label = "Compare sun vs shade growth" },
    };

    public static List<Level> DefaultLevels() => new List<Level>
    {
        new Level { title = "Leaf Explorer", taskIds = new[] { "watch", "posters", "leaf", "cell", "chloroplast" } },
        new Level { title = "Food Factory",  taskIds = new[] { "factory", "lamp", "equation" } },
        new Level { title = "Growing Test",  taskIds = new[] { "rack", "water", "sunshade" } },
    };

    [Header("Simple text list (optional, if you don't use the built boards)")]
    public TMP_Text checklistText;

    [Header("Feedback")]
    public AudioSource sfx;
    public AudioClip taskDoneClip;
    public AudioClip levelDoneClip;     // optional, falls back to taskDoneClip
    public AudioClip reminderClip;      // played when something from a later level is done early (like Wing C's reminder)
    public UnityEvent onAllTasksDone;   // e.g. show the quiz
    public UnityEvent<int> onLevelComplete;   // level number 1..3

    public event System.Action<string> TaskCompleted;   // for scripts, e.g. the hand board
    public event System.Action<int> LevelCompleted;     // level index 0..2
    public event System.Action<Task> DoneEarly;         // a later level's task was done first: says what to do now

    void Awake() { Instance = this; Refresh(); }
    void Start() { Refresh(); }          // boards that registered after Awake

    // ---------------------------------------------------------------- levels

    public int LevelCount => Mathf.Max(1, levels == null ? 0 : levels.Count);

    public string LevelTitle(int i) =>
        levels != null && i >= 0 && i < levels.Count ? levels[i].title : "";

    // the tasks of level i, in task order. Tasks that no level mentions go to the last level.
    public List<Task> LevelTasks(int i)
    {
        var list = new List<Task>();
        foreach (var t in tasks) if (LevelOf(t.id) == i) list.Add(t);
        return list;
    }

    public int LevelOf(string id)
    {
        if (levels == null || levels.Count == 0) return 0;
        for (int i = 0; i < levels.Count; i++)
            if (levels[i].taskIds != null && System.Array.IndexOf(levels[i].taskIds, id) >= 0) return i;
        return levels.Count - 1;
    }

    public bool LevelDone(int i) => LevelTasks(i).TrueForAll(x => x.done);

    // the first level that still has work left (the last level once everything is done)
    public int CurrentLevel
    {
        get
        {
            for (int i = 0; i < LevelCount; i++) if (!LevelDone(i)) return i;
            return LevelCount - 1;
        }
    }

    public bool AllDone => tasks.TrueForAll(x => x.done);

    // the task to do now: the first one not done in the current level (null once everything is done)
    public Task CurrentTask => AllDone ? null : LevelTasks(CurrentLevel).Find(x => !x.done);

    // ---------------------------------------------------------------- tasks

    public void Complete(string id)
    {
        var t = tasks.Find(x => x.id == id);
        if (t == null || t.done) return;
        int level = LevelOf(id);
        var now = CurrentTask;
        bool early = level > CurrentLevel && now != null;
        bool levelWasDone = LevelDone(level);
        t.done = true;
        bool levelNowDone = !levelWasDone && LevelDone(level);

        if (sfx)
        {
            var clip = levelNowDone && levelDoneClip ? levelDoneClip : taskDoneClip;
            if (clip) sfx.PlayOneShot(clip);
        }
        if (levelNowDone) LevelCompleted?.Invoke(level);   // boards show "Level complete" first
        Refresh();
        foreach (var v in TaskBoardView.All) v.Pulse(id);
        TaskCompleted?.Invoke(id);
        if (levelNowDone) onLevelComplete?.Invoke(level + 1);
        if (AllDone) onAllTasksDone.Invoke();
        if (early)
        {
            if (sfx && reminderClip) sfx.PlayOneShot(reminderClip);
            DoneEarly?.Invoke(now);           // it still counts, but the player is told what comes first
        }
    }

    public bool IsDone(string id) { var t = tasks.Find(x => x.id == id); return t != null && t.done; }

    public void Refresh()
    {
        foreach (var v in TaskBoardView.All) v.Refresh(tasks);

        if (checklistText)
        {
            var sb = new System.Text.StringBuilder();
            int cur = CurrentLevel;
            sb.AppendLine("Level " + (cur + 1) + " of " + LevelCount + ": " + LevelTitle(cur));
            foreach (var t in LevelTasks(cur))
                sb.AppendLine(t.done ? "<color=#4E6E48>[x] " + t.label + "</color>" : "[ ] " + t.label);
            checklistText.text = sb.ToString();
        }
    }
}
