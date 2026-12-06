using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackColor(0.90f, 0.64f, 0.29f)]
[TrackClipType(typeof(WingCLightingPhaseClip))]
[TrackBindingType(typeof(WingCLightingComparison))]
public sealed class WingCLightingComparisonTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject owner, int inputCount)
    {
        var playable = ScriptPlayable<WingCLightingPhaseMixer>.Create(graph, inputCount);
        if (owner.TryGetComponent(out PlayableDirector director))
            playable.GetBehaviour().comparison = director.GetGenericBinding(this) as WingCLightingComparison;
        return playable;
    }

    public override void GatherProperties(PlayableDirector director, IPropertyCollector collector)
    {
        if (director.GetGenericBinding(this) is WingCLightingComparison comparison)
            comparison.GatherProperties(director, collector);
        base.GatherProperties(director, collector);
    }
}

internal sealed class WingCLightingPhaseMixer : PlayableBehaviour
{
    internal WingCLightingComparison comparison;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if (playerData is WingCLightingComparison binding) comparison = binding;
        if (!comparison) return;
        WingCLightingPhaseBehaviour selected = null;
        float best = 0.001f;
        for (int i = 0; i < playable.GetInputCount(); i++)
        {
            float weight = playable.GetInputWeight(i);
            if (weight <= best) continue;
            var input = playable.GetInput(i);
            if (!input.IsValid()) continue;
            selected = ((ScriptPlayable<WingCLightingPhaseBehaviour>)input).GetBehaviour();
            best = weight;
        }
        if (selected != null) comparison.ShowPhase(selected.area, selected.before);
        else comparison.OnControlTimeStop();
    }

    public override void OnGraphStop(Playable playable)
    {
        if (comparison) comparison.OnControlTimeStop();
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (comparison) comparison.OnControlTimeStop();
    }
}

