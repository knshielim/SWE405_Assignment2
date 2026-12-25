using UnityEngine;
using UnityEngine.Rendering;

// Wing A guide, the same as Wing C's: a small glowing yellow star floats above the station of the next task,
// with a ring on the floor where the player can stand. A small golden arrow low in the view turns towards the star
// and disappears when the player stands in the ring. At the end of each level the star moves to the quiz board for the level check.
// Built by Chlorova > UI > 3. Match Wing C (it uses Wing C's star, ring and arrow).
public class WingAGuide : MonoBehaviour
{
    [System.Serializable]
    public class Spot { public string taskId; public Transform marker; public Transform stand; }

    public Transform star, ring;
    public Spot[] spots;
    public Spot quiz;
    public QuizManager quizManager;
    public Bounds area;                  // Wing A, in world space; the guide only shows while the player is inside

    const float RingRadius = 0.42f;
    Spot shown;
    Vector3 starSize;
    Transform arrow;
    Material arrowMaterial;
    Transform head;

    void Awake() { if (star) starSize = star.localScale; }

    Spot Next()
    {
        var tr = TaskTracker.Instance;
        if (!tr) return null;
        var t = tr.CurrentTask;
        if (t == null) return null;
        if (quizManager && quizManager.IsQuiz(t.id)) return quiz;     // the level check at the quiz board
        foreach (var s in spots) if (s.taskId == t.id) return s;
        return null;
    }

    void Update()
    {
        if (!head && Camera.main) head = Camera.main.transform;
        bool inside = head && area.Contains(head.position);
        var next = inside ? Next() : null;
        bool on = next != null && next.marker && next.stand;
        if (star.gameObject.activeSelf != on) star.gameObject.SetActive(on);
        if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on);
        shown = on ? next : null;
        if (!on) return;
        star.position = next.marker.position + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.025f);
        star.Rotate(0f, 50f * Time.deltaTime, 0f, Space.Self);
        star.localScale = starSize;
        ring.position = next.stand.position + Vector3.up * 0.02f;
        ring.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 2.2f));
        ring.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
    }

    // the small arrow in the view, like Wing C's
    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam || shown == null || !ring.gameObject.activeInHierarchy) { HideArrow(); return; }
        var toRing = ring.position - cam.transform.position; toRing.y = 0f;
        var toStar = shown.marker.position - cam.transform.position;
        if (toRing.magnitude <= RingRadius || toRing.magnitude > 30f) { HideArrow(); return; }
        if (!arrow) MakeArrow(cam.transform);
        if (!arrow) return;
        if (arrow.parent != cam.transform) arrow.SetParent(cam.transform, false);
        float depth = Mathf.Max(cam.stereoEnabled ? 1.1f : 0.3f, cam.nearClipPlane * 2f);
        var place = cam.stereoEnabled ? cam.transform.TransformPoint(new Vector3(0f, -depth * 0.25f, depth)) : cam.ViewportToWorldPoint(new Vector3(0.5f, 0.21f, depth));
        var way = toStar; way.y = 0f; if (way.sqrMagnitude < 0.09f) way = toRing;
        var toEye = (cam.transform.position - place).normalized;
        var up = Vector3.RotateTowards(Vector3.up, toEye, Mathf.Max(0f, Vector3.Angle(Vector3.up, toEye) - 60f) * Mathf.Deg2Rad, 0f);
        var tip = Vector3.ProjectOnPlane(way, up).normalized;
        if (tip.sqrMagnitude < 0.001f) { HideArrow(); return; }
        arrow.SetPositionAndRotation(place + tip * (depth * 0.035f), Quaternion.LookRotation(up, tip));
        arrow.localScale = Vector3.one * (depth * 0.085f);
        arrow.gameObject.SetActive(true);
    }

    void MakeArrow(Transform parent)
    {
        var shader = Resources.Load<Shader>("Nursery/GuideChevronSurface");
        var model = Resources.Load<GameObject>("Nursery/GuideChevron");
        if (!shader || !model) return;
        arrowMaterial = new Material(shader);
        arrow = Instantiate(model, parent, false).transform;
        arrow.name = "Wing A Guide Arrow";
        foreach (var r in arrow.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = arrowMaterial; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
    }

    void HideArrow() { if (arrow) arrow.gameObject.SetActive(false); }
    void OnDisable() { HideArrow(); }
    void OnDestroy() { if (arrow) Destroy(arrow.gameObject); if (arrowMaterial) Destroy(arrowMaterial); }
}
