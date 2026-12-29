using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// The text on the screen, the same as Wing C's NurseryHud. At the top the task: what to do now.
// At the bottom the story, between quotation marks: what is being told.
// On a laptop it is fixed to the screen. In a headset the same picture is fixed to the view and moves with the head.
public class BloomHud : MonoBehaviour
{
    public BloomSteps steps;
    public Canvas canvas;
    public CanvasScaler scaler;
    public CanvasGroup taskGroup, storyGroup;
    public RectTransform taskBox;
    public TMP_Text taskText, taskCount, storyText;
    public Image storyPanel;
    public GameObject warning;
    public Color storyColor, wrongColor;

    public bool Here { get; private set; }               // other wings have their own texts

    // The wing, measured from the doorway, with the same limits as Wing C: in the hub there are no texts, star or arrow.
    // A little further back to leave, so nothing blinks for someone standing in the doorway.
    const float Side = 6.2f, Back = 23.5f, DoorIn = -0.4f, DoorOut = -1f;
    const float Distance = 1.5f, Wide = 3.2f, High = 793f, Drop = 0.2625f;

    Transform head, home;
    Coroutine telling;
    float bump, blink;
    bool ready, inHeadset;

    void Awake()
    {
        home = transform.parent;
        taskGroup.alpha = storyGroup.alpha = 0f;
        taskText.text = storyText.text = "";
    }

    void SetUp(bool headset)
    {
        ready = true;
        inHeadset = headset;
        canvas.renderMode = headset ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
        canvas.transform.SetParent(headset ? head : home, false);
        canvas.sortingOrder = 50;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        if (!headset) return;
        // Never hidden by things in the room
        foreach (var g in canvas.GetComponentsInChildren<Graphic>(true))
        {
            if (g is TMP_Text t) { t.fontMaterial.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always); continue; }
            g.material = new Material(g.material);
            g.material.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
        }
    }

    // The player did something too early: the task lights up again.
    public void Remind() { bump = 1f; blink = 1f; }

    public void Tell(string text, bool wrong)
    {
        storyText.text = "\"" + text + "\"";
        warning.SetActive(wrong);
        storyPanel.color = wrong ? wrongColor : storyColor;
        FadeTo(1f);
    }

    public void Quiet() { FadeTo(0f); }

    void FadeTo(float to)
    {
        if (telling != null) StopCoroutine(telling);
        telling = StartCoroutine(Fade(to));
    }

    IEnumerator Fade(float to)
    {
        while (storyGroup.alpha != to) { storyGroup.alpha = Mathf.MoveTowards(storyGroup.alpha, to, Time.unscaledDeltaTime * 6f); yield return null; }
        telling = null;
    }

    void LateUpdate()
    {
        if (!head)
        {
            var origin = FindFirstObjectByType<XROrigin>();
            if (!origin || !origin.Camera) return;
            head = origin.Camera.transform;
        }
        bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
        if (!ready || headset != inHeadset) SetUp(headset);
        var p = steps.doorway.InverseTransformPoint(head.position);
        bool was = Here;
        Here = Mathf.Abs(p.x) < Side && p.z < Back && p.z > (was ? DoorOut : DoorIn);
        if (Here && !was) taskGroup.alpha = 0f;          // comes in softly
        if (canvas.enabled != Here) canvas.enabled = Here;
        if (!Here) return;

        float dt = Time.deltaTime;
        if (taskText.text != steps.Text && steps.Text != "")
        {
            taskText.text = steps.Text;
            bump = 1f;
            int done = steps.tracker.DoneCount, all = steps.tracker.tasks.Count;
            taskCount.text = Mathf.Min(done + 1, all) + " / " + all;
        }
        taskGroup.alpha = Mathf.MoveTowards(taskGroup.alpha, steps.Text == "" ? 0f : 1f, dt * 5f);
        bump = Mathf.MoveTowards(bump, 0f, dt * 2.2f);
        blink = Mathf.MoveTowards(blink, 0f, dt);
        float pulse = blink > 0f ? 0.025f * Mathf.Abs(Mathf.Sin(blink * Mathf.PI * 3f)) : 0f;
        taskBox.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(bump * Mathf.PI) + pulse);
        if (inHeadset) Hold();
    }

    // Every frame, because Unity puts back an older place and size when a canvas stops being a screen canvas.
    void Hold()
    {
        var r = (RectTransform)canvas.transform;
        if (r.parent != head) r.SetParent(head, false);
        r.sizeDelta = new Vector2(1920f, High);
        r.localScale = Vector3.one * (Wide / 1920f);
        r.localPosition = new Vector3(0f, -Drop, Distance);
        r.localRotation = Quaternion.identity;
    }
}
