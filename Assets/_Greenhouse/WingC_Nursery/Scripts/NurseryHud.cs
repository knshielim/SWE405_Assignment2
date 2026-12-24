using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// The text on the screen. At the top the task: what to do now. At the bottom the story, between quotation marks: what is being told.
// On a laptop it is fixed to the screen. In a headset nothing can be fixed to the screen, so there the same picture floats in front of the player,
// follows the head calmly, and is never hidden by things in the room.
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
    [System.Serializable] public class Meter { public RectTransform pointer; public TMP_Text value; }
    public CanvasGroup airGroup;
    public Meter temperature, humidity;
    public Color goodColor, badColor;

    public bool Here { get; private set; }           // other wings have their own texts
    public bool InHeadset { get; private set; }
    static readonly Bounds Room = new Bounds(new Vector3(0f, 2f, 0f), new Vector3(15f, 9f, 26f));      // the wing and its doorstep
    const float Distance = 1.5f, Wide = 1.25f;

    Transform head;
    Coroutine telling;
    float yaw, pitch, bump, blink;
    bool placed, following, ready;

#if UNITY_EDITOR
    public static bool testHeadset;
#else
    const bool testHeadset = false;
#endif

    void Awake() { taskGroup.alpha = storyGroup.alpha = airGroup.alpha = 0f; taskText.text = storyText.text = ""; }

    void SetUp(bool headset)
    {
        ready = true; InHeadset = headset; placed = false;
        canvas.renderMode = headset ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
        if (!headset) return;
        var r = (RectTransform)canvas.transform; r.sizeDelta = new Vector2(1920f, 1080f); r.localScale = Vector3.one * (Wide / 1920f);
        foreach (var g in canvas.GetComponentsInChildren<Graphic>(true))
        {
            if (g is TMP_Text t) t.fontMaterial.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            else { g.material = new Material(g.material); g.material.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always); }
        }
    }

    // Did something too early: the task lights up again.
    public void Remind() { bump = 1f; blink = 1f; }

    public void Tell(string text, bool wrong)
    {
        storyText.text = "\"" + text + "\""; warning.SetActive(wrong); storyPanel.color = wrong ? wrongColor : storyColor;
        Fade(1f);
    }
    public void Quiet() { Fade(0f); }
    void Fade(float to) { if (telling != null) StopCoroutine(telling); telling = StartCoroutine(FadeTo(to)); }
    IEnumerator FadeTo(float to) { while (storyGroup.alpha != to) { storyGroup.alpha = Mathf.MoveTowards(storyGroup.alpha, to, Time.unscaledDeltaTime * 6f); yield return null; } telling = null; }

    void LateUpdate()
    {
        if (!head) { var o = FindFirstObjectByType<XROrigin>(); if (!o || !o.Camera) return; head = o.Camera.transform; }
        bool headset = testHeadset || UnityEngine.XR.XRSettings.isDeviceActive;
        if (!ready || headset != InHeadset) SetUp(headset);
        Here = NurseryEntrance.HasHub || Room.Contains(transform.parent.InverseTransformPoint(head.position));
        if (canvas.enabled != Here) { canvas.enabled = Here; placed = false; }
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
        if (InHeadset) Follow(dt);
    }
    void Air(float dt)
    {
        var air = steps.TaskId == "climate" ? steps.Air : null;
        airGroup.alpha = Mathf.MoveTowards(airGroup.alpha, air ? 1f : 0f, dt * 4f);
        if (!air) return;
        Set(temperature, air.Temperature, NurseryClimate.TempMin, NurseryClimate.TempMax, NurseryClimate.TempFrom, NurseryClimate.TempTo, " C", "Too cold", "Too hot");
        Set(humidity, air.Humidity, NurseryClimate.HumidMin, NurseryClimate.HumidMax, NurseryClimate.HumidFrom, NurseryClimate.HumidTo, " %", "Too dry", "Too damp");
    }
    void Set(Meter m, float v, float min, float max, float from, float to, string unit, string low, string high)
    {
        bool good = v >= from && v <= to; float x = Mathf.InverseLerp(min, max, v);
        m.pointer.anchorMin = m.pointer.anchorMax = new Vector2(x, 0.5f); m.pointer.anchoredPosition = Vector2.zero;
        string s = Mathf.RoundToInt(v) + unit + "  " + (good ? "Good" : v < from ? low : high);
        if (m.value.text != s) m.value.text = s;
        m.value.color = good ? goodColor : badColor;
    }

    // It waits until the player has clearly turned, then slides back in front.
    void Follow(float dt)
    {
        float headYaw = head.eulerAngles.y, headPitch = Mathf.Clamp(-Mathf.DeltaAngle(0f, head.eulerAngles.x), -50f, 35f);
        if (Mathf.Abs(head.forward.y) > 0.98f) headYaw = yaw;                                       // straight up or down has no clear direction
        if (!placed) { yaw = headYaw; pitch = headPitch; placed = true; }
        float turned = Mathf.Max(Mathf.Abs(Mathf.DeltaAngle(yaw, headYaw)), Mathf.Abs(pitch - headPitch));
        if (turned > 9f) following = true; else if (turned < 1.5f) following = false;
        float soft = 1f - Mathf.Exp(-6f * dt);
        if (following) { yaw = Mathf.LerpAngle(yaw, headYaw, soft); pitch = Mathf.Lerp(pitch, headPitch, soft); }
        var look = Quaternion.Euler(-pitch, yaw, 0f);
        canvas.transform.SetPositionAndRotation(head.position + look * Vector3.forward * Distance, look);
    }
}
