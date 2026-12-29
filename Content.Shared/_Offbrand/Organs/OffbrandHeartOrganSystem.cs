using Content.Shared._Offbrand.Medical;
using Content.Shared._Offbrand.StatusEffects;
using Content.Shared._Offbrand.Wounds;
using Content.Shared.Body;
using Content.Shared.Medical;
using Content.Shared.Random.Helpers;
using Content.Shared.Rejuvenate;
using Content.Shared.StatusEffectNew;
using Content.Shared.StatusEffectNew.Components;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Shared._Offbrand.Organs;

public sealed partial class OffbrandHeartOrganSystem : EntitySystem
{
    [Dependency] private DamageableOrganSystem _damageable = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private StatusEffectsSystem _statusEffects = default!;

    [SubscribeLocalEvent]
    private void OnStethoscopeExamine(Entity<OffbrandHeartOrganComponent> ent, ref StethoscopeExamineEvent args)
    {
        if (!ent.Comp.Beating)
            return;

        if (ent.Comp.StethoscopeStrainThresholds.HighestMatch(Strain(ent)) is not { } message)
            return;

        var damage = Comp<DamageableOrganComponent>(ent);

        args.Messages.Add(Loc.GetString(message, ("damaged", damage.Damage >= ent.Comp.StethoscopeDamagedAbove)));
    }

    [SubscribeLocalEvent]
    private void OnOrganGotInserted(Entity<OffbrandHeartOrganComponent> ent, ref OrganGotInsertedEvent args)
    {
        if (ent.Comp.Beating)
        {
            var evt = new HeartStartedEvent();
            RaiseLocalEvent(args.Target, ref evt);
        }
        else
        {
            var stoppedEvt = new HeartStoppedEvent();
            RaiseLocalEvent(args.Target, ref stoppedEvt);
        }
    }

    [SubscribeLocalEvent]
    private void OnOrganGotRemoved(Entity<OffbrandHeartOrganComponent> ent, ref OrganGotRemovedEvent args)
    {
        var stoppedEvt = new HeartStoppedEvent();
        RaiseLocalEvent(args.Target, ref stoppedEvt);
    }

    [SubscribeLocalEvent]
    private void OnOrganDamageChanged(Entity<OffbrandHeartOrganComponent> ent, ref OrganDamageChangedEvent args)
    {
        if (!ent.Comp.Beating)
            return;

        if (args.Organ.Comp.Damage >= args.Organ.Comp.MaxDamage)
            StopHeart(ent);
    }

    [SubscribeLocalEvent]
    private void OnRejuvenate(Entity<OffbrandHeartOrganComponent> ent, ref BodyRelayedEvent<RejuvenateEvent> args)
    {
        if (ent.Comp.Beating)
            return;

        StartHeart(ent);
    }

    [SubscribeLocalEvent]
    private void OnHeartBeat(Entity<OffbrandHeartOrganComponent> ent, ref BodyRelayedEvent<HeartBeatEvent> args)
    {
        var stop = new PotentialHeartStopEvent(args.Body, false);
        RaiseLocalEvent(ent, ref stop);
        RaiseLocalEvent(args.Body.Owner, ref stop);

        if (stop.Stop)
        {
            StopHeart(ent);
            return;
        }

        var threshold = ent.Comp.StrainDamageThresholds.HighestMatch(Strain(ent));
        if (threshold is var (chance, amount)
            && SharedRandomExtensions.PredictedProb(_timing, (float)chance, GetNetEntity(ent)))
        {
            _damageable.ChangeDamage(ent.Owner, amount);
        }
    }

    [SubscribeLocalEvent]
    private void OnBaseCardiacOutput(Entity<OffbrandHeartOrganComponent> ent, ref BodyRelayedEvent<BaseCardiacOutputEvent> args)
    {
        var damage = Comp<DamageableOrganComponent>(ent);

        args.Args = args.Args with
        {
            Output = !ent.Comp.Beating ? null : 1f - (damage.Damage.Float() / damage.MaxDamage.Float()),
        };
    }

    [SubscribeLocalEvent]
    private void OnCardiacCompensation(Entity<OffbrandHeartOrganComponent> ent,
        ref BodyRelayedEvent<CardiacCompensationEvent> args)
    {
        var damage = Comp<DamageableOrganComponent>(ent);
        var invert = MathF.Log(args.Args.Demand / args.Args.Supply);
        if (!float.IsFinite(invert))
            throw new InvalidOperationException($"demand/supply {args.Args.Demand}/{args.Args.Supply} is not finite: {invert}");

        var targetCompensation = ent.Comp.CompensationCoefficient * invert + ent.Comp.CompensationConstant;
        var healthFactor = !ent.Comp.Running ? 0f : 1f - (damage.Damage.Float() / damage.MaxDamage.Float());

        ent.Comp.Compensation = Math.Max(targetCompensation, 1f);
        args.Args = args.Args with { Compensation = ent.Comp.Compensation * healthFactor, Strain = Strain(ent) };

        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnHeartBeatStrain(Entity<HeartStopOnHighStrainComponent> ent, ref PotentialHeartStopEvent args)
    {
        var rand = SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(ent));

        if (_statusEffects.HasEffectComp<PreventHeartStopFromStrainStatusEffectComponent>(args.Body))
            return;

        var strain = Strain((ent, Comp<OffbrandHeartOrganComponent>(ent)));
        args.Stop = args.Stop || rand.Prob(ent.Comp.Chance) && strain > ent.Comp.Threshold;
    }

    [SubscribeLocalEvent]
    private void OnTargetDefibrillated(Entity<HeartDefibrillatableComponent> ent,
        ref BodyRelayedEvent<TargetDefibrillatedEvent> args)
    {
        TryRestartHeart(ent.Owner);
    }

    private static float Strain(Entity<OffbrandHeartOrganComponent> ent)
    {
        return Math.Max(ent.Comp.CompensationStrainCoefficient * ent.Comp.Compensation +
                        ent.Comp.CompensationStrainConstant,
            0f);
    }

    public void StopHeart(Entity<OffbrandHeartOrganComponent> ent)
    {
        ent.Comp.Beating = false;
        Dirty(ent);

        if (Comp<OrganComponent>(ent).Body is not { } body)
            return;

        var stoppedEvt = new HeartStoppedEvent();
        RaiseLocalEvent(body, ref stoppedEvt);

        if(!_statusEffects.TrySetStatusEffectDuration(Transform(ent).ParentUid, ent.Comp.HeartStoppedEffect))
            throw new InvalidOperationException("Failed to apply cardiac arrest status effect.");
    }

    public void TryRestartHeart(Entity<OffbrandHeartOrganComponent?, DamageableOrganComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp1, ref ent.Comp2, false))
            return;

        if (ent.Comp2.MaxDamage <= ent.Comp2.Damage || ent.Comp1.Beating)
            return;

        StartHeart((ent, ent.Comp1));
    }

    private void StartHeart(Entity<OffbrandHeartOrganComponent> ent)
    {
        ent.Comp.Beating = true;
        Dirty(ent);

        if (Comp<OrganComponent>(ent).Body is not { } body)
            return;

        if (_statusEffects.TryEffectsWithComp<CardiacArrestStatusEffectComponent>(Transform(ent).ParentUid, out var effects))
            foreach(var effect in effects)
                QueueDel(effect);

        var evt = new HeartStartedEvent();
        RaiseLocalEvent(body, ref evt);
    }
}
