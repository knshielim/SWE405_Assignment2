using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Sets up how the things in Wing A behave when the game starts:
//  - molecules, name signs and watering cans are solid while held, and fall down when they are let go,
//  - poster pictures are solid too,
//  - slides, light filters, factory ingredients and assembly room parts go back to their place when they are not put anywhere,
//  - the hanging plants stay on their hook and swing,
//  - the watering cans show how full they are.
public class WingAObjects : MonoBehaviour
{
    public Transform props;                   // WingA_Props
    public Material water;                    // the water inside a watering can
    [Range(10f, 60f)] public float swingLimit = 40f;

    const float RoomsStartAt = 20f;           // the assembly rooms are far away along X

    void Start()
    {
        if (!props) return;
        foreach (var thing in props.GetComponentsInChildren<XRGrabInteractable>(true))
        {
            if (thing.GetComponent<CharacterJoint>()) Hang(thing);
            else if (thing.GetComponent<Molecule>()) SolidHold.Add(thing, thing.transform.position.x < RoomsStartAt ? SolidHold.LetGo.Fall : SolidHold.LetGo.GoHome);
            else if (thing.GetComponent<SlideSample>()) SolidHold.Add(thing, SolidHold.LetGo.GoHome);
            else if (thing.TryGetComponent<PosterCard>(out var card)) SolidHold.Add(thing, SolidHold.LetGo.Nothing).keepInFront = card.places[0];      // the card itself knows where to go
            else if (thing.TryGetComponent<WateringCan>(out var can)) Can(thing, can);
        }
        foreach (var filter in FindObjectsByType<LightFilter>(FindObjectsSortMode.None))
            if (filter.TryGetComponent<XRGrabInteractable>(out var disc)) SolidHold.Add(disc, SolidHold.LetGo.GoHome);
        foreach (var token in FindObjectsByType<FactoryToken>(FindObjectsSortMode.None))
            SolidHold.Add(token.GetComponent<XRGrabInteractable>(), SolidHold.LetGo.GoHome);
    }

    // A plant pot on its hook. The hook is the joint's fixed point; gravity and the joint do the swinging.
    void Hang(XRGrabInteractable pot)
    {
        var joint = pot.GetComponent<CharacterJoint>();
        var body = pot.GetComponent<Rigidbody>();
        joint.autoConfigureConnectedAnchor = false;
        joint.connectedAnchor = pot.transform.TransformPoint(joint.anchor);
        joint.axis = Vector3.up; joint.swingAxis = Vector3.right;
        joint.lowTwistLimit = new SoftJointLimit { limit = -15f };
        joint.highTwistLimit = new SoftJointLimit { limit = 15f };
        joint.swing1Limit = joint.swing2Limit = new SoftJointLimit { limit = swingLimit };
        joint.enableProjection = true; joint.projectionDistance = 0.02f;

        foreach (var c in pot.GetComponentsInChildren<Collider>()) c.excludeLayers = ~0;     // it can be pointed at, but never gets stuck on a beam
        pot.movementType = XRBaseInteractable.MovementType.VelocityTracking;                  // pulled by the hand, so the hook can hold it back
        HangOnHook.Add(pot, joint.connectedAnchor, swingLimit - 3f);                         // the hand can only swing it, not pull it off
        pot.throwOnDetach = false;
        body.useGravity = true;
        body.linearDamping = 0.15f; body.angularDamping = 0.35f;
        body.solverIterations = 20;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.isKinematic = false;
    }

    void Can(XRGrabInteractable thing, WateringCan can)
    {
        var part = can.transform.Find("Body");
        var shape = part ? part.GetComponent<Renderer>() : null;
        SolidHold.Add(thing, SolidHold.LetGo.Fall, shape).standUpright = true;
        if (!shape) return;
        var b = shape.bounds;

        // it stands on its body; the handle and the spout can be pointed at but do not bump into things
        foreach (var c in thing.GetComponentsInChildren<Collider>()) c.excludeLayers = ~0;
        var stand = new GameObject("Stand") { layer = 2 };
        stand.transform.SetPositionAndRotation(b.center, Quaternion.identity);
        stand.AddComponent<BoxCollider>().size = b.size;
        stand.transform.SetParent(can.transform, true);

        if (can.waterLevel || !water || !can.fillPoint) return;
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Water Level";
        Destroy(disc.GetComponent<Collider>());
        disc.GetComponent<Renderer>().sharedMaterial = water;
        float wide = Mathf.Min(b.size.x, b.size.z) * 0.9f;
        disc.transform.localScale = new Vector3(wide, 0.004f, wide);
        disc.transform.position = new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
        disc.transform.SetParent(can.transform, true);
        can.levelEmptyY = disc.transform.localPosition.y;
        can.levelFullY = can.transform.InverseTransformPoint(new Vector3(b.center.x, b.max.y - 0.05f, b.center.z)).y;
        can.waterLevel = disc.transform;
    }
}
