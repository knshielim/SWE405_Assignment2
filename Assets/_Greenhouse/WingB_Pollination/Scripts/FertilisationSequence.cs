using System.Collections;
using UnityEngine;

// What happens after pollen lands on the stigma (put on Flower_Root):
//  1. a glowing pollen tube grows down the style
//  2. the ovules glow (fertilised)
//  3. the petals wither, drop and stay on the floor around the flower
//  4. the ovary swells into a fruit and the seeds appear
// ResetFlower() puts everything back (hook a button to it for the next tester).
public class FertilisationSequence : MonoBehaviour
{
    [Header("1. Pollen tube")]
    [Tooltip("An empty at the top of the style with a thin glowing cylinder under it. Its Y scale grows 0 -> 1.")]
    public Transform pollenTube;
    public float tubeTime = 3f;

    [Header("2. Ovules")]
    public Renderer[] ovules;
    public Color ovuleGlow = new Color(1f, 0.95f, 0.4f);

    [Header("3. Petals")]
    public Transform[] petals;                 // the petal pivots or petals
    public float petalSpread = 1.2f;           // how far from the flower they land (metres)
    public float petalTime = 2.5f;

    [Header("4. Fruit")]
    public Transform ovary;
    public float fruitScale = 2.2f;
    public Color fruitColor = new Color(0.95f, 0.45f, 0.2f);
    public GameObject seeds;                   // hidden at start; shown at the end
    public float fruitTime = 2.5f;

    [Tooltip("If the parts task isn't done yet, the flower grows back after this many seconds.")]
    public float regrowDelay = 6f;

    [Header("While it plays")]
    [Tooltip("e.g. the XR Grab Interactables on the flower parts, so nobody grabs a falling petal.")]
    public Behaviour[] disableDuring;

    [Header("Voice (one line per step, optional)")]
    public AudioSource voice;
    public AudioClip tubeLine, ovuleLine, petalLine, fruitLine;
    public AudioSource sfx;
    public AudioClip finishedClip;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    const float LyingSize = 0.85f;
    MaterialPropertyBlock block;
    Vector3[] petalPos; Quaternion[] petalRot; Vector3[] petalScale;
    Vector3 ovaryScale;
    bool running, done;

    public bool Running => running;
    public bool CanStart => !running && !done;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        petalPos = new Vector3[petals.Length]; petalRot = new Quaternion[petals.Length]; petalScale = new Vector3[petals.Length];
        for (int i = 0; i < petals.Length; i++)
        {
            petalPos[i] = petals[i].localPosition; petalRot[i] = petals[i].localRotation; petalScale[i] = petals[i].localScale;
        }
        if (ovary) ovaryScale = ovary.localScale;
        ResetFlower();
    }

    public void Begin() { if (CanStart) StartCoroutine(Run()); }

    IEnumerator Run()
    {
        running = true;
        foreach (var b in disableDuring) if (b) b.enabled = false;

        // 1. Pollen tube
        Say("Fert_Tube", tubeLine);
        if (pollenTube)
        {
            pollenTube.gameObject.SetActive(true);
            yield return Animate(tubeTime, t => pollenTube.localScale = new Vector3(1f, t, 1f));
        }
        BloomTracker.Done("pollinate");
        yield return WaitForVoice();

        // 2. Ovules glow
        Say("Fert_Ovules", ovuleLine);
        yield return Animate(1.5f, t => { foreach (var o in ovules) Tint(o, t); });
        yield return WaitForVoice();

        // 3. Petals wither and drop
        Say("Fert_Petals", petalLine);
        var start = new Vector3[petals.Length]; var end = new Vector3[petals.Length]; var turn = new Quaternion[petals.Length];
        var middle = Vector3.zero;
        foreach (var p in petals) middle += p.position / petals.Length;
        for (int i = 0; i < petals.Length; i++)
        {
            start[i] = petals[i].position; turn[i] = petals[i].rotation;
            end[i] = Landing(petals[i], middle, petalSpread + 0.2f * (i % 3));
        }
        yield return Animate(petalTime, t =>
        {
            for (int i = 0; i < petals.Length; i++)
            {
                var p = petals[i];
                var outward = end[i] - start[i]; outward.y = 0f;
                var side = Vector3.Cross(Vector3.up, outward).normalized * (Mathf.Sin(t * 2f * Mathf.PI + i) - Mathf.Sin(i)) * 0.08f;       // they flutter a little
                var at = Vector3.Lerp(start[i], end[i], t) + side;
                at.y = Mathf.Lerp(start[i].y, end[i].y, t * t);
                p.position = at;
                p.rotation = Quaternion.AngleAxis(360f * t, Vector3.Cross(Vector3.up, outward)) * turn[i];     // one full turn, so they land flat
                p.localScale = petalScale[i] * Mathf.Lerp(1f, LyingSize, t);
            }
        });
        foreach (var p in petals) Solid(p, false);          // they stay, but never block a hand or a ray
        yield return WaitForVoice();

        // 4. Ovary becomes a fruit
        Say("Fert_Fruit", fruitLine);
        if (ovary)
        {
            var r = ovary.GetComponent<Renderer>();
            yield return Animate(fruitTime, t =>
            {
                ovary.localScale = ovaryScale * Mathf.Lerp(1f, fruitScale, t);
                if (r) { r.GetPropertyBlock(block); block.SetColor(BaseColor, Color.Lerp(BaseOf(r), fruitColor, t)); r.SetPropertyBlock(block); }
            });
        }
        if (seeds) seeds.SetActive(true);
        yield return WaitForVoice();
        if (sfx && finishedClip) sfx.PlayOneShot(finishedClip);
        BloomTracker.Done("fruit");
        BloomVoice.Say("Right_Fruit");

        running = false;
        done = true;

        // The parts can't be grabbed now. If the player still has to inspect them, grow the flower back
        // so they can't get stuck in the wing.
        if (BloomTracker.Instance && !BloomTracker.Instance.IsDone("parts"))
        {
            yield return new WaitForSeconds(regrowDelay);
            ResetFlower();
        }
    }

    // On the floor, straight out from the flower
    Vector3 Landing(Transform petal, Vector3 middle, float away)
    {
        var outward = petal.position - middle; outward.y = 0f;
        float floor = BloomLevel.Instance ? BloomLevel.Instance.transform.position.y : transform.position.y - 0.7f;
        float lowest = petal.position.y;
        foreach (var r in petal.GetComponentsInChildren<MeshRenderer>()) if (r.enabled) lowest = Mathf.Min(lowest, r.bounds.min.y);
        var place = middle + outward.normalized * away;
        place.y = floor + (petal.position.y - lowest) * LyingSize + 0.005f;
        return place;
    }

    static void Solid(Transform petal, bool on) { foreach (var c in petal.GetComponentsInChildren<Collider>(true)) c.enabled = on; }

    public void ResetFlower()
    {
        StopAllCoroutines();
        running = false; done = false;
        if (pollenTube) { pollenTube.localScale = new Vector3(1f, 0f, 1f); pollenTube.gameObject.SetActive(false); }
        foreach (var o in ovules) if (o) o.SetPropertyBlock(null);
        for (int i = 0; i < petals.Length; i++)
        {
            petals[i].gameObject.SetActive(true);
            Solid(petals[i], true);
            petals[i].localPosition = petalPos[i]; petals[i].localRotation = petalRot[i]; petals[i].localScale = petalScale[i];
        }
        if (ovary) { ovary.localScale = ovaryScale; var r = ovary.GetComponent<Renderer>(); if (r) r.SetPropertyBlock(null); }
        if (seeds) seeds.SetActive(false);
        foreach (var b in disableDuring) if (b) b.enabled = true;
    }

    void Tint(Renderer r, float t)
    {
        if (!r) return;
        r.GetPropertyBlock(block);
        block.SetColor(BaseColor, Color.Lerp(BaseOf(r), ovuleGlow, t));
        r.SetPropertyBlock(block);
    }

    static Color BaseOf(Renderer r) =>
        r.sharedMaterial && r.sharedMaterial.HasProperty(BaseColor) ? r.sharedMaterial.GetColor(BaseColor) : Color.white;

    void Say(string id, AudioClip clip)
    {
        if (BloomVoice.Exists) BloomVoice.Say(id);
        else if (voice && clip) BloomNarration.Play(voice, clip);
    }

    IEnumerator WaitForVoice()
    {
        yield return new WaitForSeconds(0.5f);
        while (BloomVoice.IsTalking || (!BloomVoice.Exists && voice && voice.isPlaying)) yield return null;
    }

    static IEnumerator Animate(float time, System.Action<float> step)
    {
        for (float t = 0; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, time))
        {
            step(Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        step(1f);
    }

    [ContextMenu("Test: Start fertilisation")] void TestBegin() => Begin();
    [ContextMenu("Test: Reset flower")] void TestReset() => ResetFlower();
}
