using UnityEngine;
// Simple animation: spin (fan, molecules on display) and optional bobbing.
public class Spinner : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(0, 30, 0);
    public float bobHeight = 0f, bobSpeed = 1f;
    Vector3 start;
    void Awake() { start = transform.localPosition; }
    void Update()
    {
        transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        if (bobHeight > 0) transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }
}
