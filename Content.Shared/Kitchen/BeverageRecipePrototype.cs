using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Shared.Kitchen;

/// <summary>
/// A recipe processed by the beverage brewer. Unlike chemical reactions,
/// recipes may consume both solid ingredients and liquid reagents.
/// </summary>
[Prototype("beverageRecipe")]
public sealed partial class BeverageRecipePrototype : IPrototype
{
    [ViewVariables]
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField]
    public string Group = "Other";

    [DataField(required: true)]
    public ProtoId<ReagentPrototype> Result;

    [DataField]
    public FixedPoint2 Amount = FixedPoint2.New(10);

    [DataField]
    public Dictionary<EntProtoId, FixedPoint2> Solids = new();

    [DataField]
    public Dictionary<ProtoId<ReagentPrototype>, FixedPoint2> Reagents = new();

    /// <summary>
    /// Processing time in seconds.
    /// </summary>
    [DataField]
    public uint Time = 5;

    [DataField]
    public bool SecretRecipe;

    public FixedPoint2 GetYield(int batches)
    {
        return Amount * Math.Max(0, batches);
    }

    /// <summary>
    /// Processing time for a batch count: one batch takes the base time,
    /// each extra batch adds one second, and the total is capped at twice the base time.
    /// </summary>
    public uint GetBrewTime(int batches)
    {
        var extraBatches = (uint)Math.Max(0, batches - 1);
        return Time + Math.Min(extraBatches, Time);
    }

    /// <summary>
    /// Returns how many whole recipe batches the available quantity can supply.
    /// </summary>
    public static int GetWholeBatches(FixedPoint2 available, FixedPoint2 required)
    {
        if (required <= FixedPoint2.Zero)
            return int.MaxValue;

        if (available <= FixedPoint2.Zero)
            return 0;

        return available.Value / required.Value;
    }
}
