using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Put on a label socket and add it to the socket's Starting Hover Filters and Starting Select Filters.
// The socket then only reacts to name tags, never to petals, the bee or anything else nearby.
public class NameTagOnlyFilter : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    public bool canProcess => isActiveAndEnabled;

    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) =>
        interactable.transform.GetComponent<NameTag>() != null;

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) =>
        interactable.transform.GetComponent<NameTag>() != null;
}
