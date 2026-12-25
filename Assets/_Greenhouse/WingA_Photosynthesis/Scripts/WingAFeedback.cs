using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// The same touch feedback as the other wings, for every Wing A object the player can use:
//  - it glows softly while a hand or ray points at it, with a small buzz,
//  - picking or pressing it gives a slightly stronger buzz,
//  - right and wrong quiz answers give a success or a fail buzz.
// Objects are found at start (everything under the Wing A roots), so nothing has to be added to them.
public class WingAFeedback : MonoBehaviour
{
    public string[] roots = { "WingA", "WingA_Props", "WingA_Interactions", "Quiz_Canvas" };
    public Color glow = new Color(1f, 0.86f, 0.45f);
    [Range(0f, 1f)] public float glowAmount = 0.35f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Color_ = Shader.PropertyToID("_Color");
    readonly Dictionary<XRBaseInteractable, Renderer[]> parts = new Dictionary<XRBaseInteractable, Renderer[]>();
    MaterialPropertyBlock block, empty;

    void Start()
    {
        block = new MaterialPropertyBlock(); empty = new MaterialPropertyBlock();
        int n = 0;
        foreach (var name in roots)
        {
            var root = GameObject.Find(name);
            if (!root) continue;
            foreach (var x in root.GetComponentsInChildren<XRBaseInteractable>(true))
            {
                if (parts.ContainsKey(x)) continue;
                var rs = System.Array.FindAll(x.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer || r is SkinnedMeshRenderer);
                parts[x] = rs;
                x.firstHoverEntered.AddListener(On);
                x.lastHoverExited.AddListener(Off);
                x.selectEntered.AddListener(Picked);
                n++;
            }
        }
        Debug.Log("[WingA] Touch feedback on " + n + " objects.");
    }

    void On(HoverEnterEventArgs a)
    {
        if (a.interactorObject is XRSocketInteractor) return;
        Tint(a.interactableObject as XRBaseInteractable, true);
        Buzz(a.interactorObject, 0.25f, 0.05f);
    }
    void Off(HoverExitEventArgs a) { Tint(a.interactableObject as XRBaseInteractable, false); }
    void Picked(SelectEnterEventArgs a) { if (!(a.interactorObject is XRSocketInteractor)) Buzz(a.interactorObject, 0.45f, 0.08f); }

    // brighten every material of the object a little towards a warm glow (works without emission on the material)
    void Tint(XRBaseInteractable x, bool on)
    {
        if (!x || !parts.TryGetValue(x, out var rs)) return;
        foreach (var r in rs)
        {
            if (!r) continue;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m) continue;
                if (!on) { r.SetPropertyBlock(empty, i); continue; }
                int id = m.HasProperty(BaseColor) ? BaseColor : m.HasProperty(Color_) ? Color_ : -1;
                if (id < 0) continue;
                var c = m.GetColor(id);
                var lit = Color.Lerp(c, glow, glowAmount); lit.a = c.a;
                block.Clear(); block.SetColor(id, lit * 1.15f);
                r.SetPropertyBlock(block, i);
            }
        }
    }

    static void Buzz(IXRInteractor who, float amplitude, float duration)
    {
        if (who is XRBaseInputInteractor input) input.SendHapticImpulse(amplitude, duration);
    }

    // both controllers, for feedback that isn't tied to one hand (quiz answers, a filter clicking in)
    static readonly List<InputDevice> devices = new List<InputDevice>();
    public static void Buzz(float amplitude, float duration)
    {
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, devices);
        foreach (var d in devices)
            if (d.TryGetHapticCapabilities(out var c) && c.supportsImpulse) d.SendHapticImpulse(0, amplitude, duration);
    }
    public static void Right() => Buzz(0.6f, 0.15f);
    public static void Wrong() => Buzz(0.9f, 0.3f);
}
