using Content.Shared.EntityConditions;
using Robust.Shared.Prototypes;

namespace Content.Shared._Persistence14.EntityConditions;

/// <inheritdoc cref="EntityCondition"/>
public sealed partial class OffbrandBrainHealthEntityCondition : EntityConditionBase<OffbrandBrainHealthEntityCondition>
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
