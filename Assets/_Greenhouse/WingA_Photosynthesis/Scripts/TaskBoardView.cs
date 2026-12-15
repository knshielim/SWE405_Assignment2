using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One copy of the task board (wall board, hand board, ...).
// TaskTracker updates every TaskBoardView in the scene, so all copies always match.
// Filled in automatically by Chlorova > Create Task Board / Create Hand Task Board.
public class TaskBoardView : MonoBehaviour
{
    [System.Serializable]
    public class Row { public string id; public TMP_Text label; public Image check; }

    public List<Row> rows = new List<Row>();
    public TMP_Text progressText;
    public RectTransform progressFill;
    public Color pendingColor = new Color32(0x2C, 0x2C, 0x2C, 0xFF);
    public Color doneColor = new Color32(0x3B, 0x6D, 0x11, 0xFF);

    public static readonly List<TaskBoardView> All = new List<TaskBoardView>();

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        if (TaskTracker.Instance) Refresh(TaskTracker.Instance.tasks);
    }

    void OnDisable() { All.Remove(this); }

    public void Refresh(List<TaskTracker.Task> tasks)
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
    }

    public void Pulse(string id)
    {
        var row = rows.Find(r => r.id == id);
        if (row != null && row.label && isActiveAndEnabled) StartCoroutine(PulseRoutine(row.label.transform.parent));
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
