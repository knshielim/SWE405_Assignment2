using System.Collections.Generic;
using UnityEngine;

// What is said in Level 3. The voice always belongs to what happens right now and to what can be read right now:
// - The story ("Welcome", "Right_...", "Wrong_...") is said when something happens, with its text at the bottom of the screen. As soon as the player
//   has moved on, or what it says is no longer true, the voice and the text both stop. Nothing is saved up for later.
// - The task ("Do_...") is read out word for word as it stands at the top of the screen, when nobody is telling something. It stops when the task changes.
// A line without a clip still shows its text. Clips are set by hand in the "lines" list of this component.
// Uses Wing A's Narration, so two voices never overlap.
// ini yang ngatur suara narasi
public class NurseryVoice : MonoBehaviour
{
    // satu kalimat: id, teks, sama file suaranya
    [System.Serializable]
    public class Line { public string id; [TextArea] public string text; public AudioClip clip; }

    public static NurseryVoice Instance { get; private set; }

    public List<Line> lines = new List<Line>();
    public AudioSource source;
    public NurseryHud hud;

    const float Fade = 0.15f, Pause = 0.3f, BeforeTask = 0.6f;

    readonly Queue<Line> waiting = new Queue<Line>();
    Line story;                                              // being told now
    float storyEnd, taskFrom, volume;
    string act = ""; int progress;                           // where the player was when the story began
    string stepId = "", readingId = "";
    readonly HashSet<string> read = new HashSet<string>();
    bool stopping;

    NurserySteps Steps => hud.steps;
    public string LastId { get; private set; } = "";
    public string ShownId => story != null ? story.id : "";   // the story line that can be read right now
    public string ReadingId => source.isPlaying && !stopping ? readingId : "";   // the task that is being read out
    public bool IsTalking => story != null;

    // biar script lain bisa manggil lewat NurseryVoice.Say
    void Awake() { Instance = this; volume = source.volume; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Tells this now and forgets anything that was being told. More ids are told after it, as long as they still fit.
    // dipanggil script lain buat ngomong
    public static void Say(params string[] ids) { if (Instance) Instance.Tell(ids); }
    // Something was used too early: the task lights up and is read out again.
    // buat ngulang instruksi task
    public static void Remind() { if (Instance) Instance.RemindNow(); }

    // buat nyiapin kalimat yang mau diomongin
    void Tell(string[] ids)
    {
        waiting.Clear();
        foreach (var id in ids)
        {
            var line = lines.Find(l => l.id == id);
            if (line == null) { Debug.LogWarning("Voice line not found: " + id, this); continue; }
            waiting.Enqueue(line);
        }
        Steps.Look();                                        // the task may have changed in this very moment
        act = Steps.Act; progress = Steps.Progress;
        Next();
    }
    // task kedip terus dibacain lagi
    void RemindNow()
    {
        hud.Remind(); LastId = Steps.Id;
        if (story == null && ReadingId == "") { read.Remove(Steps.Id); taskFrom = Time.time; }
    }

    // lanjut kalimat berikutnya, kalo ga ada ya diem
    void Next()
    {
        story = null;
        while (waiting.Count > 0 && story == null) { var l = waiting.Dequeue(); if (Steps.StillTrue(l.id)) story = l; }
        if (story == null) { hud.Quiet(); taskFrom = Time.time + Pause; return; }
        LastId = story.id; readingId = "";
        hud.Tell(story.text, story.id.StartsWith("Wrong"));
        Play(story.clip);
        storyEnd = Time.time + (story.clip ? story.clip.length : Mathf.Max(2.5f, 1f + story.text.Length * 0.065f)) + Pause;
    }

    // buat ngecek suaranya masih cocok ga sama yang lagi dilakuin player
    void Update()
    {
        if (stopping)
        {
            source.volume = Mathf.MoveTowards(source.volume, 0f, volume * Time.unscaledDeltaTime / Fade);
            if (source.volume <= 0f) { source.Stop(); source.volume = volume; stopping = false; }
        }
        if (!hud.Here) { if (story != null || ReadingId != "") { waiting.Clear(); story = null; hud.Quiet(); Hush(); } return; }

        if (Steps.Id != stepId)
        {
            if (NurserySteps.SayAgain(stepId)) read.Remove(stepId);
            stepId = Steps.Id; taskFrom = Mathf.Max(taskFrom, Time.time + (NurserySteps.AtOnce(stepId) ? 0f : BeforeTask));
            if (NurserySteps.AtOnce(stepId)) taskFrom = Time.time;
        }

        if (story != null)
        {
            // a "wrong" line explains what to do better, so trying again does not stop it, but getting it right does
            bool past = Steps.Progress > progress || (Steps.Act != act && !story.id.StartsWith("Wrong"));
            if (past) waiting.Clear();
            if (past || !Steps.StillTrue(story.id)) { Hush(); Next(); }
            else if (Time.time >= storyEnd) Next();
            return;
        }

        if (ReadingId != "" && readingId != stepId) { Hush(); return; }
        if (stopping || source.isPlaying || stepId == "" || Time.time < taskFrom || read.Contains(stepId)) return;
        var task = lines.Find(l => l.id == stepId);
        read.Add(stepId);
        if (task == null || !task.clip) return;
        readingId = stepId; Play(task.clip);
    }

    // buat muter file suaranya
    void Play(AudioClip clip)
    {
        if (!clip) { Hush(); return; }
        stopping = false; source.volume = volume;
        Narration.Play(source, clip);
    }
    // suaranya dikecilin terus stop
    void Hush() { if (source.isPlaying) stopping = true; }
}
