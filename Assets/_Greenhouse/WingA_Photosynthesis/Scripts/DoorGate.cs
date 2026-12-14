using System.Collections;
using UnityEngine;
// Opens a door/gate (rotate on its hinge) – call Open() from QuizManager.onPassed to unlock the next level.
public class DoorGate : MonoBehaviour
{
    public Vector3 openEuler = new Vector3(0, 100, 0);
    public float time = 1.5f;
    public AudioSource openSound;
    public Collider blocker;                // invisible wall that stops teleporting through
    bool open;
    public void Open() { if (!open) StartCoroutine(Run()); }
    IEnumerator Run()
    {
        open = true; if (openSound) openSound.Play(); if (blocker) blocker.enabled = false;
        Quaternion a = transform.localRotation, b = Quaternion.Euler(openEuler);
        for (float t = 0; t < 1; t += Time.deltaTime / time) { transform.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0, 1, t)); yield return null; }
        transform.localRotation = b;
    }
}
