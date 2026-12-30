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

    const float LowStep = 0.2f;
    float nextReminder, usualStep;
    CharacterController body;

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
        BloomFallenPetals.Add(petals, transform.position.y);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        // Things in the player's hand should never push the player around
        body = FindFirstObjectByType<CharacterController>();
        AimHelp();
        if (!body) return;
        usualStep = body.stepOffset;
        foreach (var part in FindObjectsByType<FlowerPart>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Ignore(part, body);
        foreach (var bee in FindObjectsByType<PollenCarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Ignore(bee, body);
        foreach (var tag in tracker.GetComponentsInChildren<NameTag>(true)) Ignore(tag, body);
    }

    // Mouse Mode helps to put things in their place, the same as in Wings A and C.
    void AimHelp()
    {
        foreach (var tag in tracker.GetComponentsInChildren<NameTag>(true)) tag.gameObject.AddComponent<BloomPlaces>();
        foreach (var bee in FindObjectsByType<PollenCarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None)) bee.gameObject.AddComponent<BloomPlaces>();
        var game = FindFirstObjectByType<BloomSeedGame>(FindObjectsInactive.Include);
        if (game) foreach (var s in game.stands) s.seed.gameObject.AddComponent<BloomPlaces>();
    }

    // The player's normal step is half a metre. With that the body bumps into the glass above the door, so near and in this wing
    // the step is lower, the same as in Wing C. Late, because Wing C puts its own value back every frame.
    void LateUpdate()
    {
        if (!body || !hud.steps || !hud.steps.doorway) return;
        var p = hud.steps.doorway.InverseTransformPoint(body.transform.position);
        bool near = Mathf.Abs(p.x) < 7f && p.z > -2.5f && p.z < 23.5f;
        if (near) { if (body.stepOffset > LowStep) { body.stepOffset = LowStep; lowered = true; } }
        else if (lowered) { body.stepOffset = usualStep; lowered = false; }
    }
    bool lowered;
    void OnDisable() { if (body && lowered) { body.stepOffset = usualStep; lowered = false; } }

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
        (board == quiz ? quizSign : firstQuizSign).enabled = false;      // or Mouse Mode aims at the sign instead of the answers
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
        // The "Wing B complete!" screen shows the score of both quizzes together, so this board says so too
        if (quiz.endLabel) quiz.endLabel.text = $"Both quizzes together: {BothQuizzes} of {firstQuiz.questions.Length + quiz.questions.Length}";
        if (sfx && celebrateClip) sfx.PlayOneShot(celebrateClip);
        BloomVoice.Say("Finale");
        StartCoroutine(Ending());
    }

    int BothQuizzes => firstQuiz.Score + quiz.Score;        // the same as in Wing A

    // Petals fall and the wing gets a warm evening glow, then the quiz board closes. Only then the wing is complete: that opens the
    // door and shows "Wing B complete!" in front of the player, where the board and the sign were. Together they cut through each other.
    IEnumerator Ending()
    {
        petals.Play();
        sunsetGlow.enabled = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3f) { sunsetGlow.intensity = glowIntensity * t; yield return null; }
        yield return new WaitForSeconds(2f);
        quiz.gameObject.SetActive(false);
        quizSign.transform.parent.gameObject.SetActive(false);
        if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.CompleteWing("B", BothQuizzes);
    }
}
