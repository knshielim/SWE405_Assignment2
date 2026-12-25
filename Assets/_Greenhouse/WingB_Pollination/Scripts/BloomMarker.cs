using UnityEngine;
using UnityEngine.Rendering;

// The yellow star above the thing to use next, the ring on the floor where the player can stand, and the small golden arrow
// low in the view that turns towards the star. The same as Wing C's NurseryMarker; BloomSteps says where the star goes.
public class BloomMarker : MonoBehaviour
{
    public BloomHud hud;
    public Transform arrow, ring;
    [HideInInspector] public Transform spot;         // its first child is the place to stand

    const float RingRadius = 0.42f, Steepest = 60f;
    Transform at, guide;
    Material guideMaterial;
    Vector3 basePos, size;

    void Awake()
    {
        size = arrow.localScale;
        arrow.gameObject.SetActive(false);
        ring.gameObject.SetActive(false);
    }

    void Update()
    {
        var want = hud.Here ? spot : null;           // not while the player is in another wing
        if (want != at) Move(want);
        if (!at) return;
        arrow.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.025f);
        arrow.Rotate(0f, 50f * Time.deltaTime, 0f, Space.Self);
        ring.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 2.2f));
        ring.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
    }

    void Move(Transform to)
    {
        at = to;
        arrow.gameObject.SetActive(at);
        ring.gameObject.SetActive(at);
        if (!at) return;
        basePos = transform.InverseTransformPoint(at.position);
        arrow.localScale = size * at.localScale.x;
        // A bigger star stands against a bright background, so it is also a stronger yellow and hardly see-through
        MaterialPropertyBlock look = null;
        if (at.localScale.x > 1.01f)
        {
            look = new MaterialPropertyBlock();
            look.SetFloat("_Alpha", 0.95f);
            look.SetColor("_Light", new Color(1f, 0.84f, 0.1f));
            look.SetColor("_Deep", new Color(0.96f, 0.6f, 0f));
            look.SetFloat("_Shine", 0.06f);
        }
        arrow.GetComponent<MeshRenderer>().SetPropertyBlock(look);
        ring.position = at.GetChild(0).position + Vector3.up * 0.02f;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam || !at) { HideGuide(); return; }
        var toRing = ring.position - cam.transform.position; toRing.y = 0f;
        var toStar = at.position - cam.transform.position;
        if (toRing.magnitude <= RingRadius || toRing.magnitude > 30f || toStar.sqrMagnitude < 0.0001f) { HideGuide(); return; }

        if (!guide) MakeGuide(cam.transform);
        if (guide.parent != cam.transform) guide.SetParent(cam.transform, false);
        float depth = Mathf.Max(cam.stereoEnabled ? 1.1f : 0.3f, cam.nearClipPlane * 2f);
        var place = cam.stereoEnabled
            ? cam.transform.TransformPoint(new Vector3(0f, -depth * 0.25f, depth))
            : cam.ViewportToWorldPoint(new Vector3(0.5f, 0.21f, depth));

        // It lies flat like a compass and turns left and right. Seen from the side it leans just enough towards the eye.
        var way = toStar; way.y = 0f;
        if (way.sqrMagnitude < 0.09f) way = toRing;
        var toEye = (cam.transform.position - place).normalized;
        var up = Vector3.RotateTowards(Vector3.up, toEye, Mathf.Max(0f, Vector3.Angle(Vector3.up, toEye) - Steepest) * Mathf.Deg2Rad, 0f);
        var tip = Vector3.ProjectOnPlane(way, up).normalized;
        guide.SetPositionAndRotation(place + tip * (depth * 0.035f), Quaternion.LookRotation(up, tip));
        guide.localScale = Vector3.one * (depth * 0.085f);
        guide.gameObject.SetActive(true);
    }

    void MakeGuide(Transform parent)
    {
        guideMaterial = new Material(Resources.Load<Shader>("Nursery/GuideChevronSurface"));
        guide = Instantiate(Resources.Load<GameObject>("Nursery/GuideChevron"), parent, false).transform;
        guide.name = "Bloom Guide Arrow";
        foreach (var r in guide.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial = guideMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    void HideGuide() { if (guide) guide.gameObject.SetActive(false); }
    void OnDisable() { HideGuide(); }
    void OnDestroy() { if (guide) Destroy(guide.gameObject); if (guideMaterial) Destroy(guideMaterial); }
}
