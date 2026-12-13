// Persistence Start
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server._Persistence14.GameTicking;
using Content.Server.Power.Components;
using Content.Shared._Persistence14.PersistentIdentifier;
using Content.Shared.StationTeleporter;
using Content.Shared.StationTeleporter.Components;
using Content.Shared.Teleportation.Systems;
using System.Collections.Generic;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests.StationTeleporter;

[TestOf(typeof(SharedStationTeleporterSystem))]
public sealed class StationTeleporterLinkTest : GameTest
{
    private const string Teleporter = "TestStationTeleporter";
    private const string Console = "TestStationTeleporterConsole";
    private const string Chip = "TestStationTeleporterChip";

    [TestPrototypes]
    private const string Prototypes =
        $"""
        - type: entity
          id: {Teleporter}
          components:
          - type: StationTeleporter
          - type: ApcPowerReceiver
            needsPower: false

        - type: entity
          id: {Console}
          components:
          - type: StationTeleporterConsole
          - type: ContainerContainer
            containers:
              storagebase: !type:Container

        - type: entity
          id: {Chip}
          components:
          - type: TeleporterChip
        """;

    private MapId _map;

    private EntityUid Spawn(string proto, float x)
    {
        return SEntMan.SpawnEntity(proto, new MapCoordinates(new Vector2(x, 0), _map));
    }

    private EntityUid AddChip(EntityUid console, EntityUid teleporter, float range = 512f)
    {
        var chip = Spawn(Chip, 0);
        var comp = SComp<TeleporterChipComponent>(chip);
        comp.ConnectedTeleporter = SEntMan.System<PersistentIdentifierSystem>().EnsureId(teleporter);
        comp.MaxConnectDistance = range;

        var containers = SEntMan.System<SharedContainerSystem>();
        var container = containers.GetContainer(console, "storagebase");
        Assert.That(containers.Insert(chip, container), Is.True);
        return chip;
    }

    /// <summary>
    /// Presses the link/cut button for a teleporter, as the console UI would.
    /// </summary>
    private void Click(EntityUid console, EntityUid teleporter)
    {
        object message = new StationTeleporterClickMessage(SEntMan.GetNetEntity(teleporter), null);
        SEntMan.EventBus.RaiseLocalEvent(console, message, true);
    }

    private void Link(EntityUid console, EntityUid a, EntityUid b)
    {
        Click(console, a);
        Click(console, b);
    }

    private bool Linked(EntityUid a, EntityUid b)
    {
        var id = SEntMan.System<PersistentIdentifierSystem>().EnsureId(b);
        return SEntMan.System<LinkedEntitySystem>().GetLink(a, out var link) && link.Value.TargetId == id;
    }

    /// <summary>
    /// Spawns a console and teleporters at the given positions, then waits for them to be powered.
    /// </summary>
    private async Task<(EntityUid Console, List<EntityUid> Teleporters)> Setup(params float[] positions)
    {
        _map = (await Pair.CreateTestMap()).MapId;
        EntityUid console = default;
        var teleporters = new List<EntityUid>();

        await Server.WaitPost(() =>
        {
            console = Spawn(Console, 0);
            foreach (var x in positions)
                teleporters.Add(Spawn(Teleporter, x));
        });

        await RunSeconds(1);
        return (console, teleporters);
    }

    private async Task SetPower(EntityUid teleporter, bool powered)
    {
        await Server.WaitPost(() => SComp<ApcPowerReceiverComponent>(teleporter).PowerDisabled = !powered);
        await RunSeconds(2);
    }

    private async Task AssertLinked(EntityUid a, EntityUid b, bool expected)
    {
        await Server.WaitAssertion(() => Assert.That(Linked(a, b), Is.EqualTo(expected)));
    }

    private async Task Move(EntityUid entity, float x)
    {
        await Server.WaitPost(() => SEntMan.System<SharedTransformSystem>()
            .SetMapCoordinates(entity, new MapCoordinates(new Vector2(x, 0), _map)));
        await RunSeconds(2);
    }

    [Test]
    public async Task PowerCycleRestoresLink()
    {
        var (console, t) = await Setup(1, 2);
        await Server.WaitPost(() =>
        {
            AddChip(console, t[0]);
            AddChip(console, t[1]);
            Link(console, t[0], t[1]);
        });
        await AssertLinked(t[0], t[1], true);

        await SetPower(t[0], false);
        await AssertLinked(t[0], t[1], false);

        await SetPower(t[0], true);
        await AssertLinked(t[0], t[1], true);
    }

    [Test]
    public async Task RoundStartKeepsSavedPartner()
    {
        var (console, t) = await Setup(1, 2);

        await Server.WaitAssertion(() =>
        {
            AddChip(console, t[0]);
            AddChip(console, t[1]);
            Link(console, t[0], t[1]);

            var ev = new PostInitEvent();
            SEntMan.EventBus.RaiseEvent(EventSource.Local, ref ev);

            var pid = SEntMan.System<PersistentIdentifierSystem>();
            Assert.Multiple(() =>
            {
                Assert.That(SComp<StationTeleporterComponent>(t[0]).LastLink.TargetId, Is.EqualTo(pid.EnsureId(t[1])));
                Assert.That(SComp<StationTeleporterComponent>(t[1]).LastLink.TargetId, Is.EqualTo(pid.EnsureId(t[0])));
            });
        });
    }

    [Test]
    public async Task OldPartnerDoesNotReconnect()
    {
        var (console, t) = await Setup(1, 2, 3);
        await Server.WaitPost(() =>
        {
            AddChip(console, t[0]);
            AddChip(console, t[1]);
            AddChip(console, t[2]);
            Link(console, t[0], t[1]);
        });

        await SetPower(t[1], false);
        await Server.WaitPost(() => Link(console, t[0], t[2]));
        await AssertLinked(t[0], t[2], true);
        await Server.WaitPost(() => Click(console, t[0])); // Cut by hand.

        await SetPower(t[1], true);
        await AssertLinked(t[0], t[1], false);
    }

    [TestCase(1, 100)]
    [TestCase(100, 1)]
    public async Task CannotLinkWithEitherEndOutOfRange(float first, float second)
    {
        var (console, t) = await Setup(first, second);

        await Server.WaitPost(() =>
        {
            AddChip(console, t[0], 10);
            AddChip(console, t[1], 10);
            Link(console, t[0], t[1]);
        });

        await AssertLinked(t[0], t[1], false);
    }

    [Test]
    public async Task RemovingEitherChipBreaksLink()
    {
        var (console, t) = await Setup(1, 2);
        EntityUid chipA = default;

        await Server.WaitPost(() =>
        {
            chipA = AddChip(console, t[0], 10);
            AddChip(console, t[1], 10);
            Link(console, t[0], t[1]);
        });

        await AssertLinked(t[0], t[1], true);
        await Server.WaitPost(() => SEntMan.DeleteEntity(chipA));
        await RunSeconds(1);

        await AssertLinked(t[0], t[1], false);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<StationTeleporterComponent>(t[0]).LastLink.TargetId,
                Is.EqualTo(PersistentIdentifierSystem.EmptyId));

            Assert.That(SComp<StationTeleporterComponent>(t[1]).LastLink.TargetId,
                Is.EqualTo(PersistentIdentifierSystem.EmptyId));
        });
    }

    [Test]
    public async Task EachEndUsesItsOwnChipRange()
    {
        var (console, t) = await Setup(5, 50);

        await Server.WaitPost(() =>
        {
            AddChip(console, t[0], 10);
            AddChip(console, t[1], 100);
            Link(console, t[0], t[1]);
        });

        await RunSeconds(2);
        await AssertLinked(t[0], t[1], true);

        // The long range end can go further out.
        await Move(t[1], 90);
        await AssertLinked(t[0], t[1], true);

        // The short range end can't.
        await Move(t[0], 20);
        await AssertLinked(t[0], t[1], false);
    }

    [Test]
    public async Task DestroyedConsoleCutsLink()
    {
        var (console, t) = await Setup(1, 2);
        await Server.WaitPost(() =>
        {
            AddChip(console, t[0]);
            AddChip(console, t[1]);
            Link(console, t[0], t[1]);
        });

        await Server.WaitPost(() => SEntMan.DeleteEntity(console));
        await RunSeconds(2);

        await AssertLinked(t[0], t[1], false);
    }
}
// Persistence End
