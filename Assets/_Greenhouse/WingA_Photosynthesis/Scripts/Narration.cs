using UnityEngine;

// Makes sure only one narration voice plays at a time.
// Starting a new narration stops the previous one,
// unless the previous one was started as protected (e.g. the welcome message), then the new one is skipped.
public static class Narration
{
    static AudioSource current;
    static bool currentProtected;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { current = null; currentProtected = false; }

    public static bool IsPlaying => current != null && current.isPlaying;

    // Returns true if the clip started, false if a protected narration is still playing.
    public static bool Play(AudioSource source, AudioClip clip, bool protect = false)
    {
        if (source == null || clip == null) return false;
        if (IsPlaying && currentProtected && current != source) return false;

        if (current != null && current != source) current.Stop();
        source.Stop();
        source.clip = clip;
        source.Play();
        current = source;
        currentProtected = protect;
        return true;
    }

    public static void Stop()
    {
        if (current != null) current.Stop();
        current = null;
        currentProtected = false;
    }
}
