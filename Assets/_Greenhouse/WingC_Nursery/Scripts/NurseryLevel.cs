using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Level 3, "Seed & Growth Nursery": connects the stations. Each station calls one method here when the player does something;
// this script decides if it is the right moment, says why something is wrong, and moves the plant on.
public class NurseryLevel : MonoBehaviour
{
    [System.Serializable]
    public class Soil { public string kind; public XRSimpleInteractable box; public string answerLine; }

    public NurseryTracker tracker;
    public NurseryTank tank;
    public NurseryQuiz quiz, quiz2;         // one at the end of each part
    public NurseryMarker marker;
    public NurseryFinale finale;
    public XRSimpleInteractable startSign, quizSign, quizSign2;
    public Soil[] soils;
    public Transform seedDish;              // the chosen seed waits here
    public XRSocketInteractor seedLift;
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip, clickClip;

    const float LowStep = 0.2f;
    bool started, lifting;
    float nextReminder, usualStep;
    CharacterController body;

    void Awake()
    {
        startSign.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Begin(); });
        quizSign.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); OpenQuiz(); });
        foreach (var s in soils) { var soil = s; soil.box.selectEntered.AddListener(a => ChooseSoil(soil, a.interactorObject)); }
        seedLift.selectEntered.AddListener(OnSeedInLift);
        quiz.onPassed.AddListener(QuizPassed);
        quiz.gameObject.SetActive(false);
        quizSign2.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); OpenQuiz2(); });
        quiz2.onPassed.AddListener(Quiz2Passed);
        quiz2.gameObject.SetActive(false);

        NurseryDrawer.SetUp(this);
        foreach (var pot in transform.parent.GetComponentsInChildren<NameTag>(true)) NurserySolid.Add(pot.gameObject, new Vector4(0f, 0.14f, 0f, 0.11f));
        foreach (var tool in transform.parent.GetComponentsInChildren<NurseryTool>(true)) NurserySolid.Add(tool.gameObject, tool.solid);
    }

    void Start()
    {
        // things in the player's hand should never push the player around
        body = FindFirstObjectByType<CharacterController>();
        if (body) usualStep = body.stepOffset;
        if (body) foreach (var g in transform.parent.GetComponentsInChildren<XRGrabInteractable>(true)) foreach (var c in g.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(c, body);
    }

    // The player's normal step is half a metre, high enough to climb the open drawers like stairs. Inside this wing the step is lower.
    void Update()
    {
        if (!body) return;
        var p = transform.parent.InverseTransformPoint(body.transform.position);
        float step = NurseryEntrance.HasHub || Mathf.Abs(p.x) < 7f && Mathf.Abs(p.z) < 12f ? Mathf.Min(LowStep, usualStep) : usualStep;
        if (body.stepOffset != step) body.stepOffset = step;
    }
    void OnDisable() { if (body) body.stepOffset = usualStep; }

    public bool Planting => lifting;
    public bool IsNow(string task) => tracker.Current == task;

    // Something was used too early (or too late): say what to do now, but not over and over.
    public void NotYet()
    {
        if (Time.time < nextReminder) return;
        nextReminder = Time.time + 5f;
        if (tracker.Current != "") NurseryVoice.Remind();
    }
    public void WaterNotNow() { if (!tracker.IsDone("water")) NotYet(); }

    // 1 welcome
    // The first task starts at once, while the welcome is still being told.
    public void Begin() { if (started) return; started = true; if (sfx) sfx.PlayOneShot(clickClip); tracker.Complete("welcome"); NurseryVoice.Say("Welcome"); }

    // 2 seed
    public void SeedTaken(NurserySeed seed)
    {
        if (!IsNow("seed")) { if (!tracker.IsDone("seed")) NotYet(); return; }
        if (seed.kind != "Sunflower") { Wrong("Wrong_" + seed.kind, seed.LastHand); return; }
        Right(seed.LastHand);
        seed.home.position = seedDish.position + Vector3.down * 0.015f;      // small seed, so a little lower; let go, and it flies to the dish on the soils table
        tracker.Complete("seed");
        NurseryVoice.Say("Right_Seed");
    }

    // 3 soil
    void ChooseSoil(Soil soil, IXRInteractor hand)
    {
        if (!IsNow("soil")) { NotYet(); return; }
        if (soil.kind != "Potting mix") { Wrong(soil.answerLine, hand); return; }
        Right(hand);
        tank.FillSoil();
        tracker.Complete("soil");
        NurseryVoice.Say(soil.answerLine);
    }

    // 4 plant
    void OnSeedInLift(SelectEnterEventArgs args)
    {
        var seed = args.interactableObject.transform.GetComponent<NurserySeed>();
        if (!seed || lifting) return;
        lifting = true;
        StartCoroutine(Plant(seed));
    }
    IEnumerator Plant(NurserySeed seed)
    {
        yield return new WaitForSeconds(0.4f);
        bool good = IsNow("plant") && seed.kind == "Sunflower";
        var grab = seed.GetComponent<XRGrabInteractable>();
        seedLift.socketActive = false;
        if (seedLift.IsSelecting((IXRSelectInteractable)grab)) seedLift.interactionManager.SelectExit((IXRSelectInteractor)seedLift, (IXRSelectInteractable)grab);
        if (!good)
        {
            NotYet(); seed.GetComponent<ReturnHome>().GoHomeSoon();
            yield return new WaitForSeconds(1.2f);
            seedLift.socketActive = true; lifting = false; yield break;
        }
        Right(seed.LastHand);
        seed.GetComponent<ReturnHome>().StopAllCoroutines();
        seed.GetComponent<ReturnHome>().enabled = false; grab.enabled = false;
        yield return tank.LiftSeed(seed.transform);
        tracker.Complete("plant");
        NurseryVoice.Say("Right_Plant", "Intro_Water");
    }

    // 5 water
    public void WaterRight() { if (!IsNow("water")) return; Right(null); tracker.Complete("water"); tank.Grow(0, 0.34f); NurseryVoice.Say("Right_Water", "Intro_Lamp"); }

    // 6 light
    public bool LampAllowed() { if (IsNow("lamp")) return true; NotYet(); return false; }
    public void LampOn() { Right(null); tracker.Complete("lamp"); tank.Grow(1, 0.62f); NurseryVoice.Say("Right_Lamp"); }

    // 7 order, and the orders on the cart in part 2
    public void PotsDone(string task) { if (task == "order") OrderDone(); else TaskDone(task, "Right_Delivery"); }
    public void OrderDone() { tracker.Complete("order"); tank.Grow(2, 0.85f); NurseryVoice.Say("Right_Order"); }

    // 8 quiz: the end of part 1
    public bool QuizIsOpen => quiz.gameObject.activeSelf || quiz2.gameObject.activeSelf;
    public void OpenQuiz() { if (!IsNow("quiz")) { if (!tracker.IsDone("quiz")) NotYet(); return; } if (!quiz.gameObject.activeSelf) { if (sfx) sfx.PlayOneShot(clickClip); quiz.Open(); } }
    void QuizPassed()
    {
        tracker.Complete("quiz");
        tank.Grow(3, 1.01f);
        finale.PetalShower(5f);
        NurseryVoice.Say("Right_Quiz", "Intro_Climate");
        StartCoroutine(Close(quiz));
    }
    static IEnumerator Close(NurseryQuiz q) { yield return new WaitForSeconds(6f); q.gameObject.SetActive(false); }

    // 9 to 12: part 2, the back of the nursery. Every station has its own script and calls this when it is done.
    public void TaskDone(string task, params string[] lines) { if (!IsNow(task)) return; tracker.Complete(task); NurseryVoice.Say(lines); }

    // 13 the last quiz and the ending
    public void OpenQuiz2() { if (!IsNow("quiz2")) { if (!tracker.IsDone("quiz2")) NotYet(); return; } if (!quiz2.gameObject.activeSelf) { if (sfx) sfx.PlayOneShot(clickClip); quiz2.Open(); } }
    void Quiz2Passed()
    {
        tracker.Complete("quiz2");
        finale.Play();
        StartCoroutine(Close(quiz2));
        NurseryVoice.Say("Finale");
        GreenhouseProgress.Complete("C");            // tells the hub map that this wing is finished
    }

    public void Right(IXRInteractor hand) { if (sfx) sfx.PlayOneShot(rightClip); if (hand != null) Haptics.Success(hand); }
    public void Wrong(string line, IXRInteractor hand) { if (sfx) sfx.PlayOneShot(wrongClip); if (hand != null) Haptics.Fail(hand); NurseryVoice.Say(line); }
}
