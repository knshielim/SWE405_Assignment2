using TMPro;
using UnityEngine;

// Put on each wing's doorway (in the hub).
// The doorway is OPEN at the start. When the player's head goes inside the wing's area,
// the wing becomes the active wing and the doorway CLOSES behind them (barrier + blocker + sign).
// When that wing is completed, the doorway opens again for good.
public class WingGate : MonoBehaviour
{
    public string wingId = "B";

    [Header("Wing area, measured from this gate (the wing is on the gate's -Z side)")]
    [Tooltip("Width (X), height (Y) and depth into the wing (Z), in metres.")]
    public Vector3 areaSize = new Vector3(8f, 5f, 11f);
    [Tooltip("Gap between the doorway and the start of the wing area, so standing in the doorway doesn't trap you.")]
    public float areaStartsAfter = 1f;

    // Move/rotate the gate onto the doorway and the area follows it.
    Bounds LocalArea => new Bounds(new Vector3(0f, areaSize.y * 0.5f - 1.4f, -(areaStartsAfter + areaSize.z * 0.5f)), areaSize);

    [Header("Closed doorway")]
    public GameObject barrier;            // glass + sign (parent object); hidden while open
    public Collider blocker;              // stops walking and teleport rays through the doorway
    public TMP_Text signText;
    [TextArea] public string closedMessage = "Finish this wing's tasks\nbefore you leave";

    [Header("Feedback")]
    public AudioSource sfx;
    public AudioClip closeClip, openClip;
    public ParticleSystem openVfx;

    Transform head;
    bool closed;

    void Start()
    {
        SetClosed(false, false);
        var p = GreenhouseProgress.Instance;
        if (p) p.Changed += Refresh;
        else Debug.LogWarning("WingGate: no GreenhouseProgress in the scene.", this);
    }

    void OnDestroy() { if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.Changed -= Refresh; }

    void Update()
    {
        var p = GreenhouseProgress.Instance;
        if (!p || closed || p.IsComplete(wingId)) return;
        if (!head && Camera.main) head = Camera.main.transform;
        if (head && LocalArea.Contains(transform.InverseTransformPoint(head.position))) p.EnterWing(wingId);
    }

    void Refresh()
    {
        bool shouldClose = GreenhouseProgress.Instance.ActiveWing == wingId;
        if (shouldClose != closed) SetClosed(shouldClose, true);
    }

    void SetClosed(bool value, bool feedback)
    {
        closed = value;
        if (barrier) barrier.SetActive(value);
        if (blocker) blocker.enabled = value;
        if (signText) signText.text = value ? closedMessage : "";
        if (!feedback) return;
        var clip = value ? closeClip : openClip;
        if (sfx && clip) sfx.PlayOneShot(clip);
        if (!value && openVfx) openVfx.Play();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.95f, 0.6f, 0.1f, 0.5f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        var a = LocalArea;
        Gizmos.DrawWireCube(a.center, a.size);
    }
}
