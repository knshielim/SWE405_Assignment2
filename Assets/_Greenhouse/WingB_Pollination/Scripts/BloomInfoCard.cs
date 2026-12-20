using TMPro;
using UnityEngine;

// The floating name + job card for Wing B. One in the scene (a small world-space Canvas).
// Shows above whatever you pass in, keeps turning to face the player, and hides itself after a while.
public class BloomInfoCard : MonoBehaviour
{
    public static BloomInfoCard Instance { get; private set; }

    public TMP_Text titleText, bodyText;
    public float heightOffset = 0.3f;
    public float hideAfter = 8f;            // seconds; 0 = stay until Hide()

    Transform anchor, head;
    float hideTime;

    void Awake() { Instance = this; gameObject.SetActive(false); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Show(string title, string body, Transform target)
    {
        titleText.text = title;
        bodyText.text = body;
        anchor = target;
        hideTime = hideAfter > 0 ? Time.time + hideAfter : float.MaxValue;
        gameObject.SetActive(true);
        Follow();
    }

    public void Hide() { gameObject.SetActive(false); }

    void LateUpdate()
    {
        if (Time.time >= hideTime) { Hide(); return; }
        Follow();
    }

    void Follow()
    {
        if (anchor) transform.position = anchor.position + Vector3.up * heightOffset;
        if (!head && Camera.main) head = Camera.main.transform;
        if (!head) return;
        Vector3 look = transform.position - head.position; look.y = 0f;
        if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(look);
    }
}
