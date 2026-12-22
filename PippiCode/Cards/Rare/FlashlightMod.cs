using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Cards;

public sealed class FlashlightMod() : PippiModCard(2, CardType.Skill, TargetType.AllEnemies)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 100)];

    private int BpmCost => DynamicVars["Bpm"].IntValue;
    protected override bool IsPlayable => CombatState is null || ChartRules.CanPay(Owner, BpmCost);

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!await ChartRules.For(Owner).SpendBpm(context, this, BpmCost, play)) return;
        if (PippiFight.For(Owner.Creature) is { } fight)
            fight.SilverGrade = true;

        var combat = CombatState!;
        const string hit = "vfx/pippi_flash_hit";
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.Flashlight, hit, combat.HittableEnemies,
            phase: 1);
        foreach (var enemy in combat.HittableEnemies.ToArray())
        {
            await CreatureCmd.Stun(enemy);
            if (motion is not null)
                PippiAttackAccents.Show(enemy, AttackAccent.FlashStun);
        }
    }

    protected override void UpgradeStandard() => DynamicVars["Bpm"].UpgradeValueBy(-20);
}
