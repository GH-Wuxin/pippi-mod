using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyFlow(string suite)
        {
            int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                .Count(e => e.Dealer == Owner && e.Receiver.Side != Owner.Side);
            int Draws() => CombatManager.Instance.History.Entries.OfType<CardDrawnEntry>().Count(e => e.Card.Owner == player);
            void Yes(string label, bool success) => Check(label, success ? 1 : 0, 1);
            var draw = PileType.Draw.GetPile(player);
            if (suite.EndsWith("-hits"))
            {
                var cut = await Add<FingerSwitch>(upgrade:true);
                var before = Hits();
                await ManualBalance(await Add<HitSound>());
                int block = Owner.Block;
                await ManualBalance(await Add<PenLift>(upgrade:true));
                Check("Vigor before cut",Owner.GetPowerAmount<VigorPower>(),8);
                Check("Pen lift gives eleven block",Owner.Block-block,11);
                Check("Free Skill gives ten BPM",Bpm,160);
                int n = Draws();
                await ManualBalance(cut);
                Check("Cut hits five times",Hits()-before,5);
                Check("Cut earns 100 Combo",ComboAmount,130);
                Check("Cut provides 20 Block via Hit Sound",Owner.Block-block,31);
                Check("Cut draws once",Draws()-n,1);
                Check("Vigor consumed",Owner.GetPowerAmount<VigorPower>(),0);
                before = Hits();
                await ManualBalance(await Add<FingerSwitch>());
                Check("Following an Attack means three hits",Hits()-before,3);
                Check("No automatic refund",State.Energy,0);
                before = Hits();
                int combo=ComboAmount;
                await Play<Mmmmmmm>();
                Check("Seven random hits and the volley",Hits()-before,7+Combat.HittableEnemies.Count);
                Check("No blanket chart bonus",ComboAmount-combo,(Hits()-before)*20);
                Check("Chart attacks grant no blanket tempo",Bpm,160);
                return;
            }
            if (suite.EndsWith("-top"))
            {
                var hr = await Add<HardRockMod>(PileType.Discard,upgrade:true);
                var yomi = await Add<YomiYori>(PileType.Discard,upgrade:true);
                var read = await Add<SightRead>(upgrade:true);
                choices.Ordered.Enqueue(hr);
                choices.Ordered.Enqueue(yomi);
                await ManualBalance(read);
                Yes("Ordered top two",draw.Cards[0]==hr && draw.Cards[1]==yomi);
                int n=Hits(),en=State.Energy;
                await ManualBalance(await Add<SliderTick>());
                Check("Hard Rock from draw pile",Plays(hr),1);
                Check("Yomi replays",Plays(yomi),2);
                Check("Six hits in chain",Hits()-n,6);
                Check("All actual hits grant Combo",ComboAmount,150);
                Check("No costs during automatic sequence",State.Energy,en);
                Check("No BPM paid on automatic sequence",Bpm,160);
                return;
            }
            if (suite.EndsWith("-fire"))
            {
                await ManualBalance(await Add<BurningHeart>());
                var old = await Add<YomiYori>(PileType.Exhaust);
                int block=Owner.Block, before=Hits(), foes=Combat.HittableEnemies.Count;
                // Normal counts prior exhaust events this turn. Placing an old
                // card in the pile above did not generate an exhaust event.
                for(int i=0;i<5;i++) await CardCmd.Exhaust(_context, await Add<StrikePippi>());
                int requests=choices.Requests;
                await ManualBalance(await Add<ThroughTheFireAndFlames>());
                Check("Fire has no card picker",choices.Requests,requests);
                Check("Fire counts the five exhaust events",Hits()-before,6*foes);
                Check("Per-enemy combo",ComboAmount,30+120*foes);
                Check("Block from five exhausts",Owner.Block-block,25);
                Check("BPM from five exhausts",Bpm,250);
                choices.Preferred=old;
                await ManualBalance(await Add<Replay>());
                Check("Replay chooses an exhausted attack",old.Pile==State.Hand?1:0,1);
                Check("Replay does not play the attack",Plays(old),0);
                Check("Retrieval is not another exhaust",Owner.Block-block,25);
                Check("Replay gives only Skill BPM",Bpm,260);
                await ManualBalance(old);
                Check("Recovered attack paid from reserve",Bpm,160);
                Check("Recovered Yomi has two hits",Hits()-before,6*foes+2);
                return;
            }
            if (suite.EndsWith("-combo"))
            {
                int before = Hits();
                await ManualBalance(await Add<Jump>());
                Check("Pay 30 then hit once",ComboAmount,20);
                Yes("Cannot use a second Jump below 30",!(await Add<Jump>()).CanPlay());
                await ManualBalance(await Add<ComboX2>());
                Check("Combo x2 returns the payment",ComboAmount,90);
                Check("Two separate strikes",Hits()-before,3);
                int n=Draws();
                await ManualBalance(await Add<ComboX2>());
                Check("Cannot return the same payment twice",ComboAmount,130);
                Check("Refund does not earn a second draw",Draws()-n,1);
                await ManualBalance(await Add<Jump>());
                await AdvanceBalance();
                int old=ComboAmount;
                await ManualBalance(await Add<ComboX2>());
                Check("Refund expires between turns",ComboAmount-old,40);
                return;
            }
            if (suite.EndsWith("-songs"))
            {
                foreach (bool up in new[] { false, true })
                {
                    foreach (var card in draw.Cards.OfType<BeatmapCard>().ToArray()) await CardPileCmd.Add(card,PileType.Discard);
                    var a=await Add<KyouranHeyKids>(PileType.Draw);
                    var dup=await Add<KyouranHeyKids>(PileType.Draw);
                    var b=await Add<TowerOfHeaven>(PileType.Draw);
                    choices.Preferred=a;
                    int energy=State.Energy;
                    var select=await Add<SongSelect>(upgrade:up);
                    await ManualBalance(select);
                    Yes("Two distinct songs", a.Pile == State.Hand && b.Pile == State.Hand && dup.Pile==draw);
                    Check("Selection does not auto-play",Plays(a)+Plays(b),0);
                    Check("Song Select spends one energy",energy-State.Energy,1);
                    Yes("Only Select+ retains both choices",a.ShouldRetainThisTurn == up && b.ShouldRetainThisTurn == up);
                    Yes("Song Select exhausts",select.Pile?.Type == PileType.Exhaust);
                    if (!up)
                    {
                        int n=Draws();
                        await ManualBalance(b);
                        await ManualBalance(a);
                        Check("Two draws plus the switch",Draws()-n,3);
                        await EmptyHand();
                    }
                }
                return;
            }
            if (suite.EndsWith("-spend"))
            {
                await ManualBalance(await Add<ComboBreak>());
                await ManualBalance(await Add<NewCombo>());
                Check("Raise 30 to 100", ComboAmount,100);
                int block = Owner.Block, bpm = Bpm;
                await ManualBalance(await Add<ScorePush>());
                Check("Paid 50 Combo",ComboAmount,50);
                Check("Payment earns guard", Owner.Block-block,15);
                Check("Convert Combo to BPM", Bpm-bpm,110);
                await ManualBalance(await Add<Jump>());
                Check("Second payment earns guard again",Owner.Block-block,30);
                await ManualBalance(await Add<ComboX2>());
                Check("Refunds both payments",ComboAmount,160);
                return;
            }
            if (suite.EndsWith("-airman"))
            {
                var airman = await Add<CantDefeatAirman>();
                Check("Airman costs Energy",airman.EnergyCost.GetAmountToSpend(),1);
                int hits = Hits();
                await Play(airman);
                Yes("Survivor puts Airman on top",State.DrawPile.Cards.FirstOrDefault()==airman);
                Check("Survivor received two attacks",Hits()-hits,2);
                var cheap = await Add<StrikePippi>(PileType.Discard);
                var high = await Add<YomiYori>(PileType.Discard);
                var combo=ComboAmount;
                await ManualBalance(await Add<MouIiKai>());
                Check("Highest-cost Attack plays",Plays(high),1);
                Check("Cheaper Attack stays in discard",Plays(cheap),0);
                Check("Pay 50 then hit twice",ComboAmount,combo-10);
                return;
            }
            if (suite.EndsWith("-preview"))
            {
                var jump = await Add<FullScreenJump>();
                await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,200-Bpm,Owner,null);
                await PlayerCmd.SetEnergy(1, player);
                var text = PlainCardText(jump.GetDescriptionForPile(PileType.Hand, Enemy));
                Yes("Preview has two hits below 200 Combo",text.Contains("点伤害2次") || text.Contains("enemies 2 times"));
                Check("Preview is free", Bpm, 200);
                var n=Hits();
                await ManualBalance(jump);
                Check("Two hits per target after covering shortfall",Hits()-n,2*Combat.HittableEnemies.Count);
                Check("Exactly one reserve spent",Bpm,150);
                var skill=await Add<DefendPippi>();
                choices.Preferred=skill;
                await Play<Quaver>();
                Check("Selected Skill is free", skill.EnergyCost.GetWithModifiers(CostModifiers.All),0);
                Check("Skill printed cost paid and +10 BPM",Bpm,140);
                await ManualBalance(skill);
                Check("Granted free card consumes no BPM",Bpm,150);
                return;
            }
            if (suite.EndsWith("-double"))
            {
                var speed=await Add<HandSpeed>();
                await ManualBalance(await Add<Combo>());
                await ManualBalance(speed);
                int before=Draws();
                await ManualBalance(await Add<DoubleTimeMod>());
                Check("Double Time then Skill gain",Bpm,310);
                Check("Double Time draws its printed two",Draws()-before,2);
                await ManualBalance(await Add<YomiYori>());
                Check("Missing one Energy paid in BPM",Bpm,260);
                Check("All three base Energy spent",State.Energy,0);
                return;
            }
            throw new ArgumentException(suite);
        }
    }
}
