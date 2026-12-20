using UnityEngine.XR.Interaction.Toolkit.Interactors;

// One place for every controller buzz in Wing B, so all feedback feels the same.
// Pass the interactor from an event, e.g. args.interactorObject.
public static class Haptics
{
    public static void Tick(IXRInteractor who)    => Buzz(who, 0.25f, 0.05f);   // grab, hover, small step
    public static void Success(IXRInteractor who) => Buzz(who, 0.6f, 0.15f);    // correct, task done
    public static void Fail(IXRInteractor who)    => Buzz(who, 0.9f, 0.3f);     // wrong answer

    public static void Buzz(IXRInteractor who, float amplitude, float duration)
    {
        if (who is XRBaseInputInteractor input) input.SendHapticImpulse(amplitude, duration);
    }
}
