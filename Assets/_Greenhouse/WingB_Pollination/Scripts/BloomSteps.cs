using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// What the player should do at this very moment: one short sentence for the top of the screen, the things that get
// a glowing outline, and the place of the yellow star. Same idea as Wing C's NurserySteps, with Wing B's tasks.
// When there is a choice, everything that can be chosen gets the outline, not only the right answer.
public class BloomSteps : MonoBehaviour
{
    public BloomTracker tracker;
    public BloomLevel level;
    public BloomMarker marker;
    public Transform doorway;            // floor of the doorway, blue arrow (Z) pointing into the wing

    [Header("Places for the star (the first child is where to stand)")]
    public Transform doorSpot;
    public Transform startSpot, flowerSpot, traySpot, beeSpot, donorSpot, firstQuizSpot, quizSpot;

    public string Text { get; private set; } = "";
    public string Id { get; private set; } = "";             // which sentence it is
    public string Act { get; private set; } = "";            // sentences that belong together
    public readonly List<Renderer> Targets = new List<Renderer>();

    // The voice reads exactly these words, so the text on the screen and the voice can't differ.
    public static readonly (string id, string text)[] Says =
    {
        ("Do_Enter", "Follow the yellow star into the flower wing."),
        ("Do_Start", "Press the Start sign."),
        ("Do_Part", "Pick up a glowing part of the big flower."),
        ("Do_PartLetGo", "Let go, and the part flies back to the flower."),
        ("Do_Tag", "Take a name tag from the tray."),
        ("Do_TagPut", "Put it on the glowing spot beside the right part."),
        ("Do_Bee", "Pick up the bee."),
        ("Do_Pollen", "Touch the second flower with the bee to collect pollen."),
        ("Do_Stigma", "Bring the bee to the sticky top of the big flower."),
        ("Do_Watch", "Watch the big flower."),
        ("Do_Seed", "Take a seed from the cart."),
        ("Do_SeedPut", "Put it on the stand that shows how it travels."),
        ("Do_SeedWatch", "Watch where the seeds go."),
        ("Do_Quiz", "Press the quiz sign near the door."),
        ("Do_LastQuiz", "Press the quiz sign behind the big flower."),
        ("Do_Answer", "Answer the three questions."),
        ("Do_Leave", "You can leave the wing now. Follow the yellow star to the door."),
    };

    FlowerPart[] parts;
    NameTag[] tags;
    LabelSocketChecker labels;
    PollenCarrier bee;
    PollenSpot donor, stigma;
    FertilisationSequence flower;
    BloomSeedGame seeds;
    Transform head;
    bool inside, left;
    float next;

    void Start()
    {
        parts = FindObjectsByType<FlowerPart>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        tags = tracker.GetComponentsInChildren<NameTag>(true);        // only ours: Wing C uses NameTag too
        labels = FindFirstObjectByType<LabelSocketChecker>(FindObjectsInactive.Include);
        bee = FindFirstObjectByType<PollenCarrier>(FindObjectsInactive.Include);
        flower = FindFirstObjectByType<FertilisationSequence>(FindObjectsInactive.Include);
        seeds = FindFirstObjectByType<BloomSeedGame>(FindObjectsInactive.Include);
        foreach (var s in FindObjectsByType<PollenSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (s.kind == PollenSpot.Kind.DonorAnther) donor = s;
            if (s.kind == PollenSpot.Kind.Stigma) stigma = s;
        }
        Look();
    }

    void Update() { if (Time.time >= next) Look(); }

    // Goes up with every good result: a task, an inspected part, a label on its place, pollen on the bee, a seed on its stand.
    public int Progress
    {
        get
        {
            int n = tracker.DoneCount * 100 + FlowerPart.InspectedCount;
            if (labels) foreach (var s in labels.slots) if (s.correct) n++;
            if (seeds) n += seeds.DoneCount;
            return bee && bee.HasPollen ? n + 1 : n;
        }
    }

    // Is this line of the story still true? If not, it stops at once.
    public bool StillTrue(string id) => id != "Wrong_NoPollen" || !bee || !bee.HasPollen;

    public void Look()
    {
        if (parts == null) return;                           // not ready yet
        next = Time.time + 0.08f;
        Targets.Clear();
        switch (tracker.Current)
        {
            case BloomTracker.WelcomeId: Welcome(); break;
            case "parts": Parts(); break;
            case "labels": Labels(); break;
            case "pollinate": Pollinate(); break;
            case "fruit": Pollinate(); break;                // only asks for the bee again if the flower was reset halfway
            case BloomSeedGame.TaskId: Seeds(); break;
            case BloomTracker.FirstQuizId: Quiz(level.firstQuiz, level.firstQuizSign, "Do_Quiz", firstQuizSpot); break;
            case BloomTracker.QuizId: Quiz(level.quiz, level.quizSign, "Do_LastQuiz", quizSpot); break;
            default: Leave(); break;
        }
    }

    void Welcome()
    {
        if (!inside) inside = PastDoor() > 0.4f;
        if (!inside) { Do("Do_Enter", "enter", doorSpot); return; }
        Do("Do_Start", "start", startSpot);
        Show(level.startSign);
    }

    // Every task is done: show the way out until the player has walked through the doorway.
    void Leave()
    {
        if (!left) left = PastDoor() < -0.5f;
        if (left) Do("", "", null); else Do("Do_Leave", "leave", doorSpot);
    }

    // How far the player is into the wing, in metres. Below 0 is outside.
    float PastDoor()
    {
        if (!head && Camera.main) head = Camera.main.transform;
        return head ? doorway.InverseTransformPoint(head.position).z : 0f;
    }

    void Parts()
    {
        foreach (var p in parts) if (InHand(p)) { Do("Do_PartLetGo", "parts", flowerSpot); return; }
        int needed = parts.Length > 0 ? parts[0].partsNeeded : 6;
        Do("Do_Part", "parts", flowerSpot, " (" + Mathf.Min(FlowerPart.InspectedCount + 1, needed) + " of " + needed + ")");
        foreach (var p in parts) if (!FlowerPart.IsInspected(p.partName)) Show(p);
    }

    void Labels()
    {
        foreach (var t in tags)
        {
            if (!InHand(t)) continue;
            Do("Do_TagPut", "labels", flowerSpot);
            foreach (var s in labels.slots) if (!s.correct) Show(s.indicator);
            return;
        }
        Do("Do_Tag", "labels", traySpot);
        foreach (var t in tags) if (!IsPlaced(t)) Show(t);
    }

    void Pollinate()
    {
        if (flower.Running) { Do("Do_Watch", "flower", flowerSpot); return; }
        if (!InHand(bee)) { Do("Do_Bee", "bee", beeSpot); Show(bee); return; }
        if (!bee.HasPollen) { Do("Do_Pollen", "bee", donorSpot); if (donor) Show(donor.transform.parent); return; }
        Do("Do_Stigma", "bee", flowerSpot);
        if (stigma) Show(stigma.transform.parent);
    }

    void Seeds()
    {
        if (!seeds) { Do("", "", null); return; }
        int all = seeds.stands.Length, done = seeds.DoneCount;
        if (done == all) { Do("Do_SeedWatch", "seeds", null); return; }
        foreach (var s in seeds.stands)
        {
            if (!InHand(s.seed)) continue;
            Do("Do_SeedPut", "seeds", null);                 // no star: it would give the answer away
            foreach (var other in seeds.stands) if (!other.Done) Show(other.edge);
            return;
        }
        Do("Do_Seed", "seeds", seeds.Star, " (" + (done + 1) + " of " + all + ")");
        foreach (var s in seeds.stands) if (!s.Done) Show(s.seed);
    }

    void Quiz(BloomQuiz board, Component sign, string go, Transform spot)
    {
        if (board.gameObject.activeSelf) { Do("Do_Answer", "quiz", spot); return; }
        Do(go, "quizsign", spot);
        Show(sign);
    }

    void Do(string id, string act, Transform star, string more = "")
    {
        Id = id; Act = act; marker.spot = star;
        string text = id == "" ? "" : System.Array.Find(Says, s => s.id == id).text;
        Text = more == "" ? text : text.TrimEnd('.') + more + ".";
    }

    void Show(Component thing) { if (thing) BloomOutline.Parts(thing.transform, Targets); }

    static bool InHand(Component thing)
    {
        if (!thing || !thing.TryGetComponent<XRGrabInteractable>(out var grab)) return false;
        foreach (var by in grab.interactorsSelecting) if (!(by is XRSocketInteractor)) return true;
        return false;
    }

    bool IsPlaced(NameTag tag)
    {
        var grab = tag.GetComponent<XRGrabInteractable>();
        foreach (var s in labels.slots) if (s.correct && s.socket.IsSelecting((IXRSelectInteractable)grab)) return true;
        return false;
    }
}
