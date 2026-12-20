using UnityEngine;

// Slides the glucose pieces (children of this object) from Start Point to End Point and loops them,
// evenly spaced. Uses world positions, so the belt's scale or rotation doesn't matter.
// Add it to "Enable Scripts" (or put this object in "Effect") of the factory's Glucose step.
public class ConveyorMover : MonoBehaviour
{
    public Transform startPoint;     // empty at the start of the belt (on its top surface)
    public Transform endPoint;       // empty at the end of the belt (above the bin)
    public float speed = 0.15f;      // metres per second

    Transform[] items;
    float travelled;

    void Awake()
    {
        var list = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in transform)
            if (child != startPoint && child != endPoint) list.Add(child);
        items = list.ToArray();
    }

    void OnEnable() { Place(); }   // lines them up as soon as the step starts

    void Update()
    {
        travelled += speed * Time.deltaTime;
        Place();
    }

    void Place()
    {
        if (!startPoint || !endPoint || items == null || items.Length == 0) return;
        Vector3 a = startPoint.position, b = endPoint.position;
        float length = Vector3.Distance(a, b);
        if (length < 0.0001f) return;

        for (int i = 0; i < items.Length; i++)
        {
            float d = Mathf.Repeat(travelled + i * length / items.Length, length);
            items[i].position = Vector3.Lerp(a, b, d / length);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!startPoint || !endPoint) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(startPoint.position, endPoint.position);
        Gizmos.DrawWireSphere(startPoint.position, 0.02f);
        Gizmos.DrawWireSphere(endPoint.position, 0.03f);
    }
}
