// Persistence Start
using Content.Server.Pinpointer;
using Content.Shared.Pinpointer;
using Content.Shared.StationTeleporter;
using Content.Shared.StationTeleporter.Components;
using Robust.Shared.Map.Components;

namespace Content.Server.StationTeleporter.Systems;

/// <summary>
/// Sends consoles the nav map data of the other grids their teleporters are on.
/// </summary>
/// <remarks>
/// The stations a console connects can be up to a kilometer apart, far outside PVS range, so the client doesn't have
/// those grids (or their <see cref="NavMapComponent"/>). The data is sent as a separate message rather than in the UI
/// state because it is large compared to the state and almost never changes.
/// </remarks>
public sealed partial class StationTeleporterSystem
{
    [Dependency] private SharedTransformSystem _xforms = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private NavMapSystem _navMapSystem = default!;
    [Dependency] private EntityQuery<MapGridComponent> _mapGridQuery = default!;

    /// <summary>
    /// How often the grid data is re-checked for changes while a console UI is open.
    /// </summary>
    private static readonly TimeSpan GridSnapshotInterval = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Per console: when the grid data may next be re-checked, and a hash of what was last sent.
    /// </summary>
    private readonly Dictionary<EntityUid, (TimeSpan NextCheck, int Hash)> _gridSnapshots = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<StationTeleporterConsoleComponent, ComponentShutdown>(OnConsoleShutdown);
    }

    private void OnConsoleShutdown(Entity<StationTeleporterConsoleComponent> ent, ref ComponentShutdown args)
    {
        _gridSnapshots.Remove(ent.Owner);
    }

    protected override void SendGridSnapshots(
        Entity<StationTeleporterConsoleComponent> console,
        List<StationTeleporterStatus> teleporters,
        EntityUid? newViewer)
    {
        var now = _time.CurTime;
        var hasLast = _gridSnapshots.TryGetValue(console.Owner, out var last);

        // Someone who just opened the UI always gets the data; everyone else only gets it when it changed.
        if (newViewer == null && hasLast && now < last.NextCheck)
            return;

        var snapshots = BuildGridSnapshots(console, teleporters);
        var hash = HashSnapshots(snapshots);
        _gridSnapshots[console.Owner] = (now + GridSnapshotInterval, hash);

        var message = new StationTeleporterGridsMessage(snapshots);

        if (newViewer is { } viewer)
            _ui.ServerSendUiMessage(console.Owner, StationTeleporterConsoleUIKey.Key, message, viewer);
        else if (!hasLast || hash != last.Hash)
            _ui.ServerSendUiMessage(console.Owner, StationTeleporterConsoleUIKey.Key, message);
    }

    /// <summary>
    /// Copies the nav map of every grid the given teleporters (or what they are linked to) are on, except for the
    /// console's own grid, which the client already has.
    /// </summary>
    private List<StationTeleporterGridData> BuildGridSnapshots(
        Entity<StationTeleporterConsoleComponent> console,
        List<StationTeleporterStatus> teleporters)
    {
        var result = new List<StationTeleporterGridData>();
        var seen = new HashSet<EntityUid>();
        var consoleGrid = Transform(console).GridUid;
        var consoleMap = _xforms.GetMapId(console.Owner);

        foreach (var teleporter in teleporters)
        {
            TryAddGrid(teleporter.Grid);
            TryAddGrid(teleporter.LinkGrid);
        }

        return result;

        void TryAddGrid(NetEntity? netGrid)
        {
            if (!TryGetEntity(netGrid, out var gridUid) ||
                gridUid.Value == consoleGrid ||
                !seen.Add(gridUid.Value))
                return;

            // There is nothing to draw for grids that aren't map grids.
            if (!_mapGridQuery.TryComp(gridUid.Value, out var mapGrid))
                return;

            // A different map can't be shown alongside the console's.
            if (_xforms.GetMapId(gridUid.Value) != consoleMap)
                return;

            // Ensure the map exists before reading it. Newly-created maps are populated from the grid's current tiles.
            var navMap = _navMapSystem.EnsureNavMap(gridUid.Value);
            var (position, rotation) = _xforms.GetWorldPositionRotation(gridUid.Value);

            // Copy the arrays: serialization happens later in the tick, and the originals can change in between.
            var chunks = new List<StationTeleporterGridChunk>(navMap.Chunks.Count);
            foreach (var chunk in navMap.Chunks.Values)
                chunks.Add(new StationTeleporterGridChunk(chunk.Origin, (int[])chunk.TileData.Clone()));

            var beacons = new List<SharedNavMapSystem.NavMapBeacon>(navMap.Beacons.Values);

            result.Add(new StationTeleporterGridData(
                GetNetEntity(gridUid.Value),
                MetaData(gridUid.Value).EntityName,
                position,
                rotation,
                mapGrid.TileSize,
                chunks,
                beacons));
        }
    }

    private static int HashSnapshots(List<StationTeleporterGridData> grids)
    {
        var hash = new HashCode();

        foreach (var grid in grids)
        {
            hash.Add(grid.Grid);
            hash.Add(grid.Name);
            hash.Add(grid.TileSize);

            foreach (var beacon in grid.Beacons)
            {
                hash.Add(beacon.NetEnt);
                hash.Add(beacon.Color);
                hash.Add(beacon.Text);
                hash.Add(beacon.Position);
            }

            // Rounded, so that a grid drifting a few centimeters doesn't cause a resend of everything.
            hash.Add((int)MathF.Round(grid.WorldPosition.X));
            hash.Add((int)MathF.Round(grid.WorldPosition.Y));
            hash.Add((int)Math.Round(grid.WorldRotation.Degrees));

            foreach (var chunk in grid.Chunks)
            {
                hash.Add(chunk.Origin);
                foreach (var data in chunk.TileData)
                    hash.Add(data);
            }
        }

        return hash.ToHashCode();
    }
}
// Persistence End
