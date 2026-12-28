using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Cards;
using StreamCard = Pippi.PippiCode.Cards.Stream;

namespace Pippi.PippiCode.Character;

internal static class PippiCardMotion
{
    internal static bool HasPresentation(CardPlay play) => play.Card is Ooparts ||
        play.Player.Character is Pippi &&
        play.Player.Creature.GetCreatureNode()?.Body?.HasMethod("begin_signature") == true &&
        (play.Card is TheBigBlack or YomiYori or StreamAttack or FlashlightMod or WaitForApproach or PenPry ||
            play.Card is PippiCard card && StyleFor(card) != SignatureAttack.None);

    internal static async Task<AttackCommand> ExecutePresented(this AttackCommand attack,
        PlayerChoiceContext context, PippiCard card, int phase = 0, Creature? target = null)
    {
        var style = StyleFor(card);
        var owner = card.Owner.Creature;
        IEnumerable<Creature> anchors = target is null ? owner.CombatState?.HittableEnemies ?? [] : [target];
        using var motion = style == SignatureAttack.None ? null : PippiSignatureAttack.Begin(
            owner, style, PippiCardAttacks.EnemyHitEffect, anchors, attack, phase);
        if (style == SignatureAttack.AimLock && motion is not null)
            await FastPresentation.Windup(0.24f, 0.34f);
        return await attack.Execute(context);
    }

    private static SignatureAttack StyleFor(PippiCard card) => card switch
    {
        Circles or Uta or KyouranHeyKids => SignatureAttack.Strike,
        Lionheart or CantDefeatAirman or Gumbarlzo => SignatureAttack.Jump,
        ThroughTheFireAndFlames when card.Light => SignatureAttack.None,
        Down or ImageMaterial or AscensionToHeaven or ThroughTheFireAndFlames => SignatureAttack.Rapid,
        BassdropFreaks or FirstStorm => SignatureAttack.FullScreenJump,
        OperationZenithfall or Mmmmmmm or AFoolMoonNight => SignatureAttack.FingerSwitch,
        SnapStop => SignatureAttack.Strike,
        Accelerando => SignatureAttack.Jump,
        OffBeat => SignatureAttack.Fingerlock,
        FollowPoints => SignatureAttack.Opener,
        DoubleNote => SignatureAttack.Rapid,
        CrossScreen => SignatureAttack.FullScreenJump,
        KiaiTime when !card.Light => SignatureAttack.EndingSpike,
        SliderTick => SignatureAttack.RepeatSlider,
        Reupload => SignatureAttack.Rapid,
        ChordSnap => SignatureAttack.FingerSwitch,
        SliderTail => SignatureAttack.Jump,
        TouchDeviceMod => SignatureAttack.Touch,
        Ooparts => SignatureAttack.Ooparts,
        HardRockMod => SignatureAttack.HardRock,
        SideToSide => SignatureAttack.SideToSide,
        Overaim => SignatureAttack.Overaim,
        Jump => SignatureAttack.Jump,
        FullScreenJump => SignatureAttack.FullScreenJump,
        RepeatSlider => SignatureAttack.RepeatSlider,
        StreamCard => SignatureAttack.Rapid,
        HighAr => SignatureAttack.HighAr,
        Opener => SignatureAttack.Opener,
        EndingSpike => SignatureAttack.EndingSpike,
        FarmPp => SignatureAttack.FarmPp,
        ComboX2 when !card.Light => SignatureAttack.ComboX2,
        FingerSwitch => SignatureAttack.FingerSwitch,
        Fingerlock => SignatureAttack.Fingerlock,
        AimLock when !card.Light => SignatureAttack.AimLock,
        MapBounty => SignatureAttack.MapBounty,
        DaidaiGenome => SignatureAttack.DaidaiGenome,
        StrikePippi => SignatureAttack.Strike,
        Combo => SignatureAttack.Combo,
        _ => SignatureAttack.None
    };
}
