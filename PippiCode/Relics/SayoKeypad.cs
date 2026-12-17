using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class SayoKeypad : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    private int _streak;
    private bool _earned;
    private int _strength;
    private int _dexterity;
    public override bool ShowCounter => _streak > 0;
    public override int DisplayAmount => _streak;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DexterityPower>()];

    public override Task BeforeCombatStart()
    {
        _streak = _strength = _dexterity = 0;
        _earned = false;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner || !cardPlay.IsFirstInSeries || Owner.Creature.CombatState?.CurrentSide != CombatSide.Player)
            return;
        if (LightMode.For(Owner))
        {
            if (_earned || IsMelted || !PippiBalance.IsManual(cardPlay)) return;
            // An Attack after another Attack can start a fresh A-S-A.
            _streak = (_streak, cardPlay.Card.Type) switch
            {
                (2, CardType.Attack) => 3,
                (_, CardType.Attack) => 1,
                (1, CardType.Skill) => 2,
                _ => 0
            };
            _earned = _streak == 3;
            if (_earned) _streak = 0;
            InvokeDisplayAmountChanged();
            if (!_earned) return;
            Flash();
            var ctx = new ThrowingPlayerChoiceContext();
            await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, 1, Owner.Creature, null);
            await PowerCmd.Apply<DexterityPower>(ctx, Owner.Creature, 1, Owner.Creature, null);
            return;
        }

        var expected = _streak % 2 == 0 ? CardType.Skill : CardType.Attack;
        if (cardPlay.Card.Type != expected)
        {
            await EndStreak();
            if (cardPlay.Card.Type != CardType.Skill)
                return;
        }
        _streak++;
        InvokeDisplayAmountChanged();
        if (_streak < 3)
            return;

        Flash();
        var creature = Owner.Creature;
        var context = new ThrowingPlayerChoiceContext();
        int before = creature.GetPowerAmount<StrengthPower>();
        await PowerCmd.Apply<StrengthPower>(context, creature, 1, creature, null);
        _strength += Math.Max(0, creature.GetPowerAmount<StrengthPower>() - before);
        before = creature.GetPowerAmount<DexterityPower>();
        await PowerCmd.Apply<DexterityPower>(context, creature, 1, creature, null);
        _dexterity += Math.Max(0, creature.GetPowerAmount<DexterityPower>() - before);
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        participants.Contains(Owner.Creature) ? EndStreak() : Task.CompletedTask;

    public override Task AfterCombatEnd(MegaCrit.Sts2.Core.Rooms.CombatRoom room) => BeforeCombatStart();

    private async Task EndStreak()
    {
        if (_streak == 0)
            return;
        _streak = 0;
        InvokeDisplayAmountChanged();
        await Withdraw<StrengthPower>(_strength);
        await Withdraw<DexterityPower>(_dexterity);
        _strength = _dexterity = 0;
    }

    // Expiring the relic's own contribution isn't a debuff application and must not consume Artifact.
    private async Task Withdraw<T>(int amount) where T : PowerModel
    {
        if (amount == 0 || Owner.Creature.IsDead)
            return;
        var creature = Owner.Creature;
        if (creature.GetPower<T>() is not { } power)
        {
            ModelDb.Power<T>().ToMutable().ApplyInternal(creature, -amount, silent: false);
            return;
        }
        power.SetAmount(power.Amount - amount, silent: false);
        if (power.Amount == 0)
            await PowerCmd.Remove(power);
    }
}
