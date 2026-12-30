using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Station 1: the three seed drawers are closed when the level starts. Selecting one slides it open, and only then can its seed be taken.
// Any place in the open drawer can be pointed at: the seed that can be taken moves under the pointer.
// In the scene the drawers are placed open, which is also where they end up. NurseryLevel calls SetUp when the level starts.
// ini laci biji, station 1
public class NurseryDrawer : MonoBehaviour
{
    const string Cabinet = "Nursery Props/04 Potting and Seed Storage/Six-Drawer Seed Cabinet/";
    static readonly (string kind, string label, string box)[] All = { ("Pea", "Drawer A", "Cube (4)"), ("Sunflower", "Drawer B", "Cube (5)"), ("Tomato", "Drawer C", "Cube (2)") };
    const float OpenTime = 0.9f, FrontX = -0.16f, RimY = 0.07f, Width = 0.43f, Height = 0.3f;     // the front and rim of the drawer, seen from the middle of its seeds
    const float BedFront = -0.135f, BedBack = 0.314f;             // the brown bed runs from inside the front board to the back wall of the drawer
    const int SeedCount = 124;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public string Kind { get; private set; }
    public bool IsOpen { get; private set; }
    public Renderer Front => front;

    NurseryLevel level;
    XRSimpleInteractable handle;
    XRGrabInteractable seed;
    Transform[] parts;               // everything that slides
    Vector3[] openAt;
    Renderer[] inside;
    Renderer front;
    Vector3 shut;                    // from open to closed
    bool moving, resting;            // resting: the seed lies in the drawer
    Transform pile, home;
    BoxCollider tray;                // the whole inside of the drawer

    // buat nyiapin 3 laci pas mulai, terus ditutup
    public static void SetUp(NurseryLevel level)
    {
        var station = level.transform.parent.Find("Station 1 Choose");
        var wing = level.transform.parent.parent;
        var space = new Bounds(); bool any = false;
        foreach (var (kind, label, boxName) in All)
        {
            var box = wing.Find(Cabinet + boxName);
            var pile = station.Find(kind + " Seeds");
            var home = station.Find(kind + " Seed Home");
            if (!box || !pile || !home) { Debug.LogWarning("Drawer not found, it stays open: " + label, level); continue; }

            var g = new GameObject(label + " Handle");
            g.SetActive(false);                                   // the collider has to be there before the interactable wakes up
            g.transform.SetParent(station, false);
            g.transform.localPosition = pile.localPosition + new Vector3(FrontX, RimY - Height / 2f, 0f);
            g.AddComponent<BoxCollider>().size = new Vector3(0.05f, Height, Width);
            var d = g.AddComponent<NurseryDrawer>();
            d.handle = g.AddComponent<XRSimpleInteractable>();
            d.Kind = kind; d.level = level; d.front = box.GetComponent<Renderer>();
            d.seed = home.GetComponentInChildren<XRGrabInteractable>(true);

            Transform text = null;
            foreach (var t in station.GetComponentsInChildren<TMP_Text>(true)) if (t.text == label) text = t.transform;
            d.parts = text ? new[] { box, pile, home, g.transform, text } : new[] { box, pile, home, g.transform };
            d.inside = new[] { pile.GetComponent<Renderer>(), d.seed.GetComponent<Renderer>() };
            d.shut = box.parent.TransformVector(new Vector3(-box.localPosition.x, 0f, 0f));      // a closed drawer sits at x = 0 in the cabinet
            pile.GetComponent<MeshFilter>().sharedMesh = MakePile(kind, d.seed.GetComponent<MeshFilter>().sharedMesh);
            d.pile = pile; d.home = home;
            var where = box.GetComponent<Renderer>().bounds;       // still open here
            if (any) space.Encapsulate(where); else { space = where; any = true; }
            d.Close();
            g.SetActive(true);
        }
        if (any) KeepPlayerOut(station, space);
    }

    // In a headset the body follows the head. Leaning over a drawer would put it inside the wall in front of the drawers or inside a drawer that slides out,
    // and the player would be pushed back with a jerk. So there the body goes through them; the cabinet itself still stops it.
    // khusus headset: player boleh condong ke laci tanpa kedorong
    public static void LetPlayerLean(Transform level3, CharacterController body)
    {
        if (!body) return;
        foreach (var d in level3.GetComponentsInChildren<NurseryDrawer>(true)) foreach (var part in d.parts) foreach (var c in part.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(c, body);
        var wall = level3.Find("Station 1 Choose/Keep Player Out"); if (wall) Physics.IgnoreCollision(wall.GetComponent<Collider>(), body);
    }

    // The player cannot stand in the drawers or climb them. Hands, rays and seeds pass through (layer Ignore Raycast).
    // tembok ga keliatan biar player ga masuk ke laci
    static void KeepPlayerOut(Transform station, Bounds drawers)
    {
        var g = new GameObject("Keep Player Out") { layer = 2 };
        g.transform.SetParent(station, false);
        float floor = station.position.y;
        g.transform.position = new Vector3(drawers.center.x, floor + 1f, drawers.center.z);
        g.transform.rotation = Quaternion.identity;
        g.AddComponent<BoxCollider>().size = new Vector3(drawers.size.x, 2f, drawers.size.z);
    }

    // laci dipencet jadi kebuka, ditunjuk jadi terang
    void Awake()
    {
        handle.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Open(); });
        handle.firstHoverEntered.AddListener(a => { if (moving || IsOpen) return; Shine(1.7f); Haptics.Tick(a.interactorObject); });
        handle.lastHoverExited.AddListener(_ => Shine(1f));
    }

    // buat nutup laci di awal
    void Close()
    {
        openAt = new Vector3[parts.Length];
        for (int i = 0; i < parts.Length; i++) { openAt[i] = parts[i].position; parts[i].position += shut; }
        foreach (var r in inside) r.enabled = false;
        seed.enabled = false;
    }

    // buat buka laci
    public void Open() { if (!moving && !IsOpen) StartCoroutine(Slide()); }

    // buat animasi laci kebuka, abis itu bijinya baru bisa diambil
    IEnumerator Slide()
    {
        moving = true;
        Shine(1f);
        if (level.sfx) level.sfx.PlayOneShot(level.clickClip);
        foreach (var r in inside) r.enabled = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / OpenTime) { Place(XRSettings.isDeviceActive ? Mathf.SmoothStep(0f, 1f, t) : EaseOut(t)); yield return null; }
        Place(1f);
        tray = new GameObject("Tray").AddComponent<BoxCollider>();
        tray.transform.SetParent(pile, false);
        tray.center = new Vector3((BedFront + BedBack) / 2f, 0.04f, 0f); tray.size = new Vector3(BedBack - BedFront, 0.06f, 0.44f);
        seed.colliders.Add(tray);                                 // before it wakes up, so pointing here means pointing at the seed
        seed.selectEntered.AddListener(_ => resting = false);
        homeAt = home.position; seedAt = seed.transform.localPosition;
        seed.enabled = true; resting = true;
        IsOpen = true; moving = false;
        handle.enabled = false;
        GetComponent<Collider>().enabled = false;                 // out of the way of the seed
    }

    // bijinya geser ngikutin tempat yang ditunjuk, jadi gampang diambil
    void Update()
    {
        if (!IsOpen) return;
        if (!resting && !seed.isSelected && seed.transform.parent == home && home.position == homeAt && (seed.transform.position - homeAt).sqrMagnitude < 0.000004f) resting = true;
        tray.enabled = resting;
        if (!resting) return;
        var to = Vector3.zero;
        // In a headset a seed that creeps after the hand looks wrong; there it stays, and flies to the hand when it is taken.
        if (!XRSettings.isDeviceActive) foreach (var i in seed.interactorsHovering) if (!(i is XRSocketInteractor) && Pointed(i, out var p)) { to = p; break; }
        seed.transform.localPosition = Vector3.MoveTowards(seed.transform.localPosition, seedAt + to, Time.deltaTime * 3f);
    }
    Vector3 homeAt, seedAt;

    // Where a hand or ray points in the drawer, as a distance from the middle.
    // buat ngitung player nunjuk bagian mana di laci
    bool Pointed(IXRHoverInteractor who, out Vector3 p)
    {
        var hand = who.GetAttachTransform(seed).position; var at = pile.InverseTransformPoint(hand); float level = pile.InverseTransformPoint(homeAt).y;
        if (who is IXRRayProvider ray && at.magnitude > 0.3f)      // too far to touch: follow the ray down to the seeds
        {
            var from = ray.GetOrCreateRayOrigin(); Vector3 o = pile.InverseTransformPoint(from.position), d = pile.InverseTransformDirection(from.forward);
            if (d.y > -0.02f) { p = default; return false; }
            at = o + d * ((level - o.y) / d.y);
        }
        var off = new Vector3(Mathf.Clamp(at.x, -0.1f, 0.1f), level, Mathf.Clamp(at.z, -0.18f, 0.18f));
        p = home.InverseTransformVector(pile.TransformPoint(off) - homeAt);
        return true;
    }

    // buat naruh laci di posisi buka berapa persen
    void Place(float open) { for (int i = 0; i < parts.Length; i++) parts[i].position = openAt[i] + shut * (1f - open); }

    // quick pull, a little too far, then it settles
    // biar gerakan lacinya natural, kelewat dikit terus balik
    static float EaseOut(float t) { const float over = 0.9f; t -= 1f; return 1f + (over + 1f) * t * t * t + over * t * t; }

    // Brightens the wood itself, because this wood has no glow of its own.
    // buat bikin laci lebih terang pas ditunjuk
    void Shine(float k)
    {
        if (!front || !front.sharedMaterial.HasProperty(BaseColor)) return;
        if (k <= 1f) { front.SetPropertyBlock(null); return; }
        var c = front.sharedMaterial.GetColor(BaseColor);
        var b = new MaterialPropertyBlock();
        b.SetColor(BaseColor, new Color(c.r * k, c.g * k, c.b * k, c.a));
        front.SetPropertyBlock(b);
    }

    // Many small seeds on a brown bed, as one mesh, instead of the old pile of very large ones. "one" is the mesh of the seed that can be picked up.
    // buat bikin alas coklat + banyak biji di dalem laci
    public static Mesh MakePile(string kind, Mesh one)
    {
        const float z = 0.22f, y = 0.02f;
        var rnd = new System.Random(kind.Length);
        float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
        var uv = new Vector2(0.5625f, 0.1875f);                   // the brown "Sub" colour in the palette
        var bed = new Mesh
        {
            vertices = new[] { new Vector3(BedFront, y, -z), new Vector3(BedFront, y, z), new Vector3(BedBack, y, z), new Vector3(BedBack, y, -z) },
            normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
            uv = new[] { uv, uv, uv, uv },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
        var all = new CombineInstance[SeedCount + 1];
        all[0] = new CombineInstance { mesh = bed, transform = Matrix4x4.identity };
        for (int i = 1; i <= SeedCount; i++)
        {
            var at = new Vector3(R(BedFront + 0.03f, BedBack - 0.03f), y + R(0.006f, 0.018f), R(-0.185f, 0.185f));
            var turn = kind == "Sunflower" ? Quaternion.Euler(80f + R(-15f, 15f), R(0f, 360f), R(0f, 60f)) : Quaternion.Euler(R(-18f, 18f), R(0f, 360f), R(-18f, 18f));
            all[i] = new CombineInstance { mesh = one, transform = Matrix4x4.TRS(at, turn, Vector3.one * NurserySeed.Size * R(0.8f, 0.95f)) };
        }
        var mesh = new Mesh { name = kind + " Seeds" };
        mesh.CombineMeshes(all, true, true);
        if (Application.isPlaying) Destroy(bed); else DestroyImmediate(bed);
        return mesh;
    }
}
