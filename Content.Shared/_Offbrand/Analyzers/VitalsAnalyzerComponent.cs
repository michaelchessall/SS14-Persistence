using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Offbrand.Analyzers;

[RegisterComponent, NetworkedComponent] //, AutoGenerateComponentState(true)]
[Access(typeof(SharedVitalsAnalyzerSystem))]
public sealed partial class VitalsAnalyzerComponent : Component
{
    [DataField]
    public bool WithWounds = true;

    [DataField]
    public bool WithReagents = true;
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class VitalsData
{
    [DataField]
    public float BrainHealth;

    [DataField]
    public (int, int) BloodPressure;

    [DataField]
    public int HeartRate;

    [DataField]
    public float HeartStrain;

    [DataField]
    public int Etco2;

    [DataField]
    public int RespiratoryRate;

    [DataField]
    public float RespiratoryRateModifier;

    [DataField]
    public float Spo2;

    [DataField]
    public LocId Etco2Name;

    [DataField]
    public LocId Etco2GasName;

    [DataField]
    public LocId Spo2Name;

    [DataField]
    public LocId Spo2GasName;

    [DataField]
    public WoundLocList? Wounds;

    [DataField]
    public Dictionary<ProtoId<ReagentPrototype>, (FixedPoint2 InBloodstream, FixedPoint2 Metabolites)>? Reagents;

    [DataField]
    public float BloodLevel;

    [DataField]
    public bool CanScanWounds;

    [DataField]
    public float Temperature;
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class WoundLocList
{
    public required List<WoundLoc> Wounds = new();
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class WoundLoc(LocId localeBase, string organType)
{
    public required LocId LocaleBase = localeBase;

    public required string OrganType =  organType;
}
