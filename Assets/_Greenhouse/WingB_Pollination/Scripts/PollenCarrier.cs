using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Put on the grabbable bee (XR Grab Interactable + Rigidbody Is Kinematic + a collider).
// Touch a Donor Anther -> pollen loaded (particles + glow + buzz).
// Touch the giant flower's Stigma while loaded -> pollen delivered, fertilisation starts.
// Touch the giant flower's own anther -> hint: bees carry pollen BETWEEN flowers.
[RequireComponent(typeof(XRGrabInteractable))]
public class PollenCarrier : MonoBehaviour
{
    [Header("Pollen look")]
    public ParticleSystem pollenParticles;     // child of the bee, Looping ON, Play On Awake OFF
    public Renderer[] glowRenderers;           // bee body parts that turn yellow
    public Color loadedColor = new Color(1f, 0.85f, 0.2f);
    [Range(0, 1)] public float glowAmount = 0.5f;

    [Header("Sound + voice")]
    public AudioSource sfx;
    public AudioClip pickUpPollenClip, deliverClip;
    public AudioSource voice;
    public AudioClip ownAntherHint;            // "Bees carry pollen between flowers..."
    public AudioClip needPollenHint;           // "Find pollen on another flower first"

    public bool HasPollen { get; private set; }

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    XRGrabInteractable grab;
    IXRInteractor hand;
    MaterialPropertyBlock block;
    float nextHintTime;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        block = new MaterialPropertyBlock();
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(_ => hand = null);
    }

    void OnGrab(SelectEnterEventArgs args) { hand = args.interactorObject; Haptics.Tick(hand); }

    void OnTriggerEnter(Collider other)
    {
        if (!grab.isSelected) return;          // only counts while the player holds the bee
        var spot = other.GetComponentInParent<PollenSpot>();
        if (!spot) return;
        if (!BloomLevel.Allows("pollinate")) { BloomLevel.NotYet(); return; }

        switch (spot.kind)
        {
            case PollenSpot.Kind.DonorAnther:
                if (HasPollen) return;
                SetPollen(true);
                if (sfx && pickUpPollenClip) sfx.PlayOneShot(pickUpPollenClip);
                Haptics.Success(hand);
                BloomVoice.Say("Right_Pollen");
                break;

            case PollenSpot.Kind.OwnAnther:
                if (HasPollen) return;         // on its way to the stigma, right next to these anthers
                Hint("Wrong_OwnAnther", ownAntherHint);
                Haptics.Tick(hand);
                break;

            case PollenSpot.Kind.Stigma:
                if (!HasPollen) { Hint("Wrong_NoPollen", needPollenHint); return; }
                if (!spot.flower || !spot.flower.CanStart) return;
                SetPollen(false);
                if (sfx && deliverClip) sfx.PlayOneShot(deliverClip);
                Haptics.Success(hand);
                spot.flower.Begin();
                break;
        }
    }

    void Hint(string id, AudioClip clip)
    {
        if (Time.time < nextHintTime) return;
        if (BloomVoice.Exists) { BloomVoice.Say(id); nextHintTime = Time.time + 6f; return; }
        if (!voice || !clip) return;
        if (BloomNarration.Play(voice, clip)) nextHintTime = Time.time + clip.length + 3f;
    }

    public void SetPollen(bool on)
    {
        HasPollen = on;
        if (pollenParticles) { if (on) pollenParticles.Play(); else pollenParticles.Stop(); }
        foreach (var r in glowRenderers)
        {
            if (!r) continue;
            if (!on) { r.SetPropertyBlock(null); continue; }
            var mat = r.sharedMaterial;
            Color c = mat && mat.HasProperty(BaseColor) ? mat.GetColor(BaseColor) : Color.white;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, Color.Lerp(c, loadedColor, glowAmount));
            r.SetPropertyBlock(block);
        }
    }
}
