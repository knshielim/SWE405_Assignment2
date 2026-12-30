using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One copy of the Level 3 task board. Adapted from Wing A's TaskBoardView.
// New here: the current task is highlighted in yellow, the same yellow as the marker in the room.
// ini papan daftar task di ruangan
public class NurseryTaskBoard : MonoBehaviour
{
    // satu baris di papan
    [System.Serializable]
    public class Row { public string id; public int part; public TMP_Text label; public Image check; public Image highlight; }

    public List<Row> rows = new List<Row>();
    public TMP_Text progressText;
    public RectTransform progressFill;
    public Color pendingColor = new Color32(0x2C, 0x3F, 0x3A, 0xFF), doneColor = new Color32(0x3B, 0x6D, 0x11, 0xFF);

    public static readonly List<NurseryTaskBoard> All = new List<NurseryTaskBoard>();

    // papan didaftarin terus diisi
    void OnEnable() { if (!All.Contains(this)) All.Add(this); if (NurseryTracker.Instance) Refresh(NurseryTracker.Instance.tasks, NurseryTracker.Instance.Current); }
    // papan dihapus dari daftar
    void OnDisable() { All.Remove(this); }

    // buat update centang, progress, sama task yang disorot kuning
    public void Refresh(List<NurseryTracker.Task> tasks, string current)
    {
        int done = tasks.FindAll(x => x.done).Count;
        if (progressText) progressText.text = done + " / " + tasks.Count;
        if (progressFill) progressFill.anchorMax = new Vector2(tasks.Count == 0 ? 0f : (float)done / tasks.Count, 1f);
        var now = rows.Find(r => r.id == current);                 // only the tasks of this part are shown
        int part = now != null ? now.part : tasks.Count == done && rows.Count > 0 ? rows[rows.Count - 1].part : 0;
        foreach (var row in rows)
        {
            row.label.transform.parent.gameObject.SetActive(row.part == part);
            var t = tasks.Find(x => x.id == row.id);
            if (t == null) continue;
            row.label.text = t.label;
            row.label.color = t.done ? doneColor : pendingColor;
            row.check.enabled = t.done;
            row.highlight.enabled = t.id == current;
        }
    }

    // baris yang baru selesai kedip dikit
    public void Pulse(string id)
    {
        var row = rows.Find(r => r.id == id);
        if (row != null && isActiveAndEnabled) StartCoroutine(PulseRoutine(row.label.transform.parent));
    }

    // buat animasi kedipnya, gede dikit terus balik
    IEnumerator PulseRoutine(Transform target)
    {
        for (float t = 0; t < 0.4f; t += Time.deltaTime) { target.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t / 0.4f * Mathf.PI)); yield return null; }
        target.localScale = Vector3.one;
    }
}
