using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// What the player should do at this very moment: one short sentence for the top of the screen, and the things that get a glowing outline.
// It looks at what the player holds and at the state of the stations, so the sentence and the outlines always belong to the same step.
// When there is a choice, everything that can be chosen gets the outline, not only the right answer.
// ini yang nentuin player harus ngapain sekarang, sama benda mana yang dikasih garis
public class NurserySteps : MonoBehaviour
{
    public NurseryLevel level;
    public string Text { get; private set; } = "";
    public string TaskId { get; private set; } = "";
    public string Id { get; private set; } = "";             // which sentence it is
    public string Act { get; private set; } = "";            // sentences that belong together: a story may go on while the player is still busy with the same thing

    // Every task sentence. The voice reads exactly these words, so the text on the screen and the voice cannot differ.
    // semua kalimat instruksi, kalo mau ganti tulisannya di sini
    public static readonly (string id, string text)[] Says =
    {
        ("Do_Start", "Press the Start sign."),
        ("Do_Seed", "Open the drawers and pick up the striped seed."),
        ("Do_SeedLetGo", "Let go of the seed. It will wait in the brass dish."),
        ("Do_Soil", "Choose the best soil for your seed."),
        ("Do_SeedTake", "Take the seed from the brass dish."),
        ("Do_SeedDrop", "Drop the seed into the cup beside the big tank."),
        ("Do_Watch", "Watch the tank."),
        ("Do_Can", "Take the watering can."),
        ("Do_Pour", "Pour water into the brass funnel until the gauge is green."),
        ("Do_Refill", "The can is empty. Hold it under the tap."),
        ("Do_StopPouring", "Green! Stop pouring."),
        ("Do_Drain", "Turn the red drain valve to let the water out."),
        ("Do_DrainWait", "Wait until the water is gone."),
        ("Do_Lamp", "Pull the lever of the grow lamp."),
        ("Do_StagePick", "Pick up a growth stage. Seed first, flower last."),
        ("Do_StagePut", "Put it on the right plinth. Seed first, flower last."),
        ("Do_Quiz", "Press the quiz sign near the door."),
        ("Do_Answer", "Answer the three questions."),
        ("Do_AirGo", "Walk past the tank to the window crank."),
        ("Do_AirOpen", "Too hot. Turn the crank to open the window."),
        ("Do_AirClose", "The window is open too far. Turn the crank again."),
        ("Do_AirBottle", "Too dry. Take the spray bottle."),
        ("Do_AirSpray", "Spray over the plants until Humidity is green."),
        ("Do_AirDamp", "Stop spraying and wait until Humidity is green."),
        ("Do_AirStop", "Humidity is green. Stop spraying."),
        ("Do_AirWait", "Wait until Temperature is green too."),
        ("Do_AirGood", "Both are green. Just right!"),
        ("Do_Trowel", "Take the trowel."),
        ("Do_Lift", "Hold the trowel still on a seedling to lift it."),
        ("Do_Pot", "Hold it still over an empty pot to plant it."),
        ("Do_Cure", "Pick up what one of the sick plants needs."),
        ("Do_CureGive", "Hold it over the plant that needs it."),
        ("Do_CartPick", "Read the order cards and pick up a plant that fits."),
        ("Do_CartPut", "Put it on the cart, under the card it fits."),
        ("Do_LastQuiz", "Press the quiz sign behind the tank."),
    };
    // Said without a pause, because they are about this very second.
    // kalimat yang harus langsung dibacain
    public static bool AtOnce(string id) => id == "Do_StopPouring" || id == "Do_AirStop" || id == "Do_AirGood" || id == "Do_AirClose" || id == "Do_SeedLetGo";
    // Said every time it happens. The others are read out once; they stay on the screen anyway.
    // kalimat yang boleh dibacain berkali-kali
    public static bool SayAgain(string id) => id == "Do_StopPouring" || id == "Do_Drain" || id == "Do_Refill" || id == "Do_AirClose" || id == "Do_AirDamp" || id == "Do_AirStop";

    // Goes up with every good result: a task, a pot on its place, a seedling in its pot, a cured plant.
    // angka progress, naik tiap ada yang bener
    public int Progress
    {
        get
        {
            int n = level.tracker.DoneCount * 10; if (!doctor) return n;
            foreach (var s in order.slots) if (s.correct) n++;
            foreach (var s in delivery.slots) if (s.correct) n++;
            foreach (var p in doctor.patients) if (p.cured) n++;
            return n + trowel.Planted;
        }
    }

    // Is this line of the story still true? If not, it stops at once.
    // buat ngecek kalimatnya masih nyambung ga, kalo engga ya suaranya distop
    public bool StillTrue(string id)
    {
        if (!doctor) return true;
        switch (id)
        {
            case "Intro_Water": return TaskId == "water" && water.Amount < 0.02f;
            case "Water_Nearly": return water.Amount < water.greenFrom;
            case "Wrong_Flooded": return water.Amount > water.greenTo && !water.Draining;
            case "Water_Drained": return water.Amount < 0.02f;
            case "Climate_TempRight": return TaskId == "climate" && climate.Humidity < NurseryClimate.HumidFrom;
            case "Climate_HumidRight": return TaskId == "climate" && !climate.TempRight;
            case "Wrong_TooCold": return climate.Notch == 3;
            case "Wrong_TooDamp": return !climate.HumidRight;
            case "Intro_Climate": return TaskId == "climate" && climate.Notch == 0;
            default: return true;
        }
    }
    public NurseryClimate Air => climate;
    public readonly List<Renderer> Targets = new List<Renderer>();

    NurseryDrawer[] drawers; NurserySeed[] seeds;
    NurseryWater water; NurseryLever lever; NurseryClimate climate; NurseryTrowel trowel; NurseryDoctor doctor;
    NurseryOrder order, delivery;
    XRGrabInteractable can;
    bool refill, atCrank;
    float next;

    // buat nyari semua station di wing C
    void Start()
    {
        var root = transform.parent;
        drawers = root.GetComponentsInChildren<NurseryDrawer>(true); seeds = root.GetComponentsInChildren<NurserySeed>(true);
        water = root.GetComponentInChildren<NurseryWater>(true); lever = root.GetComponentInChildren<NurseryLever>(true); climate = root.GetComponentInChildren<NurseryClimate>(true);
        trowel = root.GetComponentInChildren<NurseryTrowel>(true); doctor = root.GetComponentInChildren<NurseryDoctor>(true);
        foreach (var o in root.GetComponentsInChildren<NurseryOrder>(true)) if (o.task == "delivery") delivery = o; else order = o;
        can = water.can.GetComponent<XRGrabInteractable>();
        level.tracker.TaskCompleted += Now;
        Look();
    }
    void OnDestroy() { if (level && level.tracker) level.tracker.TaskCompleted -= Now; }
    // langsung update pas ada task yang selesai
    void Now(string id) { Look(); }
    // buat ngecek ulang tiap 0.08 detik
    void Update() { if (Time.time >= next) Look(); }

    // buat ganti kalimat instruksi
    void Do(string id, string act = null, string more = "")
    {
        Id = id; Act = act ?? id; if (id == "") { Text = ""; return; }
        string text = System.Array.Find(Says, s => s.id == id).text;
        Text = more == "" ? text : text.TrimEnd('.') + more + ".";
    }
    // buat ngasih garis ke benda
    void Show(Component thing) { if (thing) NurseryOutline.Parts(thing.transform, Targets); }

    // buat milih instruksi sesuai task yang lagi jalan
    public void Look()
    {
        if (!water) return;                                  // not ready yet
        next = Time.time + 0.08f;
        Targets.Clear(); TaskId = level.tracker.Current;
        switch (TaskId)
        {
            case "welcome": Do("Do_Start"); Show(level.startSign); break;
            case "seed": Seed(); break;
            case "soil": if (InHand(Sunflower)) Do("Do_SeedLetGo", "soil"); else { Do("Do_Soil", "soil"); foreach (var s in level.soils) Show(s.box); } break;
            case "plant": Plant(); break;
            case "water": Water(); break;
            case "lamp": Do("Do_Lamp"); Show(lever); break;
            case "order": Pots(order, "Do_StagePick", "Do_StagePut"); break;
            case "quiz": Quiz(level.quiz, level.quizSign, "Do_Quiz"); break;
            case "climate": Climate(); break;
            case "repot": Repot(); break;
            case "doctor": Doctor(); break;
            case "delivery": Pots(delivery, "Do_CartPick", "Do_CartPut"); break;
            case "quiz2": Quiz(level.quiz2, level.quizSign2, "Do_LastQuiz"); break;
            default: Do(""); break;
        }
    }
    // biji bunga matahari
    XRGrabInteractable Sunflower => System.Array.Find(seeds, s => s.kind == "Sunflower").GetComponent<XRGrabInteractable>();

    // buat ngecek barangnya lagi dipegang player ga
    static bool InHand(XRBaseInteractable i)
    {
        if (i && i.isActiveAndEnabled) foreach (var by in ((IXRSelectInteractable)i).interactorsSelecting) if (!(by is XRSocketInteractor)) return true;
        return false;
    }

    // instruksi pas nyari biji
    void Seed()
    {
        Do("Do_Seed");
        foreach (var d in drawers) Show(d.Front);
        foreach (var s in seeds) if (s.GetComponent<Renderer>().enabled && !InHand(s.GetComponent<XRGrabInteractable>())) Show(s);
    }
    // instruksi pas nanem biji
    void Plant()
    {
        if (level.Planting) { Do("Do_Watch"); return; }
        if (InHand(Sunflower)) { Do("Do_SeedDrop"); Show(level.tank.liftCup); }
        else { Do("Do_SeedTake"); Show(Sunflower); Show(level.seedDish.parent); }
    }
    // instruksi pas nyiram: ambil can, isi, tuang, atau buang air
    void Water()
    {
        const string act = "water";
        if (water.can.Fill01 < 0.03f) refill = true; else if (water.can.Fill01 > 0.6f) refill = false;
        if (water.Draining && water.Amount > 0.01f) { Do("Do_DrainWait", act); return; }
        if (water.Amount > water.greenTo) { Do("Do_Drain", "flood"); Show(water.valveHandle); return; }
        if (water.Amount >= water.greenFrom) { Do("Do_StopPouring", "green"); return; }
        if (!can.isSelected) { Do("Do_Can", act); Show(can); return; }
        if (refill) { Do("Do_Refill", act); Show(water.tapOutlet.parent); return; }
        Do("Do_Pour", act); Show(water.funnel.parent.Find("Gauge Body"));
    }
    // instruksi pas naruh pot
    void Pots(NurseryOrder o, string pick, string put)
    {
        bool held = false; foreach (var p in o.Pots) held |= InHand(p);
        Do(held ? put : pick);
        if (held) { foreach (var s in o.slots) if (!s.correct) Show(s.indicator); }
        else foreach (var p in o.Pots) if (!o.IsPlaced(p)) Show(p);
    }
    // instruksi pas quiz
    void Quiz(NurseryQuiz quiz, Component sign, string go)
    {
        if (quiz.gameObject.activeSelf) { Do("Do_Answer", "quiz"); return; }
        Do(go); Show(sign);
    }
    // instruksi pas ngatur suhu sama kelembapan
    void Climate()
    {
        const string act = "air";
        if (!atCrank)
        {
            var cam = Camera.main; var d = cam ? cam.transform.position - climate.wheel.position : Vector3.zero; d.y = 0f;
            atCrank = d.magnitude < 3.5f || climate.Notch > 0 || climate.spray.Held;
            if (!atCrank) { Do("Do_AirGo"); Show(climate.crank); return; }
        }
        bool dry = climate.Humidity < NurseryClimate.HumidFrom;
        if (climate.Notch != 2 && !(climate.spray.Held && dry)) { Do(climate.Notch == 3 ? "Do_AirClose" : "Do_AirOpen", act); Show(climate.crank); return; }
        if (dry && !climate.spray.Held) { Do("Do_AirBottle", act); Show(climate.spray); return; }
        if (dry) { Do("Do_AirSpray", act); foreach (var s in trowel.seedlings) Show(s); return; }
        if (!climate.HumidRight) { Do("Do_AirDamp", act); return; }
        if (climate.spray.Misting) { Do("Do_AirStop", act); return; }
        Do(climate.TempRight ? "Do_AirGood" : "Do_AirWait", act);
    }
    // instruksi pas mindahin bibit ke pot
    void Repot()
    {
        string count = " (" + Mathf.Min(trowel.Planted + 1, trowel.pots.Length) + " of " + trowel.pots.Length + ")";
        if (!trowel.Held) { Do("Do_Trowel", trowel.Planted > 0 ? "repot" : null); Show(trowel); }
        else if (!trowel.Carried) { Do("Do_Lift", "repot", count); foreach (var s in trowel.seedlings) Show(s); }
        else { Do("Do_Pot", "repot", count); foreach (var p in trowel.pots) if (!trowel.IsFull(p)) Show(p.parent); }
    }
    // instruksi pas ngobatin tanaman sakit
    void Doctor()
    {
        bool held = false, begun = false; foreach (var c in doctor.cures) held |= c.isActiveAndEnabled && c.Held;
        foreach (var p in doctor.patients) begun |= p.cured;
        string act = begun ? "doctor" : null;                // the explanation of a cure goes on while the player fetches the next one
        if (held) { Do("Do_CureGive", act); foreach (var p in doctor.patients) if (!p.cured) Show(p.top.parent); }
        else { Do("Do_Cure", act); foreach (var c in doctor.cures) if (c.isActiveAndEnabled) Show(c); }
    }
}
