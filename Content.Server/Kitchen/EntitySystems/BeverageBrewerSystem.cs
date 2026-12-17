using System.Linq;
using Content.Server.Hands.Systems;
using Content.Server.Kitchen.Components;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Destructible;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Kitchen;
using Content.Shared.Popups;
using Content.Shared.Power;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Stacks;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server.Kitchen.EntitySystems;

public sealed partial class BeverageBrewerSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly INetManager _net = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly ItemSlotsSystem _itemSlots = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solutionContainer = default!;
    [Dependency] private readonly SharedPowerReceiverSystem _power = default!;
    [Dependency] private readonly SharedPowerStateSystem _powerState = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedStackSystem _stack = default!;
    [Dependency] private readonly SharedDestructibleSystem _destructible = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly BeverageRecipeManager _recipeManager = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BeverageBrewerComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<BeverageBrewerComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<BeverageBrewerComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<BeverageBrewerComponent, InteractUsingEvent>(OnInteractUsing, after: [typeof(ItemSlotsSystem)]);
        SubscribeLocalEvent<BeverageBrewerComponent, EntInsertedIntoContainerMessage>(OnContainerModified);
        SubscribeLocalEvent<BeverageBrewerComponent, EntRemovedFromContainerMessage>(OnContainerModified);
        SubscribeLocalEvent<BeverageBrewerComponent, ContainerIsInsertingAttemptEvent>(OnContainerInsertingAttempt);
        SubscribeLocalEvent<BeverageBrewerComponent, ContainerIsRemovingAttemptEvent>(OnContainerRemovingAttempt);
        SubscribeLocalEvent<BeverageBrewerComponent, PowerChangedEvent>(OnPowerChanged);

        SubscribeLocalEvent<InsideBeverageBrewerComponent, SolutionChangedEvent>(OnBeakerSolutionChanged);

        SubscribeLocalEvent<BeverageBrewerComponent, BeverageBrewerSelectRecipeMessage>(OnSelectRecipe);
        SubscribeLocalEvent<BeverageBrewerComponent, BeverageBrewerStartMessage>(OnStart);
        SubscribeLocalEvent<BeverageBrewerComponent, BeverageBrewerEjectSolidsMessage>(OnEjectSolids);
        SubscribeLocalEvent<BeverageBrewerComponent, BeverageBrewerEjectSolidMessage>(OnEjectSolid);
    }

    private void OnInit(Entity<BeverageBrewerComponent> ent, ref ComponentInit args)
    {
        ent.Comp.SolidContainer = _container.EnsureContainer<Container>(ent.Owner, BeverageBrewerComponent.SolidContainerId);
    }

    private void OnShutdown(Entity<BeverageBrewerComponent> ent, ref ComponentShutdown args)
    {
        ent.Comp.AudioStream = _audio.Stop(ent.Comp.AudioStream);
        _powerState.TrySetWorkingState(ent.Owner, false);
    }

    private void OnUiOpened(Entity<BeverageBrewerComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUi(ent);
    }

    private void OnBeakerSolutionChanged(Entity<InsideBeverageBrewerComponent> ent, ref SolutionChangedEvent args)
    {
        var parent = Transform(ent).ParentUid;
        if (TryComp<BeverageBrewerComponent>(parent, out var brewer))
            UpdateUi((parent, brewer));
    }

    private void OnContainerModified(Entity<BeverageBrewerComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID == BeverageBrewerComponent.InputSlotId ||
            args.Container.ID == BeverageBrewerComponent.OutputSlotId)
        {
            EnsureComp<InsideBeverageBrewerComponent>(args.Entity);
        }

        if (args.Container.ID == BeverageBrewerComponent.InputSlotId ||
            args.Container.ID == BeverageBrewerComponent.OutputSlotId ||
            args.Container.ID == BeverageBrewerComponent.SolidContainerId)
        {
            UpdateUi(ent);
        }
    }

    private void OnContainerModified(Entity<BeverageBrewerComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID == BeverageBrewerComponent.InputSlotId ||
            args.Container.ID == BeverageBrewerComponent.OutputSlotId)
        {
            RemCompDeferred<InsideBeverageBrewerComponent>(args.Entity);
        }

        if (args.Container.ID == BeverageBrewerComponent.InputSlotId ||
            args.Container.ID == BeverageBrewerComponent.OutputSlotId ||
            args.Container.ID == BeverageBrewerComponent.SolidContainerId)
        {
            UpdateUi(ent);
        }
    }

    private void OnContainerInsertingAttempt(Entity<BeverageBrewerComponent> ent, ref ContainerIsInsertingAttemptEvent args)
    {
        if (args.Container.ID != BeverageBrewerComponent.SolidContainerId &&
            args.Container.ID != BeverageBrewerComponent.InputSlotId &&
            args.Container.ID != BeverageBrewerComponent.OutputSlotId)
        {
            return;
        }

        if (ent.Comp.EndTime != null)
            args.Cancel();
    }

    private void OnContainerRemovingAttempt(Entity<BeverageBrewerComponent> ent, ref ContainerIsRemovingAttemptEvent args)
    {
        if (args.Container.ID != BeverageBrewerComponent.SolidContainerId &&
            args.Container.ID != BeverageBrewerComponent.InputSlotId &&
            args.Container.ID != BeverageBrewerComponent.OutputSlotId)
        {
            return;
        }

        if (ent.Comp.EndTime != null)
            args.Cancel();
    }

    private void OnPowerChanged(Entity<BeverageBrewerComponent> ent, ref PowerChangedEvent args)
    {
        if (!args.Powered && ent.Comp.EndTime != null)
            AbortBrewing(ent);

        UpdateUi(ent);
    }

    private void OnInteractUsing(Entity<BeverageBrewerComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (!TryGetIngredientId(args.Used, out _))
            return;

        if (ent.Comp.EndTime != null)
            return;

        if (ent.Comp.SolidContainer.ContainedEntities.Count >= ent.Comp.SolidStorageMaxEntities)
        {
            _popup.PopupEntity(Loc.GetString("beverage-brewer-chamber-full"), ent, args.User);
            return;
        }

        if (!_container.Insert(args.Used, ent.Comp.SolidContainer))
            return;

        _audio.PlayPredicted(ent.Comp.ClickSound, ent, args.User);
        args.Handled = true;
    }

    private void OnSelectRecipe(Entity<BeverageBrewerComponent> ent, ref BeverageBrewerSelectRecipeMessage args)
    {
        if (ent.Comp.EndTime != null)
            return;

        if (string.IsNullOrEmpty(args.RecipeId) ||
            !_recipeManager.TryGetRecipe(new ProtoId<BeverageRecipePrototype>(args.RecipeId), out var recipe))
        {
            ent.Comp.SelectedRecipe = null;
        }
        else
        {
            ent.Comp.SelectedRecipe = recipe.ID;
        }

        _audio.PlayPvs(ent.Comp.ClickSound, ent.Owner);
        UpdateUi(ent);
    }

    private void OnStart(Entity<BeverageBrewerComponent> ent, ref BeverageBrewerStartMessage args)
    {
        if (ent.Comp.EndTime != null)
            return;

        if (ent.Comp.SelectedRecipe is not { } recipeId ||
            !_recipeManager.TryGetRecipe(recipeId, out var recipe))
        {
            UpdateUi(ent);
            return;
        }

        if (!_power.IsPowered(ent.Owner))
        {
            UpdateUi(ent);
            return;
        }

        var failure = GetCraftFailure(ent, recipe, out var batches);
        if (failure != null || batches < 1)
        {
            UpdateUi(ent);
            return;
        }

        ent.Comp.ActiveRecipe = recipe.ID;
        ent.Comp.ActiveBatches = batches;
        ent.Comp.EndTime = _timing.CurTime + TimeSpan.FromSeconds(recipe.GetBrewTime(batches));
        _powerState.TrySetWorkingState(ent.Owner, true);

        if (_net.IsServer)
        {
            var audioParams = ent.Comp.LoopSound.Params.WithLoop(true).WithMaxDistance(5);
            ent.Comp.AudioStream = _audio.PlayPvs(ent.Comp.LoopSound, ent.Owner, audioParams)?.Entity;
        }

        _audio.PlayPvs(ent.Comp.ClickSound, ent.Owner);
        UpdateUi(ent);
    }

    private void OnEjectSolids(Entity<BeverageBrewerComponent> ent, ref BeverageBrewerEjectSolidsMessage args)
    {
        if (ent.Comp.EndTime != null)
            return;

        _audio.PlayPvs(ent.Comp.ClickSound, ent.Owner, AudioParams.Default.WithVolume(-2f));
        _container.EmptyContainer(ent.Comp.SolidContainer);
    }

    private void OnEjectSolid(Entity<BeverageBrewerComponent> ent, ref BeverageBrewerEjectSolidMessage args)
    {
        if (ent.Comp.EndTime != null)
            return;

        if (!TryGetEntity(args.EntityId, out var item) || !ent.Comp.SolidContainer.Contains(item.Value))
            return;

        if (!_container.Remove(item.Value, ent.Comp.SolidContainer))
            return;

        _hands.TryPickupAnyHand(args.Actor, item.Value);
        _audio.PlayPvs(ent.Comp.ClickSound, ent.Owner, AudioParams.Default.WithVolume(-2f));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<BeverageBrewerComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.EndTime == null || comp.EndTime > curTime)
                continue;

            if (!_power.IsPowered(uid))
            {
                AbortBrewing((uid, comp));
                continue;
            }

            FinishBrewing((uid, comp));
        }
    }

    private void FinishBrewing(Entity<BeverageBrewerComponent> ent)
    {
        if (ent.Comp.ActiveRecipe is not { } recipeId ||
            !_recipeManager.TryGetRecipe(recipeId, out var recipe))
        {
            AbortBrewing(ent);
            return;
        }

        if (ent.Comp.ActiveBatches < 1 ||
            GetCraftFailure(ent, recipe, out var availableBatches) != null ||
            availableBatches < ent.Comp.ActiveBatches)
        {
            AbortBrewing(ent);
            return;
        }

        var output = _itemSlots.GetItemOrNull(ent.Owner, BeverageBrewerComponent.OutputSlotId);
        if (output is null ||
            !_solutionContainer.TryGetRefillableSolution(output.Value, out var outputSolution, out _))
        {
            AbortBrewing(ent);
            return;
        }

        var batches = ent.Comp.ActiveBatches;

        // Clear the busy state before consuming solid ingredients so the machine's own removal guard allows it.
        ent.Comp.EndTime = null;
        ConsumeIngredients(ent, recipe, batches);

        _solutionContainer.TryAddReagent(outputSolution.Value, recipe.Result, recipe.GetYield(batches), out _);

        ent.Comp.ActiveRecipe = null;
        ent.Comp.ActiveBatches = 0;
        _powerState.TrySetWorkingState(ent.Owner, false);
        ent.Comp.AudioStream = _audio.Stop(ent.Comp.AudioStream);
        _audio.PlayPvs(ent.Comp.FinishSound, ent.Owner);
        UpdateUi(ent);
    }

    private void AbortBrewing(Entity<BeverageBrewerComponent> ent)
    {
        ent.Comp.EndTime = null;
        ent.Comp.ActiveRecipe = null;
        ent.Comp.ActiveBatches = 0;
        _powerState.TrySetWorkingState(ent.Owner, false);
        ent.Comp.AudioStream = _audio.Stop(ent.Comp.AudioStream);
        UpdateUi(ent);
    }

    private void ConsumeIngredients(Entity<BeverageBrewerComponent> ent, BeverageRecipePrototype recipe, int batches)
    {
        var input = _itemSlots.GetItemOrNull(ent.Owner, BeverageBrewerComponent.InputSlotId);
        if (input != null &&
            _solutionContainer.TryGetDrainableSolution(input.Value, out var inputSolution, out _))
        {
            foreach (var (reagent, amount) in recipe.Reagents)
                _solutionContainer.RemoveReagent(inputSolution.Value, reagent, amount * batches);
        }

        foreach (var (ingredientId, amount) in recipe.Solids)
        {
            var remaining = (int)Math.Ceiling(amount.Float()) * batches;

            foreach (var item in ent.Comp.SolidContainer.ContainedEntities.ToList())
            {
                if (remaining <= 0)
                    break;

                if (!TryGetIngredientId(item, out var itemId) || itemId != ingredientId)
                    continue;

                if (TryComp<StackComponent>(item, out var stack))
                {
                    var take = Math.Min(remaining, stack.Count);
                    _stack.ReduceCount((item, stack), take);
                    remaining -= take;
                    continue;
                }

                _container.Remove(item, ent.Comp.SolidContainer);
                _destructible.DestroyEntity(item);
                remaining--;
            }
        }
    }

    private int GetAvailableSolidBatches(BeverageBrewerComponent comp, BeverageRecipePrototype recipe)
    {
        if (recipe.Solids.Count == 0)
            return int.MaxValue;

        var available = new Dictionary<EntProtoId, int>();

        foreach (var item in comp.SolidContainer.ContainedEntities)
        {
            if (!TryGetIngredientId(item, out var id))
                continue;

            var count = TryComp<StackComponent>(item, out var stack) ? stack.Count : 1;
            available[id] = available.GetValueOrDefault(id) + count;
        }

        var batches = int.MaxValue;
        foreach (var (id, amount) in recipe.Solids)
        {
            var required = (int)Math.Ceiling(amount.Float());
            if (required <= 0)
                continue;

            batches = Math.Min(batches, available.GetValueOrDefault(id) / required);
        }

        return batches;
    }

    private static int GetAvailableReagentBatches(Solution solution, BeverageRecipePrototype recipe)
    {
        if (recipe.Reagents.Count == 0)
            return int.MaxValue;

        var batches = int.MaxValue;
        foreach (var (reagent, amount) in recipe.Reagents)
        {
            if (amount <= FixedPoint2.Zero)
                continue;

            var available = solution.GetTotalPrototypeQuantity(reagent);
            batches = Math.Min(batches, BeverageRecipePrototype.GetWholeBatches(available, amount));
        }

        return batches;
    }

    private BeverageBrewerStatus? GetCraftFailure(Entity<BeverageBrewerComponent> ent, BeverageRecipePrototype recipe, out int batches)
    {
        batches = 0;

        var output = _itemSlots.GetItemOrNull(ent.Owner, BeverageBrewerComponent.OutputSlotId);
        if (output is null ||
            !_solutionContainer.TryGetRefillableSolution(output.Value, out _, out var outputSolution))
        {
            return BeverageBrewerStatus.NoOutputContainer;
        }

        Solution? inputSolution = null;
        if (recipe.Reagents.Count > 0)
        {
            var input = _itemSlots.GetItemOrNull(ent.Owner, BeverageBrewerComponent.InputSlotId);
            if (input is null ||
                !_solutionContainer.TryGetDrainableSolution(input.Value, out _, out inputSolution))
            {
                return BeverageBrewerStatus.NoInputContainer;
            }
        }

        var outputBatches = BeverageRecipePrototype.GetWholeBatches(outputSolution.AvailableVolume, recipe.Amount);
        if (outputBatches < 1)
            return BeverageBrewerStatus.OutputFull;

        var solidBatches = GetAvailableSolidBatches(ent.Comp, recipe);
        var reagentBatches = inputSolution is null
            ? int.MaxValue
            : GetAvailableReagentBatches(inputSolution, recipe);

        if (solidBatches < 1 || reagentBatches < 1)
            return BeverageBrewerStatus.MissingIngredients;

        batches = Math.Min(outputBatches, Math.Min(solidBatches, reagentBatches));
        if (batches < 1)
            return BeverageBrewerStatus.MissingIngredients;

        return null;
    }

    private int GetPlannedBatches(Entity<BeverageBrewerComponent> ent)
    {
        if (ent.Comp.EndTime != null)
            return ent.Comp.ActiveBatches;

        if (ent.Comp.SelectedRecipe is not { } recipeId ||
            !_recipeManager.TryGetRecipe(recipeId, out var recipe) ||
            GetCraftFailure(ent, recipe, out var batches) != null)
        {
            return 0;
        }

        return batches;
    }

    private BeverageBrewerStatus GetStatus(Entity<BeverageBrewerComponent> ent)
    {
        if (!_power.IsPowered(ent.Owner))
            return BeverageBrewerStatus.NoPower;

        if (ent.Comp.EndTime != null)
            return BeverageBrewerStatus.Busy;

        if (ent.Comp.SelectedRecipe is not { } recipeId ||
            !_recipeManager.TryGetRecipe(recipeId, out var recipe))
        {
            return BeverageBrewerStatus.NoRecipe;
        }

        return GetCraftFailure(ent, recipe, out _) ?? BeverageBrewerStatus.Ready;
    }

    private bool TryGetIngredientId(EntityUid uid, out EntProtoId id)
    {
        if (TryComp<StackComponent>(uid, out var stack))
        {
            var spawn = _prototype.Index(stack.StackTypeId).Spawn;
            if (_recipeManager.IsSolidIngredient(spawn))
            {
                id = spawn;
                return true;
            }
        }

        var meta = MetaData(uid);
        if (meta.EntityPrototype != null && _recipeManager.IsSolidIngredient(meta.EntityPrototype.ID))
        {
            id = meta.EntityPrototype.ID;
            return true;
        }

        id = default;
        return false;
    }

    private ContainerInfo? BuildContainerInfo(EntityUid? container)
    {
        if (container is not { Valid: true })
            return null;

        if (!TryComp<FitsInDispenserComponent>(container.Value, out var fits) ||
            !_solutionContainer.TryGetSolution(container.Value, fits.Solution, out _, out var solution))
        {
            return null;
        }

        return new ContainerInfo(Name(container.Value), solution.Volume, solution.MaxVolume)
        {
            Reagents = solution.Contents
        };
    }

    private void UpdateUi(Entity<BeverageBrewerComponent> ent)
    {
        var solids = ent.Comp.SolidContainer.ContainedEntities
            .Select(entity => GetNetEntity(entity))
            .ToArray();

        var state = new BeverageBrewerBoundUserInterfaceState(
            ent.Comp.SelectedRecipe?.Id,
            GetStatus(ent),
            GetPlannedBatches(ent),
            ent.Comp.EndTime,
            solids,
            BuildContainerInfo(_itemSlots.GetItemOrNull(ent.Owner, BeverageBrewerComponent.InputSlotId)),
            BuildContainerInfo(_itemSlots.GetItemOrNull(ent.Owner, BeverageBrewerComponent.OutputSlotId)));

        _ui.SetUiState(ent.Owner, BeverageBrewerUiKey.Key, state);
    }
}
