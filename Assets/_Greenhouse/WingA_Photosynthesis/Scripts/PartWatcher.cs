using UnityEngine;

// Debug helper: reports in the Console what happens to a part during Play
// (where it starts, if it falls / is moved far, or if something switches it off).
// Add with Chlorova > Assembly Room > Debug: Watch Parts. Remove afterwards with ... Stop Watching Parts.
public class PartWatcher : MonoBehaviour
{
    Vector3 last;
    float timer;

    void Start()
    {
        last = transform.position;
        var rb = GetComponent<Rigidbody>();
        var rends = GetComponentsInChildren<Renderer>(true);
        int shown = 0; foreach (var r in rends) if (r.enabled && r.gameObject.activeInHierarchy) shown++;
        Debug.Log($"[Watch] {name} START pos {transform.position:F2}  scale {transform.lossyScale:F3}  " +
                  $"rigidbody {(rb ? (rb.isKinematic ? "kinematic" : "DYNAMIC, gravity " + rb.useGravity) : "none")}  " +
                  $"renderers visible {shown}/{rends.Length}  static {gameObject.isStatic}", this);
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < 0.5f) return;
        timer = 0;
        if (Vector3.Distance(transform.position, last) > 0.3f)
        {
            var rb = GetComponent<Rigidbody>();
            Debug.LogWarning($"[Watch] {name} MOVED {last:F2} -> {transform.position:F2}  parent {(transform.parent ? transform.parent.name : "none")}  " +
                             $"rigidbody {(rb ? (rb.isKinematic ? "kinematic" : "DYNAMIC") : "none")}", this);
            last = transform.position;
        }
    }

    // The stack trace under this message shows WHICH script switched the part off
    void OnDisable() { if (Application.isPlaying) Debug.LogWarning($"[Watch] {name} was DISABLED (see stack trace below)", this); }
    void OnDestroy() { if (Application.isPlaying) Debug.LogWarning($"[Watch] {name} was DESTROYED", this); }
}
