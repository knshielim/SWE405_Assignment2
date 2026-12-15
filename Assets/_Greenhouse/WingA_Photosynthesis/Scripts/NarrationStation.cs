using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Video;

// A "watch and listen" station: plays a voice clip, and optionally a video,
// an Animator trigger or a Timeline, then completes a task when it finishes.
// Start it by pointing + trigger (XR Simple Interactable > Select Entered -> NarrationStation.Play),
// or tick Play On Enter so it starts when the player walks into this object's trigger collider.
public class NarrationStation : MonoBehaviour
{
    [Header("Media (use any)")]
    public AudioSource voice;
    public AudioClip clip;
    public VideoPlayer video;
    public Animator animator;
    public string animatorTrigger = "Play";
    public PlayableDirector timeline;

    [Header("Behaviour")]
    public string taskId = "watch";
    public bool playOnStart = false;     // plays automatically when the scene starts
    public float startDelay = 2f;        // seconds to wait first, so the headset has time to load
    public bool playWhenNear = false;    // plays once when the player's head comes within Near Radius
    public float nearRadius = 1.5f;      // metres, measured along the floor
    public bool playOnEnter = false;     // needs a collider with Is Trigger ticked
    public GameObject playingIndicator;  // e.g. a "Now playing" sign, shown while playing
    public bool oncePerSession = true;
    public bool cannotBeInterrupted = true;  // other narrations are skipped until this one finishes   // never replays until the app is restarted, even if the scene reloads

    // Remembers which stations have played in this run of the app
    static readonly System.Collections.Generic.HashSet<string> playedThisSession =
        new System.Collections.Generic.HashSet<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { playedThisSession.Clear(); }
    string Key => gameObject.scene.name + "/" + name;

    bool playing, playedNear;
    Transform head;

    void Start()
    {
        if (playingIndicator) playingIndicator.SetActive(false);
        if (playOnStart) Invoke(nameof(Play), startDelay);
    }

    void Update()
    {
        if (!playWhenNear || playedNear) return;
        if (!head && Camera.main) head = Camera.main.transform;
        if (!head) return;
        var d = head.position - transform.position;
        d.y = 0f;
        if (d.magnitude <= nearRadius) { playedNear = true; Play(); }
    }

    void OnDrawGizmosSelected()
    {
        if (!playWhenNear) return;
        Gizmos.color = new Color(0.4f, 0.8f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, nearRadius);
    }

    public void Play()
    {
        if (playing) return;
        if (oncePerSession && playedThisSession.Contains(Key)) return;
        playedThisSession.Add(Key);
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        playing = true;
        if (playingIndicator) playingIndicator.SetActive(true);

        float length = 0f;
        if (voice && clip) { Narration.Play(voice, clip, cannotBeInterrupted); length = Mathf.Max(length, clip.length); }
        if (video && video.clip) { video.Play(); length = Mathf.Max(length, (float)video.clip.length); }
        if (animator && !string.IsNullOrEmpty(animatorTrigger)) animator.SetTrigger(animatorTrigger);
        if (timeline) { timeline.Play(); length = Mathf.Max(length, (float)timeline.duration); }
        if (length <= 0f) length = 5f;

        yield return new WaitForSeconds(length);

        if (playingIndicator) playingIndicator.SetActive(false);
        if (TaskTracker.Instance) TaskTracker.Instance.Complete(taskId);
        playing = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!playOnEnter || playing) return;
        if (other.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() != null) Play();
    }
}
