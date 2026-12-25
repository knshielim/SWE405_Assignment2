using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Makes an interactable glow softly while a hand or ray points at it, with a small buzz (same as Wing C's NurseryGlow).
// Only materials with Emission switched on can glow; Bloom Lab > 1d switches it on for Wing B's own materials.
public class BloomGlow : MonoBehaviour
{
    public Renderer[] targets;
    public Color glow = new Color(0.32f, 0.22f, 0.05f);

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    XRBaseInteractable interactable;
    MaterialPropertyBlock block;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (targets == null || targets.Length == 0) targets = GetComponentsInChildren<MeshRenderer>();
        interactable = GetComponent<XRBaseInteractable>();
    }

    void OnEnable()
    {
        interactable.firstHoverEntered.AddListener(On);
        interactable.lastHoverExited.AddListener(Off);
    }

    void OnDisable()
    {
        interactable.firstHoverEntered.RemoveListener(On);
        interactable.lastHoverExited.RemoveListener(Off);
    }

    void On(HoverEnterEventArgs a)
    {
        if (a.interactorObject is XRSocketInteractor) return;
        Set(glow);
        Haptics.Tick(a.interactorObject);
    }

    void Off(HoverExitEventArgs _) { Set(Color.black); }

    // Added to the light the material already has, and to whatever colour another script gave it
    void Set(Color c)
    {
        foreach (var r in targets)
        {
            if (!r || !r.sharedMaterial || !r.sharedMaterial.HasProperty(Emission)) continue;
            r.GetPropertyBlock(block);
            block.SetColor(Emission, r.sharedMaterial.GetColor(Emission) + c);
            r.SetPropertyBlock(block);
        }
    }
}
