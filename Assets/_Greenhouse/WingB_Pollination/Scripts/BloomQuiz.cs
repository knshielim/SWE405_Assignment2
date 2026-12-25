using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// One of Wing B's two quizzes: a world-space Canvas (with a Tracked Device Graphic Raycaster) and 3 answer Buttons,
// answered with the controller's laser + trigger. Works like Wing C's NurseryQuiz: 3 questions, a wrong answer gives a hint
// and the same question can be tried again until it is right. The result shows how many were right on the first try.
// The first quiz is about the flower's parts, the final one about pollination. BloomLevel opens them and decides what comes next.
public class BloomQuiz : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        [TextArea] public string text;
        public string[] answers = new string[3];
        public int correctIndex;
        [TextArea] public string hint;
    }

    // Bloom Lab > 1i puts these in the two quizzes. To change a question, change it here and run 1i again.
    // "=>" makes a fresh set every time. With one shared set, Unity wrote the questions of one quiz over those of the other.
    public static Question[] First => new[]
    {
        new Question {
            text = "Which part of the flower makes the pollen?",
            answers = new[] { "The petal", "The anther", "The ovary" }, correctIndex = 1,
            hint = "Not quite. Think of the part at the top of the stamen." },
        new Question {
            text = "What is the job of the stigma?",
            answers = new[] { "To catch pollen", "To make pollen", "To protect the seeds" }, correctIndex = 0,
            hint = "Not quite. The stigma is sticky. What could stick to it?" },
        new Question {
            text = "Why are many petals so bright?",
            answers = new[] { "To hold up the anthers", "To store water", "To attract pollinators" }, correctIndex = 2,
            hint = "Not quite. Which small visitors does a flower need?" },
    };

    public static Question[] Final => new[]
    {
        new Question {
            text = "Why did the bee visit another flower first?",
            answers = new[] { "To rest its wings", "To look for seeds", "To bring pollen from a different plant" }, correctIndex = 2,
            hint = "Not quite. What was on the bee when it came back to the big flower?" },
        new Question {
            text = "After the pollen landed, what grew down through the style?",
            answers = new[] { "A pollen tube", "A root", "A new petal" }, correctIndex = 0,
            hint = "Not quite. You saw it grow from the stigma down to the ovary." },
        new Question {
            text = "The ovary swelled up at the end. What does it become?",
            answers = new[] { "A leaf", "A fruit", "A new flower" }, correctIndex = 1,
            hint = "Not quite. It got bigger and bigger, with the seeds inside." },
    };

    public Question[] questions = new Question[0];
    public string endTitle = "Level 2 complete!", endText = "Your flower is a fruit. The door is open.";

    public TMP_Text questionText, feedbackText, progressText;
    public Button[] answerButtons;              // 3 buttons, each with a TMP text child

    public AudioSource sfx;
    public AudioClip correctClip, wrongClip;
    public UnityEvent onPassed;

    [Header("Answer looks (set by Bloom Lab > 1d)")]
    public Sprite normalSprite;
    public Sprite hoverSprite, pressedSprite, correctSprite, wrongSprite;

    [Header("Board parts (set by Bloom Lab > 1d)")]
    public GameObject hintTag;
    public GameObject rightTag, badge, hintRow, endBoard;
    public TMP_Text endLabel, endScore;
    public Image[] endTicks;                    // one per question: right on the first try or not
    public Sprite tickOn, tickOff;

    int index, score;
    bool waiting, missed;
    bool[] firstTry;

    void OnEnable()
    {
        index = 0;
        score = 0;
        firstTry = new bool[questions.Length];
        Show(endBoard, false);
        Show(hintRow, true);
        Show(badge, true);
        if (endLabel) endLabel.text = "";
        ShowQuestion();
    }

    void ShowQuestion()
    {
        waiting = missed = false;
        var q = questions[index];
        questionText.text = q.text;
        feedbackText.text = "";
        progressText.text = $"{index + 1} / {questions.Length}";
        Show(hintTag, false);
        Show(rightTag, false);

        for (int b = 0; b < answerButtons.Length; b++)
        {
            int captured = b;
            answerButtons[b].gameObject.SetActive(true);
            answerButtons[b].GetComponentInChildren<TMP_Text>().text = (char)('A' + b) + ". " + q.answers[b];
            answerButtons[b].onClick.RemoveAllListeners();
            answerButtons[b].onClick.AddListener(() => Answer(captured));
            answerButtons[b].interactable = true;
            Look(answerButtons[b], normalSprite);
        }
    }

    void Answer(int button)
    {
        if (waiting || !answerButtons[button].interactable) return;
        var q = questions[index];
        bool right = button == q.correctIndex;
        Look(answerButtons[button], right ? correctSprite : wrongSprite);
        var clip = right ? correctClip : wrongClip;
        if (sfx && clip) sfx.PlayOneShot(clip);
        Show(hintTag, !right);

        if (!right)
        {
            missed = true;
            answerButtons[button].interactable = false;
            feedbackText.text = q.hint;
            return;
        }

        if (!missed) { score++; firstTry[index] = true; }
        Show(rightTag, true);
        feedbackText.text = rightTag ? "" : "Correct!";
        waiting = true;
        StartCoroutine(Next());
    }

    // An answer changes its whole picture. A picked answer no longer reacts to the pointer.
    void Look(Button b, Sprite s)
    {
        if (!s) return;
        b.image.sprite = s;
        bool picked = s != normalSprite;
        b.GetComponentInChildren<TMP_Text>().margin = new Vector4(picked ? 62f : 0f, 0f, 0f, 0f);      // room for the tick or cross
        b.spriteState = picked
            ? new SpriteState { highlightedSprite = s, pressedSprite = s, selectedSprite = s, disabledSprite = s }
            : new SpriteState { highlightedSprite = hoverSprite, pressedSprite = pressedSprite };
        b.image.overrideSprite = null;
    }

    static void Show(GameObject part, bool on) { if (part) part.SetActive(on); }

    IEnumerator Next()
    {
        yield return new WaitForSeconds(1.4f);
        index++;
        if (index < questions.Length) { ShowQuestion(); yield break; }
        ShowResult();
        onPassed.Invoke();
    }

    void ShowResult()
    {
        string total = $"{score} / {questions.Length}";
        questionText.text = endTitle;
        progressText.text = total;
        foreach (var b in answerButtons) b.gameObject.SetActive(false);
        Show(hintTag, false);
        Show(rightTag, false);
        Show(badge, !endBoard);
        feedbackText.text = endBoard ? "" : endText;
        if (!endBoard) return;

        Show(hintRow, false);
        endBoard.SetActive(true);
        endLabel.text = endText;
        endScore.text = total;
        for (int i = 0; i < endTicks.Length; i++) endTicks[i].sprite = firstTry[i] ? tickOn : tickOff;
    }

    public int Score => score;                  // right on the first try
}
