using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using InputAction = UnityEngine.InputSystem.InputAction;
using InputActionType = UnityEngine.InputSystem.InputActionType;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

// Only in a headset. The right stick turns smoothly instead of in jumps of 45 degrees, and a player who sits still looks at the room
// from the height of someone who stands, so tables, drawers and signs are where they should be. The index finger (trigger) takes and presses everything;
// the middle finger (grip) still works too. While the stick moves or turns the player the view narrows, against motion sickness. The shared player is not changed in the scene.
// ini khusus headset, biar player nyaman
public class NurseryComfort : MonoBehaviour
{
    // tinggi mata sama kecepatan muter, bisa diganti di Inspector
    public float eyeHeight = 1.6f, turnSpeed = 75f;
    [Range(0f, 1f)] public float walkView = 0.5f;          // how much of the view stays open while moving: smaller is narrower, 1 is no effect

    const float Settle = 0.7f, Still = 0.04f, Ease = 0.4f;
    XROrigin origin;
    Transform rise;                          // the part of the player that carries the head and the hands
    float baseY, lastY, added, speed;
    float highest, from, to, since;          // real height of the eyes: the highest one that was held for a moment
    bool worn, ready;
    readonly List<InputAction> buttons = new List<InputAction>();
    readonly List<(XRInputButtonReader reader, XRInputButtonReader.InputSourceMode mode)> changed = new List<(XRInputButtonReader, XRInputButtonReader.InputSourceMode)>();

    // buat nyari player dulu, terus ngatur tingginya tiap frame
    void LateUpdate()
    {
        if (!XRSettings.isDeviceActive) return;
        if (!origin)
        {
            origin = FindFirstObjectByType<XROrigin>(); if (!origin || !origin.Camera || !origin.CameraFloorOffsetObject) { origin = null; return; }
            rise = origin.CameraFloorOffsetObject.transform; baseY = lastY = rise.localPosition.y;
        }
        if (!ready) { ready = true; SmoothTurn(); NarrowView(); IndexFinger(); NurseryDrawer.LetPlayerLean(transform.parent, origin.GetComponentInChildren<CharacterController>()); }
        Height();
    }

    // biar player muternya halus, ga patah-patah 45 derajat
    void SmoothTurn()
    {
        foreach (var c in origin.GetComponentsInChildren<ControllerInputActionManager>(true)) c.smoothTurnEnabled = true;
        foreach (var t in origin.GetComponentsInChildren<ContinuousTurnProvider>(true)) t.turnSpeed = turnSpeed;
    }

    // The player already has a vignette that follows the sticks; the standard opening of 0.7 is hard to notice.
    // pinggir layar digelapin pas jalan, biar ga pusing
    void NarrowView()
    {
        foreach (var v in origin.GetComponentsInChildren<TunnelingVignetteController>(true))
        {
            var p = v.defaultParameters; p.apertureSize = walkView; p.featheringEffect = 0.25f; p.easeInTime = 0.3f; p.easeOutTime = 0.4f;
        }
    }

    // Take and press with the trigger, like the buttons of the quiz. The input settings of the project are shared with the other wings, so they stay as they are.
    // biar bisa ngambil barang pake trigger, grip juga tetep bisa
    void IndexFinger()
    {
        foreach (var hand in origin.GetComponentsInChildren<NearFarInteractor>(true))
        {
            if (hand.handedness == InteractorHandedness.None) continue;
            string side = "<XRController>{" + (hand.handedness == InteractorHandedness.Left ? "LeftHand" : "RightHand") + "}/";
            var press = new InputAction("Take", InputActionType.Button); UnityEngine.InputSystem.InputActionSetupExtensions.AddBinding(press, side + "{TriggerButton}"); UnityEngine.InputSystem.InputActionSetupExtensions.AddBinding(press, side + "{GripButton}"); press.Enable(); buttons.Add(press);
            var input = hand.selectInput; changed.Add((input, input.inputSourceMode));
            input.inputActionPerformed = press; input.inputActionValue = press; input.inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction;
        }
        foreach (var t in origin.GetComponentsInChildren<TMP_Text>(true)) if (t.text == "UI Press") t.text = "Grab";       // the name next to the trigger
    }

    // player yang duduk tetep liat setinggi orang berdiri
    void Height()
    {
        if (!Mathf.Approximately(rise.localPosition.y, lastY)) { baseY = rise.localPosition.y; added = 0f; }      // the headset was recentred
        // put on again, perhaps by someone else: measure again
        bool on = !InputDevices.GetDeviceAtXRNode(XRNode.Head).TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool present) || present;
        if (on && !worn) highest = 0f;
        worn = on;

        float real = baseY + origin.Camera.transform.localPosition.y;
        if (Time.time - since > Settle && to - from < Still) { if (worn && real > 0.5f) highest = Mathf.Max(highest, real); }
        from = Mathf.Min(from, real); to = Mathf.Max(to, real);
        if (to - from >= Still) { from = to = real; since = Time.time; }

        // Bending down keeps working, because only the highest position counts. Standing up takes the extra height away again.
        float want = highest > 0f ? Mathf.Clamp(eyeHeight - highest, 0f, 1f) : added;
        added = Mathf.SmoothDamp(added, want, ref speed, Ease); if (Mathf.Abs(added - want) < 0.002f) added = want;
        var p = rise.localPosition; p.y = lastY = baseY + added; rise.localPosition = p;
    }

    // buat balikin setting tombol ke semula
    void OnDestroy()
    {
        foreach (var (reader, mode) in changed) reader.inputSourceMode = mode;
        foreach (var b in buttons) { b.Disable(); b.Dispose(); }
    }
    // buat balikin tinggi player ke semula
    void OnDisable() { if (rise && added != 0f) { var p = rise.localPosition; p.y = baseY; rise.localPosition = p; added = 0f; } }
}
