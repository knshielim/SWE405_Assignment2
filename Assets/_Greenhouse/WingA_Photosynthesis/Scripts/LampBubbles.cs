using TMPro;
using UnityEngine;

// Pondweed experiment: the closer the (grabbable) lamp is to the beaker, the faster the bubbles.
// CO2 valve (ValveControl) also scales the rate. Lamp switch -> ToggleLamp().
public class LampBubbles : MonoBehaviour
{
    public Transform lampHead;              // the grabbable lamp (XR Grab Interactable)
    public Transform beaker;                // pondweed beaker
    public Light lampLight;
    public ParticleSystem[] bubbles;        // funnel tube bubbles + chamber oxygen tube bubbles
    public TMP_Text readout;                // e.g. on the clipboard: "Bubbles / min: 42"
    public AudioSource bubbleLoop;

    [Range(0, 1)] public float co2Level = 0.5f;
    public float maxRate = 25f;             // particles per second at best conditions
    public float nearDist = 0.15f, farDist = 1.2f;
    public bool lampOn = true;

    float bestRateSeen;

    public void ToggleLamp() { lampOn = !lampOn; if (lampLight) lampLight.enabled = lampOn; }
    public void SetCO2(float v) { co2Level = Mathf.Clamp01(v); }

    void Update()
    {
        float d = Vector3.Distance(lampHead.position, beaker.position);
        float light01 = lampOn ? 1f - Mathf.InverseLerp(nearDist, farDist, d) : 0.05f;
        float rate = maxRate * light01 * Mathf.Lerp(0.15f, 1f, co2Level);

        foreach (var ps in bubbles) { var em = ps.emission; em.rateOverTime = rate; }
        if (bubbleLoop) bubbleLoop.volume = Mathf.Clamp01(rate / maxRate);
        if (readout) readout.text = $"Light: {Mathf.RoundToInt(light01 * 100)}%\nCO₂: {Mathf.RoundToInt(co2Level * 100)}%\nBubbles / min: {Mathf.RoundToInt(rate * 60f / 4f)}";

        bestRateSeen = Mathf.Max(bestRateSeen, rate);
        if (bestRateSeen > maxRate * 0.8f && TaskTracker.Instance) TaskTracker.Instance.Complete("lamp");
    }
}
