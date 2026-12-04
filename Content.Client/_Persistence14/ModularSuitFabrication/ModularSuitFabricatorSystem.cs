using Content.Shared._Persistence14.ModularSuitFabrication;
using Content.Shared._Persistence14.ModularSuitFabrication.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Client._Persistence14.ModularSuitFabrication;

/// <inheritdoc/>
public sealed partial class ModularSuitFabricatorSystem : SharedModularSuitFabricatorSystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ModularSuitFabricatorComponent, AppearanceChangeEvent>(OnAppearanceChange);
    }

    private void OnAppearanceChange(Entity<ModularSuitFabricatorComponent> ent, ref AppearanceChangeEvent args)
    {
    }
}
