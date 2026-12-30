using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Wing A guide, the same as Wing C's: a small glowing yellow star floats above the station of the next task,
// with a ring on the floor where the player can stand. A small golden arrow low in the view turns towards the star
// and disappears when the player stands in the ring. At the end of each level the star moves to the quiz board for the level check.
// Watering has steps of its own: tap, hose, watering can, and only then the seedlings (and back to the tap when the can is empty).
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

    // what to do now inside a task with steps ("" when the task itself says enough); shown by WingAHud
    public static string StepText { get; private set; } = "";

    const float RingRadius = 0.42f;
    Spot shown;
    Vector3 starSize;
    Transform arrow;
    Material arrowMaterial;
    Transform head;

    void Awake() { if (star) starSize = star.localScale; }
    void Start()
    {
        tap = FindFirstObjectByType<WaterTap>(); if (tap && tap.nozzle) hosePlace = tap.nozzle.transform.position;
        foreach (var c in WateringCan.All) if (area.Contains(c.transform.position)) cans.Add(c);      // Wing C has watering cans too
    }

    Spot Next()
    {
        var tr = TaskTracker.Instance;
        if (!tr) return null;
        var t = tr.CurrentTask;
        if (t == null) return null;
        if (quizManager && quizManager.IsQuiz(t.id)) return quiz;     // the level check at the quiz board
        foreach (var s in spots) if (s.taskId == t.id) return s.taskId == "water" ? WaterStep(s) : s;
        return null;
    }

    // ---------------------------------------------------------------- watering, step by step

    WaterTap tap;
    readonly List<WateringCan> cans = new List<WateringCan>();
    Vector3 hosePlace;                  // where the hose hangs
    Spot step;                          // the spot that moves along with the steps
    WateringCan full;                   // the can that was filled; it stays the one to use until it is empty

    Spot WaterStep(Spot seedlings)
    {
        if (!tap || !tap.nozzle || cans.Count == 0) return seedlings;

        if (full && full.Fill01 <= 0.01f) full = null;                       // empty: fill it again
        if (!full) foreach (var c in cans) if (c.IsFull) full = c;
        if (!full && !Held(tap.nozzle))                                      // a can that is only partly filled also works once it is carried away
            foreach (var c in cans) if (c.Fill01 > 0.3f && Held(c.GetComponent<XRGrabInteractable>())) full = c;

        if (full)
        {
            if (Held(full.GetComponent<XRGrabInteractable>())) { StepText = "Water 3 seedlings: tilt the can above them"; return seedlings; }
            StepText = "Pick up the full watering can";
            var there = full.transform.position;
            bool atPlants = (there - seedlings.stand.position).sqrMagnitude < (there - TapStand()).sqrMagnitude;
            return Show(there, atPlants ? seedlings.stand.position : TapStand());
        }
        if (!tap.isOn) { StepText = "First fill a watering can: turn on the tap"; return Show(tap.transform.position, TapStand()); }
        if (!Held(tap.nozzle)) { StepText = "Take the hose"; return Show(tap.nozzle.transform.position, TapStand()); }

        StepText = "Hold the hose above a watering can to fill it";
        WateringCan best = null; float nearest = float.MaxValue;
        foreach (var c in cans)
        {
            float d = (c.transform.position - tap.nozzle.transform.position).sqrMagnitude - c.Fill01 * 100f;    // one that already has water comes first
            if (d < nearest) { nearest = d; best = c; }
        }
        return Show(best.transform.position, TapStand());
    }

    // in front of the tap and the hose, within reach of the cans
    Vector3 TapStand()
    {
        var p = (tap.transform.position + hosePlace) * 0.5f;
        p.x += Mathf.Sign(area.center.x - p.x) * 1.15f;
        p.y = spots[0].stand.position.y;                 // the same floor as the other spots
        return p;
    }

    static bool Held(XRGrabInteractable g) => g && g.isSelected && !(g.interactorsSelecting[0] is XRSocketInteractor);

    Spot Show(Vector3 thing, Vector3 stand)
    {
        if (step == null)
        {
            step = new Spot { taskId = "water", marker = new GameObject("Spot water step").transform, stand = new GameObject("Stand").transform };
            step.marker.SetParent(transform, false); step.stand.SetParent(transform, false);
        }
        step.marker.position = new Vector3(thing.x, Mathf.Max(thing.y + 0.55f, 1.5f), thing.z);
        step.stand.position = stand;
        return step;
    }

    void Update()
    {
        if (!head && Camera.main) head = Camera.main.transform;
        bool inside = head && area.Contains(head.position);
        StepText = "";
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
    void OnDisable() { HideArrow(); StepText = ""; }
    void OnDestroy() { if (arrow) Destroy(arrow.gameObject); if (arrowMaterial) Destroy(arrowMaterial); }
}
