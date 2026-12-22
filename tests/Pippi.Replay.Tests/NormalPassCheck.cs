using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyNormalPass(string suite,bool light)
        {
            void Yes(string s,bool b)=>Check(s,b?1:0,1);
            ReportLine($"Relic catalogue: {ModelDb.All.OfType<PippiRelic>().Count()}.");
            int Hits()=>CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().Count(e=>e.Dealer==Owner && e.Receiver.Side!=Owner.Side);
            async Task ResetTempo(int dest)
            {
                if(Bpm!=dest) await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,dest-Bpm,Owner,null);
            }
            if(suite.EndsWith("-core"))
            {
                await ResetTempo(120); SetReviewedCombo(0);
                var guard=await Add<DefendPippi>();
                var displayed=guard.DynamicVars.Block.IntValue;
                var block=Owner.Block;
                await Play(guard);
                Check("No hidden progression on baseline shield",Owner.Block-block,displayed);
                Yes("obsolete rhythm marker absent",!Owner.HasPower<RhythmPower>());
                var multi=await Add<FullScreenJump>();
                int hits=Hits(),combo=ComboAmount;
                await Play(multi);
                int dealt=Hits()-hits;
                Yes("Actual attack contacts",dealt>0);
                Check("Native automatic attack pays Combo by contact only in Normal",ComboAmount-combo,light?10:20*dealt);
                await ResetTempo(light?600:620);
                var expensive = await Add<ImageMaterial>();
                if (!light) Yes("High BPM leaves actual card prices intact",expensive.EnergyCost.GetWithModifiers(CostModifiers.All)>0);
                if(!light)
                {
                    var any=await Add<BreakSection>();Check("Skill price unchanged",any.EnergyCost.GetWithModifiers(CostModifiers.All),any.EnergyCost.Canonical);
                    var x=await Add<MegaCrit.Sts2.Core.Models.Cards.Whirlwind>();
                    Yes("The energy pool is not empty for the X test",State.Energy>0);
                    Check("Reserve does not turn X into zero",x.EnergyCost.GetAmountToSpend(),State.Energy);
                    await PowerCmd.Remove<DexterityPower>(Owner);
                    block=Owner.Block;guard=await Add<DefendPippi>();
                    await Play(guard);Check("Peak BPM adds no growth shield",Owner.Block-block,guard.DynamicVars.Block.IntValue);
                    await ResetTempo(599);Yes("No 600 tier in card cost",expensive.EnergyCost.GetWithModifiers(CostModifiers.All)>0);
                }
                return;
            }
            if(suite.EndsWith("-songs"))
            {
                int en=State.Energy, block=Owner.Block;
                await Play<TowerOfHeaven>();
                Check("First track: no Energy bonus",State.Energy,en);
                await Play<TowerOfHeaven>();
                Check("Same song: no Energy bonus",State.Energy,en);
                SetReviewedCombo(0); await ResetTempo(120); // Isolate switching from native Combo energy and high-BPM draw.
                await Play<AngeDuBlancPur>();
                Check("First visit to another song",State.Energy-en,light?0:1);
                await EmptyHand(); SetReviewedCombo(0); await ResetTempo(120);
                await Play<TowerOfHeaven>();
                Check("Return to a played track gives no Energy",State.Energy-en,light?0:1);
                if(!light) Check("Repeat visit still draws a card",State.Hand.Cards.Count,1);
                var a=await Add<Uta>(PileType.Exhaust);
                var b=await Add<RuleCut>(PileType.Exhaust);
                var plain=await Add<DefendPippi>(PileType.Exhaust);
                if (!light) choices.Preferred = b;
                await Play<Circles>();
                if(!light)
                {
                    Yes("Choose one exhausted chart",a.Pile?.Type==PileType.Exhaust && b.Pile?.Type==PileType.Hand);
                    Yes("Non-chart stays exhausted",plain.Pile?.Type==PileType.Exhaust);
                }
                await EmptyHand();
                await Play<SoundChimera>();
                await Play<TowerOfHeaven>();
                var attack=await Add<StrikePippi>();
                string desc=attack.GetDescriptionForPile(PileType.Hand,Enemy);
                if(!light)Yes("Chimera replaces the hit count in the strike damage line",
                    !desc.Contains("Chimera", StringComparison.OrdinalIgnoreCase) &&
                    (PlainCardText(desc).Contains("点伤害2次") || PlainCardText(desc).Contains("damage 2 times")));
                int before=Hits(); await Play(attack);
                Check("First attack gets extra hit",Hits()-before,2);
                var second=await Add<StrikePippi>(); before=Hits();await Play(second);
                Check("Chimera persists only in Normal",Hits()-before,light?1:2);
                return;
            }
            if(suite.EndsWith("-relics"))
            {
                await RelicCmd.Obtain<Mouse>(player);await RelicCmd.Obtain<TabletStylus>(player);
                await RelicCmd.Obtain<WootingKeyboard>(player);
                await ResetTempo(120);SetReviewedCombo(0);
                int energy=State.Energy, before=Hits();
                for(int i=0;i<4;i++)await Play<StrikePippi>();
                Check("Mouse: 4 native single-hit attacks",Hits()-before,4);
                Check("Mouse returns energy only in Normal",State.Energy-energy,light?0:1);
                // The starter relic already reached 150 BPM before acquisition. Only NEW peaks pay.
                int st=Owner.GetPowerAmount<StrengthPower>(), dx=Owner.GetPowerAmount<DexterityPower>();energy=State.Energy;
                await ResetTempo(345);
                Check("Normal keyboard counts each hundred, Light only 260",State.Energy-energy,light?1:2);
                if(!light)
                {
                    Check("New 50-BPM peaks give Strength with stylus",Owner.GetPowerAmount<StrengthPower>()-st,3);
                    Check("New 50-BPM peaks also give Dexterity",Owner.GetPowerAmount<DexterityPower>()-dx,3);
                }
                return;
            }
            if(suite.EndsWith("-older"))
            {
                await ResetTempo(120); SetReviewedCombo(0); await EmptyHand();
                for(int i=0;i<3;i++) await Add<DefendPippi>(PileType.Exhaust);
                await Add<FirstStorm>(PileType.Exhaust); await Add<Uta>(PileType.Exhaust);
                int before=Hits();await Play<Reupload>();
                Check("Reupload counts all five cards once, even Beatmaps",Hits()-before,6);
                await PowerCmd.Apply<WeakPower>(_context,Enemy,2,Owner,null);
                await PowerCmd.Apply<VulnerablePower>(_context,Enemy,2,Owner,null);
                await PowerCmd.Apply<PoisonPower>(_context,Enemy,3,Owner,null);
                int debuffs=Enemy.Powers.Where(p=>p.TypeForCurrentAmount==MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff).Select(p=>p.Id).Distinct().Count();
                Yes("Fixture has at least three debuffs",debuffs>=3);
                before=Hits();await Play<ChordSnap>();Check("Chord snap uses every different debuff",Hits()-before,2+debuffs);
                await EmptyHand();
                for(int i=0;i<3;i++) await Add<BreakSection>();
                var tail=await Add<SliderTail>();int block=Owner.Block; await Play(tail);
                Check("Slider tail grants all three retained rewards",Owner.Block-block,tail.DynamicVars.Block.IntValue*3);
                int buffer=Owner.GetPowerAmount<BufferPower>();
                await Play<BreakSection>();Check("Rest section rewards another retained card",Owner.GetPowerAmount<BufferPower>()-buffer,1);
                await EmptyHand();await Play<HitSound>();
                var hs=Owner.GetPower<HitSoundPower>()!;
                before=Hits();block=Owner.Block;await Play<Reupload>();
                int allHits=Hits()-before;Yes("Native multi-hit uncapped",allHits>3);
                Check("Hit Sound grants guard on every contact",Owner.Block-block,allHits*hs.Amount);
                await ResetTempo(200);SetReviewedCombo(200);
                before=Hits();int foes=Combat.HittableEnemies.Count();await Play<FullScreenJump>();
                Check("200 Combo grants the third full-screen hit",Hits()-before,3*foes);
                await CreatureCmd.GainBlock(Owner,90,MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered,null);
                await Play<SalvageCombo>();block=Owner.Block;
                var salvage=Owner.GetPower<SalvageComboPower>()!;
                Check("Salvage icon represents one pending doubling",salvage.Amount,1);
                await salvage.BeforeSideTurnEnd(_context,CombatSide.Player,[Owner]);
                Check("Salvage doubles more than 50 guard",Owner.Block,2*block);
                return;
            }
            if(suite.EndsWith("-library"))
            {
                var stable=await RelicCmd.Obtain<OsuStable>(player);
                await EmptyHand();
                var first=await Add<FirstStorm>(PileType.Draw);
                var same=await Add<FirstStorm>(PileType.Draw);
                var another=await Add<Down>(PileType.Draw);
                var third=await Add<Uta>(PileType.Draw);
                await Play<TowerOfHeaven>();
                var fetched=State.Hand.Cards.OfType<BeatmapCard>().Where(c=>c is not TowerOfHeaven).ToArray();
                ReportLine("Library returned: "+string.Join(",",fetched.Select(c=>c.Id.Entry)));
                // Light can choose an existing deck tutorial rather than a generated fixture card.
                if(light) Check("Light fetches one different song",fetched.Length,1);
                else Check("Normal fetches each of the three fixture titles",new[]{first,same,another,third}
                    .Where(c=>c.Pile?.Type==PileType.Hand).Select(c=>c.Id).Distinct().Count(),3);
                Yes("Duplicate title not both drawn by library",first.Pile?.Type!=PileType.Hand || same.Pile?.Type!=PileType.Hand);
                return;
            }
            if(suite.EndsWith("-ancients"))
            {
                await RelicCmd.Obtain<Pippi.PippiCode.Ancients.DrumRoll>(player);
                SetReviewedCombo(0);
                int start=State.Energy;
                for(int i=0;i<6;i++){await EmptyHand();await Play<DefendPippi>();}
                Check("Normal Drum Roll repeats every three plays",State.Energy-start,light?0:8);
                await RelicCmd.Obtain<Pippi.PippiCode.Ancients.JudgmentLine>(player);
                await CreatureCmd.GainBlock(Owner,20,MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered,null);
                int hp=Enemy.CurrentHp;
                await DamageCmd.Attack(4).FromMonster(Enemy.Monster!).WithNoAttackerAnim().WithHitCount(2).Execute(_context);
                Check("Fully blocked enemy return stroke",hp-Enemy.CurrentHp,8);
                return;
            }
            if(suite.EndsWith("-queue"))
            {
                // Isolate the intended pile from the real switch-draw, which runs before the card.
                for(int i=0;i<4;i++)await Add<DefendPippi>(PileType.Draw);
                var a=await Add<StrikePippi>(PileType.Discard);
                var b=await Add<StrikePippi>(PileType.Discard);
                var c=await Add<StrikePippi>(PileType.Discard);
                SetReviewedCombo(250); await Play<MouIiKai>();
                Check("Play a single discard attack",Plays(a)+Plays(b)+Plays(c),1);
                await EmptyHand();
                await Play<Padoru>(true);
                if(!light)
                {
                    var gifts=State.Hand.Cards.OfType<BeatmapCard>().Where(c=>c.IsUpgraded && c.DeckVersion==null).ToArray();
                    Check("Three distinct upgraded chart gifts",gifts.Select(c=>c.Id).Distinct().Count(),3);
                    Yes("Padoru cannot generate itself",gifts.All(c=>c is not Padoru));
                    Yes("Only common charts",gifts.All(c=>c.Rarity==CardRarity.Common));
                    Yes("Gifts keep their own costs",gifts.All(c=>c.EnergyCost.GetWithModifiers(CostModifiers.Local)==c.EnergyCost.GetWithModifiers(CostModifiers.None)));
                }
                return;
            }
            // Real native play pipeline for each of the 32 cards. Negative tests above
            // separately check mode boundaries, triggers and resource accounting.
            var group=int.Parse(suite.Split('-').Last());
            var music=ModelDb.All.OfType<SetlistCard>().OrderBy(c=>c.Id.Entry,StringComparer.Ordinal).ToArray();
            foreach(var model in music.Skip(group*8).Take(8))
            {
                await EmptyHand(); await Add<DefendPippi>(PileType.Hand); await Add<StrikePippi>(PileType.Draw);
                if(!light){await ResetTempo(300);SetReviewedCombo(600);}
                var card=Combat.CreateCard(model,player);
                await CardPileCmd.AddGeneratedCardToCombat(card,PileType.Hand,player);
                await Play(card);
                Yes(model.Id+" completed a real play",Plays(card)>=1 && Owner.IsAlive);
            }
        }
    }
}
