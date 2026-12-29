using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One copy of the Wing B task board (wall board, hand board ...). BloomTracker keeps every copy in sync.
// The same as the boards of Wings A and C: only the tasks of the current part are shown, the next one is highlighted,
// and a task that is done gets a tick and turns green.
public class BloomTaskBoard : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public string id;
        public TMP_Text label;
        public Image tick;                   // optional simple tick
        public GameObject check;             // the tick inside the checkbox
        public RectTransform strike;         // the old cross-out line, not used any more
        [Header("Boards that look like Wing A's")]
        public RectTransform row;            // holds the box, the text and the green bar of this task
        public Image highlight;
    }

    public List<Row> rows = new List<Row>();
    public TMP_Text progressText;
    public Image progressFill;               // Image Type = Filled, Fill Method = Horizontal
    public RectTransform progressBar;        // or a bar that gets longer (its right anchor moves)
    public RectTransform highlight;          // optional green bar behind the next task to do
    public Color pendingColor = new Color32(0x2C, 0x2C, 0x2C, 0xFF);
    public Color doneColor = new Color32(0x3B, 0x6D, 0x11, 0xFF);

    [Header("Boards that look like Wing A's")]
    public TMP_Text levelText;               // "Level 1 of 2 \u00B7 Flower Explorer"
    public string[] levelTitles = { "Flower Explorer", "Pollination" };
    public float levelCompleteSeconds = 2.5f;

    public static readonly List<BloomTaskBoard> All = new List<BloomTaskBoard>();

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        if (BloomTracker.Instance) Refresh(BloomTracker.Instance.tasks);
    }

    void OnDisable() { All.Remove(this); }

    public void Refresh(List<BloomTracker.Task> tasks)
    {
        if (rows.Count > 0 && rows[0].row) { ShowLevel(tasks); return; }

        int done = tasks.FindAll(x => x.done).Count;
        if (progressText) progressText.text = done + " / " + tasks.Count;
        if (progressFill) progressFill.fillAmount = tasks.Count == 0 ? 0f : (float)done / tasks.Count;

        if (progressBar) progressBar.anchorMax = new Vector2(tasks.Count == 0 ? 0f : (float)done / tasks.Count, 1f);

        Arrange(tasks);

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
        }
    }

    // Wing A's way: only the tasks of this level, counted per level. A finished level says so for a moment before the next one shows.
    void ShowLevel(List<BloomTracker.Task> tasks)
    {
        int firstQuiz = tasks.FindIndex(x => x.id == BloomTracker.FirstQuizId);
        int now = firstQuiz >= 0 && tasks[firstQuiz].done ? 1 : 0;
        if (level < 0) level = now;
        if (now != level)
        {
            if (holdUntil < 0f) holdUntil = Time.time + levelCompleteSeconds;
            if (Time.time >= holdUntil) { level = now; holdUntil = -1f; }
        }

        var shown = firstQuiz < 0 ? tasks : level == 0 ? tasks.GetRange(0, firstQuiz + 1) : tasks.GetRange(firstQuiz + 1, tasks.Count - firstQuiz - 1);
        int done = shown.FindAll(x => x.done).Count;
        if (progressText) progressText.text = done + " / " + shown.Count;
        if (progressBar)
        {
            progressBar.anchorMax = new Vector2(shown.Count == 0 ? 0f : (float)done / shown.Count, progressBar.anchorMax.y);
            var bar = progressBar.GetComponent<Image>();
            if (bar) bar.enabled = done > 0;
        }
        if (levelText)
            levelText.text = tasks.TrueForAll(x => x.done) ? "All 2 levels complete!"
                           : done == shown.Count ? "Level " + (level + 1) + " complete!"
                           : "Level " + (level + 1) + " of 2" + (level < levelTitles.Length ? " \u00B7 " + levelTitles[level] : "");

        if (rowTops == null) { rowTops = new List<float>(); foreach (var r in rows) rowTops.Add(r.row ? r.row.anchoredPosition.y : 0f); }
        var next = shown.Find(x => !x.done);
        int place = 0;
        foreach (var t in tasks)
        {
            var r = rows.Find(x => x.id == t.id);
            if (r == null || !r.row) continue;
            bool show = shown.Contains(t);
            r.row.gameObject.SetActive(show);
            if (!show) continue;
            Lift(r.row, rowTops[place++]);
            if (r.label) { r.label.text = t.label; r.label.color = t.done ? doneColor : pendingColor; }
            if (r.check) r.check.SetActive(t.done);
            if (r.highlight) r.highlight.enabled = t == next;
        }
    }

    int level = -1;
    float holdUntil = -1f;
    List<float> rowTops;

    void Update()
    {
        if (holdUntil >= 0f && Time.time >= holdUntil && BloomTracker.Instance) Refresh(BloomTracker.Instance.tasks);
    }

    // Part 1 ends with the first quiz. The rows of the part that is shown move to the top of the board.
    void Arrange(List<BloomTracker.Task> tasks)
    {
        int end = rows.FindIndex(r => r.id == BloomTracker.FirstQuizId);
        if (end < 0) return;
        if (slots == null)
        {
            slots = new List<Vector2>();                                   // heights of the text and of the box, from top to bottom
            foreach (var r in rows) slots.Add(new Vector2(r.label ? r.label.rectTransform.anchoredPosition.y : 0f, Box(r) ? Box(r).anchoredPosition.y : 0f));
        }
        var firstQuiz = tasks.Find(x => x.id == BloomTracker.FirstQuizId);
        int from = firstQuiz != null && firstQuiz.done ? end + 1 : 0, to = from == 0 ? end : rows.Count - 1;
        for (int i = 0; i < rows.Count; i++)
        {
            bool show = i >= from && i <= to;
            var box = Box(rows[i]);
            if (rows[i].strike) rows[i].strike.gameObject.SetActive(false);
            if (rows[i].label) rows[i].label.gameObject.SetActive(show);
            if (box) box.gameObject.SetActive(show);
            if (!show) continue;
            if (rows[i].label) Lift(rows[i].label.rectTransform, slots[i - from].x);
            if (box) Lift(box, slots[i - from].y);
        }
    }

    List<Vector2> slots;
    static RectTransform Box(Row r) => r.check ? r.check.transform.parent as RectTransform : null;
    static void Lift(RectTransform t, float y) { t.anchoredPosition = new Vector2(t.anchoredPosition.x, y); }

    // Plays when a task has just been completed: the tick pops in.
    public void Pulse(string id)
    {
        var row = rows.Find(r => r.id == id);
        if (row != null && isActiveAndEnabled) StartCoroutine(PulseRoutine(row));
    }

    IEnumerator PulseRoutine(Row row)
    {
        if (row.check)
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                row.check.transform.localScale = Vector3.one * (t + 0.6f * Mathf.Sin(t * Mathf.PI));   // overshoots, then settles
                yield return null;
            }
            row.check.transform.localScale = Vector3.one;
        }
    }
}
