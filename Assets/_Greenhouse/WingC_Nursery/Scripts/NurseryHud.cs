using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// The text on the screen. At the top the task: what to do now. At the bottom the story, between quotation marks: what is being told.
// On a laptop it is fixed to the screen. In a headset the same picture is fixed to the view: it moves with the head, fills most of what the player sees
// without reaching the blurry edge of the lenses, and is never hidden by things in the room.
// ini tulisan di layar: task di atas, cerita di bawah
public class NurseryHud : MonoBehaviour
{
    public NurserySteps steps;
    public Canvas canvas;
    public CanvasScaler scaler;
    public CanvasGroup taskGroup, storyGroup;
    public RectTransform taskBox;
    public TMP_Text taskText, taskCount, storyText;
    public Image storyPanel;
    public GameObject warning;
    public Color storyColor, wrongColor;

    // Temperature and humidity, right below the task while the player works on the air: the dials in the room are too far away to watch while spraying.
    // satu meteran: jarum sama angkanya
    [System.Serializable] public class Meter { public RectTransform pointer; public TMP_Text value; }
    public CanvasGroup airGroup;
    public Meter temperature, humidity;
    public Color goodColor, badColor;

    // player lagi di dalem wing C apa engga
    public bool Here { get; private set; }           // the player is inside this wing. The hub and the other wings get no texts, star or arrow from here
    public bool InHeadset { get; private set; }
    const float Side = 6.2f, Back = 13f, DoorIn = -10.4f, DoorOut = -11f;       // the wing starts in the doorway; a little further back to leave, so nothing blinks for someone standing in it
    const float Distance = 1.5f, Wide = 3.2f, High = 793f, Drop = 0.2625f;       // the task takes about 55% of the width of the view, like on a laptop screen, and both eyes still see all of it

    Transform head, room;
    Coroutine telling;
    float bump, blink;
    bool ready;

#if UNITY_EDITOR
    public static bool testHeadset;
#else
    const bool testHeadset = false;
#endif

    // tulisannya disembunyiin dulu
    void Awake() { room = transform.parent; taskGroup.alpha = storyGroup.alpha = airGroup.alpha = 0f; taskText.text = storyText.text = ""; }

    // di laptop nempel ke layar, di headset jadi child-nya kepala player
    void SetUp(bool headset)
    {
        ready = true; InHeadset = headset;
        canvas.renderMode = headset ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
        canvas.transform.SetParent(headset ? head : room, false);
        canvas.sortingOrder = 50;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
        if (!headset) return;
        foreach (var g in canvas.GetComponentsInChildren<Graphic>(true))
        {
            if (g is TMP_Text t) t.fontMaterial.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            else { g.material = new Material(g.material); g.material.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always); }
        }
    }

    // Did something too early: the task lights up again.
    // tulisan task kedip, buat ngingetin
    public void Remind() { bump = 1f; blink = 1f; }

    // buat nampilin cerita di bawah
    public void Tell(string text, bool wrong)
    {
        storyText.text = "\"" + text + "\""; warning.SetActive(wrong); storyPanel.color = wrong ? wrongColor : storyColor;
        Fade(1f);
    }
    // buat nyembunyiin cerita
    public void Quiet() { Fade(0f); }
    // mulai muncul atau ilang pelan-pelan
    void Fade(float to) { if (telling != null) StopCoroutine(telling); telling = StartCoroutine(FadeTo(to)); }
    // buat animasi muncul atau ilangnya
    IEnumerator FadeTo(float to) { while (storyGroup.alpha != to) { storyGroup.alpha = Mathf.MoveTowards(storyGroup.alpha, to, Time.unscaledDeltaTime * 6f); yield return null; } telling = null; }

    // buat ngecek player di wing C ga, terus update tulisan task
    void LateUpdate()
    {
        if (!head) { var o = FindFirstObjectByType<XROrigin>(); if (!o || !o.Camera) return; head = o.Camera.transform; }
        bool headset = testHeadset || UnityEngine.XR.XRSettings.isDeviceActive;
        if (!ready || headset != InHeadset) SetUp(headset);
        var p = room.InverseTransformPoint(head.position); bool was = Here;
        Here = Mathf.Abs(p.x) < Side && p.z < Back && p.z > (was ? DoorOut : DoorIn);
        if (Here && !was) taskGroup.alpha = 0f;            // comes in softly
        if (canvas.enabled != Here) canvas.enabled = Here;
        if (!Here) return;

        float dt = Time.deltaTime;
        if (taskText.text != steps.Text && steps.Text != "")
        {
            taskText.text = steps.Text; bump = 1f;
            int done = steps.level.tracker.DoneCount, all = steps.level.tracker.tasks.Count; taskCount.text = Mathf.Min(done + 1, all) + " / " + all;
        }
        taskGroup.alpha = Mathf.MoveTowards(taskGroup.alpha, steps.Text == "" ? 0f : 1f, dt * 5f);
        bump = Mathf.MoveTowards(bump, 0f, dt * 2.2f); blink = Mathf.MoveTowards(blink, 0f, dt);
        taskBox.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(bump * Mathf.PI) + (blink > 0f ? 0.025f * Mathf.Abs(Mathf.Sin(blink * Mathf.PI * 3f)) : 0f));
        Air(dt);
        if (InHeadset) Hold();
    }

    // Every frame, because Unity puts back an older place and size when a canvas stops being a screen canvas.
    // biar tulisannya tetep di depan mata pas pake headset
    void Hold()
    {
        var r = (RectTransform)canvas.transform;
        if (r.parent != head) r.SetParent(head, false);
        r.sizeDelta = new Vector2(1920f, High); r.localScale = Vector3.one * (Wide / 1920f);
        r.localPosition = new Vector3(0f, -Drop, Distance); r.localRotation = Quaternion.identity;
    }
    // buat nampilin suhu sama kelembapan pas task udara
    void Air(float dt)
    {
        var air = steps.TaskId == "climate" ? steps.Air : null;
        airGroup.alpha = Mathf.MoveTowards(airGroup.alpha, air ? 1f : 0f, dt * 4f);
        if (!air) return;
        Set(temperature, air.Temperature, NurseryClimate.TempMin, NurseryClimate.TempMax, NurseryClimate.TempFrom, NurseryClimate.TempTo, " C", "Too cold", "Too hot");
        Set(humidity, air.Humidity, NurseryClimate.HumidMin, NurseryClimate.HumidMax, NurseryClimate.HumidFrom, NurseryClimate.HumidTo, " %", "Too dry", "Too damp");
    }
    // buat ngisi satu meteran: jarum, angka, warna
    void Set(Meter m, float v, float min, float max, float from, float to, string unit, string low, string high)
    {
        bool good = v >= from && v <= to; float x = Mathf.InverseLerp(min, max, v);
        m.pointer.anchorMin = m.pointer.anchorMax = new Vector2(x, 0.5f); m.pointer.anchoredPosition = Vector2.zero;
        string s = Mathf.RoundToInt(v) + unit + "  " + (good ? "Good" : v < from ? low : high);
        if (m.value.text != s) m.value.text = s;
        m.value.color = good ? goodColor : badColor;
    }
}
