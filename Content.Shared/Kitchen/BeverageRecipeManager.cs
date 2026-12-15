using System.Linq;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.Prototypes;

namespace Content.Shared.Kitchen;

public sealed partial class BeverageRecipeManager : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;

    private readonly Dictionary<ProtoId<BeverageRecipePrototype>, BeverageRecipePrototype> _byId = new();
    private readonly HashSet<EntProtoId> _solidIngredients = new();

    public IReadOnlyList<BeverageRecipePrototype> Recipes { get; private set; } = Array.Empty<BeverageRecipePrototype>();

    public override void Initialize()
    {
        base.Initialize();

        ReloadRecipes();
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<BeverageRecipePrototype>())
            ReloadRecipes();
    }

    private void ReloadRecipes()
    {
        var recipes = _prototype
            .EnumeratePrototypes<BeverageRecipePrototype>()
            .Where(x => !x.SecretRecipe)
            .OrderBy(x => x.Group)
            .ThenBy(x => _prototype.Index(x.Result).LocalizedName)
            .ToList();

        _byId.Clear();
        _solidIngredients.Clear();

        foreach (var recipe in recipes)
        {
            _byId[recipe.ID] = recipe;
            foreach (var solid in recipe.Solids.Keys)
                _solidIngredients.Add(solid);
        }

        Recipes = recipes;
    }

    public bool TryGetRecipe(ProtoId<BeverageRecipePrototype> id, out BeverageRecipePrototype recipe)
    {
        return _byId.TryGetValue(id, out recipe!);
    }

    public IEnumerable<BeverageRecipePrototype> GetRecipesForResult(ProtoId<ReagentPrototype> reagent)
    {
        return Recipes.Where(x => x.Result == reagent);
    }

    public bool IsSolidIngredient(EntProtoId id)
    {
        return _solidIngredients.Contains(id);
    }
}
