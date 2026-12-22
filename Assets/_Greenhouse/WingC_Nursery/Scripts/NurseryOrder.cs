using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Station 4: put the five growth stages on plinths 1 to 5. Adapted from Wing B's LabelSocketChecker
// (same slots, colours and eject), with explanations and Level 3's own task. Uses Wing B's NameTag and ReturnHome.
public class NurseryOrder : MonoBehaviour
{
    [System.Serializable]
    public class Slot { public XRSocketInteractor socket; public string expectedId; public Renderer indicator; [HideInInspector] public bool correct; }

    public NurseryLevel level;
    public Slot[] slots;
    public Color rightColor = new Color(0.45f, 0.95f, 0.5f), wrongColor = new Color(1f, 0.35f, 0.3f);
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip;
    public float wrongEjectDelay = 0.5f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    bool solved;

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
        bool now = level.IsNow("order");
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
        if (now) NurseryVoice.Say(slot.expectedId == "Seed" ? "Wrong_OrderFirst" : "Wrong_Order"); else level.NotYet();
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
        level.OrderDone();
    }

    void SetLight(Slot slot, Color c) { var b = new MaterialPropertyBlock(); slot.indicator.GetPropertyBlock(b); b.SetColor(BaseColor, c); slot.indicator.SetPropertyBlock(b); }
}
