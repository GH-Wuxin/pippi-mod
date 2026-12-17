using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Environment = System.Environment;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifyYuzu(NGame game, string suite, bool light)
    {
        SaveManager.Instance.Progress.MarkFtueAsComplete("shuffle_ftue");
        bool otherCharacter = suite.EndsWith("-other", StringComparison.Ordinal) || suite.EndsWith("-vanilla", StringComparison.Ordinal);
        bool forced = !suite.EndsWith("-pool", StringComparison.Ordinal) && !suite.EndsWith("-vanilla", StringComparison.Ordinal);
        var setting = typeof(Yuzu).Assembly.GetType("Pippi.PippiCode.Settings.PippiAudioSettings")!.GetProperty("PippiAncientsOnly")!;
        setting.SetValue(null, forced);
        var player = otherCharacter ? Player.CreateForNewRun<Ironclad>(UnlockState.all, 1)
            : Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        string seed = Environment.GetEnvironmentVariable("PIPPI_REPLAY_SEED") ?? "YUZU";
        await game.StartNewSingleplayerRun(player, false,
            [ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()], [],
            seed, light ? GameMode.Dread : GameMode.Standard, false, 0, null);
        var run = player.RunState;
        var manager = RunManager.Instance;
        Check("Ancient switch is stored with the run", run.Modifiers.OfType<PippiAncientRules>().Count(), forced ? 1 : 0);
        if (forced)
            Check("The forced route uses all three mod ancients",
                run.Acts[0].Ancient is ManiMari && run.Acts[1].Ancient is Mocha && run.Acts[2].Ancient is Yuzu ? 1 : 0, 1);
        ReportLine("ACT THREE ancient " + run.Acts[2].Ancient.Id);
        if (suite.EndsWith("-vanilla", StringComparison.Ordinal))
        {
            Check("Vanilla party keeps vanilla act-three pool with the switch off", run.Acts[2].Ancient is Yuzu ? 1 : 0, 0);
            return;
        }
        if (run.Acts[2].Ancient is not Yuzu)
        {
            ReportLine("POOL SEED MISS " + seed);
            return;
        }

        await manager.EnterAct(2, doTransition: false);
        if (run.CurrentRoom is not EventRoom { LocalMutableEvent: Yuzu })
            await manager.EnterMapCoord(run.Map.StartingMapPoint.coord);
        if (manager.EventSynchronizer.GetLocalEvent() is not Yuzu yuzu)
            throw new InvalidOperationException("Entered the third act without opening Yuzu's native event.");
        var gifts = yuzu.CurrentOptions.Select(option => option.Relic).ToArray();
        Check("Yuzu displays one option from each of his three pools",
            gifts is [CatcherPlatter or FreshBox or Pitting, Hyperdash or FullPlatter or EmptyPlatter,
                BananaShower or Harvest or FinishLine] ? 1 : 0, 1);
        Check("A native save restores Yuzu as the act-three ancient",
            RunState.FromSerializable(manager.ToSave(null)).Acts[2].Ancient is Yuzu ? 1 : 0, 1);
        Check("Yuzu's map stamp loads", yuzu.MapIcon.GetWidth(), 200);
        Check("Yuzu has all nine relic textures", ModelDb.All.OfType<YuzuRelic>()
            .Count(relic => GD.Load<Texture2D>(relic.PackedIconPath)?.GetWidth() == 94), 9);
        var dialogueSet = yuzu.DialogueSet;
        var repeat = dialogueSet.GetValidDialogues(player.Character.Id, 3, 3,
            !yuzu.AnyCharacterDialogueBlacklist.Contains(player.Character)).ToArray();
        if (!otherCharacter)
        {
            var dialogue = dialogueSet.CharacterDialogues[player.Character.Id.Entry];
            Check("Yuzu has the three confirmed visits", dialogue.Select(visit => visit.Lines.Count).SequenceEqual([1, 3, 2]) ? 1 : 0, 1);
            Check("Yuzu repeats only the Pippi greeting on the fourth visit",
                repeat.Length == 1 && repeat[0] == dialogue[2] ? 1 : 0, 1);
        }
        else
        {
            Check("Yuzu still repeats the shared greeting for another character",
                repeat.Length == 1 && repeat[0] == dialogueSet.AgnosticDialogues[0] ? 1 : 0, 1);
        }

        var tree = (SceneTree)Engine.GetMainLoop();
        await WaitFor(() => tree.Root.FindChild("YuzuRoomCue", true, false) is AudioStreamPlayer
            { Stream.ResourcePath: "res://Pippi/audio/ancients/yuzu_catch.wav" }, "fruit landing sound");
        Check("The terrace wind plays", tree.Root.FindChild("YuzuBreeze", true, false) is AudioStreamPlayer { Playing: true } ? 1 : 0, 1);
        await WaitFor(() => tree.Root.FindChild("YuzuOrange", true, false) is Control fruit
            && fruit.Position.IsEqualApprox(Vector2.Zero), "settled fruit");
        if (Environment.GetEnvironmentVariable("PIPPI_YUZU_SCREENSHOT") is { Length: > 0 } path)
        {
            await WaitFor(() => NEventRoom.Instance?.Layout is NAncientEventLayout layout &&
                layout.IsVisibleInTree() && layout.OptionButtons.Count() == 3, "Yuzu's native option buttons");
            await tree.ToSignal(tree.CreateTimer(3.1), SceneTreeTimer.SignalName.Timeout);
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var picture = tree.Root.GetTexture().GetImage();
            Check("Room screenshot exported", picture.SavePng(path) == Error.Ok ? 1 : 0, 1);
            return;
        }

        var choices = new Choices { Count = 99 };
        using var selector = manager.CardSelectorStack.UseSelector(player, choices);
        var nativeGift = gifts[2] ?? throw new InvalidOperationException("No Yuzu route gift.");
        manager.EventSynchronizer.ChooseLocalOption(2);
        await manager.EventSynchronizer.AwaitPendingOptionTasks();
        Check("The native event grants the chosen Yuzu gift", player.Relics.Count(relic => relic.Id == nativeGift.Id), 1);
        Check("Claiming a gift plays the dash cue", tree.Root.FindChild("YuzuRoomCue", true, false) is AudioStreamPlayer
            { Stream.ResourcePath: "res://Pippi/audio/ancients/yuzu_dash.wav" } ? 1 : 0, 1);
        // Standard-series combat values use Ironclad so Pippi's BPM bonuses have
        // their own coverage in the regular Pippi tests.
        if (!forced || (!light && !otherCharacter))
            return;

        if (light && !otherCharacter)
        {
            await VerifyYuzuLight(player, manager, choices);
            return;
        }

        int originalSize = player.Deck.Cards.Count;
        int originalMaxHp = player.Creature.MaxHp;
        await RelicCmd.Obtain<Pitting>(player);
        Check("Pitting removes the mode's maximum selected cards", originalSize - player.Deck.Cards.Count, light ? 3 : 4);
        Check("Pitting raises max HP", player.Creature.MaxHp - originalMaxHp, light ? 6 : 12);
        var retained = run.CreateCard(ModelDb.Card<Bash>(), player);
        await CardPileCmd.Add(retained, PileType.Deck);
        choices.Preferred = retained;
        await RelicCmd.Obtain<FreshBox>(player);
        Check("Fresh Box grants permanent Retain",
            CardModel.FromSerializable(retained.ToSerializable()).Keywords.Contains(CardKeyword.Retain) ? 1 : 0, 1);
        Check("The chosen deck card keeps Retain when cloned", RoundTripDeckCopy(run, retained).Keywords.Contains(CardKeyword.Retain) ? 1 : 0, 1);
        retained.AddKeyword(CardKeyword.Innate);
        while (player.Deck.Cards.Count < 21)
            await CardPileCmd.Add(run.CreateCard(ModelDb.Card<DefendIronclad>(), player), PileType.Deck);

        foreach (var relic in new RelicModel[] { ModelDb.Relic<CatcherPlatter>(), ModelDb.Relic<Hyperdash>(),
            ModelDb.Relic<FullPlatter>(), ModelDb.Relic<EmptyPlatter>(), ModelDb.Relic<BananaShower>(),
            ModelDb.Relic<Harvest>(), ModelDb.Relic<FinishLine>() })
            if (player.Relics.All(owned => owned.Id != relic.Id))
                await RelicCmd.Obtain(relic.ToMutable(), player);

        var elite = new CombatRoom(ModelDb.Encounter<KnightsElite>().ToMutable(), run);
        var bonus = new RewardsSet(player).EmptyForRoom(elite);
        await bonus.GenerateWithoutOffering();
        var relicRewards = bonus.Rewards.OfType<RelicReward>().ToArray();
        Check("Harvest adds the mode's number of relic rewards", relicRewards.Length, light ? 2 : 1);
        Check("Harvest rolls distinct rare relics", relicRewards.Select(reward => reward.Relic)
            .OfType<RelicModel>().Where(relic => relic.Rarity == RelicRarity.Rare).DistinctBy(relic => relic.Id).Count(),
            light ? 2 : 1);
        Check("Harvest adds the mode's Gold reward", bonus.Rewards.OfType<GoldReward>().Sum(reward => reward.Amount),
            light ? 0 : 100);

        await manager.EnterRoomDebug(RoomType.Boss, MapPointType.Boss, ModelDb.Encounter<TestSubjectBoss>().ToMutable(), false);
        await WaitFor(() => player.PlayerCombatState is { TurnNumber: 1, Phase: PlayerTurnPhase.Play }, "Yuzu first turn");
        var state = player.PlayerCombatState!;
        var hand = state.Hand;
        var creature = player.Creature;
        var context = new BlockingPlayerChoiceContext();
        Check("Finish Line gives Strength", creature.GetPowerAmount<StrengthPower>(), light ? 2 : 4);
        Check("Finish Line gives Dexterity", creature.GetPowerAmount<DexterityPower>(), light ? 2 : 4);
        Check("Finish Line gives opening Energy", state.Energy, light ? 5 : 6);
        Check("Catcher Platter picks extra actual cards for opening hand", hand.Cards.Count, light ? 6 : 8);
        Check("Catcher Platter cards are free", hand.Cards.Count(card =>
            card.EnergyCost.GetWithModifiers(CostModifiers.Local) == 0 &&
            card.EnergyCost.GetWithModifiers(CostModifiers.None) > 0), light ? 1 : 3);
        var hyperdash = player.Relics.OfType<Hyperdash>().Single();
        Check("Hyperdash counts only the five native cards drawn", hyperdash.DisplayAmount, 5);
        if (!light)
            Check("Full Platter activates at eight cards added to hand", creature.Block, 20);

        var kept = hand.Cards.Single(card => card.DeckVersion == retained);
        await CardPileCmd.Add(hand.Cards.Where(card => card != kept).ToArray(), PileType.Discard);
        var regular = await CardPileCmd.Draw(context, player);
        Check("The sixth actual draw triggers Hyperdash once", hyperdash.DisplayAmount, 6);
        var extra = hand.Cards.Where(card => card != kept && card != regular).ToArray();
        Check("Hyperdash draws the mode's extra cards", extra.Length, light ? 1 : 2);
        Check("Hyperdash's extra drawn cards are free",
            extra.Count(card => card.EnergyCost.GetWithModifiers(CostModifiers.Local) == 0), light ? 1 : 2);

        var enemy = creature.CombatState!.HittableEnemies.First();
        int hp = enemy.CurrentHp;
        int block = creature.Block;
        var added = await CardPileCmd.Draw(context, 8 - hand.Cards.Count, player);
        Check("Full Platter fires at most once even when refilling", creature.Block - block, light ? 12 : 0);
        Check("Full Platter applies the mode's area damage once", hp - enemy.CurrentHp, light ? 10 : 0);
        Check("Hyperdash does not trigger again after the sixth card", added.Count(), light ? 5 : 4);

        await CardPileCmd.Add(hand.Cards.Where(card => card != kept).ToArray(), PileType.Discard);
        await CreatureCmd.GainBlock(creature, 90, ValueProp.Unpowered, null);
        PlayerCmd.EndTurn(player, canBackOut: false);
        await WaitFor(() => state is { TurnNumber: 2, Phase: PlayerTurnPhase.Play }, "Yuzu second turn");
        Check("A nonempty hand does not trigger Empty Platter from autoflush", state.Energy, 3);
        Check("Fresh Box discounts a card after a genuine Retain",
            kept.EnergyCost.GetWithModifiers(CostModifiers.Local), light ? 1 : 0);
        Check("Hyperdash resets its counter next turn", hyperdash.DisplayAmount, 5);
        await CardPileCmd.Add(hand.Cards.ToArray(), PileType.Discard);
        await CreatureCmd.Damage(context, creature, 20, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
        hp = creature.CurrentHp;
        await CreatureCmd.GainBlock(creature, 90, ValueProp.Unpowered, null);
        PlayerCmd.EndTurn(player, canBackOut: false);
        await WaitFor(() => state is { TurnNumber: 3, Phase: PlayerTurnPhase.Play }, "Yuzu third turn");
        Check("Empty Platter and Banana Shower stack their next-turn Energy", state.Energy, light ? 6 : 8);
        Check("Banana Shower heals on turn three", creature.CurrentHp - hp, light ? 5 : 10);
        Check("Banana Shower, Empty Platter and Hyperdash add draws to turn three", hand.Cards.Count, light ? 9 : 10);
    }
}
