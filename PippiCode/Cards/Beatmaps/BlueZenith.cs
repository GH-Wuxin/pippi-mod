using MegaCrit.Sts2.Core.Rooms;
using BaseLib.Cards;
using MegaCrit.Sts2.Core.Localization;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class BlueZenith() : BeatmapCard(0, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private static readonly SavedSpireField<CardModel, bool> ContractClaimed = new(() => false, "PippiBlueZenithClaimed");
    internal static void Initialize() => _ = ContractClaimed.Name;
    internal bool AlreadyClaimed => IsMutable && Owner != null &&
        (Light ? PpWallet.BlueZenithCount(Owner) > 0 : ContractClaimed[PippiBalance.OriginalCard(this)]);
    internal const int NormalPp = 7;
    internal const int ElitePp = 72;
    internal const int BossPp = 727;
    private const int LightThreshold = 727;
    private const int NormalThreshold = 1001;

    protected override void AddExtraArgsToDescription(LocString description)
    {
        if (Light) return;
        bool inHand = IsMutable && Pile?.Type == PileType.Hand && Owner?.PlayerCombatState != null;
        int missing = inHand ? Math.Max(0, NormalThreshold - CurrentCombo) : NormalThreshold;
        description.Add("InHand", inHand);
        description.Add("NeedsCombo", missing > 0);
        description.Add("MissingCombo", missing);
        int payout = inHand && Owner!.RunState.CurrentRoom is CombatRoom room ? room.RoomType switch
        {
            RoomType.Elite => ElitePp,
            RoomType.Boss => BossPp,
            _ => NormalPp,
        } : NormalPp;
        description.Add("RoomPp", payout);
    }

    protected override IEnumerable<CardKeyword> AdditionalKeywords => [BaseLibKeywords.Purge, Unupgradable];
    public override int MaxUpgradeLevel => 0;
    protected override bool IsPlayable => CombatState is null ||
        (Light ? CurrentBpm + CurrentCombo >= LightThreshold : CurrentCombo >= NormalThreshold);
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    // Older decks can contain an upgraded contract. Keep its identity and claims.
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable))]
    private static class ReadOldUpgrade
    {
        private static void Prefix(ref SerializableCard save)
        {
            if (save.CurrentUpgradeLevel <= 0 || save.Id != ModelDb.Card<BlueZenith>().Id) return;
            save = new SerializableCard
            {
                Id = save.Id, FloorAddedToDeck = save.FloorAddedToDeck,
                Enchantment = save.Enchantment, Props = save.Props
            };
        }
    }

    internal void WithdrawPendingContract()
    {
        var original = PippiBalance.OriginalCard(this);
        if (!ContractClaimed[original]) return;
        ContractClaimed[original] = false;
        PpWallet.WithdrawNewZenith(Owner);
        PippiEconomyClaims.CancelPending(this, "BlueZenithContract");
    }

    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        if (!PippiBalance.FirstResolution(play))
            return Task.CompletedTask;
        var original = PippiBalance.OriginalCard(this);
        if (ContractClaimed[original] || !PippiEconomyClaims.TryClaim(this, "BlueZenithContract"))
            return Task.CompletedTask;
        ContractClaimed[original] = true;
        PpWallet.ActivateBlueZenith(Owner);
        return BlueZenithPower.Sync(context, Owner, this);
    }

    protected override void UpgradeStandard() { }
}
