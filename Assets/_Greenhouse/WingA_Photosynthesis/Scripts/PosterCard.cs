using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A picture that belongs on a poster. Grab it, let go in front of its place and it sticks there.
// In front of another place: a wrong sound and it goes back. Anywhere else: it just goes back.
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class PosterCard : MonoBehaviour, IHasPlaces
{
    public PosterGame game;
    public Transform[] places;
    public int place;                        // which of the places is the right one
    public float reach = 0.32f;
    public bool Placed { get; private set; }
    public void Places(System.Collections.Generic.List<Vector3> list) { if (!Placed) foreach (var p in places) list.Add(p.position); }

    XRGrabInteractable grab;
    Vector3 homePos, homeSize;
    Quaternion homeRot;
    Coroutine moving;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        homePos = transform.position; homeRot = transform.rotation; homeSize = transform.localScale;
        grab.selectEntered.AddListener(Taken);
        grab.selectExited.AddListener(Released);
    }

    void Taken(SelectEnterEventArgs a) { if (moving != null) { StopCoroutine(moving); moving = null; } }
    void Released(SelectExitEventArgs a) { if (!a.isCanceled || !Placed) Drop(); }

    public void Drop()
    {
        if (Placed || !isActiveAndEnabled) return;
        int near = -1; float best = reach;
        for (int i = 0; i < places.Length; i++)
        {
            float d = Vector3.Distance(transform.position, places[i].position);
            if (d < best) { best = d; near = i; }
        }
        if (near == place)
        {
            Placed = true;
            moving = StartCoroutine(Go(places[place].position, places[place].rotation, places[place].lossyScale));
            if (game) game.StepDone();
            return;
        }
        if (near >= 0 && game) game.Wrong();
        moving = StartCoroutine(Go(homePos, homeRot, homeSize));
    }

    IEnumerator Go(Vector3 pos, Quaternion rot, Vector3 size)
    {
        yield return null;                   // let the hand finish letting go
        if (Placed) { grab.enabled = false; foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false; }
        Vector3 p = transform.position, s = transform.localScale; var r = transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(Vector3.Lerp(p, pos, k), Quaternion.Slerp(r, rot, k));
            transform.localScale = Vector3.Lerp(s, size, k);
            yield return null;
        }
        transform.SetPositionAndRotation(pos, rot);
        transform.localScale = size;
        moving = null;
    }
}
