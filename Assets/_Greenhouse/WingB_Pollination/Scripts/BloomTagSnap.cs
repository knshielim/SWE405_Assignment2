using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// Added to every name tag when it is picked up. While the player points a held tag at a free holder, the tag sits straight in that holder
// and stays there, lit up, until the hand moves away. Letting go counts for exactly that holder. The same on every holder, right or wrong.
public class BloomTagSnap : XRBaseGrabTransformer
{
    const float SnapTime = 0.1f, Unlock = 0.1f;

    public LabelSocketChecker game;
    public LabelSocketChecker.Slot On { get; private set; }

    protected override RegistrationMode registrationMode => RegistrationMode.None;       // Prepare does it, in the right order

    IXRSelectInteractor hand;
    LabelSocketChecker.Slot shownIn;
    Vector3 start;
    bool started, unlocked;
    float amount;

    // The normal "follow the hand" step has to come first, the jump into the holder after it
    public static BloomTagSnap Prepare(LabelSocketChecker game, XRGrabInteractable tag)
    {
        if (!tag.TryGetComponent<XRGeneralGrabTransformer>(out var follow)) follow = tag.gameObject.AddComponent<XRGeneralGrabTransformer>();
        tag.AddSingleGrabTransformer(follow);
        var snap = tag.gameObject.AddComponent<BloomTagSnap>();
        snap.game = game;
        tag.AddSingleGrabTransformer(snap);
        return snap;
    }

    public void Begin(IXRSelectInteractor by) { hand = by; On = shownIn = null; amount = 0f; started = unlocked = false; }

    public void End() { On = shownIn = null; amount = 0f; hand = null; }

    public override void Process(XRGrabInteractable tag, XRInteractionUpdateOrder.UpdatePhase phase, ref Pose pose, ref Vector3 scale)
    {
        if (hand == null) return;
        if (phase == XRInteractionUpdateOrder.UpdatePhase.Dynamic)
        {
            // A tag that was only just taken doesn't jump yet, even when a holder is right behind it
            if (!started) { started = true; start = pose.position; }
            if (!unlocked) unlocked = (pose.position - start).sqrMagnitude > Unlock * Unlock;

            var now = unlocked ? game.SlotAt(this, pose.position, hand.transform.position, hand.GetAttachTransform(tag).position) : null;
            if (now != On)
            {
                var before = On; On = now;
                if (now != null) { if (shownIn != now) amount = 0f; shownIn = now; }
                game.ShowChoice(this, before, now);
            }
            amount = Mathf.MoveTowards(amount, On != null ? 1f : 0f, Time.deltaTime / SnapTime);
        }
        if (shownIn == null || amount <= 0f) return;
        float t = Mathf.SmoothStep(0f, 1f, amount);
        var place = LabelSocketChecker.PlaceOf(shownIn);
        pose.position = Vector3.Lerp(pose.position, place.position, t);
        pose.rotation = Quaternion.Slerp(pose.rotation, place.rotation, t);
    }
}
