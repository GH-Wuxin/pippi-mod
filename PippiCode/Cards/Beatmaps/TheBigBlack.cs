using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class TheBigBlack() : BeatmapCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DamageVar(6, ValueProp.Move), new DynamicVar("Hits", 15)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        var combat = CombatState!;
        const string hit = "vfx/pippi_black_hit";
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.BigBlack, hit, combat.HittableEnemies);
        var attack = await CreateAttack(play, hit)
            .TargetingAllOpponents(combat).WithHitCount(DynamicVars["Hits"].IntValue)
            .OnlyPlayAnimOnce().Execute(context);
        if (motion is null && attack.Results.LastOrDefault() is { } lastHit)
            foreach (var target in lastHit.Select(result => result.Receiver).Where(target => target.Side != Owner.Creature.Side).Distinct())
                VfxCmd.PlayOnCreatureCenter(target, "vfx/pippi_black_end", forceIfDead: true);
    }

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource) =>
        cardSource == this && props.IsPoweredAttack() && dealer == Owner.Creature && target.Side != dealer.Side &&
        result.TotalDamage > 0 && dealer.GetPower<ComboPower>() is { } combo
            ? combo.GainCombo(choiceContext, Light ? 3 : 5, this) : Task.CompletedTask;

    protected override void UpgradeStandard() => DynamicVars["Hits"].UpgradeValueBy(5);
}
