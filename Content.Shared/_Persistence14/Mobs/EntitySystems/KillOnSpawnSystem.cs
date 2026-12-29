using System.Linq;
using Content.Shared._Offbrand.Organs;
using Content.Shared._Offbrand.Wounds;
using Content.Shared.Body;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Shared._Persistence14.Mobs.EntitySystems;

/// <summary>
/// This kills a mob it's attached to on first startup. Used for salvage corpses & similar.
/// Supports offmed & pre-offmed style mobs, using presence of a <see cref="PerfusionComponent"/> to differentiate.
/// </summary>
public sealed partial class KillOnSpawnSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private IPrototypeManager _protoMan = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private BodySystem _body = default!;
    [Dependency] private DamageableOrganSystem _damageableOrgan = default!;

    private static readonly ProtoId<TagPrototype> NoGibTag = "NoGib";

    // [SubscribeLocalEvent]
    // private void OnHeartStopAttempt(Entity<KillOnSpawnComponent> ent, ref PotentialHeartStopEvent args)
    // {
    //     if (ent.Comp.Killed)
    //     {
    //         RemCompDeferred(ent.Owner, ent.Comp);
    //         return;
    //     }
    //
    //     args.Stop = true;
    //     KillOffmedMob(ent);
    // }

    [SubscribeLocalEvent]
    private void OnStartup(Entity<_Persistence14.Mobs.Components.KillOnSpawnComponent> ent, ref ComponentStartup args)
    {
        if (TryComp<PerfusionComponent>(ent.Owner, out _))
            KillOffmedMob(ent);
        else
            KillPreOffmedMob(ent);
    }

    private void KillPreOffmedMob(Entity<_Persistence14.Mobs.Components.KillOnSpawnComponent> ent)
    {
        if (TryComp<DamageableComponent>(ent.Owner, out var damageable))
            DealDamage((ent.Owner, ent.Comp, damageable));
    }

    private void KillOffmedMob(Entity<_Persistence14.Mobs.Components.KillOnSpawnComponent> ent)
    {
        if (TryComp<DamageableComponent>(ent.Owner, out var damageable))
            DealDamage((ent.Owner, ent.Comp, damageable));

        if (TryComp<BrainDamageThresholdsComponent>(ent.Owner, out var brainDamageThresholds))
            DamageBrain((ent.Owner, ent.Comp, brainDamageThresholds));
    }

    private void DamageBrain(Entity<_Persistence14.Mobs.Components.KillOnSpawnComponent, BrainDamageThresholdsComponent> ent)
    {
        _body.TryGetOrgansWithCategoryAndComponent<DamageableOrganComponent>(ent.Owner, out var damageableBrains, "Brain");
        var pick = damageableBrains.FirstOrDefault();
        _damageableOrgan.ChangeDamage((pick.Owner, pick.Comp2), ent.Comp2.DamageEffectThresholds.FirstOrDefault().Key);
    }

    private void DealDamage(Entity<_Persistence14.Mobs.Components.KillOnSpawnComponent, DamageableComponent> ent, int? repeat = 1)
    {
        _meta.AddFlag(ent, MetaDataFlags.ExtraTransformEvents);
        int damageTypes = _random.Next(ent.Comp1.MinDamageTypes, ent.Comp1.MaxDamageTypes + 1);
        int damageTotal = _random.Next(ent.Comp1.MinTotalDamageAmount, ent.Comp1.MaxTotalDamageAmount + 1);
        var damageTypesList = ent.Comp1.PossibleDamageTypes.ToList();
        for (int i = 0; i < damageTypes; i++)
        {
            var damageType = _random.PickAndTake(damageTypesList);
            var damageAmount = _random.Next(1, damageTotal + 1);
            damageTotal -= damageAmount;
            DamageSpecifier damage = new(_protoMan.Index(damageType), damageAmount);
            _damageable.TryChangeDamage(ent.Owner, damage, true);
            if (damageTotal <= 0)
                break;
        }

        _tag.RemoveTag(ent.Owner, NoGibTag);
    }
}
