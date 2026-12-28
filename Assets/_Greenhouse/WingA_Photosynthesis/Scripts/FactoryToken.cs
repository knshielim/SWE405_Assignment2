using System.Collections.Generic;
using UnityEngine;

// One of the things on the shelf in front of the chloroplast factory (sunlight, carbon dioxide, water, oxygen).
// The FactoryFeed decides whether it belongs in the opening where it is let go.
public class FactoryToken : MonoBehaviour, IHasPlaces
{
    public FactoryFeed feed;
    public string title = "Water";
    public void Places(List<Vector3> list) { if (feed) feed.Openings(list); }
}
