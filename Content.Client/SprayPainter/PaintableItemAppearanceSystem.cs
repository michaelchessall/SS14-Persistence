using Content.Shared.Item;
using Content.Shared.SprayPainter.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Client.SprayPainter;

/// <summary>
/// Updates item sprites when they are repainted via the spray painter.
/// </summary>
public sealed class PaintableItemAppearanceSystem : EntitySystem
{
    [Dependency] private readonly AppearanceSystem _appearance = default!;
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PaintedComponent, AfterAutoHandleStateEvent>(OnPaintedState);
    }

    private void OnPaintedState(Entity<PaintedComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (string.IsNullOrEmpty(ent.Comp.PaintProto)
            || !HasComp<ItemComponent>(ent)
            || !TryComp<SpriteComponent>(ent, out var sprite)
            || !_prototypeManager.TryIndex<EntityPrototype>(ent.Comp.PaintProto, out var variant)
            || !variant.TryComp(out SpriteComponent? variantSprite, Factory))
            return;

        _sprite.CopySprite((EntityUid.Invalid, variantSprite), (ent, sprite));

        if (TryComp<AppearanceComponent>(ent, out var appearance))
            _appearance.QueueUpdate(ent, appearance);
    }
}
