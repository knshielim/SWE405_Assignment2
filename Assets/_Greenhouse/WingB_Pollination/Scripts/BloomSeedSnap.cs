using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// Added to every seed when it is picked up. While the player holds the seed close to a "?" plate, it jumps onto that plate and stays there
// until the hand moves away. Letting go counts for exactly the plate it is on. The same on every stand, right or wrong.
public class BloomSeedSnap : XRBaseGrabTransformer
{
    const float SnapTime = 0.12f, Lift = 0.15f, Unlock = 0.2f;

    public BloomSeedGame game;
    public BloomSeedGame.Stand On { get; private set; }

    protected override RegistrationMode registrationMode => RegistrationMode.None;       // Prepare does it, in the right order

    Transform hand;
    BloomSeedGame.Stand shownOn;
    Vector3 start;
    bool started, unlocked;
    float amount;

    // The normal "follow the hand" step has to come first, the jump onto the plate after it
    public static BloomSeedSnap Prepare(BloomSeedGame game, XRGrabInteractable seed)
    {
        if (!seed.TryGetComponent<XRGeneralGrabTransformer>(out var follow)) follow = seed.gameObject.AddComponent<XRGeneralGrabTransformer>();
        seed.AddSingleGrabTransformer(follow);
        var snap = seed.gameObject.AddComponent<BloomSeedSnap>();
        snap.game = game;
        seed.AddSingleGrabTransformer(snap);
        return snap;
    }

    public void Begin(Transform by) { hand = by; On = shownOn = null; amount = 0f; started = unlocked = false; }

    public void End() { On = shownOn = null; amount = 0f; hand = null; }

    public override void Process(XRGrabInteractable seed, XRInteractionUpdateOrder.UpdatePhase phase, ref Pose pose, ref Vector3 scale)
    {
        if (!hand) return;
        if (phase == XRInteractionUpdateOrder.UpdatePhase.Dynamic)
        {
            // A seed that was only just taken from the cart doesn't jump yet, even when a plate is right behind it
            if (!started) { started = true; start = pose.position; }
            if (!unlocked) unlocked = (pose.position - start).sqrMagnitude > Unlock * Unlock;

            var now = unlocked ? game.StandAt(this, pose.position, hand.position) : null;
            if (now != On)
            {
                var before = On; On = now;
                if (now != null) { if (shownOn != now) amount = 0f; shownOn = now; }
                game.ShowChoice(before, now);
            }
            amount = Mathf.MoveTowards(amount, On != null ? 1f : 0f, Time.deltaTime / SnapTime);
        }
        if (shownOn == null || amount <= 0f) return;
        float t = Mathf.SmoothStep(0f, 1f, amount);
        pose.position = Vector3.Lerp(pose.position, SeedPlace(shownOn), t);
        pose.rotation = Quaternion.Slerp(pose.rotation, shownOn.place.rotation, t);
    }

    public static Vector3 SeedPlace(BloomSeedGame.Stand s) => s.plate.transform.position + s.place.up * Lift;

    // ------------------------------------------------------------------ "this slot is selected", also used by the name tag holders
    public static readonly Color ChosenColor = new Color(1f, 0.78f, 0.18f);
    static AudioClip click;
    public static AudioClip Click
    {
        get
        {
            if (click) return click;
            const int rate = 44100, length = rate / 20;                 // a soft tick of 0.05 seconds
            var wave = new float[length];
            for (int i = 0; i < length; i++) wave[i] = 0.5f * Mathf.Sin(2f * Mathf.PI * 1100f * i / rate) * Mathf.Exp(-6f * i / length) * (1f - (float)i / length);
            click = AudioClip.Create("Click", length, 1, rate, false);
            click.SetData(wave, 0);
            return click;
        }
    }
}
