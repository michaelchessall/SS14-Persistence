using Robust.Shared.GameStates;

namespace Content.Shared.Teleportation.Components;

/// <summary>
///     persistence
///     Attached to an entity after portal transit to mark that they should not immediately be portaled back.
///     at the end destination.
/// </summary>
[RegisterComponent, NetworkedComponent] // Persistence
public sealed partial class PortalTimeoutComponent : Component
{
    /// <summary>
    ///     The portal that was entered. Null if coming from a hand teleporter, etc.
    /// </summary>
    [ViewVariables] // Persistence
    public EntityUid? EnteredPortal;

    // Persistence Start
    /// <summary>
    ///     Time elapsed since entering the portal.
    /// </summary>
    [ViewVariables]
    public float ElapsedTime;

    /// <summary>
    ///     Whether the entity has exited the destination portal.
    /// </summary>
    [ViewVariables]
    public bool HasExitedPortal;
    // Persistence End
}
