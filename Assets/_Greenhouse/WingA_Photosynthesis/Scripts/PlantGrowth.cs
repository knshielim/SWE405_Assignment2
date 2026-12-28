using System.Collections;
using UnityEngine;

// Plant grows from a small, droopy size to full size when watered (or during the sun vs shade time-lapse).
public class PlantGrowth : MonoBehaviour
{
    public Transform visual;                // the plant model to scale
    public float startScale = 0.35f, fullScale = 1f;
    public float secondsOfWaterNeeded = 3f;
    public ParticleSystem sparkle;          // plays once when fully grown
    public GameObject flower;               // optional: hidden at first, opens when the plant is fully grown
    public float bloomTime = 2.6f;
    public bool countsForWaterTask = true;
    public static int plantsWatered;
    public int plantsNeededForTask = 3;

    public bool Grown => grown;
    float progress; bool grown; Vector3 baseScale, basePos, flowerScale;
    float rootDepth;                        // distance from the model's pivot down to its lowest point at full size

    void Awake()
    {
        if (flower) { flowerScale = flower.transform.localScale; flower.SetActive(false); }
        if (!visual) visual = transform; baseScale = visual.localScale; basePos = visual.position; rootDepth = RootDepth(); Apply();
    }

    // The plant models have their pivot in the middle of the stem, so a small plant would float above the soil.
    float RootDepth()
    {
        float low = float.MaxValue;
        foreach (var r in visual.GetComponentsInChildren<MeshRenderer>()) low = Mathf.Min(low, r.bounds.min.y);
        return low < float.MaxValue ? Mathf.Max(0f, visual.position.y - low) : 0f;
    }

    public void Water(float dt) { Grow(dt / secondsOfWaterNeeded); }

    public void Grow(float amount)
    {
        if (grown) return;
        progress = Mathf.Clamp01(progress + amount);
        Apply();
        if (progress >= 1f)
        {
            grown = true;
            if (sparkle) sparkle.Play();
            if (flower && isActiveAndEnabled) StartCoroutine(Bloom());
            if (countsForWaterTask && ++plantsWatered >= plantsNeededForTask && TaskTracker.Instance)
                TaskTracker.Instance.Complete("water");
        }
    }

    // The seedling turns into the flower: it shrinks back into the soil while the flower grows up in its place.
    IEnumerator Bloom()
    {
        var f = flower.transform;
        f.localScale = Vector3.zero;
        flower.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / bloomTime)
        {
            float left = fullScale * (1f - Mathf.SmoothStep(0f, 1f, t / 0.5f));
            visual.localScale = baseScale * Mathf.Max(0.001f, left);
            visual.position = basePos + Vector3.down * (rootDepth * (1f - left));
            float back = Mathf.Clamp01((t - 0.15f) / 0.85f) - 1f;
            f.localScale = flowerScale * Mathf.Max(0f, 1f + 2.2f * back * back * back + 1.2f * back * back);
            yield return null;
        }
        f.localScale = flowerScale;
        ShowSeedling(false);
        Apply();
    }

    void ShowSeedling(bool on) { foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) r.enabled = on; }

    public void ResetGrowth() { progress = 0; grown = false; if (flower) { StopAllCoroutines(); flower.SetActive(false); ShowSeedling(true); } Apply(); }

    void Apply()
    {
        float size = Mathf.Lerp(startScale, fullScale, Mathf.SmoothStep(0, 1, progress));
        visual.localScale = baseScale * size;
        visual.position = basePos + Vector3.down * (rootDepth * (1f - size));   // keep the stem in the soil while it grows
    }
}
