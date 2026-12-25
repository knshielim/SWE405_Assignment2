using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A pale plant from the dark bottom shelf of the plant rack.
// On a sunny place (RackLight) it turns green and stands up again, because light lets the leaves make chlorophyll.
// If it is dropped, it goes back to where it started.
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class RackPlant : MonoBehaviour
{
    public Transform leaves;                                   // the plant model in the pot
    public Color pale = new Color(2.1f, 1.45f, 1.5f, 1f);      // multiplies the leaf colour: green becomes yellowish
    public Color healthy = Color.white;                        // the leaf colour once it has had light
    public float paleSize = 0.8f, droop = 14f;                 // small and hanging while it has no light
    public float secondsToGreen = 3f;
    public float returnAfter = 4f;

    [HideInInspector] public bool inLight;
    public bool IsGreen => green >= 1f;
    public event System.Action<RackPlant> TurnedGreen;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    Renderer[] rends;
    MaterialPropertyBlock block;
    Vector3 size, homePos;
    Quaternion pose, homeRot;
    XRGrabInteractable grab;
    Rigidbody body;
    float green, awaySince = -1f;
    bool ready;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Rigidbody>();
        homePos = transform.position; homeRot = transform.rotation;
        Prepare();
        Show(0f);
    }

    void Prepare()
    {
        if (ready || !leaves) return;
        ready = true;
        rends = leaves.GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        size = leaves.localScale; pose = leaves.localRotation;
    }

    void Update()
    {
        if (inLight && green < 1f)
        {
            green = Mathf.Min(1f, green + Time.deltaTime / secondsToGreen);
            Show(green);
            if (green >= 1f) TurnedGreen?.Invoke(this);
        }

        // dropped somewhere: back to the shelf
        bool away = !grab.isSelected && (transform.position - homePos).magnitude > 0.3f;
        if (!away) { awaySince = -1f; return; }
        if (awaySince < 0f) awaySince = Time.time;
        if (Time.time - awaySince < returnAfter) return;
        body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(homePos, homeRot);
        awaySince = -1f;
    }

    void Show(float g)
    {
        if (!ready) return;
        g = Mathf.SmoothStep(0f, 1f, g);
        leaves.localScale = size * Mathf.Lerp(paleSize, 1f, g);
        leaves.localRotation = pose * Quaternion.Euler(Mathf.Lerp(droop, 0f, g), 0f, 0f);
        block.SetColor(BaseColor, Color.Lerp(pale, healthy, g));
        foreach (var r in rends) r.SetPropertyBlock(block);
    }

    // for pictures in the editor
    void PreviewPale() { Prepare(); Show(0f); }
    void PreviewGreen() { Prepare(); Show(1f); }
}
