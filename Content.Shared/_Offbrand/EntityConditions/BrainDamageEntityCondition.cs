using Content.Shared._Offbrand.Wounds;
using Content.Shared.EntityConditions;
using Content.Shared.EntityConditions.Conditions;
using Robust.Shared.Prototypes;

namespace Content.Shared._Persistence14.EntityConditions;

/// <summary>
/// Returns true if this entity has an amount of reagent in it within a specified minimum and maximum.
/// </summary>
/// <inheritdoc cref="EntityConditionSystem{T, TCondition}"/>
public sealed partial class BrainHealthConditionSystem : EntityConditionSystem<BrainDamageThresholdsComponent, BrainHealthCondition>
{
    protected override void Condition(Entity<BrainDamageThresholdsComponent> entity, ref EntityConditionEvent<BrainHealthCondition> args)
    {
        // if (entity.Comp.DisplayDamage >= args.Condition.Min && entity.Comp.DisplayDamage <= args.Condition.Max)
            args.Result = true;
    }
}


/// <inheritdoc cref="EntityCondition"/>
public sealed partial class BrainHealthCondition : EntityConditionBase<BrainHealthCondition>
{
    /// <summary>
    /// Minimum allowed brain health
    /// </summary>
    [DataField]
    public float Min = 0;

    /// <summary>
    /// Maximum allowed brain health
    /// </summary>
    [DataField]
    public float Max = 100;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype) =>
        Loc.GetString("entity-condition-guidebook-brain-health",
            ("max", float.IsPositiveInfinity(Max) ? (float)int.MaxValue : Max),
            ("min", Min));
}
