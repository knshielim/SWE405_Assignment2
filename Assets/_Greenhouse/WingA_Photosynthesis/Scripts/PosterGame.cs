using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// One info poster with a small activity on it (guess the fact, stick the pictures, shine the light).
// When every step is done, the poster explains itself out loud. After that, pointing at the poster and
// pulling the trigger plays the explanation again. Three solved posters complete the task.
public class PosterGame : MonoBehaviour
{
    public int steps = 3;
    public PosterFlap cover;                 // optional: opens when the poster is solved
    public AudioClip explanation;
    public XRBaseInteractable poster;        // the poster itself: used after it is solved, to listen again
    public string taskId = "posters";
    public int postersNeeded = 3;

    [Header("Sound")]
    public AudioSource sfx, voice;
    public AudioClip rightClip, wrongClip, pressClip;

    public bool Solved { get; private set; }
    static int solvedCount;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() { solvedCount = 0; }
    int done;

    void Awake() { if (poster) poster.enabled = false; }

    public void Press() { if (sfx && pressClip) sfx.PlayOneShot(pressClip); }

    public void Wrong()
    {
        if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
        WingAFeedback.Buzz(0.7f, 0.25f);
    }

    public void StepDone(bool sound = true)
    {
        if (Solved) return;
        if (sound && sfx && rightClip) sfx.PlayOneShot(rightClip);
        WingAFeedback.Buzz(0.4f, 0.1f);
        if (++done < steps) return;
        Solved = true;
        StartCoroutine(Finish());
    }

    IEnumerator Finish()
    {
        yield return new WaitForSeconds(0.8f);
        if (cover) cover.Open();
        if (explanation && voice) Narration.Play(voice, explanation);
        if (poster) poster.enabled = true;
        if (++solvedCount >= postersNeeded && TaskTracker.Instance) TaskTracker.Instance.Complete(taskId);
    }
}
