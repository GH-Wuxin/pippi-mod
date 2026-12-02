using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

public sealed class BookmarkPower : PippiPower
{
    private Node2D? _ribbon;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? source, CardPlay? play) => target == Owner && (!LightMode.Active(Owner.CombatState?.RunState) || props.IsPoweredAttack()) ? 1 + Amount / 100m : 1;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (applier?.Player?.Character is global::Pippi.PippiCode.Character.Pippi)
            _ribbon = PippiTargetMark.Attach(Owner, TargetMark.Bookmark, Amount);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        PippiTargetMark.Release(_ribbon);
        _ribbon = null;
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && result.TotalDamage > 0 &&
            (!LightMode.Active(Owner.CombatState?.RunState) || props.IsPoweredAttack()))
            PippiTargetMark.React(_ribbon);
        return Task.CompletedTask;
    }
}
