using System.Linq;
using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Shared._Persistence14.EntityEffects;

/// Nested entity effect that triggers at intervals spaced apart by a random amount of time.
/// Useful for effects you want not to have happen back-to-back.
public sealed partial class RandomInterval : EntityEffectBase<RandomInterval>
{
    [DataField("min", required: true)]
    public TimeSpan MinIntervalTiming;
    [DataField("max", required: true)]
    public TimeSpan MaxIntervalTiming;

    [DataField(required: true)]
    public ProtoId<EntityEffectPrototype> Proto;


    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
    {
        var proto = prototype.Index(Proto);
        if (proto.GuidebookText is not { } key)
            // don't bother with anything else for now...
            return null;
        var effectText = Loc.GetString(key, ("chance", Probability));
        // i dont know how best to format this but it works
        var thisText = Loc.GetString("guidebook-interval-effect",
            ("min", MinIntervalTiming.TotalSeconds),
            ("max", MaxIntervalTiming.TotalSeconds));
        return effectText + " " + thisText;
    }
}

/// System to keep track of randomintervals.
public sealed partial class RandomIntervalSystem : EntityEffectSystem<MetaDataComponent, RandomInterval>
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedEntityEffectsSystem _effects = default!;

    protected override void Effect(Entity<MetaDataComponent> ent, ref EntityEffectEvent<RandomInterval> args)
    {
        // the logic here is a little weird.
        // the interval tracker component is partially responsible
        // for removing dead intervals, so if there is no interval present, *that* is when we trigger.
        // this means we will always trigger once when an effect starts, but oh well.

        // get the interval tracker from ent
        var tracker = EnsureComp<Components.IntervalTrackerComponent>(ent);
        // get the interval (if present)
        var isPresent = tracker.Intervals.TryGetValue(args.Effect.Proto, out var nextTrigger);
        if (isPresent)
        {
            // return if we dont trigger yet
            if (_timing.CurTime < nextTrigger)
                return;
            // we've triggered! remove the tracker and fall through
            tracker.Intervals.Remove(args.Effect.Proto);
        }

        // either no interval was present, or an interval has triggered.
        // apply the nested effect and then add a new interval.
        _effects.TryApplyEffect(ent, args.Effect.Proto, args.Scale, args.User);

        var nextOffset = args.Effect.MinIntervalTiming + (args.Effect.MaxIntervalTiming - args.Effect.MinIntervalTiming) * _random.NextDouble();
        nextTrigger = _timing.CurTime + nextOffset;
        tracker.Intervals.Add(args.Effect.Proto, nextTrigger);

        DirtyField(ent, tracker, nameof(tracker.Intervals));
    }

}
