using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// A held thing normally follows the hand through everything. With this it stays outside tables, the gauge and the funnel.
// Its shape is a few balls. When a ball is inside something, the thing is moved out the shortest way; the hand itself stays free.
// ini biar barang yang dipegang ga nembus meja sama tembok
public class NurserySolid : XRBaseGrabTransformer
{
    public Vector4[] shape;                                       // place in the thing (x, y, z) and radius (w)
    public readonly List<Collider> obstacles = new List<Collider>();      // extra shapes that rays do not see
    public Vector3 Pushed { get; private set; }                   // how far it is moved away from where the hand wants it

    const float MaxPush = 0.6f;
    static readonly Collider[] near = new Collider[32];
    SphereCollider[] balls;

    protected override RegistrationMode registrationMode => RegistrationMode.None;       // added below, after the normal one

    // buat masang script ini ke suatu barang
    public static NurserySolid Add(GameObject thing, params Vector4[] shape)
    {
        var s = thing.AddComponent<NurserySolid>();
        s.shape = shape;
        return s;
    }

    // buat bikin bola-bola kecil buat ngukur nabrak apa engga
    protected override void Start()
    {
        base.Start();
        var grab = GetComponent<XRGrabInteractable>();
        if (!TryGetComponent<XRGeneralGrabTransformer>(out var usual)) usual = gameObject.AddComponent<XRGeneralGrabTransformer>();
        grab.AddSingleGrabTransformer(usual);                     // the hand first, then this
        grab.AddSingleGrabTransformer(this);

        balls = new SphereCollider[shape.Length];
        for (int i = 0; i < shape.Length; i++)
        {
            var g = new GameObject("Solid Ball") { layer = 2 };
            g.transform.SetParent(grab.transform.parent, false);
            g.transform.position = new Vector3(0f, -50f - i, 0f); // only measured with, never part of the room
            balls[i] = g.AddComponent<SphereCollider>();
            balls[i].isTrigger = true; balls[i].radius = shape[i].w;
        }
    }

    // tiap frame dicek, kalo nembus didorong keluar
    public override void Process(XRGrabInteractable grab, XRInteractionUpdateOrder.UpdatePhase phase, ref Pose pose, ref Vector3 scale)
    {
        Pushed = Vector3.zero;
        if (balls == null || grab.interactorsSelecting.Count == 0 || grab.interactorsSelecting[0] is XRSocketInteractor) return;
        var wanted = pose.position;
        for (int round = 0; round < 4; round++)
        {
            bool moved = false;
            for (int i = 0; i < shape.Length; i++)
            {
                var at = pose.position + pose.rotation * (Vector3)shape[i];
                int n = Physics.OverlapSphereNonAlloc(at, shape[i].w, near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++) if (Blocks(near[k])) moved |= Push(balls[i], ref at, near[k], ref pose);
                foreach (var o in obstacles) moved |= Push(balls[i], ref at, o, ref pose);
            }
            if (!moved) break;
        }
        Pushed = pose.position - wanted;
        if (Pushed.magnitude > MaxPush) { pose.position = wanted; Pushed = Vector3.zero; }      // stuck: follow the hand again
    }

    // furniture and walls, not the player and not other things that can be picked up
    // benda apa aja yang dianggap padat
    bool Blocks(Collider c) => !(c is CharacterController) && !c.attachedRigidbody && !c.GetComponentInParent<NurserySeed>();

    // dorong barangnya keluar
    static bool Push(SphereCollider ball, ref Vector3 at, Collider c, ref Pose pose)
    {
        if (!Physics.ComputePenetration(ball, at, Quaternion.identity, c, c.transform.position, c.transform.rotation, out var way, out float far) || far < 0.0005f) return false;
        var step = way * (far + 0.0005f);
        pose.position += step; at += step;
        return true;
    }
}
