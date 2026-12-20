using UnityEngine;

// Wing B's voice channel: only one Wing B voice line plays at a time.
// A new line stops the old one, unless the old one was started as protected (e.g. the welcome).
public static class BloomNarration
{
    static AudioSource current;
    static bool currentProtected;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { current = null; currentProtected = false; }

    public static bool IsPlaying => current != null && current.isPlaying;

    // Returns false if a protected line is still playing.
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
