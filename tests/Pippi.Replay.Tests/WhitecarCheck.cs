using System.Diagnostics;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Dread.Dominions;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private static Type ModType(string name) => typeof(Ppy).Assembly.GetType("Pippi.PippiCode." + name, true)!;
    private static void SetChallenges(RunState run, int mask, bool hr = false)
    {
        object flags = AccessTools.Field(ModType("Difficulty.PippiChallengeModes"), "saved").GetValue(null)!;
        flags.GetType().GetProperty("Item")!.SetValue(flags, mask, [run]);
        object saved = AccessTools.Field(ModType("Difficulty.HardRockLobby"), "saved").GetValue(null)!;
        saved.GetType().GetProperty("Item")!.SetValue(saved, hr, [run]);
    }

    private static async Task VerifyWhitecar(Player player, string suite)
    {
        var run = (RunState)player.RunState;
        var ctx = new ThrowingPlayerChoiceContext();
        SetChallenges(run, 64, suite == "gunner");
        if (suite == "catalog") { CheckMoveCatalog(run); return; }
        if (suite.StartsWith("dom-"))
        {
            var d = ModelDb.All.OfType<DominionModel>().Single(m => m.GetType().Name == suite[4..] + "Dominion");
            run.SetDominion(d);
            ReportLine(run.Dominion!.Description.GetFormattedText());
        }
        else run.SetDominion(ModelDb.Dominion<CeremonialBeastDominion>());
        EncounterModel enc = suite switch
        {
            "hourglass" => ModelDb.Encounter<AeonglassBoss>(),
            "subject" => ModelDb.Encounter<TestSubjectBoss>(),
            "kickoff" => ModelDb.Encounter<ByrdonisElite>(),
            "gunner" => ModelDb.Encounter<TurretOperatorWeak>(),
            "echo" => ModelDb.Encounter<TheObscuraNormal>(),
            "thief" => ModelDb.Encounter<ThievingHopperWeak>(),
            "worm" => ModelDb.Encounter<FuzzyWurmCrawlerWeak>(),
            "construct" => ModelDb.Encounter<ConstructMenagerieNormal>(),
            "centipede" => ModelDb.Encounter<DecimillipedeElite>(),
            "slime" => ModelDb.Encounter<SlimesNormal>(),
            "tender" => ModelDb.Encounter<HunterKillerNormal>(),
            "shrink" => ModelDb.Encounter<ShrinkerBeetleWeak>(),
            _ => ModelDb.Encounter<BowlbugsWeak>()
        };
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Instant;
        if (suite == "dom-KnowledgeDemon")
        {
            // Exercise both choices directly in one combat without opening the selector.
            run.SetDominion(ModelDb.Dominion<CeremonialBeastDominion>());
        }
        await RunManager.Instance.EnterRoomDebug(enc.RoomType, MapPointType.Monster, enc.ToMutable(), false);
        await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "whitecar opening");
        var pc = player.PlayerCombatState!;
        var self = player.Creature;
        var combat = (CombatState)self.CombatState!;
        var enemies = combat.Enemies;
        Creature Find<T>() => enemies.First(c => c.Monster is T);
        int Count<T>() => pc.AllCards.OfType<T>().Count();
        async Task Move(Creature enemy, string id)
        {
            var state = enemy.Monster!.MoveStateMachine!.States.Values.OfType<MoveState>().Single(s => s.Id == id);
            var perform = (Func<IReadOnlyList<Creature>, Task>)AccessTools.Field(typeof(MoveState), "_onPerform").GetValue(state)!;
            await perform([self]);
        }
        async Task End()
        {
            int turn = pc.TurnNumber;
            CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
            await WaitFor(() => pc.TurnNumber > turn && pc.Phase == PlayerTurnPhase.Play, "next turn");
        }
        await CreatureCmd.SetMaxHp(self, 5000);
        await CreatureCmd.Heal(self, 5000);
        int startDex = self.GetPowerAmount<DexterityPower>();
        ReportLine($"Initial Dexterity {startDex}");
        switch (suite)
        {
            case "dom-CeremonialBeast":
                Check("ritual", enemies[0].GetPowerAmount<RitualPower>(), 3); break;
            case "dom-Kin":
                Check("weak", self.GetPowerAmount<WeakPower>(), 3);
                Check("vulnerable", self.GetPowerAmount<VulnerablePower>(), 3);
                Check("frail", self.GetPowerAmount<FrailPower>(), 3); break;
            case "dom-Vantom": Check("slippery", enemies[0].GetPowerAmount<SlipperyPower>(), 2); break;
            case "dom-KaiserCrab": Check("plating", enemies[0].GetPowerAmount<PlatingPower>(), 12); break;
            case "dom-TestSubject": Check("strength", Find<BowlbugRock>().GetPowerAmount<StrengthPower>(), 16); break;
            case "dom-WaterfallGiant": Check("explosion", enemies[0].GetPowerAmount<ExplosivePower>(), 6); break;
            case "dom-SoulFysh": Check("beckons", Count<Beckon>(), 2); break;
            case "dom-Aeonglass": Check("withers", Count<Wither>(), 2); break;
            case "dom-Insatiable":
                Check("sand opening", self.GetPower<InsatiableDominionPower>()!.DisplayAmount, 5);
                await End();
                Check("sand next", self.GetPower<InsatiableDominionPower>()!.DisplayAmount, 8); break;
            case "dom-Queen":
                await End();
                Check("chains", self.GetPowerAmount<ChainsOfBindingPower>(), 2);
                Check("weak", self.GetPowerAmount<WeakPower>(), 3);
                Check("vulnerable", self.GetPowerAmount<VulnerablePower>(), 3);
                Check("frail", self.GetPowerAmount<FrailPower>(), 3); break;
            case "dom-LagavulinMatriarch":
                await End();
                Check("first siphon", self.GetPowerAmount<StrengthPower>(), -1);
                await End();
                Check("second siphon", self.GetPowerAmount<DexterityPower>() - startDex, -2);
                Check("second Strength loss", self.GetPowerAmount<StrengthPower>(), -2);
                Check("siphon expires", self.HasPower<LagavulinMatriarchDominionPower>() ? 1 : 0, 0); break;
            case "dom-KnowledgeDemon":
                run.SetDominion(ModelDb.Dominion<KnowledgeDemonDominion>());
                combat.SetDominion(run.Dominion);
                var card = pc.Hand.Cards.First(c => c.EnergyCost.GetWithModifiers(CostModifiers.All) == 1);
                await combat.CreateCard<Sloth>(player).OnChosen();
                Check("sloth cost", card.EnergyCost.GetWithModifiers(CostModifiers.All), 2);
                await combat.CreateCard<Amnesia>(player).OnChosen();
                Check("draw one becomes zero", (await CardPileCmd.Draw(ctx, 1, player)).Count(), 0);
                Check("draw three becomes two", (await CardPileCmd.Draw(ctx, 3, player)).Count(), 2);
                await End();
                Check("amnesia persists", self.HasPower<AmnesiaPower>() ? 1 : 0, 1);
                Check("amnesia energy", pc.Energy, 3);
                Check("amnesia next hand", pc.Hand.Cards.Count, 4);
                run.SetDominion(null);
                combat.SetDominion(null);
                Check("original boss text", ModelDb.Card<Sloth>().Description.LocTable == "cards" ? 1 : 0, 1);
                break;
            case "hourglass":
                var glass = Find<Aeonglass>();
                Check("four-card clock", glass.GetPower<WitheringPresencePower>()!.DisplayAmount, 4);
                await PlayerCmd.SetEnergy(20, player);
                for (int i = 0; i < 4; i++) await PlayTestCard(player, combat.CreateCard<StrikeIronclad>(player), glass);
                Check("four cards make one Wither", Count<Wither>(), 1);
                Check("clock resets to four", glass.GetPower<WitheringPresencePower>()!.DisplayAmount, 4);
                Check("base Wither gains two", pc.AllCards.OfType<Wither>().Single().DynamicVars.Damage.IntValue, 5);
                await Move(glass, "INCREASING_INTENSITY_MOVE");
                Check("upgraded Withers gain two once", pc.AllCards.OfType<Wither>().All(c => c.DynamicVars.Damage.IntValue == 8) ? 1 : 0, 1);
                break;
            case "subject":
                var subject = Find<TestSubject>();
                Check("first Enrage", subject.GetPowerAmount<EnragePower>(), 5);
                await CreatureCmd.Kill(subject);
                await End();
                Check("second Ritual", subject.GetPowerAmount<RitualPower>(), 2);
                await CreatureCmd.Kill(subject);
                await End();
                Check("third Painful Stabs", subject.HasPower<PainfulStabsPower>() ? 1 : 0, 1);
                int burns = Count<Burn>();
                await Move(subject, "BURNING_GROWL_MOVE");
                Check("extra Burn", Count<Burn>() - burns, 6);
                break;
            case "kickoff":
                Check("territorial", Find<Byrdonis>().GetPowerAmount<TerritorialPower>(), 2); break;
            case "worm":
                var worm = enemies[0];
                var states = worm.Monster!.MoveStateMachine!.States;
                var inhale = (MoveState)states["INHALE"];
                var acid = (MoveState)states["ACID_GOOP"];
                var intent = acid.Intents.OfType<AttackIntent>().Single();
                var projected = (AttackIntent)AccessTools.Method(ModType("Difficulty.TempoForecast"), "Next")
                    .Invoke(null, [worm, inhale, acid, intent])!;
                Check("extra attack previews the first inhale", (int)(projected.DamageCalc!() - intent.DamageCalc!()), 14);
                await Move(worm, "INHALE");
                Check("inhale", worm.GetPowerAmount<StrengthPower>(), 14);
                var adapters = (System.Collections.IDictionary)AccessTools.Field(ModType("Difficulty.PippiTempoCombat"), "Adapters").GetValue(null)!;
                var adapter = (Delegate)adapters[typeof(FuzzyWurmCrawler)]!;
                foreach (int mode in new[] { 2, 4 })
                {
                    SetChallenges(run, 64 | mode);
                    var extra = adapter.DynamicInvoke(worm.Monster, inhale, inhale)!;
                    var perform = (Func<IReadOnlyList<Creature>, Task>)extra.GetType().GetProperty("Perform")!.GetValue(extra)!;
                    int old = worm.GetPowerAmount<StrengthPower>();
                    await perform([self]);
                    Check("DT/NC extra inhale", worm.GetPowerAmount<StrengthPower>() - old, 14);
                }
                break;
            case "construct":
                foreach (var c in enemies.Where(e => e.Monster is CubexConstruct or PunchConstruct))
                    Check("construct artifact", c.GetPowerAmount<ArtifactPower>(), 3);
                break;
            case "gunner":
                var gunner = Find<TurretOperator>();
                Check("Act I HR waits until round two", gunner.GetPowerAmount<StrengthPower>(), 0);
                // Ceremonial Beast can also grant Ritual. Each separate positive
                // Strength gain (Ritual, Reload, HR) gets the gunner bonus once.
                int ritual = gunner.GetPowerAmount<RitualPower>();
                int ritualGain = ritual > 0 ? ritual + 1 : 0;
                int ownMove = gunner.Monster!.NextMove.Id == "RELOAD_MOVE" ? 2 : 0;
                await End();
                int afterTurn = gunner.GetPowerAmount<StrengthPower>();
                Check("HR plus separate Ritual and Reload grants", afterTurn, 3 + ritualGain + ownMove);
                await PowerCmd.Apply<StrengthPower>(ctx, gunner, 5, self, null);
                int afterGrant = gunner.GetPowerAmount<StrengthPower>();
                Check("external grant", afterGrant - afterTurn, 6);
                await PowerCmd.Apply<StrengthPower>(ctx, gunner, -1, self, null);
                Check("no increase on loss", gunner.GetPowerAmount<StrengthPower>() - afterGrant, -1);
                break;
            case "centipede":
                foreach (var e in enemies) Check("reattach", e.GetPowerAmount<ReattachPower>(), (int)Math.Ceiling(e.MaxHp * .8m));
                break;
            case "echo":
                await Move(enemies[0], "ILLUSION_MOVE");
                Check("two illusions", enemies.Count(c => c.Monster is Parafright), 2);
                Check("independent positions", enemies.Select(c => c.GetCreatureNode()!.GlobalPosition).Distinct().Count(), 3);
                break;
            case "thief":
                await Move(enemies[0], "THIEVERY_MOVE");
                Check("two stolen cards", enemies[0].Powers.OfType<SwipePower>().Select(p => p.StolenCard).Distinct().Count(), 2);
                await Move(enemies[0], "FLUTTER_MOVE");
                var flight = enemies[0].GetPower<FlutterPower>()!;
                Check("flight multiplier", (int)(100 * flight.ModifyDamageMultiplicative(enemies[0], 100, ValueProp.Move, self, pc.Hand.Cards.First(), null)), 25);
                break;
            case "shrink":
                await Move(enemies[0], "SHRINKER_MOVE");
                Check("shrink", self.GetPower<ShrinkPower>()!.DynamicVars["DamageDecrease"].IntValue, 45); break;
            case "slime":
                var slime = enemies.First(e => e.Monster is TwigSlimeM or LeafSlimeM);
                await Move(slime, slime.Monster is TwigSlimeM ? "STICKY_SHOT_MOVE" : "STICKY_SHOT");
                Check("extra slime", Count<Slimed>(), slime.Monster is TwigSlimeM ? 2 : 3);
                Check("one on top", pc.DrawPile.Cards.First() is Slimed ? 1 : 0, 1); break;
            case "tender":
                await PowerCmd.Apply<TenderPower>(ctx, self, 1, enemies[0], null);
                await PowerCmd.Apply<ArtifactPower>(ctx, self, 1, self, null);
                await PlayTestCard(player, combat.CreateCard<StrikeIronclad>(player), enemies[0]);
                Check("blocked Strength loss", self.GetPowerAmount<StrengthPower>(), 0);
                Check("unblocked Dexterity loss", self.GetPowerAmount<DexterityPower>() - startDex, -2);
                await End();
                Check("no phantom Strength", self.GetPowerAmount<StrengthPower>(), 0);
                Check("Dexterity returned", self.GetPowerAmount<DexterityPower>(), startDex); break;
            case "rhythm": await CheckRhythm(player, combat); break;
            case "fast": case "slow": await TimeCards(player, combat, suite == "fast"); break;
            default: throw new ArgumentException(suite);
        }
    }

    private static async Task PlayTestCard(Player player, CardModel card, Creature? target)
    {
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        var action = new PlayCardAction(card, target);
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
        await WaitFor(() => action.State.ToString() is "Finished" or "Canceled", "card finished");
        if (action.State.ToString() != "Finished") throw new InvalidOperationException("canceled " + card.Id);
    }

    private static async Task TimeCards(Player player, CombatState combat, bool fast)
    {
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null, fast);
        var target = combat.Enemies[0];
        await CreatureCmd.SetMaxHp(target, 10000);
        await CreatureCmd.Heal(target, 10000);
        await PlayerCmd.SetEnergy(99, player);
        Engine.TimeScale = 1;
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        var ctx = new ThrowingPlayerChoiceContext();
        foreach (var name in new[] { "StrikePippi", "DefendPippi", "Ooparts", "Ooparts", "StrikePippi" })
        {
            var card = combat.CreateCard(ModelDb.All.OfType<CardModel>().First(c => c.GetType().Name == name), player);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
            var action = new PlayCardAction(card, card.TargetType == TargetType.AnyEnemy ? target : null);
            var sw = Stopwatch.StartNew();
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(() => action.State.ToString() is "Finished" or "Canceled", "timed play");
            ReportLine($"TIME {name} {sw.Elapsed.TotalSeconds:F3}s {action.State}");
            Check("finished", action.State.ToString() == "Finished" ? 1 : 0, 1);
        }
        Check("second OOPART stays at seven", target.GetPowerAmount<OopartPower>(), 7);
        await PowerCmd.Remove<OopartPower>(target);
        Check("cleanse", target.GetPowerAmount<OopartPower>(), 0);
        var cards = Enumerable.Range(0, 20).Select(_ => combat.CreateCard<StrikePippi>(player)).ToArray();
        await CardPileCmd.Add(cards, PileType.Draw, CardPilePosition.Bottom, null, skipVisuals: true);
        var clock = Stopwatch.StartNew();
        foreach (var c in cards)
        {
            await CardCmd.AutoPlay(ctx, c, target);
            if (c == cards[0] || c == cards[4]) ReportLine($"AUTO elapsed {clock.Elapsed.TotalSeconds:F3} fast={ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.GetValue(null)} pile={c.Pile?.Type}");
        }
        Check("20 autoplay discards", cards.Count(c => c.Pile?.Type == PileType.Discard), 20);
        ReportLine($"TIME 20 autoplay {clock.Elapsed.TotalSeconds:F3}s");
    }

    private static async Task CheckRhythm(Player player, CombatState combat)
    {
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null, true);
        foreach (var e in combat.Enemies)
        {
            await CreatureCmd.SetMaxHp(e, 100000);
            await CreatureCmd.Heal(e, 100000);
        }
        var pc = player.PlayerCombatState!;
        await PlayerCmd.SetEnergy(99, player);
        await CardPileCmd.RemoveFromCombat(pc.AllCards.ToArray(), skipVisuals: true);
        Engine.TimeScale = 1;
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        async Task Timed(CardModel card, Creature? target, string label)
        {
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
            var sw = Stopwatch.StartNew();
            var action = new PlayCardAction(card, target);
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(() => action.State.ToString() is "Finished" or "Canceled", label);
            ReportLine($"TIME {label} {sw.Elapsed.TotalSeconds:F3}s {action.State}");
            Check(label, action.State.ToString() == "Finished" ? 1 : 0, 1);
        }
        foreach (int hits in new[] { 2, 3, 6, 12, 18 })
        {
            var stream = combat.CreateCard<Pippi.PippiCode.Cards.Stream>(player);
            stream.DynamicVars["Hits"].BaseValue = hits;
            var target = combat.Enemies[0];
            await Timed(stream, target, "stream-" + hits);
        }
        await CardPileCmd.RemoveFromCombat(pc.AllCards.ToArray(), skipVisuals: true);
        var children = Enumerable.Range(0, 20).Select(_ => combat.CreateCard<StrikePippi>(player)).ToArray();
        await CardPileCmd.Add(children, PileType.Draw, CardPilePosition.Bottom, null, skipVisuals: true);
        await Timed(combat.CreateCard<AutoMod>(player), null, "Auto with 20 Strikes");
        Check("Auto resolved the full chain", children.Count(c => c.Pile?.Type == PileType.Discard), 20);
    }

    private static void CheckMoveCatalog(RunState run)
    {
        var encounters = ModelDb.AllEncounters.Where(e => e.GetType().Assembly == typeof(MonsterModel).Assembly).ToArray();
        var checkedTypes = new HashSet<Type>();
        int total = 0, changed = 0;
        var native = new Dictionary<(Type, string), int>();
        foreach (var encounter in encounters)
            foreach (var canonical in encounter.AllPossibleMonsters)
            {
                if (!checkedTypes.Add(canonical.GetType())) continue;
                ReportLine("MODEL " + canonical.GetType().Name);
                foreach (bool wc in new[] { false, true })
                {
                    SetChallenges(run, wc ? 64 : 0);
                    var state = new CombatState(encounter.ToMutable(), run);
                    state.AddPlayer(Player.CreateForNewRun<MegaCrit.Sts2.Core.Models.Characters.Ironclad>(UnlockState.all, 1));
                    var monster = canonical.ToMutable();
                    state.AddCreature(state.CreateCreature(monster, CombatSide.Enemy, null));
                    monster.SetUpForCombat();
                    foreach (var move in monster.MoveStateMachine!.States.Values.OfType<MoveState>())
                    {
                        foreach (var attack in move.Intents.OfType<AttackIntent>())
                        {
                            ReportLine($"MOVE {wc} {canonical.GetType().Name} {move.Id} {attack.Repeats}");
                            var key = (canonical.GetType(), move.Id);
                            if (!wc) native[key] = attack.Repeats;
                            else if (native[key] != attack.Repeats) changed++;
                            total++;
                        }
                    }
                }
            }
        ReportLine($"CATALOG {encounters.Length} encounters, {checkedTypes.Count} species, {total} attack intents");
        ReportLine($"CHANGED {changed} multi-hit moves");
        Check("both native and Whitecar move sets were exercised", changed >= 30 ? 1 : 0, 1);
        Check("covered native catalog", checkedTypes.Count >= 90 ? 1 : 0, 1);
    }
}
