using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Press the button (XR Simple Interactable / poke button -> PlayTimelapse) to fast-forward 7 "days".
// Both beds start with the same small green plants. Under the grow light they grow and stay green;
// under the shade cloth they do not grow at all and their leaves slowly turn yellow.
public class SunShadeTimelapse : MonoBehaviour
{
    public PlantGrowth[] sunPlants, shadePlants;
    public float duration = 10f;
    public Color yellowLeaf = new Color(0.95f, 0.72f, 0.2f);
    public Light growLight;
    public AudioSource tickSound;

    [Header("Day sign")]
    public TMP_Text dayCounter;
    public TMP_Text message;
    public Image[] dayTicks;                 // one for each day
    [TextArea] public string startText = "Press the red button to fast-forward one week";
    [TextArea] public string runText = "Same plants, same soil, same water.\nOnly the light is different.";
    [TextArea] public string endText = "With light: tall and green.\nIn the shade: still small, and turning yellow.";

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    readonly List<(Renderer r, Color green)> leaves = new List<(Renderer, Color)>();
    MaterialPropertyBlock block;
    bool running;

    void Start()
    {
        block = new MaterialPropertyBlock();
        foreach (var p in shadePlants)
            foreach (var r in p.GetComponentsInChildren<Renderer>())
                if (r.name.StartsWith("Leaf") || (r.transform.parent && r.transform.parent.name.StartsWith("Leaf"))) leaves.Add((r, r.sharedMaterial.GetColor(BaseColor)));
        Day(1, 0);
        if (message) message.text = startText;
    }

    public void PlayTimelapse() { if (!running) StartCoroutine(Run()); }

    IEnumerator Run()
    {
        running = true;
        foreach (var p in sunPlants) p.ResetGrowth();
        foreach (var p in shadePlants) p.ResetGrowth();
        Yellow(0f);
        if (growLight) growLight.enabled = true;
        if (message) message.text = runText;
        int last = -1;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            foreach (var p in sunPlants) p.Grow(Time.deltaTime / duration);
            Yellow(Mathf.SmoothStep(0f, 1f, (t - 0.15f) / 0.85f));
            int day = Mathf.Min(7, Mathf.FloorToInt(t * 7f) + 1);
            if (day != last) { last = day; Day(day, day - 1); if (tickSound) tickSound.Play(); }
            yield return null;
        }
        foreach (var p in sunPlants) p.Grow(1f);
        Yellow(1f);
        Day(7, 7);
        if (message) message.text = endText;
        if (TaskTracker.Instance) TaskTracker.Instance.Complete("sunshade");
        running = false;
    }

    void Day(int day, int finished)
    {
        if (dayCounter) dayCounter.text = "Day " + day + " of 7";
        if (dayTicks != null) for (int i = 0; i < dayTicks.Length; i++) if (dayTicks[i]) dayTicks[i].enabled = i < finished;
    }

    void Yellow(float k)
    {
        foreach (var (r, green) in leaves)
        {
            if (!r) continue;
            block.SetColor(BaseColor, Color.Lerp(green, yellowLeaf, k));
            r.SetPropertyBlock(block);
        }
    }
}
