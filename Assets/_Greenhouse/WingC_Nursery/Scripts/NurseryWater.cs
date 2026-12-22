using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Station 3: pour Wing A's WateringCan into the brass funnel. The gauge shows how wet the soil is.
// Green zone = right amount. Too much floods the soil, then the drain valve has to be opened.
// Also refills the can under the sink tap.
public class NurseryWater : MonoBehaviour
{
    public NurseryLevel level;
    public NurseryTank tank;
    public WateringCan can;
    public Transform funnel, gaugeFill, valve, tapOutlet;
    public XRSimpleInteractable valveHandle;
    public ParticleSystem tapWater;
    public AudioSource sfx;
    public AudioClip drainClip;

    public float perSecond = 0.17f;                       // how fast the gauge rises while pouring
    public float greenFrom = 0.5f, greenTo = 0.75f;
    public float settleTime = 1.6f;                       // stay in the green zone this long without pouring

    public float Amount { get; private set; }
    float lastCan, lastPour = -10f;
    bool saidDry, saidNearly, saidFlood, draining;

    void Awake() { valveHandle.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Drain(); }); }
    IEnumerator Start() { yield return null; can.AddWater(100f); lastCan = can.Fill01; Show(); }

    void Update()
    {
        // the can's own script empties it while pouring, so a drop in its level means water is coming out
        float used = lastCan - can.Fill01;
        lastCan = can.Fill01;
        bool overFunnel = used > 0f && AboveFunnel();
        if (overFunnel) Pour(Time.deltaTime);
        tank.SetRain(Time.time - lastPour < 0.3f);

        bool underTap = can.fillPoint && !can.IsFull && Flat(can.fillPoint.position - tapOutlet.position) < 0.22f && can.fillPoint.position.y < tapOutlet.position.y + 0.1f;
        if (underTap) can.AddWater(Time.deltaTime);
        if (underTap != tapWater.isPlaying) { if (underTap) tapWater.Play(); else tapWater.Stop(); }

        if (level.IsNow("water") && !draining && Amount >= greenFrom && Amount <= greenTo && Time.time - lastPour > settleTime) level.WaterRight();
    }

    bool AboveFunnel() { var d = can.spout.position - funnel.position; return d.y > -0.05f && d.y < 0.9f && Flat(d) < 0.3f; }
    static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

    public void Pour(float dt)
    {
        lastPour = Time.time;
        if (!level.IsNow("water") || draining) { level.WaterNotNow(); return; }
        if (Amount > greenTo) { if (!saidFlood) { saidFlood = true; NurseryVoice.Say("Wrong_Flooded"); if (sfx) sfx.PlayOneShot(level.wrongClip); } if (Amount >= 1f) return; }
        Amount = Mathf.Min(1f, Amount + dt * perSecond);
        if (!saidDry && Amount > 0.12f) { saidDry = true; NurseryVoice.Say("Water_Dry"); }
        if (!saidNearly && Amount > 0.36f) { saidNearly = true; NurseryVoice.Say("Water_Nearly"); }
        Show();
    }

    public void Drain()
    {
        if (draining) return;
        if (!level.IsNow("water") || Amount < 0.01f) { StartCoroutine(TurnValve(0f)); NurseryVoice.Say("Water_NothingToDrain"); return; }
        StartCoroutine(TurnValve(Amount));
    }
    IEnumerator TurnValve(float from)
    {
        draining = true;
        if (sfx && drainClip) sfx.PlayOneShot(drainClip);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f) { valve.localRotation = Quaternion.Euler(0f, 0f, 360f * Mathf.SmoothStep(0f, 1f, t)); if (from > 0f) { Amount = from * (1f - t); Show(); } yield return null; }
        valve.localRotation = Quaternion.identity;
        if (from > 0f) { Amount = 0f; Show(); saidDry = saidNearly = saidFlood = false; NurseryVoice.Say("Water_Drained"); }
        draining = false;
    }

    void Show() { gaugeFill.localScale = new Vector3(1f, Mathf.Max(0.004f, Amount), 1f); tank.SetWater(Amount); }
}
