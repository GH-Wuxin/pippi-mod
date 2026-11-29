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
    internal virtual string? StableIconCode => null;
    protected override string SmartDescriptionLocKey => IsMutable && PippiChallengeModes.Whitecar(Owner?.CombatState?.RunState)
        && this is (HiddenEnemyChallengePower or DoubleTimeChallengePower or NightcoreChallengePower)
        ? Id.Entry + ".whitecar" : base.SmartDescriptionLocKey;
    internal void Signal() => Flash();
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
    public override string CustomPackedIconPath => StableIconCode is { } code
        ? DreadModPanel.StableIconPath(code) : $"{MainFile.ResPath}/images/powers/hidden_mod_power.png";
    public override string CustomBigIconPath => StableIconCode is { } code
        ? DreadModPanel.StableIconPath(code) : $"{MainFile.ResPath}/images/powers/big/hidden_mod_power.png";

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

public sealed class HiddenChallengePower : PippiChallengeIndicatorPower { }

public sealed class HiddenEnemyChallengePower : PippiChallengeIndicatorPower { }

// Kept registered for compatibility; new encounters use one marker for every form.
public sealed class HiddenTestSubjectChallengePower : PippiChallengeIndicatorPower { }

public sealed class DoubleTimeChallengePower : PippiChallengeIndicatorPower
{
    internal override string StableIconCode => "DT";
}

public sealed class NightcoreChallengePower : PippiChallengeIndicatorPower
{
    internal override string StableIconCode => "NC";
}
