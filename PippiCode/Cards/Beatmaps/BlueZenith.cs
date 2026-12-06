using BaseLib.Cards;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class BlueZenith() : BeatmapCard(120, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private static readonly SavedSpireField<CardModel, bool> ContractClaimed = new(() => false, "PippiBlueZenithClaimed");
    internal static void Initialize() => _ = ContractClaimed.Name;
    internal bool AlreadyClaimed => IsMutable && Owner != null && ContractClaimed[PippiBalance.OriginalCard(this)];
    internal const int NormalPp = 7;
    internal const int ElitePp = 72;
    internal const int BossPp = 727;

    protected override IEnumerable<CardKeyword> AdditionalKeywords => [BaseLibKeywords.Purge];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Discount", 5)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || originalCost <= 0)
            return false;
        modifiedCost = Light ? Math.Min(originalCost, Math.Max(1, originalCost - Owner.Deck.Cards.Count / DynamicVars["Discount"].IntValue))
            : Math.Max(0, originalCost - DynamicVars["Discount"].BaseValue * Owner.Deck.Cards.Count);
        return modifiedCost != originalCost;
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

    protected override void UpgradeStandard() => DynamicVars["Discount"].UpgradeValueBy(1);
}
