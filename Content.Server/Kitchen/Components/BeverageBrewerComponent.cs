using Content.Shared.Kitchen;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server.Kitchen.Components;

[RegisterComponent]
public sealed partial class BeverageBrewerComponent : Component
{
    public const string InputSlotId = SharedBeverageBrewer.InputSlotId;
    public const string OutputSlotId = SharedBeverageBrewer.OutputSlotId;
    public const string SolidContainerId = SharedBeverageBrewer.SolidContainerId;

    [ViewVariables]
    public Container SolidContainer = default!;

    [DataField]
    public int SolidStorageMaxEntities = 12;

    [DataField]
    public ProtoId<BeverageRecipePrototype>? SelectedRecipe;

    [DataField]
    public ProtoId<BeverageRecipePrototype>? ActiveRecipe;

    [ViewVariables]
    public int ActiveBatches;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    public TimeSpan? EndTime;

    [DataField]
    public SoundSpecifier LoopSound = new SoundPathSpecifier("/Audio/Machines/blender.ogg");

    [DataField]
    public SoundSpecifier FinishSound = new SoundPathSpecifier("/Audio/Machines/microwave_done_beep.ogg");

    [DataField]
    public SoundSpecifier ClickSound = new SoundPathSpecifier("/Audio/Machines/machine_switch.ogg", AudioParams.Default.WithVolume(-2f));

    [ViewVariables]
    public EntityUid? AudioStream;
}

/// <summary>
/// Marker placed on containers inserted into a brewer so solution changes refresh the UI.
/// </summary>
[RegisterComponent]
public sealed partial class InsideBeverageBrewerComponent : Component;
