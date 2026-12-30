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

            if (suite == "light-spinner-r3-bancho")
            {
                await Fight();
                await CheckSpinnerPause();
                return;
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
                Yes("Loved kick is passive", AccessTools.Property(typeof(BanchoKick), "CanActivate") == null);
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
                Yes("HR adds 3 through 6 Strength", str is >= 3 and <= 6);
                await PowerCmd.Apply<StrengthPower>(_context, Enemy, 2, Enemy, null);
                Check("HR matches positive Strength", Owner.GetPowerAmount<StrengthPower>(), str + 2);
                await PowerCmd.ModifyAmount(_context, Enemy.GetPower<StrengthPower>()!, -1, Enemy, null);
                await PowerCmd.Apply<VigorPower>(_context, Enemy, 3, Enemy, null);
                Check("No loss or Vigor mirror", Owner.GetPowerAmount<StrengthPower>(), str + 2);
                await PowerCmd.Apply<StrengthPower>(_context, Owner, 1, Owner, null);
                Check("No recursion", Owner.GetPowerAmount<StrengthPower>(), str + 3);
                return;
            }

            if (suite == "light-rewind-r3-bancho")
            {
                await Fight();
                await CreatureCmd.SetMaxHp(Owner, 2000);
                await CreatureCmd.Heal(Owner, 2000);
                await EmptyHand();
                var echo = await Play<MegaCrit.Sts2.Core.Models.Cards.EchoForm>();
                Check("Echo applied on first bar", Owner.GetPowerAmount<EchoFormPower>(), 1);
                await AdvanceBalance();
                await CreatureCmd.Damage(_context, new[] { Enemy }, 5000, ValueProp.Unblockable | ValueProp.Unpowered, Owner, null, null);
                await AdvanceBalance();
                await EmptyHand();
                int Progress() => Enemy.GetPower<PpyRewindPower>()!.DisplayAmount;
                async Task Reach(int n)
                {
                    for (int i = 0; Progress() != n && i < 5; i++) await Play<DefendPippi>();
                    Check("Reached tape position " + n, Progress(), n);
                }
                var recipient = await Add<DefendPippi>(PileType.Discard);
                recipient.BaseReplayCount = 2;
                var clover = await Play<HarumachiClover>(true);
                Check("First Clover replayed by Echo", Plays(clover), 2);
                Check("Clover adds both replays", recipient.BaseReplayCount, 4);
                await Reach(0);
                Check("Both death timers removed", Owner.Powers.Count(p => p is HarumachiCloverPower), 0);
                Check("Only Clover replays removed", recipient.BaseReplayCount, 2);
                Yes("Return upgraded original Clover", clover.IsUpgraded && clover.Pile?.Type == PileType.Hand);
                Check("Keep older Echo", Owner.GetPowerAmount<EchoFormPower>(), 1);
                await Reach(4);
                await Play<DefendPippi>();
                Yes("Previous bar Power returned", echo.Pile?.Type == PileType.Hand);
                Check("Previous bar Echo removed", Owner.GetPowerAmount<EchoFormPower>(), 0);
                await EmptyHand();
                await PowerCmd.Apply<StrengthPower>(_context, Owner, 7, Owner, null);
                int baseline = Owner.GetPowerAmount<StrengthPower>();
                await Reach(4);
                var inflame = await Play<MegaCrit.Sts2.Core.Models.Cards.Inflame>(true, 1);
                Check("Fifth and sixth plays both resolve", Plays(inflame), 2);
                Check("Sixth counts toward next cycle", Progress(), 1);
                Yes("Fifth play returned exactly once", State.Hand.Cards.Count(c => c == inflame) == 1);
                Check("Independent Strength survives", Owner.GetPowerAmount<StrengthPower>(), baseline);
                await Reach(0);
                Check("Empty history creates no copies", State.Hand.Cards.Count(c => c == inflame), 1);
                await EmptyHand();
                var fightType = typeof(Ppy).Assembly.GetType("Pippi.PippiCode.Character.PippiFight")!;
                var fight = AccessTools.Method(fightType, "For").Invoke(null, [Owner]);
                int Pending() => ((List<CardModel>)AccessTools.Field(fightType, "_perfectRewards").GetValue(fight)!).Count;
                var perfect = await Play<PerfectMod>(true);
                Check("One pending Perfect reward", Pending(), 1);
                await Reach(0);
                Check("Pending reward rewound", Pending(), 0);
                await Play(perfect);
                Check("Returned Perfect may be played again", Pending(), 1);
                await Reach(0);
                SetReviewedCombo(800);
                var wallet = typeof(Ppy).Assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
                int Contracts() => (int)AccessTools.Method(wallet, "BlueZenithCount").Invoke(null, [player])!;
                var zenith = await Play<BlueZenith>();
                Check("New contract", Contracts(), 1);
                await Reach(0);
                Check("No pending contract after Rewind", Contracts(), 0);
                await Play(zenith);
                Check("Original contract may be played again", Contracts(), 1);
                await Play<BlueZenith>();
                await Reach(0);
                Check("Older contract survives duplicate card", Contracts(), 1);
                return;
            }

            if (suite == "light-stats-r3-bancho")
            {
                int cards = player.Deck.Cards.Count;
                await RelicCmd.Obtain<BanchoStats>(player);
                Check("Stats preserves deck", player.Deck.Cards.Count, cards);
                void Record(int bpm, int combo) => AccessTools.Method(typeof(BanchoStats), "Record")
                    .Invoke(null, [player, bpm, combo]);
                Check("First act sampling", run.CurrentActIndex, 0);
                Record(438, 320);
                Record(254, 640);
                await Fight();
                Check("Opening BPM highest", Bpm, 438);
                Check("Opening Combo highest", ComboAmount, 640);
                await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, -100, Owner, null);
                SetReviewedCombo(275);
                for (int i = 1; i <= 3; i++)
                {
                    await Boss("Rise", (object)new[] { Owner });
                    Check("No extra phase BPM " + i, Bpm, 338);
                    Check("No extra phase Combo " + i, ComboAmount, 275);
                }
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
                Yes("English Map discard",text.Contains("discard pile"));
                await Fight();
                Yes("No free copy",!State.Hand.Cards.OfType<FuriosoMelodia>().Any(c=>c.DeckVersion==null));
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
                for (int i = 0; i < 7; i++)
                    await CardPileCmd.Add(run.CreateCard<HitSound>(player), PileType.Deck);
                await RelicCmd.Obtain<BanchoStart>(player);
                await RelicCmd.Obtain<BanchoMap>(player);
                var map = player.GetRelic<BanchoMap>()!;
                Yes("Chinese Map description", map.DynamicDescription.GetFormattedText().Contains("弃牌堆"));
                await Fight();
                Check("Start brings in all Powers", State.Hand.Cards.Count(c => c is HitSound), 7);
                Yes("Galaxy Collapse also joins the other Powers", State.Hand.Cards.Any(c => c is GalaxyCollapse));
                Check("Opening draw uses enlarged cap", State.Hand.Cards.Count, 13);
                foreach (var held in State.Hand.Cards.ToArray()) await CardPileCmd.Add(held, PileType.Draw);
                Yes("No target", !map.CanActivate);
                var first = await Add<YomiYori>(PileType.Discard, true);
                var other = await Add<FuriosoMelodia>(PileType.Discard);
                await Add<DefendPippi>(PileType.Discard);
                Yes("Map usable", map.CanActivate);
                choices.CancelNext = true;
                await Use(map);
                Yes("Cancel keeps charge", map.CanActivate && first.Pile?.Type == PileType.Discard);
                choices.Preferred = first;
                await Use(map);
                Check("Only two Beatmaps", choices.LastPool, 2);
                Yes("Return same upgraded chart", first.IsUpgraded && first.Pile?.Type == PileType.Hand);
                Yes("Second activation blocked", !map.CanActivate && other.Pile?.Type == PileType.Discard);
                await AdvanceBalance();
                await Add<YomiYori>(PileType.Discard);
                Yes("Map refreshes next turn", map.CanActivate);
                Yes("Original still in deck", player.Deck.Cards.Contains(template));
                return;
            }

            await RelicCmd.Obtain<BanchoDt>(player);
            await RelicCmd.Obtain<BanchoKick>(player);
            await RelicCmd.Obtain<BanchoRoll>(player);
            await Fight();
            await CreatureCmd.SetMaxHp(Owner, 2000);
            await CreatureCmd.Heal(Owner, 2000);
            Check("DT no bonus energy", State.Energy, 3);
            await EmptyHand();
            var intro = await Play<DefendPippi>();
            Check("No replay at the opening", Plays(intro), 1);
            // Resolve the real defeat to expire Reading before entering the next bar.
            await AdvanceBalance();
            await CreatureCmd.Damage(_context, new[] { Enemy }, 5000, ValueProp.Unblockable | ValueProp.Unpowered, Owner, null, null);
            await AdvanceBalance();
            Yes("Fresh phase without Reading", Enemy.HasPower<PpyRewindPower>() && !Enemy.HasPower<PpyReadingPower>());
            await EmptyHand();
            await PlayerCmd.SetEnergy(3, player);
            SetReviewedCombo(100);
            // Keep the payment check independent of the initial Weak.
            await PowerCmd.Remove<WeakPower>(Owner);
            var exhaustedSample = await Add<DefendPippi>(PileType.Exhaust);
            var yomi = await Add<YomiYori>();
            int before = Enemy.CurrentHp;
            await ManualBalance(yomi);
            Check("First card 2 resolutions", Plays(yomi), 2);
            Check("Four hits of 28", before - Enemy.CurrentHp, 112);
            Check("Energy paid once", State.Energy, 1);
            Check("Combo paid once", ComboAmount, 30);
            Yes("Discard after both plays", yomi.Pile?.Type == PileType.Discard);
            await EmptyHand();
            async Task<CardModel> Top<T>() where T : CardModel
            {
                var added = await Add<T>(PileType.Discard);
                await CardPileCmd.Add(added, PileType.Draw, CardPilePosition.Top);
                return added;
            }
            Yes("Kick leaves exhausted cards alone", exhaustedSample.Pile?.Type == PileType.Exhaust);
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
            Yes("Roll ready next turn", roll.CanActivate);
            await EmptyHand();
            await Top<DefendPippi>();
            await Top<DefendPippi>();
            var nextCurse = await Top<MegaCrit.Sts2.Core.Models.Cards.AscendersBane>();
            await CardPileCmd.Draw(_context, 1, player, false);
            Yes("Kick resets for a Curse", nextCurse.Pile == null && State.Hand.Cards.Count == 2);
            await AdvanceBalance();
            await EmptyHand();
            await CreatureCmd.Damage(_context, new[] { Enemy }, 5000, ValueProp.Unblockable | ValueProp.Unpowered, Owner, null, null);
            await AdvanceBalance();
            Yes("Real third phase", Enemy.HasPower<PpySpinnerPower>() && !Enemy.HasPower<PpyRewindPower>());
            await EmptyHand();
            var power = await Play<DefendPippi>();
            Check("First card after next rise replayed", Plays(power), 2);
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
