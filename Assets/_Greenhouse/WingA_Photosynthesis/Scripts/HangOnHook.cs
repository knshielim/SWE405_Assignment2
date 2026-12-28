using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// For the hanging plants: while a hand pulls one, it can only move around its hook, like on a real chain.
// It follows the hand as far as the chain allows. Letting go hands it back to the joint, and it swings.
public class HangOnHook : XRBaseGrabTransformer
{
    Vector3 hook, down;            // the fixed point, and the way from there to the plant at rest
    Quaternion rest;
    float limit;

    protected override RegistrationMode registrationMode => RegistrationMode.None;     // added below, after the normal one

    public static void Add(XRGrabInteractable plant, Vector3 hook, float limit)
    {
        var h = plant.gameObject.AddComponent<HangOnHook>();
        h.hook = hook; h.limit = limit;
        h.down = plant.transform.position - hook;
        h.rest = plant.transform.rotation;
    }

    protected override void Start()
    {
        base.Start();
        var grab = GetComponent<XRGrabInteractable>();
        if (!TryGetComponent<XRGeneralGrabTransformer>(out var usual)) usual = gameObject.AddComponent<XRGeneralGrabTransformer>();
        grab.AddSingleGrabTransformer(usual);
        grab.AddSingleGrabTransformer(this);
    }

    public override void Process(XRGrabInteractable grab, XRInteractionUpdateOrder.UpdatePhase phase, ref Pose pose, ref Vector3 scale)
    {
        var way = pose.position - hook;
        var swing = way.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.FromToRotation(down, way);
        swing = Quaternion.RotateTowards(Quaternion.identity, swing, limit);
        pose.position = hook + swing * down;
        pose.rotation = swing * rest;
    }
}
