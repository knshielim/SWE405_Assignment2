using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Station 4: put the five growth stages on plinths 1 to 5. Adapted from Wing B's LabelSocketChecker
// (same slots, colours and eject), with explanations and Level 3's own task. Uses Wing B's NameTag and ReturnHome.
// Part 2 uses it again for the customers' orders on the cart.
public class NurseryOrder : MonoBehaviour
{
    [System.Serializable]
    public class Slot { public XRSocketInteractor socket; public string expectedId; public Renderer indicator; [HideInInspector] public bool correct; }

    public NurseryLevel level;
    public string task = "order", wrongLine = "Wrong_Order";
    public Slot[] slots;
    public Color rightColor = new Color(0.45f, 0.95f, 0.5f), wrongColor = new Color(1f, 0.35f, 0.3f);
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip;
    public float wrongEjectDelay = 0.5f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    bool solved;
    XRGrabInteractable[] pots;
    public XRGrabInteractable[] Pots { get { if (pots == null) pots = System.Array.ConvertAll(GetComponentsInChildren<NameTag>(true), t => t.GetComponent<XRGrabInteractable>()); return pots; } }
    public bool IsPlaced(XRGrabInteractable pot) { foreach (var s in slots) if (s.correct && s.socket.IsSelecting((IXRSelectInteractable)pot)) return true; return false; }

    void Awake()
    {
        var pot = SeedPot;
        if (pot && SeedIsTooBig(pot.sharedMesh)) ShrinkSeed(pot.mesh);        // .mesh is a copy, the file is not changed
    }

    // The seed on the first pot is part of the pot's mesh: its last 60 triangles.
    const int SeedVerts = 180;
    public MeshFilter SeedPot { get { foreach (var tag in GetComponentsInChildren<NameTag>(true)) if (tag.tagId == "Seed") return tag.GetComponent<MeshFilter>(); return null; } }
    public static bool SeedIsTooBig(Mesh mesh) => mesh && mesh.vertexCount > SeedVerts && LengthOf(mesh.vertices) > NurseryTank.SeedLength * 1.05f;

    static float LengthOf(Vector3[] v)
    {
        float longest = 0f;
        for (int i = v.Length - SeedVerts; i < v.Length; i++) for (int j = i + 1; j < v.Length; j++) longest = Mathf.Max(longest, (v[i] - v[j]).sqrMagnitude);
        return Mathf.Sqrt(longest);
    }

    // Makes only the seed smaller, not the pot.
    public static void ShrinkSeed(Mesh mesh)
    {
        var v = mesh.vertices; int first = v.Length - SeedVerts; float size = NurseryTank.SeedLength / LengthOf(v);
        var box = new Bounds(v[first], Vector3.zero);
        for (int i = first; i < v.Length; i++) box.Encapsulate(v[i]);
        var spot = new Vector3(box.center.x, box.min.y + box.size.y * 0.2f, box.center.z);      // where it lies on the soil
        for (int i = first; i < v.Length; i++) v[i] = spot + (v[i] - spot) * size;
        mesh.vertices = v; mesh.RecalculateBounds();
    }

    void OnEnable()
    {
        foreach (var s in slots)
        {
            var slot = s;
            slot.socket.selectEntered.AddListener(a => OnPlaced(slot, a));
            slot.socket.selectExited.AddListener(_ => { slot.correct = false; if (!solved) SetLight(slot, Color.white); });
        }
    }
    void OnDisable() { foreach (var s in slots) { s.socket.selectEntered.RemoveAllListeners(); s.socket.selectExited.RemoveAllListeners(); } }

    void OnPlaced(Slot slot, SelectEnterEventArgs args)
    {
        var tag = args.interactableObject.transform.GetComponent<NameTag>();
        if (!tag) return;
        bool now = level.IsNow(task);
        if (now && tag.tagId == slot.expectedId)
        {
            slot.correct = true;
            SetLight(slot, rightColor);
            if (sfx) sfx.PlayOneShot(rightClip);
            Haptics.Success(tag.LastHand);
            CheckAll();
            return;
        }
        SetLight(slot, wrongColor);
        if (sfx) sfx.PlayOneShot(wrongClip);
        Haptics.Fail(tag.LastHand);
        if (now) NurseryVoice.Say(slot.expectedId == "Seed" ? "Wrong_OrderFirst" : wrongLine); else level.NotYet();
        StartCoroutine(Eject(slot, tag));
    }

    IEnumerator Eject(Slot slot, NameTag tag)
    {
        yield return new WaitForSeconds(wrongEjectDelay);
        slot.socket.socketActive = false;              // stop it grabbing the pot straight back
        var pot = tag.GetComponent<XRGrabInteractable>();
        if (slot.socket.IsSelecting((IXRSelectInteractable)pot)) slot.socket.interactionManager.SelectExit((IXRSelectInteractor)slot.socket, (IXRSelectInteractable)pot);
        tag.Home.GoHomeSoon();
        yield return new WaitForSeconds(1.2f);
        slot.socket.socketActive = true;
        if (!slot.socket.hasSelection) SetLight(slot, Color.white);
    }

    void CheckAll()
    {
        if (solved) return;
        foreach (var s in slots) if (!s.correct) return;
        solved = true;
        level.PotsDone(task);
    }

    void SetLight(Slot slot, Color c) { var b = new MaterialPropertyBlock(); slot.indicator.GetPropertyBlock(b); b.SetColor(BaseColor, c); slot.indicator.SetPropertyBlock(b); }
}
