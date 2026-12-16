using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Utility;
using Content.Server.Kitchen.Components;
using Content.Server.Power.Components;
using Content.Shared.Botany.Items.Components;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reaction;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Content.Shared.Kitchen;
using Content.Shared.Kitchen.Components;
using Content.Shared.Power;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Kitchen;

[TestFixture]
public sealed class BeverageCraftingTests : GameTest
{
    private static readonly HashSet<string> DirectSourceDrinks =
    [
        "JuiceApple",
        "JuiceBanana",
        "JuiceBerry",
        "JuiceBluePumpkin",
        "JuiceBungo",
        "JuiceCarrot",
        "JuiceCherry",
        "JuiceGrape",
        "JuiceLemon",
        "JuiceLime",
        "JuiceOrange",
        "JuicePineapple",
        "JuiceTomato",
        "JuiceWatermelon",
        "CoconutWater",
        "MilkOat",
        "MilkSoy",
        "Nothing",
        "Milk",
        "MilkGoat",
        "MilkSheep",
        "Water",
    ];

    private static readonly HashSet<string> ExemptDrinks =
    [
        "ZombieCocktail",
    ];

    private static readonly HashSet<string> RawProductionInputs =
    [
        "Water",
        "Hydrogen",
        "Oxygen",
        "Nitrogen",
        "Carbon",
        "Chlorine",
        "Sodium",
        "Sulfur",
        "Iron",
        "Copper",
        "Gold",
        "Silver",
        "Uranium",
        "Plasma",
        "Potassium",
        "Phosphorus",
        "Silicon",
        "Aluminum",
        "Fluorine",
        "Radium",
        "Mercury",
        "Lithium",
        "Iodine",
        "Bromine",
        "Egg",
    ];

    [Test]
    [RunOnSide(Side.Server)]
    [Description("Every concrete drink is either machine-craftable, a documented direct source, or explicitly exempt.")]
    public async Task EveryDrinkIsCovered()
    {
        var recipes = SProtoMan.EnumeratePrototypes<BeverageRecipePrototype>()
            .Where(r => !r.SecretRecipe)
            .ToList();
        var machineResults = recipes.Select(r => r.Result.Id).ToHashSet();
        var drinks = SProtoMan.EnumeratePrototypes<ReagentPrototype>()
            .Where(r => !r.Abstract && r.Group == "Drinks")
            .Select(r => r.ID)
            .ToHashSet();

        foreach (var direct in DirectSourceDrinks)
            Assert.That(drinks.Contains(direct), $"Direct-source entry {direct} is not a concrete drink.");

        foreach (var exempt in ExemptDrinks)
        {
            Assert.That(drinks.Contains(exempt), $"Exempt entry {exempt} is not a concrete drink.");
            Assert.That(machineResults.Contains(exempt), Is.False, $"Exempt drink {exempt} should not have a machine recipe.");
        }

        var uncovered = drinks
            .Where(drink => !machineResults.Contains(drink) &&
                            !DirectSourceDrinks.Contains(drink) &&
                            !ExemptDrinks.Contains(drink))
            .ToList();

        Assert.That(uncovered, Is.Empty, "Uncovered concrete drinks: " + string.Join(", ", uncovered));
    }

    [Test]
    [RunOnSide(Side.Server)]
    [Description("Beverage recipes reference valid prototypes, use growable solids, and do not contain dependency cycles.")]
    public async Task BeverageRecipesAreValid()
    {
        var recipes = SProtoMan.EnumeratePrototypes<BeverageRecipePrototype>()
            .Where(r => !r.SecretRecipe)
            .ToList();

        var byResult = recipes.GroupBy(r => r.Result.Id).ToDictionary(g => g.Key, g => g.ToList());

        foreach (var (result, resultRecipes) in byResult)
        {
            Assert.That(resultRecipes, Has.Count.EqualTo(1), $"Expected exactly one recipe for {result}.");
        }

        foreach (var recipe in recipes)
        {
            Assert.That(SProtoMan.HasIndex<ReagentPrototype>(recipe.Result), Is.True,
                $"{recipe.ID} has an invalid result {recipe.Result}.");
            Assert.That(SProtoMan.Index(recipe.Result).Group, Is.EqualTo("Drinks"), $"{recipe.ID} does not produce a drink.");
            Assert.That(recipe.Amount, Is.GreaterThan(FixedPoint2.Zero), $"{recipe.ID} must produce a positive amount.");
            Assert.That(recipe.Time, Is.GreaterThan(0u), $"{recipe.ID} must take positive time.");
            Assert.That(recipe.Solids.Count + recipe.Reagents.Count, Is.GreaterThan(0), $"{recipe.ID} has no ingredients.");

            foreach (var (solid, amount) in recipe.Solids)
            {
                Assert.That(amount, Is.GreaterThan(FixedPoint2.Zero), $"{recipe.ID} has non-positive {solid} amount.");
                Assert.That(amount.Value % 100, Is.EqualTo(0), $"{recipe.ID} must use whole {solid} amounts.");
                Assert.That(SProtoMan.TryIndex<EntityPrototype>(solid, out var entity), Is.True,
                    $"{recipe.ID} has an invalid solid ingredient {solid}.");
                Assert.That(entity!.TryComp<ProduceComponent>(out _, SEntMan.ComponentFactory), Is.True,
                    $"{recipe.ID} uses non-produce solid ingredient {solid}.");
            }

            foreach (var (reagent, amount) in recipe.Reagents)
            {
                Assert.That(amount, Is.GreaterThan(FixedPoint2.Zero), $"{recipe.ID} has non-positive {reagent} amount.");
                Assert.That(SProtoMan.HasIndex<ReagentPrototype>(reagent), Is.True,
                    $"{recipe.ID} has an invalid reagent ingredient {reagent}.");
            }
        }

        var recipeByResult = recipes.ToDictionary(r => r.Result.Id);
        var visiting = new HashSet<string>();
        var visited = new HashSet<string>();

        bool HasCycle(string result)
        {
            if (visited.Contains(result))
                return false;

            if (!visiting.Add(result))
                return true;

            if (recipeByResult.TryGetValue(result, out var recipe))
            {
                foreach (var ingredient in recipe.Reagents.Keys)
                {
                    if (HasCycle(ingredient.Id))
                        return true;
                }
            }

            visiting.Remove(result);
            visited.Add(result);
            return false;
        }

        foreach (var recipe in recipes)
            Assert.That(HasCycle(recipe.Result.Id), Is.False, $"Beverage recipe dependency cycle involving {recipe.Result}.");
    }

    [Test]
    [RunOnSide(Side.Server)]
    [Description("All machine recipe reagents resolve through obtainable crops, reactions, and direct sources.")]
    public async Task BeverageRecipesResolveFromScratch()
    {
        var recipes = SProtoMan.EnumeratePrototypes<BeverageRecipePrototype>()
            .Where(r => !r.SecretRecipe)
            .ToList();

        var available = new HashSet<string>(RawProductionInputs);
        available.UnionWith(DirectSourceDrinks);

        // Produce and prepared kitchen outputs are growable raw ingredient sources.
        foreach (var entity in SProtoMan.EnumeratePrototypes<EntityPrototype>().Where(p => !p.Abstract))
        {
            if (!entity.TryComp<ProduceComponent>(out _, SEntMan.ComponentFactory))
                continue;

            if (entity.TryComp<SolutionComponent>(out var solution, SEntMan.ComponentFactory))
            {
                foreach (var reagent in solution!.Solution.Contents)
                    available.Add(reagent.Reagent.Prototype);
            }

            if (entity.TryComp<Content.Shared.Kitchen.Components.ExtractableComponent>(out var extractable, SEntMan.ComponentFactory) &&
                extractable!.JuiceSolution is { } juice)
            {
                foreach (var reagent in juice.Contents)
                    available.Add(reagent.Reagent.Prototype);
            }
        }

        foreach (var foodRecipe in SProtoMan.EnumeratePrototypes<FoodRecipePrototype>())
        {
            if (!SProtoMan.TryIndex<EntityPrototype>(foodRecipe.Result, out var entity))
                continue;

            if (entity.TryComp<SolutionComponent>(out var solution, SEntMan.ComponentFactory))
            {
                foreach (var reagent in solution!.Solution.Contents)
                    available.Add(reagent.Reagent.Prototype);
            }
        }

        var changed = true;
        while (changed)
        {
            changed = false;

            foreach (var reaction in SProtoMan.EnumeratePrototypes<ReactionPrototype>())
            {
                var reactants = reaction.Reactants
                    .Where(pair => !pair.Value.Catalyst)
                    .Select(pair => pair.Key.Id)
                    .ToList();

                if (reactants.Count == 0 || !reactants.All(available.Contains))
                    continue;

                foreach (var product in reaction.Products.Keys)
                {
                    if (available.Add(product.Id))
                        changed = true;
                }
            }

            foreach (var recipe in recipes)
            {
                if (!recipe.Reagents.Keys.All(r => available.Contains(r.Id)))
                    continue;

                if (available.Add(recipe.Result.Id))
                    changed = true;
            }
        }

        foreach (var recipe in recipes)
        {
            foreach (var reagent in recipe.Reagents.Keys)
            {
                Assert.That(available.Contains(reagent.Id), Is.True,
                    $"{recipe.ID} requires {reagent.Id}, which does not resolve to an obtainable source.");
            }

            Assert.That(available.Contains(recipe.Result.Id), Is.True,
                $"{recipe.ID} cannot be produced from its listed inputs.");
        }
    }

    [Test]
    [Description("The brewer consumes exact ingredient amounts, preserves leftovers, and fills the output vessel.")]
    public async Task BrewerCraftsRecipeAndPreservesLeftovers()
    {
        var testMap = await Pair.CreateTestMap();
        EntityUid brewer = default;
        EntityUid beaker = default;
        EntityUid output = default;
        EntityUid leaves = default;

        try
        {
            await Server.WaitAssertion(() =>
            {
                var coords = testMap.GridCoords;
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var containerSystem = SEntMan.System<SharedContainerSystem>();
                var slots = SEntMan.System<ItemSlotsSystem>();

                brewer = SEntMan.SpawnEntity("BeverageBrewer", coords);
                beaker = SEntMan.SpawnEntity("Beaker", coords);
                output = SEntMan.SpawnEntity("DrinkGlass", coords);
                leaves = SEntMan.SpawnEntity("LeavesTea", coords);

                var power = SEntMan.GetComponent<ApcPowerReceiverComponent>(brewer);
                power.NeedsPower = false;
                power.Powered = true;

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var fits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, fits!.Solution, out var beakerSolution, out _), Is.True);
                Assert.That(solutionSystem.TryAddReagent(beakerSolution!.Value, "Water", FixedPoint2.New(15), out _), Is.True);

                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);
                Assert.That(containerSystem.Insert(leaves, brewerComp.SolidContainer), Is.True);
                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.InputSlotId, beaker, null), Is.True);
                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.OutputSlotId, output, null), Is.True);

                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerSelectRecipeMessage("RecipeGreenTea"));
                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerStartMessage());

                Assert.That(brewerComp.EndTime, Is.Not.Null);
            });

            await Pair.RunSeconds(7f);

            await Server.WaitAssertion(() =>
            {
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);

                Assert.That(brewerComp.EndTime, Is.Null);
                Assert.That(brewerComp.SolidContainer.ContainedEntities, Is.Empty);

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var inputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, inputFits!.Solution, out _, out var inputSolution), Is.True);
                Assert.That(inputSolution!.GetTotalPrototypeQuantity("Water"), Is.EqualTo(FixedPoint2.New(5)));

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(output, out var outputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(output, outputFits!.Solution, out _, out var outputSolution), Is.True);
                Assert.That(outputSolution!.GetTotalPrototypeQuantity("GreenTea"), Is.EqualTo(FixedPoint2.New(10)));
            });
        }
        finally
        {
            await Server.WaitPost(() => SEntMan.DeleteEntity(testMap.MapUid));
        }
    }

    [Test]
    [Description("The brewer refuses to start without power, missing ingredients, or enough output capacity.")]
    public async Task BrewerValidatesRequirements()
    {
        var testMap = await Pair.CreateTestMap();
        EntityUid brewer = default;
        EntityUid beaker = default;
        EntityUid output = default;
        EntityUid leaves = default;

        try
        {
            await Server.WaitAssertion(() =>
            {
                var coords = testMap.GridCoords;
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var containerSystem = SEntMan.System<SharedContainerSystem>();
                var slots = SEntMan.System<ItemSlotsSystem>();

                brewer = SEntMan.SpawnEntity("BeverageBrewer", coords);
                beaker = SEntMan.SpawnEntity("Beaker", coords);
                output = SEntMan.SpawnEntity("DrinkGlass", coords);
                leaves = SEntMan.SpawnEntity("LeavesTea", coords);

                var power = SEntMan.GetComponent<ApcPowerReceiverComponent>(brewer);
                power.Powered = false;

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var inputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, inputFits!.Solution, out var inputSolution, out _), Is.True);
                Assert.That(solutionSystem.TryAddReagent(inputSolution!.Value, "Water", FixedPoint2.New(15), out _), Is.True);

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(output, out var outputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(output, outputFits!.Solution, out var outputSolution, out _), Is.True);
                Assert.That(solutionSystem.TryAddReagent(outputSolution!.Value, "Water", FixedPoint2.New(25), out _), Is.True);

                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);
                Assert.That(containerSystem.Insert(leaves, brewerComp.SolidContainer), Is.True);
                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.InputSlotId, beaker, null), Is.True);
                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.OutputSlotId, output, null), Is.True);

                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerSelectRecipeMessage("RecipeGreenTea"));

                // Unpowered.
                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerStartMessage());
                Assert.That(brewerComp.EndTime, Is.Null);

                // Powered, but output glass only has 5u of space.
                power.Powered = true;
                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerStartMessage());
                Assert.That(brewerComp.EndTime, Is.Null);

                // Free space, but leaf ingredient is missing.
                var leavesEnt = leaves;
                Assert.That(containerSystem.Remove(leavesEnt, brewerComp.SolidContainer), Is.True);
                Assert.That(solutionSystem.RemoveReagent(outputSolution.Value, "Water", FixedPoint2.New(25)), Is.Not.EqualTo(FixedPoint2.Zero));
                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerStartMessage());
                Assert.That(brewerComp.EndTime, Is.Null);

                // Still no inputs were consumed.
                Assert.That(inputSolution!.Value.Comp.Solution.GetTotalPrototypeQuantity("Water"),
                    Is.EqualTo(FixedPoint2.New(15)));
            });
        }
        finally
        {
            await Server.WaitPost(() => SEntMan.DeleteEntity(testMap.MapUid));
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    [Description("Batch yield and processing time helpers follow the recipe scaling rules.")]
    public async Task BeverageBatchCalculationsAreValid()
    {
        var recipe = SProtoMan.Index<BeverageRecipePrototype>(new ProtoId<BeverageRecipePrototype>("RecipeGreenTea"));

        Assert.Multiple(() =>
        {
            Assert.That(recipe.GetYield(0), Is.EqualTo(FixedPoint2.Zero));
            Assert.That(recipe.GetYield(3), Is.EqualTo(recipe.Amount * 3));
            Assert.That(recipe.GetBrewTime(1), Is.EqualTo(recipe.Time));
            Assert.That(recipe.GetBrewTime(3), Is.EqualTo(recipe.Time + 2));
            Assert.That(recipe.GetBrewTime(100), Is.EqualTo(recipe.Time * 2));
            Assert.That(BeverageRecipePrototype.GetWholeBatches(FixedPoint2.New(25), FixedPoint2.New(10)), Is.EqualTo(2));
            Assert.That(BeverageRecipePrototype.GetWholeBatches(FixedPoint2.New(29.9), FixedPoint2.New(10)), Is.EqualTo(2));
            Assert.That(BeverageRecipePrototype.GetWholeBatches(FixedPoint2.New(9.9), FixedPoint2.New(10)), Is.EqualTo(0));
        });
    }

    [Test]
    [Description("The brewer scales to the largest whole batch count allowed by the loaded ingredients.")]
    public async Task BrewerScalesToAvailableIngredients()
    {
        var testMap = await Pair.CreateTestMap();
        EntityUid brewer = default;
        EntityUid beaker = default;
        EntityUid output = default;

        try
        {
            await Server.WaitAssertion(() =>
            {
                var coords = testMap.GridCoords;
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var containerSystem = SEntMan.System<SharedContainerSystem>();
                var slots = SEntMan.System<ItemSlotsSystem>();

                brewer = SEntMan.SpawnEntity("BeverageBrewer", coords);
                beaker = SEntMan.SpawnEntity("Beaker", coords);
                output = SEntMan.SpawnEntity("DrinkGlass", coords);

                var power = SEntMan.GetComponent<ApcPowerReceiverComponent>(brewer);
                power.NeedsPower = false;
                power.Powered = true;

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var inputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, inputFits!.Solution, out var inputSolution, out _), Is.True);
                Assert.That(solutionSystem.TryAddReagent(inputSolution!.Value, "Water", FixedPoint2.New(25), out _), Is.True);

                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);
                for (var i = 0; i < 2; i++)
                {
                    var leaves = SEntMan.SpawnEntity("LeavesTea", coords);
                    Assert.That(containerSystem.Insert(leaves, brewerComp.SolidContainer), Is.True);
                }

                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.InputSlotId, beaker, null), Is.True);
                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.OutputSlotId, output, null), Is.True);

                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerSelectRecipeMessage("RecipeGreenTea"));
                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerStartMessage());

                Assert.That(brewerComp.EndTime, Is.Not.Null);
                Assert.That(brewerComp.ActiveBatches, Is.EqualTo(2));
            });

            await Pair.RunSeconds(8f);

            await Server.WaitAssertion(() =>
            {
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);

                Assert.That(brewerComp.EndTime, Is.Null);
                Assert.That(brewerComp.ActiveBatches, Is.Zero);
                Assert.That(brewerComp.SolidContainer.ContainedEntities, Is.Empty);

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var inputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, inputFits!.Solution, out _, out var inputSolution), Is.True);
                Assert.That(inputSolution!.GetTotalPrototypeQuantity("Water"), Is.EqualTo(FixedPoint2.New(5)));

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(output, out var outputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(output, outputFits!.Solution, out _, out var outputSolution), Is.True);
                Assert.That(outputSolution!.GetTotalPrototypeQuantity("GreenTea"), Is.EqualTo(FixedPoint2.New(20)));
            });
        }
        finally
        {
            await Server.WaitPost(() => SEntMan.DeleteEntity(testMap.MapUid));
        }
    }

    [Test]
    [Description("Batches are capped by output vessel capacity and excess ingredients remain in the machine.")]
    public async Task BrewerCapsBatchesToOutputVessel()
    {
        var testMap = await Pair.CreateTestMap();
        EntityUid brewer = default;
        EntityUid beaker = default;
        EntityUid output = default;

        try
        {
            await Server.WaitAssertion(() =>
            {
                var coords = testMap.GridCoords;
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var containerSystem = SEntMan.System<SharedContainerSystem>();
                var slots = SEntMan.System<ItemSlotsSystem>();

                brewer = SEntMan.SpawnEntity("BeverageBrewer", coords);
                beaker = SEntMan.SpawnEntity("Beaker", coords);
                output = SEntMan.SpawnEntity("DrinkGlass", coords);

                var power = SEntMan.GetComponent<ApcPowerReceiverComponent>(brewer);
                power.NeedsPower = false;
                power.Powered = true;

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var inputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, inputFits!.Solution, out var inputSolution, out _), Is.True);
                Assert.That(solutionSystem.TryAddReagent(inputSolution!.Value, "Water", FixedPoint2.New(40), out _), Is.True);

                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);
                for (var i = 0; i < 4; i++)
                {
                    var leaves = SEntMan.SpawnEntity("LeavesTea", coords);
                    Assert.That(containerSystem.Insert(leaves, brewerComp.SolidContainer), Is.True);
                }

                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.InputSlotId, beaker, null), Is.True);
                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.OutputSlotId, output, null), Is.True);

                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerSelectRecipeMessage("RecipeGreenTea"));
                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerStartMessage());

                Assert.That(brewerComp.EndTime, Is.Not.Null);
                Assert.That(brewerComp.ActiveBatches, Is.EqualTo(3));
            });

            // Three Green Tea batches take 8s; at 7s the run should still be in progress.
            await Pair.RunSeconds(7f);

            await Server.WaitAssertion(() =>
            {
                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);
                Assert.That(brewerComp.EndTime, Is.Not.Null);
                Assert.That(brewerComp.ActiveBatches, Is.EqualTo(3));
            });

            await Pair.RunSeconds(2f);

            await Server.WaitAssertion(() =>
            {
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);

                Assert.That(brewerComp.EndTime, Is.Null);
                Assert.That(brewerComp.ActiveBatches, Is.Zero);
                Assert.That(brewerComp.SolidContainer.ContainedEntities, Has.Count.EqualTo(1));

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var inputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, inputFits!.Solution, out _, out var inputSolution), Is.True);
                Assert.That(inputSolution!.GetTotalPrototypeQuantity("Water"), Is.EqualTo(FixedPoint2.New(10)));

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(output, out var outputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(output, outputFits!.Solution, out _, out var outputSolution), Is.True);
                Assert.That(outputSolution!.GetTotalPrototypeQuantity("GreenTea"), Is.EqualTo(FixedPoint2.New(30)));
            });
        }
        finally
        {
            await Server.WaitPost(() => SEntMan.DeleteEntity(testMap.MapUid));
        }
    }

    [Test]
    [Description("Losing power during a multi-batch brew aborts without consuming ingredients.")]
    public async Task BrewerAbortsMultiBatchOnPowerLoss()
    {
        var testMap = await Pair.CreateTestMap();
        EntityUid brewer = default;
        EntityUid beaker = default;
        EntityUid output = default;

        try
        {
            await Server.WaitAssertion(() =>
            {
                var coords = testMap.GridCoords;
                var solutionSystem = SEntMan.System<SharedSolutionContainerSystem>();
                var containerSystem = SEntMan.System<SharedContainerSystem>();
                var slots = SEntMan.System<ItemSlotsSystem>();

                brewer = SEntMan.SpawnEntity("BeverageBrewer", coords);
                beaker = SEntMan.SpawnEntity("Beaker", coords);
                output = SEntMan.SpawnEntity("DrinkGlass", coords);

                var power = SEntMan.GetComponent<ApcPowerReceiverComponent>(brewer);
                power.NeedsPower = false;
                power.Powered = true;

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(beaker, out var inputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(beaker, inputFits!.Solution, out var inputSolution, out _), Is.True);
                Assert.That(solutionSystem.TryAddReagent(inputSolution!.Value, "Water", FixedPoint2.New(20), out _), Is.True);

                var brewerComp = SEntMan.GetComponent<BeverageBrewerComponent>(brewer);
                for (var i = 0; i < 2; i++)
                {
                    var leaves = SEntMan.SpawnEntity("LeavesTea", coords);
                    Assert.That(containerSystem.Insert(leaves, brewerComp.SolidContainer), Is.True);
                }

                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.InputSlotId, beaker, null), Is.True);
                Assert.That(slots.TryInsert(brewer, BeverageBrewerComponent.OutputSlotId, output, null), Is.True);

                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerSelectRecipeMessage("RecipeGreenTea"));
                SEntMan.EventBus.RaiseLocalEvent(brewer, new BeverageBrewerStartMessage());
                Assert.That(brewerComp.ActiveBatches, Is.EqualTo(2));

                var powerChanged = new PowerChangedEvent(false, 0f);
                SEntMan.EventBus.RaiseLocalEvent(brewer, ref powerChanged);

                Assert.That(brewerComp.EndTime, Is.Null);
                Assert.That(brewerComp.ActiveBatches, Is.Zero);
                Assert.That(brewerComp.SolidContainer.ContainedEntities, Has.Count.EqualTo(2));
                Assert.That(inputSolution!.Value.Comp.Solution.GetTotalPrototypeQuantity("Water"), Is.EqualTo(FixedPoint2.New(20)));

                Assert.That(SEntMan.TryGetComponent<FitsInDispenserComponent>(output, out var outputFits), Is.True);
                Assert.That(solutionSystem.TryGetSolution(output, outputFits!.Solution, out _, out var outputSolution), Is.True);
                Assert.That(outputSolution!.GetTotalPrototypeQuantity("GreenTea"), Is.EqualTo(FixedPoint2.Zero));
            });
        }
        finally
        {
            await Server.WaitPost(() => SEntMan.DeleteEntity(testMap.MapUid));
        }
    }
}
