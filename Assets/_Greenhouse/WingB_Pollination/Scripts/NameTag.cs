using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// A grabbable name tag ("Stigma", "Anther" ...) for the labelling game.
// Remembers which hand last held it, so the socket can buzz that hand.
[RequireComponent(typeof(ReturnHome))]
public class NameTag : MonoBehaviour
{
    public string tagId = "Stigma";          // must match LabelSocketChecker's Expected Id

    public IXRInteractor LastHand { get; private set; }
    public ReturnHome Home { get; private set; }

    void Awake()
    {
        Home = GetComponent<ReturnHome>();
        GetComponent<XRGrabInteractable>().selectEntered.AddListener(OnGrab);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        LastHand = args.interactorObject;
    }
}
