using System.Collections;
using UnityEngine;

// The giant soil tank: shows what happens under and above the ground after every step.
public class NurseryTank : MonoBehaviour
{
    public Transform topsoil, soilWater;
    public GameObject[] seeds;             // the seed behind the front and back glass
    public NurseryRoots roots;
    public Transform[] stages;             // giant sunflower: sprout, seedling, young plant, flowering
    public ParticleSystem[] rain;
    public Transform liftCup;
    public float liftTop = 2.35f;

    float cupLow;

    void Awake()
    {
        cupLow = liftCup.localPosition.y;
        topsoil.gameObject.SetActive(false);
        foreach (var s in seeds) s.SetActive(false);
        foreach (var s in stages) s.gameObject.SetActive(false);
        SetWater(0f);
    }

    public void FillSoil() { topsoil.gameObject.SetActive(true); StartCoroutine(Run(1.6f, t => topsoil.localScale = new Vector3(1f, Mathf.Max(0.01f, t), 1f))); }

    // The cup rides up with the seed, tips it in and comes back down.
    public IEnumerator LiftSeed(Transform seed)
    {
        seed.SetParent(liftCup, true);
        yield return Run(2.2f, t => Cup(Mathf.Lerp(cupLow, liftTop, t), 0f));
        Vector3 from = seed.position, to = seeds[0].transform.position + Vector3.up * 0.25f;
        seed.SetParent(null, true);
        yield return Run(0.9f, t => { Cup(liftTop, 70f * Mathf.Sin(t * Mathf.PI)); seed.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f; });
        seed.gameObject.SetActive(false);
        foreach (var s in seeds) s.SetActive(true);
        StartCoroutine(Run(2f, t => Cup(Mathf.Lerp(liftTop, cupLow, t), 0f)));
    }
    void Cup(float y, float tilt) { var p = liftCup.localPosition; p.y = y; liftCup.localPosition = p; liftCup.localRotation = Quaternion.Euler(tilt, 0f, 0f); }

    // 0 = dry, 1 = full. The blue layer sinks deeper into the soil when there is more water.
    public void SetWater(float amount)
    {
        soilWater.gameObject.SetActive(amount > 0.01f);
        float h = 0.1f + 1.1f * amount;
        soilWater.localScale = new Vector3(1f, h, 1f);
        soilWater.localPosition = new Vector3(0f, 2.04f - h + (amount > 0.75f ? 0.12f : 0f), 0f);
    }
    public void SetRain(bool on) { foreach (var r in rain) if (on && !r.isPlaying) r.Play(); else if (!on && r.isPlaying) r.Stop(); }

    // stage 0 to 3 = sprout to flowering plant
    public void Grow(int stage, float rootAmount)
    {
        roots.GrowTo(rootAmount);
        if (stage < 0) return;
        for (int i = 0; i < stages.Length; i++) stages[i].gameObject.SetActive(i == stage);
        var s = stages[stage]; Vector3 full = Vector3.one * 2.9f;
        StartCoroutine(Run(2.5f, t => s.localScale = full * Mathf.Lerp(0.35f, 1f, t)));
    }

    static IEnumerator Run(float time, System.Action<float> step)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { step(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        step(1f);
    }
}
