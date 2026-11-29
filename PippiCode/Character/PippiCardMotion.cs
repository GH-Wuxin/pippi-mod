using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Cards;
using StreamCard = Pippi.PippiCode.Cards.Stream;

namespace Pippi.PippiCode.Character;

internal static class PippiCardMotion
{
    internal static async Task<AttackCommand> ExecutePresented(this AttackCommand attack,
        PlayerChoiceContext context, PippiCard card, int phase = 0, Creature? target = null)
    {
        var style = StyleFor(card);
        var owner = card.Owner.Creature;
        IEnumerable<Creature> anchors = target is null ? owner.CombatState?.HittableEnemies ?? [] : [target];
        using var motion = style == SignatureAttack.None ? null : PippiSignatureAttack.Begin(
            owner, style, PippiCardAttacks.EnemyHitEffect, anchors, attack, phase);
        return await attack.Execute(context);
    }

    private static SignatureAttack StyleFor(PippiCard card) => card switch
    {
        TouchDeviceMod => SignatureAttack.Touch,
        Ooparts => SignatureAttack.Ooparts,
        HardRockMod => SignatureAttack.HardRock,
        SideToSide => SignatureAttack.SideToSide,
        Overaim => SignatureAttack.Overaim,
        PenPry => SignatureAttack.PenPry,
        Jump => SignatureAttack.Jump,
        FullScreenJump => SignatureAttack.FullScreenJump,
        RepeatSlider => SignatureAttack.RepeatSlider,
        StreamCard => SignatureAttack.Rapid,
        HighAr => SignatureAttack.HighAr,
        Opener => SignatureAttack.Opener,
        EndingSpike => SignatureAttack.EndingSpike,
        FarmPp => SignatureAttack.FarmPp,
        ComboX2 => SignatureAttack.ComboX2,
        FingerSwitch => SignatureAttack.FingerSwitch,
        Fingerlock => SignatureAttack.Fingerlock,
        AimLock => SignatureAttack.AimLock,
        MapBounty => SignatureAttack.MapBounty,
        DaidaiGenome => SignatureAttack.DaidaiGenome,
        StrikePippi => SignatureAttack.Strike,
        Combo => SignatureAttack.Combo,
        _ => SignatureAttack.None
    };
}
