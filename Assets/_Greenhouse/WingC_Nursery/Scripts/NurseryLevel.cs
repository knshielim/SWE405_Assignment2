using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Level 3, "Seed & Growth Nursery": connects the stations. Each station calls one method here when the player does something;
// this script decides if it is the right moment, says why something is wrong, and moves the plant on.
// ini otaknya wing C, semua station lapor ke sini
public class NurseryLevel : MonoBehaviour
{
    // data satu kotak tanah: jenisnya, kotaknya, sama kalimat jawabannya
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
    // started = udah pencet Start, lifting = bijinya lagi diangkat ke tangki
    bool started, lifting;
    float nextReminder, usualStep;
    CharacterController body;

    // buat nyambungin semua tombol sama benda ke fungsinya, jalan sekali pas mulai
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

    // biar barang yang dipegang ga nabrak badan player
    void Start()
    {
        // things in the player's hand should never push the player around
        body = FindFirstObjectByType<CharacterController>();
        if (body) usualStep = body.stepOffset;
        if (body) foreach (var g in transform.parent.GetComponentsInChildren<XRGrabInteractable>(true)) foreach (var c in g.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(c, body);
    }

    // The player's normal step is half a metre, high enough to climb the open drawers like stairs. Inside this wing the step is lower.
    // buat ngatur tinggi langkah player, biar ga bisa manjat laci
    void Update()
    {
        if (!body) return;
        var p = transform.parent.InverseTransformPoint(body.transform.position);
        float step = NurseryEntrance.HasHub || Mathf.Abs(p.x) < 7f && Mathf.Abs(p.z) < 12f ? Mathf.Min(LowStep, usualStep) : usualStep;
        if (body.stepOffset != step) body.stepOffset = step;
    }
    // buat balikin tinggi langkah player ke semula
    void OnDisable() { if (body) body.stepOffset = usualStep; }

    public bool Planting => lifting;
    // buat ngecek task ini lagi giliran apa bukan
    public bool IsNow(string task) => tracker.Current == task;

    // Something was used too early (or too late): say what to do now, but not over and over.
    // kalo player ngerjain yang belum waktunya, diingetin harus ngapain
    public void NotYet()
    {
        if (Time.time < nextReminder) return;
        nextReminder = Time.time + 5f;
        if (tracker.Current != "") NurseryVoice.Remind();
    }
    // sama kayak NotYet, tapi khusus nyiram air
    public void WaterNotNow() { if (!tracker.IsDone("water")) NotYet(); }

    // 1 welcome
    // The first task starts at once, while the welcome is still being told.
    // jalan pas papan Start dipencet
    public void Begin() { if (started) return; started = true; if (sfx) sfx.PlayOneShot(clickClip); tracker.Complete("welcome"); NurseryVoice.Say("Welcome"); }

    // 2 seed
    // jalan pas biji diambil, dicek bener biji bunga matahari apa bukan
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
    // jalan pas player milih tanah, yang bener Potting mix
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
    // jalan pas biji ditaruh di cup sebelah tangki
    void OnSeedInLift(SelectEnterEventArgs args)
    {
        var seed = args.interactableObject.transform.GetComponent<NurserySeed>();
        if (!seed || lifting) return;
        lifting = true;
        StartCoroutine(Plant(seed));
    }
    // proses nanemnya: dicek dulu, terus cup naik bawa biji ke tangki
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
    // airnya udah pas, tanaman mulai tumbuh
    public void WaterRight() { if (!IsNow("water")) return; Right(null); tracker.Complete("water"); tank.Grow(0, 0.34f); NurseryVoice.Say("Right_Water", "Intro_Lamp"); }

    // 6 light
    // lampu udah boleh nyala belum
    public bool LampAllowed() { if (IsNow("lamp")) return true; NotYet(); return false; }
    // lampu nyala, tanaman tambah gede
    public void LampOn() { Right(null); tracker.Complete("lamp"); tank.Grow(1, 0.62f); NurseryVoice.Say("Right_Lamp"); }

    // 7 order, and the orders on the cart in part 2
    // semua pot udah bener, dipake buat urutan tumbuh sama pesanan di cart
    public void PotsDone(string task) { if (task == "order") OrderDone(); else TaskDone(task, "Right_Delivery"); }
    // urutan tumbuhnya udah bener semua
    public void OrderDone() { tracker.Complete("order"); tank.Grow(2, 0.85f); NurseryVoice.Say("Right_Order"); }

    // 8 quiz: the end of part 1
    public bool QuizIsOpen => quiz.gameObject.activeSelf || quiz2.gameObject.activeSelf;
    // buat buka quiz pertama
    public void OpenQuiz() { if (!IsNow("quiz")) { if (!tracker.IsDone("quiz")) NotYet(); return; } if (!quiz.gameObject.activeSelf) { if (sfx) sfx.PlayOneShot(clickClip); quiz.Open(); } }
    // quiz pertama lulus, bunga mekar, lanjut part 2
    void QuizPassed()
    {
        tracker.Complete("quiz");
        tank.Grow(3, 1.01f);
        finale.PetalShower(5f);
        NurseryVoice.Say("Right_Quiz", "Intro_Climate");
        StartCoroutine(Close(quiz));
    }
    // buat nutup papan quiz setelah 6 detik
    static IEnumerator Close(NurseryQuiz q) { yield return new WaitForSeconds(6f); q.gameObject.SetActive(false); }

    // 9 to 12: part 2, the back of the nursery. Every station has its own script and calls this when it is done.
    // dipanggil station part 2 kalo udah selesai
    public void TaskDone(string task, params string[] lines) { if (!IsNow(task)) return; tracker.Complete(task); NurseryVoice.Say(lines); }

    // 13 the last quiz and the ending
    // buat buka quiz terakhir
    public void OpenQuiz2() { if (!IsNow("quiz2")) { if (!tracker.IsDone("quiz2")) NotYet(); return; } if (!quiz2.gameObject.activeSelf) { if (sfx) sfx.PlayOneShot(clickClip); quiz2.Open(); } }
    // quiz terakhir lulus, wing C selesai, hub dikasih tau
    void Quiz2Passed()
    {
        tracker.Complete("quiz2");
        finale.Play();
        StartCoroutine(Close(quiz2));
        NurseryVoice.Say("Finale");
        GreenhouseProgress.Complete("C");            // tells the hub map that this wing is finished
    }

    // kalo bener: bunyi bener + controller getar
    public void Right(IXRInteractor hand) { if (sfx) sfx.PlayOneShot(rightClip); if (hand != null) Haptics.Success(hand); }
    // kalo salah: bunyi salah + getar + dikasih tau salahnya apa
    public void Wrong(string line, IXRInteractor hand) { if (sfx) sfx.PlayOneShot(wrongClip); if (hand != null) Haptics.Fail(hand); NurseryVoice.Say(line); }
}
