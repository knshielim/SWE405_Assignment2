using System.Collections;
using UnityEngine;

// The ending: every bud in the nursery opens one after another, petals fall and the room gets brighter.
// ini ending wing C, bunga mekar semua
public class NurseryFinale : MonoBehaviour
{
    public Transform[] flowers;            // each has a "Bud" and an "Open" child
    public ParticleSystem petals;
    public Light sunsetGlow;
    public float glowIntensity = 3f;
    public AudioSource sfx;
    public AudioClip celebrateClip;

    // lampu sunset mati dulu
    void Awake() { sunsetGlow.enabled = false; }
    // mulai endingnya
    public void Play() { StartCoroutine(Run()); }

    // hujan kelopak bentar, pas part 1 selesai
    public void PetalShower(float time) { StartCoroutine(Shower(time)); }      // a small party after part 1
    // buat nyalain kelopak, tunggu, terus stop
    IEnumerator Shower(float time) { if (sfx && celebrateClip) sfx.PlayOneShot(celebrateClip); petals.Play(); yield return new WaitForSeconds(time); petals.Stop(); }

    // urutan ending: bunyi, kelopak, lampu, bunga mekar satu-satu
    IEnumerator Run()
    {
        if (sfx && celebrateClip) sfx.PlayOneShot(celebrateClip);
        petals.Play();
        sunsetGlow.enabled = true;
        StartCoroutine(Glow());
        yield return new WaitForSeconds(0.8f);
        foreach (var f in flowers) { StartCoroutine(Open(f)); yield return new WaitForSeconds(0.12f); }
    }
    // lampu sunset makin terang
    IEnumerator Glow() { for (float t = 0f; t < 1f; t += Time.deltaTime / 3f) { sunsetGlow.intensity = glowIntensity * t; yield return null; } }
    // satu bunga mekar
    IEnumerator Open(Transform f)
    {
        f.Find("Bud").gameObject.SetActive(false);
        var open = f.Find("Open"); open.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { open.localScale = Vector3.one * (0.4f + 0.6f * Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        open.localScale = Vector3.one;
    }
}
