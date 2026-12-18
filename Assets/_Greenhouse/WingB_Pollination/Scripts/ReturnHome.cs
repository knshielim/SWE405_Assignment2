using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// When the player lets go, the object flies smoothly back to where it started,
// unless something else (e.g. a socket) picked it up. Nothing ever gets lost on the floor.
// Rigidbody: Is Kinematic ON, Use Gravity OFF. XR Grab Interactable: Throw On Detach OFF.
[RequireComponent(typeof(XRGrabInteractable))]
public class ReturnHome : MonoBehaviour
{
    public float delay = 0.15f;     // gives a socket time to catch it first
    public float flyTime = 0.6f;

    XRGrabInteractable grab;
    Transform homeParent;
    Vector3 homePos;
    Quaternion homeRot;
    Coroutine flying;

    public XRGrabInteractable Grab => grab;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        homeParent = transform.parent;
        homePos = transform.localPosition;
        homeRot = transform.localRotation;
    }

    void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
    }

    void OnGrabbed(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs _)
    {
        if (flying != null) { StopCoroutine(flying); flying = null; }
    }

    void OnReleased(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs _) { GoHomeSoon(); }

    public void GoHomeSoon() { if (isActiveAndEnabled) StartCoroutine(GoHomeAfterDelay()); }

    IEnumerator GoHomeAfterDelay()
    {
        yield return new WaitForSeconds(delay);
        if (grab.isSelected) yield break;          // a hand or socket has it
        flying = StartCoroutine(Fly());
    }

    IEnumerator Fly()
    {
        transform.SetParent(homeParent, true);
        Vector3 p = transform.localPosition;
        Quaternion r = transform.localRotation;
        for (float t = 0; t < 1f; t += Time.deltaTime / flyTime)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            transform.localPosition = Vector3.Lerp(p, homePos, e);
            transform.localRotation = Quaternion.Slerp(r, homeRot, e);
            yield return null;
        }
        transform.localPosition = homePos;
        transform.localRotation = homeRot;
        flying = null;
    }

    // Instantly puts it back (used by the flower reset lever).
    public void SnapHome()
    {
        if (flying != null) { StopCoroutine(flying); flying = null; }
        transform.SetParent(homeParent, false);
        transform.localPosition = homePos;
        transform.localRotation = homeRot;
    }
}
