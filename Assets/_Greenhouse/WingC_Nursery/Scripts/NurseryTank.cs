using System.Collections;
using UnityEngine;

// The giant soil tank: shows what happens under and above the ground after every step.
// ini tangki tanah gede di tengah, tempat bunganya tumbuh
public class NurseryTank : MonoBehaviour
{
    public Transform topsoil, soilWater;
    public GameObject[] seeds;             // the seed behind the front and back glass
    public NurseryRoots roots;
    public Transform[] stages;             // the sunflower: sprout, seedling, young plant, flowering
    public ParticleSystem[] rain;
    public Transform liftCup;
    public float liftTop = 2.35f;

    // Sizes in metres, chosen by the team: a flower of 0.7 m and a seed of 6 cm. These numbers count, not the ones in the scene:
    // they are used when the level starts.
    // tinggi tanaman tiap tahap, dalam meter
    static readonly float[] StageTall = { 0.175f, 0.295f, 0.475f, 0.7f }, ModelTall = { 0.21f, 0.362f, 0.781f, 1.157f };
    static readonly Vector3 PlantSpot = new Vector3(0f, 2.12f, -0.59f);      // on a small mound close to the front glass, so the frame does not hide the flower
    public const float SeedLength = 0.06f;
    const float SeedModel = 0.26f, SeedY = 1.99f;                            // just under the surface
    const float RootScale = 0.42f, RootTop = 1.78f;                          // RootTop: where the roots start in their mesh

    float cupLow;

    // awalnya kosong: belum ada tanah, biji, sama tanaman
    void Awake()
    {
        cupLow = liftCup.localPosition.y;
        topsoil.gameObject.SetActive(false);
        foreach (var s in seeds) s.SetActive(false);
        foreach (var s in stages) s.gameObject.SetActive(false);
        ApplySizes();
        foreach (var r in rain) { var m = r.main; m.startLifetime = 0.3f; }     // drops stop at the soil
        SetWater(0f);
    }

    // buat ngatur ukuran sama posisi tanaman, biji, akar
    public void ApplySizes()
    {
        for (int i = 0; i < stages.Length; i++) { stages[i].localPosition = PlantSpot; stages[i].localScale = Vector3.one * (StageTall[i] / ModelTall[i]); }
        foreach (var s in seeds) { var p = s.transform.localPosition; p.y = SeedY; s.transform.localPosition = p; s.transform.localScale = Vector3.one * (SeedLength / SeedModel); }
        roots.transform.localScale = new Vector3(RootScale, RootScale, 1f);
        roots.transform.localPosition = new Vector3(0f, SeedY - SeedLength * 0.35f - RootTop * RootScale, 0f);
        Mound();
    }

    // A little heap of soil where the seed goes in. It belongs to the topsoil, so it appears with it. Same mesh as the potting mix on the table.
    // buat bikin gundukan tanah kecil tempat biji ditanam
    void Mound()
    {
        if (topsoil.Find("Planting Mound")) return;
        var heap = transform.parent.Find("Station 2 Plant/Potting mix Heap");
        if (!heap) return;
        var g = new GameObject("Planting Mound");
        g.transform.SetParent(topsoil, false);
        g.transform.localPosition = new Vector3(PlantSpot.x, 0.54f, PlantSpot.z);
        g.transform.localScale = new Vector3(0.9f, 1f, 0.9f);
        g.AddComponent<MeshFilter>().sharedMesh = heap.GetComponent<MeshFilter>().sharedMesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = heap.GetComponent<MeshRenderer>().sharedMaterial;
    }

    // tanahnya naik ngisi tangki
    public void FillSoil() { topsoil.gameObject.SetActive(true); StartCoroutine(Run(1.6f, t => topsoil.localScale = new Vector3(1f, Mathf.Max(0.01f, t), 1f))); }

    // The cup rides up with the seed, tips it in and comes back down.
    // cup naik bawa biji, dituang ke tanah, terus turun lagi
    public IEnumerator LiftSeed(Transform seed)
    {
        seed.SetParent(liftCup, true);
        yield return Run(2.2f, t => Cup(Mathf.Lerp(cupLow, liftTop, t), 0f));
        Vector3 from = seed.position, to = transform.TransformPoint(PlantSpot + Vector3.up * 0.04f);
        seed.SetParent(null, true);
        yield return Run(0.9f, t => { Cup(liftTop, 70f * Mathf.Sin(t * Mathf.PI)); seed.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f; });
        seed.gameObject.SetActive(false);
        foreach (var s in seeds) s.SetActive(true);
        StartCoroutine(Run(2f, t => Cup(Mathf.Lerp(liftTop, cupLow, t), 0f)));
    }
    // buat gerakin cup naik turun sama miring
    void Cup(float y, float tilt) { var p = liftCup.localPosition; p.y = y; liftCup.localPosition = p; liftCup.localRotation = Quaternion.Euler(tilt, 0f, 0f); }

    // 0 = dry, 1 = full. The blue layer sinks deeper into the soil when there is more water.
    // buat nampilin air di tanah, 0 kering 1 penuh
    public void SetWater(float amount)
    {
        soilWater.gameObject.SetActive(amount > 0.01f);
        float h = 0.1f + 1.1f * amount;
        soilWater.localScale = new Vector3(1f, h, 1f);
        soilWater.localPosition = new Vector3(0f, 2.04f - h + (amount > 0.75f ? 0.12f : 0f), 0f);
    }
    // buat nyalain atau matiin air yang netes
    public void SetRain(bool on) { foreach (var r in rain) if (on && !r.isPlaying) r.Play(); else if (!on && r.isPlaying) r.Stop(); }

    // stage 0 to 3 = sprout to flowering plant
    // buat bikin tanaman tumbuh ke tahap berikutnya, akarnya juga
    public void Grow(int stage, float rootAmount)
    {
        roots.GrowTo(rootAmount);
        if (stage < 0) return;
        for (int i = 0; i < stages.Length; i++) stages[i].gameObject.SetActive(i == stage);
        // start as tall as the stage before, so the plant never shrinks
        float full = StageTall[stage] / ModelTall[stage], from = stage == 0 ? 0.05f : StageTall[stage - 1] / ModelTall[stage];
        var s = stages[stage];
        StartCoroutine(Run(2.5f, t => s.localScale = Vector3.one * Mathf.Lerp(from, full, t)));
    }

    // buat animasi halus, dipake semua gerakan di sini
    static IEnumerator Run(float time, System.Action<float> step)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { step(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        step(1f);
    }
}
