using UnityEngine;

// Connect the VR template's XRKnob "On Value Change" (0..1) to SetValue.
// Sends the CO2 level to the experiment, turns the gauge needle, and shows gas flowing into the chamber.
public class ValveControl : MonoBehaviour
{
    public LampBubbles experiment;
    public Transform gaugeNeedle;
    public float needleMinAngle = -120f, needleMaxAngle = 120f;
    public AudioSource hiss;
    public ParticleSystem gasFlow;          // optional: faint particles where the hose enters the chamber
    public float maxGasRate = 15f;

    Quaternion needleBase;   // the needle pivot's own rotation, kept so it still faces out of the gauge

    void Awake() { if (gaugeNeedle) needleBase = gaugeNeedle.localRotation; }
    void Start() { SetValue(0f); }

    public void SetValue(float v)
    {
        if (experiment) experiment.SetCO2(v);
        if (gaugeNeedle) gaugeNeedle.localRotation = needleBase * Quaternion.Euler(0, 0, Mathf.Lerp(needleMinAngle, needleMaxAngle, v));
        if (hiss)
        {
            hiss.volume = v * 0.5f;
            if (v > 0.05f && !hiss.isPlaying) hiss.Play();
            if (v <= 0.05f && hiss.isPlaying) hiss.Stop();
        }
        if (gasFlow)
        {
            var em = gasFlow.emission; em.rateOverTime = v * maxGasRate;
            if (v > 0.05f && !gasFlow.isPlaying) gasFlow.Play();
        }
    }
}
