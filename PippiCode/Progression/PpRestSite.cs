using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

internal static class PpRestSite
{
    private static readonly Func<RestSiteOption, Player> GetOwner =
        AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner").CreateDelegate<Func<RestSiteOption, Player>>();

    [HarmonyPatch(typeof(RestSiteOption), nameof(RestSiteOption.Title), MethodType.Getter)]
    private static class PaidTitle
    {
        private static void Postfix(RestSiteOption __instance, ref LocString __result)
        {
            if (__instance is PpRestOption option)
                __result = option.PricedTitle;
        }
    }

    [HarmonyPatch]
    private static class RepeatOptions
    {
        private static MethodBase TargetMethod() => AccessTools.AsyncMoveNext(
            AccessTools.DeclaredMethod(typeof(RestSiteSynchronizer), "ChooseOption"));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod)
        {
            var clear = AccessTools.Method(typeof(List<RestSiteOption>), nameof(List<RestSiteOption>.Clear));
            var remove = AccessTools.Method(typeof(List<RestSiteOption>), nameof(List<RestSiteOption>.RemoveAt));
            var index = AccessTools.Field(__originalMethod.DeclaringType, "optionIndex");
            var finishSingle = AccessTools.Method(typeof(PpRestSite), nameof(FinishSingleChoice));
            var finishMultiple = AccessTools.Method(typeof(PpRestSite), nameof(FinishOneOfManyChoices));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(clear))
                {
                    var loadState = new CodeInstruction(OpCodes.Ldarg_0);
                    instruction.MoveLabelsTo(loadState);
                    yield return loadState;
                    yield return new CodeInstruction(OpCodes.Ldfld, index);
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = finishSingle;
                }
                else if (instruction.Calls(remove))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = finishMultiple;
                }
                yield return instruction;
            }
        }
    }

    private static void FinishSingleChoice(List<RestSiteOption> options, int selectedIndex)
    {
        RestSiteOption selected = options[selectedIndex];
        options.Clear();
        OfferPaidOptions(options, selected);
    }

    private static void FinishOneOfManyChoices(List<RestSiteOption> options, int selectedIndex)
    {
        RestSiteOption selected = options[selectedIndex];
        options.RemoveAt(selectedIndex);
        OfferPaidOptions(options, selected);
    }

    private static void OfferPaidOptions(List<RestSiteOption> options, RestSiteOption selected)
    {
        Player owner = GetOwner(selected);
        if (owner.Character is not PippiCharacter)
            return;

        options.RemoveAll(option => option is PpRestOption);
        if (PpWallet.Balance(owner) < Math.Max(0, PpRestOption.RestPrice - PpWallet.RestDiscount(owner)))
            return;

        foreach (var action in RestSiteOption.Generate(owner))
        {
            if (action is not (HealRestSiteOption or SmithRestSiteOption) ||
                options.Any(option => option.OptionId == action.OptionId))
                continue;

            var paid = new PpRestOption(owner, action);
            if (paid.IsEnabled)
                options.Add(paid);
        }
    }
}
