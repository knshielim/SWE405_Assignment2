using System.Collections;
using UnityEngine;

// Part 2, task 3: three sick plants. The leaves and the soil show what is wrong; bring each plant what it needs.
// ini task ngobatin 3 tanaman sakit
public class NurseryDoctor : MonoBehaviour
{
    // satu tanaman sakit: butuh apa, sama kalimat bener salahnya
    [System.Serializable]
    public class Patient
    {
        public string needs;
        public Transform top;                // hold the cure here
        public GameObject sick, healthy, extra;      // extra: the lamp that stays with the pale plant
        public ParticleSystem effect;
        public string wrongLine, rightLine;
        [HideInInspector] public bool cured;
    }

    public NurseryLevel level;
    public Patient[] patients;
    public NurseryCure[] cures;

    const float Near = 0.2f, Away = 0.3f, HoldTime = 0.35f;
    Patient at; NurseryCure with; float since; bool used;

    // versi sehatnya disembunyiin dulu
    void Awake() { foreach (var p in patients) { p.healthy.SetActive(false); if (p.extra) p.extra.SetActive(false); } }

    // buat ngecek obatnya udah dideketin ke tanaman belum
    void Update()
    {
        if (!level.IsNow("doctor")) return;
        if (at != null && (!with.Held || Vector3.Distance(with.tip.position, at.top.position) > Away)) at = null;
        if (at == null)
            foreach (var c in cures) foreach (var p in patients)
                if (c.isActiveAndEnabled && c.Held && !p.cured && Vector3.Distance(c.tip.position, p.top.position) < Near) { at = p; with = c; since = Time.time; used = false; }
        if (at == null || used || Time.time - since < HoldTime) return;
        used = true;
        Give(with, at);
    }

    // buat ngasih obat, dicek cocok apa engga
    void Give(NurseryCure cure, Patient p)
    {
        if (cure.kind != p.needs) { level.Wrong(p.wrongLine, cure.LastHand); return; }
        p.cured = true;
        level.Right(cure.LastHand);
        if (p.effect) p.effect.Play();
        if (p.extra) { p.extra.SetActive(true); cure.PutAway(); }      // the lamp stays here
        StartCoroutine(Recover(p));
        if (System.Array.TrueForAll(patients, x => x.cured)) level.TaskDone("doctor", p.rightLine, "Right_Doctor", "Intro_Delivery"); else NurseryVoice.Say(p.rightLine);
    }

    // tanaman sakit diganti yang sehat, terus tegak lagi
    static IEnumerator Recover(Patient p)
    {
        yield return new WaitForSeconds(0.7f);
        p.sick.SetActive(false); p.healthy.SetActive(true);
        var plant = p.healthy.transform.GetChild(0);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f) { plant.localScale = new Vector3(1f, Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, t)), 1f); yield return null; }
        plant.localScale = Vector3.one;
    }
}
