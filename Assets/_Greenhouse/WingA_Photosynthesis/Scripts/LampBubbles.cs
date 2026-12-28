using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Photosynthesis experiment: plant in a glass chamber, a desk lamp that slides along the table,
// and a CO2 tank valve. O2 bubbles rise in the tube faster with more light (lamp on and closer)
// and more CO2 (valve open). The clipboard shows the live readings.
public class LampBubbles : MonoBehaviour
{
    [Header("Objects")]
    public Transform lampHead;              // the lamp's head (the bulb end)
    public Transform beaker;                // the plant / glass chamber the lamp shines on
    public Transform rulerZero;             // optional: the ruler's 0 cm mark; distance is measured from here
    public Transform rulerFifty;            // optional: the ruler's 50 cm mark; makes the reading match the ruler at any size
    public Light lampLight;
    public ParticleSystem[] bubbles;        // O2 tube bubbles (add more if you like)
    public TMP_Text readout;                // clipboard text
    public AudioSource bubbleLoop;
    public AudioSource clickSound;          // optional: lamp switch click

    [Header("Experiment")]
    [Range(0, 1)] public float co2Level = 0f;   // set by the valve
    public float co2Baseline = 0f;          // 0 = no bubbles at all with the valve closed
    public float maxRate = 25f;             // bubble particles per second at the best result
    // Bubbles per minute at each lamp distance with the CO2 valve fully open (same as the clipboard table)
    public float[] distancesCm = { 10, 20, 30, 40, 50 };
    public float[] bubblesPerMin = { 42, 29, 18, 11, 6 };
    public bool lampOn = false;             // starts off; the button turns it on

    [Header("Coloured filters (Level 2)")]
    public Color whiteLight = Color.white;  // the lamp's colour with no filter
    public float minSecondsPerColour = 2f;  // how long a colour must shine (lamp on, CO2 open) to count as tested
    LightFilter filter;                     // the filter on the lamp now (null = white light)
    readonly System.Collections.Generic.Dictionary<string, float> tested = new System.Collections.Generic.Dictionary<string, float>();
    public string[] coloursToTest = { "Red", "Blue", "Green" };

    [Header("Events (e.g. for VoiceHints.MarkDone)")]
    public UnityEvent onLampTurnedOn;       // first time the lamp is switched on
    public UnityEvent onCO2Opened;          // first time the valve is opened past 30%
    public UnityEvent onLampMoved;          // first time the lamp is slid more than 3 cm

    float bestRateSeen, startCm = -1f;
    bool saidOn, saidCO2, saidMoved;

    void Start() { if (lampLight) { lampLight.enabled = lampOn; whiteLight = lampLight.color; } }

    // called by the filter socket on the lamp head
    public void SetFilter(LightFilter f)
    {
        filter = f;
        if (lampLight) lampLight.color = f ? f.lightColour : whiteLight;
        if (clickSound) clickSound.Play();
    }
    // the readings of this moment, for the large clipboard sheet
    public float DistanceCm { get; private set; }
    public float BubblesPerMinute { get; private set; }
    public string LightName => filter ? filter.colourName : "White";

    public void ToggleLamp()
    {
        lampOn = !lampOn;
        if (lampLight) lampLight.enabled = lampOn;
        if (clickSound) clickSound.Play();
        if (lampOn && !saidOn) { saidOn = true; onLampTurnedOn.Invoke(); }
    }

    public void SetCO2(float v)
    {
        co2Level = Mathf.Clamp01(v);
        if (co2Level > 0.3f && !saidCO2) { saidCO2 = true; onCO2Opened.Invoke(); }
    }

    void Update()
    {
        float cm;
        if (rulerZero && rulerFifty)
        {
            // Read the distance off the ruler itself, so it matches its marks even if the ruler isn't real-world size
            Vector3 along = rulerFifty.position - rulerZero.position;
            float t = Vector3.Dot(lampHead.position - rulerZero.position, along) / Mathf.Max(0.0001f, along.sqrMagnitude);
            cm = Mathf.Max(0f, t * 50f);
        }
        else
        {
            Vector3 from = rulerZero ? rulerZero.position : beaker.position;
            Vector3 flat = lampHead.position - from; flat.y = 0f;
            cm = flat.magnitude * 100f;
        }
        if (startCm < 0f) startCm = cm;
        if (!saidMoved && Mathf.Abs(cm - startCm) > 3f) { saidMoved = true; onLampMoved.Invoke(); }

        float co2Factor = Mathf.Lerp(co2Baseline, 1f, co2Level);
        float filterFactor = filter ? filter.photosynthesisFactor : 1f;
        float perMin = lampOn ? FromTable(cm) * co2Factor * filterFactor : 0f;
        DistanceCm = cm;
        BubblesPerMinute = perMin;

        // the coloured light test: each colour must shine with the CO2 open for a moment
        if (filter && lampOn && co2Level > 0.3f)
        {
            tested.TryGetValue(filter.colourName, out var secs);
            tested[filter.colourName] = secs + Time.deltaTime;
            bool all = true;
            foreach (var c in coloursToTest) { tested.TryGetValue(c, out var s2); if (s2 < minSecondsPerColour) all = false; }
            if (all && TaskTracker.Instance) TaskTracker.Instance.Complete("colour");
        }
        float best = bubblesPerMin.Length > 0 ? bubblesPerMin[0] : 1f;
        float rate = maxRate * perMin / best;

        foreach (var ps in bubbles) { if (!ps) continue; var em = ps.emission; em.rateOverTime = rate; }
        if (bubbleLoop) bubbleLoop.volume = Mathf.Clamp01(rate / maxRate);

        if (readout)
            readout.text =
                $"Lamp: {(lampOn ? "ON" : "OFF")}  ·  {LightName} light\n" +
                $"Distance: {Mathf.RoundToInt(cm)} cm\n" +
                $"CO₂ valve: {Mathf.RoundToInt(co2Level * 100f)}%\n" +
                $"O₂ bubbles / min: {Mathf.RoundToInt(perMin)}";

        bestRateSeen = Mathf.Max(bestRateSeen, rate);
        if (bestRateSeen > maxRate * 0.8f && TaskTracker.Instance) TaskTracker.Instance.Complete("lamp");
    }

    // Straight-line between the table rows; closer than the first row uses the first value
    float FromTable(float cm)
    {
        int n = Mathf.Min(distancesCm.Length, bubblesPerMin.Length);
        if (n == 0) return 0f;
        if (cm <= distancesCm[0]) return bubblesPerMin[0];
        for (int i = 1; i < n; i++)
            if (cm <= distancesCm[i])
                return Mathf.Lerp(bubblesPerMin[i - 1], bubblesPerMin[i], Mathf.InverseLerp(distancesCm[i - 1], distancesCm[i], cm));
        return bubblesPerMin[n - 1];
    }
}
