using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Progression.Events;

public sealed class AutoStart : CustomEnchantmentModel
{
    public override bool ShowAmount => false;
    protected override string CustomIconPath => MainFile.ResPath + "/images/relics/auto_start.png";
    public override bool CanEnchantCardType(CardType type) => type == CardType.Power;
    internal static bool Eligible(CardModel card) => card.Type == CardType.Power && card.Enchantment == null &&
        ModelDb.Enchantment<AutoStart>().CanEnchant(card);
}

public abstract class RoomCounter : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override bool ShowCounter => true;
    internal void Refresh() => InvokeDisplayAmountChanged();
    internal RoomEventSave? Data => IsMutable && Owner != null ? RoomEventProgress.Get(Owner) : null;
}

public sealed class StorageBox : RoomCounter
{
    public override int DisplayAmount => Data?.StorageBattles ?? 0;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Data?.StoredCards.Select(c => (IHoverTip)new CardHoverTip(CardModel.FromSerializable(c))) ?? [];
}

public sealed class FastPractice : RoomCounter
{
    public override int DisplayAmount => Data?.TempoBattles ?? 0;
}
public sealed class SlowPractice : RoomCounter
{
    public override int DisplayAmount => Data?.TempoBattles ?? 0;
}
