using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// The labelling game: one XR Socket Interactor next to each flower part.
// Right tag: stays, light goes green, success sound + buzz.
// Wrong tag: light flashes red, fail sound + buzz, the tag is pushed out and flies home.
// All right: confetti and the "labels" task is done. Wires its own socket events (nothing to hook up).
public class LabelSocketChecker : MonoBehaviour
{
    [System.Serializable]
    public class Slot
    {
        public XRSocketInteractor socket;
        public string expectedId = "Stigma";
        public Renderer indicator;            // small light/disc next to the socket
        [HideInInspector] public bool correct;
    }

    public Slot[] slots;
    public Color emptyColor = Color.gray, rightColor = new Color(0.23f, 0.65f, 0.36f), wrongColor = new Color(0.85f, 0.33f, 0.31f);
    public ParticleSystem confetti;
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip, allDoneClip;
    public float wrongEjectDelay = 0.5f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    MaterialPropertyBlock block;
    bool solved;

    void Awake() { block = new MaterialPropertyBlock(); }

    void OnEnable()
    {
        foreach (var s in slots)
        {
            var slot = s;
            slot.socket.selectEntered.AddListener(a => OnPlaced(slot, a));
            slot.socket.selectExited.AddListener(_ => { slot.correct = false; SetLight(slot, emptyColor); });
            SetLight(slot, emptyColor);
        }
    }

    void OnDisable() { foreach (var s in slots) { s.socket.selectEntered.RemoveAllListeners(); s.socket.selectExited.RemoveAllListeners(); } }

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
        if (interactable.isSelected && slot.socket.interactionManager)
            slot.socket.interactionManager.SelectExit((IXRSelectInteractor)slot.socket, (IXRSelectInteractable)interactable);
        tag.Home.GoHomeSoon();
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
