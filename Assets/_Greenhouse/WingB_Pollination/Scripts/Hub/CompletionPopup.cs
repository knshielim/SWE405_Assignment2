using TMPro;
using UnityEngine;

// When every wing is complete, shows "Congratulations on completing Chlorova!" in front of the player,
// with confetti and a sound. Put this on an object that stays active; Panel is the (hidden) popup canvas.
public class CompletionPopup : MonoBehaviour
{
    public GameObject panel;                  // world-space canvas, hidden at start
    public TMP_Text titleText, detailText;
    [TextArea] public string title = "Congratulations on completing Chlorova!";
    public ParticleSystem confetti;
    public AudioSource sfx;
    public AudioClip celebrateClip;
    public float distance = 1.6f;             // metres in front of the player
    public float heightOffset = -0.1f;        // relative to eye height

    void Start()
    {
        if (panel) panel.SetActive(false);
        var p = GreenhouseProgress.Instance;
        if (p) p.onAllComplete.AddListener(Show);
    }

    void OnDestroy() { if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.onAllComplete.RemoveListener(Show); }

    public void Show()
    {
        var cam = Camera.main;
        if (!panel || !cam) return;
        Vector3 fwd = cam.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();

        panel.transform.position = cam.transform.position + fwd * distance + Vector3.up * heightOffset;
        panel.transform.rotation = Quaternion.LookRotation(fwd);
        if (titleText) titleText.text = title;
        if (detailText) detailText.text = Summary();
        panel.SetActive(true);

        if (confetti) { confetti.transform.position = panel.transform.position + Vector3.up * 0.4f; confetti.Play(); }
        if (sfx && celebrateClip) sfx.PlayOneShot(celebrateClip);
    }

    public void Hide() { if (panel) panel.SetActive(false); }

    string Summary()
    {
        var p = GreenhouseProgress.Instance;
        if (!p) return "";
        var sb = new System.Text.StringBuilder("You finished all three wings:\n");
        foreach (var w in p.wings)
            sb.AppendLine("<color=#3B6D11>Completed</color>  " + w.displayName + (w.score >= 0 ? "  (quiz " + w.score + ")" : ""));
        return sb.ToString();
    }

    [ContextMenu("Test: Show popup")] void TestShow() => Show();
}
