using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// World-space quiz board (Canvas with Tracked Device Graphic Raycaster). 3 answer buttons.
// Passing unlocks the next level (e.g. opens the door to the next wing).
public class QuizManager : MonoBehaviour
{
    [System.Serializable] public class Question
    {
        [TextArea] public string text;
        public string[] answers = new string[3];
        public int correctIndex;
    }

    public Question[] questions =
    {
        new Question{ text="Which gas do plants take in for photosynthesis?", answers=new[]{"Oxygen","Carbon dioxide","Nitrogen"}, correctIndex=1 },
        new Question{ text="Where in the cell does photosynthesis happen?", answers=new[]{"Nucleus","Vacuole","Chloroplast"}, correctIndex=2 },
        new Question{ text="Which leaf layer has the most chloroplasts?", answers=new[]{"Palisade layer","Cuticle","Lower epidermis"}, correctIndex=0 },
        new Question{ text="What happened to the bubbles when the lamp moved closer?", answers=new[]{"They slowed down","They sped up","They stopped"}, correctIndex=1 },
        new Question{ text="What does a plant make that it uses for energy?", answers=new[]{"Glucose","Water","Carbon dioxide"}, correctIndex=0 },
    };

    public TMP_Text questionText, feedbackText, progressText;
    public Button[] answerButtons;          // 3 buttons
    public int passMark = 4;
    public AudioSource sfx; public AudioClip correctClip, wrongClip, passClip;
    public UnityEvent onPassed;

    int index, score; bool waiting;

    void OnEnable() { Restart(); }

    public void Restart() { index = 0; score = 0; ShowQuestion(); }

    void ShowQuestion()
    {
        waiting = false;
        feedbackText.text = "";
        var q = questions[index];
        questionText.text = q.text;
        progressText.text = $"Question {index + 1} / {questions.Length}   Score: {score}";
        for (int i = 0; i < answerButtons.Length; i++)
        {
            int captured = i;
            answerButtons[i].GetComponentInChildren<TMP_Text>().text = q.answers[i];
            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() => Answer(captured));
            answerButtons[i].interactable = true;
        }
    }

    void Answer(int i)
    {
        if (waiting) return; waiting = true;
        bool right = i == questions[index].correctIndex;
        if (right) score++;
        feedbackText.text = right ? "<color=#3BA55C>Correct!</color>" : "<color=#D9534F>Not quite – it's " + questions[index].answers[questions[index].correctIndex] + "</color>";
        if (sfx) sfx.PlayOneShot(right ? correctClip : wrongClip);
        foreach (var b in answerButtons) b.interactable = false;
        StartCoroutine(Next());
    }

    IEnumerator Next()
    {
        yield return new WaitForSeconds(1.8f);
        index++;
        if (index < questions.Length) { ShowQuestion(); yield break; }

        bool passed = score >= passMark;
        questionText.text = passed ? "Well done! Wing A complete." : "Try again – you need " + passMark + " correct.";
        progressText.text = $"Final score: {score} / {questions.Length}";
        feedbackText.text = "";
        if (passed) { if (sfx && passClip) sfx.PlayOneShot(passClip); onPassed.Invoke(); }
        else { yield return new WaitForSeconds(3f); Restart(); }
    }
}
