using System;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// ini buat video before after lighting wing C
[DisallowMultipleComponent]
public sealed class WingCLightingComparison : MonoBehaviour, ITimeControl, IPropertyPreview
{
    // satu kaca lampu yang bisa dimatiin
    [Serializable]
    public struct Lens
    {
        public Renderer renderer;
        public int materialSlot;
    }

    [SerializeField] private Light[] localLights = Array.Empty<Light>();
    [SerializeField] private Lens[] lenses = Array.Empty<Lens>();
    [SerializeField] private Renderer pendantLightFace;
    [SerializeField] private GameObject overlay;
    [SerializeField] private TMP_Text areaLabel;
    [SerializeField] private TMP_Text stateLabel;
    [SerializeField] private string[] areas = Array.Empty<string>();
    [SerializeField] private float secondsPerState = 4f;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    // buat nyimpen kondisi lampu yang asli, biar bisa dibalikin
    private sealed class Session
    {
        public (Light light, bool enabled)[] lights;
        public (Lens lens, MaterialPropertyBlock original, MaterialPropertyBlock off)[] lenses;
        public Renderer pendant;
        public bool pendantEnabled;
    }

    // Unity serializes private fields across Script Reload. Preview snapshots are transient.
    [NonSerialized] private Session session;
    [NonSerialized] private int currentPhase = -1;

    public Light[] LocalLights => localLights;
    public Renderer PendantLightFace => pendantLightFace;
    public GameObject Overlay => overlay;
    public TMP_Text AreaLabel => areaLabel;
    public TMP_Text StateLabel => stateLabel;

    // buat ngisi semua settingannya dari script
    public void Configure(Light[] lights, Lens[] lensSlots, Renderer pendantFace, GameObject panel,
        TMP_Text area, TMP_Text state, string[] areaNames, float seconds)
    {
        localLights = lights;
        lenses = lensSlots;
        pendantLightFace = pendantFace;
        overlay = panel;
        areaLabel = area;
        stateLabel = state;
        areas = areaNames;
        secondsPerState = seconds;
    }

    // buat nyatet kondisi lampu sebelum diubah
    public void OnControlTimeStart()
    {
        if (session != null) return;
        var captured = new Session
        {
            lights = new (Light, bool)[localLights.Length],
            lenses = new (Lens, MaterialPropertyBlock, MaterialPropertyBlock)[lenses.Length],
            pendant = pendantLightFace,
            pendantEnabled = pendantLightFace && pendantLightFace.enabled
        };
        for (int i = 0; i < localLights.Length; i++)
        {
            var light = localLights[i];
            captured.lights[i] = (light, light && light.enabled);
        }
        for (int i = 0; i < lenses.Length; i++)
        {
            var lens = lenses[i];
            var original = new MaterialPropertyBlock();
            var off = new MaterialPropertyBlock();
            if (lens.renderer)
            {
                lens.renderer.GetPropertyBlock(original, lens.materialSlot);
                lens.renderer.GetPropertyBlock(off, lens.materialSlot);
            }
            off.SetColor(EmissionColor, Color.black);
            captured.lenses[i] = (lens, original, off);
        }
        session = captured;
        currentPhase = -1;
    }

    // buat nentuin lagi di area mana, before atau after, dari waktunya
    public void SetTime(double time)
    {
        if (areas.Length == 0 || secondsPerState <= 0) return;
        var step = Mathf.Clamp(Mathf.FloorToInt((float)(time / secondsPerState)), 0, areas.Length * 2 - 1);
        ShowPhase(step / 2, step % 2 == 0);
    }

    // buat nampilin satu area, before atau after, sama tulisannya
    public void ShowPhase(int area, bool before)
    {
        if (area < 0 || area >= areas.Length) return;
        OnControlTimeStart();
        int phase = area * 2 + (before ? 0 : 1);
        if (phase == currentPhase) return;
        ApplyCapturedState(before);
        if (overlay) overlay.SetActive(true);
        if (areaLabel) areaLabel.text = areas[area];
        if (stateLabel)
        {
            stateLabel.text = before ? "BEFORE LIGHTING" : "AFTER LIGHTING";
            stateLabel.color = before ? new Color32(237, 244, 240, 255) : new Color32(255, 221, 160, 255);
        }
        currentPhase = phase;
    }

    // before = lampu mati, after = lampu balik kayak asli
    private void ApplyCapturedState(bool before)
    {
        var captured = session;
        if (captured == null) return;
        foreach (var (light, enabled) in captured.lights)
            if (light) light.enabled = !before && enabled;
        foreach (var (lens, original, off) in captured.lenses)
        {
            if (!lens.renderer) continue;
            lens.renderer.SetPropertyBlock(before ? off : original.isEmpty ? null : original, lens.materialSlot);
        }
        if (captured.pendant) captured.pendant.enabled = !before && captured.pendantEnabled;
    }

    // selesai, semua dibalikin kayak semula
    public void OnControlTimeStop()
    {
        ApplyCapturedState(false);
        session = null;
        currentPhase = -1;
        if (overlay && overlay.activeSelf) overlay.SetActive(false);
    }

    // kalo dimatiin juga dibalikin
    private void OnDisable() => OnControlTimeStop();

    // biar preview di Timeline ga ngubah scene aslinya
    public void GatherProperties(PlayableDirector director, IPropertyCollector collector)
    {
        foreach (var light in localLights)
            if (light) collector.AddFromName(light, "m_Enabled");
        if (pendantLightFace) collector.AddFromName(pendantLightFace, "m_Enabled");
        if (overlay) collector.AddFromName(overlay, "m_IsActive");
        if (areaLabel) collector.AddFromName(areaLabel, "m_text");
        if (stateLabel)
        {
            collector.AddFromName(stateLabel, "m_text");
            collector.AddFromName(stateLabel, "m_fontColor");
        }
    }
}

