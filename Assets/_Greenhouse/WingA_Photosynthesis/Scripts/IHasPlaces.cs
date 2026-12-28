using System.Collections.Generic;
using UnityEngine;

// Something that can be put in certain places. Mouse Mode uses this to help with aiming on a flat screen.
public interface IHasPlaces
{
    void Places(List<Vector3> list);
}
