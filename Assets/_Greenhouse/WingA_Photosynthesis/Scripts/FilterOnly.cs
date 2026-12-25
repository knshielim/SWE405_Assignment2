using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Lets only the coloured filters into the lamp's filter holder.
public class FilterOnly : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    public bool canProcess => isActiveAndEnabled;
    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => interactable.transform.GetComponent<LightFilter>();
    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => interactable.transform.GetComponent<LightFilter>();
}
