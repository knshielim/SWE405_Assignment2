using System.Collections.Generic;
using UnityEngine;

// Tells Mouse Mode where a Wing B thing can go: a name tag to a free spot, the bee to the next flower. (Seeds jump onto their plates by themselves: BloomSeedSnap.)
// All possible places are given, not only the right one. BloomLevel adds this when the game starts.
public class BloomPlaces : MonoBehaviour, IHasPlaces
{
    LabelSocketChecker labels;
    PollenCarrier bee;
    PollenSpot[] spots;

    void Awake()
    {
        bee = GetComponent<PollenCarrier>();
        if (bee) spots = FindObjectsByType<PollenSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        else if (GetComponent<NameTag>()) labels = FindFirstObjectByType<LabelSocketChecker>(FindObjectsInactive.Include);
    }

    public void Places(List<Vector3> list)
    {
        if (bee)
        {
            var next = bee.HasPollen ? PollenSpot.Kind.Stigma : PollenSpot.Kind.DonorAnther;
            foreach (var s in spots) if (s && s.kind == next) list.Add(s.transform.position);
        }
        if (labels) foreach (var s in labels.slots) if (s.socket.socketActive && !s.socket.hasSelection) list.Add(s.socket.attachTransform ? s.socket.attachTransform.position : s.socket.transform.position);
    }
}
