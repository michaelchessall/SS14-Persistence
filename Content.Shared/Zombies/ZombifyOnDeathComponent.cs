using Content.Shared.Mobs;

namespace Content.Shared.Zombies;

/// <summary>
/// Entities with this component zombify on death.
/// </summary>
[RegisterComponent]
public sealed partial class ZombifyOnDeathComponent : Component
{
    public MobState TransformOnState = MobState.Dead;
    //this is not the component you are looking for
}
