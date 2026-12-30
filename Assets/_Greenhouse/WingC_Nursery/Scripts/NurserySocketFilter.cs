using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Lets a socket take only one kind of object: seeds in the seed lift, plant pots on the plinths.
// ini nyaring, tempat biji cuma nerima biji, tempat pot cuma nerima pot
public class NurserySocketFilter : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    public enum Kind { Seed, PlantPot }
    public Kind accepts;

    public bool canProcess => isActiveAndEnabled;
    // buat masang filternya ke socket
    void Awake() { var s = GetComponent<XRSocketInteractor>(); s.hoverFilters.Add(this); s.selectFilters.Add(this); }

    // dicek pas barangnya baru dideketin
    public bool Process(IXRHoverInteractor a, IXRHoverInteractable b) => Fits(b.transform);
    // dicek pas barangnya mau ditaruh
    public bool Process(IXRSelectInteractor a, IXRSelectInteractable b) => Fits(b.transform);
    // cocok apa engga
    bool Fits(Transform t) => accepts == Kind.Seed ? t.GetComponent<NurserySeed>() : t.GetComponent<NameTag>();
}
