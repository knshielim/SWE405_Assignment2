using Unity.XR.CoreUtils;
using UnityEngine;

// The start of Level 3 in Wing C's own scene: the player stands in the hub, and the yellow star waits at the nursery door.
// At the door the star moves on to the Start sign. Nothing moves the player. Without a linked hub (the shared scene) this does nothing.
[DefaultExecutionOrder(-350)]
public class NurseryEntrance : MonoBehaviour
{
    public GameObject hub;
    public Transform from;                      // where the player's feet start
    public Transform door;                      // the star at the door; its first child is the place to stand
    public NurseryMarker marker;
    public NurseryTracker tracker;
    const float Close = 0.5f;

    public static bool HasHub { get; private set; }
    Transform head;
    public bool Leading { get; private set; }

    void Awake()
    {
        KeepInDoorway();
        HasHub = hub && hub.activeInHierarchy;
        var origin = FindFirstObjectByType<XROrigin>();
        if (!HasHub || !origin || SkipNow()) return;
        head = origin.Camera.transform;
        var body = origin.GetComponentInChildren<CharacterController>(true); bool on = body && body.enabled;
        if (on) body.enabled = false;           // a character controller would undo the move
        origin.transform.position = from.position;
        if (on) body.enabled = true;
        Leading = true; marker.focus = door;
    }
    void Update()
    {
        if (!Leading) return;
        var d = transform.InverseTransformPoint(head.position) - transform.InverseTransformPoint(door.GetChild(0).position);
        if (new Vector2(d.x, d.z).magnitude > Close && d.z < Close && tracker.Current == "welcome") return;
        Leading = false; marker.focus = null;
    }
    // Behind the front frame the porch is wider than the opening, and its walls are only 9 cm thick: whoever stepped or leaned aside there ended up inside them.
    // Two unseen blocks make the way as wide as the opening. Hands, rays and things that are held pass through (layer Ignore Raycast).
    void KeepInDoorway()
    {
        var room = transform.parent;            // Level 3
        foreach (int side in new[] { -1, 1 })
        {
            var g = new GameObject("Door Side") { layer = 2 };
            g.transform.SetParent(room, false);
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(side * 0.745f, 1.1f, -10.285f); b.size = new Vector3(0.49f, 2.2f, 1.01f);
        }
    }
    void OnDestroy() { HasHub = false; }

#if UNITY_EDITOR
    // the automatic tests start in the wing at once
    public static void SkipNext() { UnityEditor.SessionState.SetBool("WingC.SkipHub", true); }
    static bool SkipNow() { bool s = UnityEditor.SessionState.GetBool("WingC.SkipHub", false); UnityEditor.SessionState.EraseBool("WingC.SkipHub"); return s; }
#else
    static bool SkipNow() => false;
#endif
}
