using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// A seed that can be taken from a cabinet drawer. Wing B's ReturnHome brings it back when it is dropped.
// "home" is the seed's parent: moving it changes where the seed flies back to (drawer first, brass dish later).
// ini bijinya yang bisa diambil dari laci
[RequireComponent(typeof(ReturnHome))]
public class NurserySeed : MonoBehaviour
{
    public string kind = "Sunflower";
    // tempat biji balik kalo dilepas
    public Transform home;
    public NurseryLevel level;
    public IXRInteractor LastHand { get; private set; }

    public const float Size = NurseryTank.SeedLength / 0.15f;      // the seed models are 15 cm long, far too big for a seed
    const float Touch = 0.06f;             // the area to grab stays larger than the seed, so it is still easy to pick up

    // buat ngecilin biji, tapi area pegangnya tetep gede biar gampang diambil
    public void ApplySize()
    {
        transform.localScale = Vector3.one * Size;
        if (TryGetComponent<SphereCollider>(out var area)) area.radius = Touch / Size;
    }

    // pas biji diambil, lapor ke NurseryLevel
    void Awake()
    {
        ApplySize();
        GetComponent<XRGrabInteractable>().selectEntered.AddListener(a =>
        {
            if (a.interactorObject is XRSocketInteractor) return;
            LastHand = a.interactorObject;
            level.SeedTaken(this);
        });
    }
}
