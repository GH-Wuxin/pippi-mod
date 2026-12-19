using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        // Run as a standalone suite. The final check closes the first combat.
        internal async Task VerifyUncommonExpansion(bool light)
        {
            void Yes(string label, bool value) => Check(label, value ? 1 : 0, 1);
            Task SetBpm(int value) => PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!,
                value - Bpm, Owner, null);
            int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                .Count(e => e.Dealer == Owner);

            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "start uncommon expansion");
            await CreatureCmd.SetMaxHp(Owner, 1000);
            await CreatureCmd.Heal(Owner, 1000);
            foreach (var target in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.SetMaxHp(target, 9000);
                await CreatureCmd.Heal(target, 9000);
            }
            await EmptyHand();
            await PlayerCmd.SetEnergy(25, player);
            await SetBpm(120);
            await PowerCmd.Remove<DexterityPower>(Owner);
            await PowerCmd.Remove<StrengthPower>(Owner);
            SetReviewedCombo(0);

            Type[] types = [typeof(Reupload), typeof(ChordSnap), typeof(SliderTail), typeof(SightRead),
                typeof(PracticeLoop), typeof(OffsetShift), typeof(ScorePush), typeof(MapEditor),
                typeof(HitSound), typeof(MuscleMemory)];
            var pool = player.Character.CardPool.GetUnlockedCards(UnlockState.all,
                CardMultiplayerConstraint.SingleplayerOnly)
                .Where(c => types.Contains(c.GetType()) && c.Rarity == CardRarity.Uncommon).ToArray();
            Check("10 distinct solo Uncommons", pool.Select(c => c.GetType()).Distinct().Count(), 10);
            foreach (var source in pool)
            {
                var card = player.RunState.CreateCard(source, player);
                foreach (bool upgraded in new[] { false, true })
                {
                    if (upgraded) CardCmd.Upgrade(card);
                    string desc = card.GetDescriptionForPile(PileType.Deck, Enemy);
                    Yes($"{source.Id} rendered +{upgraded}", card.IsUpgraded == upgraded &&
                        !string.IsNullOrWhiteSpace(desc) && !desc.Contains('{') && !desc.Contains(".lightDescription"));
                }
            }

            for (int count = 0; count <= 4; count++)
            {
                if (count > 0) await Add<DefendPippi>(PileType.Exhaust);
                int hits = Hits();
                await Play<Reupload>(upgrade: count == 4);
                Check("Reupload exhaust pile " + count, Hits() - hits, 1 + (light ? Math.Min(3, count) : count));
            }

            // The opening Dread encounter can leave Frail on the player and
            // Imbalanced on an enemy after the preceding Reupload series.
            // Start the two baseline measurements without those modifiers.
            await PowerCmd.Remove<FrailPower>(Owner);
            foreach (var target in Combat.HittableEnemies.ToArray())
                await PowerCmd.Remove<ImbalancedPower>(target);
            Yes("Slider Tail baseline has no Frail", !Owner.HasPower<FrailPower>());
            Yes("Chord baseline has no debuffs", !Enemy.Powers.Any(p =>
                p.TypeForCurrentAmount == MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff));
            int before = Hits();
            await Play<ChordSnap>();
            Check("Chord without debuffs", Hits() - before, 2);
            await SetBpm(149);
            await Play<OffsetShift>();
            Check("No partial Offset payment", Bpm, 149);
            Yes("Offset below threshold is Weak only", Combat.HittableEnemies.All(e =>
                e.GetPowerAmount<WeakPower>() == (light ? 1 : 2) && !e.HasPower<VulnerablePower>()));
            await PowerCmd.Apply<WeakPower>(_context, Enemy, 5, Owner, null);
            before = Hits();
            await Play<ChordSnap>();
            Check("Repeated Weak stacks count once", Hits() - before, 3);
            await SetBpm(150);
            await Play<OffsetShift>(upgrade: true);
            Check("Offset pays exactly 30 at 150", Bpm, 120);
            Yes("All foes receive Offset Vulnerable", Combat.HittableEnemies.All(e =>
                e.GetPowerAmount<VulnerablePower>() == (light ? 2 : 3)));
            before = Hits();
            await Play<ChordSnap>(upgrade: true);
            Check("Two different debuffs add two hits", Hits() - before, 4);

            await EmptyHand();
            int block = Owner.Block;
            await Play<SliderTail>();
            Check("Slider Tail never counts itself", Owner.Block, block);
            var temporary = await Add<DefendPippi>();
            temporary.GiveSingleTurnRetain();
            await Play<SliderTail>();
            Check("Slider Tail counts temporary Retain", Owner.Block - block, light ? 5 : 8);
            await Add<BreakSection>();
            await Add<WaitForApproach>();
            block = Owner.Block;
            await Play<SliderTail>(upgrade: true);
            Check("Three retained cards in hand", Owner.Block - block, light ? 12 : 30);

            await EmptyHand();
            var original = player.Deck.Cards.First(c => c is StrikePippi && c.IsUpgradable);
            var handCopy = State.AllCards.Single(c => c.DeckVersion == original);
            await CardPileCmd.Add(handCopy, PileType.Hand);
            var locked = await Add<BlueZenith>();
            var other = await Add<DefendPippi>();
            await Add<DefendPippi>();
            await Add<DefendPippi>();
            choices.Preferred = handCopy;
            int requested = choices.Requests;
            var editor = await Add<MapEditor>();
            editor.BaseReplayCount = 1;
            await ManualBalance(editor);
            Check("Editor with Replay selects once", choices.Requests - requested, 1);
            Check("Editor only offers upgradeable cards", choices.LastPool, 4);
            Yes("Only combat instance upgraded and retained", handCopy.IsUpgraded &&
                handCopy.ShouldRetainThisTurn && !original.IsUpgraded && !other.IsUpgraded &&
                !locked.IsUpgraded && !locked.ShouldRetainThisTurn);
            await Play<MapEditor>(upgrade: true);
            Check("Auto Editor never chooses for player", choices.Requests - requested, 1);
            Yes("Auto Editor cannot edit a second card", !other.IsUpgraded);

            await EmptyHand();
            for (int i = 0; i < 10; i++) await Add<DefendPippi>(PileType.Draw);
            var keep = await Add<WaitForApproach>();
            var temporaryKeep = await Add<StrikePippi>();
            temporaryKeep.GiveSingleTurnRetain();
            var toss = await Add<DefendPippi>();
            var tossToo = await Add<StrikePippi>();
            await ManualBalance(await Add<PracticeLoop>());
            Yes("Practice Loop keeps both Retain sources", keep.Pile?.Type == PileType.Hand &&
                temporaryKeep.Pile?.Type == PileType.Hand && toss.Pile?.Type == PileType.Discard &&
                tossToo.Pile?.Type == PileType.Discard);
            Check("Practice redraw plus bonus", State.Hand.Cards.Count, light ? 5 : 6);
            await EmptyHand();
            await Add<BreakSection>();
            await ManualBalance(await Add<PracticeLoop>(upgrade: true));
            Check("Practice draws even when nothing discarded", State.Hand.Cards.Count, light ? 3 : 4);
            var survivor = await Add<StrikePippi>();
            await Play<PracticeLoop>();
            Yes("Auto never discards hand", survivor.Pile?.Type == PileType.Hand);

            await EmptyHand();
            var queued = await Add<Reupload>(PileType.Discard);
            choices.Preferred = queued;
            var read = await Add<SightRead>();
            read.BaseReplayCount = 1;
            requested = choices.Requests;
            await ManualBalance(read);
            Check("Sight-Read only chooses once", choices.Requests - requested, 1);
            Yes("Chosen discard is top card", PileType.Draw.GetPile(player).Cards.First() == queued);
            await CardPileCmd.Draw(_context, 1, player);
            Yes("Sight-Read actually changed next draw", queued.Pile?.Type == PileType.Hand);

            await EmptyHand();
            SetReviewedCombo(49);
            var push = await Add<ScorePush>();
            Yes("49 Combo blocks manual and auto", !push.CanPlay() &&
                !Hook.ShouldPlay(Combat, push, out _, AutoPlayType.Default));
            SetReviewedCombo(50);
            Yes("50 Combo allows payment", push.CanPlay() && Hook.ShouldPlay(Combat, push, out _, AutoPlayType.Default));
            int artifact = Owner.GetPowerAmount<ArtifactPower>();
            await Play(push, extra: 1);
            Check("Score Push spends 50 Combo", ComboAmount, 0);
            Check("Replay cannot use an unpaid second Artifact", Owner.GetPowerAmount<ArtifactPower>() - artifact, 1);
            Check("One paid speed gain", Bpm, 120 + (light ? 45 : 70));

            await SetBpm(120);
            await ManualBalance(await Add<HitSound>());
            await ManualBalance(await Add<MuscleMemory>());
            await ManualBalance(await Add<StrikePippi>());
            Check("Manual play alone never triggers Muscle Memory", Bpm, 120);
            block = Owner.Block;
            await CreatureCmd.Damage(_context, Enemy, 1, ValueProp.Unpowered, Owner);
            Check("Unpowered Spun Out-style damage gives no guard", Owner.Block - block, 0);
            before = Hits();
            await Play<Reupload>(extra: 1);
            Check("Hit Sound on automatic hits", Owner.Block - block, light ? 4 : (Hits() - before) * 4);
            Check("Memory on Auto and Replay", Bpm, 120 + (light ? 25 : 2 * 40));
            if (!light) await SetBpm(120);
            await Play<HitSound>(upgrade: true);
            await Play<MuscleMemory>(upgrade: true);
            before = Hits();
            if (!light) block = Owner.Block;
            await Play<Reupload>();
            Check("Stacked Hit Sound on the next attack", Owner.Block - block, light ? 4 : (Hits() - before) * 9);
            Check("Stacked Memory excludes itself", Bpm, 120 + (light ? 25 : 40 + 40 + 60));

            await AdvanceBalance();
            await EmptyHand();
            await SetBpm(120);
            var repeat = await Add<Reupload>();
            repeat.BaseReplayCount = 1;
            if (!light) SetReviewedCombo(0);
            block = Owner.Block;
            before = Hits();
            await ManualBalance(repeat);
            Check("Only the replay of a manual attack pays Memory", Bpm, 120 + (light ? 60 : 100));
            Check("Stacked guards next turn", Owner.Block - block, light ? 15 : (Hits() - before) * 9);

            // Test the BPM floor without Memory refilling it after each automatic Offset Shift.
            if (!light) await PowerCmd.Remove<MuscleMemoryPower>(Owner);
            await PowerCmd.Apply<FreedomDivePower>(_context, Owner, 1, Owner, null);
            await SetBpm(251);
            int vulnerable = Enemy.GetPowerAmount<VulnerablePower>();
            await Play<OffsetShift>();
            Check("Freedom Dive forbids spending 29 for 30", Enemy.GetPowerAmount<VulnerablePower>(), vulnerable);
            await SetBpm(252);
            await Play<OffsetShift>();
            Check("Freedom Dive permits exactly 30", Enemy.GetPowerAmount<VulnerablePower>() - vulnerable, light ? 1 : 2);
            Check("Freedom Dive floor intact", Bpm, 222);

            await CreatureCmd.Kill(Combat.Enemies.Where(c => c.IsAlive).ToArray(), force: true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(() => !CombatManager.Instance.IsInProgress, "finish editor combat");
            Yes("Editor did not change the permanent deck", player.Deck.Cards.Contains(original) && !original.IsUpgraded);
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Monster,
                ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "next editor combat");
            var freshCopy = State.AllCards.Single(c => c.DeckVersion == original);
            Yes("New combat does not inherit Editor upgrade or Retain", !freshCopy.IsUpgraded && !freshCopy.ShouldRetainThisTurn);
        }
    }
}
