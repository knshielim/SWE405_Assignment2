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

    float progress; bool grown; Vector3 baseScale;

    void Awake() { if (!visual) visual = transform; baseScale = visual.localScale; Apply(); }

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

    void Apply() { visual.localScale = baseScale * Mathf.Lerp(startScale, fullScale, Mathf.SmoothStep(0, 1, progress)); }
}
