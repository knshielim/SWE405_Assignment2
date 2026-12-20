using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

// Put on each wing's doorway. While the wing is Locked:
//  - the locked visuals (tinted glass, lock icon, sign) are shown,
//  - the blocker collider stops the player walking in,
//  - the wing's teleport areas/anchors are switched off, so the ray can't land inside.
// When GreenhouseProgress opens the wing, everything is switched the other way and the door opens.
public class WingGate : MonoBehaviour
{
    public string wingId = "B";

    [Header("Locked look")]
    public GameObject lockedVisuals;      // barrier glass + lock icon + sign (parent object)
    public TMP_Text signText;
    [TextArea] public string lockedMessage = "Locked\nFinish the Photosynthesis Lab to open";

    [Header("Blocking")]
    public Collider blocker;              // invisible wall in the doorway (not a trigger)
    public BaseTeleportationInteractable[] teleportTargets;   // teleport areas/anchors inside the wing

    [Header("Unlock")]
    public Transform doorHinge;           // optional: the door's hinge; swings open on unlock
    public Vector3 doorOpenEuler = new Vector3(0, 100, 0);
    public float doorOpenTime = 1.5f;
    public AudioSource sfx;
    public AudioClip unlockClip;
    public ParticleSystem unlockVfx;

    bool unlocked;

    void Start()
    {
        var p = GreenhouseProgress.Instance;
        if (!p) { Debug.LogWarning("WingGate: no GreenhouseProgress in the scene, gate stays open.", this); SetLocked(false, false); return; }
        p.Changed += Refresh;
        SetLocked(p.StateOf(wingId) == GreenhouseProgress.State.Locked, false);
    }

    void OnDestroy() { if (GreenhouseProgress.Instance) GreenhouseProgress.Instance.Changed -= Refresh; }

    void Refresh()
    {
        bool locked = GreenhouseProgress.Instance.StateOf(wingId) == GreenhouseProgress.State.Locked;
        if (!locked && !unlocked) SetLocked(false, true);
    }

    void SetLocked(bool locked, bool celebrate)
    {
        unlocked = !locked;
        if (lockedVisuals) lockedVisuals.SetActive(locked);
        if (signText) signText.text = locked ? lockedMessage : "";
        if (blocker) blocker.enabled = locked;
        foreach (var t in teleportTargets) if (t) t.enabled = !locked;

        if (!locked && celebrate)
        {
            if (doorHinge) StartCoroutine(OpenDoor());
            if (sfx && unlockClip) sfx.PlayOneShot(unlockClip);
            if (unlockVfx) unlockVfx.Play();
        }
    }

    System.Collections.IEnumerator OpenDoor()
    {
        Quaternion from = doorHinge.localRotation, to = Quaternion.Euler(doorOpenEuler);
        for (float t = 0; t < 1f; t += Time.deltaTime / doorOpenTime)
        {
            doorHinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        doorHinge.localRotation = to;
    }
}
