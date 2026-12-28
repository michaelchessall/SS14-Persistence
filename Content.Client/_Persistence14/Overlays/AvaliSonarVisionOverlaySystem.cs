using Content.Client._Starlight.Sleepiness;
using Content.Client.Overlays;
using Content.Shared._Persistence14.Avali.Components;
using Content.Shared.Inventory.Events;
using Robust.Client.Graphics;

namespace Content.Client._Persistence14.Overlays;

public sealed partial class AvaliSonarVisionSystem : EquipmentHudSystem<AvaliSonarVisionOverlayComponent>
{
    [Dependency] private IOverlayManager _overlayMan = default!;

    private LightSleepSonarOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay = new();
    }

    protected override void UpdateInternal(RefreshEquipmentHudEvent<AvaliSonarVisionOverlayComponent> component)
    {
        base.UpdateInternal(component);

        _overlayMan.AddOverlay(_overlay);
    }

    protected override void DeactivateInternal()
    {
        base.DeactivateInternal();

        _overlayMan.RemoveOverlay(_overlay);
    }
}
