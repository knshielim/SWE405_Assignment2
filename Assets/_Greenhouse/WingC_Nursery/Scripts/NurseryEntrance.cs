using Unity.XR.CoreUtils;
using UnityEngine;

// The start of Level 3 in Wing C's own scene: the player stands in the hub and is free to walk anywhere. Nothing in the hub points to this wing:
// its star, arrow and texts only come once the player is inside (NurseryHud.Here). Without a linked hub (the shared scene) the player is not placed.
// ini buat posisi awal player sama pintu masuk
[DefaultExecutionOrder(-350)]
public class NurseryEntrance : MonoBehaviour
{
    public GameObject hub;
    public Transform from;                      // where the player's feet start

    public static bool HasHub { get; private set; }

    // buat naruh player di hub pas mulai, kalo di main scene engga
    void Awake()
    {
        KeepInDoorway();
        HasHub = hub && hub.activeInHierarchy;
        var origin = FindFirstObjectByType<XROrigin>();
        if (!HasHub || !origin || SkipNow()) return;
        var body = origin.GetComponentInChildren<CharacterController>(true); bool on = body && body.enabled;
        if (on) body.enabled = false;           // a character controller would undo the move
        origin.transform.position = from.position;
        if (on) body.enabled = true;
    }
    // Behind the front frame the porch is wider than the opening, and its walls are only 9 cm thick: whoever stepped or leaned aside there ended up inside them.
    // Two unseen blocks make the way as wide as the opening. Hands, rays and things that are held pass through (layer Ignore Raycast).
    // 2 tembok ga keliatan di pintu, biar player ga nyangkut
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
    // reset pas scene ditutup
    void OnDestroy() { HasHub = false; }

#if UNITY_EDITOR
    // the automatic tests start in the wing at once
    // khusus test: langsung mulai di dalem wing
    public static void SkipNext() { UnityEditor.SessionState.SetBool("WingC.SkipHub", true); }
    // buat ngecek test minta skip hub ga
    static bool SkipNow() { bool s = UnityEditor.SessionState.GetBool("WingC.SkipHub", false); UnityEditor.SessionState.EraseBool("WingC.SkipHub"); return s; }
#else
    // di build ga pernah skip
    static bool SkipNow() => false;
#endif
}
