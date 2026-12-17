using BaseLib.Cards;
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

    protected override IEnumerable<CardKeyword> AdditionalKeywords => [BaseLibKeywords.Purge, Unupgradable];
    public override int MaxUpgradeLevel => 0;
    protected override bool IsPlayable => CombatState is null || (Light ? CurrentCombo >= 1000 : CurrentCombo > 1000);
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
