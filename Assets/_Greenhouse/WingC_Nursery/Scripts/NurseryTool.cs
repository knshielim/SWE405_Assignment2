using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Part 2: something the player holds and uses on a plant (spray bottle, trowel, cures). Wing B's ReturnHome brings it back when it is let go.
// It works by itself as soon as its tip is at the right place, so no extra button is needed.
[RequireComponent(typeof(ReturnHome))]
public abstract class NurseryTool : MonoBehaviour
{
    public NurseryLevel level;
    public string task;
    public Transform tip;
    public Vector4[] solid;                  // balls (place and radius) that stay outside tables and walls

    public IXRInteractor LastHand { get; private set; }
    public bool Held => grab && grab.isSelected;
    protected XRGrabInteractable grab;
    public virtual float SnapRange => 0.25f;      // mouse mode: how close the player has to point

    // Where the tip is useful right now. Mouse mode uses this too.
    public abstract void Places(List<Vector3> list);

    protected virtual void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(a =>
        {
            LastHand = a.interactorObject;
            if (!level.IsNow(task) && !level.tracker.IsDone(task)) level.NotYet();
        });
    }
}
