using System.Collections;
using UnityEngine;

// Photosynthesis factory: press the start button -> plays the process step by step.
// Each step highlights one label, plays an optional narration clip, and switches on its effect.
public class FactoryController : MonoBehaviour
{
    [System.Serializable] public class Step
    {
        public string name;                 // "Sunlight", "Water in", ...
        public GameObject effect;           // object shown only from this step (rays, crates, oxygen bubbles)
        public Behaviour[] enableScripts;   // scripts switched on at this step (e.g. Spinner on the fan, UVScroll on the pipe)
        public Transform label;             // label to pulse
        public AudioClip narration;
        public float duration = 3f;
    }
    public Step[] steps;
    public AudioSource audioSrc;
    public AudioSource machineHum;
    bool running;

    void Start()
    {
        foreach (var s in steps)
        {
            if (s.effect) s.effect.SetActive(false);
            if (s.enableScripts != null) foreach (var b in s.enableScripts) if (b) b.enabled = false;
        }
    }

    public void StartFactory() { if (!running) StartCoroutine(Run()); }

    IEnumerator Run()
    {
        running = true;
        if (machineHum) machineHum.Play();
        foreach (var s in steps)
        {
            if (s.effect) s.effect.SetActive(true);
            if (s.enableScripts != null) foreach (var b in s.enableScripts) if (b) b.enabled = true;
            if (s.narration && audioSrc) Narration.Play(audioSrc, s.narration);
            float t = 0; Vector3 baseScale = s.label ? s.label.localScale : Vector3.one;
            while (t < s.duration)
            {
                if (s.label) s.label.localScale = baseScale * (1f + 0.15f * Mathf.Sin(t * 8f));
                t += Time.deltaTime; yield return null;
            }
            if (s.label) s.label.localScale = baseScale;
        }
        if (TaskTracker.Instance) TaskTracker.Instance.Complete("factory");
        running = false;                    // effects stay on so the factory keeps "running"
    }
}
