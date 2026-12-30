using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Makes an interactable glow softly while a hand or ray points at it, with a small buzz (Wing B's Haptics).
// ini bikin benda nyala pas ditunjuk
public class NurseryGlow : MonoBehaviour
{
    public Renderer[] targets;
    public Color glow = new Color(0.32f, 0.22f, 0.05f);

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    XRBaseInteractable interactable;
    MaterialPropertyBlock block;

    // buat nyari bagian yang mau dinyalain
    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (targets == null || targets.Length == 0) targets = GetComponentsInChildren<MeshRenderer>();
        interactable = GetComponent<XRBaseInteractable>();
    }
    // mulai dengerin tangan nunjuk atau engga
    void OnEnable() { interactable.firstHoverEntered.AddListener(On); interactable.lastHoverExited.AddListener(Off); }
    // berhenti, cahayanya dimatiin
    void OnDisable() { interactable.firstHoverEntered.RemoveListener(On); interactable.lastHoverExited.RemoveListener(Off); Set(Color.black); }

    // ditunjuk: nyala + getar dikit
    void On(HoverEnterEventArgs a) { if (a.interactorObject is XRSocketInteractor) return; Set(glow); Haptics.Tick(a.interactorObject); }
    // ga ditunjuk lagi: mati
    void Off(HoverExitEventArgs a) { Set(Color.black); }
    // the glow is added to whatever light the material already has, so signs stay lit afterwards
    // buat ganti warna cahayanya
    void Set(Color c) { foreach (var r in targets) if (r) { r.GetPropertyBlock(block); block.SetColor(Emission, r.sharedMaterial.GetColor(Emission) + c); r.SetPropertyBlock(block); } }
}
