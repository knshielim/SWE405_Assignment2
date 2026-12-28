using System.Collections.Generic;
using UnityEngine;

// Spoken instructions for a station (microscope, experiment, factory...).
// - When the player's head comes within Radius, it says the first step that isn't done yet.
// - While the player stays, it repeats that step after Cooldown seconds.
// - Call MarkDone("id") (from any UnityEvent, e.g. Select Entered or LampBubbles events) when the
//   player does a step: the next step is said straight away.
// - When Station Task Id completes on the TaskTracker, hints stop (and All Done Clip plays once).
// - Never talks over other narration; waits until it has finished.
public class VoiceHints : MonoBehaviour
{
    [System.Serializable]
    public class Step { public string id; public AudioClip clip; public bool optional; [HideInInspector] public bool done; }   // optional: a tip, said once

    public List<Step> steps = new List<Step>();
    public AudioClip allDoneClip;                // optional: "Great job!" when the station is finished
    public bool inOrder;                         // a step only counts when the ones before it are done
    public string stationTaskId;                 // e.g. "lamp"; hints stop when this task is done

    [Header("When to speak")]
    public float radius = 2f;                    // metres, along the floor
    public float cooldown = 25f;                 // seconds before the same step is repeated
    public bool repeatWhileInside = true;        // false: only speaks when the player walks in

    [Header("Audio")]
    public AudioSource voice;                    // left empty: one is added automatically

    Transform head;
    bool inside, entered, sayNextNow, finished, allDoneQueued;
    float nextTime;

    void Awake()
    {
        if (!voice)
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0.6f;
        }
    }

    void Start()
    {
        var tracker = TaskTracker.Instance;
        if (!tracker) return;
        tracker.TaskCompleted += OnTaskCompleted;
        if (!string.IsNullOrEmpty(stationTaskId) && tracker.IsDone(stationTaskId)) Finish(false);
    }

    void OnDestroy() { if (TaskTracker.Instance) TaskTracker.Instance.TaskCompleted -= OnTaskCompleted; }

    void OnTaskCompleted(string id) { if (id == stationTaskId) Finish(true); }

    void Finish(bool sayAllDone)
    {
        if (finished) return;
        finished = true;
        foreach (var s in steps) s.done = true;
        allDoneQueued = sayAllDone && allDoneClip && inside;
    }

    // Hook this up to events: e.g. XR Simple Interactable > Select Entered > VoiceHints.MarkDone("slide")
    public void MarkDone(string id)
    {
        if (inOrder && steps.FindIndex(x => !x.done && !x.optional) != steps.FindIndex(x => x.id == id)) return;     // too early: the step before it comes first
        var s = steps.Find(x => x.id == id);
        if (s == null || s.done) return;
        s.done = true;
        sayNextNow = true;
        if (string.IsNullOrEmpty(stationTaskId) && steps.TrueForAll(x => x.done || x.optional)) Finish(true);   // a station without a task
    }

    void Update()
    {
        if (!head && Camera.main) head = Camera.main.transform;
        if (!head) return;

        Vector3 d = head.position - transform.position; d.y = 0f;
        bool nowInside = d.magnitude <= radius;
        entered = nowInside && !inside;
        inside = nowInside;
        if (!inside) { sayNextNow = false; return; }

        // Wait for any other narration to finish (our own hint may be cut short by the next step)
        if (Narration.IsPlaying && !voice.isPlaying) return;

        if (allDoneQueued)
        {
            if (Narration.Play(voice, allDoneClip)) allDoneQueued = false;
            return;
        }
        if (finished) return;

        var step = steps.Find(x => !x.done);
        if (step == null || !step.clip) return;

        bool due = sayNextNow
                   || (entered && Time.time >= nextTime)
                   || (repeatWhileInside && Time.time >= nextTime);
        if (!due) return;

        if (Narration.Play(voice, step.clip))
        {
            sayNextNow = false;
            nextTime = Time.time + step.clip.length + cooldown;
            if (step.optional) { step.done = true; nextTime = Time.time + step.clip.length + 3f; }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
