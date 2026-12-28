using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// The holder on the lamp head: a filter placed here colours the lamp's light.
[RequireComponent(typeof(XRSocketInteractor))]
public class LampFilterSocket : MonoBehaviour
{
    public LampBubbles lamp;
    public float placeWithin = 0.28f;        // a filter let go this close to the lamp snaps into it
    XRSocketInteractor socket;

    void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
        var only = GetComponent<FilterOnly>();
        if (only) { socket.hoverFilters.Add(only); socket.selectFilters.Add(only); }
    }
    void Start()
    {
        foreach (var filter in FindObjectsByType<LightFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (filter.TryGetComponent<XRGrabInteractable>(out var grab))
                grab.selectExited.AddListener(a => { if (!(a.interactorObject is XRSocketInteractor) && isActiveAndEnabled && gameObject.activeInHierarchy) StartCoroutine(PutOnLamp(grab)); });
    }

    // Works like the microscope: a filter let go near the lamp goes in, and the one before it goes back to its card.
    System.Collections.IEnumerator PutOnLamp(XRGrabInteractable filter)
    {
        yield return null;
        if (filter.isSelected) yield break;
        var holder = socket.attachTransform ? socket.attachTransform.position : transform.position;
        float off = (filter.transform.position - holder).magnitude;
        if (filter.TryGetComponent<SolidHold>(out var hold)) off = Mathf.Min(off, (hold.HandPlace - holder).magnitude);
        if (off > placeWithin) yield break;
        var manager = socket.interactionManager;
        if (socket.hasSelection) manager.SelectExit((IXRSelectInteractor)socket, socket.interactablesSelected[0]);
        manager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)filter);
    }

    void OnEnable() { socket.selectEntered.AddListener(In); socket.selectExited.AddListener(Out); }
    void OnDisable() { socket.selectEntered.RemoveListener(In); socket.selectExited.RemoveListener(Out); }

    void In(SelectEnterEventArgs a) { var f = a.interactableObject.transform.GetComponent<LightFilter>(); if (lamp) lamp.SetFilter(f); WingAFeedback.Buzz(0.4f, 0.08f); }
    void Out(SelectExitEventArgs a) { if (lamp) lamp.SetFilter(null); }
}
