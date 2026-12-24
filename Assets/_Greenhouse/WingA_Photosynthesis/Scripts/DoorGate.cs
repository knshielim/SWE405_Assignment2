using System.Collections;
using UnityEngine;

// Put on the Wing B door (pivot on the hinge side). Open() swings it to Open Euler
// and turns off the invisible blocker so the player can walk / teleport through.
public class DoorGate : MonoBehaviour
{
    public Vector3 openEuler = new Vector3(0, 100, 0);
    public float time = 1.5f;
    public Collider blocker;                  // e.g. WingB_Blocker
    public GameObject[] enableOnOpen;         // optional: TP anchors / area inside Wing B
    public AudioSource sfx;
    public AudioClip openSound;

    bool open;

    void Start()
    {
        foreach (var g in enableOnOpen) if (g) g.SetActive(false);
    }

    public void Open()
    {
        if (open) return;
        open = true;
        if (sfx && openSound) sfx.PlayOneShot(openSound);
        StartCoroutine(Swing());
    }

    IEnumerator Swing()
    {
        var from = transform.localRotation;
        var to = from * Quaternion.Euler(openEuler);
        for (float t = 0; t < 1; t += Time.deltaTime / Mathf.Max(0.01f, time))
        {
            transform.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        transform.localRotation = to;
        if (blocker) blocker.enabled = false;
        foreach (var g in enableOnOpen) if (g) g.SetActive(true);
    }
}
