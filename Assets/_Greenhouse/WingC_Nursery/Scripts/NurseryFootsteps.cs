using Unity.XR.CoreUtils;
using UnityEngine;

// Footsteps while the player really moves: with the stick, with WASD, or by walking in the room.
// One sound per step, never the same one twice in a row. Teleporting and looking around stay silent.
// ini suara langkah kaki player
public class NurseryFootsteps : MonoBehaviour
{
    public AudioSource source;
    public AudioClip[] steps;
    public float volume = 0.45f;
    public float slowest = 0.4f;                 // slower than this is leaning or looking around, not walking

    // the wing and its doorstep; the other wings have their own sounds
    static readonly Bounds Room = new Bounds(new Vector3(0f, 2f, 0f), new Vector3(15f, 9f, 26f));

    Transform head;
    Vector3 last;
    float walked, speed;
    int previous = -1;
    public int Count { get; private set; }

    // buat ngitung player udah jalan sejauh apa, terus bunyi
    void LateUpdate()
    {
        if (!head) { var o = FindFirstObjectByType<XROrigin>(); if (!o || !o.Camera) return; head = o.Camera.transform; last = head.position; }
        var move = head.position - last; last = head.position; move.y = 0f;
        float dt = Time.deltaTime, d = move.magnitude;
        if (dt <= 0f || d > 0.5f) { walked = speed = 0f; return; }                              // a teleport is not a step
        speed = Mathf.Lerp(speed, d / dt, 1f - Mathf.Exp(-12f * dt));
        if (speed < slowest) { walked = Stride * 0.6f; return; }                                // the first step comes soon after starting
        if (!NurseryEntrance.HasHub && !Room.Contains(transform.parent.InverseTransformPoint(head.position))) return;
        walked += d;
        if (walked >= Stride) { walked = 0f; Step(); }
    }
    // jarak satu langkah, makin cepet makin panjang
    float Stride => 0.5f + 0.13f * Mathf.Min(speed, 3f);

    // buat bunyiin satu langkah, suaranya diacak
    void Step()
    {
        if (steps.Length == 0) return;
        int i = Random.Range(0, steps.Length); if (i == previous) i = (i + 1) % steps.Length;
        previous = i; Count++;
        source.pitch = Random.Range(0.94f, 1.06f);
        source.PlayOneShot(steps[i], volume * Random.Range(0.8f, 1f));
    }
}
