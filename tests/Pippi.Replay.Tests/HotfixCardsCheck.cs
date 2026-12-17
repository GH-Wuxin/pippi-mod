using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task VerifyHotfixCards(bool light)
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "hotfix cards live");
            await EmptyHand();
            var hyperdash = await RelicCmd.Obtain<Hyperdash>(player);
            bool zh = LocManager.Instance.Language == "zhs";
            var expectedTitle = zh ? "回收" : "Recover";
            var expectedTip = zh ? "从消耗牌堆加入手牌" : "Add a card from your Exhaust Pile to your hand.";
            Check("Recovery tip appears in the correct mode and language",
                hyperdash.HoverTipsExcludingRelic.OfType<HoverTip>().Count(x => x.Title == expectedTitle && x.Description == expectedTip),
                light ? 1 : 0);
            if (!light)
            {
                var cycle = await Add<CycleHit>(upgrade: true);
                Check("Normal Cycle Hit keeps 2 energy", cycle.EnergyCost.GetWithModifiers(CostModifiers.None), 2);
                Check("Normal Cycle Hit keeps 75%", cycle.DynamicVars["Percent"].IntValue, 75);
                var salvage = await Play<SalvageCombo>();
                Check("Normal Salvage still exhausts", salvage.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
                return;
            }
            foreach (bool upgraded in new[]{false,true})
            {
                await PowerCmd.Remove<WeakPower>(Enemy);
                await PowerCmd.Remove<VulnerablePower>(Enemy);
                var cycle = await Add<CycleHit>(upgrade: upgraded);
                var desc = cycle.GetDescriptionForPile(PileType.Hand, Enemy);
                int stacks = upgraded ? 3 : 2;
                Check("Cycle Hit shows both correctly styled amounts", System.Text.RegularExpressions.Regex.Matches(
                    desc, $@"(?<![0-9]){stacks}(?![0-9])").Count, 2);
                Check("Cycle Hit costs 1 energy", cycle.EnergyCost.GetWithModifiers(CostModifiers.None), 1);
                await Play(cycle);
                Check("Cycle Hit applies Weak in native combat", Enemy.GetPowerAmount<WeakPower>(), stacks);
                Check("Cycle Hit applies Vulnerable in native combat", Enemy.GetPowerAmount<VulnerablePower>(), stacks);
            }
            foreach(bool upgraded in new[]{false,true})
            {
                var salvage = await Play<SalvageCombo>(upgrade: upgraded);
                Check("Light Salvage Combo exhausts in native combat", salvage.Pile?.Type == PileType.Exhaust ? 1 : 0,1);
            }
            var spent = await Add<StrikePippi>();
            await CardCmd.Exhaust(_context,spent);
            Check("Source was really exhausted", spent.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
            Check("Before recovery it costs 1", spent.EnergyCost.GetWithModifiers(CostModifiers.All), 1);
            await Play<Replay>();
            Check("Replay actually recovers to hand", spent.Pile?.Type == PileType.Hand ? 1 : 0, 1);
            Check("Hyperdash grants the recovered card free energy cost", spent.EnergyCost.GetWithModifiers(CostModifiers.All), 0);
        }
    }
}
