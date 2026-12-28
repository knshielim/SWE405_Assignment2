using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// "Feed the factory": the learner carries sunlight, carbon dioxide and water to the right openings of the
// chloroplast factory. Each one starts its own part of the machine. Oxygen is on the shelf too, but the factory
// makes oxygen, so it is refused. With all three inside, the red button starts the production of sugar and oxygen.
public class FactoryFeed : MonoBehaviour
{
    [System.Serializable]
    public class Ingredient
    {
        public FactoryToken token;
        public Transform opening;            // where it goes in
        public GameObject ring;              // glowing ring on the opening, shown while something is carried
        public Image tick;
        public int step;                     // the factory step it starts
        [HideInInspector] public bool fed;
    }

    public FactoryController factory;
    public Ingredient[] needed;
    public FactoryToken[] notNeeded;
    public float reach = 0.36f;
    public VoiceHints hint;                  // "press the red button": only once everything is inside

    [Header("Sign")]
    public TMP_Text message;
    public Sprite tickOn, tickOff;
    [TextArea] public string startText = "Carry 3 ingredients to the right openings.";
    [TextArea] public string readyText = "Everything is inside. Press the red button!";
    [TextArea] public string workingText = "The factory is making food...";
    [TextArea] public string doneText = "Done! The factory made sugar and oxygen.";

    [Header("Sound")]
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip;

    int inside;
    public bool Ready => inside >= needed.Length;

    void Start()
    {
        if (hint) hint.enabled = false;
        foreach (var i in needed) { if (i.tick) i.tick.sprite = tickOff; Rings(false); Listen(i.token); }
        foreach (var t in notNeeded) Listen(t);
        Say(startText);
    }

    void Listen(FactoryToken token)
    {
        var grab = token.GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(_ => Rings(true));
        grab.selectExited.AddListener(_ => { Rings(false); if (isActiveAndEnabled && gameObject.activeInHierarchy) StartCoroutine(Released(token, grab)); });
    }

    void Rings(bool on) { foreach (var i in needed) if (i.ring) i.ring.SetActive(on && !i.fed); }

    public void Openings(List<Vector3> list) { foreach (var i in needed) if (!i.fed) list.Add(i.opening.position); }

    IEnumerator Released(FactoryToken token, XRGrabInteractable grab)
    {
        yield return null;
        if (grab.isSelected) yield break;
        Ingredient at = null; float best = reach;
        token.TryGetComponent<SolidHold>(out var hold);
        foreach (var i in needed)
        {
            if (i.fed) continue;
            float d = (token.transform.position - i.opening.position).magnitude;
            if (hold) d = Mathf.Min(d, (hold.HandPlace - i.opening.position).magnitude);
            if (d < best) { best = d; at = i; }
        }
        if (at == null) yield break;                         // let go somewhere else: it just goes back to the shelf
        if (at.token == token) { if (hold) hold.letGo = SolidHold.LetGo.Nothing; grab.enabled = false; StartCoroutine(Swallow(token.transform, at.opening.position)); Accept(at); yield break; }

        if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
        WingAFeedback.Wrong();
        Say(System.Array.IndexOf(notNeeded, token) >= 0
            ? "The factory makes " + token.title.ToLower() + ". It does not need it!"
            : token.title + " does not go in there. Try another opening.");
    }

    void Accept(Ingredient i)
    {
        i.fed = true; inside++;
        if (i.tick) i.tick.sprite = tickOn;
        if (sfx && rightClip) sfx.PlayOneShot(rightClip);
        WingAFeedback.Right();
        factory.Feed(i.step);
        Say(Ready ? readyText : i.token.title + " is in. " + (needed.Length - inside) + " more to go!");
        if (Ready && hint) hint.enabled = true;
    }

    IEnumerator Swallow(Transform t, Vector3 into)
    {
        Vector3 from = t.position, size = t.localScale;
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
        {
            t.position = Vector3.Lerp(from, into, Mathf.SmoothStep(0f, 1f, k));
            t.localScale = size * Mathf.Lerp(1f, 0.05f, k * k);
            yield return null;
        }
        t.gameObject.SetActive(false);
    }

    // the red button was pressed too early
    public void Missing()
    {
        var list = new List<string>();
        foreach (var i in needed) if (!i.fed) { list.Add(i.token.title.ToLower()); factory.PulseLabel(i.step); }
        if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
        WingAFeedback.Wrong();
        Say("It cannot start yet. Still missing: " + string.Join(", ", list) + ".");
    }

    public void Working() => Say(workingText);
    public void Finished() => Say(doneText);
    void Say(string text) { if (message) message.text = text; }

    // puts everything in at once (for automatic tests)
    public void FeedAll() { foreach (var i in needed) if (!i.fed) { i.token.gameObject.SetActive(false); Accept(i); } }
}
