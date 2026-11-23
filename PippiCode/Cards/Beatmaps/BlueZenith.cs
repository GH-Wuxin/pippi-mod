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

public sealed class BlueZenith() : BeatmapCard(40, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private static readonly SavedSpireField<CardModel, bool> ContractClaimed = new(() => false, "PippiBlueZenithClaimed");
    internal static void Initialize() => _ = ContractClaimed.Name;
    internal const int ElitePp = 200;
    internal const int BossPp = 500;
    internal const int EliteUpgrade = 50;
    internal const int BossUpgrade = 100;

    protected override IEnumerable<CardKeyword> AdditionalKeywords => [BaseLibKeywords.Purge];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("ElitePp", ElitePp), new DynamicVar("BossPp", BossPp)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || originalCost <= 0)
            return false;
        int stats = Math.Max(0, Owner.Creature.GetPowerAmount<StrengthPower>()) +
                    Math.Max(0, Owner.Creature.GetPowerAmount<DexterityPower>());
        modifiedCost = Math.Max(0, originalCost - 8m * stats);
        return modifiedCost != originalCost;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is StrengthPower or DexterityPower && power.Owner == Owner.Creature && Pile?.Type == PileType.Hand)
            InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }

    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        if (!PippiBalance.FirstResolution(play))
            return Task.CompletedTask;
        var original = PippiBalance.OriginalCard(this);
        if (ContractClaimed[original] || !PippiEconomyClaims.TryClaim(this, "BlueZenithContract"))
            return Task.CompletedTask;
        ContractClaimed[original] = true;
        PpWallet.ActivateBlueZenith(Owner, IsUpgraded);
        return BlueZenithPower.Sync(context, Owner, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["ElitePp"].UpgradeValueBy(EliteUpgrade);
        DynamicVars["BossPp"].UpgradeValueBy(BossUpgrade);
    }
}
