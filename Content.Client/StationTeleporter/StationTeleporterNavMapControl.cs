
using System.Numerics;
using Content.Client.Pinpointer.UI;
using Content.Shared.StationTeleporter;
using Robust.Client.Graphics;
using Robust.Shared.Map;

namespace Content.Client.StationTeleporter;

public sealed partial class StationTeleporterNavMapControl : NavMapControl
{
    /// <summary>
    /// The stations a console connects can be as far apart as a chip can locate (1024m by default), so allow zooming
    /// out far enough to see more than one of them at once.
    /// </summary>
    private const float MaxZoomOutRange = 1100f;
    private readonly HashSet<(Vector2, Vector2)> _linkedTeleportersCoordinates = new();

    private readonly SharedTransformSystem _transformSystem;


    public StationTeleporterNavMapControl()
    {
        _transformSystem = EntManager.System<SharedTransformSystem>();

        MaxSelectableDistance = 30f;
        WorldMaxRange = MaxZoomOutRange;

        WallColor = new Color(32, 96, 128);
        TileColor = new Color(12, 50, 69);
        BackgroundColor = Color.FromSrgb(TileColor.WithAlpha(BackgroundOpacity));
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
}
