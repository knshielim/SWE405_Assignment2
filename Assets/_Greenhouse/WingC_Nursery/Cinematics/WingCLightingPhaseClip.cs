using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public sealed class WingCLightingPhaseClip : PlayableAsset, ITimelineClipAsset
{
    [SerializeField, Min(0)] private int area;
    [SerializeField] private bool before;

    public ClipCaps clipCaps => ClipCaps.None;

    public void Configure(int areaIndex, bool beforeLighting)
    {
        area = areaIndex;
        before = beforeLighting;
    }

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<WingCLightingPhaseBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();
        behaviour.area = area;
        behaviour.before = before;
        return playable;
    }
}

internal sealed class WingCLightingPhaseBehaviour : PlayableBehaviour
{
    internal int area;
    internal bool before;
}

