using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.CardSelection;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

/// <summary>
/// This is the base class for your mod's cards, which is set up to load the card's images from your mod's resources.
/// When creating a card, right click the Cards folder and create a new file with the Custom Card template.
/// This will generate a class that extends this one.
/// You can also just create the class manually; just make sure to inherit from this class.
/// </summary>
[Pool(typeof(PippiCardPool))]
public abstract partial class PippiCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    CustomCardModel(cost, type, rarity, target)
{
    public override CardPoolModel Pool => ModelDb.CardPool<PippiCardPool>();

    //Image size:
    //Normal art: 1000x760 (Using 500x380 should also work, it will simply be scaled.)
    //Full art: 606x852
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    
    //Smaller variants of card images for efficiency:
    //Smaller variant of fullart: 250x350
    //Smaller variant of normalart: 250x190
    
    //Uses card_portraits/card_name.png as image path. These should be smaller images.
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    public override string BetaPortraitPath => PortraitPath;

    protected int CurrentBpm => CombatState is null ? 0 : Owner.Creature.GetPowerAmount<BpmPower>();

    protected int CurrentCombo => CombatState is null ? 0 : PippiFight.For(Owner.Creature)?.Combo ?? 0;

    protected Task GainBpm(PlayerChoiceContext choiceContext, int amount)
    {
        var creature = Owner.Creature;
        if (creature.GetPower<BpmPower>() is null)
            amount += BpmPower.StartingBpm;
        return PowerCmd.Apply<BpmPower>(choiceContext, creature, amount, creature, this);
    }

    protected Task GainCombo(PlayerChoiceContext choiceContext, CardPlay cardPlay, int amount) =>
        Owner.Creature.GetPower<ComboPower>()?.GainFromCard(choiceContext, cardPlay, amount) ?? Task.CompletedTask;

    protected AttackCommand CreateAttack(CardPlay cardPlay, string hitEffect = PippiCardAttacks.EnemyHitEffect) =>
        DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).WithPippiHitEffect(hitEffect);

    protected Task AttackTarget(PlayerChoiceContext choiceContext, CardPlay cardPlay,
        int hitCount = 1, string hitEffect = PippiCardAttacks.EnemyHitEffect)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        return CreateAttack(cardPlay, hitEffect).Targeting(cardPlay.Target).WithHitCount(hitCount)
            .ExecutePresented(choiceContext, this, target: cardPlay.Target);
    }

    protected async Task<int> ExhaustFromHand(PlayerChoiceContext choiceContext, CardSelectorPrefs prefs,
        Func<CardModel, IDisposable?>? trackVisual = null)
    {
        var selected = await CardSelectCmd.FromHand(choiceContext, Owner, prefs, card => card != this, this);
        int exhausted = 0;
        foreach (var card in selected)
        {
            using var visual = trackVisual?.Invoke(card);
            if ((await CardCmd.Exhaust(choiceContext, card))?.success == true)
                exhausted++;
        }
        return exhausted;
    }
}
