using System.Numerics; // Persistence
using Content.Shared.Pinpointer;
using Content.Shared.StationTeleporter.Components;
using Content.Shared.Teleportation.Components;
using Robust.Shared.Containers;
using Robust.Shared.Map;

namespace Content.Shared.StationTeleporter;

public abstract partial class SharedStationTeleporterSystem
{
    private void InitializeUI()
    {
        SubscribeLocalEvent<StationTeleporterConsoleComponent, BoundUIOpenedEvent>(OnUIOpened);
        SubscribeLocalEvent<StationTeleporterConsoleComponent, StationTeleporterClickMessage>(OnUIPortalClicked);
        SubscribeLocalEvent<StationTeleporterConsoleComponent, EntInsertedIntoContainerMessage>(OnChipStorageChanged);
        SubscribeLocalEvent<StationTeleporterConsoleComponent, EntRemovedFromContainerMessage>(OnChipStorageChanged);
    }

    private void OnUIOpened(Entity<StationTeleporterConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUserInterface(ent, args.Actor); // Persistence: Add args.Actor
    }

    private void OnUIPortalClicked(Entity<StationTeleporterConsoleComponent> ent,
        ref StationTeleporterClickMessage args)
    {
        ToggleTeleporterLink(ent, ref args);
        UpdateUserInterface(ent);
    }

    private void OnChipStorageChanged(Entity<StationTeleporterConsoleComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID == ent.Comp.ChipStorageName)
            UpdateUserInterface(ent);
    }

    private void OnChipStorageChanged(Entity<StationTeleporterConsoleComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID == ent.Comp.ChipStorageName)
            UpdateUserInterface(ent);
    }

    // Persistence
    /// <summary>
    /// Sends the UI state to everyone viewing the console.
    /// </summary>
    /// <param name="newViewer">An actor that has only just opened the UI, which needs the full map data right away.</param>
    private void UpdateUserInterface(Entity<StationTeleporterConsoleComponent> ent, EntityUid? newViewer = null)  // Persistence: Add EntityUid? newViewer = null
    {
        if (!_uiSystem.IsUiOpen(ent.Owner, StationTeleporterConsoleUIKey.Key))
            return;

        // The grid must have a NavMapComponent to visualize the map in the UI
        var xform = Transform(ent);

        if (xform.GridUid != null)
            EnsureComp<NavMapComponent>(xform.GridUid.Value);

        //Send data
        var teleportersData = new List<StationTeleporterStatus>();
        var cachedTeleporters = new HashSet<EntityUid>(); //Prevent UI teleporters duplication

        if (_container.TryGetContainer(ent, ent.Comp.ChipStorageName, out var container))
        {
            foreach (var entity in container.ContainedEntities)
            {
                if (TryComp<TeleporterChipComponent>(entity, out var chipComp))
                    AddTeleporterFromChip(ent, (entity, chipComp), teleportersData, cachedTeleporters);
                else if (TryComp<HandTeleporterComponent>(entity, out var handTeleporterComp))
                    AddPortalsFromHandTeleporter(ent, (entity, handTeleporterComp), teleportersData, cachedTeleporters);
            }
        }

        _uiSystem.SetUiState(ent.Owner,
            StationTeleporterConsoleUIKey.Key,
            new StationTeleporterState(
                teleportersData,
                GetNetEntity(ent.Comp.SelectedTeleporter),
                GetNetEntity(ent),
                GetNetCoordinates(Transform(ent).Coordinates)));

        SendGridSnapshots(ent, teleportersData, newViewer); // Persistence
    }

    // Persistence
    /// <summary>
    /// Called after the UI state has been sent. The server uses it to send the map data of the other grids that the
    /// listed teleporters are on, which clients can't be expected to know. Does nothing by default.
    /// </summary>
    protected virtual void SendGridSnapshots(
        Entity<StationTeleporterConsoleComponent> console,
        List<StationTeleporterStatus> teleporters,
        EntityUid? newViewer)
    {
    }

    private void AddTeleporterFromChip(Entity<StationTeleporterConsoleComponent> console, Entity<TeleporterChipComponent> chip, List<StationTeleporterStatus> teleportersData, HashSet<EntityUid> cachedTeleporters)
    {
        //Teleporter chips get portal links
        if (!Pid.TryResolveId(chip.Comp.ConnectedTeleporter, out var connected) || Deleted(connected))
            return;

        var teleporterName = _labelQuery.TryComp(connected, out var label)
            ? label.CurrentLabel ?? Loc.GetString("teleporter-name-unknown")
            : Loc.GetString("teleporter-name-unknown");

        var portalPos = _transform.GetWorldPosition(connected);
        var consolePos = _transform.GetWorldPosition(console);
        var distSqr = (portalPos - consolePos).LengthSquared();

        var canConnect = IsInRange(console, connected.Owner, chip.Comp.MaxConnectDistance);
        var canLocate = IsInRange(console, connected.Owner, chip.Comp.MaxLocateDistance);

        AddTeleporterStatus(console, connected, teleporterName, teleportersData, cachedTeleporters, canConnect, canLocate, chip);
    }

    private void AddPortalsFromHandTeleporter(Entity<StationTeleporterConsoleComponent> console, Entity<HandTeleporterComponent> handTeleporter, List<StationTeleporterStatus> teleportersData, HashSet<EntityUid> cachedTeleporters)
    {
        //RD handheld teleporter portals
        if (handTeleporter.Comp.FirstPortal is not null && Exists(handTeleporter.Comp.FirstPortal))
            AddTeleporterStatus(console, handTeleporter.Comp.FirstPortal.Value, Loc.GetString("teleporter-name-rd-first"), teleportersData, cachedTeleporters);

        if (handTeleporter.Comp.SecondPortal is not null && Exists(handTeleporter.Comp.SecondPortal))
            AddTeleporterStatus(console, handTeleporter.Comp.SecondPortal.Value, Loc.GetString("teleporter-name-rd-second"), teleportersData, cachedTeleporters);
    }

    /// <summary>
    /// Builds and appends a <see cref="StationTeleporterStatus"/> entry for the given teleporter, unless it was already added.
    /// </summary>
    private void AddTeleporterStatus(Entity<StationTeleporterConsoleComponent> console, EntityUid teleporter, string name, List<StationTeleporterStatus> teleportersData, HashSet<EntityUid> cachedTeleporters, bool connectRange = true, bool locateRange = true, Entity<TeleporterChipComponent>? chip = null)
    {
        if (!cachedTeleporters.Add(teleporter))
            return;

        Link.GetLink(teleporter, out var linkedTeleporter);
        EntityCoordinates? linkCoord = null;
        EntityUid? linkedUid = null; // Persistence
        if (linkedTeleporter is not null && Pid.TryResolveId(linkedTeleporter.Value, out var linkedEnt))
        {
            linkCoord = Transform(linkedEnt.Owner).Coordinates;
            linkedUid = linkedEnt.Owner; // Persistence
        }

        // The client may not know either end (or the grids they are on) if they are far away, so send map positions
        // explicitly. They can only be shown when they are on the same map as the console.
        var consoleMap = _transform.GetMapId(console.Owner); // Persistence
        var worldPos = MapPositionOnMap(teleporter, consoleMap); // Persistence
        var linkWorldPos = linkedUid is { } linked ? MapPositionOnMap(linked, consoleMap) : null; // Persistence

        teleportersData.Add(
            new StationTeleporterStatus(
                teleporterUid: GetNetEntity(teleporter),
                coordinates: GetNetCoordinates(Transform(teleporter).Coordinates),
                link: GetNetCoordinates(linkCoord),
                chip: GetNetEntity(chip),
                name: name,
                powered: Power.IsPowered(teleporter),
                canConnect: connectRange,
                canLocate: locateRange,
                worldPosition: worldPos, // Persistence
                linkWorldPosition: linkWorldPos, // Persistence
                grid: NetGridOf(teleporter), // Persistence
                linkGrid: linkedUid is { } linkUid ? NetGridOf(linkUid) : null) // Persistence
                );
    }

    // Persistence
    private NetEntity? NetGridOf(EntityUid uid)
    {
        return Transform(uid).GridUid is { } grid ? GetNetEntity(grid) : null;
    }

    // Persistence
    /// <summary>
    /// The map position of the entity, or null if it isn't on the given map.
    /// </summary>
    private Vector2? MapPositionOnMap(EntityUid uid, MapId map)
    {
        var coords = _transform.GetMapCoordinates(uid);
        if (coords.MapId == MapId.Nullspace || coords.MapId != map)
            return null;

        return coords.Position;
    }
}
