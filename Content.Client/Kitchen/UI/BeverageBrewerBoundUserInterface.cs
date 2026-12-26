using Content.Shared.Containers.ItemSlots;
using Content.Shared.Kitchen;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Kitchen.UI;

public sealed class BeverageBrewerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private BeverageBrewerWindow? _menu;

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<BeverageBrewerWindow>();
        _menu.OnRecipeSelected += recipeId => SendMessage(new BeverageBrewerSelectRecipeMessage(recipeId));
        _menu.OnStart += () => SendMessage(new BeverageBrewerStartMessage());
        _menu.OnEjectSolids += () => SendMessage(new BeverageBrewerEjectSolidsMessage());
        _menu.OnEjectSolid += entityId => SendMessage(new BeverageBrewerEjectSolidMessage(entityId));
        _menu.OnEjectInput += () => SendMessage(new ItemSlotButtonPressedEvent(SharedBeverageBrewer.InputSlotId));
        _menu.OnEjectOutput += () => SendMessage(new ItemSlotButtonPressedEvent(SharedBeverageBrewer.OutputSlotId));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is BeverageBrewerBoundUserInterfaceState brewerState)
            _menu?.UpdateState(brewerState);
    }

    public override void Update()
    {
        base.Update();
        _menu?.UpdateProgress();
    }
}
