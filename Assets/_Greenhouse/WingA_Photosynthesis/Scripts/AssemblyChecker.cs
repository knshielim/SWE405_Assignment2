using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Assembly room: each slot is a socket that wants one part (matched by the part's Molecule id).
// Right part -> indicator green + the part's narration (optional). Wrong part -> red + buzz.
// All slots right -> chime, task ticks, and the player is sent back to Wing A.
public class AssemblyChecker : MonoBehaviour
{
    [System.Serializable]
    public class Slot
    {
        public XRSocketInteractor socket;
        public string expectedId;        // must match the part's Molecule > Molecule Id
        public Renderer indicator;       // small light next to the slot
        public AudioClip narration;      // optional: plays when the right part goes in
    }

    public Slot[] slots;
    public string taskId;                // e.g. "build_leaf" (optional; add it to TaskTracker to show it)
    public HeadsetPortal portal;         // the headset that brought the player here
    public float returnDelay = 4f;

    [Header("Sound")]
    public AudioSource sfx;
    public AudioClip correctClip, wrongClip, completeClip;
    public UnityEvent onComplete;

    [Header("Spoken guidance in the room (optional)")]
    public AudioClip introVoice;         // when the player arrives
    public AudioClip exitVoice;          // a little later: how to take the headset off
    public AudioClip wrongVoice;         // a part went into the wrong slot
    public AudioClip doneVoice;          // the model is finished, going back to the greenhouse

    const float RoomSize = 15f;          // the rooms are 40 m apart
    AudioSource voice;
    bool inRoom, exitSaid;
    float introAt = -1f, exitAt = -1f, nextWrongVoice;

    // Fired when a slot gets the right part (true) or loses it / gets a wrong one (false). Used by LayerDemo.
    public event System.Action<int, bool> SlotChanged;
    public bool IsDone => done;

    static readonly Color Grey = new Color(0.5f, 0.5f, 0.5f), Green = new Color(0.25f, 0.8f, 0.3f), Red = new Color(0.9f, 0.25f, 0.2f);
    bool done;

    void OnEnable()
    {
        foreach (var s in slots)
        {
            if (!s.socket) continue;
            s.socket.selectEntered.AddListener(OnPlaced);
            s.socket.selectExited.AddListener(OnRemoved);
        }
    }

    void OnDisable()
    {
        foreach (var s in slots)
        {
            if (!s.socket) continue;
            s.socket.selectEntered.RemoveListener(OnPlaced);
            s.socket.selectExited.RemoveListener(OnRemoved);
        }
    }

    void Start()
    {
        foreach (var s in slots) SetColor(s, Grey);
        voice = gameObject.AddComponent<AudioSource>();   // own source, so the voice doesn't cut the other sounds
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
    }

    void Update()
    {
        bool now = HeadsetPortal.Active && Camera.main && Vector3.Distance(Camera.main.transform.position, transform.position) < RoomSize;
        if (now != inRoom)
        {
            inRoom = now;
            introAt = now && !done ? Time.time + 0.8f : -1f;
            exitAt = -1f;
        }
        if (!inRoom || done) return;
        if (introAt > 0f && Time.time >= introAt)
        {
            introAt = -1f;
            float length = Say(introVoice) ? introVoice.length : 0f;
            if (!exitSaid) exitAt = Time.time + length + 5f;
        }
        else if (exitAt > 0f && Time.time >= exitAt && !Narration.IsPlaying)
        {
            exitAt = -1f;
            exitSaid = true;
            Say(exitVoice);
        }
    }

    bool Say(AudioClip clip) => clip && voice && Narration.Play(voice, clip);

    void OnPlaced(SelectEnterEventArgs args)
    {
        var slot = System.Array.Find(slots, s => s.socket == (Object)args.interactorObject);
        if (slot == null) return;
        bool right = IdOf(slot) == slot.expectedId;
        SetColor(slot, right ? Green : Red);
        SlotChanged?.Invoke(System.Array.IndexOf(slots, slot), right);

        if (right)
        {
            if (slot.narration && sfx) Narration.Play(sfx, slot.narration);
            else if (sfx && correctClip) sfx.PlayOneShot(correctClip);
        }
        else
        {
            if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
            if (!Narration.IsPlaying && Time.time >= nextWrongVoice && Say(wrongVoice)) nextWrongVoice = Time.time + 12f;
            var held = slot.socket.hasSelection ? slot.socket.interactablesSelected[0].transform.name : "nothing";
            Debug.Log($"[Assembly] {slot.socket.transform.parent.name} wants '{slot.expectedId}' but got '{IdOf(slot)}' (object: {held})");
        }

        CheckAll();
    }

    void OnRemoved(SelectExitEventArgs args)
    {
        var slot = System.Array.Find(slots, s => s.socket == (Object)args.interactorObject);
        if (slot == null) return;
        SetColor(slot, Grey);
        SlotChanged?.Invoke(System.Array.IndexOf(slots, slot), false);
    }

    string IdOf(Slot s)
    {
        if (!s.socket || !s.socket.hasSelection) return null;
        var t = s.socket.interactablesSelected[0].transform;
        var m = t.GetComponentInParent<Molecule>(true);
        if (!m) m = t.GetComponentInChildren<Molecule>(true);
        return m ? m.moleculeId : null;
    }

    void CheckAll()
    {
        if (done) return;
        foreach (var s in slots) if (IdOf(s) != s.expectedId) return;
        done = true;
        StartCoroutine(Finish());
    }

    IEnumerator Finish()
    {
        if (sfx && completeClip) sfx.PlayOneShot(completeClip);
        if (!string.IsNullOrEmpty(taskId) && TaskTracker.Instance) TaskTracker.Instance.Complete(taskId);
        onComplete.Invoke();
        if (doneVoice)
        {
            float latest = Time.time + 9f;                 // let the last part's explanation finish first
            yield return new WaitForSeconds(1f);
            while (Narration.IsPlaying && Time.time < latest) yield return null;
            if (Say(doneVoice)) yield return new WaitForSeconds(doneVoice.length + 0.3f);
        }
        else yield return new WaitForSeconds(returnDelay);
        if (portal) portal.Exit();
        else if (HeadsetPortal.Active) HeadsetPortal.Active.Exit();
    }

    // For the "Take off headset" button in the room
    public void ExitRoom()
    {
        if (portal) portal.Exit();
        else if (HeadsetPortal.Active) HeadsetPortal.Active.Exit();
    }

    void SetColor(Slot s, Color c)
    {
        if (!s.indicator) return;
        var block = new MaterialPropertyBlock();
        s.indicator.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        block.SetColor("_EmissionColor", c * 0.6f);
        s.indicator.SetPropertyBlock(block);
    }
}
