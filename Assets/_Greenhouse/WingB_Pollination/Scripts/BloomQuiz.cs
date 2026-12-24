using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Wing B's assessment. World-space Canvas (with a Tracked Device Graphic Raycaster) and 3 answer Buttons,
// answered with the controller's laser + trigger. Pass -> GreenhouseProgress unlocks Wing C.
// The questions follow what the player just did (bee, stigma, pollen tube, fruit) and ask WHY, not only WHAT.
// After every answer an explanation is shown, so a wrong answer still teaches something.
// Answers are shuffled each attempt, so a retry can't be passed by remembering button positions.
public class BloomQuiz : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        [TextArea] public string text;
        public string[] answers = new string[3];
        public int correctIndex;
        [TextArea] public string explanation;
    }

    public Question[] questions =
    {
        new Question {
            text = "The bee brushed against the anthers of the first flower. What did it pick up?",
            answers = new[] { "Pollen", "Nectar", "Seeds" }, correctIndex = 0,
            explanation = "Anthers make pollen. Pollen carries the flower's male cells." },
        new Question {
            text = "Why didn't it work when the bee touched the giant flower's OWN anthers?",
            answers = new[] { "Bees carry pollen to a flower on a different plant", "The anthers were empty", "Bees only land on petals" }, correctIndex = 0,
            explanation = "Carrying pollen to a flower on a different plant is called cross-pollination. It mixes the genes of two plants, so the seeds are stronger and more varied." },
        new Question {
            text = "The bee touched the stigma. What is the stigma's job?",
            answers = new[] { "To make pollen", "To catch pollen", "To protect the seeds" }, correctIndex = 1,
            explanation = "The stigma is the sticky top of the pistil. It traps the pollen that insects bring." },
        new Question {
            text = "After the pollen landed, what grew down through the style?",
            answers = new[] { "A root", "A new petal", "A pollen tube" }, correctIndex = 2,
            explanation = "The pollen tube carries the male cell down the style to an ovule. Joining them is called fertilisation." },
        new Question {
            text = "After fertilisation, which part becomes the SEEDS?",
            answers = new[] { "The anthers", "The ovules", "The petals" }, correctIndex = 1,
            explanation = "Each fertilised ovule grows into a seed. That's why the ovules glowed." },
        new Question {
            text = "Why did the petals fall off after fertilisation?",
            answers = new[] { "Their job of attracting pollinators is done", "The bee damaged them", "They turned into seeds" }, correctIndex = 0,
            explanation = "Petals attract pollinators. Once the flower is fertilised, the plant stops spending energy on them." },
        new Question {
            text = "The ovary swelled up at the end. What does it become?",
            answers = new[] { "A leaf", "A fruit", "A new flower" }, correctIndex = 1,
            explanation = "The ovary grows into a fruit that protects the seeds and helps spread them." },
        new Question {
            text = "If a garden had no bees or other pollinators, what would happen?",
            answers = new[] { "The flowers would grow bigger", "Nothing would change", "Fewer fruits and seeds would form" }, correctIndex = 2,
            explanation = "Without pollination there is no fertilisation, so many plants can't make fruit or seeds." },
    };

    public TMP_Text questionText, feedbackText, progressText;
    public Button[] answerButtons;              // 3 buttons, each with a TMP text child
    public int passMark = 6;
    public float readTime = 5f;                 // seconds to read the explanation before the next question
    public string wingId = "B";

    public AudioSource sfx;
    public AudioClip correctClip, wrongClip, passClip;
    public GameObject passBanner;               // optional "Level 2 complete" banner (hidden at start)
    public UnityEvent onPassed;

    [Header("Answer looks (set by Bloom Lab > 1d)")]
    public Sprite disabledSprite;
    public Sprite correctSprite, wrongSprite;

    int index, score;
    bool waiting, passed;
    int[] order;                                // order[button] = answer index, shuffled per question

    void OnEnable()
    {
        if (passBanner) passBanner.SetActive(passed);
        if (!passed) Restart();
    }

    public void Restart() { index = 0; score = 0; ShowQuestion(); }

    void ShowQuestion()
    {
        waiting = false;
        feedbackText.text = "";
        var q = questions[index];
        questionText.text = q.text;
        progressText.text = $"Question {index + 1} / {questions.Length}    Score: {score}    (pass: {passMark})";

        order = new int[q.answers.Length];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        for (int i = order.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }

        for (int b = 0; b < answerButtons.Length; b++)
        {
            int captured = b;
            answerButtons[b].gameObject.SetActive(b < order.Length);
            if (b >= order.Length) continue;
            answerButtons[b].GetComponentInChildren<TMP_Text>().text = (char)('A' + b) + ". " + q.answers[order[b]];
            SetLockedLook(answerButtons[b], disabledSprite);
            answerButtons[b].onClick.RemoveAllListeners();
            answerButtons[b].onClick.AddListener(() => Answer(captured));
            answerButtons[b].interactable = true;
        }
    }

    void Answer(int button)
    {
        if (waiting) return;
        waiting = true;
        var q = questions[index];
        bool right = order[button] == q.correctIndex;
        if (right) score++;
        string verdict = right
            ? "<color=#2F6B1F><b>Correct!</b></color>"
            : "<color=#B3341F><b>Not quite. The answer is: " + q.answers[q.correctIndex] + "</b></color>";
        feedbackText.text = verdict + "\n" + q.explanation;
        if (sfx) { var clip = right ? correctClip : wrongClip; if (clip) sfx.PlayOneShot(clip); }
        for (int b = 0; b < order.Length && b < answerButtons.Length; b++)
        {
            if (order[b] == q.correctIndex) SetLockedLook(answerButtons[b], correctSprite);
            else if (b == button) SetLockedLook(answerButtons[b], wrongSprite);
        }
        foreach (var b in answerButtons) b.interactable = false;
        StartCoroutine(Next());
    }

    // The picture a button shows while it can't be clicked: grey, green tick or red cross.
    static void SetLockedLook(Button button, Sprite sprite)
    {
        if (!sprite) return;
        var state = button.spriteState;
        state.disabledSprite = sprite;
        button.spriteState = state;
    }

    IEnumerator Next()
    {
        yield return new WaitForSeconds(readTime);
        index++;
        if (index < questions.Length) { ShowQuestion(); yield break; }

        progressText.text = $"Final score: {score} / {questions.Length}";
        feedbackText.text = "";
        foreach (var b in answerButtons) b.gameObject.SetActive(false);

        if (score >= passMark)
        {
            passed = true;
            questionText.text = "Well done! Flower & Pollination wing complete.\nThe doorway is open: choose your next wing in the hub.";
            if (sfx && passClip) sfx.PlayOneShot(passClip);
            if (passBanner) passBanner.SetActive(true);
            BloomTracker.Done(BloomTracker.QuizId);
            if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.CompleteWing(wingId, score);
            onPassed.Invoke();
        }
        else
        {
            questionText.text = $"You got {score}. You need {passMark} to pass.\nLook at the flower again, then try once more!";
            yield return new WaitForSeconds(4f);
            Restart();
        }
    }
}
