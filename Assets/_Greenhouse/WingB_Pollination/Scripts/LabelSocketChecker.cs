using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// The labelling game: one XR Socket Interactor next to each flower part.
// Right tag: stays, light goes green, success sound + buzz.
// Wrong tag: light flashes red, fail sound + buzz, the tag is pushed out and flies home.
// No other holder can catch it on the way: the player has to pick it up and try again.
// A held tag already sits in the holder it is pointed at, lit up, until the player lets go (BloomTagSnap).
// All right: confetti and the "labels" task is done. Wires its own socket events (nothing to hook up).
public class LabelSocketChecker : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    [System.Serializable]
    public class Slot
    {
        public XRSocketInteractor socket;
        public string expectedId = "Stigma";
        public Renderer indicator;            // small light/disc next to the socket
        [HideInInspector] public bool correct;
        [System.NonSerialized] public BloomTagSnap chosenBy;       // the held tag that sits in it now
        [System.NonSerialized] public Transform placing;           // the tag that was just let go in it
    }

    public Slot[] slots;
    public Color emptyColor = Color.gray, rightColor = new Color(0.23f, 0.65f, 0.36f), wrongColor = new Color(0.85f, 0.33f, 0.31f);
    public ParticleSystem confetti;
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip, allDoneClip;
    public float wrongEjectDelay = 0.5f;

    // How close to a holder a tag jumps into it, how far it must go to leave again, and from how far away a ray may point at a holder
    const float SnapReach = 0.12f, LeaveReach = 0.17f, RayReach = 3f, HeldByRay = 0.3f, Sticky = 0.02f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    MaterialPropertyBlock block;
    bool solved;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        foreach (var s in slots) s.socket.showInteractableHoverMeshes = false;       // no blue copy: the tag itself sits in the holder
    }

    void Start()
    {
        foreach (var t in transform.parent.GetComponentsInChildren<NameTag>(true))
        {
            var tag = t; BloomTagSnap snap = null;
            var grab = tag.GetComponent<XRGrabInteractable>();
            grab.selectEntered.AddListener(a =>
            {
                if (a.interactorObject is XRSocketInteractor) return;
                if (!snap) snap = BloomTagSnap.Prepare(this, grab);
                snap.Begin(a.interactorObject);
            });
            grab.selectExited.AddListener(a =>
            {
                if (a.interactorObject is XRSocketInteractor || !snap) return;
                var slot = snap.On;
                snap.End();
                if (slot == null) return;                                    // ReturnHome brings it back to the tray
                slot.chosenBy = null;
                if (a.isCanceled) SetLight(slot, emptyColor); else StartCoroutine(Place(slot, grab));
            });
        }
    }

    void OnEnable()
    {
        foreach (var s in slots)
        {
            var slot = s;
            slot.socket.selectEntered.AddListener(a => OnPlaced(slot, a));
            slot.socket.selectExited.AddListener(_ => { slot.correct = false; SetLight(slot, emptyColor); });
            slot.socket.hoverFilters.Add(this);
            slot.socket.selectFilters.Add(this);
            SetLight(slot, emptyColor);
        }
    }

    // ------------------------------------------------------------------ which holder may take a tag
    public bool canProcess => isActiveAndEnabled;
    public bool Process(IXRHoverInteractor holder, IXRHoverInteractable thing) => MayTake(holder as XRSocketInteractor, thing.transform);
    public bool Process(IXRSelectInteractor holder, IXRSelectInteractable thing) => MayTake(holder as XRSocketInteractor, thing.transform);

    bool MayTake(XRSocketInteractor holder, Transform thing)
    {
        if (!holder) return true;
        if (holder.hasSelection && holder.interactablesSelected[0].transform == thing) return true;     // it is already in there
        if (!thing.GetComponent<NameTag>()) return true;                                                // sorted out in OnPlaced
        foreach (var s in slots) if (s.socket == holder) return s.placing == thing;                     // only where the player let it go
        return false;
    }

    public static Transform PlaceOf(Slot s) => s.socket.attachTransform ? s.socket.attachTransform : s.socket.transform;

    // The holder that a held tag belongs to right now, or null. In the hand the tag itself has to be near.
    // On a ray (also in Mouse Mode) the point where the player holds the tag decides, because depth is hard to judge.
    public Slot SlotAt(BloomTagSnap who, Vector3 tag, Vector3 from, Vector3 aim)
    {
        if (!isActiveAndEnabled || !BloomLevel.Allows("labels")) return null;
        Slot best = null; float least = float.MaxValue;
        var ray = aim - from;
        bool far = ray.magnitude > HeldByRay;
        foreach (var s in slots)
        {
            var to = PlaceOf(s).position;
            float away = Vector3.Distance(tag, to);
            if (far)
            {
                float along = Vector3.Dot(to - from, ray.normalized);
                if (along <= 0f || along > RayReach) continue;
                away = Vector3.Cross(ray.normalized, to - from).magnitude;
            }
            if (away > (who.On == s ? LeaveReach : SnapReach)) continue;
            if (who.On == s) away -= Sticky;                     // no flicker halfway between two holders
            if (away < least) { least = away; best = s; }
        }
        // Only the closest one counts, also when it is already full
        return best != null && best.socket.socketActive && !best.socket.hasSelection && !best.placing && (!best.chosenBy || best.chosenBy == who) ? best : null;
    }

    // Letting go now would put the tag in this holder. The same on every holder, so it doesn't give the answer away.
    public void ShowChoice(BloomTagSnap who, Slot before, Slot now)
    {
        if (before != null) { before.chosenBy = null; if (!before.socket.hasSelection) SetLight(before, emptyColor); }
        if (now == null) return;
        now.chosenBy = who;
        SetLight(now, BloomSeedSnap.ChosenColor);
        Haptics.Tick(who.GetComponent<NameTag>().LastHand);
        if (sfx) sfx.PlayOneShot(BloomSeedSnap.Click, 0.7f);
    }

    // The player let go: the tag stays where it was shown and the holder takes it
    IEnumerator Place(Slot slot, XRGrabInteractable tag)
    {
        slot.placing = tag.transform;
        var place = PlaceOf(slot);
        tag.transform.SetPositionAndRotation(place.position, place.rotation);
        yield return null;
        if (!tag.isSelected && !slot.socket.hasSelection && slot.socket.interactionManager)
            slot.socket.interactionManager.SelectEnter((IXRSelectInteractor)slot.socket, (IXRSelectInteractable)tag);
        slot.placing = null;
        if (!slot.socket.hasSelection && !slot.chosenBy) SetLight(slot, emptyColor);
    }

    void OnDisable() { foreach (var s in slots) { s.socket.hoverFilters.Remove(this); s.socket.selectFilters.Remove(this); s.socket.selectEntered.RemoveAllListeners(); s.socket.selectExited.RemoveAllListeners(); } }

    void OnPlaced(Slot slot, SelectEnterEventArgs args)
    {
        var tag = args.interactableObject.transform.GetComponent<NameTag>();
        if (!tag) { StartCoroutine(EjectOther(slot, args.interactableObject)); return; }   // e.g. a petal or the bee

        bool now = BloomLevel.Allows("labels");
        if (now && tag.tagId == slot.expectedId)
        {
            slot.correct = true;
            SetLight(slot, rightColor);
            if (sfx && rightClip) sfx.PlayOneShot(rightClip);
            Haptics.Success(tag.LastHand);
            CheckAll();
        }
        else
        {
            SetLight(slot, wrongColor);
            if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
            Haptics.Fail(tag.LastHand);
            if (now) BloomVoice.Say("Wrong_Label"); else BloomLevel.NotYet();
            StartCoroutine(Eject(slot, tag));
        }
    }

    IEnumerator Eject(Slot slot, NameTag tag)
    {
        yield return new WaitForSeconds(wrongEjectDelay);
        slot.socket.socketActive = false;              // stop it grabbing the tag straight back
        var interactable = tag.GetComponent<XRGrabInteractable>();
        // Letting it go also sends it home (ReturnHome). The player may have taken it out already.
        if (slot.socket.IsSelecting((IXRSelectInteractable)interactable) && slot.socket.interactionManager)
            slot.socket.interactionManager.SelectExit((IXRSelectInteractor)slot.socket, (IXRSelectInteractable)interactable);
        yield return new WaitForSeconds(1.2f);
        slot.socket.socketActive = true;
        if (!slot.socket.hasSelection) SetLight(slot, emptyColor);
    }

    IEnumerator EjectOther(Slot slot, IXRSelectInteractable other)
    {
        yield return null;
        slot.socket.socketActive = false;
        if (slot.socket.interactionManager && other.isSelected)
            slot.socket.interactionManager.SelectExit((IXRSelectInteractor)slot.socket, other);
        var home = other.transform.GetComponent<ReturnHome>();
        if (home) home.GoHomeSoon();
        yield return new WaitForSeconds(1f);
        slot.socket.socketActive = true;
    }

    void CheckAll()
    {
        if (solved) return;
        foreach (var s in slots) if (!s.correct) return;
        solved = true;
        if (confetti) confetti.Play();
        if (sfx && allDoneClip) sfx.PlayOneShot(allDoneClip);
        BloomTracker.Done("labels");
        BloomVoice.Say("Right_Labels");
    }

    void SetLight(Slot slot, Color c)
    {
        if (!slot.indicator) return;
        slot.indicator.GetPropertyBlock(block);
        block.SetColor(BaseColor, c);
        slot.indicator.SetPropertyBlock(block);
    }
}
