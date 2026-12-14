using UnityEngine;

// Connect the VR template's XRKnob "On Value Change" (0..1) to SetValue.
// Optional: rotates a gauge needle on the CO2 tank.
public class ValveControl : MonoBehaviour
{
    public LampBubbles experiment;
    public Transform gaugeNeedle;
    public float needleMinAngle = -120f, needleMaxAngle = 120f;
    public AudioSource hiss;

    public void SetValue(float v)
    {
        if (experiment) experiment.SetCO2(v);
        if (gaugeNeedle) gaugeNeedle.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(needleMinAngle, needleMaxAngle, v));
        if (hiss) { hiss.volume = v * 0.5f; if (!hiss.isPlaying && v > 0.05f) hiss.Play(); }
    }
}
