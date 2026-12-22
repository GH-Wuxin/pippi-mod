using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private void SongTrace(string action) =>
            ReportLine($"ROUTE {action}: {State.Energy} energy, {State.Hand.Cards.Count} cards, {Bpm} BPM, {ComboAmount} Combo, {Owner.Block} Block");

        private async Task VerifySongStarter(bool light)
        {
            var draw = PileType.Draw.GetPile(player);
            var combo = State.Hand.Cards.Concat(draw.Cards).OfType<Combo>().Single();
            Check("Only Normal has innate Combo", combo.Keywords.Contains(CardKeyword.Innate) ? 1 : 0, light ? 0 : 1);
            if (light)
            {
                var requests = choices.Requests;
                await Play<Combo>();
                Check("Light Combo has no tutor", choices.Requests, requests);
                SetReviewedCombo(120);
                int energy = State.Energy;
                await Play<HandSpeed>();
                Check("Light Hand Speed has no energy bonus", State.Energy, energy);
                return;
            }

            // Use the opening hand, energy, powers, relics and draw pile exactly as dealt.
            SongTrace("Deal");
            Check("Opening hand", State.Hand.Cards.Count, 5);
            Check("Opening energy", State.Energy, 3);
            Check("Combo in the opening hand", combo.Pile == State.Hand ? 1 : 0, 1);
            var speed = State.Hand.Cards.Concat(draw.Cards).OfType<HandSpeed>().Single();
            Check("Hand Speed is innate", speed.Keywords.Contains(CardKeyword.Innate) && speed.Pile == State.Hand ? 1 : 0, 1);
            Check("Hand Speed costs one", speed.EnergyCost.GetAmountToSpend(), 1);
            int beforeChoices = choices.Requests;
            int hits = CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().Count(e => e.Dealer == Owner);
            int block = Owner.Block;
            await ManualBalance(combo);
            SongTrace("Combo");
            Check("Four contacts", CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().Count(e => e.Dealer == Owner) - hits, 4);
            Check("No opening search", choices.Requests, beforeChoices);
            Check("Starter Combo crosses its first threshold", ComboAmount, 110);
            Check("Hand Speed available", speed.Pile == State.Hand ? 1 : 0, 1);
            Check("The attack still costs one energy", State.Energy, 2);
            await ManualBalance(speed);
            SongTrace("Hand Speed");
            Check("Hand Speed spends one energy", State.Energy, 1);
            Check("Skill plus printed BPM reaches exactly one reserve", Bpm, 200);
            int expected = Bpm;
            Check("Gain Block", Owner.Block > block ? 1 : 0, 1);
            for (int i = 0; i < 2; i++)
            {
                var basics = State.Hand.Cards.Where(c => c is StrikePippi or DefendPippi);
                var next = basics.FirstOrDefault(c => i == 0 ? c is StrikePippi : c is DefendPippi) ?? basics.First();
                if (State.Energy == 0) expected -= 50;
                if (next.Type == CardType.Skill) expected += 10;
                await ManualBalance(next);
                SongTrace(next.GetType().Name);
                Check("No blanket refund " + i, State.Energy, 0);
            }
            Check("BPM reserve covers only the second basic", Bpm, expected);
            Check("Below the second threshold", ComboAmount < 200 ? 1 : 0, 1);
        }

        private async Task VerifyStarterCycle()
        {
            // Stress the two-card loop with the most favorable possible draw order.
            // Keep the actual starter relic, energy, BPM and cards. No extra resources.
            var opening = State.Hand.Cards.Concat(State.DrawPile.Cards).ToArray();
            var start = opening.OfType<NewBeginnings>().Single();
            var circles = opening.OfType<Circles>().Single();
            var speed = opening.OfType<HandSpeed>().Single();
            foreach (var card in opening.Where(c => c != start && c != circles && c != speed))
                await CardPileCmd.Add(card, PileType.Exhaust);
            if (circles.Pile != State.Hand) await CardPileCmd.Add(circles, PileType.Hand);
            await CreatureCmd.GainMaxHp(Enemy,500);
            await CreatureCmd.Heal(Enemy,500);
            await ManualBalance(speed);
            Check("Speed spends energy",State.Energy,2);
            Check("Speed still grants 50 BPM",Bpm,200);
            Check("Speed remains reusable",speed.Pile?.Type == PileType.Discard ? 1 : 0,1);
            await ManualBalance(start);
            for (int i = 0; i < 4; i++)
            {
                int energy = State.Energy, bpm = Bpm;
                await ManualBalance(circles);
                Check("Only first switch pays back Circles " + i, State.Energy, Math.Max(0,energy - (i == 0 ? 0 : 1)));
                Check("Later Circles charges reserve at zero energy " + i, Bpm, bpm - (energy == 0 ? 50 : 0));
                Check("Retrieve the same opener " + i, start.Pile == State.Hand ? 1 : 0,1);
                await ManualBalance(start);
                Check("Redraw the same Circles " + i, circles.Pile == State.Hand ? 1 : 0,1);
                SongTrace("Cycle " + (i+1));
            }
            Check("No energy left", State.Energy,0);
            Check("Exactly one final reserve", Bpm,200-50+5*10);
            // With exactly 200 BPM one final use is possible, then the reserve is gone.
            await ManualBalance(circles);
            await ManualBalance(start);
            Check("No free repeat",circles.Pile == State.Hand && !circles.CanPlay() ? 1 : 0,1);
            Check("No free speed",speed.Pile == State.Hand && !speed.CanPlay() ? 1 : 0,1);
            Check("Final BPM",Bpm,160);
        }

        private async Task VerifySetlistChain()
        {
            // Fund the whole sequence so the test isolates song changes and the discard pile.
            int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                .Count(e => e.Dealer == Owner && e.Receiver.Side != Owner.Side);
            foreach (var basicSong in State.DrawPile.Cards.OfType<BeatmapCard>().ToArray())
                await CardPileCmd.Add(basicSong, PileType.Discard);
            var opener = await Add<Opener>();
            var sound = await Add<HitSound>();
            var kiai = await Add<KiaiTime>();
            var chimera = await Add<SoundChimera>(PileType.Draw);
            var tower = await Add<TowerOfHeaven>();
            var love = await Add<MyLove>(PileType.Discard);
            SongTrace("Setlist");
            await PlayerCmd.SetEnergy(8, player);
            await ManualBalance(opener);
            Check("Opener finds the first beatmap", Plays(chimera), 1);
            Check("First song does not retrieve My Love", love.Pile?.Type == PileType.Discard ? 1 : 0, 1);
            await ManualBalance(sound);
            await ManualBalance(kiai);
            Check("Kiai exhausted", kiai.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
            int hits = Hits(), block = Owner.Block;
            await ManualBalance(tower);
            SongTrace("Tower of Heaven");
            Check("First switch plays Kiai once", Plays(kiai), 2);
            Check("Chimera applies before Kiai", Hits() - hits, 2);
            Check("Hit Sound grants Block for both hits", Owner.Block - block >= 8 ? 1 : 0, 1);
            Check("Song change leaves My Love discarded", love.Pile?.Type == PileType.Discard && Plays(love) == 0 ? 1 : 0, 1);
            Check("Kiai can return again", kiai.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
            hits = Hits();
            await CardPileCmd.Add(love, PileType.Hand);
            await ManualBalance(love);
            SongTrace("My Love");
            Check("Second switch adds the third hit", Hits() - hits, 3);
            Check("My Love cannot return itself from play", love.Pile?.Type == PileType.Discard ? 1 : 0, 1);
            // Hey Kids, the switch and Combo all draw. Prevent a normal reshuffle
            // from moving My Love out of the discard pile during the check.
            for (int i = 0; i < 8; i++) await Add<DefendPippi>(PileType.Draw);
            hits = Hits();
            await ManualBalance(await Add<KyouranHeyKids>());
            // The switching card locked in two prior Chimera bonuses. Its encore starts after the change.
            Check("Third switch gives Kiai four hits and Hey Kids three", Hits() - hits, 7);
            Check("Kiai plays once per switch", Plays(kiai), 4);
            Check("Later switch still leaves My Love discarded", love.Pile?.Type == PileType.Discard ? 1 : 0, 1);
        }

        private async Task VerifySongLinks(string suite)
        {
            if (suite.EndsWith("-heatcycle") || suite.EndsWith("-healcycle"))
            {
                // Use the same starting deck and resources for both recovery targets.
                bool heat = suite.EndsWith("-heatcycle");
                var intro = State.AllCards.OfType<NewBeginnings>().Single();
                await CardPileCmd.Add(intro, PileType.Hand);
                var prayer = await Add<YuuakuNoInori>();
                var next = heat ? await Add<HeatAbnormal>() : await Add<DiscoPrince>();
                await PlayerCmd.SetEnergy(3, player);
                if (!heat) await CreatureCmd.SetCurrentHp(Owner, 1);
                Check("Starting BPM", Bpm, 150);
                await ManualBalance(prayer);
                Check("Prayer setup cost", State.Energy, 1);
                int rounds = 0;
                for (int i = 0; i < 7; i++)
                {
                    if (intro.Pile != State.Hand || !intro.CanPlay()) break;
                    await ManualBalance(intro);
                    if (next.Pile != State.Hand || !next.CanPlay()) break;
                    await ManualBalance(next);
                    rounds++;
                    ReportLine($"Pair {rounds}: Energy {State.Energy}, BPM {Bpm}, HP {Owner.CurrentHp}, hand {State.Hand.Cards.Count}");
                }
                ReportLine($"Completed {rounds} pairs; Energy {State.Energy}, BPM {Bpm}, HP {Owner.CurrentHp}");
                Check("Both tracks played and recovered", rounds >= 2 ? 1 : 0, 1);
                if (!heat)
                {
                    Check("Healing cannot repeat indefinitely on starter resources", rounds < 7 ? 1 : 0, 1);
                    Check("Healing stopped for lack of payment", next.Pile == State.Hand && !next.CanPlay() ? 1 : 0, 1);
                }
                return;
            }
            if (suite.EndsWith("-targets"))
            {
                SetReviewedCombo(99);
                int energy = State.Energy;
                await Play<HandSpeed>();
                Check("No refund at 99 Combo", State.Energy, energy);
                SetReviewedCombo(100);
                await Play<HandSpeed>();
                Check("No extra Energy at 100", State.Energy, energy);
                int beforeSearch = choices.Requests;
                await ManualBalance(await Add<Combo>());
                Check("Combo opens no search screen", choices.Requests, beforeSearch);
                foreach (var basicSong in State.DrawPile.Cards.OfType<BeatmapCard>().ToArray())
                    await CardPileCmd.Add(basicSong, PileType.Discard);
                var select = await Add<SongSelect>();
                var song = await Add<SoundChimera>(PileType.Draw);
                var locked = await Add<BlueZenith>(PileType.Draw);
                choices.Preferred = locked;
                await ManualBalance(select);
                Check("Can take a locked chart but never play it", locked.Pile == State.Hand && !locked.CanPlay() ? 1 : 0, 1);
                Check("Power chart in hand", song.Pile == State.Hand && Plays(song)==0 ? 1 : 0, 1);
                var attack = await Add<Circles>(PileType.Exhaust);
                var skill = await Add<HandSpeed>(PileType.Exhaust);
                choices.Preferred = attack;
                await ManualBalance(await Add<Replay>());
                Check("Replay retrieves an Attack beatmap", attack.Pile==State.Hand && Plays(attack)==0 ? 1 : 0, 1);
                await ManualBalance(await Add<Replay>(upgrade:true));
                Check("Replay ignores skills", skill.Pile?.Type==PileType.Exhaust ? 1 : 0, 1);
                Check("The locked card is never spent", Plays(locked), 0);
                choices.Preferred = null;
                var other = await Add<TowerOfHeaven>(PileType.Draw);
                await ManualBalance(await Add<Opener>());
                Check("Late Opener still plays the first beatmap", Plays(other), 1);
            }
            else if (suite.EndsWith("-echoes"))
            {
                await ManualBalance(await Add<MuscleMemory>());
                int tempo = Bpm;
                await Play<DefendPippi>(extra:1);
                Check("Auto and its Replay each grant BPM", Bpm - tempo, 100);
                var memory = await Add<MuscleMemory>();
                await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, 120-Bpm, Owner, null);
                await Play(memory);
                Check("Memory does not trigger on itself", Bpm, 120);
                await Play<DefendPippi>();
                Check("Both layers and the Skill bonus apply", Bpm, 210);
                await ManualBalance(await Add<BurningHeart>());
                await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, 120-Bpm, Owner, null);
                int block = Owner.Block;
                for (int i=1; i<=3; i++)
                {
                    await CardCmd.Exhaust(_context, await Add<DefendPippi>());
                    Check("Heartburn BPM on exhaust " + i, Bpm, 120 + i * 20);
                    Check("Heartburn Block on exhaust " + i, Owner.Block, block + i * 5);
                }
            }
            else if (suite.EndsWith("-ramp"))
            {
                await ManualBalance(await Add<HitSound>());
                await ManualBalance(await Add<BurningHeart>());
                await ManualBalance(await Add<MuscleMemory>());
                var kiai = await Add<KiaiTime>();
                await ManualBalance(kiai);
                await ManualBalance(await Add<SoundChimera>());
                await RelicCmd.Obtain<WootingKeyboard>(player);
                // Isolate the return of one energy invested after the powers are in place.
                await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, 120-Bpm, Owner, null);
                SetReviewedCombo(0);
                await PlayerCmd.SetEnergy(1, player);
                var tower = await Add<TowerOfHeaven>(PileType.Draw);
                var heat = await Add<HeatAbnormal>(PileType.Draw);
                var select = await Add<SongSelect>();
                choices.Preferred = tower;
                await ManualBalance(select);
                SongTrace("Song Select");
                Check("Choice and Exhaust gain", Bpm, 150);
                Check("Both songs in hand", tower.Pile==State.Hand && heat.Pile==State.Hand ? 1 : 0,1);
                await ManualBalance(tower);
                SongTrace("Tower / Kiai");
                Check("First switch triggers Kiai", Plays(kiai), 2);
                Check("One automatic play, one exhaust and a Skill", Bpm,150+40+20+10);
                Check("Chimera gives Kiai a second hit", ComboAmount,40);
                Check("Switch and keyboard pay independently", State.Energy,2);
                await ManualBalance(heat);
                SongTrace("Heat Abnormal / Kiai");
                Check("Both switches play Kiai",Plays(kiai),3);
                Check("Only hit count gives Combo", ComboAmount,100);
                Check("Heat and Kiai both exhaust", heat.Pile?.Type==PileType.Exhaust && kiai.Pile?.Type==PileType.Exhaust ? 1:0,1);
                Check("BPM funds eight more Energy",Bpm,590);
                Check("Keyboard counts all crossed hundreds",State.Energy,6);
            }
            else if (suite.EndsWith("-lethal"))
            {
                await ManualBalance(await Add<Opener>());
                Check("Opener never adds a consolation draw", State.Hand.Cards.Count, 0);
                await Play<TowerOfHeaven>();
                var enemies = Combat.HittableEnemies.ToArray();
                foreach (var enemy in enemies) await CreatureCmd.SetCurrentHp(enemy, 1);
                var encores = new List<CardModel>();
                for (int i = 0; i <= enemies.Length; i++)
                    encores.Add(await Add<KiaiTime>(PileType.Exhaust));
                await Play<Circles>();
                Check("Switch damage defeats the remaining enemies", enemies.Count(c => c.IsAlive), 0);
                Check("Stop the encore queue at lethal", encores.Sum(Plays), enemies.Length);
            }
            else if (suite.EndsWith("-switches"))
            {
                var a = await Add<KiaiTime>(PileType.Exhaust);
                var b = await Add<KiaiTime>(PileType.Exhaust, upgrade:true);
                var guest = await Add<TowerOfHeaven>(PileType.Discard);
                await Play<TrueDjMag>();
                Check("Guest actually played", Plays(guest), 1);
                Check("Opening and the guest don't retrigger Kiai", Plays(a) + Plays(b), 0);
                await Play<TrueDjMag>();
                Check("Same song does not retrigger Kiai", Plays(a) + Plays(b), 0);
                await Play<TowerOfHeaven>();
                Check("Each physical Kiai plays once", Plays(a) == 1 && Plays(b) == 1 ? 1 : 0, 1);
                await Play<TowerOfHeaven>();
                Check("Repeating the song leaves Kiai alone", Plays(a) + Plays(b), 2);
                await Play<YuuakuNoInori>();
                Check("Switching to Prayer before it is active", Plays(a) + Plays(b), 4);
                await EmptyHand();
                var old = await Add<DefendPippi>(PileType.Exhaust);
                var skill = await Add<HitWindow>(PileType.Exhaust);
                var second = await Add<NewBeginnings>(PileType.Exhaust);
                await Play<TowerOfHeaven>();
                Check("Kiai precedes Prayer recovery", Plays(a) + Plays(b), 6);
                Check("Prayer recovers the last two skills only", skill.Pile == State.Hand && second.Pile == State.Hand && old.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
                await Play<AngeDuBlancPur>();
                Check("Kiai attacks stay in Exhaust", Plays(a) + Plays(b), 8);
            }
            else throw new InvalidOperationException("Unknown song links suite " + suite);
        }
    }
}
