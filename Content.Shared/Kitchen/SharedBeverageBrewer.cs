using Content.Shared.Chemistry;
using Robust.Shared.Serialization;

namespace Content.Shared.Kitchen;

public static class SharedBeverageBrewer
{
    public const string InputSlotId = "beverageInput";
    public const string OutputSlotId = "beverageOutput";
    public const string SolidContainerId = "beverageSolids";
}

[Serializable, NetSerializable]
public sealed class BeverageBrewerSelectRecipeMessage : BoundUserInterfaceMessage
{
    public string? RecipeId;

    public BeverageBrewerSelectRecipeMessage(string? recipeId)
    {
        RecipeId = recipeId;
    }
}

[Serializable, NetSerializable]
public sealed class BeverageBrewerStartMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class BeverageBrewerEjectSolidsMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class BeverageBrewerEjectSolidMessage(NetEntity entityId) : BoundUserInterfaceMessage
{
    public NetEntity EntityId = entityId;
}

[Serializable, NetSerializable]
public enum BeverageBrewerStatus : byte
{
    NoPower,
    Busy,
    NoRecipe,
    NoInputContainer,
    NoOutputContainer,
    MissingIngredients,
    OutputFull,
    Ready
}

[NetSerializable, Serializable]
public sealed class BeverageBrewerBoundUserInterfaceState : BoundUserInterfaceState
{
    public readonly string? RecipeId;
    public readonly BeverageBrewerStatus Status;
    public readonly int Batches;
    public readonly TimeSpan? EndTime;
    public readonly NetEntity[] Solids;
    public readonly ContainerInfo? Input;
    public readonly ContainerInfo? Output;

    public BeverageBrewerBoundUserInterfaceState(
        string? recipeId,
        BeverageBrewerStatus status,
        int batches,
        TimeSpan? endTime,
        NetEntity[] solids,
        ContainerInfo? input,
        ContainerInfo? output)
    {
        RecipeId = recipeId;
        Status = status;
        Batches = batches;
        EndTime = endTime;
        Solids = solids;
        Input = input;
        Output = output;
    }
}

[NetSerializable, Serializable]
public enum BeverageBrewerUiKey : byte
{
    Key
}
