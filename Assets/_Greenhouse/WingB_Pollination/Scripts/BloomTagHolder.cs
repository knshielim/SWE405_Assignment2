using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// A tag holder of the labelling game. It shows a "?" until a name tag is in it.
// The holders, their lines and the placed tags can only be seen during the label task, so they never cover the flower,
// the bee or the fruit. The tags stay in their holders, so the labels still count as done.
// Put in place by Bloom Lab > 1i. Fix The Name Tag Game.
public class BloomTagHolder : MonoBehaviour
{
    public XRSocketInteractor socket;
    public Renderer[] frame;                 // the holder itself (and for one of them the sign on the tray)
    public LineRenderer line;                // from the holder to the flower part
    public TMP_Text question;
    public float stayAfter = 3f;             // seconds to enjoy the green labels before they go

    float doneSince = -1f;
    bool tagHidden;

    void OnEnable() { Refresh(); }
    void Update() { Refresh(); }

    void Refresh()
    {
        var level = BloomLevel.Instance;                         // without the guided level everything stays in view
        bool done = level && level.tracker.IsDone("labels");
        if (done && doneSince < 0f) doneSince = Time.time;
        bool over = done && Time.time - doneSince >= stayAfter;
        bool show = !level || level.tracker.IsNow("labels") || done && !over;

        foreach (var r in frame) if (r && r.enabled != show) r.enabled = show;
        if (line && line.enabled != show) line.enabled = show;
        bool ask = show && !socket.hasSelection;
        if (question && question.gameObject.activeSelf != ask) question.gameObject.SetActive(ask);
        if (over && !tagHidden && socket.hasSelection) HideTag();
    }

    // Only out of sight and out of reach: the holder keeps the tag
    void HideTag()
    {
        tagHidden = true;
        var tag = socket.interactablesSelected[0].transform;
        foreach (var r in tag.GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var c in tag.GetComponentsInChildren<Collider>()) c.enabled = false;
    }
}
