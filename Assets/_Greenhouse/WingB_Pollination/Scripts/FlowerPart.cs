using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A grabbable part of the giant flower (petal, sepal, anther, filament, stigma, style, ovary ...).
// Grab it: it glows, the info card shows its name and job, its voice line plays, the controller buzzes.
// Let go: ReturnHome flies it back. Inspecting "Parts Needed" different parts completes the "parts" task.
[RequireComponent(typeof(ReturnHome))]
public class FlowerPart : MonoBehaviour
{
    public string partName = "Stigma";
    [TextArea(2, 5)] public string job = "The sticky top of the pistil. It catches pollen.";
    public AudioClip voiceLine;
    public AudioSource voice;                 // one shared AudioSource for the flower is fine

    [Header("Glow")]
    public Color glowColor = new Color(1f, 0.95f, 0.6f);
    [Range(0, 1)] public float glowAmount = 0.45f;

    [Header("Task")]
    public int partsNeeded = 6;

    static readonly HashSet<string> inspected = new HashSet<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { inspected.Clear(); }

    public static int InspectedCount => inspected.Count;
    public static bool IsInspected(string name) => inspected.Contains(name);

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    Renderer[] renderers;
    MaterialPropertyBlock block;
    XRGrabInteractable grab;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrab);
        grab.selectExited.RemoveListener(OnRelease);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        SetGlow(true);
        Haptics.Tick(args.interactorObject);
        if (BloomInfoCard.Instance) BloomInfoCard.Instance.Show(partName, job, transform);

        bool all = false;
        if (!BloomLevel.Allows("parts")) { BloomLevel.NotYet(); return; }
        if (inspected.Add(partName) && inspected.Count == partsNeeded)
        {
            all = true;
            BloomTracker.Done("parts");
        }

        if (!BloomVoice.Exists) { if (voice && voiceLine) BloomNarration.Play(voice, voiceLine); }
        else if (all) BloomVoice.Say("Part_" + partName, "Right_Parts");
        else BloomVoice.Say("Part_" + partName);
    }

    void OnRelease(SelectExitEventArgs _) { SetGlow(false); }

    void SetGlow(bool on)
    {
        foreach (var r in renderers)
        {
            if (!on) { r.SetPropertyBlock(null); continue; }
            var mat = r.sharedMaterial;
            Color c = mat && mat.HasProperty(BaseColor) ? mat.GetColor(BaseColor) : Color.white;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, Color.Lerp(c, glowColor, glowAmount));
            r.SetPropertyBlock(block);
        }
    }
}
