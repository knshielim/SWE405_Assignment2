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
    public NurseryQuiz quiz;
    public NurseryFinale finale;
    public XRSimpleInteractable startSign, quizSign;
    public Soil[] soils;
    public Transform seedDish;              // the chosen seed waits here
    public XRSocketInteractor seedLift;
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip, clickClip;

    bool started, lifting;
    float nextReminder;

    void Awake()
    {
        startSign.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Begin(); });
        quizSign.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); OpenQuiz(); });
        foreach (var s in soils) { var soil = s; soil.box.selectEntered.AddListener(a => ChooseSoil(soil, a.interactorObject)); }
        seedLift.selectEntered.AddListener(OnSeedInLift);
        quiz.onPassed.AddListener(QuizPassed);
        quiz.gameObject.SetActive(false);
    }

    void Start()
    {
        // things in the player's hand should never push the player around
        var body = FindFirstObjectByType<CharacterController>();
        if (body) foreach (var g in transform.parent.GetComponentsInChildren<XRGrabInteractable>(true)) foreach (var c in g.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(c, body);
    }

    public bool IsNow(string task) => tracker.Current == task;

    // Something was used too early (or too late): say what to do now, but not over and over.
    public void NotYet()
    {
        if (Time.time < nextReminder) return;
        nextReminder = Time.time + 5f;
        if (tracker.Current != "") NurseryVoice.Say("Next_" + tracker.Current);
    }
    public void WaterNotNow() { if (!tracker.IsDone("water")) NotYet(); }

    // 1 welcome
    public void Begin() { if (started) return; started = true; if (sfx) sfx.PlayOneShot(clickClip); StartCoroutine(Welcome()); }
    IEnumerator Welcome()
    {
        NurseryVoice.Say("Welcome");
        yield return null;
        while (NurseryVoice.Instance.IsTalking) yield return null;
        tracker.Complete("welcome");
        NurseryVoice.Say("Next_seed");
    }

    // 2 seed
    public void SeedTaken(NurserySeed seed)
    {
        if (!IsNow("seed")) { if (!tracker.IsDone("seed")) NotYet(); return; }
        if (seed.kind != "Sunflower") { Wrong("Wrong_" + seed.kind, seed.LastHand); return; }
        Right(seed.LastHand);
        seed.home.position = seedDish.position;      // let go, and it flies to the dish on the soils table
        tracker.Complete("seed");
        NurseryVoice.Say("Right_Seed", "Next_soil");
    }

    // 3 soil
    void ChooseSoil(Soil soil, IXRInteractor hand)
    {
        if (!IsNow("soil")) { NotYet(); return; }
        if (soil.kind != "Potting mix") { Wrong(soil.answerLine, hand); return; }
        Right(hand);
        tank.FillSoil();
        tracker.Complete("soil");
        NurseryVoice.Say(soil.answerLine, "Next_plant");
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
        NurseryVoice.Say("Right_Plant", "Next_water");
    }

    // 5 water
    public void WaterRight() { if (!IsNow("water")) return; Right(null); tracker.Complete("water"); tank.Grow(0, 0.34f); NurseryVoice.Say("Right_Water", "Next_lamp"); }

    // 6 light
    public bool LampAllowed() { if (IsNow("lamp")) return true; NotYet(); return false; }
    public void LampOn() { Right(null); tracker.Complete("lamp"); tank.Grow(1, 0.62f); NurseryVoice.Say("Right_Lamp", "Next_order"); }

    // 7 order
    public void OrderDone() { tracker.Complete("order"); tank.Grow(2, 0.85f); NurseryVoice.Say("Right_Order", "Next_quiz"); }

    // 8 quiz and ending
    public void OpenQuiz() { if (!IsNow("quiz")) { if (tracker.Current != "") NotYet(); return; } if (!quiz.gameObject.activeSelf) { if (sfx) sfx.PlayOneShot(clickClip); quiz.Open(); } }
    void QuizPassed()
    {
        tracker.Complete("quiz");
        tank.Grow(3, 1.01f);
        finale.Play();
        NurseryVoice.Say("Finale");
        GreenhouseProgress.Complete("C");            // tells the hub map that this wing is finished
    }

    void Right(IXRInteractor hand) { if (sfx) sfx.PlayOneShot(rightClip); if (hand != null) Haptics.Success(hand); }
    void Wrong(string line, IXRInteractor hand) { if (sfx) sfx.PlayOneShot(wrongClip); if (hand != null) Haptics.Fail(hand); NurseryVoice.Say(line); }
}
