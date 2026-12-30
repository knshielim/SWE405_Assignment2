using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Station 4: put the five growth stages on plinths 1 to 5. Adapted from Wing B's LabelSocketChecker
// (same slots, colours and eject), with explanations and Level 3's own task. Uses Wing B's NameTag and ReturnHome.
// Part 2 uses it again for the customers' orders on the cart.
// ini buat naruh pot di tempat yang bener, dipake di urutan tumbuh sama cart
public class NurseryOrder : MonoBehaviour
{
    // satu tempat pot, sama pot apa yang harusnya di situ
    [System.Serializable]
    public class Slot { public XRSocketInteractor socket; public string expectedId; public Renderer indicator; [HideInInspector] public bool correct; }

    public NurseryLevel level;
    public string task = "order", wrongLine = "Wrong_Order";
    public Slot[] slots;
    public Color rightColor = new Color(0.45f, 0.95f, 0.5f), wrongColor = new Color(1f, 0.35f, 0.3f);
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip;
    public float wrongEjectDelay = 0.5f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), BaseMap = Shader.PropertyToID("_BaseMap");
    bool solved;
    XRGrabInteractable[] pots;
    // semua pot yang bisa diambil
    public XRGrabInteractable[] Pots { get { if (pots == null) pots = System.Array.ConvertAll(GetComponentsInChildren<NameTag>(true), t => t.GetComponent<XRGrabInteractable>()); return pots; } }
    // pot ini udah di tempat yang bener belum
    public bool IsPlaced(XRGrabInteractable pot) { foreach (var s in slots) if (s.correct && s.socket.IsSelecting((IXRSelectInteractable)pot)) return true; return false; }

    // biji di pot pertama dikecilin kalo kegedean
    void Awake()
    {
        var pot = SeedPot;
        if (pot && SeedIsTooBig(pot.sharedMesh)) ShrinkSeed(pot.mesh);        // .mesh is a copy, the file is not changed
    }

    // The seed on the first pot is part of the pot's mesh: its last 60 triangles.
    const int SeedVerts = 180;
    // buat nyari pot yang isinya biji
    public MeshFilter SeedPot { get { foreach (var tag in GetComponentsInChildren<NameTag>(true)) if (tag.tagId == "Seed") return tag.GetComponent<MeshFilter>(); return null; } }
    // buat ngecek bijinya kegedean ga
    public static bool SeedIsTooBig(Mesh mesh) => mesh && mesh.vertexCount > SeedVerts && LengthOf(mesh.vertices) > NurseryTank.SeedLength * 1.05f;

    // buat ngukur panjang biji
    static float LengthOf(Vector3[] v)
    {
        float longest = 0f;
        for (int i = v.Length - SeedVerts; i < v.Length; i++) for (int j = i + 1; j < v.Length; j++) longest = Mathf.Max(longest, (v[i] - v[j]).sqrMagnitude);
        return Mathf.Sqrt(longest);
    }

    // Makes only the seed smaller, not the pot.
    // buat ngecilin bijinya doang, potnya engga
    public static void ShrinkSeed(Mesh mesh)
    {
        var v = mesh.vertices; int first = v.Length - SeedVerts; float size = NurseryTank.SeedLength / LengthOf(v);
        var box = new Bounds(v[first], Vector3.zero);
        for (int i = first; i < v.Length; i++) box.Encapsulate(v[i]);
        var spot = new Vector3(box.center.x, box.min.y + box.size.y * 0.2f, box.center.z);      // where it lies on the soil
        for (int i = first; i < v.Length; i++) v[i] = spot + (v[i] - spot) * size;
        mesh.vertices = v; mesh.RecalculateBounds();
    }

    // mulai dengerin pot ditaruh, diambil, atau dilepas
    void OnEnable()
    {
        foreach (var s in slots)
        {
            var slot = s;
            slot.socket.selectEntered.AddListener(a => OnPlaced(slot, a));
            slot.socket.selectExited.AddListener(_ => { slot.correct = false; if (!solved) SetLight(slot, Color.white); });
        }
        foreach (var p in Pots) p.selectExited.AddListener(OnLetGo);
    }

    // A pot that is held at a distance can look as if it stands on a plinth while it is still half a metre in front of it. Let go there, and it goes on that plinth,
    // instead of back to the table. It has to be close to the plinth, or cover it as seen by the player.
    const float Close = 0.3f, Covers = 7f, TooFar = 0.95f, PotMiddle = 0.14f;
    [System.NonSerialized] public bool helps = true;

    // pot dilepas deket tempatnya, langsung ditaruhin
    void OnLetGo(SelectExitEventArgs a)
    {
        if (!helps || a.isCanceled || a.interactorObject is XRSocketInteractor || !isActiveAndEnabled) return;
        var pot = a.interactableObject as XRGrabInteractable; var slot = Meant(pot.transform.position);
        if (slot != null) StartCoroutine(PutOn(slot, pot));
    }

    // buat nebak player maksudnya mau naruh di mana
    Slot Meant(Vector3 pot)
    {
        var eye = Camera.main; var up = Vector3.up * PotMiddle; Slot best = null; float least = 1f;
        foreach (var s in slots)
        {
            if (s.socket.hasSelection || !s.socket.socketActive) continue;
            var at = s.socket.attachTransform.position; float far = Vector3.Distance(pot, at), miss = far / Close;
            if (eye && far < TooFar) miss = Mathf.Min(miss, Vector3.Angle(pot + up - eye.transform.position, at + up - eye.transform.position) / Covers);
            if (miss < least) { least = miss; best = s; }
        }
        return best;
    }

    // buat naruh pot ke tempatnya
    IEnumerator PutOn(Slot slot, XRGrabInteractable pot)
    {
        yield return null;                             // usually the plinth has already taken it by itself
        if (pot.isSelected || slot.socket.hasSelection || !slot.socket.socketActive) yield break;
        slot.socket.interactionManager.SelectEnter((IXRSelectInteractor)slot.socket, (IXRSelectInteractable)pot);
    }

    // berhenti dengerin pot
    void OnDisable() { foreach (var p in Pots) if (p) p.selectExited.RemoveListener(OnLetGo); foreach (var s in slots) { s.socket.selectEntered.RemoveAllListeners(); s.socket.selectExited.RemoveAllListeners(); } }

    // buat ngecek pot yang ditaruh bener apa salah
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

    // kalo salah, potnya dikeluarin terus balik ke meja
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

    // buat ngecek semua pot udah bener belum
    void CheckAll()
    {
        if (solved) return;
        foreach (var s in slots) if (!s.correct) return;
        solved = true;
        level.PotsDone(task);
    }

    // Every plinth has its own colour. Right and wrong replace it, so they look the same everywhere; white brings it back.
    // warna tempatnya: hijau bener, merah salah
    void SetLight(Slot slot, Color c)
    {
        if (c == Color.white) { slot.indicator.SetPropertyBlock(null); return; }
        var b = new MaterialPropertyBlock(); b.SetTexture(BaseMap, Texture2D.whiteTexture); b.SetColor(BaseColor, c); slot.indicator.SetPropertyBlock(b);
    }
}
