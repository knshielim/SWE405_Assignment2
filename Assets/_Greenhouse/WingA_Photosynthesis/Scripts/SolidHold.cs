using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// Makes a grabbable object behave like a solid thing.
// While it is held it stops at walls, tables, boards and the floor instead of passing through them.
// When it is let go it falls down, or goes back to where it came from. Added by WingAObjects when the game starts.
public class SolidHold : XRBaseGrabTransformer
{
    public enum LetGo { Nothing, Fall, GoHome }

    public LetGo letGo;
    public bool standUpright;                       // a watering can lands on its bottom
    public Transform keepInFront;                   // never goes behind this place (it looks into the board, away from the player)
    public Vector3 Pushed { get; private set; }     // how far it is kept away from where the hand wants it
    public Vector3 HandPlace { get; private set; }  // where the hand last wanted it

    static readonly RaycastHit[] hits = new RaycastHit[32];
    static readonly Collider[] near = new Collider[32];

    XRGrabInteractable grab;
    Rigidbody body;
    BoxCollider probe;                              // only used to measure with
    Vector3 centre, half, homePos, at;
    Quaternion homeRot;
    bool following;
    Coroutine homeward;

    protected override RegistrationMode registrationMode => RegistrationMode.None;     // added below, after the normal one

    public static SolidHold Add(XRGrabInteractable thing, LetGo letGo, Renderer shape = null)
    {
        var s = thing.gameObject.AddComponent<SolidHold>();
        s.letGo = letGo;
        s.Measure(shape ? new[] { shape } : thing.GetComponentsInChildren<MeshRenderer>());
        return s;
    }

    // the size of the object, along its own axes
    void Measure(Renderer[] parts)
    {
        var turn = Quaternion.Inverse(transform.rotation);
        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
        foreach (var r in parts)
        {
            if (!r.enabled || r.GetComponent<TMPro.TMP_Text>()) continue;
            var b = r.localBounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                var p = turn * (r.transform.TransformPoint(corner) - transform.position);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
        }
        if (min.x > max.x)                          // nothing drawn with a mesh (a picture card): use its box
        {
            if (!TryGetComponent<BoxCollider>(out var box)) { min = max = Vector3.zero; }
            else for (int i = 0; i < 8; i++)
            {
                var p = turn * (transform.TransformPoint(box.center + Vector3.Scale(box.size / 2f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))) - transform.position);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
        }
        centre = (min + max) / 2f;
        half = Vector3.Max((max - min) / 2f, Vector3.one * 0.004f);
    }

    protected override void Start()
    {
        base.Start();
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        homePos = transform.position; homeRot = transform.rotation;
        grab.throwOnDetach = false;
        if (!TryGetComponent<XRGeneralGrabTransformer>(out var usual)) usual = gameObject.AddComponent<XRGeneralGrabTransformer>();
        grab.AddSingleGrabTransformer(usual);       // the hand first, then this
        grab.AddSingleGrabTransformer(this);
        grab.selectEntered.AddListener(_ => { following = false; if (homeward != null) { StopCoroutine(homeward); homeward = null; } });
        grab.selectExited.AddListener(_ => { if (isActiveAndEnabled && gameObject.activeInHierarchy) StartCoroutine(Released()); });

        var g = new GameObject("Solid Hold Probe") { layer = 2 };
        g.transform.position = Vector3.down * 60f;
        probe = g.AddComponent<BoxCollider>();
        probe.isTrigger = true; probe.size = half * 2f;

        // what you carry never blocks your own way
        var player = FindFirstObjectByType<CharacterController>();
        if (player) foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, player);
    }

    void OnDestroy() { if (probe) Destroy(probe.gameObject); }

    public override void Process(XRGrabInteractable g, XRInteractionUpdateOrder.UpdatePhase phase, ref Pose pose, ref Vector3 scale)
    {
        Pushed = Vector3.zero;
        if (!probe || g.interactorsSelecting.Count == 0 || g.interactorsSelecting[0] is XRSocketInteractor) { following = false; return; }
        if (!following) { following = true; at = transform.position; }

        var hand = pose.position;
        var wanted = hand;
        if (keepInFront)
        {
            float behind = Vector3.Dot(wanted - keepInFront.position, keepInFront.forward) + 0.02f;
            if (behind > 0f)
            {
                // on the board exactly where the player points
                var look = Camera.main ? wanted - Camera.main.transform.position : keepInFront.forward;
                float along = Vector3.Dot(look, keepInFront.forward);
                wanted -= along > behind ? look * (behind / along) : keepInFront.forward * behind;
            }
        }
        var turn = pose.rotation;

        // far behind the hand (it was stuck behind something): jump to the hand if the player can see that place
        if ((wanted - at).magnitude > 0.12f && Camera.main)
        {
            var eye = Camera.main.transform.position;
            var way = wanted - eye;
            if (!Blocked(eye, turn, way.normalized, way.magnitude, out _) && !Inside(wanted, turn)) at = wanted;
        }

        // move towards the hand and slide along whatever is in the way
        var before = at;
        PushOut(turn);                              // the hand may have turned it into something
        var left = wanted - at;
        for (int i = 0; i < 4 && left.sqrMagnitude > 1e-8f; i++)
        {
            float far = left.magnitude; var dir = left / far;
            if (!Blocked(at, turn, dir, far, out var hit, true)) { at += left; break; }
            float go = Mathf.Max(0f, hit.distance - 0.003f);
            at += dir * go;
            left = Vector3.ProjectOnPlane(left - dir * go, hit.normal);
        }
        PushOut(turn);

        // whatever happened above, it never ends up on the other side of something
        Vector3 a = before + turn * centre, b = at + turn * centre;
        float moved = (b - a).magnitude;
        int through = moved < 0.0005f ? 0 : Physics.RaycastNonAlloc(a, (b - a) / moved, hits, moved, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < through; i++) if (Solid(hits[i].collider)) { at = before; break; }

        pose.position = at;
        Pushed = at - hand;
        HandPlace = hand;
    }

    void PushOut(Quaternion turn)
    {
        for (int round = 0; round < 3; round++)
        {
            bool moved = false;
            int n = Physics.OverlapBoxNonAlloc(at + turn * centre, half, near, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++)
            {
                if (!Solid(near[k]) || !Overlaps(near[k], at, turn, out var way, out float depth) || depth < 0.001f) continue;
                at += way * Mathf.Min(depth, 0.1f); moved = true;
            }
            if (!moved) break;
        }
    }

    bool Overlaps(Collider c, Vector3 place, Quaternion turn, out Vector3 way, out float depth) =>
        Physics.ComputePenetration(probe, place + turn * centre, turn, c, c.transform.position, c.transform.rotation, out way, out depth);

    // "touching": something it already touches also stops it, unless it moves away from it
    bool Blocked(Vector3 from, Quaternion turn, Vector3 dir, float far, out RaycastHit best, bool touching = false)
    {
        best = default; float nearest = float.MaxValue;
        int n = Physics.BoxCastNonAlloc(from + turn * centre, half * 0.94f, dir, hits, turn, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.distance >= nearest || !Solid(h.collider)) continue;
            if (h.distance <= 0f)
            {
                if (!touching || !Overlaps(h.collider, from, turn, out var way, out _) || Vector3.Dot(way, dir) > -0.01f) continue;
                h.normal = way;
            }
            best = h; nearest = h.distance;
        }
        return nearest < float.MaxValue;
    }

    bool Inside(Vector3 place, Quaternion turn)
    {
        int n = Physics.OverlapBoxNonAlloc(place + turn * centre, half * 0.9f, near, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (Solid(near[i])) return true;
        return false;
    }

    // walls and furniture, not the player and not other things that can be picked up
    static bool Solid(Collider c) => c && !(c is CharacterController) && !c.attachedRigidbody;

    IEnumerator Released()
    {
        yield return null; yield return null;       // a slot may take it first
        if (grab.isSelected || !body) yield break;
        if (letGo == LetGo.Fall)
        {
            if (standUpright) { transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f); body.freezeRotation = true; }
            // Unity lets only simple shapes fall, so detailed ones (the frame around a name sign) are switched off
            foreach (var m in GetComponentsInChildren<MeshCollider>()) if (!m.convex) m.enabled = false;
            body.isKinematic = false; body.useGravity = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        }
        else if (letGo == LetGo.GoHome) homeward = StartCoroutine(Home(0.35f));
    }

    IEnumerator Home(float seconds)
    {
        if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.isKinematic = true; }
        var from = transform.position; var turn = transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(Vector3.Lerp(from, homePos, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.08f), Quaternion.Slerp(turn, homeRot, k));
            yield return null;
        }
        transform.SetPositionAndRotation(homePos, homeRot);
        homeward = null;
    }

    // safety net: anything that ends up under the greenhouse comes back
    void FixedUpdate()
    {
        if (letGo == LetGo.Fall && transform.position.y < -1f && !grab.isSelected && homeward == null) homeward = StartCoroutine(Home(0.1f));
    }
}
