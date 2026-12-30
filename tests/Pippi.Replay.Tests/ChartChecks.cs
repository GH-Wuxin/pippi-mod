using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Stream = Pippi.PippiCode.Cards.Stream;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task VerifyCharts(string suite, bool light)
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "setlist turn");
            var all=ModelDb.All.OfType<PippiCard>().OrderBy(c=>c.Id.Entry).ToArray();
            Check("registered cards",all.Length,161);
            Check("beatmaps",all.OfType<BeatmapCard>().Count(),49);
            Check("new songs",all.OfType<SetlistCard>().Count(),32);
            Check("starting deck",player.Deck.Cards.OfType<PippiCard>().Count(),12);
            Check("innate tutorial",State.Hand.Cards.OfType<NewBeginnings>().Count(),1);
            Check("starting circles!",player.Deck.Cards.OfType<Circles>().Count(),1);
            if (suite.EndsWith("-starter-cycle"))
            {
                await VerifyStarterCycle();
                return;
            }
            if (suite.EndsWith("-starter"))
            {
                await VerifySongStarter(light);
                return;
            }
            if (light)
            {
                foreach(var (rank,count,music) in new[]{(CardRarity.Common,43,15),(CardRarity.Uncommon,70,17),(CardRarity.Rare,38,15)})
                {
                    Check("Count "+rank,all.Count(c=>c.Rarity==rank),count);
                    Check("Songs "+rank,all.OfType<BeatmapCard>().Count(c=>c.Rarity==rank),music);
                }
                Check("single reward cards", all.Count(c=>c is not PartyCard && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare),144);
                Check("cards by type",all.Count(c=>c.Type==CardType.Attack),50);
                Check("skills",all.Count(c=>c.Type==CardType.Skill),73);
                Check("powers",all.Count(c=>c.Type==CardType.Power),36);
            }
            if (suite.EndsWith("forms"))
            {
                if (!light)
                {
                    var commons = all.Where(c => c.Rarity == CardRarity.Common).ToArray();
                    Check("Normal common pool", commons.Length, 47);
                    foreach (var card in commons)
                    {
                        var expected = card switch
                        {
                            Jump or EndingSpike or BonusPp or PenLift or Warmup or NewCombo => 0,
                            Lionheart or BreakSection or FullScreenJump or HighAr or KiaiTime or SpeedChange or HitWindow => 2,
                            _ => 1
                        };
                        Check("printed cost "+card.Id,card.EnergyCost.Canonical,expected);
                    }
                }
                foreach (var source in all)
                {
                    var mutable=player.RunState.CreateCard(source,player);
                    for (int i=0;i<2;i++)
                    {
                        if(i>0 && mutable.IsUpgradable) CardCmd.Upgrade(mutable);
                        var text=mutable.GetDescriptionForPile(PileType.Deck,Enemy);
                        Check("text "+source.Id+" "+i,string.IsNullOrWhiteSpace(text) || text.Contains('{') || text.Contains(".lightDescription") || text.Contains("攻技攻") || text.Contains("MISSING") ? 0:1,1);
                        string cost = mutable.EnergyCost.CostsX ? "X" : mutable.EnergyCost.GetWithModifiers(CostModifiers.Local).ToString();
                        Check("X cost for " + source.Id + " " + i, mutable.EnergyCost.CostsX ? 1 : 0,
                            source is Marathon or LongStreamPractice || !light && source is StreamAttack ? 1 : 0);
                        ReportLine($"CARD {source.GetType().Name} {i} {cost} {mutable.Type} {mutable.Rarity} {mutable.Title} {text.Replace('\n',' ')}");
                    }
                    if (source is BeatmapCard)
                    {
                        var track="res://Pippi/audio/beatmaps/"+source.Id.Entry.Substring(6).ToLowerInvariant()+".ogg";
                        Check("music "+track, ResourceLoader.Load<AudioStreamOggVorbis>(track)?.GetLength()>0 ? 1 :0,1);
                    }
                }
                return;
            }
            await EmptyHand();
            foreach(var mob in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.GainMaxHp(mob,15000);
                await CreatureCmd.Heal(mob,15000);
                await PowerCmd.Remove<VulnerablePower>(mob);
                await PowerCmd.Remove<ImbalancedPower>(mob);
                await CreatureCmd.LoseBlock(_context,mob,mob.Block,null);
            }
            await PowerCmd.Remove<StrengthPower>(Owner);
            await PowerCmd.Remove<DexterityPower>(Owner);
            await PowerCmd.Remove<FrailPower>(Owner);
            await PowerCmd.Remove<WeakPower>(Owner);
            if (suite.EndsWith("-tsukinami"))
            {
                await VerifyTsukinami(light);
                return;
            }
            if (suite.Contains("-charts-140-"))
            {
                await Verify140(suite, light);
                return;
            }
            if (suite.Contains("-charts-performer-"))
            {
                await VerifyPerformer(suite, light, all);
                return;
            }
            if (suite.Contains("-charts-motion-"))
            {
                await VerifyCardMotion(suite, light);
                return;
            }
            if (suite.Contains("-charts-flow-"))
            {
                await VerifyFlow(suite);
                return;
            }
            if (suite.EndsWith("-setlist-chain"))
            {
                await VerifySetlistChain();
                return;
            }
            await PlayerCmd.GainEnergy(30,player);
            if (suite.Contains("-charts-light40-")) { await VerifyLight40(suite); return; }
            if (suite.Contains("-charts-short-")) { await VerifyShortCards(suite); return; }
            if (suite.Contains("-charts-links-")) { await VerifySongLinks(suite); return; }
            if (suite.Contains("-charts-normalpass-")) { await VerifyNormalPass(suite, light); return; }
            if (suite.Contains("-charts-noon-")) { await VerifyNoonCards(suite); return; }
            if (suite.Contains("-charts-experience-")) { await VerifyExperience29(suite); return; }
            if (suite.Contains("-charts-three-")) { await VerifyThreeLightCards(suite, light); return; }
            if (suite.Contains("-charts-r3char-")) { await CheckCharacterR3(suite); return; }
            if (suite.Contains("-charts-r2-"))
            {
                await CheckResourcesR2(suite);
                return;
            }
            SetReviewedCombo(0);
            if (suite.EndsWith("bonus"))
            {
                var circles = await Add<Circles>();
                Check("Circles costs one in both modes", circles.EnergyCost.GetWithModifiers(CostModifiers.Local), 1);
                for (int i = 0; i < 2; i++)
                {
                    var tutorial = await Add<NewBeginnings>();
                    if (i > 0) CardCmd.Upgrade(tutorial);
                    if (Bpm != BpmPower.StartingBpm)
                        await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, BpmPower.StartingBpm - Bpm, Owner, null);
                    SetReviewedCombo(0);
                    int tempo = Bpm;
                    await ManualBalance(tutorial);
                    Check("bonus BPM " + i, Bpm - tempo, light ? 5 : 10);
                    Check("bonus Combo " + i, ComboAmount, 0);
                }
                return;
            }
            if(suite.EndsWith("sequence"))
            {
                int block=Owner.Block;
                var song=await Play<NewBeginnings>();
                Check("opener gives no switch Block",Owner.Block,block);
                await Play<Circles>();
                Check("2 fixed block",Owner.Block,block+2);
                Check("recover tutorial",song.Pile?.Type==PileType.Hand ? 1:0,1);
                await Play(song);
                Check("second change",Owner.Block,block+4);
                await Play<NewBeginnings>();
                Check("same song",Owner.Block,block+4);
                await EmptyHand();
                await Play<KeySequence>();
                int e=State.Energy;
                block=Owner.Block;
                await Play<Combo>();
                await Play<NewBeginnings>();
                await Play<Circles>();
                Check("ZXZ energy",State.Energy-e,1);
                Check("ZXZ shield plus song",Owner.Block-block,7);
                await Play<DefendPippi>();
                await Play<StrikePippi>();
                Check("overlapping sequence",State.Energy-e,2);
                await EmptyHand();
                await Play<TempoBrake>();
                Check("tempo pays 40 and six Skills give 30",Bpm,130);
                await Play<SalvageCombo>();
                Check("mix grants 7 before double",Owner.Block-block,39);
                return;
            }
            if(suite.EndsWith("pay"))
            {
                int start=Owner.Block;
                await Play<TempoBrake>();
                Check("brake gains 15",Owner.Block-start,15);
                await Play<SalvageCombo>();
                Check("before end",Owner.Block-start,22);
                await HookEndForCharts();
                Check("44 including existing block",Owner.Block,2*(start+22));
                await EmptyHand();
                await Play<BreakSection>();
                var strike=await Add<StrikePippi>();
                await Play<BurningHeart>();
                await Play<BreakSection>();
                await Play<BpFifty>();
                var kiai=await Play<KiaiTime>();
                Check("Kiai exhausted",kiai.Pile?.Type==PileType.Exhaust ? 1:0,1);
                int hp=Combat.HittableEnemies.Sum(c=>c.CurrentHp);
                await CardCmd.Exhaust(_context,strike);
                Check("Kiai reacts to a hand exhaust",hp-Combat.HittableEnemies.Sum(c=>c.CurrentHp),4);
                Check("pp from self and hand",CardPp(),6);
                hp=Combat.HittableEnemies.Sum(c=>c.CurrentHp);
                var song=await Play<NewBeginnings>();
                Check("played song exhausts",song.Pile?.Type==PileType.Exhaust ? 1:0,1);
                Check("Kiai reacts once to a played song exhausting",hp-Combat.HittableEnemies.Sum(c=>c.CurrentHp),4);
                return;
            }
            if(suite.EndsWith("hits"))
            {
                var target=Enemy;
                int before=target.CurrentHp;
                await Play<CrossScreen>();
                await Play<Combo>();
                Check("extra hit only",before-target.CurrentHp,24);
                Check("one printed gain and two Attacks",ComboAmount,70);
                SetReviewedCombo(0);
                await Play<Burst>();
                await Play<HitSound>();
                before=target.CurrentHp;
                int blocks=0;
                int baseBlock=Owner.Block;
                void OnBlock(int prior,int after)
                {
                    if (after > prior) blocks++;
                }
                Owner.BlockChanged+=OnBlock;
                try { await Play<Stream>(); }
                finally { Owner.BlockChanged-=OnBlock; }
                Check("3 5 7 9",before-target.CurrentHp,24);
                Check("Hit Sound guard every two hits",blocks,2);
                Check("Hit Sound total",Owner.Block-baseBlock,2);
                SetReviewedCombo(0);
                await EmptyHand();
                for(int i=0;i<4;i++)await Add<DefendPippi>();
                choices.Count=4;
                before=target.CurrentHp;
                await Play<ThroughTheFireAndFlames>();
                Check("8 10 12 14 16",before-target.CurrentHp,60);
                for(int i=0;i<4;i++)await Add<DefendPippi>();
                int shield=Owner.Block;
                var box=await Play<BoxSelect>();
                Check("four burns 16 block",Owner.Block-shield,16);
                Check("Through the Fire + four burns 80 combo",ComboAmount,90);
                Check("box returns to discard",box.Pile?.Type==PileType.Discard ? 1:0,1);
                choices.Count=null;
                return;
            }
            if (suite.EndsWith("cycle"))
            {
                await Play<YuuakuNoInori>();
                var song=await Play<NewBeginnings>();
                var heat=await Play<HeatAbnormal>();
                Check("Prayer recovers New Beginnings",song.Pile?.Type==PileType.Hand ? 1:0,1);
                await Play(song);
                Check("Heat deleted instead of returned",heat.Pile==null ? 1:0,1);
                await Play<Circles>();
                Check("New Beginnings recovered again",song.Pile?.Type==PileType.Hand ? 1:0,1);
                Check("Circles cannot return Heat",heat.Pile==null ? 1:0,1);
                var air=await Play<CantDefeatAirman>();
                Check("Survivor puts Airman on top",PileType.Draw.GetPile(player).Cards.FirstOrDefault()==air ? 1:0,1);
                await Play<NoFailMod>();
                Check("No Fail duration",Owner.GetPowerAmount<NoFailModPower>(),2);
                Check("deleted card excluded",PileType.Exhaust.GetPile(player).Cards.OfType<NoFailMod>().Count(),0);
                return;
            }
            if(suite.EndsWith("guard"))
            {
                await Play<HalfTimeMod>();
                await Play<PenDefense>();
                var attacker=Enemy;
                int hp=attacker.CurrentHp;
                int shield=Owner.Block;
                await DamageCmd.Attack(4).FromMonster(attacker.Monster!).WithNoAttackerAnim().WithHitCount(2).Execute(_context);
                Check("Half Time does not preserve Block on two fully blocked hits",shield-Owner.Block,8);
                Check("one counter per attack",hp-attacker.CurrentHp,10);
                await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                int selfHp = Owner.CurrentHp;
                await DamageCmd.Attack(4).FromMonster(attacker.Monster!).WithNoAttackerAnim().Execute(_context);
                Check("Half Time reduces unblocked HP loss", selfHp - Owner.CurrentHp, 2);
                Check("taking HP damage does not count as a full parry",hp-attacker.CurrentHp,10);
                await Play<TheUnforgiving>();
                await WaitFor(()=>State.TurnNumber>1&&State.Phase==PlayerTurnPhase.Play,"The Unforgiving end");
                Check("parry expires",Owner.GetPowerAmount<ParryInkPower>(),0);
                Check("shell expires",Owner.GetPowerAmount<UnforgivingShellPower>(),0);
                return;
            }
            if(suite.EndsWith("costs"))
            {
                var ice=await Add<AngeDuBlancPur>();
                var material=await Add<ImageMaterial>();
                int Cost(CardModel card)=>card.EnergyCost.GetWithModifiers(CostModifiers.All);
                await Play<NewBeginnings>();
                await Play<Circles>();
                Check("hand cut once",Cost(ice),1);
                Check("material cut once",Cost(material),2);
                await Play<NewBeginnings>();
                Check("hand cut twice",Cost(ice),0);
                await CardPileCmd.Add(ice,PileType.Discard);
                await CardPileCmd.Add(ice,PileType.Hand);
                Check("redraw reset",Cost(ice),2);
                var fixedCard=await Add<StrikePippi>();
                choices.Preferred=fixedCard;
                await Play<AddToCollection>();
                Check("retain keyword",fixedCard.Keywords.Contains(CardKeyword.Retain)?1:0,1);
                await CardPileCmd.Add(fixedCard,PileType.Discard);
                await CardPileCmd.Add(fixedCard,PileType.Hand);
                Check("collection across piles",fixedCard.ShouldRetainThisTurn?1:0,1);
                await EmptyHand();
                await Play<Combo>();
                await Play<DefendPippi>();
                var final=await Add<Gumbarlzo>();
                Check("ready finisher glow",final.ShouldGlowGold?1:0,1);
                await Play(final);
                await Play<ScoreV2Mod>();
                Check("extra turn",Owner.GetPowerAmount<ScoreV2Power>(),1);
                return;
            }
            if(suite.EndsWith("payments"))
            {
                await Play<SpunOutMod>();
                await Play<SlashAlt>();
                int hp=Enemy.CurrentHp;
                await Play<Quaver>();
                Check("quaver draws three",State.Hand.Cards.Count,3);
                Check("quaver spends 20 then gains 5",Bpm,125);
                Check("spun out one payment",hp-Enemy.CurrentHp,5);
                await Play<ComboBreak>();
                SetReviewedCombo(170);
                int block=Owner.Block;
                await Play<ScorePush>();
                Check("convert whole groups",ComboAmount,20);
                Check("one shield per payment",Owner.Block-block,5);
                Check("three groups grant 60 plus Skill income",Bpm,190);
                await Play<ComboX2>();
                Check("refund spent combo and gain 10",ComboAmount,180);
                await Play<NumberOne>();
                SetReviewedCombo(90);
                hp=Enemy.CurrentHp;
                await Play<NewCombo>();
                Check("Held Combo predating Number One does not count",hp-Enemy.CurrentHp,0);
                await Play<NewCombo>();
                Check("recrossable",ComboAmount,70);
                await Play<NewCombo>();
                Check("Spending and returning to 100 is only 60 earned Combo",hp-Enemy.CurrentHp,0);
                await EmptyHand();
                await Play<NewCombo>();
                await Play<NewCombo>(upgrade:true);
                Check("First 110 genuinely earned Combo",hp-Enemy.CurrentHp,12);
                await EmptyHand();
                await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,20-Bpm,Owner,null);
                await Play<Quaver>();
                Check("pay exact balance then gain 5",Bpm,5);
                Check("empty meter remains",Owner.HasPower<BpmPower>()?1:0,1);
                await Play<Warmup>();
                Check("refill starts at five",Bpm,30);
                return;
            }
            if(suite.EndsWith("autoplay"))
            {
                await Play<AutopilotMod>();
                await Play<MuscleMemory>(upgrade:true);
                var strike=await Add<StrikePippi>();
                choices.Preferred=strike;
                await Play<CountIn>();
                Check("queue specific attack",PileType.Draw.GetPile(player).Cards[0]==strike?1:0,1);
                int hp=Combat.HittableEnemies.Sum(x=>x.CurrentHp);
                int shield=Owner.Block;
                await Play<NoTitle>();
                Check("two attack plays",Plays(strike),2);
                Check("attack damage",hp-Combat.HittableEnemies.Sum(x=>x.CurrentHp),12);
                Check("returns to top",PileType.Draw.GetPile(player).Cards[0]==strike?1:0,1);
                Check("Memory redirect grants no Block",Owner.Block-shield,0);
                var marked=await Add<NewBeginnings>(PileType.Exhaust);
                foreach(var x in PileType.Exhaust.GetPile(player).Cards.Where(x=>x!=marked).ToArray())
                    await CardPileCmd.Add(x,PileType.Discard);
                await Play<MapEditor>(upgrade:true);
                Check("chart upgrade",marked.IsUpgraded?1:0,1);
                Check("chart retain",marked.Keywords.Contains(CardKeyword.Retain)?1:0,1);
                return;
            }
            if(suite.EndsWith("turns"))
            {
                await Play<CinemaMod>();
                await Play<NoFailMod>();
                await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);
                for (var turn=1;turn<=4;turn++)
                {
                    await AdvanceBalance();
                    Check("Cinema carry "+turn, Owner.Block > 18 ? 1 : 0, turn <= 3 ? 1 : 0);
                    Check("No Fail "+turn,Owner.GetPowerAmount<NoFailModPower>(),Math.Max(0,2-turn));
                }
                return;
            }
            if (suite.EndsWith("live"))
            {
                var first=await Add<NewBeginnings>();
                await ManualBalance(first);
                int block=Owner.Block;
                await ManualBalance(await Add<Circles>());
                Check("manual tutorial returned", first.Pile?.Type==PileType.Hand?1:0,1);
                await ManualBalance(await Add<NewBeginnings>());
                Check("manual double switch",Owner.Block-block,4);
                await EmptyHand();
                await ManualBalance(await Add<KeySequence>());
                await ManualBalance(await Add<Combo>());
                await ManualBalance(await Add<DefendPippi>());
                int en=State.Energy;
                var end=await Add<EndingSpike>();
                Check("manual finisher lights up",end.ShouldGlowGold?1:0,1);
                await ManualBalance(end);
                Check("manual energy",State.Energy,en+1);
                await EmptyHand();
                await ManualBalance(await Add<YuuakuNoInori>());
                await ManualBalance(await Add<Uta>());
                await ManualBalance(await Add<HeatAbnormal>());
                await ManualBalance(await Add<OperationZenithfall>());
                return;
            }
            var group=int.Parse(suite.Split('-')[^1]);
            var pool=all.Where(c=>c is not PartyCard).ToArray();
            foreach(var source in pool.Skip(group*25).Take(25))
            {
                if (source is TheUnforgiving or ScoreV2Mod) continue;
                ReportLine("RUN "+source.Id.Entry);
                await EmptyHand();
                SetReviewedCombo(1100);
                if(Bpm<200) await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,240-Bpm,Owner,null);
                await Add<DefendPippi>();
                await Add<StrikePippi>();
                var c=Combat.CreateCard(source,player);
                await CardPileCmd.AddGeneratedCardToCombat(c,PileType.Hand,player);
                await Play(c);
                Check("resolved "+source.Id,Plays(c)>0 ? 1:0,1);
            }
        }
        private Task HookEndForCharts() => Owner.GetPower<ComboPower>()!.BeforeSideTurnEnd(_context,CombatSide.Player,[Owner]);
    }
}
