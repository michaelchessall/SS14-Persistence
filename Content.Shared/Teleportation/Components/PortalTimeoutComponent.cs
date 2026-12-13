using Robust.Shared.GameStates;

namespace Content.Shared.Teleportation.Components;

/// <summary>
///     Attached to an entity after portal transit to mark that they should not immediately be portaled back
///     at the end destination.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class PortalTimeoutComponent : Component
{
    /// <summary>
    ///     The portal that was entered. Null if coming from a hand teleporter, etc.
    /// </summary>
    [ViewVariables, DataField, AutoNetworkedField]
    public EntityUid? EnteredPortal;

    // Persistence
    /// <summary>
    ///     Time remaining before the portal timeout expires.
    /// </summary>
    [ViewVariables]
    public float TimeRemaining;

    // Persistence
    /// <summary>
    ///     Whether the entity has exited the destination portal.
    /// </summary>
    [ViewVariables]
    public bool HasExitedPortal;
}
