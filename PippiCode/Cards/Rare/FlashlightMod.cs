using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Cards;

public sealed class FlashlightMod() : PippiModCard(2, CardType.Attack, TargetType.AllEnemies)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 100)];

    public override CardType Type => Light ? CardType.Attack : CardType.Skill;
    public override TargetType TargetType => Light ? TargetType.AnyEnemy : base.TargetType;
    private int BpmCost => DynamicVars["Bpm"].IntValue;
    protected override bool IsPlayable => CombatState is null || ChartRules.CanPay(Owner, BpmCost);

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool stunAll = !Light;
        if (!await ChartRules.For(Owner).SpendBpm(context, this, BpmCost, play)) return;
        if (PippiFight.For(Owner.Creature) is { } fight)
            fight.SilverGrade = true;

        var combat = CombatState!;
        const string hit = "vfx/pippi_flash_hit";
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.Flashlight, hit, combat.HittableEnemies,
            phase: stunAll ? 1 : 0, focus: stunAll ? null : play.Target);
        if (Light)
            await CreateAttack(play, hit).TargetingAllOpponents(combat).WithHitCount(DynamicVars["Hits"].IntValue)
                .OnlyPlayAnimOnce().Execute(context);
        foreach (var enemy in combat.HittableEnemies.Where(e => stunAll || e == play.Target).ToArray())
        {
            await CreatureCmd.Stun(enemy);
            if (motion is not null)
                PippiAttackAccents.Show(enemy, AttackAccent.FlashStun);
        }
    }

    protected override void UpgradeStandard() => DynamicVars["Bpm"].UpgradeValueBy(-20);
}
