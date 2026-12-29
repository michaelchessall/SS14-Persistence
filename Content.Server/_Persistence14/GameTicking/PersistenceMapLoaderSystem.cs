using Content.Server.Administration.Logs;
using Content.Server.GameTicking;
using Content.Shared.Database;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Persistence14.GameTicking;

public sealed class PersistenceMapLoaderSystem : EntitySystem
{
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private IResourceManager _resourceManager = default!;
    [Dependency] private IGameTiming _gameTiming = default!;
    [Dependency] private MapLoaderSystem _loader = default!;

    public bool TrySaveMapProgressive(MapId mapId, string filePath, out string resultPath)
    {
        _map.SetPaused(mapId, true);
        bool finalSaveFound = false;
        var initial = new ResPath(filePath);
        ResPath? path = initial;
        int indof = 0;
        if (_resourceManager.UserData.Exists(initial.ToRootedPath()))
        {
            while (!finalSaveFound)
            {
                indof++;
                if (path == null) break;
                var next = new ResPath($"{filePath}{indof}");
                if (_resourceManager.UserData.Exists(next.ToRootedPath()))
                {
                    path = next;
                }
                else
                {
                    finalSaveFound = true;
                    path = new ResPath($"{filePath}{indof}");
                }
            }
        }
        var start = _gameTiming.CurTime;
        bool save_stat = _loader.TrySaveMap(mapId, path!.Value);
        var end = _gameTiming.CurTime;
        var finaltime = start - end;
        _adminLogger.Add(LogType.EventRan, LogImpact.Extreme, $"MAP SAVE STATUS: {save_stat} TIME TAKEN: {finaltime.TotalSeconds}");
        _map.SetPaused(mapId, false);
        resultPath = path.ToString() ?? filePath;
        return save_stat;
    }

    public bool TrySaveMap(MapId mapId, string filePath)
    {
        _map.SetPaused(mapId, true);
        var path = new ResPath(filePath);
        var start = _gameTiming.CurTime;
        bool save_stat = _loader.TrySaveMap(mapId, path);
        var end = _gameTiming.CurTime;
        var finaltime = start - end;
        _adminLogger.Add(LogType.EventRan, LogImpact.Extreme, $"MAP SAVE STATUS: {save_stat} TIME TAKEN: {finaltime.TotalSeconds}");
        _map.SetPaused(mapId, false);
        return save_stat;
    }
}
