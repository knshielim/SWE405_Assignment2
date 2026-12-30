using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Station 3: pour Wing A's WateringCan into the brass funnel. The gauge shows how wet the soil is.
// Green zone = right amount. Too much floods the soil, then the drain valve has to be opened.
// Also refills the can under the sink tap.
// ini station 3, nyiram air lewat corong
public class NurseryWater : MonoBehaviour
{
    public NurseryLevel level;
    public NurseryTank tank;
    public WateringCan can;
    public Transform funnel, gaugeFill, valve, tapOutlet;
    public Transform pointer;                             // the hand of the round gauge
    public XRSimpleInteractable valveHandle;
    public ParticleSystem tapWater;
    public AudioSource sfx;
    public AudioClip drainClip;

    // seberapa cepet airnya naik
    public float perSecond = 0.17f;                       // how fast the gauge rises while pouring
    // batas zona hijau, 0.5 sampe 0.75
    public float greenFrom = 0.5f, greenTo = 0.75f;
    public float settleTime = 1.6f;                       // stay in the green zone this long without pouring

    // jumlah air di tanah sekarang
    public float Amount { get; private set; }
    float lastCan, lastPour = -10f;
    bool saidNearly, saidFlood, draining, pouring, underTap;
    NurseryStream pourStream, tapStream;
    readonly RaycastHit[] hits = new RaycastHit[16];

    public NurseryStream PourStream => pourStream;
    public bool Draining => draining;
    public bool DrainIsHeard => drainSound.isPlaying;

    // buat nyiapin aliran air, keran buangan, sama suaranya
    void Awake()
    {
        // the loose drops fell straight through the funnel and the can: draw a stream that ends inside them instead
        var parent = level.transform.parent;
        pourStream = NurseryStream.Make("Pouring Water", parent, can.pourParticles, 0.014f);
        can.pourParticles = null;                         // the can's own script no longer plays them
        tapStream = NurseryStream.Make("Tap Stream", parent, tapWater, 0.012f);
        valveHandle.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Drain(); });

        // the drain sound is 10 seconds long and the water is gone in 1.4, so it needs its own source that can be stopped
        drainSound = gameObject.AddComponent<AudioSource>();
        drainSound.clip = drainClip; drainSound.playOnAwake = false; drainSound.loop = true;
        if (sfx) { drainVolume = sfx.volume; drainSound.outputAudioMixerGroup = sfx.outputAudioMixerGroup; }

        // the can stays outside the funnel: belly, handle and spout as a few balls (place and radius)
        NurserySolid.Add(can.gameObject, new Vector4(0f, 0.17f, 0f, 0.15f), new Vector4(0f, 0.09f, 0f, 0.09f), new Vector4(-0.27f, 0.24f, 0f, 0.04f),
            new Vector4(0.2f, 0.155f, 0f, 0.04f), new Vector4(0.27f, 0.225f, 0f, 0.035f), new Vector4(0.34f, 0.3f, 0f, 0.035f), new Vector4(0.4f, 0.355f, 0f, 0.045f)).obstacles.Add(FunnelShape());
    }
    AudioSource drainSound;
    float drainVolume = 0.8f;

    // The funnel had nothing to touch. This shape is only for the can: rays and the player pass through it.
    // bentuk corong ga keliatan, biar watering can ga nembus
    Collider FunnelShape()
    {
        const int n = 10; var v = new Vector3[n * 2]; var t = new int[(n - 2) * 6 + n * 6]; int k = 0;
        for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v[i] = d * 0.16f; v[n + i] = d * 0.035f + Vector3.down * 0.15f; }
        for (int i = 0; i < n; i++) { int j = (i + 1) % n; t[k++] = i; t[k++] = j; t[k++] = n + i; t[k++] = j; t[k++] = n + j; t[k++] = n + i; }
        for (int i = 1; i < n - 1; i++) { t[k++] = 0; t[k++] = i + 1; t[k++] = i; t[k++] = n; t[k++] = n + i; t[k++] = n + i + 1; }
        var g = new GameObject("Funnel Shape") { layer = 2 };
        g.transform.SetParent(funnel, false);
        var c = g.AddComponent<MeshCollider>();
        c.sharedMesh = new Mesh { name = "Funnel Shape", vertices = v, triangles = t }; c.convex = true; c.isTrigger = true;
        return c;
    }
    // watering can langsung diisi penuh
    IEnumerator Start() { yield return null; can.AddWater(100f); lastCan = can.Fill01; Show(); }

    // buat ngecek lagi nuang apa engga, lagi di bawah keran apa engga, udah pas belum
    void Update()
    {
        // the can's own script empties it while pouring, so a drop in its level means water is coming out
        float used = lastCan - can.Fill01;
        lastCan = can.Fill01;
        pouring = used > 0f;
        if (pouring && AboveFunnel()) Pour(Time.deltaTime);
        tank.SetRain(Time.time - lastPour < 0.3f);

        underTap = can.fillPoint && !can.IsFull && Flat(can.fillPoint.position - tapOutlet.position) < 0.22f && can.fillPoint.position.y < tapOutlet.position.y + 0.1f;
        if (underTap) can.AddWater(Time.deltaTime);

        if (level.IsNow("water") && !draining && Amount >= greenFrom && Amount <= greenTo && Time.time - lastPour > settleTime) level.WaterRight();
    }

    // after the hand has moved the can
    // buat gambar aliran airnya
    void LateUpdate()
    {
        pourStream.Tick(pouring, can.spout.position, pouring ? Landing(can.spout.position) : default, Time.deltaTime);
        tapStream.Tick(underTap, tapOutlet.position, underTap ? InCan() : default, Time.deltaTime);
    }

    // Where the poured water lands: inside the funnel, or on whatever is below the spout.
    // buat nyari air jatuhnya di mana
    Vector3 Landing(Vector3 spout)
    {
        if (AboveFunnel()) return funnel.position + Vector3.down * 0.09f;
        var ahead = can.transform.right; ahead.y = 0f;
        var start = spout + ahead.normalized * 0.12f;
        var end = start + Vector3.down * 1.5f; float nearest = 3f;
        int n = Physics.RaycastNonAlloc(start, Vector3.down, hits, nearest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = hits[i].collider;
            if (hits[i].distance >= nearest || c is CharacterController || c.transform.IsChildOf(can.transform)) continue;
            nearest = hits[i].distance; end = hits[i].point;
        }
        return end;
    }

    // The tap fills the can: the stream ends on the water in the can.
    // posisi air pas ngisi watering can
    Vector3 InCan()
    {
        var surface = can.waterLevel ? can.waterLevel.position : can.fillPoint.position + Vector3.down * 0.1f;
        var off = tapOutlet.position - surface; off.y = 0f;
        var end = surface + Vector3.ClampMagnitude(off, 0.06f);
        end.y = Mathf.Min(end.y, tapOutlet.position.y - 0.03f);
        return end;
    }

    // buat ngecek mulut can udah di atas corong belum
    bool AboveFunnel() { var d = can.spout.position - funnel.position; return d.y > -0.05f && d.y < 0.9f && Flat(d) < 0.3f; }
    // jarak datar aja, tingginya ga dihitung
    static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

    // buat nambah air pas dituang, kalo kebanyakan ya banjir
    public void Pour(float dt)
    {
        lastPour = Time.time;
        if (!level.IsNow("water") || draining) { level.WaterNotNow(); return; }
        if (Amount > greenTo) { if (!saidFlood) { saidFlood = true; NurseryVoice.Say("Wrong_Flooded"); if (sfx) sfx.PlayOneShot(level.wrongClip); } if (Amount >= 1f) return; }
        Amount = Mathf.Min(1f, Amount + dt * perSecond);
        if (!saidNearly && Amount > 0.36f) { saidNearly = true; NurseryVoice.Say("Water_Nearly"); }
        Show();
    }

    // buat buang air pas keran merah diputer
    public void Drain()
    {
        if (draining) return;
        if (!level.IsNow("water") || Amount < 0.01f) { StartCoroutine(TurnValve(0f)); NurseryVoice.Say("Water_NothingToDrain"); return; }
        StartCoroutine(TurnValve(Amount));
    }
    // buat animasi keran muter sambil airnya abis
    IEnumerator TurnValve(float from)
    {
        draining = true;
        if (from > 0f) { drainSound.volume = drainVolume; drainSound.Play(); } else if (sfx) sfx.PlayOneShot(level.clickClip);      // no water, no water sound
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f) { drainSound.volume = drainVolume * Mathf.Clamp01((1f - t) / 0.3f); valve.localRotation = Quaternion.Euler(0f, 0f, 360f * Mathf.SmoothStep(0f, 1f, t)); if (from > 0f) { Amount = from * (1f - t); Show(); } yield return null; }
        valve.localRotation = Quaternion.identity; drainSound.Stop();
        if (from > 0f) { Amount = 0f; Show(); saidNearly = saidFlood = false; NurseryVoice.Say("Water_Drained"); }
        draining = false;
    }

    // buat update jarum gauge sama air di tangki
    void Show()
    {
        if (gaugeFill) gaugeFill.localScale = new Vector3(1f, Mathf.Max(0.004f, Amount), 1f);
        if (pointer) pointer.localRotation = Quaternion.Euler(0f, 0f, Angle(Amount));
        tank.SetWater(Amount);
    }
    // The good part of the dial is drawn from 41 degrees left to 41 degrees right.
    // buat ngubah jumlah air jadi sudut jarum
    float Angle(float a) => a < greenFrom ? Mathf.Lerp(66f, 41f, a / greenFrom) : a <= greenTo ? Mathf.Lerp(41f, -41f, Mathf.InverseLerp(greenFrom, greenTo, a)) : Mathf.Lerp(-41f, -66f, Mathf.InverseLerp(greenTo, 1f, a));
}
