using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Wing A quiz: one question at a time, 3 answer buttons pressed with the controller ray.
// Right answer -> green + correct sound; wrong -> red, the right one turns green + wrong sound.
// At the end: score >= Pass Mark -> pass sound, On Passed (opens the door to Wing B).
// Otherwise it shows the score and restarts after a few seconds.
public class QuizManager : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        [TextArea(2, 4)] public string question;
        public string[] answers = new string[3];
        public int correctIndex;      // 0, 1 or 2
    }

    public Question[] questions =
    {
        new Question { question = "Which gas do plants take in for photosynthesis?",
                       answers = new[] { "Oxygen", "Carbon dioxide", "Nitrogen" }, correctIndex = 1 },
        new Question { question = "Where in the cell does photosynthesis happen?",
                       answers = new[] { "Chloroplast", "Nucleus", "Vacuole" }, correctIndex = 0 },
        new Question { question = "What does chlorophyll absorb to power photosynthesis?",
                       answers = new[] { "Heat from the soil", "Water from the roots", "Light energy" }, correctIndex = 2 },
        new Question { question = "Which sugar is made during photosynthesis?",
                       answers = new[] { "Glucose", "Starch", "Sucrose" }, correctIndex = 0 },
        new Question { question = "In the experiment, what happened when the lamp moved closer?",
                       answers = new[] { "Fewer bubbles", "More oxygen bubbles", "No change" }, correctIndex = 1 },
    };

    [Header("Board")]
    public TMP_Text questionText;
    public TMP_Text progressText;
    public TMP_Text feedbackText;
    public Button[] answerButtons = new Button[3];

    [Header("Rules")]
    public int passMark = 4;
    public float nextDelay = 1.5f;
    public float restartDelay = 3f;

    [Header("Sound")]
    public AudioSource sfx;
    public AudioClip correctClip, wrongClip, passClip, failClip;

    [Header("Events")]
    public UnityEvent onPassed;               // e.g. DoorGate.Open

    static readonly Color Normal = Color.white;
    static readonly Color Right = new Color32(0x97, 0xC4, 0x59, 0xFF);
    static readonly Color Wrong = new Color32(0xF0, 0x95, 0x95, 0xFF);

    int index, score;
    bool waiting, passed;

    void Awake()
    {
        for (int i = 0; i < answerButtons.Length; i++)
        {
            int k = i;
            if (answerButtons[i]) answerButtons[i].onClick.AddListener(() => Answer(k));
        }
    }

    void OnEnable() { if (!passed) Begin(); }

    public void Begin()
    {
        index = 0; score = 0; waiting = false;
        if (feedbackText) feedbackText.text = "";
        Show();
    }

    void Show()
    {
        var q = questions[index];
        if (progressText) progressText.text = $"Question {index + 1} of {questions.Length}";
        if (questionText) questionText.text = q.question;
        for (int i = 0; i < answerButtons.Length; i++)
        {
            var b = answerButtons[i];
            if (!b) continue;
            bool used = i < q.answers.Length && !string.IsNullOrEmpty(q.answers[i]);
            b.gameObject.SetActive(used);
            if (!used) continue;
            var label = b.GetComponentInChildren<TMP_Text>();
            if (label) label.text = q.answers[i];
            Tint(b, Normal);
            b.interactable = true;
        }
    }

    void Answer(int choice)
    {
        if (waiting || passed) return;
        waiting = true;
        var q = questions[index];
        bool right = choice == q.correctIndex;
        if (right) score++;

        foreach (var b in answerButtons) if (b) b.interactable = false;
        Tint(answerButtons[choice], right ? Right : Wrong);
        if (!right && q.correctIndex < answerButtons.Length) Tint(answerButtons[q.correctIndex], Right);

        if (feedbackText) feedbackText.text = right ? "Correct!" : $"Not quite. The answer is: {q.answers[q.correctIndex]}";
        Play(right ? correctClip : wrongClip);
        StartCoroutine(Next());
    }

    IEnumerator Next()
    {
        yield return new WaitForSeconds(nextDelay);
        index++;
        if (index < questions.Length) { waiting = false; if (feedbackText) feedbackText.text = ""; Show(); yield break; }

        // Finished
        foreach (var b in answerButtons) if (b) b.gameObject.SetActive(false);
        if (progressText) progressText.text = $"Score: {score} / {questions.Length}";
        if (score >= passMark)
        {
            passed = true;
            if (questionText) questionText.text = "Well done, you passed!";
            if (feedbackText) feedbackText.text = "The door to Wing B is now open.";
            Play(passClip);
            onPassed.Invoke();
        }
        else
        {
            if (questionText) questionText.text = "So close! Let's try again.";
            if (feedbackText) feedbackText.text = $"You need {passMark} correct to pass.";
            Play(failClip ? failClip : wrongClip);
            yield return new WaitForSeconds(restartDelay);
            Begin();
        }
    }

    void Tint(Button b, Color c)
    {
        if (!b) return;
        var img = b.targetGraphic as Image;
        if (img) img.color = c;
    }

    void Play(AudioClip c) { if (sfx && c) sfx.PlayOneShot(c); }
}
