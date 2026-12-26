using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using Pippi.PippiCode.Powers;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Relics;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static void CheckMerchantSpeaker(NMerchantInventory inventory, Player pippi)
    {
        // Keep the run eligible. Change only the shopper seen by the prefix
        // and restore the original inventory before the next frame.
        var original = inventory.Inventory;
        var setter = AccessTools.PropertySetter(typeof(NMerchantInventory), nameof(NMerchantInventory.Inventory));
        var dialogue = inventory.GetNode<NMerchantDialogue>("%Dialogue");
        var greet = AccessTools.Method(ModType("Progression.LazerStory"), "Greet");
        bool UseNative() => (bool)greet.Invoke(null, [dialogue])!;
        var defect = Player.CreateForNewRun<MegaCrit.Sts2.Core.Models.Characters.Defect>(UnlockState.all, pippi.NetId);
        try
        {
            Check("Pippi keeps her current shop exchange", UseNative() ? 1 : 0, 0);
            setter.Invoke(inventory, [new MerchantInventory(defect)]);
            Check("Defect gets native dialogue in a Pippi run", UseNative() ? 1 : 0, 1);
        }
        finally
        {
            setter.Invoke(inventory, [original]);
        }
    }

    private static async Task VerifyLazerStory(NGame game, bool reverse)
    {
        foreach (string id in new[] { "merchant_ftue", "rest_site_ftue", "combat_reward_ftue", "obtain_relic_ftue" })
            SaveManager.Instance.Progress.MarkFtueAsComplete(id);
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        await game.StartNewSingleplayerRun(player, true,
            [ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()], [],
            "PIPPISHOP", GameMode.Standard, false, 10, null);
        var manager = RunManager.Instance;
        var run = (RunState)player.RunState;
        var tree = (SceneTree)Engine.GetMainLoop();
        async Task Pause(double seconds) => await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        string Text(string key) => new LocString("events", "PIPPI_STORY." + key).GetFormattedText();
        var visits = AccessTools.Field(ModType("Progression.LazerStory"), "Visits").GetValue(null)!;
        object History()
        {
            object?[] args = [run, null];
            if (!(bool)visits.GetType().GetMethod("TryGetValue")!.Invoke(visits, args)!) throw new Exception("Missing story history");
            return args[1]!;
        }
        for (int act = 0; act < 4; act++)
        {
            if (act == 3)
            {
                var fourth = (ActModel)AccessTools.Method(typeof(PippiFourthAct), "ForRun").Invoke(null, null)!;
                var set = (Action<RunState, IReadOnlyList<ActModel>>)AccessTools.Field(ModType("Act4.FourthActRoute"), "SetActs").GetValue(null)!;
                set(run, [..run.Acts, fourth]);
            }
            if (act > 0) await manager.EnterAct(act, doTransition: false);
            await manager.EnterMapCoordDebug(run.Map.StartingMapPoint.coord, RoomType.RestSite);
            await WaitFor(() => ContainsBubble(tree, Text($"CAMP.{act + 1}")), "fire " + act);
            Check($"Camp line {act + 1} appears once", NRestSiteRoom.Instance!.FindChildren("PippiCampLine", "", true, false).Count, 1);
            await CaptureFourthFrame($"camp-{act+1}", delay: .7);
            if (act == 0) await ClaimFusion(player, reverse);
            await manager.EnterRoomDebug(RoomType.RestSite);
            await Pause(.85);
            Check("Second fire is quiet", NRestSiteRoom.Instance!.HasNode("PippiCampLine") ? 1 : 0, 0);
            await manager.EnterRoomDebug(RoomType.Shop);
            var shop = NMerchantRoom.Instance!;
            var inv = shop.Inventory;
            var history = History();
            var shops = AccessTools.Field(history.GetType(), "Shops");
            for (int mask = 0; mask < (1 << act); mask++)
            {
                shops.SetValue(history, mask);
                string key = $"SHOP.{act + 1}.{mask}.";
                shop.OpenInventory();
                await WaitFor(() => ContainsBubble(tree, Text(key+"0")), "merchant "+key);
                if (act == 0)
                {
                    CheckMerchantSpeaker(inv, player);
                    inv.Close();
                    await Pause(.65);
                    Check("Leaving before the reply does not count", (int)shops.GetValue(history)!, 0);
                    shop.OpenInventory();
                    await WaitFor(() => ContainsBubble(tree, Text(key+"1")), "first reply");
                    await Pause(.95);
                    inv.Close();
                    await Pause(.65);
                    if (manager.ShouldSave)
                        visits.GetType().GetMethod("Remove", [typeof(RunState)])!.Invoke(visits, [run]);
                    shop.OpenInventory();
                    await WaitFor(() => inv.HasNode("PippiShopExchange"), "reopened conversation");
                    history = History();
                    await WaitFor(() => ContainsBubble(tree, Text(key+"2")), "resume at second exchange");
                }
                await WaitFor(() => ContainsBubble(tree, Text(key+(act==0?"3":"1"))), "reply "+key);
                await Pause(.9);
                var layer = inv.GetNode<Node2D>("PippiShopExchange");
                Check("Speech accepts no input "+key, layer.FindChildren("*","Control",true,false).OfType<Control>()
                    .Count(c => c.MouseFilter != Control.MouseFilterEnum.Ignore), 0);
                Check("Completed history "+key, (int)shops.GetValue(history)!, mask | (1 << act));
                if (mask == (1 << act)-1) await CaptureFourthFrame($"shop-{act+1}", delay: .1);
                inv.Close();
                await Pause(.6);
                Check("Closing removes both bubbles", inv.HasNode("PippiShopExchange") ? 1 : 0, 0);
                shop.OpenInventory();
                await Pause(1.1);
                Check("No repeat in this act", inv.HasNode("PippiShopExchange") ? 1 : 0, 0);
                inv.Close();
                await Pause(.6);
            }
        }
    }

    private static async Task ClaimFusion(Player player, bool reverse)
    {
        var stable = ModelDb.Relic<OsuStable>().ToMutable();
        var lazer = ModelDb.Relic<Lazer>().ToMutable();
        var a = new RelicReward(reverse ? lazer : stable, player);
        var b = new RelicReward(reverse ? stable : lazer, player);
        var set = new RewardsSet(player).EmptyForRoom(player.RunState.CurrentRoom!).WithCustomRewards([a,b]);
        var offer = set.Offer();
        await WaitFor(() => NOverlayStack.Instance?.Peek() is NRewardsScreen, "native relic rewards");
        var screen = (NRewardsScreen)NOverlayStack.Instance!.Peek()!;
        foreach (var reward in new[] {a,b})
        {
            var button = screen.FindChildren("*","",true,false).OfType<NRewardButton>().Single(x => x.Reward == reward);
            bool claimed = false;
            button.RewardClaimed += _ => claimed = true;
            await WaitFor(() => button.IsEnabled, "relic button available");
            await (Task)AccessTools.Method(typeof(NRewardButton), "GetReward").Invoke(button,null)!;
            Check("Native reward callback completes "+reward.ClaimedRelic!.Id, claimed ? 1 : 0, 1);
            await CaptureFourthFrame("fusion-"+(reward==a?"first":"second"),delay:.65);
        }
        await WaitFor(() => offer.IsCompleted, "relic screen finishes");
        await offer;
        Check("Both ingredients consumed",player.Relics.Count(r=>r is OsuStable or Lazer),0);
        Check("One peppy in model",player.Relics.OfType<Peppy>().Count(),1);
        Check("One peppy in HUD",NRun.Instance!.GlobalUi.RelicInventory.RelicNodes.Count(n=>n.Relic.Model is Peppy),1);
    }

    private static async Task ClearTestBuffs(Creature self)
    {
        foreach (var power in self.Powers.Where(p => p.TypeForCurrentAmount == PowerType.Buff &&
            p is not (BpmPower or ComboPower)).ToArray())
            await PowerCmd.Remove(power);
    }

    private static async Task PrepareCleanseTest(Player player, PlayerChoiceContext context)
    {
        var self = player.Creature;
        await ClearTestBuffs(self);
        await PowerCmd.Apply<IntangiblePower>(context, self, 4, self, null);
        await PowerCmd.Apply<HalfTimeModPower>(context, self, 12, self, null);
    }

    private static async Task VerifyFinalExtras(Ppy ppy, Player player, PlayerChoiceContext context, bool activeKick)
    {
        var self = player.Creature;
        var boss = ppy.Creature;
        var pc = player.PlayerCombatState!;
        var normal = ppy.NextMove;
        var get = AccessTools.Method(typeof(Ppy), "FinalBonus");
        async Task Extra(int roll, string expected)
        {
            object option = get.Invoke(ppy, [roll])!;
            var move = (MoveState)AccessTools.Property(option.GetType(), "Move").GetValue(option)!;
            Check("Exclusive extra "+expected, move.Id == "EXTRA_"+expected ? 1 : 0, 1);
            if (roll == 1)
            {
                var attack = move.Intents.OfType<AttackIntent>().Single();
                Check("Extra stream hits", attack.Repeats, 10);
                Check("Extra stream damage", (int)attack.DamageCalc!(), 2);
            }
            var action = (Func<IReadOnlyList<Creature>,Task>)AccessTools.Field(typeof(MoveState), "_onPerform").GetValue(move)!;
            await action([self]);
            Check("Bonus leaves normal intent in place", ppy.NextMove == normal ? 1 : 0, 1);
        }
        await ClearTestBuffs(self);
        await PowerCmd.Apply<IntangiblePower>(context,self,5,self,null);
        var heavy = ppy.MoveStateMachine!.States["RANK_HEAVY"];
        var perform = (Func<IReadOnlyList<Creature>,Task>)AccessTools.Field(typeof(MoveState),"_onPerform").GetValue(heavy)!;
        int hp = self.CurrentHp;
        await perform([self]);
        Check("Intangible absorbs the heavy hit before removal", hp-self.CurrentHp <= 1 ? 1 : 0, 1);
        Check("Heavy removes exactly two layers", self.GetPowerAmount<IntangiblePower>(),3);
        await PowerCmd.Remove<IntangiblePower>(self);
        int artifact = boss.GetPowerAmount<ArtifactPower>(), strength = boss.GetPowerAmount<StrengthPower>();
        await Extra(0,"BOOST");
        Check("Bonus Artifact with Kick",boss.GetPowerAmount<ArtifactPower>()-artifact,activeKick ? 10 : 5);
        Check("Bonus Strength with Kick",boss.GetPowerAmount<StrengthPower>()-strength,activeKick ? 10 : 5);
        await Extra(1,"STREAM");
        int chains = self.GetPowerAmount<ChainsOfBindingPower>();
        await Extra(2,"CHAINS");
        Check("One layer of the Queen's chains", self.GetPowerAmount<ChainsOfBindingPower>()-chains,1);
        // This is a live hand. A silent pile change leaves the old holders in
        // the scene, so later draws try to display the same cards twice.
        if (pc.Hand.Cards.Count>0)
        {
            ReportLine("QA discard before curses " + string.Join(",",pc.Hand.Cards.Select(c=>c.Id.Entry)));
            await CardPileCmd.Add(pc.Hand.Cards.ToArray(),PileType.Discard);
            Check("Test discard releases every hand holder",NCombatRoom.Instance!.Ui.Hand.ActiveHolders.Count,0);
        }
        int Count(PileType pile, CardType type) => pile.GetPile(player).Cards.Count(c=>c.Type==type);
        int draw=Count(PileType.Draw,CardType.Curse), discard=Count(PileType.Discard,CardType.Curse);
        await Extra(3,"CURSES");
        Check("Hand gets one curse",Count(PileType.Hand,CardType.Curse),1);
        Check("Draw gets one curse",Count(PileType.Draw,CardType.Curse)-draw,1);
        Check("Discard gets one curse",Count(PileType.Discard,CardType.Curse)-discard,1);
        int statuses=Count(PileType.Draw,CardType.Status);
        await Extra(4,"STATUS");
        Check("All five statuses enter draw",Count(PileType.Draw,CardType.Status)-statuses,5);
    }
}
