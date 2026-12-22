using Pippi.PippiCode.Act4;
using HarmonyLib;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using Stream = Pippi.PippiCode.Cards.Stream;

public static partial class ReplayCheck
{
    // Run these in a disposable local profile. Use the game's actual combat,
    // normal card-play hooks, rewards and modal rather than manually firing a relic.
    private static async Task CheckDanR3(Player player, bool accept)
    {
        var manager = RunManager.Instance;
        var run = manager.DebugOnlyGetState()!;
        int before = player.Creature.CurrentHp;
        await RelicCmd.Obtain<DanTrial>(player);
        var dan = player.GetRelic<DanTrial>()!;
        Check("Dan Trial has no health tax", player.Creature.CurrentHp, before);
        await manager.EnterRoomDebug(RoomType.Elite,MapPointType.Elite,ModelDb.Encounter<KnightsElite>().ToMutable(),false);

        async Task<int> Finish(int multiplier)
        {
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play,"elite live");
            var room = (CombatRoom)run.CurrentRoom!;
            int ppBefore=LightPpBalance(player);
            var enemies = room.CombatState.Enemies.Where(e=>e.IsAlive).ToArray();
            Check("live enemies",enemies.Length>0?1:0,1);
            await CreatureCmd.Kill(enemies,force:true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(()=>NOverlayStack.Instance?.Peek() is NRewardsScreen,"native elite rewards");
            var panel = (NRewardsScreen)NOverlayStack.Instance!.Peek()!;
            var rewards = ((RewardsSet)AccessTools.Field(typeof(NRewardsScreen),"_rewardsSet").GetValue(panel)!).Rewards;
            Check("ordinary card rewards",rewards.OfType<CardReward>().Count(),multiplier);
            Check("ordinary relic rewards",rewards.OfType<RelicReward>().Count(),multiplier);
            Check("single gold stack",rewards.OfType<GoldReward>().Count(),1);
            int gold = rewards.OfType<GoldReward>().Single().Amount;
            ReportLine("GOLD "+gold);
            Check("gold range",gold>=room.Encounter.MinGoldReward*multiplier &&
                gold<=room.Encounter.MaxGoldReward*multiplier && gold%multiplier==0 ? 1:0,1);
            var pp = rewards.Where(r=>r.GetType().Name=="PpCombatReward").ToArray();
            Check("no pp row to click",pp.Length,0);
            var delta=LightPpBalance(player)-ppBefore;
            Check("automatic pp before reward screen",delta>0?1:0,1);
            return delta;
        }

        var first = run.CurrentRoom!;
        int one = await Finish(1);
        int floor = run.TotalFloor;
        int hp = player.Creature.CurrentHp;
        int deck = player.Deck.Cards.Count;
        Check("first win did not spend the retry",dan.TrialAct,0);
        Check("travel locked before rematch vote",NMapScreen.Instance!.IsTravelEnabled?1:0,0);
        Task vote = manager.ProceedFromTerminalRewardsScreenAsync();
        await WaitFor(()=>NModalContainer.Instance?.OpenModal is NGenericPopup,"rematch question");
        Check("double click joins one question",ReferenceEquals(vote,manager.ProceedFromTerminalRewardsScreenAsync())?1:0,1);
        var prompt=(NGenericPopup)NModalContainer.Instance!.OpenModal!;
        var ballot=(LocString)AccessTools.Method(typeof(DanTrial),"VoteDetails").Invoke(null,[run,new[]{dan}])!;
        var ballotText=ballot.GetFormattedText();
        Check("vote names owner and both multipliers",(ballotText.Contains("P1")||ballotText.Contains("1P"))&&ballotText.Split('×').Length==3?1:0,1);
        ReportLine("VOTE "+ballotText.Replace('\n',' '));
        AccessTools.Method(typeof(NGenericPopup),accept?"OnYesButtonPressed":"OnNoButtonPressed").Invoke(prompt,[null]);
        if (accept && run.CurrentRoom==first && dan.TrialAct!=0)
            Check("spent charge cannot bypass fade",ReferenceEquals(vote,manager.ProceedFromTerminalRewardsScreenAsync())?1:0,1);
        await vote;
        if (!accept)
        {
            Check("decline does not consume",dan.TrialAct,0);
            Check("no rematch after decline",run.CurrentRoom==first?1:0,1);
            Check("decline enables travel",NMapScreen.Instance.IsTravelEnabled?1:0,1);
            return;
        }
        Check("same map floor",run.TotalFloor,floor);
        Check("fresh encounter",run.CurrentRoom!=first && run.CurrentRoom?.ModelId==first.ModelId ? 1:0,1);
        Check("one charge per act",dan.TrialAct,run.CurrentActIndex+1);
        Check("health retained",player.Creature.CurrentHp,hp);
        Check("deck retained",player.Deck.Cards.Count,deck);
        int two = await Finish(2);
        Check("doubled base pp once",two,2*one);
        Check("charge saved",dan.TrialFloor,floor);
        var saved = RunState.FromSerializable(manager.ToSave(run.CurrentRoom!));
        Check("credited wallet survives native save",LightPpBalance(saved.Players.Single()),LightPpBalance(player));
        Check("settled result survives native save",LightPpResult(saved.Players.Single())==LightPpResult(player)?1:0,1);
        var restored = saved.Players.Single().GetRelic<DanTrial>()!;
        Check("act survives native save",restored.TrialAct,dan.TrialAct);
        Check("floor survives native save",restored.TrialFloor,floor);
        await manager.ProceedFromTerminalRewardsScreenAsync();
        Check("travel restored after second win",NMapScreen.Instance.IsTravelEnabled?1:0,1);
        Check("no third fight",NModalContainer.Instance?.OpenModal is NGenericPopup?1:0,0);
    }

    private sealed partial class CombatCheck
    {
        internal async Task VerifyR3Gifts(string suite)
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "R3 gift fixture");
            await EmptyHand();
            await PlayerCmd.GainEnergy(30, player);
            foreach (var mob in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.GainMaxHp(mob,5000);
                await CreatureCmd.Heal(mob,5000);
                await PowerCmd.Remove<VulnerablePower>(mob);
                await PowerCmd.Remove<ImbalancedPower>(mob);
                await CreatureCmd.LoseBlock(_context,mob,mob.Block,null);
            }
            await PowerCmd.Remove<WeakPower>(Owner);
            await PowerCmd.Remove<StrengthPower>(Owner);
            void Yes(string label, bool value) => Check(label, value ? 1:0,1);
            int Cost(CardModel card) => card.EnergyCost.GetWithModifiers(CostModifiers.All);
            async Task Next()
            {
                await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);
                await AdvanceBalance();
            }
            var wallet = typeof(DanTrial).Assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
            int Balance()=>(int)AccessTools.Method(wallet,"Balance").Invoke(null,[player])!;
            switch(suite.Split('-')[^1])
            {
                case "catalog":
                {
                    var gifts = new RelicModel[]
                    {
                        ModelDb.Relic<MagneticSwitch>(),
                        ModelDb.Relic<FourKey>(),
                        ModelDb.Relic<Rice>(),
                        ModelDb.Relic<Stacking>(),
                        ModelDb.Relic<SevenKey>(),
                        ModelDb.Relic<LongNote>(),
                        ModelDb.Relic<JudgmentLine>(),
                        ModelDb.Relic<PracticeTicket>(),
                        ModelDb.Relic<Chord>(),
                        ModelDb.Relic<MissingKeys>(),
                        ModelDb.Relic<DanTrial>(),
                        ModelDb.Relic<MechanicalKeyboard>(),
                        ModelDb.Relic<ScoreSwap>(),
                        ModelDb.Relic<Tuning>(),
                        ModelDb.Relic<FirstPick>(),
                        ModelDb.Relic<DonKat>(),
                        ModelDb.Relic<BigNote>(),
                        ModelDb.Relic<DrumRoll>(),
                        ModelDb.Relic<Kiai>(),
                        ModelDb.Relic<TwinSticks>(),
                        ModelDb.Relic<Rehearsal>(),
                        ModelDb.Relic<PerformanceFee>(),
                        ModelDb.Relic<CatcherPlatter>(),
                        ModelDb.Relic<FreshBox>(),
                        ModelDb.Relic<Pitting>(),
                        ModelDb.Relic<Hyperdash>(),
                        ModelDb.Relic<FullPlatter>(),
                        ModelDb.Relic<EmptyPlatter>(),
                        ModelDb.Relic<BananaShower>(),
                        ModelDb.Relic<Harvest>(),
                        ModelDb.Relic<FinishLine>(),
                        ModelDb.Relic<BanchoStats>(),
                        ModelDb.Relic<BanchoHr>(),
                        ModelDb.Relic<BanchoKick>(),
                        ModelDb.Relic<BanchoRoll>(),
                        ModelDb.Relic<BanchoStart>(),
                        ModelDb.Relic<BanchoDt>(),
                        ModelDb.Relic<BanchoAbort>(),
                        ModelDb.Relic<BanchoMap>(),
                        ModelDb.Relic<BanchoFreemod>(),
                    };
                    Check("40 independent stable models",gifts.Select(g=>g.Id).Distinct().Count(),40);
                    foreach (var gift in gifts)
                    {
                        var relic=gift.ToMutable();
                        AccessTools.Property(typeof(RelicModel), nameof(RelicModel.Owner)).SetValue(relic, player);
                        var expected=new LocString("relics",relic.Id.Entry+(gift is BanchoGift?".lightGift":".description.light"));
                        var actual=relic.DynamicDescription.GetFormattedText();
                        Yes("Gift tooltip "+relic.Id.Entry,expected.Exists() && actual==expected.GetFormattedText()
                            && !string.IsNullOrWhiteSpace(actual) && !actual.Contains("MISSING"));
                        Yes("Gift art "+relic.Id.Entry,ResourceLoader.Exists(relic.PackedIconPath));
                        ReportLine("GIFT "+relic.Id.Entry+" "+actual.Replace('\n',' '));
                    }
                    break;
                }

                case "rice":
                {
                    await RelicCmd.Obtain<PracticeTicket>(player);
                    await RelicCmd.Obtain<Rice>(player);
                    await RelicCmd.Obtain<TwinSticks>(player);
                    int hp=Enemy.CurrentHp;
                    var one=await Play<StrikePippi>();
                    Yes("Practice Ticket upgrades before hit",one.IsUpgraded);
                    Check("Rice+ hits for 6 twice",hp-Enemy.CurrentHp,12);
                    Check("Rice has ordinary Combo",ComboAmount,30);
                    var two=await Add<StrikePippi>();
                    string preview=two.GetDescriptionForPile(PileType.Hand,Enemy);
                    ReportLine("RICE "+preview);
                    Yes("preview 4 x 2",preview.Contains('4') && (preview.Contains('2') || preview.Contains("twice")));
                    hp=Enemy.CurrentHp;
                    await Play(two);
                    Check("plain Rice next",hp-Enemy.CurrentHp,8);
                    Yes("next play not upgraded",!two.IsUpgraded);
                    hp=Enemy.CurrentHp;
                    await Play<Circles>();
                    Check("single hit after two multi-hit cards",hp-Enemy.CurrentHp,14);
                    hp=Enemy.CurrentHp;
                    await Play<Circles>();
                    Check("Twin Sticks once per turn",hp-Enemy.CurrentHp,7);
                    Check("no 30% pp loss",(int)AccessTools.Method(wallet,"EarnedAmount").Invoke(null,[player,100])!,100);
                    break;
                }
                case "judgment":
                {
                    await RelicCmd.Obtain<JudgmentLine>(player);
                    await CreatureCmd.LoseBlock(_context,Owner,Owner.Block,null);
                    int hp=Enemy.CurrentHp;
                    await CreatureCmd.GainBlock(Owner,15,ValueProp.Unpowered,null);
                    await DamageCmd.Attack(4).FromMonster(Enemy.Monster!).WithNoAttackerAnim().WithHitCount(2).Execute(_context);
                    Check("reflect all blocked segments",hp-Enemy.CurrentHp,8);
                    hp=Enemy.CurrentHp;
                    await DamageCmd.Attack(4).FromMonster(Enemy.Monster!).WithNoAttackerAnim().WithHitCount(2).Execute(_context);
                    Check("one leak cancels reflection",hp-Enemy.CurrentHp,0);
                    await CreatureCmd.GainBlock(Owner,4,ValueProp.Unpowered,null);
                    await DamageCmd.Attack(4).FromMonster(Enemy.Monster!).WithNoAttackerAnim().Execute(_context);
                    Check("next whole attack starts fresh",hp-Enemy.CurrentHp,4);
                    break;
                }
                case "keys":
                {
                    var four = await RelicCmd.Obtain<FourKey>(player);
                    Check("16 counter starts at zero",four.DisplayAmount,0);
                    var copy=await Add<StrikePippi>(upgrade:true);
                    await RelicCmd.Obtain<Stacking>(player);
                    await Play<StrikePippi>();
                    Check("Basic+ exempt",Cost(copy),1);
                    await Play<Stream>(extra:1);
                    Check("replay counts but multi-hit is one play",Cost(copy),0);
                    Yes("16 three native plays show counter and persistent glow",four.ShowCounter
                        && four.DisplayAmount==3 && four.Status==MegaCrit.Sts2.Core.Entities.Relics.RelicStatus.Active);
                    int energy=State.Energy;
                    await ManualBalance(copy);
                    Check("fourth actual play discounted",State.Energy,energy);
                    Yes("16 fourth stays counted and stops glowing on resolution",four.DisplayAmount==4
                        && four.Status==MegaCrit.Sts2.Core.Entities.Relics.RelicStatus.Normal);
                    var other=await Add<StrikePippi>();
                    Check("fifth not discounted",Cost(other),1);
                    var duplicate=await Add<Stream>();
                    await Play<Stream>();
                    Check("same name in hand",Cost(duplicate),0);
                    Check("later draws are not free",Cost(await Add<Stream>()),1);
                    await Next();
                    await EmptyHand();
                    Check("fourth card resets",Cost(await Add<StrikePippi>()),1);
                    break;
                }
                case "changes":
                {
                    await RelicCmd.Obtain<DonKat>(player);
                    await RelicCmd.Obtain<MagneticSwitch>(player);
                    await RelicCmd.Obtain<Kiai>(player);
                    await RelicCmd.Obtain<Headphones>(player);
                    int energy=State.Energy;
                    int tempo=Bpm;
                    await Play<Circles>();
                    Check("opening is not a change",Bpm,tempo);
                    await Play<Quaver>();
                    Check("real and fake change only once",Bpm,tempo-20+5+10);
                    var magnet=await Play<StrikePippi>();
                    Yes("Magnet catches a non-song attack",magnet.Pile?.Type==PileType.Hand);
                    await Play<DefendPippi>();
                    var second=await Play<StrikePippi>();
                    Yes("Magnet only once per turn",second.Pile?.Type==PileType.Discard);
                    Check("four changes no energy",State.Energy,energy);
                    await Play<DefendPippi>();
                    Check("fifth change pays Kiai",State.Energy,energy+1);
                    Check("Kiai resets visible counter",player.GetRelic<Kiai>()!.DisplayAmount,0);
                    await Play<StrikePippi>();
                    Check("Kiai resumes counting",player.GetRelic<Kiai>()!.DisplayAmount,1);
                    await Next();
                    await EmptyHand();
                    var down=await Play<Down>();
                    Yes("Magnet cannot repeal Exhaust",down.Pile?.Type==PileType.Exhaust);
                    var song=await Play<Circles>();
                    Yes("18 Exhaust leaves the opportunity for the next actual return",song.Pile?.Type==PileType.Hand);
                    Check("Kiai spans turns",player.GetRelic<Kiai>()!.DisplayAmount,3);
                    break;
                }
                case "payment":
                {
                    await RelicCmd.Obtain<Tuning>(player);
                    await RelicCmd.Obtain<BigNote>(player);
                    await Play<StrikePippi>();
                    int bpm=Bpm;
                    int combo=ComboAmount;
                    var paid=await Play<Down>();
                    Check("second attack plays twice",Plays(paid),2);
                    Check("replay pays once",Bpm,bpm-30);
                    Check("payment converted once, Combo twice",ComboAmount,combo+30+20);
                    combo=ComboAmount;
                    var lion=await Play<Lionheart>();
                    Check("second pair not free",Plays(lion),1);
                    Check("Combo payment once",ComboAmount,combo-30+10);
                    Check("converted Combo",Bpm,bpm);
                    await Next();
                    await EmptyHand();
                    await Play<StrikePippi>();
                    combo=ComboAmount;bpm=Bpm;
                    var lion2=await Play<Lionheart>();
                    Check("Big Note resets",Plays(lion2),2);
                    Check("second Lionheart does not pay",ComboAmount,combo-30+20);
                    Check("one conversion",Bpm,bpm+30);
                    break;
                }
                case "floor":
                {
                    await RelicCmd.Obtain<Tuning>(player);
                    await Play<FreedomDive>();
                    await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, 222-Bpm, Owner, null);
                    int combo=ComboAmount;
                    await Play<Down>();
                    Check("FDFD floor",Bpm,222);
                    Check("floor counts as full payment",ComboAmount,combo+40);
                    break;
                }
                case "limits":
                {
                    int deck=player.Deck.Cards.Count;
                    await RelicCmd.Obtain<SevenKey>(player);
                    await RelicCmd.Obtain<MechanicalKeyboard>(player);
                    Check("no injury",player.Deck.Cards.Count,deck);
                    await CardPileCmd.Draw(_context,10,player);
                    Check("turn 1 draw capped",State.Hand.Cards.Count,7);
                    var overflow=await Add<DefendPippi>(PileType.Discard);
                    await CardPileCmd.Add(overflow,PileType.Hand);
                    Yes("cap also blocks recovery",overflow.Pile?.Type!=PileType.Hand);
                    for(int i=2;i<=4;i++)
                    {
                        await Next();
                        Check("natural hand "+i,State.Hand.Cards.Count,7);
                    }
                    while(player.Deck.Cards.Count<15)
                        await CardPileCmd.Add(player.RunState.CreateCard<DefendPippi>(player),PileType.Deck);
                    await CardPileCmd.Draw(_context,20,player);
                    Check("after turn three 10+1",State.Hand.Cards.Count,11);
                    await EmptyHand();
                    await RelicCmd.Obtain<EmptyPlatter>(player);
                    await CardPileCmd.Draw(_context,20,player);
                    Check("Empty Platter applies before keyboard",State.Hand.Cards.Count,6);
                    break;
                }
                case "recovery":
                {
                    await RelicCmd.Obtain<LongNote>(player);
                    await RelicCmd.Obtain<Rehearsal>(player);
                    await RelicCmd.Obtain<PerformanceFee>(player);
                    AccessTools.Method(wallet,"TrySpend").Invoke(null,[player,Balance()]);
                    AccessTools.Method(wallet,"Grant").Invoke(null,[player,13]);
                    int before=State.Energy;
                    await Play<DefendPippi>();
                    var returned=await Play<StrikePippi>();
                    await Play<Opener>();
                    await Add<DefendPippi>();
                    var right=await Add<WaitForApproach>();
                    await Next();
                    Check("fee consumes 7 pp",Balance(),6);
                    int firstEnergy=State.Energy;
                    Yes("last available previously played card returned",returned.Pile?.Type==PileType.Hand);
                    Yes("rightmost retained",right.Pile?.Type==PileType.Hand);
                    Check("retained cost",Cost(right),1);
                    Check("retained charge applied",(int)right.DynamicVars.Damage.BaseValue,26);
                    foreach (var other in State.Hand.Cards.Where(c=>c!=right).ToArray()) await CardPileCmd.Add(other,PileType.Discard);
                    await Next();
                    Check("retaining again does not stack",Cost(right),1);
                    Check("retention continues",(int)right.DynamicVars.Damage.BaseValue,38);
                    Check("insufficient pp not spent",Balance(),6);
                    Check("paid turn has one more energy",firstEnergy-State.Energy,1);
                    break;
                }
                default:throw new ArgumentException(suite);
            }
        }
    }
}
