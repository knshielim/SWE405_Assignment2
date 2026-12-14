using UnityEngine;
// Moves glucose crates (children) along the belt and loops them. Enable it as a factory step effect.
public class ConveyorMover : MonoBehaviour
{
    public Vector3 localDirection = Vector3.right;
    public float speed = 0.15f, length = 0.6f;
    Vector3[] starts;
    void Awake() { starts = new Vector3[transform.childCount]; for (int i = 0; i < starts.Length; i++) starts[i] = transform.GetChild(i).localPosition; }
    void Update()
    {
        for (int i = 0; i < starts.Length; i++)
        {
            float off = Mathf.Repeat(Time.time * speed + i * length / starts.Length, length);
            transform.GetChild(i).localPosition = starts[i] + localDirection.normalized * off;
        }
    }
}
