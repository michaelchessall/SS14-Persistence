using Content.Server._Persistence14.Medical; // Persistence
using Content.Server.Administration;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Popups;
using Content.Server.Preferences.Managers;
using Content.Server.Radio.EntitySystems;
using Content.Shared._Offbrand.StatusEffects;
using Content.Shared._Persistence14.CCVars;
using Content.Shared.AcceptDeath;
using Content.Shared.Chat;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Events;
using Content.Shared.Mobs.Systems;
using Content.Shared.Players;
using Content.Shared.Preferences;
using Content.Shared.Radio;
using Content.Shared.Speech.Muting;
using Content.Shared.StatusEffectNew;
using Content.Shared.Tag;
using Robust.Server.Console;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Sources;
using Robust.Shared.Configuration;
using Robust.Shared.Map; // Persistence
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server.Mobs;

/// <summary>
///     Handles performing crit-specific actions.
/// </summary>
public sealed partial class CritMobActionsSystem : EntitySystem
{
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private DeathgaspSystem _deathgasp = default!;
    [Dependency] private IServerConsoleHost _host = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private PopupSystem _popupSystem = default!;
    [Dependency] private QuickDialogSystem _quickDialog = default!;
    [Dependency] private StatusEffectsSystem _statusEffects = default!;
    // Start Persistence
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private IServerPreferencesManager _prefsManager = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private RadioSystem _radio = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IConfigurationManager _configurationManager = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private IPrototypeManager _protoMan = default!;
    // End Persistence

    private const int MaxLastWordsLength = 30;
    private static readonly ProtoId<TagPrototype> NoGibTag = "NoGib"; // Persistence: Gib prevention

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MobStateActionsComponent, CritSuccumbEvent>(OnSuccumb);
        SubscribeLocalEvent<MobStateActionsComponent, CritFakeDeathEvent>(OnFakeDeath);
        SubscribeLocalEvent<MobStateActionsComponent, CritLastWordsEvent>(OnLastWords);
        SubscribeLocalEvent<MobStateActionsComponent, AcceptDeathEvent>(OnAcceptDeath); // Persistence: PK Opt-in
        SubscribeLocalEvent<MobStateActionsComponent, AcceptDeathFinalizeMessage>(FinalizeAcceptDeath); // Persistence: PK Opt-in
        SubscribeLocalEvent<MobStateActionsComponent, AcceptDeathSOSMessage>(TriggerSOS); // Persistence: SOS broadcast
    }



    private void OnSuccumb(EntityUid uid, MobStateActionsComponent component, CritSuccumbEvent args)
    {
        if (!TryComp<ActorComponent>(uid, out var actor) || !_mobState.IsCritical(uid))
            return;

        _host.ExecuteCommand(actor.PlayerSession, "ghost");
        args.Handled = true;
    }

    private void OnFakeDeath(EntityUid uid, MobStateActionsComponent component, CritFakeDeathEvent args)
    {
        if (!_mobState.IsCritical(uid))
            return;

        if (_statusEffects.HasEffectComp<MutedStatusEffectComponent>(uid))
        {
            _popupSystem.PopupEntity(Loc.GetString("fake-death-muted"), uid, uid);
            return;
        }

        args.Handled = _deathgasp.Deathgasp(uid);
    }

    private void OnLastWords(EntityUid uid, MobStateActionsComponent component, CritLastWordsEvent args)
    {
        if (!TryComp<ActorComponent>(uid, out var actor))
            return;

        _quickDialog.OpenDialog(actor.PlayerSession, Loc.GetString("action-name-crit-last-words"), "",
            (string lastWords) =>
            {
                // if a person is gibbed/deleted, they can't say last words
                if (Deleted(uid))
                    return;

                // Intentionally does not check for muteness
                if (actor.PlayerSession.AttachedEntity != uid
                    || !_mobState.IsCritical(uid))
                    return;

                if (lastWords.Length > MaxLastWordsLength)
                {
                    lastWords = lastWords.Substring(0, MaxLastWordsLength);
                }
                lastWords += "...";

                _chat.TrySendInGameICMessage(uid, lastWords, InGameICChatType.Whisper, ChatTransmitRange.Normal, checkRadioPrefix: false, ignoreActionBlocker: true);
                _host.ExecuteCommand(actor.PlayerSession, "ghost");
            });

        args.Handled = true;
    }

    // Start Persistence: Death Network, PK opt-in, and SOS
    public void ToggleUi(EntityUid user, EntityUid jobnetEnt, MobStateActionsComponent? component = null)
    {
        if (!Resolve(user, ref component))
            return;

        if (!TryComp<ActorComponent>(user, out var actor))
            return;

        if (!_ui.TryToggleUi(user, AcceptDeathUiKey.Key, actor.PlayerSession))
            return;

        MobState? currentState = null;
        if (TryComp<MobStateComponent>(user, out var mobState))
            currentState = mobState.CurrentState;

        UpdateUserInterface(user, jobnetEnt, component, currentState);
    }
    public void UpdateUserInterface(EntityUid? user, EntityUid jobnet, MobStateActionsComponent? component = null, MobState? mobState = null)
    {
        if (!Resolve(jobnet, ref component) || user == null || component == null)
            return;

        var state = new AcceptDeathUpdateState(component.AcceptDeathCooldown - _timing.CurTime, component.SOSCooldown - _timing.CurTime, mobState);
        _ui.SetUiState(jobnet, AcceptDeathUiKey.Key, state);
    }
    private void OnAcceptDeath(EntityUid uid, MobStateActionsComponent component, AcceptDeathEvent args)
    {
        ToggleUi(args.Performer, uid, component);
    }

    public bool ValidateAcceptDeath(EntityUid uid, MobStateActionsComponent component)
    {
        if (component.AcceptDeathCooldown > _timing.CurTime) return false;
        TryComp<MobStateComponent>(uid, out var state);
        if (state == null) return false;
        if (state.CurrentState != MobState.Dead) return false;
        return true;
    }

    public bool ValidateSOS(EntityUid uid, MobStateActionsComponent component, out MobState? currentState)
    {
        currentState = null;
        if (component.SOSCooldown > _timing.CurTime) return false;
        TryComp<MobStateComponent>(uid, out var state);
        if (state == null) return false;
        if (state.CurrentState == MobState.Alive) return false;
        currentState = state.CurrentState;
        return true;
    }

    public EntityUid EnsureDeathNetworkSpeaker(EntityCoordinates coords)
    {
        if (!EntityQueryEnumerator<DeathNetworkSpeakerComponent>().MoveNext(out var defaultSpeaker, out _))
        {
            defaultSpeaker = Spawn("DeathNetworkSpeaker", coords);
        }
        return defaultSpeaker;
    }

    private void TriggerSOS(EntityUid uid, MobStateActionsComponent component, AcceptDeathSOSMessage args)
    {
        if (!ValidateSOS(uid, component, out var state))
        {
            return;
        }
        var xform = Transform(uid);
        var mapPos = _transform.GetWorldPosition(xform);

        var overrideEv = new GetSosOverrideEvent(speakerOverride: EnsureDeathNetworkSpeaker(xform.Coordinates));
        RaiseLocalEvent(uid, overrideEv);
        var message = "";
        if (state == MobState.Critical) message = overrideEv.MessageOverride ?? $"{Name(uid)} is in critical condition at ({mapPos.X:F1}, {mapPos.Y:F1}) and is broadcasting an SOS.";
        else message = overrideEv.MessageOverride ?? $"{Name(uid)} has died at ({mapPos.X:F1}, {mapPos.Y:F1}) and is broadcasting an SOS.";

        var speaker = overrideEv.SpeakerOverride ?? uid;
        var commonID = "Common";
        var common = _protoMan.Index<RadioChannelPrototype>(commonID);
        _radio.SendRadioMessage(speaker, message, common, speaker, escapeMarkup: true, useNetworkOverride: true, transmitterRange: float.PositiveInfinity);
        var cooldown = TimeSpan.FromSeconds(_configurationManager.GetCVar(PersistenceCVars.SOSCooldown));
        component.SOSCooldown = _timing.CurTime + cooldown;
        UpdateUserInterface(uid, uid, component, state);
    }

    private void FinalizeAcceptDeath(EntityUid uid, MobStateActionsComponent component, AcceptDeathFinalizeMessage args)
    {
        if (!ValidateAcceptDeath(uid, component))
        {
            return;
        }

        if (!TryComp<ActorComponent>(uid, out var actor))
            return;

        _quickDialog.OpenDialog(actor.PlayerSession,
            "Accept Death",
            "Give up on your character being revived and return to the Lobby to make a new character. Your character will be permanently deleted.",
            (string lastWords) =>
            {
                TryComp<MobStateComponent>(uid, out var state);
                if (state != null && !_mobState.IsDead(uid))
                    return;

                if (actor.PlayerSession.AttachedEntity != uid)
                    return;
                if (!ValidateAcceptDeath(uid, component))
                {
                    return;
                }
                var foundSlot = 0;
                PlayerPreferences playerPrefs = _prefsManager.GetPreferences(actor.PlayerSession.UserId);
                var mind = actor.PlayerSession.GetMind();
                string charName = "";
                if (TryComp<MindComponent>(mind, out var mindComp))
                {
                    var name = mindComp.CharacterName;
                    if (name != null)
                    {
                        charName = name;
                    }
                }

                foreach (var pair in playerPrefs.Characters)
                {
                    var profile = pair.Value;
                    if (profile.Name == charName)
                    {
                        foundSlot = pair.Key;
                    }
                }

                _tag.RemoveTag(uid, NoGibTag);
                _prefsManager.DeleteCharacter(foundSlot, actor.PlayerSession.UserId, actor.PlayerSession);
                _ticker.Respawn(actor.PlayerSession);
            });

    }
    // End Persistence
}
