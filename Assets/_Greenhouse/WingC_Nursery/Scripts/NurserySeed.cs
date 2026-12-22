using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// A seed that can be taken from a cabinet drawer. Wing B's ReturnHome brings it back when it is dropped.
// "home" is the seed's parent: moving it changes where the seed flies back to (drawer first, brass dish later).
[RequireComponent(typeof(ReturnHome))]
public class NurserySeed : MonoBehaviour
{
    public string kind = "Sunflower";
    public Transform home;
    public NurseryLevel level;
    public IXRInteractor LastHand { get; private set; }

    void Awake()
    {
        GetComponent<XRGrabInteractable>().selectEntered.AddListener(a =>
        {
            if (a.interactorObject is XRSocketInteractor) return;
            LastHand = a.interactorObject;
            level.SeedTaken(this);
        });
    }
}
