using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One copy of the Wing B task board (wall board, hand board ...). BloomTracker keeps every copy in sync.
// Rows: give each row the task id, its text and a tick image.
public class BloomTaskBoard : MonoBehaviour
{
    [System.Serializable]
    public class Row { public string id; public TMP_Text label; public Image tick; }

    public List<Row> rows = new List<Row>();
    public TMP_Text progressText;
    public Image progressFill;               // Image Type = Filled, Fill Method = Horizontal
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

        foreach (var row in rows)
        {
            var t = tasks.Find(x => x.id == row.id);
            if (t == null) continue;
            if (row.label) { row.label.text = t.label; row.label.color = t.done ? doneColor : pendingColor; }
            if (row.tick) row.tick.enabled = t.done;
        }
    }

    public void Pulse(string id)
    {
        var row = rows.Find(r => r.id == id);
        if (row != null && row.label && isActiveAndEnabled) StartCoroutine(PulseRoutine(row.label.transform));
    }

    IEnumerator PulseRoutine(Transform target)
    {
        var start = target.localScale;
        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            target.localScale = start * (1f + 0.12f * Mathf.Sin(t / 0.4f * Mathf.PI));
            yield return null;
        }
        target.localScale = start;
    }
}
