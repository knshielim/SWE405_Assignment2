using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Water tap + hose for filling the watering can.
// - Turn the tap on: Toggle() from a button, or SetValue(0..1) from an XRKnob.
// - Grab the hose nozzle and hold it over a watering can's opening: the can fills.
// - The hose is drawn as a sagging line from the tap to the nozzle; let go and the nozzle returns to its hook.
public class WaterTap : MonoBehaviour
{
    [Header("Hose")]
    public Transform tapOutlet;              // where the hose leaves the tap
    public XRGrabInteractable nozzle;        // the grabbable hose end
    public Transform nozzleTip;              // where the water comes out (child of the nozzle)
    public Transform hoseEnd;                // optional: where the hose joins the nozzle (child of the nozzle)
    public LineRenderer hoseLine;            // optional: flat line (use Hose Tube instead for a round hose)
    public MeshFilter hoseTube;              // recommended: an object with MeshFilter + MeshRenderer (hose material)
    public float hoseRadius = 0.025f;
    public int tubeSides = 10;
    public int hoseSegments = 28;
    public float hoseSag = 0.25f;
    public Vector3 hoseLeaves = new Vector3(0f, -0.2f, -1f);   // direction in which the hose comes off the reel
    public float floorHeight = 0.09f;
    public bool returnToHookWhenReleased = true;

    [Header("Water")]
    public bool isOn;
    public ParticleSystem nozzleWater;       // stream from the nozzle tip
    public AudioSource runningSound;         // looping
    public float fillRadius = 0.15f;         // how close the water must land to a can's opening
    public float helpWithin = 0.45f;         // this close to a can, the water bends into its opening

    [Header("Events (e.g. for VoiceHints.MarkDone)")]
    public UnityEvent onTurnedOn;
    public UnityEvent onNozzleGrabbed;

    Vector3 hookPos; Quaternion hookRot;
    bool saidOn, saidGrab;

    void Awake()
    {
        if (nozzle)
        {
            hookPos = nozzle.transform.position;
            hookRot = nozzle.transform.rotation;
            nozzle.selectEntered.AddListener(_ => { if (!saidGrab) { saidGrab = true; onNozzleGrabbed.Invoke(); } });
            nozzle.selectExited.AddListener(_ => { if (returnToHookWhenReleased) ReturnNozzle(); });
        }
        if (!nozzleTip && nozzle) nozzleTip = nozzle.transform;
        Apply();
    }

    public void Toggle() => SetOn(!isOn);
    public void SetValue(float v) => SetOn(v > 0.2f);   // for XRKnob On Value Change (Dynamic float)

    public void SetOn(bool on)
    {
        isOn = on;
        if (on && !saidOn) { saidOn = true; onTurnedOn.Invoke(); }
        Apply();
    }

    void Apply()
    {
        if (nozzleWater) { if (isOn) nozzleWater.Play(); else nozzleWater.Stop(); }
        if (runningSound) { if (isOn && !runningSound.isPlaying) runningSound.Play(); else if (!isOn) runningSound.Stop(); }
    }

    void ReturnNozzle()
    {
        var rb = nozzle.GetComponent<Rigidbody>();
        if (rb && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        nozzle.transform.SetPositionAndRotation(hookPos, hookRot);
    }

    void Update()
    {
        DrawHose();
        if (!isOn || !nozzleTip) return;
        if (nozzleWater)
        {
            if (hookLifetime < 0f) hookLifetime = nozzleWater.main.startLifetime.constant;
            if (nozzle && nozzle.isSelected) { Aim(); Pour(); }
            else { var main = nozzleWater.main; main.startLifetime = hookLifetime; if (knowsStraight) nozzleWater.transform.localRotation = straight; }     // only a short spray on the hook
            return;
        }

        foreach (var can in WateringCan.All)
        {
            if (!can.fillPoint) continue;
            if (Vector3.Distance(nozzleTip.position, can.fillPoint.position) <= fillRadius)
                { can.AddWater(Time.deltaTime); can.Hit(); }
        }
    }

    Quaternion straight;            // the direction of the spray, seen from the nozzle
    bool knowsStraight;
    float hookLifetime = -1f;

    // Close above a can that is not full yet, the water bends into its opening. That is much easier than aiming exactly.
    void Aim()
    {
        var water = nozzleWater.transform;
        if (!knowsStraight) { knowsStraight = true; straight = water.localRotation; }
        water.localRotation = straight;
        WateringCan best = null; float nearest = helpWithin;
        foreach (var can in WateringCan.All)
        {
            if (!can.fillPoint || can.IsFull) continue;
            var to = can.fillPoint.position - water.position;
            if (to.y > 0.05f || to.magnitude >= nearest) continue;
            nearest = to.magnitude; best = can;
        }
        if (best && nearest > 0.02f) water.rotation = Quaternion.LookRotation(best.fillPoint.position - water.position + Vector3.up * (0.15f * nearest));
    }

    // Follows the water through the air: whichever can it lands in fills up, and the drops end where the water lands.
    void Pour()
    {
        var main = nozzleWater.main;
        Vector3 p = nozzleWater.transform.position, v = nozzleWater.transform.forward * main.startSpeed.constant;
        Vector3 pull = Physics.gravity * main.gravityModifier.constant;
        const float step = 0.02f;
        float t = 0f; bool landed = false;
        while (t < 1f && !landed)
        {
            foreach (var can in WateringCan.All)
            {
                if (!can.fillPoint) continue;
                var off = p - can.fillPoint.position;
                if (Mathf.Abs(off.y) > 0.1f || new Vector2(off.x, off.z).magnitude > fillRadius) continue;
                can.AddWater(Time.deltaTime); can.Hit();
                landed = true; t += 0.05f;          // the drops still fall a little way into the can
                break;
            }
            if (landed) break;
            var next = p + v * step; v += pull * step; t += step;
            if (Physics.Linecast(p, next, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.rigidbody) landed = true;
            p = next;
        }
        main.startLifetime = Mathf.Max(0.08f, t);
    }

    Vector3[] points;
    Mesh tubeMesh;

    void DrawHose()
    {
        if (!tapOutlet || !nozzle) return;
        Vector3 a = tapOutlet.position, b = hoseEnd ? hoseEnd.position : nozzle.transform.position;
        int n = Mathf.Max(2, hoseSegments) + 1;
        if (points == null || points.Length != n) points = new Vector3[n];

        // The hose leaves the reel sideways and arrives in line with the nozzle, so it looks like one piece.
        Vector3 axis = nozzleTip ? (b - nozzleTip.position).normalized : Vector3.zero;   // from the spray end back to the hose end
        float length = Vector3.Distance(a, b);
        Vector3 straight = b + axis * 0.05f;                                              // a short straight bit behind the nozzle
        Vector3 leave = a + hoseLeaves.normalized * Mathf.Clamp(length * 0.35f, 0.1f, 0.6f);
        Vector3 arrive = straight + axis * Mathf.Clamp(length * 0.35f, 0.12f, 0.5f);
        float sag = hoseSag + 0.2f * length;
        for (int i = 0; i < n - 1; i++)
        {
            float t = i / (float)(n - 2), u = 1f - t;
            Vector3 p = u * u * u * a + 3f * u * u * t * leave + 3f * u * t * t * arrive + t * t * t * straight;
            p.y = Mathf.Max(floorHeight + hoseRadius, p.y - sag * 16f * t * t * u * u);  // droops in the middle, never through the floor
            points[i] = p;
        }
        points[n - 1] = b;

        if (hoseLine)
        {
            hoseLine.positionCount = n;
            hoseLine.SetPositions(points);
        }
        if (hoseTube) BuildTube();
    }

    // Builds a round tube mesh along the points
    void BuildTube()
    {
        if (!tubeMesh)
        {
            tubeMesh = new Mesh { name = "HoseTube" };
            tubeMesh.MarkDynamic();
            hoseTube.sharedMesh = tubeMesh;
        }
        int n = points.Length, sides = Mathf.Max(3, tubeSides);
        var verts = new Vector3[n * (sides + 1)];
        var uvs = new Vector2[verts.Length];
        var tris = new int[(n - 1) * sides * 6];
        Transform tr = hoseTube.transform;

        Vector3 prevNormal = Vector3.zero;
        for (int i = 0; i < n; i++)
        {
            Vector3 tangent = (i < n - 1 ? points[i + 1] - points[i] : points[i] - points[i - 1]).normalized;
            Vector3 normal = i == 0 ? Vector3.Cross(tangent, Vector3.up) : Vector3.ProjectOnPlane(prevNormal, tangent);
            if (normal.sqrMagnitude < 1e-6f) normal = Vector3.Cross(tangent, Vector3.right);
            normal.Normalize();
            prevNormal = normal;
            Vector3 binormal = Vector3.Cross(tangent, normal);

            for (int k = 0; k <= sides; k++)
            {
                float ang = k / (float)sides * Mathf.PI * 2f;
                Vector3 offset = (normal * Mathf.Cos(ang) + binormal * Mathf.Sin(ang)) * hoseRadius;
                int v = i * (sides + 1) + k;
                verts[v] = tr.InverseTransformPoint(points[i] + offset);
                uvs[v] = new Vector2(k / (float)sides, i / (float)(n - 1) * 4f);
            }
        }

        int ti = 0;
        for (int i = 0; i < n - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                int a0 = i * (sides + 1) + k, b0 = a0 + sides + 1;
                tris[ti++] = a0; tris[ti++] = a0 + 1; tris[ti++] = b0;
                tris[ti++] = a0 + 1; tris[ti++] = b0 + 1; tris[ti++] = b0;
            }

        tubeMesh.Clear();
        tubeMesh.vertices = verts;
        tubeMesh.uv = uvs;
        tubeMesh.triangles = tris;
        tubeMesh.RecalculateNormals();
        tubeMesh.RecalculateBounds();
    }

    void OnDrawGizmosSelected()
    {
        if (!nozzleTip) return;
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.6f);
        Gizmos.DrawWireSphere(nozzleTip.position, fillRadius);
    }
}
