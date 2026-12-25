using UnityEngine;

// Plant grows from a small, droopy size to full size when watered (or during the sun vs shade time-lapse).
public class PlantGrowth : MonoBehaviour
{
    public Transform visual;                // the plant model to scale
    public float startScale = 0.35f, fullScale = 1f;
    public float secondsOfWaterNeeded = 3f;
    public ParticleSystem sparkle;          // plays once when fully grown
    public bool countsForWaterTask = true;
    public static int plantsWatered;
    public int plantsNeededForTask = 3;

    float progress; bool grown; Vector3 baseScale, basePos;
    float rootDepth;                        // distance from the model's pivot down to its lowest point at full size

    void Awake() { if (!visual) visual = transform; baseScale = visual.localScale; basePos = visual.position; rootDepth = RootDepth(); Apply(); }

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
            if (countsForWaterTask && ++plantsWatered >= plantsNeededForTask && TaskTracker.Instance)
                TaskTracker.Instance.Complete("water");
        }
    }

    public void ResetGrowth() { progress = 0; grown = false; Apply(); }

    void Apply()
    {
        float size = Mathf.Lerp(startScale, fullScale, Mathf.SmoothStep(0, 1, progress));
        visual.localScale = baseScale * size;
        visual.position = basePos + Vector3.down * (rootDepth * (1f - size));   // keep the stem in the soil while it grows
    }
}
