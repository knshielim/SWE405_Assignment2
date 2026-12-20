using System.Collections;
using UnityEngine;

// Photosynthesis factory: press the start button -> plays the process step by step.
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

    bool running;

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
        if (!running) StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        running = true;
        if (machineHum && !machineHum.isPlaying) { machineHum.loop = true; machineHum.Play(); }

        for (int i = 0; i < steps.Length; i++)
        {
            var s = steps[i];
            Debug.Log($"[Factory] Step {i + 1}: {s.name}");

            if (s.effect) s.effect.SetActive(true);

            if (s.enableScripts != null)
            {
                for (int k = 0; k < s.enableScripts.Length; k++)
                {
                    var b = s.enableScripts[k];
                    if (b) b.enabled = true;
                    else Debug.LogWarning($"[Factory] Step {i + 1} ({s.name}): Enable Scripts element {k} is empty", this);
                }
            }

            if (s.narration && audioSrc) Narration.Play(audioSrc, s.narration);
            if (s.label) StartCoroutine(Pulse(s.label));

            yield return new WaitForSeconds(Mathf.Max(0.5f, s.duration));
        }

        if (machineHum) machineHum.Stop();
        if (TaskTracker.Instance && !string.IsNullOrEmpty(taskId)) TaskTracker.Instance.Complete(taskId);
        running = false;
    }

    IEnumerator Pulse(Transform t)
    {
        Vector3 start = t.localScale;
        for (float x = 0; x < 1.2f; x += Time.deltaTime)
        {
            t.localScale = start * (1f + 0.15f * Mathf.Sin(x / 1.2f * Mathf.PI * 2f));
            yield return null;
        }
        t.localScale = start;
    }
}
