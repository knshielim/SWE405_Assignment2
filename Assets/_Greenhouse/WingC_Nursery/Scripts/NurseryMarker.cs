using UnityEngine;

// The yellow marker: floats above the thing to use next, with a ring on the floor where the player can stand.
public class NurseryMarker : MonoBehaviour
{
    public Transform arrow, ring;
    public Transform[] spots;       // one per task; the spot's first child is the place to stand
    int shown = -1;
    Vector3 basePos;

    void Start() { Refresh(); }
    void Update()
    {
        Refresh();
        if (!arrow.gameObject.activeSelf) return;
        arrow.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.05f);
        arrow.Rotate(0f, 50f * Time.deltaTime, 0f, Space.Self);
        ring.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.time * 2.2f));
    }
    void Refresh()
    {
        if (!NurseryTracker.Instance) return;
        int n = NurseryTracker.Instance.DoneCount;
        if (n == shown) return;
        shown = n; bool on = n < spots.Length;
        arrow.gameObject.SetActive(on); ring.gameObject.SetActive(on);
        if (!on) return;
        basePos = transform.InverseTransformPoint(spots[n].position);
        ring.position = spots[n].GetChild(0).position;
    }
}
