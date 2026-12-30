using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Part 2, task 1: the air is too hot and too dry. The crank opens the window (cooler), the spray bottle makes mist (more humid).
// The task is done when temperature and humidity both stay in the green zone. NurseryHud shows them on the screen too.
// ini task pertama part 2, ngatur suhu sama kelembapan
public class NurseryClimate : MonoBehaviour
{
    public NurseryLevel level;
    public XRSimpleInteractable crank;
    public Transform wheel, window, tempNeedle, humidNeedle, bottleSpot, plantSpot;
    public TMP_Text tempText, humidText;
    public NurserySpray spray;
    public Vector3 hinge;                          // top edge of the window, seen from the Level 3 object
    public float openAngle = -62f;
    public AudioClip crankClip;

    // one temperature for every position of the window: closed, a little open, half open, wide open
    // suhu tiap posisi jendela: tutup, buka dikit, setengah, lebar
    static readonly float[] Warm = { 35f, 30f, 24f, 16f };
    // batas yang bener: suhu 20-27, kelembapan 55-75
    public const float TempFrom = 20f, TempTo = 27f, HumidFrom = 55f, HumidTo = 75f, TempMin = 10f, TempMax = 40f, HumidMin = 10f, HumidMax = 100f;

    public float Temperature { get; private set; } = 35f;
    public float Humidity { get; private set; } = 28f;
    public int Notch { get; private set; }
    public bool TempRight => Temperature >= TempFrom && Temperature <= TempTo;
    public bool HumidRight => Humidity >= HumidFrom && Humidity <= HumidTo;

    int way = 1;
    bool turning, saidTemp, saidHumid, saidCold, saidDamp;
    float open, steady;
    Vector3 shutPos; Quaternion shutRot;

    // buat nyimpen posisi jendela tertutup, nyambungin engkol
    void Awake()
    {
        shutPos = window.position; shutRot = window.rotation;
        crank.selectEntered.AddListener(a => { Haptics.Tick(a.interactorObject); Turn(); });
        Show();
    }

    // Every pull is one step: open, further, wide open, and then back again.
    // jalan pas engkol diputer, jendela pindah satu posisi
    public void Turn()
    {
        if (turning) return;
        if (!level.IsNow("climate")) { if (!level.tracker.IsDone("climate")) level.NotYet(); return; }
        if (Notch == Warm.Length - 1) way = -1; else if (Notch == 0) way = 1;
        Notch += way;
        StartCoroutine(TurnWheel());
    }
    // buat animasi engkol muter sama jendela gerak
    IEnumerator TurnWheel()
    {
        turning = true;
        if (level.sfx && crankClip) level.sfx.PlayOneShot(crankClip);
        float from = open, to = Notch / (Warm.Length - 1f); var start = wheel.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            wheel.localRotation = start * Quaternion.Euler(0f, 0f, -150f * way * t);
            Open(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        Open(to); turning = false;
    }
    // buat buka jendela sebanyak amount
    void Open(float amount)
    {
        open = amount;
        var room = level.transform.parent; var turn = Quaternion.AngleAxis(openAngle * amount, room.forward); var h = room.TransformPoint(hinge);
        window.SetPositionAndRotation(h + turn * (shutPos - h), turn * shutRot);
    }

    // buat ngitung suhu sama kelembapan, selesai kalo dua-duanya hijau
    void Update()
    {
        if (!level.IsNow("climate")) return;
        float dt = Time.deltaTime;
        Temperature = Mathf.MoveTowards(Temperature, Warm[Notch], 3.2f * dt);
        if (spray.Misting) Humidity = Mathf.Min(96f, Humidity + 6f * dt);
        else if (Humidity > HumidTo - 4f) Humidity -= 4f * dt;                    // the air dries by itself, so too much is never the end
        Show(); Talk();

        if (level.marker) level.marker.focus = Notch != 2 || HumidRight ? null : spray.Held && plantSpot ? plantSpot : bottleSpot;      // the window is right: now the bottle, then the plants
        steady = TempRight && HumidRight && !spray.Misting && !turning ? steady + dt : 0f;
        if (steady < 2.5f) return;                                                // time to see that both are green
        if (level.marker) level.marker.focus = null;
        level.TaskDone("climate", "Right_Climate", "Intro_Repot");
    }

    // ngomong kalo kedinginan, terlalu lembap, atau udah pas
    void Talk()
    {
        if (Notch == 3 && Temperature < TempFrom) { if (!saidCold) { saidCold = true; level.Wrong("Wrong_TooCold", null); } }
        else saidCold = false;
        if (Humidity > HumidTo + 4f) { if (!saidDamp) { saidDamp = true; level.Wrong("Wrong_TooDamp", null); } }
        else if (Humidity < HumidTo) saidDamp = false;
        if (!TempRight) saidTemp = false;                                         // going past the right temperature does not count
        if (!saidTemp && TempRight && Notch == 2 && !HumidRight) { saidTemp = true; NurseryVoice.Say("Climate_TempRight"); }
        if (!saidHumid && HumidRight && !spray.Misting && !TempRight && Notch != 2) { saidHumid = true; NurseryVoice.Say("Climate_HumidRight"); }
    }

    // buat update jarum sama angkanya
    void Show()
    {
        tempNeedle.localRotation = Quaternion.Euler(0f, 0f, -Angle(Temperature, TempMin, TempMax));
        humidNeedle.localRotation = Quaternion.Euler(0f, 0f, -Angle(Humidity, HumidMin, HumidMax));
        tempText.text = Mathf.RoundToInt(Temperature) + " C"; humidText.text = Mathf.RoundToInt(Humidity) + " %";
    }
    // 0 = straight up, to the right is more
    // buat ngubah angka jadi sudut jarum
    public static float Angle(float v, float min, float max) => Mathf.Lerp(-120f, 120f, Mathf.InverseLerp(min, max, v));
}
