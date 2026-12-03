using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Shared.Kitchen
{
    /// <summary>
    ///    A recipe for food preperation.
    /// </summary>
    [Prototype]
    public sealed partial class FoodRecipePrototype : IPrototype // Persi14: Renamed for Cooking Rework
    {
        [ViewVariables]
        [IdDataField]
        public string ID { get; private set; } = default!;

        [DataField("name")]
        private string _name = string.Empty;

        [DataField]
        public EntProtoId[] CookingDevices = ["KitchenMicrowave"]; // Persi14: Cooking Rework

        [DataField]
        public string Group = "Other";

        [DataField("reagents")]
        private Dictionary<ProtoId<ReagentPrototype>, FixedPoint2> _ingsReagents = new();

        [DataField("solids")]
        private Dictionary<EntProtoId, FixedPoint2> _ingsSolids = new();

        [DataField(required: true)]
        public EntProtoId Result;

        [DataField("time")]
        public uint CookTime { get; private set; } = 5;

        public string Name => Loc.GetString(_name);

        // TODO Turn this into a ReagentQuantity[]
        public IReadOnlyDictionary<ProtoId<ReagentPrototype>, FixedPoint2> IngredientsReagents => _ingsReagents;
        public IReadOnlyDictionary<EntProtoId, FixedPoint2> IngredientsSolids => _ingsSolids;

        /// <summary>
        /// Is this recipe unavailable in normal circumstances?
        /// </summary>
        [DataField]
        public bool SecretRecipe = false;

        /// <summary>
        ///    Count the number of ingredients in a recipe for sorting the recipe list.
        ///    This makes sure that where ingredient lists overlap, the more complex
        ///    recipe is picked first.
        /// </summary>
        public FixedPoint2 IngredientCount()
        {
            FixedPoint2 n = 0;
            n += _ingsReagents.Count; // number of distinct reagents
            foreach (FixedPoint2 i in _ingsSolids.Values) // sum the number of solid ingredients
            {
                n += i;
            }
            return n;
        }
    }
}
