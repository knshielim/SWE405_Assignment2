using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// Put on the lamp (next to its XR Grab Interactable) so it can only slide along the ruler.
// The lamp HEAD is kept between Min Cm and Max Cm on the ruler (e.g. 1 cm to 50 cm).
// It keeps its height and rotation while held.
// Remove the XR General Grab Transformer from the lamp, so this is the only grab transformer.
public class RailGrabTransformer : XRBaseGrabTransformer
{
    [Header("Ruler (same empties as on LampBubbles)")]
    public Transform rulerZero;    // the 0 cm mark
    public Transform rulerFifty;   // the 50 cm mark
    public Transform lampHead;     // the part whose position is read off the ruler

    [Header("Limits")]
    public float minCm = 1f;
    public float maxCm = 50f;

    Quaternion keepRotation;
    Vector3 grabRootPos;
    float grabHeadCm, grabOffsetCm;

    // Where a point sits on the ruler, in cm
    float Cm(Vector3 p)
    {
        Vector3 dir = rulerFifty.position - rulerZero.position;
        return 50f * Vector3.Dot(p - rulerZero.position, dir) / Mathf.Max(0.0001f, dir.sqrMagnitude);
    }

    bool Ready => rulerZero && rulerFifty && lampHead;

    public override void OnGrab(XRGrabInteractable grabInteractable)
    {
        base.OnGrab(grabInteractable);
        keepRotation = grabInteractable.transform.rotation;
        grabRootPos = grabInteractable.transform.position;
        if (!Ready || grabInteractable.interactorsSelecting.Count == 0) return;

        grabHeadCm = Cm(lampHead.position);
        var hand = grabInteractable.interactorsSelecting[0].GetAttachTransform(grabInteractable).position;
        grabOffsetCm = grabHeadCm - Cm(hand);
    }

    public override void Process(XRGrabInteractable grabInteractable,
        UnityEngine.XR.Interaction.Toolkit.XRInteractionUpdateOrder.UpdatePhase updatePhase,
        ref Pose targetPose, ref Vector3 localScale)
    {
        if (!Ready || grabInteractable.interactorsSelecting.Count == 0) return;

        var hand = grabInteractable.interactorsSelecting[0].GetAttachTransform(grabInteractable).position;
        float targetCm = Mathf.Clamp(Cm(hand) + grabOffsetCm, minCm, maxCm);

        // Move the whole lamp along the ruler so the head lands on targetCm
        Vector3 perCm = (rulerFifty.position - rulerZero.position) / 50f;
        targetPose.position = grabRootPos + perCm * (targetCm - grabHeadCm);
        targetPose.rotation = keepRotation;
    }
}
