using Content.Shared.StationTeleporter;
using Robust.Client.UserInterface;

namespace Content.Client.StationTeleporter;

public sealed class StationTeleporterConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private StationTeleporterConsoleWindow? _menu;

    protected override void Open()
    {
        base.Open();

        EntityUid? gridUid = null;
        var stationName = string.Empty;

        if (EntMan.TryGetComponent<TransformComponent>(Owner, out var xform))
        {
            gridUid = xform.GridUid;

            if (EntMan.TryGetComponent<MetaDataComponent>(gridUid, out var metaData))
            {
                stationName = metaData.EntityName;
            }
        }

        _menu = this.CreateWindow<StationTeleporterConsoleWindow>();
        _menu.Set(stationName, gridUid);
        _menu.SendTeleporterLinkChangeAction += SendTeleporterLinkChangeMessage;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        switch (state)
        {
            case StationTeleporterState st:
                EntMan.TryGetComponent<TransformComponent>(Owner, out var xform);
                _menu?.ShowTeleporters(st, Owner, xform?.Coordinates);
                break;
        }
    }

    // Persistence
    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);

        switch (message)
        {
            case StationTeleporterGridsMessage grids:
                _menu?.SetRemoteGrids(grids.Grids);
                break;
        }
    }

    public void SendTeleporterLinkChangeMessage(NetEntity? teleporter, NetEntity? chip)
    {
        SendMessage(new StationTeleporterClickMessage(teleporter, chip));
    }
}
