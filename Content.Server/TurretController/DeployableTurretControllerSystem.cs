using Content.Server.CrewAssignments.Systems;
using Content.Server.DeviceNetwork.Systems;
using Content.Server.Station.Systems;
using Content.Shared.DeviceNetwork.Components;
using Content.Shared.DeviceNetwork.Events;
using Content.Shared.DeviceNetwork.Systems;
using Content.Shared.TurretController;
using Content.Shared.Turrets;
using Content.Shared.CrewAssignments.Components;
using Content.Shared.Station;
using Content.Shared.Station.Components;
using Robust.Server.GameObjects;
using System.Linq;
using Content.Server.Administration.Logs;
using Content.Shared.Database;

namespace Content.Server.TurretController;

/// <inheritdoc/>
public sealed partial class DeployableTurretControllerSystem : SharedDeployableTurretControllerSystem
{
    [Dependency] private UserInterfaceSystem _userInterfaceSystem = default!;
    [Dependency] private DeviceNetworkSystem _deviceNetwork = default!;
    [Dependency] private DeviceListSystem _deviceList = default!;
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private SharedStationSystem _station = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DeployableTurretControllerComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<StationGridAddedEvent>(OnStationGridAdded);
        SubscribeLocalEvent<StationGridRemovedEvent>(OnStationGridRemoved);
        SubscribeLocalEvent<StationCreateAssignment>(OnAssignmentCreate);
        SubscribeLocalEvent<StationDeleteAssignment>(OnAssignmentDelete);
        SubscribeLocalEvent<StationRenameAssignment>(OnAssignmentRename);
    }

    private void OnStartup(Entity<DeployableTurretControllerComponent> ent, ref ComponentStartup args)
    {
        UpdateNewStationGridAccess(ent);
    }

    private void OnStationGridAdded(StationGridAddedEvent args) => CheckGridClaimChange(args.GridId);

    private void OnStationGridRemoved(StationGridRemovedEvent args) => CheckGridClaimChange(args.GridId);

    private void OnAssignmentCreate(StationCreateAssignment args) => CheckStationAssignmentChange(args.StationId);

    private void OnAssignmentDelete(StationDeleteAssignment args) => CheckStationAssignmentChange(args.StationId);

    private void OnAssignmentRename(StationRenameAssignment args) => CheckStationAssignmentChange(args.StationId);

    private void UpdateNewStationGridAccess(Entity<DeployableTurretControllerComponent> ent)
    {
        ent.Comp.AccessAssignments.Clear();
        ent.Comp.AssignmentIdtoString.Clear();
        var station = _station.GetOwningStation(ent);
        if (station != null && TryComp<CrewAssignmentsComponent>(station.Value, out var crewAssignments))
        {
            foreach (var crewAssignment in crewAssignments.CrewAssignments)
            {
                ent.Comp.AccessAssignments.Add(crewAssignment.Value.ID);
                ent.Comp.AssignmentIdtoString[crewAssignment.Value.ID] = crewAssignment.Value.Name;
            }
        }

        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnBUIOpened(Entity<DeployableTurretControllerComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateNewStationGridAccess(ent);

        if (!TryComp<DeviceNetworkComponent>(ent, out var deviceNetwork))
            return;

        var payload = new TurretControllerRequestPayload();
        foreach (var (address, _) in _deviceList.GetDeviceList(ent.Owner))
        {
            _deviceNetwork.SendPacket((ent.Owner, deviceNetwork), address, ref payload);
        }

        UpdateUIState(ent);
    }

    [SubscribeLocalEvent]
    private void OnDeviceListUpdate(Entity<DeployableTurretControllerComponent> ent, ref DeviceListUpdateEvent args)
    {
        if (!TryComp<DeviceNetworkComponent>(ent, out var deviceNetwork))
            return;

        // List of new added turrets
        var turretsToAdd = args.Devices.Except(args.OldDevices);

        // Request data from newly linked devices
        var payload = new TurretControllerRequestPayload();

        foreach (var turretUid in turretsToAdd)
        {
            if (!HasComp<DeployableTurretComponent>(turretUid))
                continue;

            if (!TryComp<DeviceNetworkComponent>(turretUid, out var turretDeviceNetwork))
                continue;

            _deviceNetwork.SendPacket((ent.Owner, deviceNetwork), turretDeviceNetwork.Address, ref payload);
        }

        // Remove newly unlinked devices
        var turretsToRemove = args.OldDevices.Except(args.Devices);
        var refreshUi = false;

        foreach (var turretUid in turretsToRemove)
        {
            if (!TryComp<DeviceNetworkComponent>(turretUid, out var turretDeviceNetwork))
                continue;

            if (ent.Comp.LinkedTurrets.Remove(turretDeviceNetwork.Address))
                refreshUi = true;
        }

        if (refreshUi)
            UpdateUIState(ent);
    }

    [SubscribeLocalEvent]
    private void OnPacketReceived(Entity<DeployableTurretControllerComponent> ent, ref DeviceNetworkPacketEvent<TurretStatePayload> args)
    {
        if (!TryComp<DeviceNetworkComponent>(ent, out var deviceNetwork) || deviceNetwork.ReceiveFrequency != args.Frequency)
            return;

        // If an update was received from a turret, connect to it and update the UI

        ent.Comp.LinkedTurrets[args.SenderAddress] = args.Data.State;
        UpdateUIState(ent);
    }

    protected override void ChangeArmamentSetting(Entity<DeployableTurretControllerComponent> ent, int armamentState, EntityUid? user = null)
    {
        base.ChangeArmamentSetting(ent, armamentState, user);

        if (!TryComp<DeviceNetworkComponent>(ent, out var device))
            return;

        // Update linked turrets' armament statuses
        var payload = new TurretControllerSetArmamentPayload
        {
            ArmamentState = armamentState,
        };

        _adminLogger.Add(LogType.ItemConfigure, LogImpact.Medium, $"{ToPrettyString(user)} set {ToPrettyString(ent)} to {armamentState}");

        _deviceNetwork.SendPacket((ent.Owner, device), null, ref payload);
    }

    protected override void ChangeExemptAccessAssignments(
        Entity<DeployableTurretControllerComponent> ent,
        HashSet<int> exemptions,
        bool enabled,
        EntityUid? user = null
    )
    {
        base.ChangeExemptAccessAssignments(ent, exemptions, enabled, user);

        if (!TryComp<DeviceNetworkComponent>(ent, out var device) ||
            !TryComp<TurretTargetSettingsComponent>(ent, out var turretTargetingSettings))
            return;

        // Update linked turrets' target selection exemptions
        var payload = new TurretControllerSetAccessAssignmentPayload
        {
            AccessAssignments = turretTargetingSettings.ExemptAccessAssignments,
        };

        foreach (var exemption in exemptions)
        {
            _adminLogger.Add(LogType.ItemConfigure, LogImpact.Medium, $"{ToPrettyString(user)} set {ToPrettyString(ent)} authorization of {exemption} to {enabled}");
        }

        _deviceNetwork.SendPacket((ent.Owner, device), null, ref payload);
    }

    protected override void ChangeExemptAccessName(
        Entity<DeployableTurretControllerComponent> ent,
        HashSet<string> exemptions,
        bool delete,
        EntityUid? user = null
    )
    {
        base.ChangeExemptAccessName(ent, exemptions, delete, user);

        if (!TryComp<DeviceNetworkComponent>(ent, out var device) ||
            !TryComp<TurretTargetSettingsComponent>(ent, out var turretTargetingSettings))
            return;

        var payload = new TurretControllerSetAccessNamePayload
        {
            AccessNames = turretTargetingSettings.ExemptAccessNames,
        };

        foreach (var exemption in exemptions)
        {
            _adminLogger.Add(LogType.ItemConfigure, LogImpact.Medium, $"{ToPrettyString(user)} set {ToPrettyString(ent)} authorization of {exemption} to {delete}");
        }

        _deviceNetwork.SendPacket((ent.Owner, device), null, ref payload);
    }

    protected override void ClearExemptAccessAssignments(Entity<DeployableTurretControllerComponent> ent)
    {
        base.ClearExemptAccessAssignments(ent);

        if (!TryComp<DeviceNetworkComponent>(ent, out var device) ||
            !TryComp<TurretTargetSettingsComponent>(ent, out var turretTargetingSettings))
            return;

        var payload = new TurretControllerSetAccessAssignmentPayload
        {
            AccessAssignments = turretTargetingSettings.ExemptAccessAssignments,
        };
        _deviceNetwork.SendPacket((ent.Owner, device), null, ref payload);
    }

    protected override void ClearExemptAccessNames(Entity<DeployableTurretControllerComponent> ent)
    {
        base.ClearExemptAccessNames(ent);

        if (!TryComp<DeviceNetworkComponent>(ent, out var device) ||
            !TryComp<TurretTargetSettingsComponent>(ent, out var turretTargetingSettings))
            return;

        var payload = new TurretControllerSetAccessNamePayload
        {
            AccessNames = turretTargetingSettings.ExemptAccessNames,
        };
        _deviceNetwork.SendPacket((ent.Owner, device), null, ref payload);
    }

    private void CheckGridClaimChange(EntityUid grid)
    {
        var query = EntityQueryEnumerator<DeployableTurretControllerComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            if (Transform(uid).ParentUid != grid)
                continue;

            var ent = new Entity<DeployableTurretControllerComponent>(uid, component);
            ClearExemptAccessAssignments(ent);
            ClearExemptAccessNames(ent);
            UpdateNewStationGridAccess(ent);
        }
    }

    private void CheckStationAssignmentChange(EntityUid station)
    {
        var query = EntityQueryEnumerator<DeployableTurretControllerComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            if (_station.GetOwningStation(uid) != station)
                continue;

            var ent = new Entity<DeployableTurretControllerComponent>(uid, component);
            ClearExemptAccessAssignments(ent);
            UpdateNewStationGridAccess(ent);
        }
    }

    private void UpdateUIState(Entity<DeployableTurretControllerComponent> ent)
    {
        var turretStates = new Dictionary<string, string>();

        foreach (var (address, state) in ent.Comp.LinkedTurrets)
        {
            var stateName = state.ToString().ToLower();
            var stateDesc = Loc.GetString("turret-controls-window-turret-" + stateName);
            turretStates.Add(address, stateDesc);
        }

        var uiState = new DeployableTurretControllerBoundInterfaceState(turretStates);
        _userInterfaceSystem.SetUiState(ent.Owner, DeployableTurretControllerUiKey.Key, uiState);
    }
}
