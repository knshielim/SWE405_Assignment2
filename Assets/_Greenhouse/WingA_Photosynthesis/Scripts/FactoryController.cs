using System.Collections;
using UnityEngine;

// Photosynthesis factory. With a FactoryFeed, the first steps (sunlight, CO2, water) start when the learner puts
// that ingredient in; the start button then makes sugar and oxygen. Pressed again later, it shows every step once more.
// Each step pulses its label, plays an optional narration clip, shows its Effect object
// and switches on its Enable Scripts (e.g. Spinner on the fan, UVScroll on the pipes).
// Empty slots are skipped (with a warning) so one missing reference can't stop the sequence.
public class FactoryController : MonoBehaviour
{
    [System.Serializable] public class Step
    {
        public string name;                 // "Sunlight", "Water in", ...
        public GameObject effect;           // object shown only from this step (rays, crates, oxygen bubbles)
        public Behaviour[] enableScripts;   // scripts switched on at this step (Spinner, UVScroll, ConveyorMover...)
        public Transform label;             // label to pulse
        public AudioClip narration;
        public float duration = 3f;
    }

    public Step[] steps;
    public AudioSource audioSrc;            // narration
    public AudioSource machineHum;          // looping hum
    public string taskId = "factory";
    public FactoryFeed feed;                // optional: the learner has to put the ingredients in first

    bool running, talking, madeFood;
    readonly System.Collections.Generic.Queue<int> toSay = new System.Collections.Generic.Queue<int>();

    void Start()
    {
        // Everything starts still and hidden
        foreach (var s in steps)
        {
            if (s.effect) s.effect.SetActive(false);
            if (s.enableScripts == null) continue;
            foreach (var b in s.enableScripts) if (b) b.enabled = false;
        }
    }

    public void StartFactory()
    {
        if (running) return;
        if (feed && !feed.Ready) { feed.Missing(); return; }
        StartCoroutine(Run(feed && !madeFood ? feed.needed.Length : 0));
    }

    // One ingredient went in: its part of the machine starts at once. The explanations wait for each other.
    public void Feed(int i)
    {
        Begin(i);
        toSay.Enqueue(i);
        if (!talking) StartCoroutine(Talk());
    }

    IEnumerator Talk()
    {
        talking = true;
        while (toSay.Count > 0) yield return new WaitForSeconds(Explain(toSay.Dequeue()));
        talking = false;
    }

    public void PulseLabel(int i) { if (steps[i].label && !pulsing.Contains(steps[i].label)) StartCoroutine(Pulse(steps[i].label)); }
    readonly System.Collections.Generic.HashSet<Transform> pulsing = new System.Collections.Generic.HashSet<Transform>();

    IEnumerator Run(int first)
    {
        running = true;
        if (feed) feed.Working();
        if (machineHum && !machineHum.isPlaying) { machineHum.loop = true; machineHum.Play(); }

        while (talking) yield return null;          // the last ingredient is still being explained
        for (int i = first; i < steps.Length; i++)
        {
            Begin(i);
            yield return new WaitForSeconds(Explain(i));
        }

        if (machineHum) machineHum.Stop();
        madeFood = true;
        if (feed) feed.Finished();
        if (TaskTracker.Instance && !string.IsNullOrEmpty(taskId)) TaskTracker.Instance.Complete(taskId);
        running = false;
    }

    // shows what this step does
    void Begin(int i)
    {
        var s = steps[i];
        if (s.effect) s.effect.SetActive(true);
        if (s.enableScripts != null)
            for (int k = 0; k < s.enableScripts.Length; k++)
            {
                var b = s.enableScripts[k];
                if (b) b.enabled = true;
                else Debug.LogWarning($"[Factory] Step {i + 1} ({s.name}): Enable Scripts element {k} is empty", this);
            }
        PulseLabel(i);
    }

    // says what this step does; returns how long to wait, so an explanation is never cut off
    float Explain(int i)
    {
        var s = steps[i];
        float wait = Mathf.Max(0.5f, s.duration);
        if (!s.narration) return wait;
        if (audioSrc) Narration.Play(audioSrc, s.narration);
        return Mathf.Max(wait, s.narration.length + 0.4f);
    }

    IEnumerator Pulse(Transform t)
    {
        pulsing.Add(t);
        Vector3 start = t.localScale;
        for (float x = 0; x < 1.2f; x += Time.deltaTime)
        {
            t.localScale = start * (1f + 0.15f * Mathf.Sin(x / 1.2f * Mathf.PI * 2f));
            yield return null;
        }
        t.localScale = start;
        pulsing.Remove(t);
    }
}
