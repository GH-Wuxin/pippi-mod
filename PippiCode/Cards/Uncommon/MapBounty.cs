using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class MapBounty() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => Light ? [] : [Delete];

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(30, ValueProp.Move), new DynamicVar("Turns", 3), new DynamicVar("Pp", 80)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (play.Target.IsHittable && (Light && PippiEconomyClaims.HasPersistentDeckSource(this)
                ? PippiBalance.FirstResolution(play)
                : PippiEconomyClaims.TryClaim(this, "MapBounty")))
        {
            var bounty = (MapBountyPower)ModelDb.Power<MapBountyPower>().ToMutable();
            bounty.RewardPp = DynamicVars["Pp"].IntValue;
            await PowerCmd.Apply(context, bounty, play.Target, DynamicVars["Turns"].IntValue, Owner.Creature, this);
        }
        await AttackTarget(context, play);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(20);
        DynamicVars["Turns"].UpgradeValueBy(2);
        DynamicVars["Pp"].UpgradeValueBy(20);
    }
}
