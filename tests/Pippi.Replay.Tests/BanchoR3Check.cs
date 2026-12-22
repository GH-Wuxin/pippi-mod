using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private static async Task VerifyBanchoR3(Player player, string suite)
    {
        var choices = new Choices { Count = 99 };
        using var scope = RunManager.Instance.CardSelectorStack.UseSelector(player, choices);
        await new CombatCheck(player, choices).BanchoR3(suite);
    }

    private sealed partial class CombatCheck
    {
        internal async Task BanchoR3(string suite)
        {
            var run = (RunState)player.RunState;
            void Yes(string label, bool value) => Check(label, value ? 1 : 0, 1);
            bool Offer<T>() where T : BanchoGift =>
                (bool)AccessTools.Method(typeof(T), "CanOffer").Invoke(ModelDb.Relic<T>(), [player])!;
            async Task Fight()
            {
                await RunManager.Instance.EnterRoomDebug(RoomType.Boss, MapPointType.Boss,
                    ModelDb.Encounter<PpyEncounter>().ToMutable(), false);
                await WaitFor(() => player.Creature.CombatState?.Encounter is PpyEncounter &&
                    State.Phase == PlayerTurnPhase.Play, "Bancho R3 play phase");
            }

            async Task Use(RelicModel relic)
            {
                var index = (uint)player.Relics.ToList().IndexOf(relic);
                var request = new LightRelicAction(player, index, (uint)State.TurnNumber).ToNetAction();
                Yes("Active relic command discovered", ActionTypes.TryGetActionType(request.ToId(), out var found) &&
                    found == typeof(NetLightRelicAction));
                var packet = new PacketWriter();
                request.Serialize(packet);
                var reader = new PacketReader();
                reader.Reset(packet.Buffer);
                var decoded = new NetLightRelicAction();
                decoded.Deserialize(reader);
                var action = decoded.ToGameAction(player);
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
                await WaitFor(() => action.CompletionTask.IsCompleted, "active relic " + relic.Id);
                if (action.Exception != null) throw action.Exception;
            }

            async Task Boss(string move, params object[] args) =>
                await (Task)AccessTools.Method(typeof(Ppy), move).Invoke(Combat.Enemies[0].Monster, args)!;
            async Task Strike(decimal damage, int count = 1) =>
                await Boss("Attack", new[] { Owner }, damage, count, false, null!);

            if (suite == "normal-r3-bancho")
            {
                int max = Owner.MaxHp;
                await RelicCmd.Obtain<BanchoAbort>(player);
                Check("Normal abort old max hp", Owner.MaxHp, max + 150);
                await RelicCmd.Obtain<BanchoDt>(player);
                await RelicCmd.Obtain<BanchoStart>(player);
                await RelicCmd.Obtain<BanchoKick>(player);
                await Fight();
                Check("Normal start + DT energy", State.Energy, 17);
                Yes("Normal kick is passive", !player.GetRelic<BanchoKick>()!.CanActivate);
                var attack = await Play<StrikePippi>();
                Check("Normal DT no replay", Plays(attack), 1);
                return;
            }

            if (suite == "light-pair-guard-r3-bancho")
            {
                await RelicCmd.Obtain<BanchoAbort>(player);
                var ally = run.Players.Single(p => p != player);
                await RelicCmd.Obtain<BanchoAbort>(ally);
                await Fight();
                foreach (var seat in run.Players)
                {
                    await CreatureCmd.SetMaxHp(seat.Creature, 200);
                    await CreatureCmd.SetCurrentHp(seat.Creature, 1);
                    await CreatureCmd.LoseBlock(_context, seat.Creature, seat.Creature.Block, null);
                }
                await Strike(60, 2);
                Check("One lethal AoE uses both independent gifts", AbortSpent(player)+AbortSpent(ally), 2);
                Check("Host gets 100 HP and no incoming damage", Owner.CurrentHp, 101);
                Check("Ally gets 100 HP and no incoming damage", ally.Creature.CurrentHp, 101);
                foreach (var seat in run.Players)
                    await CreatureCmd.SetCurrentHp(seat.Creature, 200);
                await Strike(60);
                Yes("Host's gift is no longer guarding later hits", Owner.CurrentHp < 200);
                Yes("Ally's gift is no longer guarding later hits", ally.Creature.CurrentHp < 200);
                return;
            }

            if (suite == "light-endturn-r3-bancho")
            {
                await RelicCmd.Obtain<BanchoAbort>(player);
                await Fight();
                await CreatureCmd.SetCurrentHp(Owner, 1);
                await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                await AdvanceBalance();
                Check("WARMUP via end turn capped healing", Owner.CurrentHp, Owner.MaxHp);
                Check("WARMUP still grants Artifact", Enemy.GetPowerAmount<ArtifactPower>(), 6);
                Check("End turn spent charge", AbortSpent(), 1);
                return;
            }

            if (suite == "light-guard-r3-bancho" || suite == "light-stream-r3-bancho")
            {
                SetChallenges(run, 32);
                Yes("Abort hidden under PF", !Offer<BanchoAbort>());
                SetChallenges(run, 0);
                Yes("Abort offered without PF", Offer<BanchoAbort>());
                int max = Owner.MaxHp;
                await RelicCmd.Obtain<BanchoAbort>(player);
                Check("No pickup max HP", Owner.MaxHp, max);
                await Fight();
                await CreatureCmd.SetMaxHp(Owner, 200);
                await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                Check("Clear four opening Block before fixture", Owner.Block, 0);
                if (suite == "light-stream-r3-bancho")
                {
                    await CreatureCmd.SetCurrentHp(Owner, 40);
                    await CreatureCmd.GainBlock(Owner, 8, ValueProp.Unpowered, null);
                    await Boss("RankStream", (object)new[] { Owner });
                    Check("All eight hits blocked, healed 100", Owner.CurrentHp, 140);
                    Check("Blocked move still applies Vulnerable", Owner.GetPowerAmount<VulnerablePower>(), 6);
                    Check("Prevented hits never consume Block", Owner.Block, 8);
                    await Boss("Rise", (object)new[] { Owner });
                    Check("Next phase did not refresh the owner's charge", AbortSpent(), 1);
                    return;
                }
                await CreatureCmd.SetCurrentHp(Owner, 40);
                await PowerCmd.Apply<IntangiblePower>(_context, Owner, 1, Owner, null);
                await Strike(58);
                Check("Intangible prevents the lethal threat", Owner.CurrentHp, 39);
                Check("Charge not consumed on reduced damage", AbortSpent(), 0);
                await PowerCmd.Remove<IntangiblePower>(Owner);
                await CreatureCmd.SetCurrentHp(Owner, 41);
                await CreatureCmd.GainBlock(Owner, 18, ValueProp.Unpowered, null);
                await Strike(58);
                Check("41 HP and 18 Block vs 58 survives normally", Owner.CurrentHp, 1);
                Check("No charge spent", AbortSpent(), 0);
                await CreatureCmd.SetCurrentHp(Owner, 40);
                await CreatureCmd.GainBlock(Owner, 18, ValueProp.Unpowered, null);
                await Strike(58);
                Check("40 HP and 18 Block vs 58 prevented", Owner.CurrentHp, 140);
                Check("One charge spent", AbortSpent(), 1);
                await Strike(28);
                Check("Later attacks still resolve", Owner.CurrentHp, 130);
                return;
            }

            if (suite == "light-hr-r3-bancho")
            {
                SetChallenges(run, 0);
                Yes("No eligible challenge", !Offer<BanchoFreemod>());
                SetChallenges(run, 3, true);
                Yes("Freemod offered", Offer<BanchoFreemod>());
                await RelicCmd.Obtain<BanchoFreemod>(player);
                Check("Can choose among all active challenges", choices.LastPool, 3);
                var mod = AccessTools.Method(ModType("Act4.BanchoCombat"), "Chosen").Invoke(null, [player]);
                Yes("Selector chose HR, not random", mod!.ToString() == "Hr");
                await RelicCmd.Obtain<BanchoHr>(player);
                await Fight();
                Check("Freemod removes HR bonus HP", Enemy.MaxHp, 300);
                Check("No old HR Strength granted", Enemy.GetPowerAmount<StrengthPower>(), 0);
                int str = Owner.GetPowerAmount<StrengthPower>();
                await PowerCmd.Apply<StrengthPower>(_context, Enemy, 2, Enemy, null);
                Check("HR matches positive Strength", Owner.GetPowerAmount<StrengthPower>(), str + 2);
                await PowerCmd.ModifyAmount(_context, Enemy.GetPower<StrengthPower>()!, -1, Enemy, null);
                await PowerCmd.Apply<VigorPower>(_context, Enemy, 3, Enemy, null);
                Check("No loss or Vigor mirror", Owner.GetPowerAmount<StrengthPower>(), str + 2);
                await PowerCmd.Apply<StrengthPower>(_context, Owner, 1, Owner, null);
                Check("No recursion", Owner.GetPowerAmount<StrengthPower>(), str + 3);
                return;
            }

            if (suite == "light-stats-r3-bancho")
            {
                int cards = player.Deck.Cards.Count;
                await RelicCmd.Obtain<BanchoStats>(player);
                Check("Stats preserves deck", player.Deck.Cards.Count, cards);
                await Fight();
                Check("No BPM on spawn", Bpm, 140);
                Check("No Combo on spawn", ComboAmount, 20);
                await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, 220, Owner, null);
                SetReviewedCombo(800);
                for (int i = 1; i <= 3; i++)
                {
                    await Boss("Rise", (object)new[] { Owner });
                    Check("Phase BPM " + i, Bpm, Math.Min(600, 360 + i * 100));
                    Check("Phase Combo " + i, ComboAmount, 800 + i * 200);
                    Check("FC once " + i, Owner.GetPowerAmount<FullComboPower>(), 1);
                    Check("Dexterity milestone once " + i, Owner.GetPowerAmount<DexterityPower>(), 1);
                }
                Check("Hand Speed at cap", Owner.GetPowerAmount<HandSpeedPower>(), 1);
                return;
            }

            if (suite == "light-map-skill-english-r3-bancho")
            {
                foreach (var chart in player.Deck.Cards.OfType<BeatmapCard>().ToArray())
                    await CardPileCmd.RemoveFromDeck(chart, showPreview:false);
                await CardPileCmd.Add(run.CreateCard<SoundChimera>(player),PileType.Deck);
                Yes("Map hidden with only Power charts and ordinary cards", !Offer<BanchoMap>());
                var skill = run.CreateCard<FuriosoMelodia>(player);
                await CardPileCmd.Add(skill,PileType.Deck);
                Yes("A Skill with Delete qualifies", Offer<BanchoMap>());
                await RelicCmd.Obtain<BanchoMap>(player);
                var text = player.GetRelic<BanchoMap>()!.DynamicDescription.GetFormattedText();
                Yes("English Map restriction",text.Contains("non-Power"));
                await Fight();
                Yes("Only available Skill is copied",State.Hand.Cards.OfType<FuriosoMelodia>().Any(c=>c.DeckVersion==null));
                Yes("Power not copied",!State.Hand.Cards.OfType<SoundChimera>().Any(c=>c.DeckVersion==null));
                return;
            }

            if (suite == "light-map-r3-bancho")
            {
                var galaxy = run.CreateCard<GalaxyCollapse>(player);
                CardCmd.Upgrade(galaxy);
                await CardPileCmd.Add(galaxy,PileType.Deck);
                var template = run.CreateCard<YomiYori>(player);
                CardCmd.Upgrade(template);
                await CardPileCmd.Add(template, PileType.Deck);
                int allowed = player.Deck.Cards.OfType<BeatmapCard>().Count(c=>c.Type is CardType.Attack or CardType.Skill);
                choices.Ordered.Enqueue(galaxy);
                choices.Preferred = template;
                await RelicCmd.Obtain<BanchoStart>(player);
                await RelicCmd.Obtain<BanchoMap>(player);
                var mapText = player.GetRelic<BanchoMap>()!.DynamicDescription.GetFormattedText();
                Yes("Chinese Map description",mapText.Replace("[gold]","").Replace("[/gold]","") ==
                    "从牌组中选择一张非能力谱面牌，每回合抽牌后，将它的复制牌加入手牌");
                await Fight();
                Check("Only Attack and Skill charts in grid",choices.LastPool,allowed);
                Yes("Upgraded Power skipped, Attack selected",choices.Ordered.Count==1 && choices.Preferred==null);
                Check("Start 3 + draw 5 + map 1", State.Hand.Cards.Count, 9);
                Check("No legacy energy", State.Energy, 3);
                var copy = State.Hand.Cards.OfType<YomiYori>().Single(c => c.DeckVersion == null);
                Yes("Copy preserves upgrade", copy.IsUpgraded);
                Check("Normal payment", copy.EnergyCost.GetWithModifiers(CostModifiers.All), 2);
                int requests = choices.Requests;
                await EmptyHand();
                await AdvanceBalance();
                Check("No second selection", choices.Requests, requests);
                Check("Start did not repeat", State.Hand.Cards.Count, 6);
                Yes("Fresh upgraded copy next turn",
                    State.Hand.Cards.OfType<YomiYori>().Any(c => c != copy && c.IsUpgraded && c.DeckVersion == null));
                Yes("Original still in deck", player.Deck.Cards.Contains(template));
                return;
            }

            await RelicCmd.Obtain<BanchoDt>(player);
            await RelicCmd.Obtain<BanchoKick>(player);
            await RelicCmd.Obtain<BanchoRoll>(player);
            await Fight();
            Check("DT no bonus energy", State.Energy, 3);
            await EmptyHand();
            SetReviewedCombo(100);
            // Dread's opening Weak is external to the 24 x 4 payment example.
            await PowerCmd.Remove<WeakPower>(Owner);
            var yomi = await Add<YomiYori>();
            int before = Enemy.CurrentHp;
            await ManualBalance(yomi);
            Check("First card 2 resolutions", Plays(yomi), 2);
            Check("Four hits of 24", before - Enemy.CurrentHp, 96);
            Check("Energy paid once", State.Energy, 1);
            Check("Combo paid once including two +10s", ComboAmount, 20);
            Yes("Exhaust after both plays", yomi.Pile?.Type == PileType.Exhaust);
            var kick = player.GetRelic<BanchoKick>()!;
            await PlayerCmd.SetEnergy(0, player);
            SetReviewedCombo(99);
            Yes("Kick requires Combo", !kick.CanActivate);
            SetReviewedCombo(100);
            Yes("Kick ignores energy", kick.CanActivate);
            choices.Preferred = yomi;
            int earlierPlays = Plays(yomi);
            int deleted=0;
            void WatchDelete(Node node){if(node.Name=="PippiSongDelete")deleted++;}
            var scene=(SceneTree)Engine.GetMainLoop();
            scene.NodeAdded+=WatchDelete;
            try { await Use(kick); } finally { scene.NodeAdded-=WatchDelete; }
            Check("Kick animates its explicit delete once",deleted,1);
            Check("Kick is a new series; Bancho DT already used this turn", Plays(yomi) - earlierPlays, 1);
            Check("Recovered Kick play pays a fresh 100 Combo", ComboAmount, 10);
            Yes("Kick deletes", yomi.Pile == null);
            var spare = await Add<DefendPippi>(PileType.Exhaust);
            Yes("Kick used", !kick.CanActivate);
            var roll = player.GetRelic<BanchoRoll>()!;
            await EmptyHand();
            for (int i = 0; i < 3; i++) await Add<DefendPippi>();
            var old = State.Hand.Cards.ToArray();
            var inventory = ((SceneTree)Engine.GetMainLoop()).Root.FindChildren("*", "", true, false)
                .OfType<NRelicInventory>().First();
            AccessTools.Method(typeof(NRelicInventory), "OnRelicClicked").Invoke(inventory, [roll]);
            await WaitFor(() => !roll.CanActivate && RunManager.Instance.ActionExecutor.CurrentlyRunningAction == null,
                "Roll via the inventory's OnRelicClicked");
            Check("Roll redraw count", State.Hand.Cards.Count, old.Length);
            Yes("Roll discarded original hand", old.All(c => c.Pile?.Type == PileType.Discard));
            Yes("Roll used", !roll.CanActivate);
            await AdvanceBalance();
            Yes("Actives ready next turn", roll.CanActivate && kick.CanActivate);
            choices.Preferred = spare;
            spare.BaseReplayCount = 1;
            await Use(kick);
            Check("Kick first with DT and existing replay", Plays(spare), 3);
            Yes("Delete after all three", spare.Pile == null);
            await AdvanceBalance();
            await EmptyHand();
            var power = await Play<Vibro>();
            Check("First Power replayed", Plays(power), 2);
            var later = await Play<DefendPippi>();
            Check("Later card not replayed", Plays(later), 1);
        }

        private static int AbortSpent(Player owner) => owner.GetRelic<BanchoAbort>() is { } gift &&
            AccessTools.Field(typeof(BanchoAbort), "_spent").GetValue(gift) is true ? 1 : 0;

        private int AbortSpent()
        {
            return AbortSpent(player);
        }
    }
}
