using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// The final check. Adapted from Wing A's QuizManager. Changed: a wrong answer gives a hint that points back
// to what the player saw in the tank, and the same question can be tried again until it is right.
public class NurseryQuiz : MonoBehaviour
{
    [System.Serializable]
    public class Question { [TextArea] public string text; public string[] answers = new string[3]; public int correctIndex; [TextArea] public string hint; }

    public Question[] questions;
    public TMP_Text questionText, feedbackText, progressText;
    public Button[] answerButtons;
    public Color normalColor = new Color32(0xF3, 0xEE, 0xDD, 0xFF), rightColor = new Color32(0xB5, 0xDC, 0x8F, 0xFF), wrongColor = new Color32(0xF0, 0xB4, 0x9A, 0xFF);
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip;
    public UnityEvent onPassed;

    int index, firstTry;
    bool missed, waiting;

    void Awake() { for (int i = 0; i < answerButtons.Length; i++) { int n = i; answerButtons[i].onClick.AddListener(() => Answer(n)); } }
    public void Open() { gameObject.SetActive(true); index = 0; firstTry = 0; Show(); }

    void Show()
    {
        waiting = false; missed = false;
        var q = questions[index];
        questionText.text = q.text; feedbackText.text = "";
        progressText.text = $"Question {index + 1} of {questions.Length}";
        for (int i = 0; i < answerButtons.Length; i++) { answerButtons[i].GetComponentInChildren<TMP_Text>().text = q.answers[i]; answerButtons[i].interactable = true; answerButtons[i].image.color = normalColor; }
    }

    public void Answer(int i)
    {
        if (waiting || !answerButtons[i].interactable) return;
        var q = questions[index]; bool right = i == q.correctIndex;
        answerButtons[i].image.color = right ? rightColor : wrongColor;
        if (sfx) sfx.PlayOneShot(right ? rightClip : wrongClip);
        if (!right) { missed = true; answerButtons[i].interactable = false; feedbackText.text = q.hint; return; }
        if (!missed) firstTry++;
        feedbackText.text = "Correct!";
        StartCoroutine(Next());
    }

    IEnumerator Next()
    {
        waiting = true;
        yield return new WaitForSeconds(1.4f);
        if (++index < questions.Length) { Show(); yield break; }
        questionText.text = "Level 3 complete!"; progressText.text = $"Right on the first try: {firstTry} of {questions.Length}"; feedbackText.text = "Look up. Your sunflower is blooming.";
        foreach (var b in answerButtons) b.gameObject.SetActive(false);
        onPassed.Invoke();
    }
}
