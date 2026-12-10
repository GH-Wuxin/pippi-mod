using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Pippi.PippiCode.Ancients;

public sealed class DanTrial : TwinRelic
{
    private bool _hasTriggered;

    public override bool HasUponPickupEffect => true;
    public override bool IsUsedUp => HasTriggered;

    [SavedProperty]
    public bool HasTriggered
    {
        get => _hasTriggered;
        set
        {
            AssertMutable();
            _hasTriggered = value;
            Status = value ? RelicStatus.Disabled : RelicStatus.Normal;
        }
    }

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && player.Creature.CurrentHp > 10;

    public override Task AfterObtained() => LoseHp(10);

    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (player != Owner || room?.RoomType != RoomType.Elite ||
            (Light && (HasTriggered || Owner.RunState.CurrentActIndex != 0)))
            return false;

        rewards.Add(new RelicReward(RelicRarity.Rare, player));
        if (Light)
        {
            var options = CardCreationOptions.ForNonCombatWithUniformOdds([player.Character.CardPool],
                static card => card.Rarity == CardRarity.Rare);
            rewards.Add(new CardReward(options, 3, player));
            HasTriggered = true;
        }
        Flash();
        return true;
    }
}
