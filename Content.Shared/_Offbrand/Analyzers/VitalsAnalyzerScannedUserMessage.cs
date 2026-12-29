using Robust.Shared.Serialization;

namespace Content.Shared._Offbrand.Analyzers;

/// <summary>
/// On interacting with an entity retrieves the entity UID for use with getting the current damage of the mob.
/// </summary>
[Serializable, NetSerializable]
public sealed class VitalsAnalyzerScannedUserMessage : BoundUserInterfaceMessage
{
    public VitalsAnalyzerUiState State;

    public VitalsAnalyzerScannedUserMessage(VitalsAnalyzerUiState state)
    {
        State = state;
    }
}

/// <summary>
/// Contains the current state of a health analyzer control. Used for the health analyzer and cryo pod.
/// </summary>
[Serializable, NetSerializable]
public struct VitalsAnalyzerUiState
{
    public NetEntity? TargetEntity;
    public VitalsData? VitalsData;

    public VitalsAnalyzerUiState() { }

    public VitalsAnalyzerUiState(NetEntity targetEntity, VitalsData? vitalsData)
    {
        TargetEntity = targetEntity;
        VitalsData = vitalsData;
    }

    // public readonly NetEntity? TargetEntity;
    // public float BrainHealth;
    // public (int, int) BloodPressure;
    // public int HeartRate;
    // public float HeartStrain;
    // public int Etco2;
    // public int RespiratoryRate;
    // public float RespiratoryRateModifier;
    // public float Spo2;
    // public LocId Etco2Name;
    // public LocId Etco2GasName;
    // public LocId Spo2Name;
    // public LocId Spo2GasName;
    // public WoundLocList? Wounds;
    // public Dictionary<ProtoId<ReagentPrototype>, (FixedPoint2 InBloodstream, FixedPoint2 Metabolites)>? Reagents;
    // public bool NonMedicalReagents;
    // public float BloodLevel;
    // public bool CanScanWounds;
    // public float Temperature;
    //
    // public VitalsAnalyzerUiState() { }
    //
    // public VitalsAnalyzerUiState(NetEntity targetEntity, float brainHealth, (int, int) bloodPressure, int heartRate, float heartStrain, int etco2, int respiratoryRate, float respiratoryRateModifier, float spo2, LocId etco2Name, LocId etco2GasName, LocId spo2Name, LocId spo2GasName, WoundLocList wounds, Dictionary<ProtoId<ReagentPrototype>, (FixedPoint2 InBloodstream, FixedPoint2 Metabolites)>? reagents, bool nonMedicalReagents, float bloodLevel, bool canScanWounds, float temperature)
    // {
    //     TargetEntity = targetEntity;
    //     BrainHealth = brainHealth;
    //     BloodPressure = bloodPressure;
    //     HeartRate = heartRate;
    //     HeartStrain = heartStrain;
    //     Etco2 = etco2;
    //     RespiratoryRate = respiratoryRate;
    //     RespiratoryRateModifier = respiratoryRateModifier;
    //     Spo2 = spo2;
    //     Etco2Name =  etco2Name;
    //     Etco2GasName = etco2GasName;
    //     Spo2Name = spo2Name;
    //     Spo2GasName = spo2GasName;
    //     Wounds = wounds;
    //     Reagents = reagents;
    //     NonMedicalReagents = nonMedicalReagents;
    //     BloodLevel = bloodLevel;
    //     CanScanWounds = canScanWounds;
    //     Temperature = temperature;
    // }
}
