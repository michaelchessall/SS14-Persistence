using System.Numerics; // Persistence
using Content.Shared.Pinpointer; // Persistence
using Content.Shared.StationTeleporter.Components;
using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Shared.StationTeleporter;

[Serializable, NetSerializable]
public enum StationTeleporterConsoleUIKey
{
    Key
}

[Serializable, NetSerializable]
public sealed class StationTeleporterState(List<StationTeleporterStatus> teleporters, NetEntity? selected = null, NetEntity? console = null, NetCoordinates? consoleCoords = null)
    : BoundUserInterfaceState
{
    public NetEntity? SelectedTeleporter = selected;
    public NetEntity? Console = console;
    public NetCoordinates? ConsoleCoordinates = consoleCoords;
    public List<StationTeleporterStatus> Teleporters = teleporters;
}

[Serializable, NetSerializable]
public sealed class StationTeleporterStatus(
    NetEntity teleporterUid,
    NetCoordinates coordinates,
    NetCoordinates? link,
    NetEntity? chip,
    string name,
    bool powered,
    bool canConnect,
    bool canLocate,
    Vector2? worldPosition = null, // Persistence
    Vector2? linkWorldPosition = null, // Persistence
    NetEntity? grid = null, // Persistence
    NetEntity? linkGrid = null) // Persistence
{
    public NetEntity TeleporterUid = teleporterUid;
    public NetCoordinates? Coordinates = coordinates;
    public NetCoordinates? LinkCoordinates = link;
    public NetEntity? Chip = chip;
    public string Name = name;
    public bool Powered = powered;
    public bool CanConnect = canConnect;
    public bool CanLocate = canLocate;

    // Persistence
    /// <summary>
    /// Map position of this teleporter. Null when it is on a different map than the console, so it can't be shown.
    /// Sent explicitly because the client may not know the entity the coordinates are relative to (out of PVS range).
    /// </summary>
    public Vector2? WorldPosition = worldPosition;

    // Persistence
    /// <summary>
    /// Map position of the teleporter this one is linked to. Null when not linked or on a different map than the console.
    /// </summary>
    public Vector2? LinkWorldPosition = linkWorldPosition;

    // Persistence
    /// <summary>
    /// The grid this teleporter is on, if any.
    /// </summary>
    public NetEntity? Grid = grid;

    // Persistence
    /// <summary>
    /// The grid the linked teleporter is on, if any.
    /// </summary>
    public NetEntity? LinkGrid = linkGrid;
}

// Persistence
/// <summary>
/// Sent by the server to the clients viewing a <see cref="StationTeleporterConsoleComponent"/> with a snapshot of the
/// nav map of every other grid the console's teleporters are on. The client can't be expected to know those grids,
/// since they can be far outside of PVS range. Replaces any previously received set.
/// </summary>
[Serializable, NetSerializable]
public sealed class StationTeleporterGridsMessage(List<StationTeleporterGridData> grids) : BoundUserInterfaceMessage
{
    public List<StationTeleporterGridData> Grids = grids;
}

// Persistence
/// <summary>
/// Everything needed to draw a grid's nav map without having the grid entity on the client.
/// </summary>
[Serializable, NetSerializable]
public sealed class StationTeleporterGridData(
    NetEntity grid,
    string name,
    Vector2 worldPosition,
    Angle worldRotation,
    int tileSize,
    List<StationTeleporterGridChunk> chunks,
    List<SharedNavMapSystem.NavMapBeacon> beacons)
{
    public NetEntity Grid = grid;
    public string Name = name;

    /// <summary>
    /// Map position of the grid's origin when the snapshot was taken.
    /// </summary>
    public Vector2 WorldPosition = worldPosition;

    /// <summary>
    /// Map rotation of the grid when the snapshot was taken.
    /// </summary>
    public Angle WorldRotation = worldRotation;
    public int TileSize = tileSize;
    public List<StationTeleporterGridChunk> Chunks = chunks;
    public List<SharedNavMapSystem.NavMapBeacon> Beacons = beacons;
}

// Persistence
/// <summary>
/// A copy of one <c>NavMapChunk</c>: the chunk origin and its tile data.
/// </summary>
[Serializable, NetSerializable]
public sealed class StationTeleporterGridChunk(Vector2i origin, int[] tileData)
{
    public Vector2i Origin = origin;
    public int[] TileData = tileData;
}

/// <summary>
/// Sent when the client clicks on any active teleporter shown by a <see cref="StationTeleporterConsoleComponent"/>.
/// </summary>
[Serializable, NetSerializable]
public sealed class StationTeleporterClickMessage(NetEntity? teleporter, NetEntity? chip) : BoundUserInterfaceMessage
{
    public NetEntity? Teleporter = teleporter;
    public NetEntity? Chip = chip;
}

[Serializable, NetSerializable]
public enum TeleporterPortalVisuals
{
    Color,
}
