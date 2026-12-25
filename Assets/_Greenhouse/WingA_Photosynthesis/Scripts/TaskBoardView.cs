using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One copy of the task board (wall board, hand board, ...).
// TaskTracker updates every TaskBoardView in the scene, so all copies always match.
// Filled in automatically by Chlorova > Create Task Board / Create Hand Task Board,
// and restyled by Chlorova > UI > Restyle Wing A (Sage Greenhouse).
//
// Levels: the board shows only the tasks of the current level ("Level 1 of 3 · Leaf Explorer"),
// packed into the top rows. When a level is finished it says so for a moment, then moves on.
public class TaskBoardView : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public string id;
        public TMP_Text label;
        public Image check;
        public Image highlight;     // optional: the green "current task" bar behind the row
    }

    public List<Row> rows = new List<Row>();
    public TMP_Text progressText;
    public RectTransform progressFill;
    public TMP_Text levelText;      // optional: "Level 1 of 3 · Leaf Explorer"
    public Color pendingColor = new Color32(0x3B, 0x2A, 0x1C, 0xFF);
    public Color doneColor = new Color32(0x4E, 0x6E, 0x48, 0xFF);
    public bool highlightCurrentTask = true;
    public bool showLevels = true;
    public float levelCompleteSeconds = 2.5f;

    public static readonly List<TaskBoardView> All = new List<TaskBoardView>();

    List<Vector2> slots;            // where the rows sit, top to bottom
    int heldLevel = -1;             // level shown as "complete" for a moment
    float holdUntil;
    TaskTracker hooked;

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        Hook();
        if (TaskTracker.Instance) Refresh(TaskTracker.Instance.tasks);
    }

    void OnDisable()
    {
        All.Remove(this);
        if (hooked) hooked.LevelCompleted -= OnLevelCompleted;
        hooked = null;
    }

    void Hook()
    {
        var tr = TaskTracker.Instance;
        if (tr == hooked) return;
        if (hooked) hooked.LevelCompleted -= OnLevelCompleted;
        hooked = tr;
        if (hooked) hooked.LevelCompleted += OnLevelCompleted;
    }

    void OnLevelCompleted(int level)
    {
        if (!showLevels || !hooked || hooked.LevelCount < 2) return;
        heldLevel = level;
        holdUntil = Time.time + levelCompleteSeconds;
    }

    void Update()
    {
        if (!hooked) { Hook(); if (hooked) Refresh(hooked.tasks); }
        if (heldLevel >= 0 && Time.time >= holdUntil)
        {
            heldLevel = -1;
            if (hooked) Refresh(hooked.tasks);
        }
    }

    void CacheSlots()
    {
        if (slots != null) return;
        slots = new List<Vector2>();
        foreach (var row in rows)
        {
            var rt = RowRect(row);
            slots.Add(rt ? rt.anchoredPosition : Vector2.zero);
        }
    }

    static RectTransform RowRect(Row row) => row.label ? row.label.transform.parent as RectTransform : null;

    public void Refresh(List<TaskTracker.Task> tasks)
    {
        Hook();
        var tr = hooked;
        bool levelled = showLevels && tr && tr.tasks == tasks && tr.LevelCount > 1;

        List<TaskTracker.Task> shown = tasks;
        int level = 0;
        bool levelFinished = false;
        if (levelled)
        {
            level = heldLevel >= 0 ? heldLevel : tr.CurrentLevel;
            shown = tr.LevelTasks(level);
            levelFinished = shown.TrueForAll(x => x.done);
        }

        int done = shown.FindAll(x => x.done).Count;
        if (progressText) progressText.text = done + " / " + shown.Count;
        if (progressFill)
        {
            var max = progressFill.anchorMax;
            max.x = shown.Count == 0 ? 0f : (float)done / shown.Count;
            progressFill.anchorMax = max;
            // a sliced bar looks wrong when squeezed to almost nothing, so hide it at 0
            var img = progressFill.GetComponent<Image>();
            if (img) img.enabled = done > 0;
        }

        if (levelText)
        {
            if (!levelled) levelText.text = "";
            else if (tr.AllDone && heldLevel < 0) levelText.text = "All " + tr.LevelCount + " levels complete!";
            else if (levelFinished) levelText.text = "Level " + (level + 1) + " complete!";
            else levelText.text = "Level " + (level + 1) + " of " + tr.LevelCount + " \u00B7 " + tr.LevelTitle(level);
        }

        // the first task of this level that isn't done yet is the "current" one
        var current = shown.Find(x => !x.done);

        if (levelled) CacheSlots();
        int slot = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var t = tasks.Find(x => x.id == row.id);
            var rt = RowRect(row);
            bool visible = t != null && shown.Contains(t);
            if (rt) rt.gameObject.SetActive(visible || !levelled);
            if (t == null) continue;
            if (levelled && visible && rt && slot < slots.Count) rt.anchoredPosition = slots[slot++];
            if (row.label) { row.label.text = t.label; row.label.color = t.done ? doneColor : pendingColor; }
            if (row.check) row.check.enabled = t.done;
            if (row.highlight) row.highlight.enabled = highlightCurrentTask && current != null && t == current;
        }
    }

    public void Pulse(string id)
    {
        var row = rows.Find(r => r.id == id);
        if (row != null && row.label && row.label.gameObject.activeInHierarchy && isActiveAndEnabled)
            StartCoroutine(PulseRoutine(row.label.transform.parent));
    }

    IEnumerator PulseRoutine(Transform target)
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
