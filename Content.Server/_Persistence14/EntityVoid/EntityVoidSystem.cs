using System.IO;
using System.Linq;
using System.Text;
using Content.Shared._Persistence14.EntityVoid;
using Content.Shared._Persistence14.PersistentIdentifier;
using Robust.Server.GameObjects;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.Server._Persistence14.EntityVoid;

/// <summary>
/// A system for shucking entities into the void to be handled later. Set up to allow persistent reference to these entities through a GUID.
/// </summary>
public sealed partial class EntityVoidSystem : EntitySystem
{
    [Dependency] private PersistentIdentifierSystem _pid = default!;
    [Dependency] private MapLoaderSystem _mapLoader = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IResourceManager _resourceManager = default!;
    [Dependency] private PhysicsSystem _physics = default!;

    /// <summary>
    /// Attempts to serialize an entity and remove it from the world for storage.
    /// </summary>

    public bool TryVoidEntity(EntityUid uid)
    {
        if (!Exists(uid))
            return false;

        if (HasComp<VoidedComponent>(uid)) // Don't void twice, if voided already... something is wrong.
            return false;

        AddComp<VoidedComponent>(uid);

        var id = _pid.EnsureId(uid); // Piggy backing off of PID for the GUID system. Keeps things symetric.
        var path = BuildPath(id);

        if (!_mapLoader.TrySaveEntity(uid, path))
            return false;

        QueueDel(uid);
        return true;
    }

    /// <summary>
    /// Attempts to regenerate a given ID's entity from the serialized file and place it at a given set of coordiantes.
    /// </summary>
    public bool TryReconstructEntity(string persistentId, MapCoordinates coordinates, out EntityUid uid)
    {
        uid = EntityUid.Invalid;


        var path = BuildPath(persistentId);

        // TODO: Remove this once a new engine release drops with https://github.com/space-wizards/RobustToolbox/pull/7230
        StripDistanceJointMinLength(path);

        if (!_mapLoader.TryLoadEntity(path, out var entity))
            return false;


        uid = entity.Value.Owner;
        _transform.SetMapCoordinates(uid, coordinates);
        _physics.WakeBody(uid);

        if (HasComp<VoidedComponent>(uid))
            RemComp<VoidedComponent>(uid);


        RemoveEntity(persistentId);

        return true;
    }

    /// <summary>
    /// Rewrite the file located at a given path with any lines containing 'minLength:' removed.
    /// Original file will be stored as `<paramref name="path"/>-pre-strip_yyyy-MM-dd-THH-mm-ss` as a backup in case of emergency
    /// TODO: Remove this once a new engine release drops with https://github.com/space-wizards/RobustToolbox/pull/7230
    /// </summary>
    /// <param name="path">ResPath filepath to rewrite with no minLength lines</param>
    public void StripDistanceJointMinLength(ResPath path)
    {
        path = path.ToRootedPath(); // the path the final file should use
        var oldPath = new ResPath(path + "-pre-strip_" + DateTime.Now.ToString("yyyy-MM-dd_THH-mm-ss")).ToRootedPath(); // save a backup before we make edits

        if (!_resourceManager.UserData.Exists(path))
            return; // not this functions problem, don't call this with a non-existent path without checking it in your calling function

        if (_resourceManager.UserData.Exists(oldPath))
            _resourceManager.UserData.Delete(oldPath);

        _resourceManager.UserData.Rename(path, oldPath);

        using var src = new StreamReader(
            _resourceManager.UserData.Open(oldPath, FileMode.Open, FileAccess.Read, FileShare.Read),
            Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1 << 20);

        using var dst = new StreamWriter(
            _resourceManager.UserData.Open(path, FileMode.Create, FileAccess.Write, FileShare.None),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), bufferSize: 1 << 20);

        string? line;
        while ((line = src.ReadLine()) is not null)
        {
            if (line.IndexOf("minLength:", StringComparison.Ordinal) >= 0)
                continue;
            dst.WriteLine(line);
        }

        dst.Close();


        // Dispose flushes+closes; file already truncated by FileMode.Create.


// or: using var w = res.UserData.OpenWriteText(path); w.Write(...);

        // var keptLines = File.ReadLines(path.ToString())
        //     .Where(line => !line.Contains("minLength:"))
        //     .ToList();
        //
        // File.WriteAllLines(path.ToString(), keptLines);
    }

    /// <summary>
    /// Turns an id into a path to be consumed by other void functions.
    /// </summary>
    private ResPath BuildPath(string persistentId) => new ResPath($"/EntityVoid/{persistentId}");

    /// <summary>
    /// Removes an entity file from storage, functionally deleting it.
    /// </summary>
    public void RemoveEntity(string persistentId)
    {
        var path = BuildPath(persistentId);

        if (_resourceManager.UserData.Exists(path))
            _resourceManager.UserData.Delete(path);
    }
}
