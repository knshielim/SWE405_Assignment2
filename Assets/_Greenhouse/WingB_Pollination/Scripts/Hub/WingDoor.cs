using System.Collections.Generic;
using UnityEngine;

// Swings a wing's door on its hinge. WingGate tells it when to open and close.
// It starts shut, swings into the hub when the wing is open, and shuts again when the wing locks.
// The door is only solid while it is fully shut, so a moving or open door can never push or trap the player.
public class WingDoor : MonoBehaviour
{
    [Tooltip("Everything that swings: the door and the panel at its bottom.")]
    public Transform[] parts;
    [Tooltip("The porch around the door. Hinge is measured from it, so the hub can be moved.")]
    public Transform porch;
    public Vector3 hinge;
    [Tooltip("How far the door opens, in degrees. The sign sets the direction.")]
    public float openAngle = 90f;
    public float seconds = 1.5f;

    readonly List<(Transform t, Vector3 pos, Quaternion rot)> shut = new List<(Transform, Vector3, Quaternion)>();
    readonly List<Collider> solids = new List<Collider>();
    Vector3 pivot, axis;
    bool open;
    float amount;       // 0 = shut, 1 = open

    void Awake()
    {
        if (!porch || parts == null) { enabled = false; return; }
        pivot = porch.TransformPoint(hinge);
        axis = porch.up;
        foreach (var p in parts)
        {
            if (!p) continue;
            shut.Add((p, p.position, p.rotation));
            foreach (var c in p.GetComponentsInChildren<Collider>()) if (c.enabled) solids.Add(c);
        }
    }

    public void SetOpen(bool value)
    {
        if (value == open || shut.Count == 0) return;
        open = value;
        SetSolid(false);
        enabled = true;
    }

    void Update()
    {
        float target = open ? 1f : 0f;
        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / Mathf.Max(0.01f, seconds));
        var turn = Quaternion.AngleAxis(openAngle * Mathf.SmoothStep(0f, 1f, amount), axis);
        foreach (var (t, pos, rot) in shut)
            if (t) t.SetPositionAndRotation(pivot + turn * (pos - pivot), turn * rot);

        if (amount != target) return;
        if (!open) SetSolid(true);
        enabled = false;        // nothing to do until the next SetOpen
    }

    void SetSolid(bool value) { foreach (var c in solids) if (c) c.enabled = value; }
}
