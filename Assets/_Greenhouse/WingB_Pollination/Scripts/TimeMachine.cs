using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// The Pollination Time Machine.
// Dial: an XR Knob (VRTemplateAssets). Its "On Value Change" event -> TimeMachine.SetDial (dynamic float).
// Lever/button: an XR Simple Interactable. Its "Select Entered" event -> TimeMachine.Travel.
// Each era is one parent object around the flower platform; travelling fades out, swaps era, fades in.
public class TimeMachine : MonoBehaviour
{
    [System.Serializable]
    public class Era
    {
        public string label = "TODAY";
        public GameObject root;                 // Era_Present, Era_Future, Era_Past
        public Color fogColor = new Color(0.8f, 0.85f, 0.9f);
        public float fogDensity = 0.01f;
        public Color sunColor = new Color(1f, 0.95f, 0.86f);
        public float sunIntensity = 1.5f;
        public AudioClip ambience;              // loops while you are in this era
        public AudioClip arrivalLine;           // narration when you arrive
        public UnityEvent onArrive;
    }

    public Era[] eras;                          // in dial order, left to right
    public int startEra = 1;                    // e.g. Past, PRESENT, Future

    [Header("Scene")]
    public Light sun;                           // the directional light (optional)
    public bool useFog = true;

    [Header("Pod")]
    public TMP_Text dialLabel;                  // shows the year the dial points at
    public AudioSource sfx;
    public AudioClip dialClickClip, whooshClip;
    public AudioSource ambienceSource;          // looping, 2D
    public AudioSource voice;
    public float fadeTime = 0.6f;

    public UnityEvent<int> onEraChanged;

    int current = -1, selected;
    bool travelling;

    public int CurrentEra => current;

    void Start()
    {
        selected = Mathf.Clamp(startEra, 0, eras.Length - 1);
        Apply(selected);
        UpdateLabel();
    }

    // Hook up to the knob's On Value Change (0..1).
    public void SetDial(float value)
    {
        int i = Mathf.Clamp(Mathf.RoundToInt(value * (eras.Length - 1)), 0, eras.Length - 1);
        if (i == selected) return;
        selected = i;
        if (sfx && dialClickClip) sfx.PlayOneShot(dialClickClip);
        UpdateLabel();
    }

    public void Travel()
    {
        if (travelling || selected == current) return;
        StartCoroutine(TravelRoutine(selected));
    }

    IEnumerator TravelRoutine(int target)
    {
        travelling = true;
        if (sfx && whooshClip) sfx.PlayOneShot(whooshClip);
        var fade = ScreenFade.Instance;
        if (fade) yield return fade.FadeTo(1f, fadeTime);
        Apply(target);
        yield return new WaitForSeconds(0.3f);
        if (fade) yield return fade.FadeTo(0f, fadeTime);
        var era = eras[target];
        if (voice && era.arrivalLine) BloomNarration.Play(voice, era.arrivalLine);
        travelling = false;
    }

    void Apply(int index)
    {
        current = index;
        for (int i = 0; i < eras.Length; i++)
            if (eras[i].root) eras[i].root.SetActive(i == index);

        var era = eras[index];
        if (useFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = era.fogColor;
            RenderSettings.fogDensity = era.fogDensity;
        }
        if (sun) { sun.color = era.sunColor; sun.intensity = era.sunIntensity; }
        if (ambienceSource)
        {
            ambienceSource.Stop();
            ambienceSource.clip = era.ambience;
            ambienceSource.loop = true;
            if (era.ambience) ambienceSource.Play();
        }
        era.onArrive.Invoke();
        onEraChanged.Invoke(index);
        UpdateLabel();
    }

    void UpdateLabel()
    {
        if (!dialLabel || eras.Length == 0) return;
        dialLabel.text = selected == current ? eras[selected].label : eras[selected].label + "\n<size=60%>Pull the lever</size>";
    }

    [ContextMenu("Test: Travel to next era")]
    void TestNext() { selected = (current + 1) % eras.Length; Travel(); }
}
