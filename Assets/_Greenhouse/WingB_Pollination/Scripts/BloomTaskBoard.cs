using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One copy of the Wing B task board (wall board, hand board ...). BloomTracker keeps every copy in sync.
// Each row has a checkbox and a line that crosses the task out when it is done.
public class BloomTaskBoard : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public string id;
        public TMP_Text label;
        public Image tick;                   // optional simple tick
        public GameObject check;             // the tick inside the checkbox
        public RectTransform strike;         // the cross-out line, a child of the label with its pivot on the left
    }

    public List<Row> rows = new List<Row>();
    public TMP_Text progressText;
    public Image progressFill;               // Image Type = Filled, Fill Method = Horizontal
    public RectTransform progressBar;        // or a bar that gets longer (its right anchor moves)
    public RectTransform highlight;          // optional green bar behind the next task to do
    public Color pendingColor = new Color32(0x2C, 0x2C, 0x2C, 0xFF);
    public Color doneColor = new Color32(0x3B, 0x6D, 0x11, 0xFF);

    public static readonly List<BloomTaskBoard> All = new List<BloomTaskBoard>();

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        if (BloomTracker.Instance) Refresh(BloomTracker.Instance.tasks);
    }

    void OnDisable() { All.Remove(this); }

    public void Refresh(List<BloomTracker.Task> tasks)
    {
        int done = tasks.FindAll(x => x.done).Count;
        if (progressText) progressText.text = done + " / " + tasks.Count;
        if (progressFill) progressFill.fillAmount = tasks.Count == 0 ? 0f : (float)done / tasks.Count;

        if (progressBar) progressBar.anchorMax = new Vector2(tasks.Count == 0 ? 0f : (float)done / tasks.Count, 1f);

        if (highlight)
        {
            var next = tasks.Find(x => !x.done);
            var nextRow = next == null ? null : rows.Find(r => r.id == next.id);
            bool show = nextRow != null && nextRow.label;
            highlight.gameObject.SetActive(show);
            if (show) highlight.anchoredPosition = new Vector2(highlight.anchoredPosition.x, nextRow.label.rectTransform.anchoredPosition.y);
        }

        foreach (var row in rows)
        {
            var t = tasks.Find(x => x.id == row.id);
            if (t == null) continue;
            if (row.label) { row.label.text = t.label; row.label.color = t.done ? doneColor : pendingColor; }
            if (row.tick) row.tick.enabled = t.done;
            if (row.check) row.check.SetActive(t.done);
            if (row.strike)
            {
                if (row.label) row.strike.sizeDelta = new Vector2(Mathf.Min(row.label.preferredWidth, row.label.rectTransform.rect.width), row.strike.sizeDelta.y);
                row.strike.localScale = new Vector3(t.done ? 1f : 0f, 1f, 1f);
            }
        }
    }

    // Plays when a task has just been completed: the tick pops in, then the line crosses the task out.
    public void Pulse(string id)
    {
        var row = rows.Find(r => r.id == id);
        if (row != null && isActiveAndEnabled) StartCoroutine(PulseRoutine(row));
    }

    IEnumerator PulseRoutine(Row row)
    {
        if (row.strike) row.strike.localScale = new Vector3(0f, 1f, 1f);
        if (row.check)
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                row.check.transform.localScale = Vector3.one * (t + 0.6f * Mathf.Sin(t * Mathf.PI));   // overshoots, then settles
                yield return null;
            }
            row.check.transform.localScale = Vector3.one;
        }
        if (row.strike)
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f)
            {
                row.strike.localScale = new Vector3(Mathf.SmoothStep(0f, 1f, t), 1f, 1f);
                yield return null;
            }
            row.strike.localScale = Vector3.one;
        }
    }
}
