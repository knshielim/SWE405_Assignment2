using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Wing A quiz, with the same rules as Wing C's NurseryQuiz.
// There is one short check at the end of each level (the last one is the final quiz). Each check is a task on the
// TaskTracker ("quiz1", "quiz2", "quiz3"), so the boards, the task caption and the guide star all lead the player here.
//  - A wrong answer turns red, can't be picked again, and a hint points back to the station where the answer was shown.
//    The player tries the same question again until it is right.
//  - The score is how many questions were right on the first try. Nobody fails.
//  - At the end a result board shows a tick for every question that was right on the first try.
//  - After the final check: On Passed fires and the hub map is told that Wing A is complete (the player may leave the wing).
// While the next check isn't open yet, the board says which level to finish first.
public class QuizManager : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        [TextArea(2, 4)] public string question;
        public string[] answers = new string[3];
        public int correctIndex;              // 0, 1 or 2
        [TextArea(2, 3)] public string hint;  // shown after a wrong answer
    }

    [System.Serializable]
    public class Round
    {
        public string taskId = "quiz1";       // the TaskTracker task this check completes
        public string title = "Level 1 check";
        public string endTitle = "Level 1 complete!";
        [TextArea] public string endText = "Level 2 is open. Follow the star.";
        public Question[] questions;
        [HideInInspector] public int score = -1;
    }

    public Round[] rounds;

    [Header("Board")]
    public TMP_Text questionText;
    public TMP_Text progressText;
    public TMP_Text feedbackText;
    public Button[] answerButtons = new Button[3];

    [Header("Timing")]
    public float nextDelay = 1.4f;            // Wing C: 1.4 s after a right answer
    public float resultSeconds = 6f;          // the result board stays this long before the next level's message

    [Header("Sound")]
    public AudioSource sfx;
    public AudioClip correctClip, wrongClip, passClip, failClip;

    [Header("Answer looks (Wing C Sage pictures). Leave empty to use plain colours")]
    public Sprite normalSprite;
    public Sprite hoverSprite, pressedSprite;
    public Sprite correctSprite;
    public Sprite wrongSprite;
    public GameObject rightTag;               // "Correct!" plate
    public GameObject hintTag;                // "Hint" tag beside the feedback
    public GameObject badge;                  // the "1 / 3" badge
    public GameObject hintRow;                // the row with the hint, hidden while the result board shows

    [Header("Result board (Wing C)")]
    public GameObject endBoard;
    public TMP_Text endLabel, endScore;
    public Image[] endTicks;                  // one per question (extra ones are hidden)
    public Sprite tickOn, tickOff;

    [Header("Events")]
    public UnityEvent onPassed;               // after the final check, e.g. DoorGate.Open
    public UnityEvent<int> onRoundPassed;     // level number 1..3

    static readonly Color Normal = new Color32(0xF3, 0xEE, 0xDD, 0xFF), Right = new Color32(0xB5, 0xDC, 0x8F, 0xFF), Wrong = new Color32(0xF0, 0xB4, 0x9A, 0xFF);

    Round round;                              // the check being taken (null = none open)
    int index, firstTry;
    bool[] first;
    bool missed, waiting, showingResult, passed;
    string lockedFor;

    public bool Passed => passed;
    public Round Current => round;
    bool Sage => normalSprite != null;

    void Awake()
    {
        for (int i = 0; i < answerButtons.Length; i++)
        {
            int k = i;
            if (answerButtons[i]) answerButtons[i].onClick.AddListener(() => Answer(k));
        }
    }

    void OnEnable() { round = null; lockedFor = null; showingResult = false; waiting = false; }

    // which check the player should take now (null = finish the level's tasks first, or everything is done)
    Round Due()
    {
        var tr = TaskTracker.Instance;
        if (!tr || rounds == null) return null;
        var t = tr.CurrentTask;
        if (t == null) return null;
        foreach (var r in rounds) if (r.taskId == t.id) return r;
        return null;
    }

    void Update()
    {
        if (showingResult || waiting) return;
        var due = Due();
        if (due != null && round != due) { Open(due); return; }
        if (due == null && round == null) Locked();
    }

    public void Open(Round r)
    {
        round = r; index = 0; firstTry = 0; lockedFor = null;
        first = new bool[r.questions.Length];
        if (endBoard) endBoard.SetActive(false);
        if (hintRow) hintRow.SetActive(true);
        if (badge) badge.SetActive(true);
        Show();
    }

    // the board before the next check is open
    void Locked()
    {
        var tr = TaskTracker.Instance;
        string key = tr ? (tr.AllDone ? "done" : tr.CurrentLevel + ":" + tr.LevelTasks(tr.CurrentLevel).FindAll(x => !x.done).Count) : "none";
        if (key == lockedFor) return;
        lockedFor = key;
        Tags(false, false);
        if (endBoard) endBoard.SetActive(false);
        if (hintRow) hintRow.SetActive(true);
        if (badge) badge.SetActive(false);
        foreach (var b in answerButtons) if (b) b.gameObject.SetActive(false);
        if (!tr) return;
        if (tr.AllDone)
        {
            if (questionText) questionText.text = "Wing A complete!";
            if (feedbackText) feedbackText.text = "You can now visit the other wings.";
            return;
        }
        int lvl = tr.CurrentLevel;
        int left = tr.LevelTasks(lvl).FindAll(x => !x.done && !IsQuiz(x.id)).Count;
        if (questionText) questionText.text = "Level " + (lvl + 1) + " check";
        if (feedbackText) feedbackText.text = "Finish the Level " + (lvl + 1) + " tasks first (" + left + " left), then come back here.";
    }

    public bool IsQuiz(string id) { if (rounds != null) foreach (var r in rounds) if (r.taskId == id) return true; return false; }

    void Tags(bool right, bool hint)
    {
        if (rightTag) rightTag.SetActive(right);
        if (hintTag) hintTag.SetActive(hint);
    }

    void Show()
    {
        waiting = false; missed = false;
        var q = round.questions[index];
        if (questionText) questionText.text = q.question;
        if (feedbackText) feedbackText.text = "";
        if (progressText) progressText.text = Sage ? $"{index + 1} / {round.questions.Length}" : $"Question {index + 1} of {round.questions.Length}";
        Tags(false, false);
        for (int i = 0; i < answerButtons.Length; i++)
        {
            var b = answerButtons[i];
            if (!b) continue;
            bool used = i < q.answers.Length && !string.IsNullOrEmpty(q.answers[i]);
            b.gameObject.SetActive(used);
            if (!used) continue;
            var label = b.GetComponentInChildren<TMP_Text>();
            if (label) label.text = Sage ? "ABC"[i] + ". " + q.answers[i] : q.answers[i];
            b.interactable = true;
            Look(b, normalSprite, Normal);
        }
    }

    void Answer(int i)
    {
        if (round == null || waiting || showingResult || !answerButtons[i] || !answerButtons[i].interactable) return;
        var q = round.questions[index];
        bool right = i == q.correctIndex;
        Look(answerButtons[i], right ? correctSprite : wrongSprite, right ? Right : Wrong);
        Play(right ? correctClip : wrongClip);
        if (right) WingAFeedback.Right(); else WingAFeedback.Wrong();
        if (hintTag) hintTag.SetActive(!right);
        if (!right)
        {
            missed = true;
            answerButtons[i].interactable = false;
            if (feedbackText) feedbackText.text = string.IsNullOrEmpty(q.hint) ? "Not quite. Try another answer." : q.hint;
            return;
        }
        if (!missed) { firstTry++; first[index] = true; }
        if (feedbackText) feedbackText.text = rightTag ? "" : "Correct!";
        if (rightTag) rightTag.SetActive(true);
        foreach (var b in answerButtons) if (b) b.interactable = false;
        StartCoroutine(Next());
    }

    // With pictures, an answer changes its whole picture, and a picked answer no longer reacts to the pointer (as in Wing C).
    void Look(Button b, Sprite s, Color c)
    {
        var img = b.targetGraphic as Image;
        if (!img) return;
        if (!Sage) { img.color = c; return; }
        img.color = Color.white; img.sprite = s; img.overrideSprite = null;
        var label = b.GetComponentInChildren<TMP_Text>();
        if (label) label.margin = new Vector4(s == correctSprite || s == wrongSprite ? 62f : 0f, 0f, 0f, 0f);   // room for the tick or cross
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = s == normalSprite
            ? new SpriteState { highlightedSprite = hoverSprite, pressedSprite = pressedSprite }
            : new SpriteState { highlightedSprite = s, pressedSprite = s, selectedSprite = s, disabledSprite = s };
    }

    IEnumerator Next()
    {
        waiting = true;
        yield return new WaitForSeconds(nextDelay);
        if (++index < round.questions.Length) { Show(); yield break; }

        // the check is finished
        showingResult = true; waiting = false;
        var done = round; done.score = firstTry;
        Tags(false, false);
        foreach (var b in answerButtons) if (b) b.gameObject.SetActive(false);
        if (badge) badge.SetActive(false);
        if (questionText) questionText.text = done.endTitle;
        if (endBoard)
        {
            if (hintRow) hintRow.SetActive(false);
            endBoard.SetActive(true);
            if (endLabel) endLabel.text = done.endText;
            if (endScore) endScore.text = $"{firstTry} / {done.questions.Length}";
            for (int i = 0; i < endTicks.Length; i++)
            {
                if (!endTicks[i]) continue;
                endTicks[i].gameObject.SetActive(i < done.questions.Length);
                if (i < done.questions.Length) endTicks[i].sprite = first[i] ? tickOn : tickOff;
            }
        }
        else if (feedbackText) feedbackText.text = done.endText + $"\nRight on the first try: {firstTry} of {done.questions.Length}";
        Play(passClip ? passClip : correctClip);

        bool final = rounds[rounds.Length - 1] == done;
        int number = System.Array.IndexOf(rounds, done) + 1;
        var tr = TaskTracker.Instance;
        if (tr) tr.Complete(done.taskId);
        onRoundPassed.Invoke(number);
        if (final)
        {
            passed = true;
            onPassed.Invoke();
            int total = 0; foreach (var r in rounds) total += Mathf.Max(0, r.score);
            if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.CompleteWing("A", total);   // tells the hub map that Wing A is finished
            yield break;                       // the final result stays on the board
        }
        yield return new WaitForSeconds(resultSeconds);
        round = null; lockedFor = null; showingResult = false;
    }

    void Play(AudioClip c) { if (sfx && c) sfx.PlayOneShot(c); }
}
