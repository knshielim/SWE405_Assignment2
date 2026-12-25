using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A grabbable part of the giant flower (petal, sepal, anther, filament, stigma, style, ovary ...).
// Grab it: it glows, the info card shows its name and job, its voice line plays, the controller buzzes.
// Let go: ReturnHome flies it back, and this part (every petal, for a petal) turns grey, so the player sees which ones are done.
// When all are done, the whole flower gets its colours back. Inspecting "Parts Needed" different parts completes the "parts" task.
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
    static readonly HashSet<string> finished = new HashSet<string>();       // inspected and let go: these are grey
    static readonly List<FlowerPart> all = new List<FlowerPart>();
    static readonly Color Grey = new Color(0.56f, 0.56f, 0.54f);
    static Material greyLook;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { inspected.Clear(); finished.Clear(); all.Clear(); greyLook = null; }

    public static int InspectedCount => inspected.Count;
    public static bool IsInspected(string name) => inspected.Contains(name);

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    Renderer[] renderers;
    MeshRenderer[] models;
    Material[][] colours;                    // the normal materials of the models
    bool isGrey;
    MaterialPropertyBlock block;
    XRGrabInteractable grab;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        models = GetComponentsInChildren<MeshRenderer>();
        colours = System.Array.ConvertAll(models, m => m.sharedMaterials);
    }

    void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
        all.Add(this);
        ShowDone();
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrab);
        grab.selectExited.RemoveListener(OnRelease);
        all.Remove(this);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        ShowDone();                              // a grey part has its own colours while it is in the hand
        SetGlow(true);
        Haptics.Tick(args.interactorObject);
        if (BloomInfoCard.Instance) BloomInfoCard.Instance.Show(partName, job, transform);

        bool complete = false;
        if (!BloomLevel.Allows("parts")) { BloomLevel.NotYet(); return; }
        if (inspected.Add(partName) && inspected.Count == partsNeeded)
        {
            complete = true;
            BloomTracker.Done("parts");
            foreach (var p in all) p.ShowDone();     // all colours back
        }

        if (!BloomVoice.Exists) { if (voice && voiceLine) BloomNarration.Play(voice, voiceLine); }
        else if (complete) BloomVoice.Say("Part_" + partName, "Right_Parts");
        else BloomVoice.Say("Part_" + partName);
    }

    void OnRelease(SelectExitEventArgs _)
    {
        SetGlow(false);
        if (!inspected.Contains(partName)) return;       // picked up before the task started
        finished.Add(partName);
        foreach (var p in all) if (p.partName == partName) p.ShowDone();
    }

    void ShowDone()
    {
        bool grey = finished.Contains(partName) && inspected.Count < partsNeeded && !grab.isSelected;
        if (grey == isGrey) return;
        isGrey = grey;
        for (int i = 0; i < models.Length; i++)
            if (models[i]) models[i].sharedMaterials = grey ? System.Array.ConvertAll(colours[i], GreyOf) : colours[i];
    }

    // Tinting would only make the colours darker, so grey needs a material without the colour picture
    static Material GreyOf(Material from)
    {
        if (greyLook || !from) return greyLook;
        greyLook = new Material(from) { name = "Done Part (grey)" };
        if (greyLook.HasProperty("_BaseMap")) greyLook.SetTexture("_BaseMap", null);
        if (greyLook.HasProperty(BaseColor)) greyLook.SetColor(BaseColor, Grey);
        return greyLook;
    }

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
