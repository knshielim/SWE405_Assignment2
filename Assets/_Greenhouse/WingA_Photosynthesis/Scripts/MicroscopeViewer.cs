using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Microscope: when a slide (SlideSample) is placed in the stage socket,
// the "Microscope view" screen shows its magnified image, name and description.
// Swapping slides changes the view. Viewing enough different samples completes a task.
public class MicroscopeViewer : MonoBehaviour
{
    [Header("Stage")]
    public XRSocketInteractor stageSocket;   // socket on the microscope stage
    public Light stageLight;                 // optional: lights up while a sample is on the stage

    [Header("Screen")]
    public RawImage viewImage;               // round magnified picture
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public GameObject emptyMessage;          // e.g. "Place a slide on the stage"
    public float zoomTime = 0.6f;            // little "focusing" zoom when a sample goes in

    [Header("Sound")]
    public AudioSource voice;                // narration (only one voice at a time)
    public AudioSource clickSound;           // optional: slide clicks into place

    [Header("Task (optional)")]
    public string taskId = "microscope";     // leave empty for no task
    public int samplesNeeded = 3;

    [Header("Events (e.g. for VoiceHints.MarkDone)")]
    public UnityEvent onSlidePlaced;
    public UnityEvent onSlideSwapped;        // a different slide than the first one was placed

    readonly HashSet<string> seen = new HashSet<string>();
    Coroutine zoom;

    void OnEnable()
    {
        if (!stageSocket) return;
        stageSocket.selectEntered.AddListener(OnPlaced);
        stageSocket.selectExited.AddListener(OnRemoved);
    }

    void OnDisable()
    {
        if (!stageSocket) return;
        stageSocket.selectEntered.RemoveListener(OnPlaced);
        stageSocket.selectExited.RemoveListener(OnRemoved);
    }

    void Start() { ShowEmpty(); }

    void OnPlaced(SelectEnterEventArgs args)
    {
        var sample = args.interactableObject.transform.GetComponentInChildren<SlideSample>();
        if (!sample) return;

        if (clickSound) clickSound.Play();
        if (stageLight) stageLight.enabled = true;
        if (emptyMessage) emptyMessage.SetActive(false);

        if (viewImage) { viewImage.texture = sample.view; viewImage.enabled = sample.view != null; }
        if (titleText) titleText.text = sample.sampleName;
        if (descriptionText) descriptionText.text = sample.description;
        if (voice && sample.narration) Narration.Play(voice, sample.narration);

        if (zoom != null) StopCoroutine(zoom);
        if (viewImage) zoom = StartCoroutine(Focus(viewImage.rectTransform));

        onSlidePlaced.Invoke();
        if (seen.Count >= 1 && !seen.Contains(sample.sampleName)) onSlideSwapped.Invoke();
        seen.Add(sample.sampleName);
        if (!string.IsNullOrEmpty(taskId) && seen.Count >= samplesNeeded && TaskTracker.Instance)
            TaskTracker.Instance.Complete(taskId);
    }

    void OnRemoved(SelectExitEventArgs args)
    {
        if (!stageSocket.hasSelection) ShowEmpty();
    }

    void ShowEmpty()
    {
        if (stageLight) stageLight.enabled = false;
        if (viewImage) viewImage.enabled = false;
        if (titleText) titleText.text = "Microscope";
        if (descriptionText) descriptionText.text = "";
        if (emptyMessage) emptyMessage.SetActive(true);
    }

    // Starts slightly zoomed in and blurry-looking (faded), then settles, like focusing the lens
    IEnumerator Focus(RectTransform rt)
    {
        var img = viewImage;
        for (float t = 0; t < zoomTime; t += Time.deltaTime)
        {
            float k = t / zoomTime, e = k * k * (3f - 2f * k);
            rt.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, e);
            img.color = new Color(1, 1, 1, Mathf.Lerp(0.3f, 1f, e));
            yield return null;
        }
        rt.localScale = Vector3.one;
        img.color = Color.white;
    }
}
