using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player sit on a stool.
// Point at the stool and pull the trigger (XR Simple Interactable > Select Entered > Seat.ToggleSit):
// the view moves onto the seat at sitting eye height, facing the Seat Point's forward (the table).
// Press B / Y (or select the stool again) to stand up next to it.
public class Seat : MonoBehaviour
{
    public Transform seatPoint;               // empty on top of the seat; its blue Z arrow faces the table
    public Transform standPoint;              // optional: where you stand up to (default: 0.5 m behind the seat)
    public float eyeHeightAboveSeat = 0.75f;  // seated eye height above the seat surface
    public Behaviour[] disableWhileSeated;    // e.g. the teleport / move / turn providers
    public InputActionReference standAction;  // optional; if empty uses B / Y on either controller
    public AudioSource sitSound;              // optional: a small creak

    static Seat current;
    XROrigin origin;
    InputAction action;
    float savedOriginY;
    bool seated;

    void Awake()
    {
        if (standAction != null && standAction.action != null) action = standAction.action;
        else
        {
            action = new InputAction("Stand Up", InputActionType.Button);
            action.AddBinding("<XRController>{RightHand}/secondaryButton");   // B
            action.AddBinding("<XRController>{LeftHand}/secondaryButton");    // Y
        }
    }

    void OnEnable()  { action.Enable(); action.performed += OnStandPressed; }
    void OnDisable() { action.performed -= OnStandPressed; }

    void OnStandPressed(InputAction.CallbackContext _) { if (seated) Stand(); }

    public void ToggleSit() { if (seated) Stand(); else Sit(); }

    public void Sit()
    {
        if (seated || !seatPoint) return;
        if (current && current != this) current.Stand();

        origin = FindFirstObjectByType<XROrigin>();
        if (!origin || !origin.Camera) return;
        savedOriginY = origin.transform.position.y;

        // Turn to face the way the seat faces
        var cam = origin.Camera.transform;
        Vector3 camF = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
        Vector3 seatF = Vector3.ProjectOnPlane(seatPoint.forward, Vector3.up);
        origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(camF, seatF, Vector3.up));

        // Put the eyes above the seat
        origin.MoveCameraToWorldLocation(seatPoint.position + Vector3.up * eyeHeightAboveSeat);

        foreach (var b in disableWhileSeated) if (b) b.enabled = false;
        if (sitSound) sitSound.Play();
        seated = true;
        current = this;
    }

    public void Stand()
    {
        if (!seated || !origin) return;

        // Back to normal floor height, then step beside the stool
        var p = origin.transform.position; p.y = savedOriginY; origin.transform.position = p;
        var cam = origin.Camera.transform;
        Vector3 target = standPoint ? standPoint.position : seatPoint.position - seatPoint.forward * 0.5f;
        origin.MoveCameraToWorldLocation(new Vector3(target.x, cam.position.y, target.z));

        foreach (var b in disableWhileSeated) if (b) b.enabled = true;
        seated = false;
        if (current == this) current = null;
    }
}
