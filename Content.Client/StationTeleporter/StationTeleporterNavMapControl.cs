
using System.Numerics;
using Content.Client.Pinpointer.UI;
using Content.Shared.Atmos;
using Content.Shared.Pinpointer;
using Content.Shared.StationTeleporter;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.Map;

namespace Content.Client.StationTeleporter;

public sealed partial class StationTeleporterNavMapControl : NavMapControl
{
    /// <summary>
    /// The stations a console connects can be as far apart as a chip can locate (1024m by default), so allow zooming
    /// out far enough to see more than one of them at once.
    /// </summary>
    private const float MaxZoomOutRange = 1100f;

    private const float AirlockInset = 0.165f;
    private const int MinLabelFontSize = 6;

    private static readonly Color RemoteLabelColor = Color.Aqua;

    private readonly HashSet<(Vector2, Vector2)> _linkedTeleportersCoordinates = new();
    private readonly List<RemoteGrid> _remoteGrids = new();

    private readonly SharedTransformSystem _transformSystem;
    private readonly IResourceCache _cache;

    // Reused every frame to hold the screen positions of the vertices being drawn.
    private Vector2[] _screenBuffer = new Vector2[256];

    public StationTeleporterNavMapControl()
    {
        _transformSystem = EntManager.System<SharedTransformSystem>();
        _cache = IoCManager.Resolve<IResourceCache>();

        MaxSelectableDistance = 30f;
        WorldMaxRange = MaxZoomOutRange;

        WallColor = new Color(32, 96, 128);
        TileColor = new Color(12, 50, 69);
        BackgroundColor = Color.FromSrgb(TileColor.WithAlpha(BackgroundOpacity));

        PostWallDrawingAction += DrawRemoteGrids;
        PostWallDrawingAction += DrawAllTeleporterLinks;
    }

    public void CenterToMapPosition(Vector2 mapPosition)
    {
        if (Xform == null || MapUid == null)
            return;

        var localPosition = Vector2.Transform(
            mapPosition,
            _transformSystem.GetInvWorldMatrix(Xform));

        CenterToCoordinates(
            new EntityCoordinates(MapUid.Value, localPosition));
    }

    public void AddTeleporterLink(Vector2 first, Vector2 second)
    {
        _linkedTeleportersCoordinates.Add((first, second));
    }

    public void ClearTeleporterLinks()
    {
        _linkedTeleportersCoordinates.Clear();
    }

    /// <summary>
    /// Replaces the set of other grids that are drawn next to the one this control is showing.
    /// </summary>
    public void SetRemoteGrids(List<StationTeleporterGridData> grids)
    {
        _remoteGrids.Clear();

        foreach (var grid in grids)
            _remoteGrids.Add(BuildRemoteGrid(grid));
    }

    private void DrawRemoteGrids(DrawingHandleScreen handle)
    {
        if (Xform == null || _remoteGrids.Count == 0)
            return;

        var worldToConsole = _transformSystem.GetInvWorldMatrix(Xform);
        var offset = GetOffset();
        var wallColor = Color.ToSrgb(WallColor);

        var fontSize = (int) Math.Round(1 / WorldRange * DefaultDisplayedRange * UIScale * 8, 0);
        VectorFont? font = null;
        if (fontSize >= MinLabelFontSize)
            font = new VectorFont(_cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Bold.ttf"), fontSize);

        foreach (var grid in _remoteGrids)
        {
            var toConsole = grid.GridToWorld * worldToConsole;

            if (IsOffScreen(grid, toConsole, offset))
                continue;

            DrawTransformed(handle, DrawPrimitiveTopology.TriangleList, grid.Floor, toConsole, offset, TileColor);
            DrawTransformed(handle, DrawPrimitiveTopology.LineList, grid.Lines, toConsole, offset, wallColor);

            if (font == null || grid.Name == string.Empty)
                continue;

            var center = ToScreen((grid.BoundsMin + grid.BoundsMax) / 2f, toConsole, offset);
            var dimensions = handle.GetDimensions(font, grid.Name, 1f);
            handle.DrawRect(new UIBox2(center - dimensions / 2 - new Vector2(5f, 3f), center + dimensions / 2 + new Vector2(5f, 3f)), BackgroundColor);
            handle.DrawString(font, center - dimensions / 2, grid.Name, RemoteLabelColor);
        }
    }

    private Vector2 ToScreen(Vector2 gridLocal, in Matrix3x2 toConsole, Vector2 offset)
    {
        var position = Vector2.Transform(gridLocal, toConsole) - offset;
        return ScalePosition(new Vector2(position.X, -position.Y));
    }

    /// <summary>
    /// Whether the grid is so far outside of what is shown that drawing it is pointless.
    /// </summary>
    private bool IsOffScreen(RemoteGrid grid, in Matrix3x2 toConsole, Vector2 offset)
    {
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);

        Span<Vector2> corners =
        [
            grid.BoundsMin,
            new(grid.BoundsMax.X, grid.BoundsMin.Y),
            grid.BoundsMax,
            new(grid.BoundsMin.X, grid.BoundsMax.Y),
        ];

        foreach (var corner in corners)
        {
            var screen = ToScreen(corner, toConsole, offset);
            min = Vector2.Min(min, screen);
            max = Vector2.Max(max, screen);
        }

        // Generous margin, the drawing area isn't exactly the size of the control.
        var size = new Vector2(PixelSize.X, PixelSize.Y);
        return max.X < -size.X || max.Y < -size.Y || min.X > size.X * 2f || min.Y > size.Y * 2f;
    }

    private void DrawTransformed(
        DrawingHandleScreen handle,
        DrawPrimitiveTopology topology,
        Vector2[] vertices,
        in Matrix3x2 toConsole,
        Vector2 offset,
        Color color)
    {
        if (vertices.Length == 0)
            return;

        if (_screenBuffer.Length < vertices.Length)
            _screenBuffer = new Vector2[Math.Max(vertices.Length, _screenBuffer.Length * 2)];

        for (var i = 0; i < vertices.Length; i++)
            _screenBuffer[i] = ToScreen(vertices[i], toConsole, offset);

        handle.DrawPrimitives(topology, _screenBuffer.AsSpan(0, vertices.Length), color);
    }

    private void DrawAllTeleporterLinks(DrawingHandleScreen handle)
    {
        if (Xform == null)
            return;

        var inverse = _transformSystem.GetInvWorldMatrix(Xform);

        foreach (var link in _linkedTeleportersCoordinates)
        {
            var pos1 = Vector2.Transform(link.Item1, inverse) - GetOffset();
            pos1 = ScalePosition(new Vector2(pos1.X, -pos1.Y));

            var pos2 = Vector2.Transform(link.Item2, inverse) - GetOffset();
            pos2 = ScalePosition(new Vector2(pos2.X, -pos2.Y));

            handle.DrawLine(pos1, pos2, Color.Aqua);
        }
    }

    /// <summary>
    /// Converts the nav map chunks of a grid into floor triangles and wall lines, in the grid's own coordinates.
    /// </summary>
    /// <remarks>
    /// Simpler than how <see cref="NavMapControl"/> draws its own grid: thin walls and airlocks are plain lines,
    /// which is enough for a station that is only there to show where a link goes.
    /// </remarks>
    private static RemoteGrid BuildRemoteGrid(StationTeleporterGridData data)
    {
        var tileSize = Math.Max(data.TileSize, 1);

        // Flatten the chunks so that neighbors across a chunk border can be looked up.
        var tiles = new Dictionary<Vector2i, int>();
        foreach (var chunk in data.Chunks)
        {
            var length = Math.Min(chunk.TileData.Length, SharedNavMapSystem.ArraySize);
            for (var i = 0; i < length; i++)
            {
                if (chunk.TileData[i] == 0)
                    continue;

                var tile = chunk.Origin * SharedNavMapSystem.ChunkSize + SharedNavMapSystem.GetTileFromIndex(i);
                tiles[tile] = chunk.TileData[i];
            }
        }

        var floor = new List<Vector2>();
        var lines = new List<Vector2>();
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);

        foreach (var (tile, value) in tiles)
        {
            var x = tile.X * tileSize;
            var y = tile.Y * tileSize;
            var bottomLeft = new Vector2(x, y);
            var topRight = new Vector2(x + tileSize, y + tileSize);

            min = Vector2.Min(min, bottomLeft);
            max = Vector2.Max(max, topRight);

            if ((value & SharedNavMapSystem.FloorMask) != 0)
            {
                var topLeft = new Vector2(x, y + tileSize);
                var bottomRight = new Vector2(x + tileSize, y);

                floor.Add(bottomLeft);
                floor.Add(bottomRight);
                floor.Add(topRight);
                floor.Add(bottomLeft);
                floor.Add(topRight);
                floor.Add(topLeft);
            }

            var walls = (value & SharedNavMapSystem.WallMask) >> (int) NavMapChunkType.Wall;
            if (walls != 0)
                AddWalls(lines, tiles, tile, walls, x, y, tileSize);

            if ((value & SharedNavMapSystem.AirlockMask) != 0)
                AddAirlock(lines, x, y, tileSize);
        }

        if (tiles.Count == 0)
        {
            min = Vector2.Zero;
            max = Vector2.Zero;
        }

        return new RemoteGrid
        {
            Name = data.Name,
            GridToWorld = Matrix3Helpers.CreateTransform(data.WorldPosition, data.WorldRotation),
            Floor = floor.ToArray(),
            Lines = lines.ToArray(),
            BoundsMin = min,
            BoundsMax = max,
        };
    }

    private static void AddWalls(
        List<Vector2> lines,
        Dictionary<Vector2i, int> tiles,
        Vector2i tile,
        int walls,
        int x,
        int y,
        int tileSize)
    {
        var north = (int) AtmosDirection.North;
        var south = (int) AtmosDirection.South;
        var east = (int) AtmosDirection.East;
        var west = (int) AtmosDirection.West;

        var bottomLeft = new Vector2(x, y);
        var bottomRight = new Vector2(x + tileSize, y);
        var topLeft = new Vector2(x, y + tileSize);
        var topRight = new Vector2(x + tileSize, y + tileSize);

        if (walls == SharedNavMapSystem.AllDirMask)
        {
            // A full wall only needs its outline where the neighbor doesn't continue it.
            if (!HasWall(tiles, tile + Vector2i.Up, south))
                AddLine(lines, topLeft, topRight);
            if (!HasWall(tiles, tile + Vector2i.Down, north))
                AddLine(lines, bottomLeft, bottomRight);
            if (!HasWall(tiles, tile + Vector2i.Right, west))
                AddLine(lines, bottomRight, topRight);
            if (!HasWall(tiles, tile + Vector2i.Left, east))
                AddLine(lines, bottomLeft, topLeft);

            AddLine(lines, topLeft, bottomRight);
            return;
        }

        // Thin walls only occupy some of the tile's edges.
        if ((walls & north) != 0)
            AddLine(lines, topLeft, topRight);
        if ((walls & south) != 0)
            AddLine(lines, bottomLeft, bottomRight);
        if ((walls & east) != 0)
            AddLine(lines, bottomRight, topRight);
        if ((walls & west) != 0)
            AddLine(lines, bottomLeft, topLeft);
    }

    private static void AddAirlock(List<Vector2> lines, int x, int y, int tileSize)
    {
        var bottomLeft = new Vector2(x + AirlockInset, y + AirlockInset);
        var topRight = new Vector2(x + tileSize - AirlockInset, y + tileSize - AirlockInset);
        var bottomRight = new Vector2(topRight.X, bottomLeft.Y);
        var topLeft = new Vector2(bottomLeft.X, topRight.Y);

        AddLine(lines, bottomLeft, bottomRight);
        AddLine(lines, bottomRight, topRight);
        AddLine(lines, topRight, topLeft);
        AddLine(lines, topLeft, bottomLeft);
    }

    private static bool HasWall(Dictionary<Vector2i, int> tiles, Vector2i tile, int direction)
    {
        return tiles.TryGetValue(tile, out var value) &&
               (((value & SharedNavMapSystem.WallMask) >> (int) NavMapChunkType.Wall) & direction) != 0;
    }

    private static void AddLine(List<Vector2> lines, Vector2 from, Vector2 to)
    {
        lines.Add(from);
        lines.Add(to);
    }

    /// <summary>
    /// A grid other than the one being displayed, drawn from a snapshot sent by the server.
    /// </summary>
    private sealed class RemoteGrid
    {
        public string Name = string.Empty;

        /// <summary>
        /// Takes grid coordinates to map coordinates.
        /// </summary>
        public Matrix3x2 GridToWorld = Matrix3x2.Identity;

        /// <summary>
        /// Triangle list, in grid coordinates.
        /// </summary>
        public Vector2[] Floor = [];

        /// <summary>
        /// Line list, in grid coordinates.
        /// </summary>
        public Vector2[] Lines = [];

        public Vector2 BoundsMin;
        public Vector2 BoundsMax;
    }
}
