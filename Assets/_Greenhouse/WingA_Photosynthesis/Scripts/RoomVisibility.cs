using UnityEngine;

// The headset assembly rooms are far away from the greenhouse, but the camera can still see that far.
// This keeps a room from being drawn until the player is actually in it.
public class RoomVisibility : MonoBehaviour
{
    public float distance = 25f;      // the rooms are 40 m apart

    Renderer[] parts;
    bool shown = true;

    void Start()
    {
        parts = GetComponentsInChildren<Renderer>(true);
        Show(false);
    }

    void LateUpdate()
    {
        if (!Camera.main) return;
        bool near = (Camera.main.transform.position - transform.position).sqrMagnitude < distance * distance;
        if (near != shown) Show(near);
    }

    void Show(bool on)
    {
        shown = on;
        foreach (var r in parts) if (r) r.forceRenderingOff = !on;
    }
}
