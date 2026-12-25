using System.Collections.Generic;
using UnityEngine;

// What is said in Wing B, with the same rules as Wing C's NurseryVoice:
// - The story ("Welcome", "Right_...", "Wrong_...") is said when something happens, with its text at the bottom of the screen.
//   It stops as soon as the player has moved on or it is no longer true.
// - The task ("Do_...") is read out word for word as it stands at the top of the screen, when nobody is telling something.
// A line without a clip still shows its text. Clips are found by name in Audio/Voice (Bloom Lab > 1e).
public class BloomVoice : MonoBehaviour
{
    [System.Serializable]
    public class Line { public string id; [TextArea] public string text; public AudioClip clip; }

    // Say only what is true at that moment.
    public static readonly (string id, string text)[] Story =
    {
        ("Welcome", "Welcome to the Flower and Pollination wing. Today you will help one flower turn into a fruit."),
        ("Part_Petal", "This is a petal. Bright petals attract pollinators like bees and butterflies."),
        ("Part_Anther", "This is an anther, the top of the stamen. It makes pollen."),
        ("Part_Filament", "This is a filament. It holds the anther up, where insects brush past it."),
        ("Part_Stigma", "This is the stigma, the sticky top of the pistil. It catches pollen brought by insects."),
        ("Part_Style", "This is the style. A pollen tube grows down through it to the ovary."),
        ("Part_Ovary", "This is the ovary. It holds the ovules, which can become seeds."),
        ("Right_Parts", "That is all six parts. Each one has its own job."),
        ("Wrong_Label", "Not there. Follow the line from the spot to the flower, and think about what that part does."),
        ("Right_Labels", "Every name is in the right place. You know this flower now."),
        ("Right_Quiz", "Well done. You know the parts of a flower. Now this flower needs a bee."),
        ("Right_Pollen", "The bee is covered in pollen. It carries the male cells of this flower."),
        ("Wrong_NoPollen", "The bee has no pollen yet. It has to visit another flower first."),
        ("Wrong_OwnAnther", "That pollen is from the same plant. Bees bring pollen from a different one."),
        ("Fert_Tube", "The pollen sticks to the stigma, and a pollen tube grows down the style."),
        ("Fert_Ovules", "The tube reaches the ovules. Now they are fertilised."),
        ("Fert_Petals", "The petals have done their job, so they wither and fall."),
        ("Fert_Fruit", "The ovary swells into a fruit, and the ovules inside become seeds."),
        ("Right_Fruit", "From flower to fruit. That is how plants make new seeds."),
        ("Right_Wind", "A dandelion seed is light and has its own parachute, so the wind can carry it far away."),
        ("Right_Animal", "The bird eats the berry and drops the seed somewhere else. A new plant can grow there."),
        ("Right_Water", "A coconut floats, so the sea can carry it to another beach, where it starts to grow."),
        ("Wrong_Seed", "Not there. Think about this seed. Can it fly, can it float, or would an animal eat it?"),
        ("Right_Seeds", "All three seeds have travelled. Away from their parent plant they get more light and space."),
        ("Finale", "Your flower has become a fruit, and you know how it happened. You finished Level 2. Well done!"),
    };

    static BloomVoice instance;

    public List<Line> lines = new List<Line>();
    public AudioSource source;
    public BloomHud hud;

    const float Fade = 0.15f, Pause = 0.3f, BeforeTask = 0.6f;

    readonly Queue<Line> waiting = new Queue<Line>();
    readonly HashSet<string> read = new HashSet<string>();
    Line story;                                  // being told now
    float storyEnd, taskFrom, volume;
    string act = "", stepId = "", readingId = "";
    int progress;                                // where the player was when the story began
    bool stopping;

    BloomSteps Steps => hud.steps;
    bool Reading => source.isPlaying && !stopping && readingId != "";

    void Awake() { instance = this; volume = source.volume; }
    void OnDestroy() { if (instance == this) instance = null; }

    public static bool Exists => instance;
    public static bool IsTalking => instance && instance.story != null;

    // Tells this now and forgets anything that was being told. More ids are told after it, as long as they still fit.
    public static void Say(params string[] ids) { if (instance) instance.Tell(ids); }

    // Something was used too early: the task lights up and is read out again.
    public static void Remind() { if (instance) instance.RemindNow(); }

    void Tell(string[] ids)
    {
        waiting.Clear();
        foreach (var id in ids)
        {
            var line = lines.Find(l => l.id == id);
            if (line == null) Debug.LogWarning("Voice line not found: " + id, this);
            else waiting.Enqueue(line);
        }
        Steps.Look();                            // the task may have changed in this very moment
        act = Steps.Act;
        progress = Steps.Progress;
        Next();
    }

    void RemindNow()
    {
        hud.Remind();
        if (story == null && !Reading) { read.Remove(Steps.Id); taskFrom = Time.time; }
    }

    void Next()
    {
        story = null;
        while (waiting.Count > 0 && story == null) { var l = waiting.Dequeue(); if (Steps.StillTrue(l.id)) story = l; }
        if (story == null) { hud.Quiet(); taskFrom = Time.time + Pause; return; }
        readingId = "";
        hud.Tell(story.text, story.id.StartsWith("Wrong"));
        Play(story.clip);
        storyEnd = Time.time + (story.clip ? story.clip.length : Mathf.Max(2.5f, 1f + story.text.Length * 0.065f)) + Pause;
    }

    void Update()
    {
        if (stopping)
        {
            source.volume = Mathf.MoveTowards(source.volume, 0f, volume * Time.unscaledDeltaTime / Fade);
            if (source.volume <= 0f) { source.Stop(); source.volume = volume; stopping = false; }
        }

        if (!hud.Here)                           // the player left the wing
        {
            if (story != null || Reading) { waiting.Clear(); story = null; hud.Quiet(); Hush(); }
            return;
        }

        if (Steps.Id != stepId) { stepId = Steps.Id; taskFrom = Mathf.Max(taskFrom, Time.time + BeforeTask); }

        if (story != null)
        {
            // A "wrong" line explains what to do better, so trying again doesn't stop it, but getting it right does.
            // The fertilisation lines belong to what is happening in the flower, so they are always finished.
            bool past = !story.id.StartsWith("Fert") && (Steps.Progress > progress || (Steps.Act != act && !story.id.StartsWith("Wrong")));
            if (past) waiting.Clear();
            if (past || !Steps.StillTrue(story.id)) { Hush(); Next(); }
            else if (Time.time >= storyEnd) Next();
            return;
        }

        if (Reading && readingId != stepId) { Hush(); return; }
        if (stopping || source.isPlaying || stepId == "" || Time.time < taskFrom || read.Contains(stepId)) return;
        read.Add(stepId);
        var task = lines.Find(l => l.id == stepId);
        if (task == null || !task.clip) return;
        readingId = stepId;
        Play(task.clip);
    }

    void Play(AudioClip clip)
    {
        if (!clip) { Hush(); return; }
        stopping = false;
        source.volume = volume;
        BloomNarration.Play(source, clip);
    }

    void Hush() { if (source.isPlaying) stopping = true; }
}
