using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Powers;

public sealed class FullComboPower : PippiPower
{
    protected override string SmartDescriptionLocKey => IsMutable && Peppy.Active(Owner?.Player) ? Id.Entry + ".peppyDescription" :
        IsMutable && Owner?.Player?.GetRelic<Lazer>() is { IsMelted: false } ? Id.Entry + ".lazerDescription" : base.SmartDescriptionLocKey;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/full_combo.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    private bool IsActive => PippiFight.For(Owner)?.Combo >= ComboPower.FullComboThreshold;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && (target is null || target.Side != Owner.Side) && IsActive ? 3m : 1m;

    public override Task AfterHandEmptied(PlayerChoiceContext choiceContext, Player player)
    {
        // These are the phases used by the native Unceasing Top. End-of-turn discard is outside them.
        if (player == Owner.Player && IsActive && player.PlayerCombatState is { } combat && combat.Hand.IsEmpty &&
            combat.Phase is PlayerTurnPhase.AutoPrePlay or PlayerTurnPhase.Play or PlayerTurnPhase.AutoPostPlay)
            return CardPileCmd.Draw(choiceContext, 2, player);
        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawnEarly(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (card.Owner == Owner.Player && IsActive && card.Type == CardType.Curse && card.Pile?.Type == PileType.Hand &&
            (await CardCmd.Exhaust(choiceContext, card))?.success == true && IsActive)
            await CardPileCmd.Draw(choiceContext, 2, card.Owner);
    }
}
