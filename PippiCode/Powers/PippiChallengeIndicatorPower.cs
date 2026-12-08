using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Powers;

// Visual statuses only. Dedicated combat hooks still enforce the challenge rules.
public abstract class PippiChallengeIndicatorPower : PippiPower
{
    internal abstract string StableIconCode { get; }
    protected override string SmartDescriptionLocKey => IsMutable && this is HiddenEnemyChallengePower && Owner?.Monster is Act4.Ppy
        ? Id.Entry + (PippiChallengeModes.Whitecar(Owner.CombatState?.RunState) ? ".bossWhitecar" : ".boss")
        : IsMutable && PippiChallengeModes.Whitecar(Owner?.CombatState?.RunState)
        && this is (HiddenEnemyChallengePower or DoubleTimeChallengePower or NightcoreChallengePower)
        ? Id.Entry + ".whitecar" : base.SmartDescriptionLocKey;
    internal void Signal() => Flash();
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
    public override string CustomPackedIconPath => DreadModPanel.StableIconPath(StableIconCode);
    public override string CustomBigIconPath => CustomPackedIconPath;

    [HarmonyPatch]
    private static class OptionalSkin
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon));
            yield return AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.BigIcon));
        }

        private static bool Prefix(PowerModel __instance, ref Texture2D __result)
        {
            if (__instance is not PippiChallengeIndicatorPower { StableIconCode: { } code } ||
                DreadModPanel.SkinIcon(code) is not { } texture) return true;
            __result = texture;
            return false;
        }
    }
}

public sealed class HiddenChallengePower : PippiChallengeIndicatorPower
{
    internal override string StableIconCode => "HD";
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => IsMutable && Owner?.Player is { } player
        ? Math.Clamp(HiddenCombat.PlayLimit - HiddenCombat.Remaining(player), 0, HiddenCombat.PlayLimit) : 0;
    public override Color AmountLabelColor => DisplayAmount >= HiddenCombat.PlayLimit ? Colors.Red : base.AmountLabelColor;

    internal void RefreshCount(bool played)
    {
        InvokeDisplayAmountChanged();
        if (played && DisplayAmount == HiddenCombat.PlayLimit) Flash();
    }

    public override Task BeforeHandDraw(Player player,
        PlayerChoiceContext context, ICombatState state)
    {
        if (player == Owner.Player) RefreshCount(false);
        return Task.CompletedTask;
    }
}

public sealed class HiddenEnemyChallengePower : PippiChallengeIndicatorPower
{
    internal override string StableIconCode => "HD";
}

// Kept registered for compatibility; new encounters use one marker for every form.
public sealed class HiddenTestSubjectChallengePower : PippiChallengeIndicatorPower
{
    internal override string StableIconCode => "HD";
}

public sealed class DoubleTimeChallengePower : PippiChallengeIndicatorPower
{
    internal override string StableIconCode => "DT";
}

public sealed class NightcoreChallengePower : PippiChallengeIndicatorPower
{
    internal override string StableIconCode => "NC";
}
