using UnityEngine;

// Marks a place the bee can touch. Needs a Collider with Is Trigger ON.
//  Donor Anther: on ANOTHER flower (in a flower bed). The bee picks up pollen here.
//  Own Anther:   the giant flower's own anthers. Gives the "find another flower" hint.
//  Stigma:       the giant flower's stigma. Pollen is delivered here and fertilisation starts.
[RequireComponent(typeof(Collider))]
public class PollenSpot : MonoBehaviour
{
    public enum Kind { DonorAnther, OwnAnther, Stigma }
    public Kind kind = Kind.DonorAnther;
    public FertilisationSequence flower;    // only needed on the Stigma

    void Reset() { GetComponent<Collider>().isTrigger = true; }
}
