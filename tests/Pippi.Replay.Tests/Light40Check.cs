using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyLight40(string suite)
        {
            int Price(CardModel c) => c.EnergyCost.GetWithModifiers(CostModifiers.All);
            void Yes(string name, bool value) => Check(name, value ? 1 : 0, 1);
            Task BpmTo(int amount) => PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, amount - Bpm, Owner, null);
            int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().Count(e => e.Dealer == Owner);
            if (suite.EndsWith("-costs"))
            {
                var hand = new List<CardModel>();
                foreach (int price in new[] { 0, 1, 2, 3 })
                {
                    var c = await Add<DefendPippi>();
                    c.EnergyCost.SetThisCombat(price);
                    hand.Add(c);
                }
                int[] Prices() => hand.Select(Price).ToArray();
                var expected = Prices();
                Yes("Example hand starts at 0/1/2/3", expected.SequenceEqual(new[] { 0, 1, 2, 3 }));
                await ManualBalance(await Add<PpRework>());
                Yes("Pp Rework active", Owner.HasPower<SwapCostPower>());
                Yes("Power play preserves frequencies", Prices().Order().SequenceEqual(expected));
                bool moved = !Prices().SequenceEqual(expected);
                for (int i = 0; i < 9; i++)
                {
                    if (i == 4)
                    {
                        hand.Add(await Add<DefendPippi>());
                        hand.Add(await Add<PenLift>());
                    }
                    var old = Prices();
                    await ManualBalance(await Add<DefendPippi>());
                    Yes("Permutation " + i, Prices().Order().SequenceEqual(old.Order()));
                    moved |= !Prices().SequenceEqual(old);
                }
                Yes("Some prices moved", moved);
                var paid = hand.First(c => Price(c) == 3);
                int energy = State.Energy;
                await ManualBalance(paid);
                Check("Swapped price paid", State.Energy, energy - 3);
                hand.Remove(paid);
                Yes("Remaining repeated prices", Prices().Order().SequenceEqual(new[] { 0, 0, 1, 1, 2 }));
                await EmptyHand();
                Check("Original prices restored on leaving hand", hand.Sum(Price) + Price(paid), 7);
                return;
            }
            if (suite.EndsWith("-songs"))
            {
                await Play<RestSlider>();
                int block = Owner.Block;
                await Play<MyLove>();
                Check("No change on first song", Owner.Block - block, 3 + 3);
                block = Owner.Block;
                int hits = Hits();
                await Play<OperationZenithfall>();
                Check("First change adds one strike", Hits() - hits, 3);
                Check("First change + rest", Owner.Block - block, 1 + 3);
                block = Owner.Block;
                await Play<MyLove>(true);
                Check("Two changes + dex-free Love + rest", Owner.Block - block, 1 + 3 + 4 + 3);
                block = Owner.Block;
                await Play<MyLove>(true);
                Check("Same song does not add another change", Owner.Block - block, 3 + 4 + 3);
                await AdvanceBalance();
                hits = Hits();
                await Play<OperationZenithfall>(true);
                Check("Zenithfall resets turn changes", Hits() - hits, 3);
                return;
            }
            if (suite.EndsWith("-payment"))
            {
                SetReviewedCombo(100);
                await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                await CreatureCmd.GainBlock(Owner, 2, ValueProp.Unpowered, null);
                await CreatureCmd.Damage(_context, Owner, 5, ValueProp.Unpowered, Enemy);
                Check("Only three actual HP lost", ComboAmount, 85);
                await RelicCmd.Obtain<WootingKeyboard>(player);
                int start = State.Energy;
                await BpmTo(500);
                Check("No energy from gaining BPM", State.Energy, start);
                var flash = await Play<FlashlightMod>();
                Check("Flashlight spends 250, then skill restores 5 BPM", Bpm, 500 - 250 + 5);
                Check("Two 120 BPM thresholds", State.Energy, start + 2);
                Yes("Flashlight exhausted", flash.Pile?.Type == PileType.Exhaust);
                await Play<FlashlightMod>(true);
                Check("Flashlight+ spends 200, then skill restores 5 BPM", Bpm, 255 - 200 + 5);
                Check("450 BPM total paid", State.Energy, start + 3);
                await BpmTo(300);
                await Play<FlashlightMod>(true);
                Check("Remainder carries over at 650", State.Energy, start + 5);
                return;
            }
            if (suite.EndsWith("-hits"))
            {
                await Play<HitSound>();
                int block = Owner.Block;
                await Play<StrikePippi>();
                Check("Odd contact", Owner.Block, block);
                await Play<StrikePippi>();
                Check("Two contacts across plays", Owner.Block, block + 1);
                await Play<HitSound>(true);
                await Play<Pippi.PippiCode.Cards.Stream>();
                Check("Every second + every hit", Owner.Block, block + 7);
                await RelicCmd.Obtain<OsuStable>(player);
                await Play<AiNoSukima>(true);
                int total = Combat.HittableEnemies.Sum(e => e.CurrentHp + e.Block);
                int count = Combat.HittableEnemies.Count;
                await Play<MyLove>();
                Check("One random target, plus osu! on all", total - Combat.HittableEnemies.Sum(e => e.CurrentHp + e.Block), 8 + 2 * count);
                return;
            }
            if (suite.EndsWith("-mods"))
            {
                await Play<ModForm>();
                await Play<ModForm>(true);
                Check("No immediate gift", State.Hand.Cards.OfType<PippiModCard>().Count(), 0);
                await AdvanceBalance();
                var gifts = State.Hand.Cards.OfType<PippiModCard>().ToArray();
                Check("One gift per Mod Form", gifts.Length, 2);
                Check("Exactly one upgraded", gifts.Count(c => c.IsUpgraded), 1);
                Yes("Gifts are Ethereal and Delete", gifts.All(c => c.Keywords.Contains(CardKeyword.Ethereal) &&
                    c.Keywords.Contains(PippiCard.Delete) && !c.Keywords.Contains(CardKeyword.Retain)));
                return;
            }
            if (suite.EndsWith("-misc"))
            {
                await Play<KeySequence>();
                SetReviewedCombo(33);
                await BpmTo(120);
                await PlayerCmd.SetEnergy(4, player);
                var vibro = await Add<Vibro>();
                Yes("No Vibro Retain", !vibro.Keywords.Contains(CardKeyword.Retain));
                await ManualBalance(vibro);
                Check("Vibro after paying one energy", State.Energy, 6);
                Check("Vibro doubles Combo", ComboAmount, 66);
                Check("Vibro doubles BPM", Bpm, 240);
                Check("Vibro leaves Z X Z alone", Owner.GetPowerAmount<KeySequencePower>(), 1);
                int block = Owner.Block;
                await Play<Doubletap>(true);
                Check("Doubletap gives no block", Owner.Block, block);
                var strike = await Play<StrikePippi>();
                Check("Doubletap repeats next attack", Plays(strike), 2);
                foreach (bool up in new[] { false, true })
                {
                    await EmptyHand();
                    var fuel = await Add<DefendPippi>();
                    choices.Preferred = fuel;
                    await Play<DeleteBeatmap>(up);
                    Yes("Delete Beatmap consumes a card " + up, fuel.Pile?.Type == PileType.Exhaust);
                    Check("Delete Beatmap draw " + up, State.Hand.Cards.Count, up ? 3 : 2);
                }
                await EmptyHand();
                var baseGuard = await Play<SalvageCombo>();
                var plusGuard = await Play<SalvageCombo>(true);
                Yes("Salvage Combo is deleted", baseGuard.Pile == null);
                Yes("Salvage Combo+ exhausts", plusGuard.Pile?.Type == PileType.Exhaust);
                foreach (bool up in new[] { false, true })
                {
                    var top = await Add<DefendPippi>();
                    await CardPileCmd.Add(top, PileType.Draw, CardPilePosition.Top);
                    var song = await Play<NoTitle>(up);
                    Check("No title plays top", Plays(top), 1);
                    Yes("No title destination " + up, up ? song.Pile?.Type == PileType.Exhaust : song.Pile == null);
                }
                return;
            }
            if (suite.EndsWith("-recover"))
            {
                await RelicCmd.Obtain<BananaShower>(player);
                await CardPileCmd.Draw(_context, 4, player, false);
                Check("Four real draws", State.Hand.Cards.Count, 4);
                await CardPileCmd.Draw(_context, 1, player, false);
                Check("Extra draw on fifth", State.Hand.Cards.Count, 6);
                Check("Bonus draw starts next five", player.GetRelic<BananaShower>()!.DisplayAmount, 1);
                await EmptyHand();
                await RelicCmd.Obtain<Hyperdash>(player);
                await Play<YuuakuNoInori>();
                var target = await Add<DefendPippi>(PileType.Exhaust);
                await Play<MyLove>();
                Yes("Prayer recovers non-Beatmap", target.Pile?.Type == PileType.Hand);
                Check("First recovery waived", Price(target), 0);
                await ManualBalance(target);
                await CardPileCmd.Add(target, PileType.Exhaust);
                await Play<MyLove>();
                Check("Second recovery same turn", Price(target), 1);
                return;
            }
            throw new ArgumentException(suite);
        }
    }
}
