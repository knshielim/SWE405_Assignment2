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

    // A holder may only take a tag that the player is holding or has just let go of,
    // never one that is flying back to the tray (it can pass right through other holders).
    public bool CanBePlaced => held || Time.time < letGoAt + Home.delay || Time.frameCount <= letGoFrame + 2;
    bool held;
    float letGoAt = -10f;
    int letGoFrame = -10;

    // A wrong tag: no holder takes it until the player picks it up again
    public void Reject() { letGoAt = -10f; letGoFrame = -10; }

    void Awake()
    {
        Home = GetComponent<ReturnHome>();
        var grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnLetGo);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        LastHand = args.interactorObject;
        held = true;
    }

    void OnLetGo(SelectExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        held = false;
        letGoAt = Time.time;
        letGoFrame = Time.frameCount;
    }
}
