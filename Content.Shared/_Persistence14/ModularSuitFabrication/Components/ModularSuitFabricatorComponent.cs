using Content.Shared._Persistence14.ModularSuitFabrication;
using Content.Shared.Tools;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Persistence14.ModularSuitFabrication.Components;

/// <summary>
/// This is used for an object that can instantly create a machine upon having a tool applied to it.
/// </summary>
[RegisterComponent, NetworkedComponent]
[Access(typeof(SharedModularSuitFabricatorSystem))]
public sealed partial class ModularSuitFabricatorComponent : Component
{
}
