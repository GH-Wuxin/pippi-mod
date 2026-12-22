using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Progression.Events;

namespace Pippi.PippiCode.Powers;

public sealed class ModFormPower : InstancedPippiPower
{
    protected override string SmartDescriptionLocKey =>
        IsMutable && Amount >= 2 ? Id.Entry + ".upgradedDescription" : base.SmartDescriptionLocKey;
    private int _lastGrant = -1;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;
        int turn = player.PlayerCombatState!.TurnNumber;
        if (_lastGrant == turn || Owner.IsDead)
            return;
        _lastGrant = turn;
        var mods = ModelDb.CardPool<PippiCardPool>().AllCards.OfType<PippiModCard>();
        if (CardFactory.GetDistinctForCombat(player, mods, 1, player.RunState.Rng.CombatCardGeneration)
            .FirstOrDefault() is not PippiModCard card) return;
        PippiPowerDisplay.Claim(Owner, PowerStyle.ModForm);
        if (Amount >= 2) CardCmd.Upgrade(card);
        if (LightMode.For(player)) card.ApplyModFormKeywords();
        else EventCardMarks.MakeFreeThisTurn(card, player);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        PippiPowerDisplay.Signal(Owner, PowerStyle.ModForm, PowerBeat.Select);
    }
}
