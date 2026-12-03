using Robust.Shared.Prototypes;
using System.Linq;

namespace Content.Shared.Kitchen;

public sealed partial class RecipeManager : EntitySystem
{
    public Dictionary<EntProtoId, List<FoodRecipePrototype>> Recipes { get; private set; } = new(); // Persi14: Type changed for cooking rework

    public override void Initialize()
    {
        base.Initialize();

        ReloadRecipes();
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<FoodRecipePrototype>())
            ReloadRecipes();
    }

    private void ReloadRecipes()
    {
        var temp = ProtoMan
            .EnumeratePrototypes<FoodRecipePrototype>()
            .SelectMany(i => i.CookingDevices, (proto, device) => new { proto, device })
            .OrderByDescending(x => x.proto.IngredientCount());

        foreach (var item in temp)
        {
            if (!Recipes.ContainsKey(item.device))
                Recipes[item.device] = [];
            Recipes[item.device].Add(item.proto);
        }
    }
}
