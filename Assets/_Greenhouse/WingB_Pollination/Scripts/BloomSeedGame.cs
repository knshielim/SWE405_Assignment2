using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// The "Match the seeds" task: a dandelion seed, a berry and a coconut lie on a little cart. The player lets go of each one
// on the "?" plate of the Wind, Animal or Water stand. Near a plate the seed jumps onto it (BloomSeedSnap). The right one starts to travel, a wrong one flies back to the cart.
// The cart rolls along to the stand where the player is, so nobody has to walk back for the next seed.
// The cart and the "?" plates can only be seen while this is the task to do. Built by Bloom Lab > 1j.
public class BloomSeedGame : MonoBehaviour
{
    public const string TaskId = "seeds";

    [System.Serializable]
    public class Stand
    {
        public string id;                       // Wind, Animal or Water, also the end of its voice line
        public Transform place;                 // middle of the shelf, on top of it
        public XRGrabInteractable seed;         // the seed that belongs here
        public GameObject plate;                // the "?" plate
        public Renderer edge;                   // its rim, which turns green or red
        public Transform cartStop;              // where the cart waits when the player is here
        public Transform star;                  // place of the yellow star; its first child is where to stand
        public bool Done { get; set; }
    }

    public BloomTracker tracker;
    public Stand[] stands;
    public Transform cart;

    [Header("What happens on the stands (linked by Bloom Lab > 1f and 1j)")]
    public Transform[] flyingSeeds = new Transform[0];
    public Transform robin, droppedSeed, seedling, sprout;
    public GameObject oldCoconut;               // the player's own coconut takes its place

    [Header("Feedback")]
    public AudioSource sfx;
    public AudioClip rightClip, wrongClip;
    public Color emptyColor = new Color(0.58f, 0.71f, 0.65f);
    public Color rightColor = new Color(0.23f, 0.65f, 0.36f);
    public Color wrongColor = new Color(0.85f, 0.33f, 0.31f);

    // How close to a plate a seed jumps onto it, how far it must go to leave again, and from how far away a ray may point at a plate
    const float SnapReach = 0.32f, LeaveReach = 0.4f, RayReach = 3f, HeldByRay = 0.3f, ChosenSize = 1.25f;
    // How much closer the next stand must be before the cart leaves
    const float Closer = 0.6f, CartSpeed = 2.2f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    MaterialPropertyBlock block;
    IXRInteractor hand;
    Transform head;
    Coroutine rolling;
    bool shown;
    int at = 1, travelling;

    public int DoneCount { get { int n = 0; foreach (var s in stands) if (s.Done) n++; return n; } }
    public Transform Star => stands[at].star;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        foreach (var s in stands)
        {
            var stand = s;
            BloomSeedSnap snap = null;
            s.seed.selectEntered.AddListener(a =>
            {
                hand = a.interactorObject; Haptics.Tick(hand);
                if (!snap) snap = BloomSeedSnap.Prepare(this, stand.seed);
                snaps[stand] = snap;
                snap.Begin(hand.transform);
            });
            s.seed.selectExited.AddListener(a =>
            {
                var target = snap ? snap.On : null;
                if (snap) snap.End();
                if (target != null) ShowChoice(target, null);
                if (!a.isCanceled) LetGo(stand, target);
            });
            SetEdge(s, emptyColor);
        }
        cart.SetPositionAndRotation(stands[at].cartStop.position, stands[at].cartStop.rotation);
        Show(false);
        // These only appear when their seed has arrived
        foreach (var t in new[] { droppedSeed, seedling, sprout }) if (t) t.gameObject.SetActive(false);
        if (oldCoconut) oldCoconut.SetActive(false);
    }

    void Update()
    {
        bool now = tracker.IsNow(TaskId);
        if (now != shown) Show(now);
        if (shown) Follow();
        foreach (var s in stands)
        {
            float size = Chosen(s) ? ChosenSize : 1f, size0 = s.plate.transform.localScale.x;
            if (size0 != size) s.plate.transform.localScale = Vector3.one * Mathf.MoveTowards(size0, size, Time.deltaTime * 2.5f);
        }
    }

    void Show(bool on)
    {
        shown = on;
        cart.gameObject.SetActive(on);
        foreach (var s in stands) s.plate.SetActive(on && !s.Done);
        if (!on) return;
        // Things in the player's hand should never push the player around. Unity forgets this when a collider is switched off.
        var body = FindFirstObjectByType<CharacterController>();
        if (body) foreach (var s in stands) foreach (var c in s.seed.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, body);
    }

    // ------------------------------------------------------------------ the cart
    void Follow()
    {
        if (!head) { if (!Camera.main) return; head = Camera.main.transform; }
        int near = at;
        for (int i = 0; i < stands.Length; i++) if (Away(i) < Away(near)) near = i;
        if (near == at || Away(near) > Away(at) - Closer) return;
        at = near;
        if (rolling != null) StopCoroutine(rolling);
        rolling = StartCoroutine(Roll(stands[at].cartStop));
    }

    float Away(int i)
    {
        var way = stands[i].place.position - head.position; way.y = 0f;
        return way.magnitude;
    }

    IEnumerator Roll(Transform stop)
    {
        var from = cart.position; var turn = cart.rotation;
        yield return Animate(Mathf.Max(0.6f, Vector3.Distance(from, stop.position) / CartSpeed), t =>
            cart.SetPositionAndRotation(Vector3.Lerp(from, stop.position, t), Quaternion.Slerp(turn, stop.rotation, t)));
        rolling = null;
    }

    // ------------------------------------------------------------------ matching
    readonly Dictionary<Stand, BloomSeedSnap> snaps = new Dictionary<Stand, BloomSeedSnap>();

    bool Chosen(Stand s)
    {
        foreach (var snap in snaps.Values) if (snap && snap.On == s) return true;
        return false;
    }

    // The plate that a held seed belongs to right now, or null. In the hand the seed itself has to be near.
    // On a ray (also in Mouse Mode) pointing at the plate is enough, because depth is hard to judge.
    public Stand StandAt(BloomSeedSnap who, Vector3 seed, Vector3 from)
    {
        if (!shown) return null;
        Stand best = null; float least = float.MaxValue;
        var ray = seed - from;
        foreach (var s in stands)
        {
            if (s.Done || who.On != s && Chosen(s)) continue;
            var to = BloomSeedSnap.SeedPlace(s);
            float away = Vector3.Distance(seed, to);
            if (ray.magnitude > HeldByRay)
            {
                float along = Vector3.Dot(to - from, ray.normalized);
                if (along > 0f && along < RayReach) away = Mathf.Min(away, Vector3.Cross(ray.normalized, to - from).magnitude);
            }
            if (away < (who.On == s ? LeaveReach : SnapReach) && away < least) { least = away; best = s; }
        }
        return best;
    }

    // Looks and sounds the same on every stand, so it doesn't give the answer away
    public void ShowChoice(Stand before, Stand now)
    {
        if (before != null && !before.Done) SetEdge(before, emptyColor);
        if (now == null) return;
        SetEdge(now, BloomSeedSnap.ChosenColor);
        Haptics.Tick(hand);
        if (sfx) sfx.PlayOneShot(BloomSeedSnap.Click, 0.7f);
    }

    void LetGo(Stand mine, Stand target)
    {
        if (!shown || mine.Done) return;
        if (target == null) return;                                  // ReturnHome brings it back to the cart
        if (target == mine) { Right(mine); return; }

        Haptics.Fail(hand);
        if (sfx && wrongClip) sfx.PlayOneShot(wrongClip);
        BloomVoice.Say("Wrong_Seed");
        if (!target.Done) StartCoroutine(FlashWrong(target));
    }

    void Right(Stand s)
    {
        s.Done = true;
        travelling++;
        var home = s.seed.GetComponent<ReturnHome>();
        home.enabled = false;
        home.StopAllCoroutines();
        SetEdge(s, rightColor);
        Haptics.Success(hand);
        if (sfx && rightClip) sfx.PlayOneShot(rightClip);
        BloomVoice.Say("Right_" + s.id);
        StartCoroutine(Travel(s));
    }

    IEnumerator FlashWrong(Stand s)
    {
        SetEdge(s, wrongColor);
        yield return new WaitForSeconds(1f);
        if (!s.Done) SetEdge(s, Chosen(s) ? BloomSeedSnap.ChosenColor : emptyColor);
    }

    void SetEdge(Stand s, Color c)
    {
        s.edge.GetPropertyBlock(block);
        block.SetColor(BaseColor, c);
        s.edge.SetPropertyBlock(block);
    }

    // ------------------------------------------------------------------ what each seed does then
    IEnumerator Travel(Stand s)
    {
        yield return null;                                           // the hand has to finish letting go first
        s.seed.enabled = false;
        foreach (var c in s.seed.GetComponentsInChildren<Collider>()) c.enabled = false;
        var seed = s.seed.transform;
        seed.SetParent(s.place, true);
        yield return Move(seed, s.plate.transform.localPosition + Vector3.up * 0.15f, 0.4f);
        s.plate.SetActive(false);

        if (s.id == "Wind") yield return Fly(seed);
        else if (s.id == "Animal") yield return Eaten(seed, s.place);
        else yield return Float(seed);

        travelling--;
        if (travelling > 0 || DoneCount < stands.Length) yield break;
        yield return new WaitForSeconds(0.5f);
        while (BloomVoice.IsTalking) yield return null;
        tracker.Complete(TaskId);
        BloomVoice.Say("Right_Seeds");
    }

    // Wind: up in front of the backboard and away to the right, over the poster. The other flying seeds move along a little.
    IEnumerator Fly(Transform seed)
    {
        var from = seed.localPosition; var size = seed.localScale;
        var homes = System.Array.ConvertAll(flyingSeeds, f => f ? f.position : Vector3.zero);
        yield return Animate(5f, t =>
        {
            seed.localPosition = from + new Vector3(2.7f * Mathf.Pow(t, 1.5f), 1.5f * t + 0.07f * Mathf.Sin(t * 14f), -0.1f * t);
            seed.localRotation = Quaternion.Euler(10f * Mathf.Sin(t * 11f), 200f * t, -22f + 12f * Mathf.Sin(t * 14f));
            seed.localScale = size * Mathf.Clamp01((1f - t) * 6f);
            for (int i = 0; i < flyingSeeds.Length; i++)
                if (flyingSeeds[i]) flyingSeeds[i].position = homes[i] + transform.rotation * new Vector3(0.3f + 0.1f * i, 0.16f, -0.04f) * Mathf.Sin(t * Mathf.PI) + Vector3.up * (0.03f * Mathf.Sin(t * 16f + i) * Mathf.Sin(t * Mathf.PI));
        }, false);
        for (int i = 0; i < flyingSeeds.Length; i++) if (flyingSeeds[i]) flyingSeeds[i].position = homes[i];
        seed.gameObject.SetActive(false);
    }

    // Animal: the robin eats the berry, flies to the soil and drops the seed there, and a new plant grows.
    IEnumerator Eaten(Transform berry, Transform place)
    {
        if (robin) yield return Move(berry, place.InverseTransformPoint(robin.TransformPoint(new Vector3(0f, 0.8f, 0.62f))), 0.7f);
        var size = berry.localScale; var turn = robin ? robin.rotation : Quaternion.identity;
        yield return Animate(1.2f, t =>
        {
            if (robin) robin.rotation = turn * Quaternion.Euler(16f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)), 0f, 0f);
            berry.localScale = size * (1f - t);
        });
        berry.gameObject.SetActive(false);
        if (!robin || !seedling) { if (seedling) yield return Grow(seedling); yield break; }

        Vector3 nest = robin.position, soil = seedling.position, above = soil + Vector3.up * 0.42f;
        yield return Hop(nest, above, turn);
        if (droppedSeed)
        {
            droppedSeed.gameObject.SetActive(true);
            yield return Animate(0.45f, t => droppedSeed.position = Vector3.Lerp(above, soil + Vector3.up * 0.015f, t * t), false);
        }
        yield return Hop(above, nest, turn);
        robin.SetPositionAndRotation(nest, turn);
        yield return Grow(seedling);
        if (droppedSeed) droppedSeed.gameObject.SetActive(false);
    }

    IEnumerator Hop(Vector3 from, Vector3 to, Quaternion rest)
    {
        var way = to - from; way.y = 0f;
        var ahead = Quaternion.LookRotation(way, Vector3.up);
        yield return Animate(1.1f, t =>
        {
            float flap = Mathf.Sin(t * 60f);
            robin.position = Vector3.Lerp(from, to, t) + Vector3.up * (0.3f * Mathf.Sin(t * Mathf.PI) + 0.012f * flap);
            robin.rotation = Quaternion.Slerp(rest, ahead, Mathf.Sin(t * Mathf.PI) * 1.5f) * Quaternion.Euler(0f, 0f, 7f * flap);
        });
    }

    // Water: the coconut floats to the beach and starts to grow there.
    IEnumerator Float(Transform coconut)
    {
        const float sea = 0.15f, beach = 0.2f;                       // heights above the shelf
        yield return Move(coconut, new Vector3(-0.55f, sea, -0.08f), 0.5f);
        var turn = coconut.localRotation;
        yield return Animate(4.5f, t =>
        {
            float x = Mathf.Lerp(-0.55f, 0.42f, t), land = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.3f, x));
            float wave = (1f - land) * Mathf.Min(1f, t * 8f);
            coconut.localPosition = new Vector3(x, Mathf.Lerp(sea, beach, land) + 0.014f * wave * Mathf.Sin(t * 22f), -0.08f);
            coconut.localRotation = turn * Quaternion.Euler(0f, 0f, 9f * wave * Mathf.Sin(t * 16f));
        });
        if (sprout) yield return Grow(sprout);
    }

    static IEnumerator Grow(Transform plant)
    {
        var size = plant.localScale;
        plant.localScale = Vector3.zero;
        plant.gameObject.SetActive(true);
        yield return Animate(1.6f, t => plant.localScale = size * t);
    }

    static IEnumerator Move(Transform thing, Vector3 to, float time)
    {
        var from = thing.localPosition; var turn = thing.localRotation;
        yield return Animate(time, t =>
        {
            thing.localPosition = Vector3.Lerp(from, to, t);
            thing.localRotation = Quaternion.Slerp(turn, Quaternion.identity, t);
        });
    }

    static IEnumerator Animate(float time, System.Action<float> step, bool smooth = true)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { step(smooth ? Mathf.SmoothStep(0f, 1f, t) : t); yield return null; }
        step(1f);
    }
}
