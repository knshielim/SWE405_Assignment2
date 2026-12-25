using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows "Wing A complete!" in front of the player when a wing is finished, with the wings done so far,
// then hides again after a few seconds. When the last wing is finished the congratulations (CompletionPopup)
// shows instead. Listens to GreenhouseProgress; it doesn't change any wing.
public class WingCompleteScreen : MonoBehaviour
{
    public GameObject panel;                     // world-space canvas, hidden at start
    public TMP_Text titleText, detailText, footerText;
    public Image[] rowChecks;                    // one per wing, in GreenhouseProgress order
    public TMP_Text[] rowLabels;
    public Sprite checkOn, checkOff;
    public Color pendingColor = new Color32(0x2B, 0x1B, 0x12, 255), doneColor = new Color32(0x3F, 0x61, 0x48, 255);
    public AudioSource sfx;
    public AudioClip doneClip;
    public float seconds = 7f;
    public float distance = 1.6f, heightOffset = -0.1f;

    float hideAt = -1f;

    void Start()
    {
        if (panel) panel.SetActive(false);
        var p = GreenhouseProgress.Instance;
        if (p) p.onWingCompleted.AddListener(Show);
        else Debug.LogWarning("WingCompleteScreen: no GreenhouseProgress in the scene.", this);
    }

    void OnDestroy() { if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.onWingCompleted.RemoveListener(Show); }

    void Update() { if (hideAt > 0 && Time.time >= hideAt) { hideAt = -1f; if (panel) panel.SetActive(false); } }

    public void Show(string id)
    {
        var p = GreenhouseProgress.Instance;
        if (!p || p.AllComplete) return;         // the congratulations takes over after the last wing
        var cam = Camera.main;
        if (!panel || !cam) return;
        var wing = p.Get(id);

        Vector3 fwd = cam.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        panel.transform.position = cam.transform.position + fwd * distance + Vector3.up * heightOffset;
        panel.transform.rotation = Quaternion.LookRotation(fwd);

        int done = p.wings.FindAll(w => w.complete).Count;
        if (titleText) titleText.text = "Wing " + id + " complete!";
        if (detailText) detailText.text = (wing != null ? wing.displayName : "") + (wing != null && wing.score >= 0 ? "  ·  quiz score " + wing.score : "");
        for (int i = 0; i < p.wings.Count; i++)
        {
            var w = p.wings[i];
            if (rowChecks != null && i < rowChecks.Length && rowChecks[i]) rowChecks[i].sprite = w.complete ? checkOn : checkOff;
            if (rowLabels != null && i < rowLabels.Length && rowLabels[i]) { rowLabels[i].text = "Wing " + w.id + " · " + w.displayName; rowLabels[i].color = w.complete ? doneColor : pendingColor; }
        }
        if (footerText) footerText.text = done + " of " + p.wings.Count + " wings done. Pick your next wing!";
        panel.SetActive(true);
        hideAt = Time.time + seconds;
        if (sfx && doneClip) sfx.PlayOneShot(doneClip);
    }

    [ContextMenu("Test: Show for Wing A")] void TestA() => Show("A");
}
