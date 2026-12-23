using Content.Shared.EntityEffects;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared._Persistence14.EntityEffects.Components;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(fieldDeltas: true), AutoGenerateComponentPause]
public sealed partial class IntervalTrackerComponent : Component
{
    // map between intervals and next trigger
    [AutoNetworkedField, AutoPausedField]
    public Dictionary<ProtoId<EntityEffectPrototype>, TimeSpan> Intervals = new();
}

/// System to keep track of elapsed intervals.
public sealed partial class IntervalTrackerSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<IntervalTrackerComponent>();
        while (query.MoveNext(out var uid, out var tracker))
        {
            // remove dead intervals
            foreach (var pair in tracker.Intervals)
            {
                if (pair.Value < _timing.CurTime)
                {
                    tracker.Intervals.Remove(pair.Key);
                }
            }
            // if no more intervals are present, remove the component
            if (tracker.Intervals.Count == 0)
                RemCompDeferred<IntervalTrackerComponent>(uid);
        }
    }
}
