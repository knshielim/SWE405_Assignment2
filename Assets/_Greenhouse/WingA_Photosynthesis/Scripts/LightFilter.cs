using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// A coloured filter disc for the lamp in the pondweed experiment. Chlorophyll absorbs red and blue light well and
// reflects most green light, so the pondweed gives far fewer bubbles under a green filter.
// If the disc is dropped and left lying away from the table, it floats back to its place.
public class LightFilter : MonoBehaviour
{
    public string colourName = "Red";
    public Color lightColour = new Color(1f, 0.25f, 0.2f);
    [Range(0f, 1.2f)] public float photosynthesisFactor = 0.85f;   // compared with white light
    public float returnAfter = 4f, farAway = 1.2f;

    Vector3 homePos; Quaternion homeRot;
    float awaySince = -1f;
    XRGrabInteractable grab;
    Rigidbody body;

    void Awake()
    {
        homePos = transform.position; homeRot = transform.rotation;
        grab = GetComponent<XRGrabInteractable>(); body = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (grab && grab.isSelected) { awaySince = -1f; return; }
        bool away = (transform.position - homePos).magnitude > farAway || transform.position.y < homePos.y - 0.25f;
        if (!away) { awaySince = -1f; return; }
        if (awaySince < 0f) awaySince = Time.time;
        if (Time.time - awaySince < returnAfter) return;
        if (body) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        transform.SetPositionAndRotation(homePos, homeRot);
        awaySince = -1f;
    }
}
