using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// The grow lamp lever. Before it is used the lamp above the growth bench is off.
// ini tuas buat nyalain lampu tanaman
public class NurseryLever : MonoBehaviour
{
    public NurseryLevel level;
    public Transform arm;
    public Light[] lamps;
    public Renderer[] lampLenses;
    public float offAngle = -35f, onAngle = 35f;
    public AudioSource sfx;
    public AudioClip clickClip;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");
    float[] full;
    bool on;

    // awalnya lampu mati
    void Awake()
    {
        full = new float[lamps.Length];
        for (int i = 0; i < lamps.Length; i++) { full[i] = lamps[i].intensity; lamps[i].enabled = false; }
        Lens(0f);
        GetComponent<XRSimpleInteractable>().selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Pull(); });
    }

    // jalan pas tuas ditarik
    public void Pull()
    {
        if (on) return;
        if (!level.LampAllowed()) return;
        on = true;
        if (sfx && clickClip) sfx.PlayOneShot(clickClip);
        StartCoroutine(TurnOn());
    }
    // tuas gerak, lampu nyala pelan-pelan
    IEnumerator TurnOn()
    {
        foreach (var l in lamps) l.enabled = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            arm.localRotation = Quaternion.Euler(Mathf.Lerp(offAngle, onAngle, t), 0f, 0f);
            for (int i = 0; i < lamps.Length; i++) lamps[i].intensity = full[i] * t;
            Lens(t); yield return null;
        }
        level.LampOn();
    }
    // buat ngatur terangnya kaca lampu
    void Lens(float t)
    {
        var b = new MaterialPropertyBlock();
        foreach (var r in lampLenses) { r.GetPropertyBlock(b); b.SetColor(BaseColor, Color.Lerp(new Color(0.35f, 0.34f, 0.31f), new Color(1f, 0.9f, 0.7f), t)); b.SetColor(Emission, new Color(1f, 0.78f, 0.45f) * (t * 1.8f)); r.SetPropertyBlock(b); }
    }
}
