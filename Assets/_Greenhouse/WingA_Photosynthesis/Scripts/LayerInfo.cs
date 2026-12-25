using UnityEngine;

// Put on each leaf layer (and on palisade/chloroplast parts).
// Add an XR Simple Interactable + collider, then in its Interactable Events:
//   Hover Entered -> LayerInfo.HoverOn   Hover Exited -> LayerInfo.HoverOff
//   Select Entered -> LayerInfo.Select
public class LayerInfo : MonoBehaviour
{
    public string title = "Palisade layer";
    [TextArea(3, 6)] public string description = "Tall cells packed with chloroplasts. Most photosynthesis happens here.";
    public AudioClip narration;
    public Color highlight = new Color(1f, 0.9f, 0.3f);
    public string taskId = "leaf";          // "leaf" for leaf layers, "posters" for info posters, empty = optional
    public int layersNeededForTask = 4;     // how many different objects must be clicked

    // Separate count per task, so posters and leaf layers don't mix
    static readonly System.Collections.Generic.Dictionary<string, int> counts =
        new System.Collections.Generic.Dictionary<string, int>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCounts() { counts.Clear(); }

    Renderer[] rends; MaterialPropertyBlock mpb; bool explored;
    AudioSource audioSrc;

    void Awake()
    {
        rends = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 1f;
    }

    public void HoverOn()  { SetGlow(highlight * 0.6f); }
    public void HoverOff() { SetGlow(Color.black); }

    public void Select()
    {
        if (InfoPanel.Instance) InfoPanel.Instance.Show(title, description, transform);
        if (narration) Narration.Play(audioSrc, narration);   // stops any other narration first
        if (!explored)
        {
            explored = true;
            if (string.IsNullOrEmpty(taskId)) return;       // optional reading, no task
            counts.TryGetValue(taskId, out int n);
            counts[taskId] = ++n;
            if (n >= layersNeededForTask && TaskTracker.Instance) TaskTracker.Instance.Complete(taskId);
        }
    }

    void SetGlow(Color c)
    {
        foreach (var r in rends)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", c);
            r.SetPropertyBlock(mpb);
        }
    }
}
