using System.Collections.Generic;
using UnityEngine;

// The glass double door between the garden and the hub. The player starts in the garden,
// so both halves swing into the hub when the player comes close, and shut again when nobody is near.
// A moving door is never solid, so it can't push or trap the player.
public class EntranceDoors : MonoBehaviour
{
    [System.Serializable]
    public class Half { public Transform[] parts; public Vector3 hinge; public float angle = 90f; }   // hinge in world space

    public Half[] halves;
    public Vector3 middle;                  // the middle of the doorway, on the floor
    public float openWithin = 3f, shutBeyond = 3.8f;
    public float seconds = 1.2f;

    class Part { public Transform t; public Vector3 pos; public Quaternion rot; public Half half; }
    readonly List<Part> parts = new List<Part>();
    readonly List<Collider> solids = new List<Collider>();
    Transform head;
    bool open, solid = true;
    float amount;                           // 0 = shut, 1 = open

    void Awake()
    {
        foreach (var h in halves)
            foreach (var t in h.parts)
            {
                if (!t) continue;
                parts.Add(new Part { t = t, pos = t.position, rot = t.rotation, half = h });
                foreach (var c in t.GetComponentsInChildren<Collider>()) if (c.enabled) solids.Add(c);
            }
    }

    void Update()
    {
        if (!head) { if (!Camera.main) return; head = Camera.main.transform; }
        var off = head.position - middle; off.y = 0f;
        float far = off.magnitude;
        if (far < openWithin) open = true; else if (far > shutBeyond) open = false;

        float target = open ? 1f : 0f;
        if (amount != target)
        {
            SetSolid(false);
            amount = Mathf.MoveTowards(amount, target, Time.deltaTime / Mathf.Max(0.01f, seconds));
            float k = Mathf.SmoothStep(0f, 1f, amount);
            foreach (var p in parts)
            {
                var turn = Quaternion.AngleAxis(p.half.angle * k, Vector3.up);
                p.t.SetPositionAndRotation(p.half.hinge + turn * (p.pos - p.half.hinge), turn * p.rot);
            }
        }
        else if (!open) SetSolid(true);
    }

    void SetSolid(bool value)
    {
        if (solid == value) return;
        solid = value;
        foreach (var c in solids) if (c) c.enabled = value;
    }
}
