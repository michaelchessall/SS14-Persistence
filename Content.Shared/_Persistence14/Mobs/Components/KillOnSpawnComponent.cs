using Content.Shared.Damage.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Persistence14.Mobs.Components;

/// <summary>
/// This is used for...
/// </summary>
[RegisterComponent]
public sealed partial class KillOnSpawnComponent : Component
{
    [DataField]
    public bool Killed;

    [DataField]
    public HashSet<ProtoId<DamageTypePrototype>> PossibleDamageTypes = new();

    [DataField]
    public int MinTotalDamageAmount = 190;

    [DataField]
    public int MaxTotalDamageAmount = 300;

    [DataField]
    public int MinDamageTypes = 2;

    [DataField]
    public int MaxDamageTypes = 4;

    [DataField]
    public int MinBrainDamageAmount = 10;

    [DataField]
    public int MaxBrainDamageAmount = 30;
}
