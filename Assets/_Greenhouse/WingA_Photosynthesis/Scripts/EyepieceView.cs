using UnityEngine;

// Put on the microscope view canvas (MicroscopeView_Canvas).
// The magnified view stays hidden until the player:
//  - leans in close and looks at the eyepiece, or
//  - points at the eyepiece and pulls the trigger (XR Simple Interactable > Select Entered > EyepieceView.Toggle).
// It then fades in right in front of the eyes, like looking down a real microscope.
[RequireComponent(typeof(CanvasGroup))]
public class EyepieceView : MonoBehaviour
{
    [Header("Looking into the eyepiece")]
    public Transform eyepiece;                    // the top of the microscope
    public float lookDistance = 0.4f;             // how close the head must be (metres)
    [Range(5f, 60f)] public float lookAngle = 35f;// how directly they must look at it

    [Header("Clicking the eyepiece")]
    public float clickShowSeconds = 8f;           // how long it stays open after a click

    [Header("Display")]
    public bool followHead = true;                // float in front of the eyes while shown
    public float distanceFromEyes = 0.45f;
    public float viewSize = 0.5f;                 // width of the round view (ViewMask) in metres
    public RectTransform circle;                  // the ViewMask; found automatically if left empty
    public float fadeSpeed = 6f;
    public AudioSource sfx;
    public AudioClip openClip;                    // optional: a soft click / lens sound

    CanvasGroup group;
    Transform head;
    float clickUntil;
    bool wasShown;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    public void Show() { clickUntil = Time.time + clickShowSeconds; }
    public void Hide() { clickUntil = 0f; }
    public void Toggle() { if (Time.time < clickUntil) Hide(); else Show(); }

    void LateUpdate()
    {
        if (!head && Camera.main) head = Camera.main.transform;

        bool looking = false;
        if (head && eyepiece)
        {
            Vector3 toEyepiece = eyepiece.position - head.position;
            looking = toEyepiece.magnitude <= lookDistance &&
                      Vector3.Angle(head.forward, toEyepiece) <= lookAngle;
        }

        bool show = looking || Time.time < clickUntil;
        if (show && !wasShown && sfx && openClip) sfx.PlayOneShot(openClip);
        wasShown = show;

        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * Time.deltaTime);

        if (followHead && head && group.alpha > 0f)
        {
            transform.position = head.position + head.forward * distanceFromEyes;
            transform.rotation = Quaternion.LookRotation(head.forward, head.up);
            SetWorldSize();
        }
    }

    // Makes the view the same real size whatever the parents' scale
    void SetWorldSize()
    {
        if (!circle)
        {
            var mask = GetComponentInChildren<UnityEngine.UI.RectMask2D>(true);
            circle = mask ? mask.rectTransform : transform as RectTransform;
        }
        // Size the circle, taking any scale between it and this canvas into account
        float widthUnits = circle ? Mathf.Max(1f, circle.rect.width) : 300f;
        if (circle && circle != transform)
        {
            Vector3 inner = circle.lossyScale, outer = transform.lossyScale;
            if (outer.x > 0f) widthUnits *= inner.x / outer.x;
        }
        float wanted = viewSize / widthUnits;                       // world scale we want
        Vector3 parent = transform.parent ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(wanted / parent.x, wanted / parent.y, wanted / parent.z);
    }

    void OnDrawGizmosSelected()
    {
        if (!eyepiece) return;
        Gizmos.color = new Color(0.4f, 0.9f, 0.4f, 0.5f);
        Gizmos.DrawWireSphere(eyepiece.position, lookDistance);
    }
}
