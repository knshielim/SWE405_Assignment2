using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Plant rack task: the plants on the dark bottom shelf are pale. The player moves them to the empty
// places on the sunny shelf, where they turn green. When enough of them are green, the task is done.
public class RackLight : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    public XRSocketInteractor[] places;      // the empty places on the sunny shelf
    public GameObject[] rings;               // glowing ring on each place, hidden while a plant stands there
    public RackPlant[] plants;
    public string taskId = "rack";
    public int plantsNeeded = 3;
    public TMP_Text sign;
    [TextArea] public string startText = "Too dark down here! Move the pale plants up into the light.";
    [TextArea] public string doneText = "Green again! Light lets leaves make chlorophyll.";
    public AudioSource sfx;
    public AudioClip placeClip, greenClip;

    public bool canProcess => isActiveAndEnabled;
    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => interactable.transform.GetComponent<RackPlant>();
    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => interactable.transform.GetComponent<RackPlant>();

    void Awake()
    {
        foreach (var p in places)
        {
            p.hoverFilters.Add(this);
            p.selectFilters.Add(this);
            p.selectEntered.AddListener(Placed);
            p.selectExited.AddListener(Taken);
        }
        foreach (var p in plants) p.TurnedGreen += Green;
        Write();
    }

    void Placed(SelectEnterEventArgs a) { Set(a.interactorObject, a.interactableObject, true); if (sfx && placeClip) sfx.PlayOneShot(placeClip); }
    void Taken(SelectExitEventArgs a) { Set(a.interactorObject, a.interactableObject, false); }

    void Set(IXRSelectInteractor place, IXRSelectInteractable plant, bool there)
    {
        var p = plant.transform.GetComponent<RackPlant>();
        if (p) p.inLight = there;
        int i = System.Array.IndexOf(places, place as XRSocketInteractor);
        if (i >= 0 && i < rings.Length && rings[i]) rings[i].SetActive(!there);
    }

    void Green(RackPlant p)
    {
        if (sfx && greenClip) sfx.PlayOneShot(greenClip);
        Write();
        if (plants.Count(x => x.IsGreen) >= plantsNeeded && TaskTracker.Instance) TaskTracker.Instance.Complete(taskId);
    }

    void Write()
    {
        if (!sign) return;
        int n = plants.Count(x => x.IsGreen);
        sign.text = n >= plantsNeeded ? doneText : n == 0 ? startText : n + " of " + plantsNeeded + " plants are green again. Keep going!";
    }
}
