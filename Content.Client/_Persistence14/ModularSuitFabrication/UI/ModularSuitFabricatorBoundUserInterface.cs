using Content.Shared._Persistence14.ModularSuitFabrication.Components;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Persistence14.ModularSuitFabrication.UI
{
    [UsedImplicitly]
    public sealed class ModularSuitFabricatorBoundUserInterface : BoundUserInterface
    {
        [ViewVariables]
        private ModularSuitFabricatorMenu? _menu;

        public ModularSuitFabricatorBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
        {
        }

        protected override void Open()
        {
            base.Open();

            _menu = this.CreateWindow<ModularSuitFabricatorMenu>();
            _menu.SetEntity(Owner);

            /*_menu.EjectButtonPressed += () =>
            {
                SendMessage(new FlatpackCreatorStartPackBuiMessage());
            };*/

            _menu.OpenCentered();
        }
    }
}
