using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// The final check. Adapted from Wing A's QuizManager. Changed: a wrong answer gives a hint that points back
// to what the player saw in the tank, and the same question can be tried again until it is right.
// ini papan quiz, dipake 2 kali di wing C
public class NurseryQuiz : MonoBehaviour
{
    // satu soal: pertanyaan, 3 jawaban, yang bener nomor berapa, sama hint
    [System.Serializable]
    public class Question { [TextArea] public string text; public string[] answers = new string[3]; public int correctIndex; [TextArea] public string hint; }

    public Question[] questions;
    public TMP_Text questionText, feedbackText, progressText;
    public Button[] answerButtons;
    public Color normalColor = new Color32(0xF3, 0xEE, 0xDD, 0xFF), rightColor = new Color32(0xB5, 0xDC, 0x8F, 0xFF), wrongColor = new Color32(0xF0, 0xB4, 0x9A, 0xFF);
    [Header("Sage Greenhouse look")]
    public Sprite normalSprite, hoverSprite, pressedSprite, rightSprite, wrongSprite;
    public GameObject hintTag, badge;
    public TMP_Text endLabel;
    public GameObject rightTag, hintRow, endBoard;       // "Correct!" with a tick, the row with the hint, and the result at the end
    public Image[] endTicks;                             // one for each question: right on the first try or not
    public Sprite tickOn, tickOff;
    public TMP_Text endScore;
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip;
    public UnityEvent onPassed;
    public string endTitle = "Part 1 complete!", endText = "Look at the tank. Your sunflower is blooming.";

    int index, firstTry;
    bool[] first;
    bool missed, waiting;

    // buat nyambungin tombol A B C
    void Awake() { for (int i = 0; i < answerButtons.Length; i++) { int n = i; answerButtons[i].onClick.AddListener(() => Answer(n)); } }
    // buat buka quiz dari soal pertama
    public void Open() { gameObject.SetActive(true); index = 0; firstTry = 0; first = new bool[questions.Length]; if (endBoard) endBoard.SetActive(false); if (hintRow) hintRow.SetActive(true); Show(); }

    // buat nampilin soal sekarang
    void Show()
    {
        waiting = false; missed = false;
        var q = questions[index];
        questionText.text = q.text; feedbackText.text = "";
        progressText.text = normalSprite ? $"{index + 1} / {questions.Length}" : $"Question {index + 1} of {questions.Length}";
        if (hintTag) hintTag.SetActive(false);
        if (rightTag) rightTag.SetActive(false);
        if (endLabel) endLabel.text = "";
        for (int i = 0; i < answerButtons.Length; i++) { answerButtons[i].GetComponentInChildren<TMP_Text>().text = normalSprite ? "ABC"[i] + ". " + q.answers[i] : q.answers[i]; answerButtons[i].interactable = true; Look(answerButtons[i], normalSprite, normalColor); }
    }

    // jalan pas jawaban dipencet, salah dapet hint, bener lanjut
    public void Answer(int i)
    {
        if (waiting || !answerButtons[i].interactable) return;
        var q = questions[index]; bool right = i == q.correctIndex;
        Look(answerButtons[i], right ? rightSprite : wrongSprite, right ? rightColor : wrongColor);
        if (sfx) sfx.PlayOneShot(right ? rightClip : wrongClip);
        if (hintTag) hintTag.SetActive(!right);
        if (!right) { missed = true; answerButtons[i].interactable = false; feedbackText.text = q.hint; return; }
        if (!missed) { firstTry++; first[index] = true; }
        feedbackText.text = rightTag ? "" : "Correct!";
        if (rightTag) rightTag.SetActive(true);
        StartCoroutine(Next());
    }

    // With sprites, an answer changes its whole picture. A picked answer no longer reacts to the pointer.
    // buat ganti tampilan tombol: biasa, bener, salah
    void Look(Button b, Sprite s, Color c)
    {
        if (!normalSprite) { b.image.color = c; return; }
        b.image.color = Color.white; b.image.sprite = s;
        b.GetComponentInChildren<TMP_Text>().margin = new Vector4(s == rightSprite || s == wrongSprite ? 62f : 0f, 0f, 0f, 0f);      // room for the tick or cross
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = s == normalSprite ? new SpriteState { highlightedSprite = hoverSprite, pressedSprite = pressedSprite } : new SpriteState { highlightedSprite = s, pressedSprite = s, selectedSprite = s, disabledSprite = s };
        b.image.overrideSprite = null;
    }

    // lanjut soal berikutnya, kalo abis nampilin skor
    IEnumerator Next()
    {
        waiting = true;
        yield return new WaitForSeconds(1.4f);
        if (++index < questions.Length) { Show(); yield break; }
        if (hintTag) { hintTag.SetActive(false); badge.SetActive(false); feedbackText.text = ""; }
        questionText.text = endTitle;
        if (endBoard)
        {
            hintRow.SetActive(false); endBoard.SetActive(true); endLabel.text = endText; endScore.text = $"{firstTry} / {questions.Length}";
            for (int i = 0; i < endTicks.Length; i++) endTicks[i].sprite = first[i] ? tickOn : tickOff;
        }
        else if (endLabel) endLabel.text = endText + $"\nRight on the first try: {firstTry} of {questions.Length}";
        else { progressText.text = $"Right on the first try: {firstTry} of {questions.Length}"; feedbackText.text = endText; }
        foreach (var b in answerButtons) b.gameObject.SetActive(false);
        onPassed.Invoke();
    }
}
