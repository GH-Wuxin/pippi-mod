using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task VerifyGripTape(bool light)
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "Grip Tape opening");
            await EmptyHand();
            const ValueProp piercing = ValueProp.Unblockable | ValueProp.Unpowered;
            int Protection() => Owner.GetPowerAmount<GripTapePower>();
            int startBlock = Owner.Block;
            int startCombo = ComboAmount;
            Check("Starter Block", startBlock, light ? 4 : 8);
            Check("Starter Combo", startCombo, light ? 20 : 30);
            var tape = await Add<GripTape>();
            Check("Grip Tape retains", tape.Keywords.Contains(CardKeyword.Retain) ? 1 : 0, 1);
            int printed = light ? 8 : 12;
            Check("Grip Tape base Block", (int)tape.DynamicVars.Block.BaseValue, printed);
            bool frail = Owner.HasPower<FrailPower>();
            ReportLine("Frail on opening play: " + frail);
            await ManualBalance(tape);
            Check("Adds Block over starter Block", Owner.Block - startBlock, frail ? printed * 3 / 4 : printed);
            Check("No free Combo", ComboAmount, startCombo);
            if (!light)
            {
                Check("No injury protection needed", Protection(), 0);
                Check("Normal Grip Tape carries Block", Owner.GetPowerAmount<BlurPower>(), 1);
                await CreatureCmd.Damage(_context, Owner, 1, piercing, Enemy);
                Check("Normal injury never spends Combo", ComboAmount, startCombo);
                await PowerCmd.Remove<FrailPower>(Owner);
                int initial = Owner.Block;
                await Play<GripTape>(true, extra:1);
                Check("Upgraded Grip Tape replay", Owner.Block-initial, 32);
                await AdvanceBalance();
                Check("Guard survived turn start",Owner.Block>0 ? 1 : 0,1);
                return;
            }
            Check("Protection with starting Block", Protection(), 1);
            await CreatureCmd.Damage(_context, Owner, 1, ValueProp.Unpowered, Enemy);
            Check("Blocked hit leaves protection intact", Protection(), 1);
            await PowerCmd.Remove<FrailPower>(Owner);
            // Isolate the upgraded card’s own Block.
            ReportLine("Opening Dexterity: " + Owner.GetPowerAmount<DexterityPower>());
            await PowerCmd.Remove<DexterityPower>(Owner);
            int beforeReplay = Owner.Block;
            await Play<GripTape>(true, extra: 1);
            Check("Upgraded guard without Frail", Owner.Block - beforeReplay, light ? 22 : 32);
            Check("Upgrade and replay do not stack protection", Protection(), 1);
            SetReviewedCombo(150);
            await ManualBalance(await Add<ScorePush>());
            Check("Voluntary Combo spending still works", ComboAmount, 100);
            Check("Spending does not use protection", Protection(), 1);
            int hp = Owner.CurrentHp;
            await CreatureCmd.Damage(_context, Owner, 1, piercing, Enemy);
            Check("Protected hit still costs HP", hp - Owner.CurrentHp, 1);
            Check("Protected hit keeps Combo", ComboAmount, 100);
            Check("Protection consumed", Protection(), 0);
            await CreatureCmd.Damage(_context, Owner, 1, piercing, Enemy);
            Check("Multi-hit shares this turn's injury", ComboAmount, 100);
            await AdvanceBalance();
            await EmptyHand();
            await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
            await Play<GripTape>(upgrade: true);
            Check("No Block also gives protection", Protection(), 1);
            Check("No Block gives no extra Combo", ComboAmount, 100);
            await CreatureCmd.GainBlock(Owner, 500, ValueProp.Unpowered, null);
            await AdvanceBalance();
            Check("Unused protection expires", Protection(), 0);
            SetReviewedCombo(100);
            await CreatureCmd.Damage(_context, Owner, 1, piercing, Enemy);
            Check("Injury restored after expiry", ComboAmount, light ? 75 : 80);
            await AdvanceBalance();
            await EmptyHand();
            SetReviewedCombo(200);
            await ManualBalance(await Add<GripTape>(upgrade: true));
            Check("Protection at 200 Combo", Protection(), 1);
            await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
            hp = Owner.CurrentHp;
            await AdvanceBalance();
            Check("Unblocked enemy turn dealt damage", Owner.CurrentHp < hp ? 1 : 0, 1);
            Check("Grip Tape covers the enemy turn", ComboAmount, 200);
            Check("No carry into next player turn", Protection(), 0);
        }

        internal async Task VerifyCommonExpansion(bool light)
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "Common expansion: first play phase");
            var solo = player.Character.CardPool.GetUnlockedCards(UnlockState.all,
                CardMultiplayerConstraint.SingleplayerOnly).Select(card => card.Id).ToHashSet();
            PippiCard[] cards =
            [
                ModelDb.Card<SnapStop>(), ModelDb.Card<Accelerando>(), ModelDb.Card<OffBeat>(),
                ModelDb.Card<FollowPoints>(), ModelDb.Card<DoubleNote>(), ModelDb.Card<CrossScreen>(),
                ModelDb.Card<KiaiTime>(), ModelDb.Card<SliderTick>(), ModelDb.Card<PenLift>(),
                ModelDb.Card<GripTape>(), ModelDb.Card<CountIn>(), ModelDb.Card<TempoBrake>(),
                ModelDb.Card<HitWindow>(), ModelDb.Card<GuideRing>(), ModelDb.Card<NewCombo>()
            ];
            Check("Unique new Commons", cards.Select(c => c.Id).Distinct().Count(), 15);
            foreach (var source in cards)
            {
                Check(source.Id + " solo Common", solo.Contains(source.Id) &&
                    source.Rarity == CardRarity.Common && source.CanBeGeneratedInCombat ? 1 : 0, 1);
                var card = player.RunState.CreateCard(source, player);
                int printedCost = source switch
                {
                    KiaiTime => 2,
                    HitWindow when !light => 2,
                    CountIn when light => 0,
                    PenLift or NewCombo => 0,
                    _ => 1
                };
                foreach (bool up in new[] { false, true })
                {
                    if (up) CardCmd.Upgrade(card);
                    string label = source.Id + (up ? "+" : "");
                    Check(label + " printed cost", card.EnergyCost.GetWithModifiers(CostModifiers.Local), printedCost);
                    Check(label + " level", card.IsUpgraded ? 1 : 0, up ? 1 : 0);
                    string text = card.GetDescriptionForPile(PileType.Deck, Enemy);
                    Check(label + " localized", !string.IsNullOrWhiteSpace(text) && !text.Contains('{') &&
                        !text.Contains(".description") && !text.Contains(".lightDescription") ? 1 : 0, 1);
                    ReportLine(label + ": " + text.Replace('\n', ' '));
                }
            }

            // Play generated specimens against actual combatants. Pool eligibility above is
            // separate from this injection smoke test; it does not record a rewarded card.
            var enemies = Combat.HittableEnemies.ToArray();
            foreach (var foe in enemies)
            {
                await CreatureCmd.GainMaxHp(foe, 2000);
                await CreatureCmd.Heal(foe, 2000);
                if (foe.Block > 0) await CreatureCmd.LoseBlock(_context, foe, foe.Block, null);
                await PowerCmd.Remove<ArtifactPower>(foe);
            }
            await EmptyHand();
            await PlayerCmd.GainEnergy(10, player);
            Task Tempo(int value) => PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!,
                value - Bpm, Owner, null);
            async Task ClearStats()
            {
                await PowerCmd.Remove<StrengthPower>(Owner);
                await PowerCmd.Remove<DexterityPower>(Owner);
                await PowerCmd.Remove<WeakPower>(Owner);
                await PowerCmd.Remove<FrailPower>(Owner);
                await PowerCmd.Remove<VulnerablePower>(Enemy);
            }
            int HitCount() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                .Count(entry => entry.Dealer == Owner);
            foreach (bool up in new[] { false, true })
            {
                int Value(int normal, int normalPlus, int lite, int litePlus) =>
                    light ? (up ? litePlus : lite) : (up ? normalPlus : normal);
                void Test(string name, int actual, int expected) => Check(name + (up ? "+" : ""), actual, expected);
                await EmptyHand();
                await Tempo(120);
                await ClearStats();
                SetReviewedCombo(0);
                int hp = Enemy.CurrentHp, block = Owner.Block;
                await Play<SnapStop>(up);
                Test("Snap Stop hit", hp - Enemy.CurrentHp, Value(14, 18, 10, 13));
                Test("Snap Stop guard", Owner.Block - block, Value(7, 10, 5, 7));

                hp = Enemy.CurrentHp;
                int weak = Enemy.GetPowerAmount<WeakPower>();
                await Play<OffBeat>(up);
                Test("Offbeat hit", hp - Enemy.CurrentHp, Value(14, 19, 11, 15));
                Test("Offbeat Weak", Enemy.GetPowerAmount<WeakPower>() - weak, Value(2, 3, 1, 2));

                hp = Enemy.CurrentHp;
                await Play<FollowPoints>(up);
                Test("Follow Points hit", hp - Enemy.CurrentHp, Value(14, 19, 10, 14));
                Test("Follow Points draw", State.Hand.Cards.Count, 1);
                await EmptyHand();

                hp = Enemy.CurrentHp;
                await Play<DoubleNote>(up);
                Test("Double Note at zero Combo", hp - Enemy.CurrentHp, 2 * Value(15, 20, 11, 14));
                foreach (int combo in new[] { 99, 100 })
                {
                    SetReviewedCombo(combo);
                    int hits = HitCount();
                    await Play<DoubleNote>(up);
                    Test("Double Note hits at " + combo, HitCount() - hits, combo < 100 ? 2 : 1);
                }
                SetReviewedCombo(0);
                hp = enemies.Sum(foe => foe.CurrentHp);
                await Play<CrossScreen>(up);
                Test("Screen Sweep all", hp - enemies.Sum(foe => foe.CurrentHp), enemies.Length * Value(9, 12, 8, 11));
                Test("Screen Sweep Combo", ComboAmount, enemies.Length * Value(20, 25, 10, 15));

                SetReviewedCombo(0);
                hp = Enemy.CurrentHp;
                var kiai = await Play<KiaiTime>(up);
                Test("Kiai hit", hp - Enemy.CurrentHp, Value(18, 24, 22, 28));
                Test("Kiai exhausts", kiai.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
                hp = enemies.Sum(foe => foe.CurrentHp);
                await Play<SliderTick>(up);
                Test("Slider Tick all", hp - enemies.Sum(foe => foe.CurrentHp), enemies.Length * Value(5, 8, 4, 6));

                block = Owner.Block;
                var lift = await Play<PenLift>(up);
                Test("Pen Lift guard", Owner.Block - block, Value(11, 16, 8, 12));
                Test("Pen Lift exhausts", lift.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
                await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                var tape = await Play<GripTape>(up, extra: 1);
                Test("Grip Tape retains", tape.Keywords.Contains(CardKeyword.Retain) ? 1 : 0, 1);
                Test("Grip Tape replay guard", Owner.Block, 2 * Value(12, 16, 8, 11));
                Test("Grip Tape never adds Combo", ComboAmount, 0);
                Test("Grip Tape replay shares protection", Owner.GetPowerAmount<GripTapePower>(), 1);

                SetReviewedCombo(0);
                block = Owner.Block;
                int next = Owner.GetPowerAmount<DrawCardsNextTurnPower>();
                await Play<CountIn>(up);
                Test("Count-In guard", Owner.Block - block, Value(12, 16, 8, 11));
                Test("Count-In draw queued", Owner.GetPowerAmount<DrawCardsNextTurnPower>() - next, Value(2, 3, 1, 2));
                Test("Count-In does not draw now", State.Hand.Cards.Count, 0);

                block = Owner.Block;
                await Play<TempoBrake>(up);
                Test("Tempo Brake guard", Owner.Block - block, Value(20, 27, 14, 19));
                Test("Tempo Brake loss", Bpm, 100);
                await Tempo(10);
                await Play<TempoBrake>(up);
                Test("Tempo Brake floor", Bpm, 1);
                await Tempo(120);

                int requests = choices.Requests;
                await Play<HitWindow>(up);
                Test("Hit Window draw", State.Hand.Cards.Count, Value(4, 5, 3, 4));
                Test("Hit Window auto never prompts", choices.Requests, requests);
                await EmptyHand();
                var kept = await Add<DefendPippi>();
                choices.Preferred = kept;
                await ManualBalance(await Add<HitWindow>(upgrade: up));
                Test("Hit Window manual selection", choices.Requests - requests, 1);
                Test("Hit Window retains choice", kept.ShouldRetainThisTurn ? 1 : 0, 1);
                await EmptyHand();

                block = Owner.Block;
                await Play<GuideRing>(up);
                Test("Guide Ring guard", Owner.Block - block, Value(12, 16, 7, 10));
                Test("Guide Ring Vulnerable", Enemy.GetPowerAmount<VulnerablePower>(), Value(2, 3, 1, 2));
                await PowerCmd.Remove<VulnerablePower>(Enemy);
                hp = Enemy.CurrentHp;
                await Play<Accelerando>(up);
                Test("Accelerando hit before gain", hp - Enemy.CurrentHp, Value(15, 20, 11, 14));
                Test("Accelerando BPM", Bpm - 120, Value(25, 35, 20, 30));

                foreach (int combo in new[] { 99, 100 })
                {
                    await Tempo(120);
                    SetReviewedCombo(combo);
                    var start = await Play<NewCombo>(up);
                    Test("New Combo at " + combo, ComboAmount - combo, Value(40, 60, 25, 40));
                    Test("New Combo BPM at " + combo, Bpm - 120, combo < 100 ? Value(20, 30, 15, 20) : 0);
                    Test("New Combo exhausts", start.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
                }
            }
            await Tempo(180);
            await ClearStats();
            SetReviewedCombo(0);
            int before = Owner.Block, targetHp = Enemy.CurrentHp;
            await Play<SnapStop>(extra: 1);
            Check("Snap Stop peak on both hits", targetHp - Enemy.CurrentHp, light ? 20 : 36);
            Check("Snap Stop has no hidden growth", Owner.Block - before, light ? 10 : 14);
        }
    }
}
