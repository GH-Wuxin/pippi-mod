using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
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
        internal async Task CheckVictoryR2(string suite, CardModel perfect, CardModel zenith, CardModel farewell)
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "R2 victory fixture");
            var all = new[] { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust };
            var copies = CardPile.GetCards(player,all).ToList();
            bool lose = suite.EndsWith("injured");
            int before = player.Deck.Cards.Count;
            SetReviewedCombo(1000);
            var z = copies.OfType<BlueZenith>().Single();
            await Play(z,extra:1);
            await Play<BlueZenith>();
            Check("Zenith copies and repeats",Owner.GetPowerAmount<BlueZenithPower>(),1);
            Check("Zenith original removed",player.Deck.Cards.Contains(zenith)?1:0,0);
            await Play(copies.OfType<PerfectMod>().Single(),extra:1);
            Check("Perfect replay shares award",Owner.GetPowerAmount<PerfectModPower>(),1);
            Check("Perfect immediately purged",player.Deck.Cards.Contains(perfect)?1:0,0);
            if (lose)
            {
                await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);
                await Play(copies.OfType<SeeYouNextTime>().Single());
                Check("Farewell immediately purged",player.Deck.Cards.Contains(farewell)?1:0,0);
                Check("Farewell+ HP",Owner.CurrentHp,1);
                Check("Farewell+ Regen",Owner.GetPowerAmount<RegenPower>(),36);
                await AdvanceBalance();
                Check("Farewell+ at end of turn",Owner.CurrentHp,37);
            }
            int ppBefore = LightPpBalance(player);
            await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
            await CombatManager.Instance.CheckWinCondition();
            int removed = lose ? 3 : 2 + (suite.EndsWith("base") ? 2 : 3);
            await WaitFor(() => LightPpBalance(player)>ppBefore &&
                player.Deck.Cards.Count <= before-removed, "R2 victory deck");
            Check("R2 removals incl. purged cards",before-player.Deck.Cards.Count,removed);
        }

        // Exercise the game's actual CardCmd.TryManualPlay / AutoPlay, native hooks,
        // piles and next-turn boundaries. No live saves or network are involved.
        private async Task CheckResourcesR2(string suite)
        {
            Check("start BPM",Bpm,140);
            Check("start Combo",ComboAmount,20);
            int CostOf(CardModel c) => c.EnergyCost.GetWithModifiers(CostModifiers.All);
            int Hp() => Combat.HittableEnemies.Sum(e => e.CurrentHp);
            int Dex() => Owner.GetPowerAmount<DexterityPower>();
            int Str() => Owner.GetPowerAmount<StrengthPower>();
            int Power<T>() where T: PowerModel => Owner.GetPowerAmount<T>();
            async Task SetTempo(int amount)
            {
                if (amount!=Bpm)
                    await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,amount-Bpm,Owner,null);
            }
            async Task Hurt()
            {
                await CreatureCmd.Damage(_context,Owner,1,ValueProp.Unblockable|ValueProp.Unpowered,Enemy);
            }
            async Task Guard() => await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);
            void Yes(string label,bool ok) => Check(label,ok?1:0,1);
            switch (suite.Split('-')[^1])
            {
                case "dt":
                {
                    foreach(bool plus in new[]{false,true})
                    {
                        SetReviewedCombo(0);
                        await SetTempo(140);
                        var dt=await Add<DoubleTimeMod>(upgrade:plus);
                        Check("DT cost",CostOf(dt),1);
                        var a=await Add<Stream>();
                        int hand=State.Hand.Cards.Count;
                        await ManualBalance(dt);
                        Check("DT BPM",Bpm,205);
                        Check("DT no draw",State.Hand.Cards.Count,hand-1);
                        Yes("DT exhausted",dt.Pile?.Type==PileType.Exhaust);
                        int hp=Hp();
                        await ManualBalance(a);
                        Check("DT stream count",Plays(a),plus?2:1);
                        Check("DT stream damage",hp-Hp(),(plus?8:5)*3);
                        Check("DT hit + play Combo",ComboAmount,plus?60:35);
                    }
                    await Play<DoubleTimeMod>(true);
                    SetReviewedCombo(0);
                    var repeated=await Play<StrikePippi>(extra:1);
                    Check("existing replay + DT",Plays(repeated),3);
                    Check("auto plays each give 10",ComboAmount,30);
                    await SetTempo(140);
                    await Play<DefendPippi>(extra:1);
                    Check("auto Skills gain 5 per play",Bpm,150);
                    var plain=await Play<StrikePippi>();
                    Check("DT once",Plays(plain),1);
                    break;
                }
                case "payments":
                {
                    SetReviewedCombo(20);
                    var lion = await Add<Lionheart>();
                    Yes("20 cannot pre-borrow 10",!lion.CanPlay());
                    var sword=await Add<YomiYori>();
                    SetReviewedCombo(99);
                    Yes("Yomi 99 blocked",!sword.CanPlay());
                    SetReviewedCombo(100);
                    Yes("Yomi 100 valid",sword.CanPlay());
                    int hp=Hp();
                    await ManualBalance(sword);
                    Check("Yomi 24x2",hp-Hp(),48);
                    Check("Yomi balance",ComboAmount,10);
                    Yes("Yomi exhausted",sword.Pile?.Type==PileType.Exhaust);
                    SetReviewedCombo(100);
                    hp=Hp();
                    await Play<YomiYori>(true);
                    Check("Yomi+ 32x2",hp-Hp(),64);
                    SetReviewedCombo(100);
                    await Play<DoubleTimeMod>(true);
                    hp=Hp();
                    var repeated=await Play<YomiYori>();
                    Check("DT+ Yomi plays",Plays(repeated),2);
                    Check("DT+ Yomi damage",hp-Hp(),96);
                    Check("DT+ Yomi charge once",ComboAmount,20);
                    await CardPileCmd.Add(repeated,PileType.Hand);
                    Yes("return to hand requires fresh payment",!repeated.CanPlay());
                    SetReviewedCombo(100);
                    await ManualBalance(repeated);
                    Check("recovered card pays again",ComboAmount,10);
                    SetReviewedCombo(30);
                    var before=Owner.Block;
                    await ManualBalance(lion);
                    Check("Lion pays before gaining",ComboAmount,10);
                    Check("Lion printed block + switch",Owner.Block-before,9);
                    await SetTempo(29);
                    var offset=await Add<OffsetShift>(upgrade:true);
                    Yes("offset cannot borrow",!offset.CanPlay());
                    await SetTempo(30);
                    await ManualBalance(offset);
                    Check("offset income",Bpm,5);
                    foreach (var e in Combat.HittableEnemies)
                    {
                        Check("Offset Weak",e.GetPowerAmount<WeakPower>(),2);
                        Check("Offset Vulnerable",e.GetPowerAmount<VulnerablePower>(),2);
                    }
                    break;
                }
                case "floor":
                {
                    await Play<FreedomDive>();
                    Check("FDFD instant floor",Bpm,222);
                    await Play<SpunOutMod>();
                    await Play<SlashAlt>();
                    foreach (var val in new[]{230,222,270})
                    {
                        await EmptyHand();
                        await SetTempo(val);
                        int hp=Hp();
                        await Play<Quaver>();
                        Check("floor quaver "+val,Bpm,Math.Max(222,val-20)+5);
                        Check("single Alt proc",State.Hand.Cards.Count,3);
                        Check("single Spun Out proc",Hp() > hp ? -1:hp-Hp(),5*Combat.HittableEnemies.Count());
                    }
                    await EmptyHand();
                    await SetTempo(222);
                    await Play<Down>();
                    Check("exact 222 down",Bpm,222);
                    Check("down paid at floor",State.Hand.Cards.Count,2);
                    await EmptyHand();
                    await Play<DoubleTimeMod>(true);
                    await SetTempo(290);
                    await Play<Down>();
                    Check("DT+ pays BPM once",Bpm,260);
                    Check("DT+ single Alt proc",State.Hand.Cards.Count,2);
                    break;
                }
                case "threshold":
                {
                    int en=State.Energy,shield=Owner.Block;
                    await SetTempo(239);
                    Check("below 240",Dex(),0);
                    Check("no old energy",State.Energy,en);
                    await SetTempo(240);
                    Check("exact 240",Dex(),1);
                    await SetTempo(300);
                    var a=await Add<StrikePippi>();
                    Check("no old discount",CostOf(a),1);
                    await ManualBalance(a);
                    Check("no old drain",Bpm,300);
                    await Play<HeatAbnormal>();
                    Check("Heat caps",Bpm,600);
                    Check("Hand Speed",Power<HandSpeedPower>(),1);
                    await HookEndForCharts();
                    Check("Heat ends",Bpm,300);
                    await SetTempo(140);
                    await SetTempo(600);
                    Check("Dex only once",Dex(),1);
                    Check("Hand Speed only once",Power<HandSpeedPower>(),1);
                    SetReviewedCombo(190);
                    await Play<StrikePippi>();
                    Check("exact 200 STR",Str(),1);
                    SetReviewedCombo(990);
                    await Play<StrikePippi>();
                    Check("exact 1000 FC",Power<FullComboPower>(),1);
                    Check("no old shield",Owner.Block,shield);
                    int hp=Hp();
                    await PowerCmd.Remove<StrengthPower>(Owner);
                    await Play<StrikePippi>();
                    Check("FC immediately +50%",hp-Hp(),9);
                    hp=Hp();
                    await CreatureCmd.Damage(_context,Enemy,20,ValueProp.Unpowered,Owner);
                    Check("non attack no FC",hp-Hp(),20);
                    SetReviewedCombo(190);
                    await Play<StrikePippi>();
                    Check("no repeat after crossing",Str(),0);
                    Yes("600 icon",ResourceLoader.Load<Texture2D>("res://Pippi/images/powers/hand_speed_power.png")?.GetWidth()==64);
                    Yes("large icon",ResourceLoader.Load<Texture2D>("res://Pippi/images/powers/big/hand_speed_power.png")?.GetWidth()==256);
                    await Guard();
                    await AdvanceBalance();
                    Check("FC next turn",Str(),1);
                    Check("Hands next turn",Dex(),2);
                    Check("FC no max energy",State.Energy,3);
                    await Play<ScoreV2Mod>();
                    await AdvanceBalance();
                    Check("FC extra turn",Str(),2);
                    Check("Hands extra turn",Dex(),3);
                    break;
                }
                case "skill":
                {
                    await Play<Accelerando>();
                    Check("Accelerando",Bpm,175);
                    await Play<Accelerando>(true);
                    Check("Accelerando+",Bpm,220);
                    await Play<TowerOfHeaven>();
                    Check("Tower +20 +5",Bpm,245);
                    SetReviewedCombo(0);
                    await Play<DoubleNote>();
                    Check("double note printed 30 +10",ComboAmount,40);
                    await Play<AFoolMoonNight>();
                    Check("Moon 3x5 +10",ComboAmount,65);
                    await Play<DoubleTimeMod>();
                    await Play<AFoolMoonNight>();
                    Check("Moon 4x5 +10",ComboAmount,95);
                    await RelicCmd.Obtain<TabletStylus>(player);
                    await Play<DefendPippi>();
                    Check("Stylus",Bpm,320);
                    await RelicCmd.Obtain<Headphones>(player);
                    await RelicCmd.Obtain<OsuStable>(player);
                    await Guard();
                    await AdvanceBalance();
                    int b=Bpm;
                    await Play<NewBeginnings>(extra:1);
                    Check("First switch once, auto chart + rerun both pay Stylus",Bpm,b+2*10+10);
                    await Play<Circles>();
                    Check("2nd switch pays Headphones again",Bpm,b+2*10+20);
                    break;
                }
                case "injury":
                {
                    bool chinese = LocManager.Instance.Language == "zhs";
                    string ComboTip() => Owner.GetPower<ComboPower>()!.SmartDescription.GetFormattedText();
                    Yes("Requested tooltip language",chinese != suite.Contains("-english-"));
                    var tip = ComboTip();
                    Yes("Default tooltip explains each injury",tip.Contains(chinese
                        ? "当你受伤时，扣除[blue]5[/blue] Combo" : "Whenever you take damage, lose [blue]5[/blue] Combo"));
                    ReportLine("PROBE Combo/" + LocManager.Instance.Language + " " + tip.Replace("\n"," | "));
                    SetReviewedCombo(160);
                    await CreatureCmd.Damage(_context,Owner,1,ValueProp.Unblockable|ValueProp.Unpowered,Owner);
                    Check("Self-damage leaves Combo unchanged",ComboAmount,160);
                    await Guard();
                    await CreatureCmd.Damage(_context,Owner,1,ValueProp.Unpowered,Enemy);
                    Check("Blocked hit leaves Combo unchanged",ComboAmount,160);
                    await Hurt();
                    await Hurt();
                    Check("two separate hits",ComboAmount,150);
                    await Play<GripTape>();
                    await Guard();
                    await AdvanceBalance();
                    Yes("Grip held",Owner.HasPower<GripTapePower>());
                    await Hurt();
                    Check("Grip protected",ComboAmount,150);
                    Yes("Grip consumed",!Owner.HasPower<GripTapePower>());
                    await Hurt();
                    Check("Following hit in same turn",ComboAmount,145);
                    await Guard();
                    await AdvanceBalance();
                    await RelicCmd.Obtain<Lazer>(player);
                    var lazerTip = ComboTip();
                    Yes("Lazer tooltip unchanged",lazerTip==tip);
                    await Hurt();
                    Check("Lazer injury",ComboAmount,140);
                    await Guard();
                    await AdvanceBalance();
                    await RelicCmd.Obtain<Peppy>(player);
                    Yes("peppy immunity in tooltip",ComboTip().Contains(chinese
                        ? "受伤不会使你失去 Combo" : "Taking damage does not make you lose Combo"));
                    await Hurt();
                    Check("peppy immune",ComboAmount,140);
                    break;
                }
                case "rare":
                {
                    foreach (bool plus in new[]{false,true})
                    {
                        await SetTempo(239);
                        var n=await Add<NightcoreMod>(upgrade:plus);
                        Check("NC cost",CostOf(n),plus?1:2);
                        Yes("NC blocked below 240",!n.CanPlay());
                        await SetTempo(240);
                        await PlayerCmd.SetEnergy(3,player);
                        await ManualBalance(n);
                        Check("NC spends 240, then earns skill BPM",Bpm,5);
                        Check("NC delayed BPM",Power<NightcoreReservePower>(),320);
                        Yes("NC exhaust",n.Pile?.Type==PileType.Exhaust);
                        await Guard();
                        await AdvanceBalance();
                        Check("NC pays out once",Bpm,325);
                        Check("NC reserve clears",Power<NightcoreReservePower>(),0);
                        await EmptyHand();
                    }
                    await Guard();
                    int shield=Owner.Block, max=Owner.MaxHp;
                    var rare=await Play<SeeYouNextTime>();
                    Check("See you - HP",Owner.CurrentHp,1);
                    Check("See you - max HP",Owner.MaxHp,max);
                    Check("See you - shield",Owner.Block,shield);
                    Check("See you - Regen",Power<RegenPower>(),24);
                    await AdvanceBalance();
                    Check("See you - end turn",Owner.CurrentHp,25);
                    Check("See you - Regen decremented",Power<RegenPower>(),23);
                    break;
                }
                case "relax":
                {
                    foreach (bool plus in new[]{false,true})
                    {
                        await EmptyHand();
                        await PlayerCmd.LoseEnergy(State.Energy-3,player);
                        int turn=State.TurnNumber;
                        var locked=await Add<YomiYori>();
                        var left=await Add<StrikePippi>();
                        var right=await Add<DefendPippi>();
                        var rx=await Add<RelaxMod>(upgrade:plus);
                        Check("relax cost",CostOf(rx),3);
                        await ManualBalance(rx);
                        Check("relax skip unavailable",Plays(locked),0);
                        Check("relax strike",Plays(left),1);
                        Check("relax defend",Plays(right),1);
                        Check("relax energy",State.Energy,plus?4:3);
                        Yes("Relax exhausts",rx.Pile?.Type==PileType.Exhaust);
                        Check("no auto-end",State.TurnNumber,turn);
                        Yes("player control",State.Phase==PlayerTurnPhase.Play);
                        await PlayerCmd.GainEnergy(5,player);
                    }
                    break;
                }
                case "cap":
                {
                    // A guaranteed draw chain, with a fresh first playable card on every pass.
                    await EmptyHand();
                    foreach (var card in PileType.Draw.GetPile(player).Cards.ToArray())
                        await CardPileCmd.Add(card,PileType.Discard);
                    var chain = new List<CardModel>();
                    for (int i=0;i<16;i++) chain.Add(await Add<Warmup>(PileType.Draw));
                    var first=await Add<Warmup>();
                    await PlayerCmd.SetEnergy(3,player);
                    await ManualBalance(await Add<RelaxMod>());
                    Check("takeover leftmost card",Plays(first),1);
                    Check("takeover incl. new cards stops at 13",chain.Sum(Plays)+Plays(first),13);
                    Yes("turn handed back",State.Phase==PlayerTurnPhase.Play);
                    Yes("new playable card remains",State.Hand.Cards.Any(c=>c.CanPlay()));
                    break;
                }
                case "cross":
                {
                    await SetTempo(600);
                    Check("two thresholds in one BPM gain",Dex(),1);
                    Check("two thresholds include Hand Speed",Power<HandSpeedPower>(),1);
                    var gain=AccessTools.Method(typeof(ComboPower),"GainCombo");
                    await (Task)gain.Invoke(Owner.GetPower<ComboPower>(),[_context,1000,null])!;
                    Check("two thresholds in one Combo gain",Str(),1);
                    Check("two thresholds include FC",Power<FullComboPower>(),1);
                    SetReviewedCombo(0);
                    await Play<NumberOne>();
                    SetReviewedCombo(90);
                    int hp=Hp();
                    await Play<NewCombo>();
                    await Play<NewCombo>();
                    await Play<NewCombo>();
                    Check("repeat #1, unaffected by FC",hp-Hp(),24*Combat.HittableEnemies.Count());
                    Check("no repeat 200 Strength",Str(),1);
                    break;
                }
                case "prayer":
                {
                    await Play<YuuakuNoInori>();
                    var unwanted=ModelDb.All.OfType<CardModel>()
                        .Where(x=>x.Type is CardType.Status or CardType.Curse)
                        .GroupBy(x=>x.Type).Select(g=>g.First()).ToList();
                    var excluded=new List<CardModel>();
                    foreach (var source in unwanted)
                    {
                        var a=Combat.CreateCard(source,player);
                        await CardPileCmd.AddGeneratedCardToCombat(a,PileType.Hand,player);
                        await CardCmd.Exhaust(_context,a);
                        excluded.Add(a);
                    }
                    Check("status and curse available",excluded.Count,2);
                    await Play<TowerOfHeaven>();
                    Yes("neither can return",excluded.All(a=>a.Pile?.Type==PileType.Exhaust));
                    var strike=await Add<StrikePippi>();
                    await CardCmd.Exhaust(_context,strike);
                    await Play<AFoolMoonNight>();
                    Yes("recover only eligible card",strike.Pile?.Type==PileType.Hand);
                    break;
                }
                default: throw new InvalidOperationException(suite);
            }
        }
    }
}
