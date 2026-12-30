using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using Stream = Pippi.PippiCode.Cards.Stream;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task Verify140(string suite, bool light)
        {
            int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().Count(e=>e.Dealer==Owner);
            int Hp() => Combat.HittableEnemies.Sum(e=>e.CurrentHp);
            int Block() => Combat.HittableEnemies.Sum(e=>e.Block);
            void Yes(string s, bool valid) => Check(s,valid?1:0,1);
            async Task Tempo(int amount)
            {
                if (amount!=Bpm)
                    await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,amount-Bpm,Owner,null);
            }
            async Task Guard() => await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);
            await PlayerCmd.SetEnergy(12,player);
            await CreatureCmd.GainMaxHp(Owner,200);
            await CreatureCmd.Heal(Owner,200);
            // Preserve the starting Combo and progress toward the next Normal draw.
            if (!suite.EndsWith("-training")) SetReviewedCombo(0);
            switch (suite.Split('-')[^1])
            {
                case "training":
                {
                    foreach(var power in new PowerModel[]{ModelDb.Power<MarathonPower>(),ModelDb.Power<MarathonBlockPower>(),ModelDb.Power<LongStreamPracticePower>(),ModelDb.Power<NightcoreReservePower>()})
                        Yes("Icons " + power.Id, power.Icon.GetWidth()>0 && power.BigIcon.GetWidth()>0);
                    await CardPileCmd.RemoveFromCombat(State.AllCards.ToArray(),skipVisuals:true);
                    for(int i=0;i<24;i++)await Add<DefendPippi>(PileType.Draw);
                    async Task Spend(CardModel card, int x)
                    {
                        Yes("X cost "+card.Id,card.EnergyCost.CostsX);
                        await PlayerCmd.SetEnergy(x,player);
                        await ManualBalance(card);
                        Check("X energy remaining",State.Energy,0);
                    }
                    int startBlock=Owner.Block;
                    var zero=await Add<Marathon>();
                    await Spend(zero,0);
                    Yes("X=0 exhausts without effect",zero.Pile?.Type==PileType.Exhaust && !Owner.HasPower<MarathonPower>() && !Owner.HasPower<MarathonBlockPower>());
                    Check("X=0 no Block",Owner.Block,startBlock);
                    await Spend(await Add<LongStreamPractice>(),0);
                    Yes("X=0 no power",!Owner.HasPower<LongStreamPracticePower>());
                    await Spend(await Add<LongStreamPractice>(upgrade:true),0);
                    int unit=light?5:10;
                    Check("X=0+ promises one unit",Owner.GetPowerAmount<LongStreamPracticePower>(),unit);
                    await Spend(await Add<LongStreamPractice>(),2);
                    Check("X=2 stacks",Owner.GetPowerAmount<LongStreamPracticePower>(),3*unit);
                    startBlock=Owner.Block;
                    var race=await Add<Marathon>(upgrade:true);
                    await Spend(race,2);
                    Yes("Marathon exhaust",race.Pile?.Type==PileType.Exhaust);
                    int Duration() => light?Owner.GetPowerAmount<MarathonBlockPower>():Owner.GetPowerAmount<MarathonPower>();
                    int duration=light?6:2;
                    Check("Marathon duration",Duration(),duration);
                    Check("No instant Block",Owner.Block-startBlock,0);
                    Check("No instant draw",State.Hand.Cards.Count,0);
                    int bpm=Bpm,combo=ComboAmount;
                    for(int i=1;i<=duration+1;i++)
                    {
                        await Guard();
                        await AdvanceBalance();
                        int draw=State.Hand.Cards.Count;
                        ReportLine($"TRAINING turn={i} draw={draw} BPM={Bpm} Combo={ComboAmount}");
                        int earned=light?0:ComboAmount/100-combo/100;
                        Check("Draw including normal Combo "+i,draw,5+earned+(!light && i<=2?3:0));
                        Check("Marathon timer "+i,Duration(),Math.Max(0,duration-i));
                        if(light)Check("Marathon Block "+i,Owner.Block,i<=duration?11:0);
                        Check("Promised BPM "+i,Bpm-bpm,3*unit);
                        Check("Promised Combo "+i,ComboAmount-combo,6*unit);
                        bpm=Bpm;
                        combo=ComboAmount;
                        await EmptyHand();
                    }
                    return;
                }
                case "hits":
                {
                    int count=Combat.HittableEnemies.Count;
                    foreach (int amount in new[]{199,200,349,350})
                    {
                        SetReviewedCombo(amount);
                        var jump=await Add<FullScreenJump>(upgrade:amount%2==0);
                        int before=Hits();
                        int expected=amount>=(light?350:200)?3:2;
                        var shown=jump.GetDescriptionForPile(PileType.Hand,Enemy);
                        ReportLine($"JUMP {amount} {shown}");
                        if(light) Yes("Preview agrees at "+amount,shown.Contains(expected+"次")&&jump.ShouldGlowGold==(amount>=350));
                        await Play(jump);
                        Check("Full screen threshold "+amount,Hits()-before,count*expected);
                    }
                    if (!light) return;
                    SetReviewedCombo(0);
                    await Play<StrikePippi>();
                    Check("Attack Combo",ComboAmount,15);
                    await Play<Stream>();
                    Check("Stream four hits + attack",ComboAmount,90);
                    await Play<AFoolMoonNight>();
                    Check("Random moon three hits + attack",ComboAmount,150);
                    SetReviewedCombo(0);
                    await Play<TheBigBlack>();
                    Check("The Big Black per-target awards",ComboAmount,15+7*count*5);
                    SetReviewedCombo(0);
                    await PowerCmd.Remove<StrengthPower>(Owner);
                    foreach(var up in new[]{false,true})
                    {
                        int before=Hits(),hp=Hp();
                        await Play<TouchDeviceMod>(upgrade:up);
                        Check("Touch taps",Hits()-before,up?5:4);
                        Check("Touch total",hp-Hp(),up?40:32);
                    }
                    foreach(int amount in new[]{24,25,49,50})
                    {
                        SetReviewedCombo(amount);
                        var stream=await Add<StreamAttack>(upgrade:amount%2==0);
                        int before=Hits();
                        await Play(stream);
                        Check("Stream Attack "+amount,Hits()-before,amount/25);
                    }
                    return;
                }
                case "capriccio":
                case "encore":
                {
                    bool encore=suite.EndsWith("-encore");
                    await Play<SpunOutMod>();
                    await Play<SlashAlt>();
                    await RelicCmd.Obtain<WootingKeyboard>(player);
                    await CardPileCmd.RemoveFromCombat(State.Hand.Cards.Concat(PileType.Draw.GetPile(player).Cards).ToArray(),skipVisuals:true);
                    var deck=new List<CardModel>();
                    for(int i=0;i<12;i++)deck.Add(i%2==0?await Add<DefendPippi>(PileType.Draw):await Add<StrikePippi>(PileType.Draw));
                    await PowerCmd.Apply<DexterityPower>(_context,Owner,2,Owner,null);
                    var blue=await Add<CapriccioInBlue>(upgrade:encore);
                    Check("Blue cost",blue.EnergyCost.GetWithModifiers(CostModifiers.All),2);
                    Yes("Blue exhaust only before upgrade",blue.Keywords.Contains(CardKeyword.Exhaust)==!encore);
                    await Tempo(119);
                    Yes("Blue needs all four payments",!blue.CanPlay() && !Hook.ShouldPlay(Combat,blue,out _,AutoPlayType.Default));
                    await Tempo(120);
                    Yes("Blue plays at exactly 120 BPM",blue.CanPlay());
                    int energy=State.Energy, hp=Hp(), dex=Owner.GetPowerAmount<DexterityPower>();
                    if(encore)await Play(blue,extra:1);
                    else await ManualBalance(blue);
                    Check("Blue plays",Plays(blue),encore?2:1);
                    Check("Blue 120 BPM plus skill gain",Bpm,encore?10:5);
                    Check("Wooting grants one Energy",State.Energy-energy,encore?1:-1);
                    Check("Slash Alt triggers four times",State.Hand.Cards.Count,8);
                    Check("Spun Out triggers four times",hp-Hp(),4*5*Combat.HittableEnemies.Count);
                    Check("No old auto-play effect",deck.Sum(Plays),0);
                    Check("Temporary Dexterity",Owner.GetPowerAmount<CapriccioInBluePower>(),encore?24:12);
                    Check("Actual Dexterity",Owner.GetPowerAmount<DexterityPower>()-dex,encore?24:12);
                    var buff=Owner.GetPower<CapriccioInBluePower>()!;
                    Yes("Temporary Dexterity icons",buff.Icon.GetWidth()>0 && buff.BigIcon.GetWidth()>0);
                    Yes("Temporary Dexterity source",buff.Title.GetFormattedText()==ModelDb.Card<CapriccioInBlue>().Title);
                    Yes("Blue destination",blue.Pile?.Type==(encore?PileType.Discard:PileType.Exhaust));
                    var ar=await Add<HighAr>();
                    await Face29(ar,suite.Contains("-english-")?"48 damage":"48点伤害","High AR counts four payments");
                    await Guard();
                    await AdvanceBalance();
                    Check("Temporary Dexterity removed",Owner.GetPowerAmount<CapriccioInBluePower>(),0);
                    Check("Other Dexterity retained",Owner.GetPowerAmount<DexterityPower>(),dex);
                    return;
                }
                case "memory":
                {
                    foreach(bool upgraded in new[]{false,true})
                    {
                        var memory=await Add<MuscleMemory>(upgrade:upgraded);
                        int energy=State.Energy;
                        await ManualBalance(memory);
                        Check("Memory cost",energy-State.Energy,upgraded?0:1);
                        int before=Owner.Block;
                        var hit=await Play<StrikePippi>();
                        Yes("Auto attack on top",PileType.Draw.GetPile(player).Cards.FirstOrDefault()==hit);
                        Check("No Block with either print",Owner.Block-before,0);
                    }
                    return;
                }
                case "targets":
                {
                    var ordered=Combat.HittableEnemies.OrderBy(e=>e.GetCreatureNode()!.GlobalPosition.X).ToArray();
                    var left=ordered.First();
                    var right=ordered.Last();
                    Yes("Two enemy fixture",ordered.Length==2);
                    foreach(bool up in new[]{false,true})
                    {
                        var aim=await Add<Overaim>(upgrade:up);
                        int primary=left.CurrentHp,other=right.CurrentHp,hp=Owner.CurrentHp;
                        await CardCmd.AutoPlay(_context,aim,left);
                        Check("Primary damage",primary-left.CurrentHp,up?48:32);
                        Check("Right-side damage",other-right.CurrentHp,up?24:16);
                        Check("No recoil",Owner.CurrentHp,hp);
                        await Guard();
                        aim=await Add<Overaim>(upgrade:up);
                        await CardCmd.AutoPlay(_context,aim,right);
                        Check("Rightmost recoil ignores Block",hp-Owner.CurrentHp,8);
                        await PowerCmd.Apply<WeakPower>(_context,left,1,Owner,null);
                        primary=left.CurrentHp;
                        other=right.CurrentHp;
                        await Play<SideToSide>(upgrade:up);
                        Check("Left end",primary-left.CurrentHp,up?14:10);
                        Check("Right end",other-right.CurrentHp,up?14:10);
                        Check("No transfer of Weak",right.GetPowerAmount<WeakPower>(),0);
                        int before=Hp();
                        await Play<DoubleNote>(upgrade:up);
                        Check("Double Note",before-Hp(),up?20:16);
                        var lockBefore=Enemy.GetPowerAmount<StrengthPower>();
                        await Play<Fingerlock>(upgrade:up);
                        Check("Strength lost",lockBefore-Enemy.GetPowerAmount<StrengthPower>(),up?4:3);
                        SetReviewedCombo(100);
                        before=Hp();
                        var yomi=await Play<YomiYori>(upgrade:up);
                        Check("Yomi Yori",before-Hp(),up?72:56);
                        Yes("Yomi retains exhaust",yomi.Pile?.Type==PileType.Exhaust);
                        SetReviewedCombo(0);
                    }
                    return;
                }
                case "stack":
                {
                    await EmptyHand();
                    for(int i=0;i<12;i++)await Add<DefendPippi>(PileType.Draw);
                    await PlayerCmd.SetEnergy(2,player);
                    await ManualBalance(await Add<Marathon>(upgrade:true));
                    await PlayerCmd.SetEnergy(1,player);
                    await ManualBalance(await Add<Marathon>());
                    Check("Each play has its own timer",light?Owner.Powers.OfType<MarathonBlockPower>().Count():Owner.Powers.OfType<MarathonPower>().Count(),2);
                    for(int turn=1;turn<=(light?5:3);turn++)
                    {
                        await Guard();
                        await AdvanceBalance();
                        if(light)
                        {
                            Check("Mixed upgrades Block "+turn,Owner.Block,turn<=2?20:turn<=4?11:0);
                            Check("No extra draw "+turn,State.Hand.Cards.Count,5);
                            Check("Remaining Block timers "+turn,Owner.Powers.OfType<MarathonBlockPower>().Count(),turn<2?2:turn<4?1:0);
                        }
                        else
                        {
                            Check("Mixed upgrades draw "+turn,State.Hand.Cards.Count,turn==1?10:turn==2?8:5);
                            Check("Remaining draw timers "+turn,Owner.Powers.OfType<MarathonPower>().Count(),turn==1?1:0);
                        }
                        await EmptyHand();
                    }
                    await PlayerCmd.SetEnergy(4,player);
                    await Play<Marathon>();
                    Check("Auto X does not borrow energy",State.Energy,4);
                    Yes("Auto X has no effect",!Owner.HasPower<MarathonPower>() && !Owner.HasPower<MarathonBlockPower>());
                    return;
                }
                case "fire" or "firefast" or "firelarge" or "fireinstant":
                    await VerifyFirePlayback(suite, light);
                    return;
                case "firewarm":
                    await VerifyFirePlayback(suite, light);
                    await VerifyFirePlayback(suite, light);
                    return;
                case "burn":
                {
                    foreach (bool up in new[]{false,true})
                    {
                        await CardPileCmd.RemoveFromCombat(State.AllCards.ToArray(),skipVisuals:true);
                        await PowerCmd.Apply<StrengthPower>(_context,Owner,7,Owner,null);
                        foreach (var e in Combat.HittableEnemies.ToArray())await CreatureCmd.GainBlock(e,120,ValueProp.Unpowered,null);
                        var spent=await Add<StrikePippi>(PileType.Exhaust);
                        CardModel[] all=[await Add<StrikePippi>(),await Add<DefendPippi>(PileType.Draw),await Add<Overaim>(PileType.Discard)];
                        var fire=await Add<ThroughTheFireAndFlames>(upgrade:up);
                        int hp=Hp(),block=Block(),hits=Hits();
                        SetReviewedCombo(0);
                        await Play(fire);
                        Check("Fire HP loss "+up,hp-Hp(),all.Length*(up?8:6));
                        Check("Fire preserves Block",Block(),block);
                        Check("Fire skips attack triggers",Hits(),hits);
                        Check("Fire only receives play bonus",ComboAmount,15);
                        Yes("All three piles and no recycled Exhaust",all.All(c=>c.Pile?.Type==PileType.Exhaust) && spent.Pile?.Type==PileType.Exhaust);
                    }
                    return;
                }
                case "tempo":
                {
                    await Tempo(29);
                    var rain=await Add<TearRain>(upgrade:true);
                    Yes("Rain blocks 29",!rain.CanPlay());
                    await Tempo(30);
                    var hand=new[]{await Add<StrikePippi>(),await Add<DefendPippi>()};
                    int before=Owner.Block;
                    await ManualBalance(rain);
                    Check("Rain spends BPM",Bpm,5);
                    Check("Rain upgraded block",Owner.Block-before,11);
                    Yes("Rain exhausts two",hand.All(c=>c.Pile?.Type==PileType.Exhaust));
                    var brake=await Add<TempoBrake>();
                    await Tempo(49);
                    Yes("Brake blocks 49",!brake.CanPlay());
                    await Tempo(50);
                    before=Owner.Block;
                    await ManualBalance(brake);
                    Check("Brake block",Owner.Block-before,16);
                    Check("Brake BPM",Bpm,5);
                    var down=await Add<Down>();
                    SetReviewedCombo(44);
                    Yes("Down blocks 44",!down.CanPlay());
                    SetReviewedCombo(45);
                    await ManualBalance(down);
                    Check("Down spends Combo",ComboAmount,15);
                    var bass=await Add<BassdropFreaks>();
                    SetReviewedCombo(49);
                    Yes("Bass blocks 49",!bass.CanPlay());
                    SetReviewedCombo(50);
                    await ManualBalance(bass);
                    Check("Bass spends Combo",ComboAmount,15);
                    await EmptyHand();
                    var mou=await Add<MouIiKai>();
                    await Tempo(34);
                    Yes("Mou blocks 34",!mou.CanPlay());
                    await Tempo(35);
                    await ManualBalance(mou);
                    Check("Mou spends BPM",Bpm,5);
                    return;
                }
                case "resources":
                {
                    SetReviewedCombo(99);
                    await Play<NewCombo>();
                    Check("New Combo gain",ComboAmount,199);
                    SetReviewedCombo(100);
                    await Play<NewCombo>(upgrade:true);
                    Check("New Combo spend",ComboAmount,50);
                    Check("New Combo draw",State.Hand.Cards.Count,3);
                    await EmptyHand();
                    await Play<PenDefense>(upgrade:true);
                    int hp=Hp();
                    for(int i=0;i<2;i++)await CreatureCmd.Damage(_context,Owner,4,ValueProp.Move,Enemy);
                    Check("Two blocked hits",ComboAmount,70);
                    Check("No counterattack",Hp(),hp);
                    await CreatureCmd.LoseBlock(_context,Owner,Owner.Block,null);
                    await CreatureCmd.Damage(_context,Owner,1,ValueProp.Move,Enemy);
                    Check("Still lose 5 per HP",ComboAmount,65);
                    await Guard();
                    await AdvanceBalance();
                    Yes("Guard expires",!Owner.HasPower<ParryInkPower>());
                    SetReviewedCombo(65);
                    var doubled=await Play<ComboX2>(upgrade:true);
                    Yes("Combo skill deletes itself",doubled.Type==CardType.Skill&&doubled.Pile==null);
                    Check("Doubled Combo",ComboAmount,130);
                    await Play<StrikePippi>();
                    Check("Gain while doubled",ComboAmount,145);
                    await Guard();
                    await AdvanceBalance();
                    Check("Half at turn end",ComboAmount,72);
                    return;
                }
                case "score":
                {
                    foreach (int n in new[]{0,1,3})
                    {
                        await EmptyHand();
                        var hand=new[]{await Add<StrikePippi>(),await Add<DefendPippi>(),await Add<Combo>()};
                        choices.Count=n;
                        var score=await Play<ScoreV2Mod>(upgrade:n==1);
                        choices.Count=null;
                        Yes("Score deletes self",score.Pile==null);
                        Check("Score selected",hand.Count(c=>c.Pile?.Type==PileType.Exhaust),n);
                        Check("Score leaves rest in hand",State.Hand.Cards.Count,3-n);
                        Check("Score allows zero",choices.LastMin,0);
                        Check("Score allows all",choices.LastLimit,3);
                        Check("Score grants extra turn",Owner.GetPowerAmount<ScoreV2Power>(),1);
                        await AdvanceBalance();
                        Yes("Score credit spent",!Owner.HasPower<ScoreV2Power>());
                    }
                    return;
                }
                default: throw new InvalidOperationException(suite);
            }
        }
    }
}
