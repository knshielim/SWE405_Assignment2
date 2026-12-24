using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// "VR inside VR": grab this headset and bring it to your face -> the screen fades and you
// appear in the model's assembly room. Exit() brings you back (called by AssemblyChecker
// when the model is finished, or by a "Take off headset" button in the room).
[RequireComponent(typeof(XRGrabInteractable))]
public class HeadsetPortal : MonoBehaviour
{
    public Transform roomSpawn;              // where the player stands in the assembly room (blue arrow = facing)
    public Transform returnSpot;             // where the player comes back to in Wing A (blue arrow = facing).
                                             // Empty = back to exactly where they put the headset on.
    public float wearDistance = 0.2f;        // how close to the face it must be held
    public float fadeTime = 0.5f;
    public AudioSource sfx;
    public AudioClip enterClip, exitClip;    // optional
    public Behaviour[] disableInRoom;        // optional: e.g. Wing A voice hints

    public static HeadsetPortal Active { get; private set; }

    XRGrabInteractable grab;
    XROrigin origin;
    Vector3 homePos, returnPos;
    Quaternion homeRot, returnRot;
    bool busy, inRoom;

    [Tooltip("While holding the headset, pull the Trigger to put it on (handy in the simulator).")]
    public bool wearWithTrigger = true;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        homePos = transform.position;
        homeRot = transform.rotation;
        grab.activated.AddListener(_ => { if (wearWithTrigger) Wear(); });
    }

    // Put the headset on now (also callable from a button / UnityEvent).
    public void Wear()
    {
        if (!busy && !inRoom) StartCoroutine(Enter());
    }

    void Update()
    {
        if (busy || inRoom || !grab.isSelected || !Camera.main) return;
        if (Vector3.Distance(transform.position, Camera.main.transform.position) <= wearDistance)
            Wear();
    }

    IEnumerator Enter()
    {
        busy = true;
        origin = FindFirstObjectByType<XROrigin>();
        if (!origin || !roomSpawn) { busy = false; yield break; }

        if (sfx && enterClip) sfx.PlayOneShot(enterClip);
        yield return ScreenFader.FadeOut(fadeTime);

        // Drop the headset back on its stand
        grab.enabled = false;
        transform.SetPositionAndRotation(homePos, homeRot);
        var rb = GetComponent<Rigidbody>();
        if (rb && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }

        returnPos = origin.transform.position;
        returnRot = origin.transform.rotation;
        MovePlayer(roomSpawn.position, roomSpawn.forward);
        foreach (var b in disableInRoom) if (b) b.enabled = false;

        inRoom = true;
        Active = this;
        yield return ScreenFader.FadeIn(fadeTime);
        grab.enabled = true;
        busy = false;
    }

    public void Exit() { if (inRoom && !busy) StartCoroutine(ExitRoutine()); }

    IEnumerator ExitRoutine()
    {
        busy = true;
        if (sfx && exitClip) sfx.PlayOneShot(exitClip);
        yield return ScreenFader.FadeOut(fadeTime);

        if (returnSpot) MovePlayer(returnSpot.position, returnSpot.forward);
        else origin.transform.SetPositionAndRotation(returnPos, returnRot);
        foreach (var b in disableInRoom) if (b) b.enabled = true;

        inRoom = false;
        if (Active == this) Active = null;
        yield return ScreenFader.FadeIn(fadeTime);
        busy = false;
    }

    void MovePlayer(Vector3 floorPoint, Vector3 facing)
    {
        var cam = origin.Camera.transform;
        Vector3 camF = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
        Vector3 want = Vector3.ProjectOnPlane(facing, Vector3.up);
        origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(camF, want, Vector3.up));

        float eye = cam.position.y - origin.transform.position.y;   // keep the player's own height
        origin.MoveCameraToWorldLocation(floorPoint + Vector3.up * eye);
    }
}
