using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class YomiYori() : BeatmapCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override bool IsPlayable => CombatState is null || !Light || CurrentCombo >= 100;
    public override bool ShouldPlay(MegaCrit.Sts2.Core.Models.CardModel card, AutoPlayType autoPlayType) =>
        card != this || IsPlayable;

    protected override IEnumerable<DynamicVar> StandardVars => [new DamageVar(100, ValueProp.Move)];
    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        const string hit = "vfx/vfx_big_slash_impact";
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.Yomi, hit, [play.Target]);
        await AttackTarget(context, play, 2, hitEffect: hit);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(50);
}
