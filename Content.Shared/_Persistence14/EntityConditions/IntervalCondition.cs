using Content.Shared.EntityConditions;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Shared._Persistence14.EntityConditions;

/// Entity condition that triggers at intervals spaced apart by a random amount of time.
/// Useful for conditions you want not to have happen back-to-back.
public sealed partial class RandomInterval : EntityConditionBase<RandomInterval>
{
    [DataField("min", required: true)]
    public TimeSpan MinIntervalTiming;
    [DataField("max", required: true)]
    public TimeSpan MaxIntervalTiming;


    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
    {
        return "gfsdhsdjk;;fjhd TODO";
    }
}

/// System to keep track of randomintervals.
public sealed partial class RandomIntervalSystem : EntityConditionSystem<MetaDataComponent, RandomInterval>
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    protected override void Condition(Entity<MetaDataComponent> entity, ref EntityConditionEvent<RandomInterval> args)
    {
        // get the container of IntervalEnts
        var tracker = EnsureComp<Trackers.IntervalTracker>(entity);
        // get the interval (if present)
        var isPresent = tracker.Intervals.TryGetValue(args.Condition, out var nextTrigger);
        if (isPresent)
        {
            // check if we trigger yet
            if (_timing.CurTime < nextTrigger)
                return;
            // we have! return true and remove the interval
            args.Result = true;
            tracker.Intervals.Remove(args.Condition);
        }
        else
        {
            // no interval present, add a new one
            var nextOffset = args.Condition.MinIntervalTiming + (args.Condition.MaxIntervalTiming - args.Condition.MinIntervalTiming) * _random.NextDouble();
            nextTrigger = _timing.CurTime + nextOffset;
            tracker.Intervals.Add(args.Condition, nextTrigger);
        }
        DirtyField(entity, tracker, nameof(tracker.Intervals));
    }
}
