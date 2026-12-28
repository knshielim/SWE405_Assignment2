using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// The control desk of the sun vs shade bench: first the learner guesses which bed will grow taller,
// then they slide the handle from day 1 to day 7 (and back again) and compare the plants and their heights.
// The red button plays the whole week by itself.
public class SunShadeControls : MonoBehaviour
{
    public SunShadeTimelapse bench;
    public VoiceHints hint;                       // "press the red button": only after the guess

    [Header("Guess")]
    public Button shadeButton;
    public Button lightButton;
    public Sprite normal, chosen;
    public TMP_Text question;
    [TextArea] public string askText = "Which bed will grow taller?";

    [Header("Days")]
    public XRGrabInteractable handle;
    public Transform firstDay, lastDay;
    public TMP_Text shadeHeight, lightHeight;
    public float smallCm = 6f, tallCm = 18f;

    [Header("Sound")]
    public AudioSource sfx;
    public AudioClip pressClip, rightClip, wrongClip;

    public bool Guessed { get; private set; }
    bool guessLight, told;

    void Start()
    {
        if (hint) hint.enabled = false;
        handle.enabled = false;
        question.text = askText;
        shadeButton.onClick.AddListener(() => Guess(false));
        lightButton.onClick.AddListener(() => Guess(true));
        bench.Say("First make a guess on the desk below.");
        Heights();
    }

    public void Guess(bool light)
    {
        if (told) return;                          // the answer is known now
        Guessed = true; guessLight = light;
        shadeButton.image.sprite = light ? normal : chosen;
        lightButton.image.sprite = light ? chosen : normal;
        question.text = "Your guess: the bed in the " + (light ? "light" : "shade") + ". Now slide the days!";
        if (sfx && pressClip) sfx.PlayOneShot(pressClip);
        handle.enabled = true;
        if (hint) hint.enabled = true;
        if (bench.Progress <= 0f) bench.Say("Slide the handle from day 1 to day 7,\nor press the red button.");
    }

    // the red button or the handle was used before a guess
    public void AskFirst()
    {
        if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
        question.text = "Make a guess first: " + char.ToLower(askText[0]) + askText.Substring(1);
    }

    void Update()
    {
        var along = lastDay.position - firstDay.position;
        if (bench.Running) handle.transform.position = firstDay.position + along * bench.Progress;
        else if (Guessed && handle.isSelected) bench.SetTime(Mathf.Clamp01(Vector3.Dot(handle.transform.position - firstDay.position, along) / along.sqrMagnitude));
        Heights();

        if (told || !Guessed || bench.Progress < 1f) return;
        told = true;
        question.text = guessLight ? "You were right: the bed in the light!" : "Surprise: the bed in the light grew taller!";
        if (sfx) sfx.PlayOneShot(guessLight ? rightClip : pressClip);
        if (guessLight) WingAFeedback.Right();
    }

    void Heights()
    {
        shadeHeight.text = "Height: " + Mathf.RoundToInt(smallCm) + " cm";
        lightHeight.text = "Height: " + Mathf.RoundToInt(Mathf.Lerp(smallCm, tallCm, Mathf.SmoothStep(0f, 1f, bench.Progress))) + " cm";
    }
}
