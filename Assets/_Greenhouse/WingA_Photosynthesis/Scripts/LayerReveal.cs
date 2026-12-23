using System.Collections;
using UnityEngine;

// Put on a copy of the greenhouse model inside an assembly room.
// Every listed layer is hidden at the start and appears (with a small pop) when its part
// is placed in the right slot. Take the part out again and the layer hides again.
public class LayerReveal : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public string slotId;          // same as the slot's Expected Id, e.g. "palisade"
        public GameObject layer;       // the matching layer inside this model
    }

    public AssemblyChecker checker;
    public Entry[] entries;
    public float popTime = 0.3f;
    public AudioSource sfx;
    public AudioClip popClip;          // optional

    void Awake()
    {
        foreach (var e in entries) if (e.layer) e.layer.SetActive(false);
    }

    void OnEnable() { if (checker) checker.SlotChanged += OnSlot; }
    void OnDisable() { if (checker) checker.SlotChanged -= OnSlot; }

    void OnSlot(int index, bool right)
    {
        if (!checker || index < 0 || index >= checker.slots.Length) return;
        string id = checker.slots[index].expectedId;
        foreach (var e in entries)
        {
            if (!e.layer || e.slotId != id) continue;
            if (right == e.layer.activeSelf) continue;
            e.layer.SetActive(right);
            if (right)
            {
                StartCoroutine(Pop(e.layer.transform));
                if (sfx && popClip) sfx.PlayOneShot(popClip);
            }
        }
    }

    IEnumerator Pop(Transform t)
    {
        var s = t.localScale;
        for (float k = 0; k < 1; k += Time.deltaTime / popTime)
        {
            t.localScale = s * (0.6f + 0.4f * Mathf.SmoothStep(0, 1, k) + Mathf.Sin(k * Mathf.PI) * 0.08f);
            yield return null;
        }
        t.localScale = s;
    }
}
