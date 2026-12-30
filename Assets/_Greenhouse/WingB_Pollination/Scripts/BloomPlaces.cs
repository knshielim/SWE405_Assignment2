using System.Collections.Generic;
using UnityEngine;

// Tells Mouse Mode where a Wing B thing can go: the bee to the next flower.
// Seeds and name tags give no places, because they jump by themselves (BloomSeedSnap, BloomTagSnap). They still need this,
// or Mouse Mode would pull them to the holders of the other wings. BloomLevel adds it when the game starts.
public class BloomPlaces : MonoBehaviour, IHasPlaces
{
    PollenCarrier bee;
    PollenSpot[] spots;

    void Awake()
    {
        bee = GetComponent<PollenCarrier>();
        if (bee) spots = FindObjectsByType<PollenSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    public void Places(List<Vector3> list)
    {
        if (bee)
        {
            var next = bee.HasPollen ? PollenSpot.Kind.Stigma : PollenSpot.Kind.DonorAnther;
            foreach (var s in spots) if (s && s.kind == next) list.Add(s.transform.position);
        }
    }
}
