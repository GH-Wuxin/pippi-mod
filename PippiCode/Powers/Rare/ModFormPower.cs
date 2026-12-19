using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;

namespace Pippi.PippiCode.Powers;

public sealed class ModFormPower : InstancedPippiPower
{
    protected override string SmartDescriptionLocKey =>
        IsMutable && Amount >= 2 && !LightMode.For(Owner.Player) ? Id.Entry + ".upgradedDescription" : base.SmartDescriptionLocKey;
    private int _lastGrant = -1;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState) =>
        player == Owner.Player ? ChooseMod(choiceContext) : Task.CompletedTask;

    internal async Task ChooseMod(PlayerChoiceContext choiceContext)
    {
        var player = Owner.Player!;
        int turn = player.PlayerCombatState!.TurnNumber;
        if (_lastGrant == turn || Owner.IsDead)
            return;
        _lastGrant = turn;
        var mods = ModelDb.CardPool<PippiCardPool>().AllCards.OfType<PippiModCard>();
        var choices = CardFactory.GetDistinctForCombat(player, mods, !LightMode.For(player) ? 1 : Amount < 2 ? 2 : 3, player.RunState.Rng.CombatCardGeneration).ToList();
        if (choices.Count == 0)
            return;
        foreach (var card in choices.OfType<PippiModCard>())
        {
            if (!LightMode.For(player) && Amount >= 2)
                CardCmd.Upgrade(card);
            if (LightMode.For(player)) card.ApplyModFormKeywords();
        }
        PippiPowerDisplay.Claim(Owner, PowerStyle.ModForm);
        if (!LightMode.For(player))
        {
            await CardPileCmd.AddGeneratedCardToCombat(choices[0], PileType.Hand, player);
            PippiPowerDisplay.Signal(Owner, PowerStyle.ModForm, PowerBeat.Select);
            return;
        }
        PippiPowerDisplay.Signal(Owner, PowerStyle.ModForm, value: choices.Count);
        PippiPowerDisplay.ShowModChoices(Owner, choices.Count);
        CardModel? picked;
        try
        {
            picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, choices, player,
                new CardSelectorPrefs(new LocString("cards", "PIPPI-MOD_FORM.selectionScreenPrompt"), 1))).FirstOrDefault();
        }
        finally
        {
            PippiPowerDisplay.ShowModChoices(Owner, 0);
        }
        if (picked is not null)
        {
            await CardPileCmd.AddGeneratedCardToCombat(picked, PileType.Hand, player);
            if (picked.Pile?.Type == PileType.Hand)
                PippiPowerDisplay.Signal(Owner, PowerStyle.ModForm, PowerBeat.Select);
        }
    }
}
