using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// ini satu clip di Timeline: area berapa, before apa after
public sealed class WingCLightingPhaseClip : PlayableAsset, ITimelineClipAsset
{
    [SerializeField, Min(0)] private int area;
    [SerializeField] private bool before;

    public ClipCaps clipCaps => ClipCaps.None;

    // buat ngisi area sama before afternya
    public void Configure(int areaIndex, bool beforeLighting)
    {
        area = areaIndex;
        before = beforeLighting;
    }

    // datanya dikirim ke Timeline pas jalan
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<WingCLightingPhaseBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();
        behaviour.area = area;
        behaviour.before = before;
        return playable;
    }
}

// isinya cuma data clipnya
internal sealed class WingCLightingPhaseBehaviour : PlayableBehaviour
{
    internal int area;
    internal bool before;
}

