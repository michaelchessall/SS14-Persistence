using Content.Shared.Mobs;
using Robust.Shared.Serialization;

namespace Content.Shared.AcceptDeath;

[Serializable, NetSerializable]
public enum AcceptDeathUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public sealed class AcceptDeathUpdateState : BoundUserInterfaceState
{
    public TimeSpan acceptDeathCooldown;
    public TimeSpan sosCooldown;
    public MobState mobState;
    public AcceptDeathUpdateState(TimeSpan acceptDeathCooldown, TimeSpan sosCooldown, MobState? mobState)
    {
        this.acceptDeathCooldown = acceptDeathCooldown;
        this.sosCooldown = sosCooldown;
        this.mobState = mobState ?? MobState.Invalid;
    }
}

[Serializable, NetSerializable]
public sealed class AcceptDeathFinalizeMessage : BoundUserInterfaceMessage
{

}


[Serializable, NetSerializable]
public sealed class AcceptDeathSOSMessage : BoundUserInterfaceMessage
{

}

