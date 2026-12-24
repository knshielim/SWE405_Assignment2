using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Lets a socket take only one kind of object: seeds in the seed lift, plant pots on the plinths.
public class NurserySocketFilter : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    public enum Kind { Seed, PlantPot }
    public Kind accepts;

    public bool canProcess => isActiveAndEnabled;
    void Awake() { var s = GetComponent<XRSocketInteractor>(); s.hoverFilters.Add(this); s.selectFilters.Add(this); }

    public bool Process(IXRHoverInteractor a, IXRHoverInteractable b) => Fits(b.transform);
    public bool Process(IXRSelectInteractor a, IXRSelectInteractable b) => Fits(b.transform);
    bool Fits(Transform t) => accepts == Kind.Seed ? t.GetComponent<NurserySeed>() : t.GetComponent<NameTag>();
}
