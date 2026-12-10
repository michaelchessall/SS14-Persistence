using Content.Client._Persistence14.Research.RecipeRelay;
using Robust.Client.UserInterface;

namespace Content.Client._Persistence14.MaterialStorage;

public sealed partial class MaterialStorageMenuBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private MaterialStorageWindow? _window;

    public MaterialStorageMenuBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey) { }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<MaterialStorageWindow>();
        _window.SetOwner(Owner);
    }
}
