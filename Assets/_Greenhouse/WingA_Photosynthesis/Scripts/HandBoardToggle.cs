using UnityEngine;
using UnityEngine.InputSystem;

// The hand-held task board on the left controller.
// - Locked until the welcome task is done ("watch"), then a button takes it out / puts it away.
// - Taking it out slides it up from the controller, grows it and fades it in; putting it away does the reverse.
// - When every task is done (the quiz unlocks), it is put away and removed for good.
[RequireComponent(typeof(CanvasGroup))]
public class HandBoardToggle : MonoBehaviour
{
    [Header("When it can be used")]
    public string unlockAfterTask = "watch";   // leave empty to allow it from the start
    public bool removeWhenAllDone = true;

    [Header("Button")]
    public InputActionReference toggleAction;  // optional; if empty, uses the left controller's X or Menu button
    public bool holdToShow = false;            // true: only shows while the button is held

    [Header("Animation")]
    public float animTime = 0.25f;
    public Vector3 hiddenOffset = new Vector3(0f, -0.1f, -0.04f);   // where it slides from, relative to its shown spot
    public AudioSource sfx;
    public AudioClip takeOutClip, putAwayClip;

    CanvasGroup group;
    Vector3 shownPos, shownScale;
    InputAction action;
    bool unlocked, wantShown, removed;
    float t;   // 0 = put away, 1 = taken out

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        shownPos = transform.localPosition;
        shownScale = transform.localScale;
        Apply(0f);

        if (toggleAction != null && toggleAction.action != null) action = toggleAction.action;
        else
        {
            action = new InputAction("Hand Board", InputActionType.Button);
            action.AddBinding("<XRController>{LeftHand}/primaryButton");   // X on Quest
            action.AddBinding("<XRController>{LeftHand}/menuButton");      // Menu (≡) on Quest
        }
    }

    void OnEnable()  { action.Enable(); action.performed += OnPressed; action.canceled += OnReleased; }
    void OnDisable() { action.performed -= OnPressed; action.canceled -= OnReleased; }

    void Start()
    {
        var tracker = TaskTracker.Instance;
        unlocked = string.IsNullOrEmpty(unlockAfterTask) || (tracker && tracker.IsDone(unlockAfterTask));
        if (tracker) tracker.TaskCompleted += OnTaskCompleted;
    }

    void OnDestroy() { if (TaskTracker.Instance) TaskTracker.Instance.TaskCompleted -= OnTaskCompleted; }

    void OnTaskCompleted(string id)
    {
        if (id == unlockAfterTask) unlocked = true;
        if (removeWhenAllDone && TaskTracker.Instance.tasks.TrueForAll(x => x.done))
        {
            removed = true;
            SetShown(false);
        }
    }

    void OnPressed(InputAction.CallbackContext _)
    {
        if (!unlocked || removed) return;
        SetShown(holdToShow ? true : !wantShown);
    }

    void OnReleased(InputAction.CallbackContext _)
    {
        if (holdToShow && !removed) SetShown(false);
    }

    void SetShown(bool show)
    {
        if (show == wantShown) return;
        wantShown = show;
        var clip = show ? takeOutClip : putAwayClip;
        if (sfx && clip) sfx.PlayOneShot(clip);
    }

    void Update()
    {
        float target = wantShown ? 1f : 0f;
        if (Mathf.Approximately(t, target))
        {
            if (removed && t == 0f) gameObject.SetActive(false);   // gone for good after the last task
            return;
        }
        t = Mathf.MoveTowards(t, target, Time.deltaTime / Mathf.Max(0.01f, animTime));
        Apply(t);
    }

    void Apply(float k)
    {
        float e = k * k * (3f - 2f * k);   // smooth ease in/out
        transform.localPosition = Vector3.Lerp(shownPos + hiddenOffset, shownPos, e);
        transform.localScale = shownScale * Mathf.Lerp(0.3f, 1f, e);
        group.alpha = e;
    }
}
