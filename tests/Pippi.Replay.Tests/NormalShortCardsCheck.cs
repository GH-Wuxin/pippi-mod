using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyShortCards(string suite)
        {
            int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                .Count(e => e.Dealer == Owner && e.Receiver.Side != Owner.Side);
            int Draws() => CombatManager.Instance.History.Entries.OfType<CardDrawnEntry>().Count(e => e.Card.Owner == player);
            void Yes(string label, bool ok) => Check(label, ok ? 1 : 0, 1);
            bool english = suite.Contains("-english-");
            string Text(string zh, string en) => english ? en : zh;
            string Face(CardModel card)
            {
                card.UpdateDynamicVarPreview(CardPreviewMode.Normal, Enemy, card.DynamicVars);
                string face = PlainCardText(card.GetDescriptionForPile(PileType.Hand, Enemy));
                ReportLine($"LIVE {card.Id} {face.Replace('\n',' ')}");
                Yes("All variables resolve", !face.Contains('{') && !face.Contains("MISSING"));
                return face;
            }
            SetReviewedCombo(0);
            switch (suite.Split('-')[^1])
            {
                case "intro":
                {
                    var start = await Add<NewBeginnings>();
                    var circles = await Add<Circles>();
                    var fire = await Add<ThroughTheFireAndFlames>();
                    var upload = await Add<Reupload>();
                    int asks = choices.Requests, draws = Draws();
                    Check("New Beginnings stays free",start.EnergyCost.GetAmountToSpend(),0);
                    Check("Circles costs one",circles.EnergyCost.GetAmountToSpend(),1);
                    await ManualBalance(start);
                    Check("Draw two", Draws() - draws,2);
                    Yes("Opening exhausts",start.Pile?.Type == PileType.Exhaust);
                    Yes("Circles names the actual card", Face(circles).Contains(start.Title));
                    await ManualBalance(circles);
                    Yes("Same physical card recovered",start.Pile == State.Hand);
                    Yes("One event remains", Face(fire).Contains(Text("点伤害2次","enemies 2 times")));
                    Yes("Exhaust pile empty", !Face(upload).Contains(Text("点伤害2次","damage 2 times")));
                    await ManualBalance(start);
                    Yes("One card in the pile", Face(upload).Contains(Text("点伤害2次","damage 2 times")));
                    Yes("Two events", Face(fire).Contains(Text("点伤害3次","enemies 3 times")));
                    int n = Hits();
                    await ManualBalance(fire);
                    Check("Three hits on each enemy", Hits()-n,3 * Combat.HittableEnemies.Count);
                    Check("No choices required", choices.Requests, asks);
                    break;
                }
                case "simple":
                {
                    var box = await Add<BoxSelect>();
                    var tear = await Add<TearRain>();
                    await Add<StrikePippi>();
                    await Add<StrikePippi>();
                    await Add<StrikePippi>();
                    int asks = choices.Requests;
                    Yes("Box shows 3 x 30",Face(box).Contains("90 Combo"));
                    Yes("Tear shows 4 x 3",Face(tear).Contains(Text("12点格挡","12 Block")));
                    int draws = Draws();
                    await ManualBalance(box);
                    Check("One Note's 30 plus 90 crosses the draw threshold",Draws()-draws,1);
                    Check("Box grants 90",ComboAmount,90);
                    Yes("New card also counts",Face(tear).Contains(Text("12点格挡","12 Block")));
                    await CardPileCmd.Add(State.Hand.Cards.Last(c => c != tear), PileType.Discard);
                    int block = Owner.Block;
                    Yes("Tear refreshes to 3 x 3",Face(tear).Contains(Text("9点格挡","9 Block")));
                    await ManualBalance(tear);
                    Check("Tear grants exactly 9",Owner.Block-block,9);
                    Check("No cards consumed",State.Hand.Cards.Count,3);
                    Check("No choices required",choices.Requests,asks);
                    break;
                }
                case "engine":
                {
                    await ManualBalance(await Add<Burst>());
                    await ManualBalance(await Add<NumberOne>());
                    await ManualBalance(await Add<Vibro>());
                    await ManualBalance(await Add<Combo>());
                    Check("4 hits with Burst and first contact", ComboAmount, 220);
                    int bpm = Bpm;
                    await ManualBalance(await Add<Jump>());
                    Check("One payment into Vibro", Bpm-bpm,30);
                    Check("No second first-contact bonus", ComboAmount,220);
                    await ManualBalance(await Add<ComboX2>());
                    Check("Refund and two contacts", ComboAmount,310);
                    Check("Refund does not pay Vibro again", Bpm-bpm,30);
                    break;
                }
                case "replay":
                {
                    var gum = await Add<Gumbarlzo>();
                    var window = await Add<HitWindow>();
                    for(int i=0;i<8;i++) await Add<StrikePippi>(PileType.Draw);
                    int draws = Draws();
                    await ManualBalance(window);
                    Check("Window draws four", Draws()-draws, 4);
                    Yes("Replay names the skill",Face(gum).Contains(window.Title));
                    await ManualBalance(gum);
                    Check("Replay draws another four",Draws()-draws,8);
                    Yes("The original stays discarded",window.Pile?.Type == PileType.Discard);
                    break;
                }
                case "encore":
                {
                    foreach (var c in State.DrawPile.Cards.ToArray()) await CardPileCmd.Add(c, PileType.Discard);
                    var one = await Add<DefendPippi>(PileType.Draw);
                    var two = await Add<StrikePippi>(PileType.Draw);
                    await ManualBalance(await Add<CapriccioInBlue>());
                    Check("First top card plays twice",Plays(one),2);
                    Check("Second top card plays twice",Plays(two),2);
                    await EmptyHand();
                    var strike = await Add<StrikePippi>();
                    choices.Preferred = strike;
                    int draws = Draws();
                    await ManualBalance(await Add<FuriosoMelodia>(upgrade:true));
                    Check("Furioso+ plays the selected card four times",Plays(strike),4);
                    Check("Only song change and Combo draw",Draws()-draws,2);
                    break;
                }
                case "redirect":
                {
                    await ManualBalance(await Add<CycleHit>());
                    int hp = Owner.CurrentHp, enemy = Enemy.CurrentHp;
                    int block = Owner.Block;
                    await DamageCmd.Attack(4).FromMonster(Enemy.Monster!).WithNoAttackerAnim().WithHitCount(2).Execute(_context);
                    Check("No incoming damage", hp-Owner.CurrentHp, 0);
                    Check("Both hits redirected",enemy-Enemy.CurrentHp,8);
                    Check("Redirect leaves shield intact",Owner.Block,block);
                    Yes("Mark is consumed once",!Enemy.HasPower<CycleHitPower>());
                    await DamageCmd.Attack(4).FromMonster(Enemy.Monster!).WithNoAttackerAnim().Execute(_context);
                    Check("Next attack hits HP or Block normally", hp + block - Owner.CurrentHp - Owner.Block, 4);
                    break;
                }
                case "tempo":
                {
                    var first = await Add<AiNoSukima>();
                    await ManualBalance(first);
                    int bpm = Bpm;
                    for (int i=0;i<9;i++) await Play<DefendPippi>();
                    Check("Ai rewards even the ninth skill",Bpm-bpm,9*15);
                    var flash = await Add<FlashlightMod>();
                    bpm = Bpm;
                    int n = Hits();
                    Yes("Flashlight is a Skill",flash.Type == CardType.Skill);
                    await ManualBalance(flash);
                    Check("No hidden Flashlight hits",Hits()-n,0);
                    Check("Flashlight pays once and triggers both rewards",Bpm-bpm,-85);
                    break;
                }
                case "cleanup":
                {
                    var status = await Add<MegaCrit.Sts2.Core.Models.Cards.Dazed>();
                    var strike = await Add<StrikePippi>();
                    var erase = await Add<DeleteBeatmap>();
                    int draws = Draws(), asks = choices.Requests;
                    await ManualBalance(erase);
                    Yes("Only the status leaves the hand",status.Pile?.Type==PileType.Exhaust && strike.Pile==State.Hand);
                    Check("Draw two after cleanup",Draws()-draws,2);
                    Check("Cleanup has no selector",choices.Requests,asks);
                    var rain = await Add<TearRain>(upgrade:true);
                    await ManualBalance(await Add<TowerOfHeaven>());
                    int value = 4*(State.Hand.Cards.Count-1);
                    Yes("Tear Rain+ previews the hand before the song change",Face(rain).Contains(value.ToString()));
                    draws = Draws();
                    int block = Owner.Block;
                    await ManualBalance(rain);
                    Check("The switch still draws one",Draws()-draws,1);
                    Check("No change to the quoted Block",Owner.Block-block,value);
                    break;
                }
                case "guard":
                {
                    var lion = await Add<Lionheart>();
                    await CreatureCmd.GainBlock(Owner, 8, ValueProp.Unpowered, null);
                    int block = Owner.Block;
                    string expected = Text($"{block + 16}点伤害", $"{block + 16} damage");
                    Yes("Lionheart uses resulting Block", Face(lion).Contains(expected));
                    await Face29(lion, expected, "Repaint held Lionheart after Block changes");
                    int hp = Enemy.CurrentHp;
                    await ManualBalance(lion);
                    Check("Lionheart works at 0 Combo", Owner.Block, block + 16);
                    Check("Aimed preview matches HP lost", hp - Enemy.CurrentHp, Owner.Block);
                    Check("No hidden Combo charge", ComboAmount, 20);
                    await PowerCmd.Apply<DexterityPower>(_context,Owner,3,Owner,null);
                    var plus = await Add<Lionheart>(upgrade:true);
                    block = Owner.Block;
                    hp = Enemy.CurrentHp;
                    Yes("Lionheart+ includes Dexterity", Face(plus).Contains(Text($"{block + 25}点伤害", $"{block + 25} damage")));
                    await ManualBalance(plus);
                    Check("Upgraded Block", Owner.Block, block + 25);
                    Check("Upgraded attack", hp - Enemy.CurrentHp, Owner.Block);
                    break;
                }
                case "hits":
                {
                    var jump = await Add<FullScreenJump>();
                    var first = await Add<FirstStorm>();
                    await Face29(first, Text("点伤害2次", "enemies 2 times"), "First Storm starts at two");
                    int n = Hits();
                    await ManualBalance(await Add<Combo>());
                    Check("Four actual hits", Hits()-n, 4);
                    Check("Four contacts, no bonus", ComboAmount, 80);
                    Yes("Late First Storm has no bonus clause", !Face(first).Contains(Text("2次","2 times")));
                    await Face29(jump, Text("点伤害2次", "enemies 2 times"), "Full screen at low Combo");
                    n = Hits();
                    await ManualBalance(await Add<Pippi.PippiCode.Cards.Stream>(upgrade:true));
                    Check("Six contacts", Hits()-n, 6);
                    Check("Only contact rewards", ComboAmount, 200);
                    await Face29(jump, Text("点伤害3次","enemies 3 times"), "200 Combo repaints held jump");
                    Yes("No duplicate threshold text", !Face(jump).Contains("Combo"));
                    n = Hits();
                    await ManualBalance(jump);
                    Check("Three hits on every target", Hits()-n, 3 * Combat.HittableEnemies.Count);
                    n = Hits();
                    await ManualBalance(await Add<DoubleNote>());
                    Check("Double Note always hits twice", Hits()-n, 2);
                    var reupload = await Add<Reupload>();
                    var song = await Add<Uta>(PileType.Exhaust);
                    await Add<StrikePippi>(PileType.Exhaust);
                    await Face29(reupload, Text("点伤害3次", "damage 3 times"), "Two exhausts are two extra hits");
                    await CardPileCmd.Add(song, PileType.Discard);
                    await Face29(reupload, Text("点伤害2次", "damage 2 times"), "Reupload updates when a card leaves exhaust");
                    n = Hits();
                    await ManualBalance(reupload);
                    Check("Reupload actual contacts", Hits()-n, 2);
                    await CardCmd.Exhaust(_context,await Add<DefendPippi>());
                    Yes("Uta still comes back", song.Pile == State.Hand);
                    n = Hits();
                    await ManualBalance(song);
                    Check("Uta has no second scaling rule", Hits()-n, 1);
                    break;
                }
                case "targets":
                {
                    int old = Owner.Block, draws = Draws();
                    var mark = await Add<Bookmark>(upgrade:true);
                    Check("Upgraded mark costs zero", mark.EnergyCost.GetAmountToSpend(), 0);
                    await ManualBalance(mark);
                    Check("No incidental guard",Owner.Block,old);
                    Check("No incidental draw",Draws(),draws);
                    Check("Mark still applies",Enemy.GetPowerAmount<BookmarkPower>(),50);
                    int bpm = Bpm;
                    await ManualBalance(await Add<OffsetShift>(upgrade:true));
                    Check("No Offset payment",Bpm,bpm+10);
                    foreach (var foe in Combat.HittableEnemies)
                    {
                        Check("Both debuffs on each enemy",foe.GetPowerAmount<VulnerablePower>(),3);
                        Check("Both debuffs on each enemy",foe.GetPowerAmount<WeakPower>(),3);
                    }
                    int n = Hits();
                    await ManualBalance(await Add<SideToSide>());
                    Check("Left and right",Hits()-n,2);
                    Check("No bonus beyond hits", ComboAmount,40);
                    Check("No additional Vulnerable",Enemy.GetPowerAmount<VulnerablePower>(),3);
                    var ar = await Add<HighAr>();
                    await ManualBalance(ar);
                    Check("Fixed Vulnerable",Enemy.GetPowerAmount<VulnerablePower>(),5);
                    break;
                }
                case "pick":
                {
                    var attack = await Add<YomiYori>(PileType.Draw);
                    choices.Preferred = attack;
                    await ManualBalance(await Add<SkipIntro>());
                    Yes("At zero Combo choose the attack", attack.Pile == State.Hand);
                    Check("It is free", attack.EnergyCost.GetAmountToSpend(),0);
                    int energy = State.Energy;
                    await ManualBalance(attack);
                    Check("No energy spent", State.Energy, energy);
                    await EmptyHand();
                    int block = Owner.Block;
                    var edit = await Add<MapEditor>();
                    var a = await Add<StrikePippi>();
                    var b = await Add<DefendPippi>();
                    choices.Preferred = null;
                    choices.Count = 2;
                    await ManualBalance(edit);
                    choices.Count = null;
                    Check("No extra Block",Owner.Block,block);
                    Yes("Only chosen cards upgrade and retain",a.IsUpgraded && b.IsUpgraded && a.ShouldRetainThisTurn && b.ShouldRetainThisTurn);
                    await EmptyHand();
                    var free = await Add<HitWindow>();
                    var second = await Add<PenDefense>();
                    int requests = choices.Requests;
                    choices.Preferred = null;
                    int tempo = Bpm;
                    await ManualBalance(await Add<Quaver>(upgrade:true));
                    Check("Upgraded Quaver pays ten then earns Skill BPM",Bpm,tempo);
                    Check("No Quaver prompt",choices.Requests,requests);
                    Check("The next skill is free",free.EnergyCost.GetAmountToSpend(),0);
                    await ManualBalance(free);
                    Check("Only one skill is free",second.EnergyCost.GetAmountToSpend(),1);
                    Check("Quaver has no block",Owner.Block,block);
                    break;
                }
                case "cut":
                {
                    // Keep the draw pile free of incidental effects when checking the exact play count.
                    foreach (var c in State.DrawPile.Cards.ToArray()) await CardPileCmd.Add(c, PileType.Discard);
                    var attacks = new List<CardModel>();
                    for (int i = 0; i < 4; i++) attacks.Add(await Add<StrikePippi>(PileType.Draw));
                    choices.Count = 0;
                    await ManualBalance(await Add<RuleCut>());
                    Check("No free initial attack", attacks.Sum(Plays), 0);
                    var a = await Add<DefendPippi>();
                    var b = await Add<DefendPippi>();
                    choices.Count = 2;
                    await ManualBalance(await Add<RuleCut>());
                    choices.Count = null;
                    Yes("Both choices exhausted", a.Pile?.Type == PileType.Exhaust && b.Pile?.Type == PileType.Exhaust);
                    Check("Two cards for two attacks", attacks.Sum(Plays), 2);
                    Check("Both contacts earn normal Combo", ComboAmount, 40);
                    break;
                }
                case "powers":
                {
                    await ManualBalance(await Add<SpunOutMod>(upgrade:true));
                    await PlayerCmd.LoseEnergy(State.Energy - 2, player);
                    int block = Owner.Block;
                    var foes = Combat.HittableEnemies.ToArray();
                    int hp = foes.Sum(c => c.CurrentHp);
                    await Owner.GetPower<SpunOutModPower>()!.AfterAutoPostPlayPhaseEntered(_context, player);
                    Check("Spun Out+ hits twice at two energy", hp - foes.Sum(c => c.CurrentHp), foes.Length * 2 * 40);
                    Check("No added Block from Spun Out+", Owner.Block, block);
                    await PlayerCmd.LoseEnergy(2, player);
                    hp = foes.Sum(c => c.CurrentHp);
                    await Owner.GetPower<SpunOutModPower>()!.AfterAutoPostPlayPhaseEntered(_context, player);
                    Check("Zero energy gives zero spins", hp - foes.Sum(c => c.CurrentHp), 0);
                    await PlayerCmd.GainEnergy(2, player);
                    var pp = await Add<PpRework>(upgrade:true);
                    Check("Upgraded pp rework costs zero",pp.EnergyCost.GetAmountToSpend(),0);
                    var cheap = new List<CardModel>();
                    for (int i = 0; i < 6; i++) cheap.Add(await Add<HandSpeed>());
                    int draws = Draws();
                    await ManualBalance(pp);
                    Yes("At least one free card became more expensive",cheap.Any(c => c.EnergyCost.GetAmountToSpend() > 0));
                    Check("No added draw for an increase",Draws(),draws);
                    break;
                }
                case "songs":
                {
                    var blue = await Add<BlueZenith>();
                    SetReviewedCombo(1000);
                    Yes("One more Combo required", !blue.CanPlay() && Face(blue).Contains(Text("还需1 Combo","Need 1 more Combo")));
                    SetReviewedCombo(1001);
                    Yes("No stale threshold",blue.CanPlay() && !Face(blue).Contains("Combo"));
                    SetReviewedCombo(0);
                    var zenith = await Add<OperationZenithfall>(upgrade:true);
                    await Face29(zenith, Text("点伤害3次", "damage 3 times"), "Before opening a song");
                    var tower = await Add<TowerOfHeaven>();
                    int dex = Owner.GetPowerAmount<DexterityPower>();
                    await ManualBalance(tower);
                    Check("Tower grows itself",tower.DynamicVars.Block.IntValue,14);
                    Check("No incidental Dexterity",Owner.GetPowerAmount<DexterityPower>(),dex);
                    await Face29(zenith, Text("点伤害6次", "damage 6 times"), "Count upcoming switch once");
                    int n = Hits();
                    await ManualBalance(zenith);
                    Check("Zenith stays single target",Hits()-n,6);
                    var material = await Add<ImageMaterial>();
                    await ManualBalance(await Add<DoubleNote>());
                    Check("Earlier attacks still discount Image Material",material.EnergyCost.GetAmountToSpend(),0);
                    n = Hits();
                    await ManualBalance(material);
                    Check("No hidden change to all enemies",Hits()-n,4);
                    break;
                }
                default: throw new InvalidOperationException(suite);
            }
        }
    }
}
