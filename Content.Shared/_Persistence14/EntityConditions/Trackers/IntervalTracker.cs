using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
using Robust.Shared.Timing;

namespace Content.Shared._Persistence14.EntityConditions.Trackers;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(fieldDeltas: true), AutoGenerateComponentPause]
public sealed partial class IntervalTracker : Component
{
    // map between intervals and next trigger
    [AutoNetworkedField, AutoPausedField]
    public Dictionary<RandomInterval, TimeSpan> Intervals = new();
}

/// System to keep track of potentially dead intervals.
public sealed partial class IntervalTrackerSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<IntervalTracker>();
        while (query.MoveNext(out var uid, out var tracker))
        {
            foreach (var pair in tracker.Intervals)
            {
                if (pair.Value < _timing.CurTime)
                {
                    tracker.Intervals.Remove(pair.Key);
                }
            }
        }
    }
}
