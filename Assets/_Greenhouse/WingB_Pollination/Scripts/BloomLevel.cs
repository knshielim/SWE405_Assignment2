using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Runs Wing B as a guided level, the same way as Wing C's NurseryLevel: a Start sign, one task at a time,
// a quiz in the middle, a final quiz and an ending. The stations ask Allows(...) before they accept something.
// Built by Bloom Lab > 1d. Without this object in the scene, the stations work on their own as before.
public class BloomLevel : MonoBehaviour
{
    public static BloomLevel Instance { get; private set; }

    public BloomTracker tracker;
    public BloomQuiz firstQuiz, quiz;           // after the flower parts, and at the end
    public BloomHud hud;
    public XRSimpleInteractable startSign, firstQuizSign, quizSign;

    [Header("Sound")]
    public AudioSource sfx;
    public AudioSource ambience;
    public AudioClip clickClip, celebrateClip;
    public float ambienceVolume = 0.22f;

    [Header("Ending")]
    public ParticleSystem petals;
    public Light sunsetGlow;
    public float glowIntensity = 9f;

    float nextReminder;

    void Awake()
    {
        Instance = this;
        startSign.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Begin(); });
        quizSign.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); OpenQuiz(quiz, BloomTracker.QuizId); });
        firstQuizSign.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); OpenQuiz(firstQuiz, BloomTracker.FirstQuizId); });
        firstQuiz.onPassed.AddListener(FirstQuizPassed);
        firstQuiz.gameObject.SetActive(false);
        quiz.onPassed.AddListener(Finish);
        quiz.gameObject.SetActive(false);
        sunsetGlow.enabled = false;
        ambience.volume = 0f;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        // Things in the player's hand should never push the player around
        var body = FindFirstObjectByType<CharacterController>();
        if (!body) return;
        foreach (var part in FindObjectsByType<FlowerPart>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Ignore(part, body);
        foreach (var bee in FindObjectsByType<PollenCarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Ignore(bee, body);
        foreach (var tag in tracker.GetComponentsInChildren<NameTag>(true)) Ignore(tag, body);
    }

    static void Ignore(Component thing, Collider body)
    {
        foreach (var c in thing.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(c, body);
    }

    void Update()
    {
        float want = hud.Here ? ambienceVolume : 0f;
        if (Mathf.Approximately(ambience.volume, want)) return;
        ambience.volume = Mathf.MoveTowards(ambience.volume, want, Time.deltaTime * 0.3f);
        if (ambience.volume > 0f && !ambience.isPlaying) ambience.Play();
        if (ambience.volume <= 0f) ambience.Stop();
    }

    // True when this task is the one to do now, or was done already.
    public static bool Allows(string task) => !Instance || Instance.tracker.IsNow(task) || Instance.tracker.IsDone(task);

    // Something was used too early: the current task lights up and is read out again, but not over and over.
    public static void NotYet()
    {
        if (!Instance || Time.time < Instance.nextReminder) return;
        Instance.nextReminder = Time.time + 5f;
        if (Instance.tracker.Current != "") BloomVoice.Remind();
    }

    void Begin()
    {
        if (!tracker.IsNow(BloomTracker.WelcomeId)) return;
        Click();
        tracker.Complete(BloomTracker.WelcomeId);
        BloomVoice.Say("Welcome");
    }

    // A quiz sign only works when every task before it is done, so nobody can pass the final quiz and leave early.
    void OpenQuiz(BloomQuiz board, string task)
    {
        if (tracker.IsDone(task) || board.gameObject.activeSelf) return;
        if (!tracker.IsNow(task)) { NotYet(); return; }
        Click();
        board.gameObject.SetActive(true);
    }

    void FirstQuizPassed()
    {
        tracker.Complete(BloomTracker.FirstQuizId);
        if (sfx && celebrateClip) sfx.PlayOneShot(celebrateClip);
        BloomVoice.Say("Right_Quiz");
        StartCoroutine(SmallParty());
    }

    // A few petals after the first quiz, then its board closes.
    IEnumerator SmallParty()
    {
        petals.Play();
        yield return new WaitForSeconds(5f);
        petals.Stop();
        yield return new WaitForSeconds(1f);
        firstQuiz.gameObject.SetActive(false);
    }

    void Click() { if (sfx && clickClip) sfx.PlayOneShot(clickClip); }

    void Finish()
    {
        tracker.Complete(BloomTracker.QuizId);
        if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.CompleteWing("B", quiz.Score);
        if (sfx && celebrateClip) sfx.PlayOneShot(celebrateClip);
        BloomVoice.Say("Finale");
        StartCoroutine(Ending());
    }

    // Petals fall and the wing gets a warm evening glow, then the quiz board closes.
    IEnumerator Ending()
    {
        petals.Play();
        sunsetGlow.enabled = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3f) { sunsetGlow.intensity = glowIntensity * t; yield return null; }
        yield return new WaitForSeconds(3f);
        quiz.gameObject.SetActive(false);
    }
}
