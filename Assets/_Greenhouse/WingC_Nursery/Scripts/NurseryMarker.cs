using UnityEngine;
using UnityEngine.Rendering;

// The yellow marker: a small see-through star with a soft light floats above the thing to use next, with a ring on the floor where the player can stand.
// A small golden arrow low in the view lies flat and turns towards the star. It disappears when the player stands in the ring.
// All of it is only there while the player is inside this wing: in the hub everybody chooses where to go.
// ini bintang kuning, ring di lantai, sama panah penunjuk arah
public class NurseryMarker : MonoBehaviour
{
    public Transform arrow, ring;
    public Transform[] spots;       // one per task; the spot's first child is the place to stand
    [HideInInspector] public Transform focus;      // a task with more than one place can point somewhere else for a while
    int shown = -1;
    Transform at;
    Vector3 basePos;
    const float RingRadius = 0.42f, Steepest = 60f;
    Transform guide;
    Material guideMaterial;
    public bool GuideShown => guide && guide.gameObject.activeSelf;

    Vector3 size;
    NurseryHud hud;
    bool on;                        // there is a next task
    float spotSize = 1f, grown;     // the star and the ring grow and shrink at the door instead of popping up
    bool Inside => !hud || hud.Here;
    // buat nyimpen ukuran bintang, nyari HUD
    void Awake() { size = arrow.localScale; hud = transform.parent.GetComponentInChildren<NurseryHud>(true); }
    // bintang langsung ke task pertama
    void Start() { Refresh(); }
    // bintang sama ring muter dan naik turun
    void Update()
    {
        Refresh();
        grown = Mathf.MoveTowards(grown, Inside ? 1f : 0f, Time.deltaTime * 2.5f);
        bool show = on && grown > 0f; float big = Mathf.SmoothStep(0f, 1f, grown);
        if (arrow.gameObject.activeSelf != show) { arrow.gameObject.SetActive(show); ring.gameObject.SetActive(show); }
        if (!show) return;
        arrow.localScale = size * (spotSize * big);
        arrow.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.025f);
        arrow.Rotate(0f, 50f * Time.deltaTime, 0f, Space.Self);
        ring.localScale = Vector3.one * (big * (1f + 0.05f * Mathf.Sin(Time.time * 2.2f)));
        ring.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
    }
    // buat mindahin bintang ke task berikutnya
    void Refresh()
    {
        if (!NurseryTracker.Instance) return;
        int n = NurseryTracker.Instance.DoneCount;
        on = n < spots.Length;
        var spot = focus ? focus : on ? spots[n] : null;
        if (n == shown && spot == at) return;
        shown = n; at = spot;
        if (!on) return;
        basePos = transform.InverseTransformPoint(spot.position);
        // a spot against a bright background, like the Start sign, has a bigger star; that one is also a strong yellow and hardly see-through
        spotSize = spot.localScale.x;
        MaterialPropertyBlock look = null;
        if (spot.localScale.x > 1.01f) { look = new MaterialPropertyBlock(); look.SetFloat("_Alpha", 0.95f); look.SetColor("_Light", new Color(1f, 0.84f, 0.1f)); look.SetColor("_Deep", new Color(0.96f, 0.6f, 0f)); look.SetFloat("_Shine", 0.06f); }
        arrow.GetComponent<MeshRenderer>().SetPropertyBlock(look);
        ring.position = spot.GetChild(0).position + Vector3.up * 0.02f;
    }

    // panah kecil di depan player, nunjuk ke bintang
    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam || !at || !Inside || !ring.gameObject.activeInHierarchy) { HideGuide(); return; }
        var toRing = ring.position - cam.transform.position; toRing.y = 0f;
        var toMarker = at.position - cam.transform.position;
        if (toRing.magnitude <= RingRadius || toRing.magnitude > 30f || toMarker.sqrMagnitude < 0.0001f) { HideGuide(); return; }

        if (!guide) MakeGuide(cam.transform);
        if (guide.parent != cam.transform) guide.SetParent(cam.transform, false);
        float depth = Mathf.Max(cam.stereoEnabled ? 1.1f : 0.3f, cam.nearClipPlane * 2f);
        var place = cam.stereoEnabled ? cam.transform.TransformPoint(new Vector3(0f, -depth * 0.25f, depth)) : cam.ViewportToWorldPoint(new Vector3(0.5f, 0.21f, depth));      // just above the story text
        // It lies flat, like a compass on a table, and turns only to the left and right: a star behind the player makes it point back at the player.
        // Seen from the side a flat arrow would be a thin line, so then it leans just enough towards the eye.
        var way = toMarker; way.y = 0f; if (way.sqrMagnitude < 0.09f) way = toRing;
        var toEye = (cam.transform.position - place).normalized;
        var up = Vector3.RotateTowards(Vector3.up, toEye, Mathf.Max(0f, Vector3.Angle(Vector3.up, toEye) - Steepest) * Mathf.Deg2Rad, 0f);
        var tip = Vector3.ProjectOnPlane(way, up).normalized;
        guide.SetPositionAndRotation(place + tip * (depth * 0.035f), Quaternion.LookRotation(up, tip));      // the tip is the arrow's own +Y
        guide.localScale = Vector3.one * (depth * 0.085f);
        guide.gameObject.SetActive(true);
    }
    // buat bikin panahnya, jadi child-nya kamera player
    void MakeGuide(Transform parent)
    {
        guideMaterial = new Material(Resources.Load<Shader>("Nursery/GuideChevronSurface"));
        guide = Instantiate(Resources.Load<GameObject>("Nursery/GuideChevron"), parent, false).transform;
        guide.name = "Nursery Guide Arrow";
        foreach (var r in guide.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = guideMaterial; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
    }
    // buat sembunyiin panah kalo udah nyampe
    void HideGuide() { if (guide) guide.gameObject.SetActive(false); }
    // panah ikut ilang kalo script mati
    void OnDisable() { HideGuide(); }
    // buat hapus panahnya
    void OnDestroy() { if (guide) Destroy(guide.gameObject); if (guideMaterial) Destroy(guideMaterial); }
}
