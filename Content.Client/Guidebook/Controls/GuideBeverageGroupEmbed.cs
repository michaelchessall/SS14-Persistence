using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Client.Guidebook.Richtext;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Kitchen;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client.Guidebook.Controls;

/// <summary>
/// Lists Beverage Brewer recipes in a guidebook group.
/// </summary>
[UsedImplicitly]
public sealed partial class GuideBeverageGroupEmbed : BoxContainer, IDocumentTag
{
    [Dependency] private readonly ILogManager _logManager = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;

    private readonly ISawmill _sawmill;

    public GuideBeverageGroupEmbed()
    {
        Orientation = LayoutOrientation.Vertical;
        IoCManager.InjectDependencies(this);
        _sawmill = _logManager.GetSawmill("guidebook.beverage_recipe_group");
        MouseFilter = MouseFilterMode.Stop;
    }

    public GuideBeverageGroupEmbed(string group) : this()
    {
        CreateEntries(group);
    }

    public bool TryParseTag(Dictionary<string, string> args, [NotNullWhen(true)] out Control? control)
    {
        control = null;
        if (!args.TryGetValue("Group", out var group))
        {
            _sawmill.Error("Beverage recipe group embed tag is missing group argument");
            return false;
        }

        CreateEntries(group);
        control = this;
        return true;
    }

    private void CreateEntries(string group)
    {
        var recipes = _prototype
            .EnumeratePrototypes<BeverageRecipePrototype>()
            .Where(p => !p.SecretRecipe && p.Group.Equals(group))
            .OrderBy(p => _prototype.Index<ReagentPrototype>(p.Result).LocalizedName);

        foreach (var recipe in recipes)
            AddChild(new GuideBeverageRecipeEmbed(recipe));
    }
}
