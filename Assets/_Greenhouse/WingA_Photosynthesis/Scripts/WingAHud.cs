using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// The task at the top of the view, the same as Wing C's: "TASK  3 / 13" and what to do now.
// In a headset it is fixed to the view (moves with the head, never hidden by things in the room);
// on a laptop it is fixed to the screen. Only shown while the player is inside Wing A.
// Built by Chlorova > UI > 3. Match Wing C.
public class WingAHud : MonoBehaviour
{
    public Canvas canvas;
    public CanvasScaler scaler;
    public CanvasGroup taskGroup;
    public RectTransform taskBox;
    public TMP_Text taskText, taskCount;
    public QuizManager quizManager;
    public Bounds area;
    [TextArea] public string quizText = "{0} at the quiz board";
    public float earlySeconds = 3.5f;

    const float Distance = 1.5f, Wide = 3.2f, High = 793f, Drop = 0.2625f;
    Transform head, home;
    bool ready, inHeadset;
    float bump;
    string last, early;
    float earlyUntil;

    void Awake() { home = transform.parent; if (taskGroup) taskGroup.alpha = 0f; if (taskText) taskText.text = ""; }
    void Start() { if (TaskTracker.Instance) TaskTracker.Instance.DoneEarly += Early; }
    void OnDestroy() { if (TaskTracker.Instance) TaskTracker.Instance.DoneEarly -= Early; }

    // something from a later level was done first: remind the player what comes first (Wing C says it out loud)
    void Early(TaskTracker.Task now) { early = "First: " + now.label; earlyUntil = Time.time + earlySeconds; }

    void SetUp(bool headset)
    {
        ready = true; inHeadset = headset;
        canvas.renderMode = headset ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
        canvas.transform.SetParent(headset ? head : home, false);
        canvas.sortingOrder = 49;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
        if (!headset) return;
        foreach (var g in canvas.GetComponentsInChildren<Graphic>(true))
        {
            if (g is TMP_Text t) t.fontMaterial.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            else { g.material = new Material(g.material); g.material.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always); }
        }
    }

    string Current(out int number, out int total)
    {
        number = 0; total = 0;
        var tr = TaskTracker.Instance;
        if (!tr) return "";
        total = tr.tasks.Count;
        int done = tr.tasks.FindAll(x => x.done).Count;
        number = Mathf.Min(done + 1, total);
        var t = tr.CurrentTask;
        if (t == null) return "";
        if (early != null && Time.time < earlyUntil) return early;
        if (quizManager && quizManager.IsQuiz(t.id)) return string.Format(quizText, t.label);
        return WingAGuide.StepText != "" ? WingAGuide.StepText : t.label;      // tasks with steps say the step to do now
    }

    void LateUpdate()
    {
        if (!head) { var o = FindFirstObjectByType<XROrigin>(); if (!o || !o.Camera) return; head = o.Camera.transform; }
        bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
        if (!ready || headset != inHeadset) SetUp(headset);
        bool here = area.Contains(head.position);
        if (canvas.enabled != here) canvas.enabled = here;
        if (!here) return;

        string text = Current(out int n, out int total);
        if (text != last)
        {
            last = text; bump = 1f;
            if (text != "") { taskText.text = text; taskCount.text = n + " / " + total; }
        }
        float dt = Time.deltaTime;
        taskGroup.alpha = Mathf.MoveTowards(taskGroup.alpha, text == "" ? 0f : 1f, dt * 5f);
        bump = Mathf.MoveTowards(bump, 0f, dt * 2.2f);
        taskBox.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(bump * Mathf.PI));
        if (inHeadset) Hold();
    }

    void Hold()
    {
        var r = (RectTransform)canvas.transform;
        if (r.parent != head) r.SetParent(head, false);
        r.sizeDelta = new Vector2(1920f, High); r.localScale = Vector3.one * (Wide / 1920f);
        r.localPosition = new Vector3(0f, -Drop, Distance); r.localRotation = Quaternion.identity;
    }
}
