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
    XRSocketInteractor socket;

    void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
        var only = GetComponent<FilterOnly>();
        if (only) { socket.hoverFilters.Add(only); socket.selectFilters.Add(only); }
    }
    void OnEnable() { socket.selectEntered.AddListener(In); socket.selectExited.AddListener(Out); }
    void OnDisable() { socket.selectEntered.RemoveListener(In); socket.selectExited.RemoveListener(Out); }

    void In(SelectEnterEventArgs a) { var f = a.interactableObject.transform.GetComponent<LightFilter>(); if (lamp) lamp.SetFilter(f); WingAFeedback.Buzz(0.4f, 0.08f); }
    void Out(SelectExitEventArgs a) { if (lamp) lamp.SetFilter(null); }
}
