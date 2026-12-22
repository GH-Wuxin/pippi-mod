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
                    await ManualBalance(await Add<Combo>());
                    Check("4 hits with Burst and first contact", ComboAmount, 220);
                    int bpm = Bpm;
                    await ManualBalance(await Add<Jump>());
                    Check("Spending Combo does not grant BPM", Bpm-bpm,0);
                    Check("No second first-contact bonus", ComboAmount,220);
                    await ManualBalance(await Add<ComboX2>());
                    Check("Refund and two contacts", ComboAmount,310);
                    Check("Refund does not grant BPM", Bpm-bpm,0);
                    break;
                }
                case "vibro":
                {
                    var vibro = await Add<Vibro>();
                    Yes("Vibro retains", vibro.Keywords.Contains(CardKeyword.Retain) && !vibro.Keywords.Contains(CardKeyword.Innate));
                    var upgraded = await Add<Vibro>(upgrade:true);
                    Yes("Vibro+ also starts in hand", upgraded.Keywords.Contains(CardKeyword.Retain) && upgraded.Keywords.Contains(CardKeyword.Innate));
                    SetReviewedCombo(30);
                    await PowerCmd.Apply<StrengthPower>(_context, Owner, 3, Owner, null);
                    await PowerCmd.Apply<WeakPower>(_context, Owner, 2, Enemy, null);
                    await PlayerCmd.SetEnergy(3, player);
                    int bpm = Bpm;
                    await ManualBalance(vibro);
                    Check("Double the two remaining energy", State.Energy, 4);
                    Check("Double Combo once", ComboAmount, 60);
                    Check("Double BPM", Bpm, 2 * bpm);
                    Check("Double Strength", Owner.GetPowerAmount<StrengthPower>(), 6);
                    Check("Leave debuffs alone", Owner.GetPowerAmount<WeakPower>(), 2);
                    break;
                }
                case "attacks":
                {
                    foreach (var card in State.DrawPile.Cards.ToArray()) await CardPileCmd.Add(card, PileType.Discard);
                    foreach (bool upgraded in new[] {false, true})
                    {
                        await PowerCmd.Remove<VulnerablePower>(Enemy);
                        var strike = await Add<StrikePippi>(PileType.Draw);
                        var rock = await Add<HardRockMod>(upgrade:upgraded);
                        int before = Hits();
                        await ManualBalance(rock);
                        Check("Hard Rock applies Vulnerable", Enemy.GetPowerAmount<VulnerablePower>(), upgraded ? 7 : 3);
                        var first = CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                            .Where(e => e.Dealer == Owner && e.Receiver.Side != Owner.Side).Skip(before).First();
                        Check("Vulnerable applies before Hard Rock damage", (int)first.Result.TotalDamage, upgraded ? 180 : 120);
                        Check("Hard Rock plays drawn attack", Plays(strike), upgraded ? 2 : 1);
                    }
                    await PowerCmd.Remove<VulnerablePower>(Enemy);
                    var other = Combat.HittableEnemies.Last();
                    await PowerCmd.Apply<ArtifactPower>(_context, other, 11, other, null);
                    int hp = Enemy.CurrentHp;
                    await ManualBalance(await Add<Ooparts>());
                    Check("OOPARTS initial damage", hp - Enemy.CurrentHp, 10);
                    Check("First OOPART", Enemy.GetPowerAmount<OopartPower>(), 7);
                    Check("Five Vulnerable", Enemy.GetPowerAmount<VulnerablePower>(), 5);
                    Check("Five Weak", Enemy.GetPowerAmount<WeakPower>(), 5);
                    Check("All eleven applications can be blocked", other.GetPowerAmount<ArtifactPower>(), 0);
                    Yes("Artifact prevented all effects", !other.HasPower<OopartPower>() && !other.HasPower<VulnerablePower>() && !other.HasPower<WeakPower>());
                    hp = other.CurrentHp;
                    await ManualBalance(await Add<Ooparts>(upgrade:true));
                    Check("OOPARTS+ damage", hp - other.CurrentHp, 20);
                    Check("Repeat OOPART", Enemy.GetPowerAmount<OopartPower>(), 8);
                    Check("Another seven Vulnerable", Enemy.GetPowerAmount<VulnerablePower>(), 12);
                    Check("Another seven Weak", Enemy.GetPowerAmount<WeakPower>(), 12);
                    Check("New target still takes seven", other.GetPowerAmount<OopartPower>(), 7);
                    break;
                }
                case "gifts":
                {
                    foreach (var card in State.DrawPile.Cards.ToArray()) await CardPileCmd.Add(card, PileType.Discard);
                    var first = await Add<DefendPippi>(PileType.Draw);
                    for (int i=0; i<9; i++) await Add<DefendPippi>(PileType.Draw);
                    choices.Preferred = first;
                    int draws = Draws();
                    await ManualBalance(await Add<FuriosoMelodia>());
                    Check("Furioso draws six before the choice", Draws() - draws, 6);
                    Check("Furioso plays a newly drawn card three times", Plays(first), 3);
                    foreach (bool upgraded in new[] {false, true})
                    {
                        await EmptyHand();
                        var padoru = await Add<Padoru>(upgrade:upgraded);
                        await ManualBalance(padoru);
                        var gifts = State.Hand.Cards.OfType<BeatmapCard>().ToArray();
                        Check("PADORU gives exactly three", gifts.Length, 3);
                        Check("Three distinct charts", gifts.Select(c => c.Id).Distinct().Count(), 3);
                        Yes("Only common charts, excluding PADORU", gifts.All(c => c.Rarity == CardRarity.Common && c is not Padoru));
                        Yes("Matching upgrade level", gifts.All(c => c.IsUpgraded == upgraded));
                        Yes("No gift discount", gifts.All(c => c.EnergyCost.GetWithModifiers(CostModifiers.Local) == c.EnergyCost.GetWithModifiers(CostModifiers.None)));
                        Yes("PADORU exhausts", padoru.Pile?.Type == PileType.Exhaust);
                    }
                    break;
                }
                case "modform":
                {
                    var galaxy = await Add<GalaxyCollapse>();
                    Check("Galaxy base cost", galaxy.EnergyCost.GetAmountToSpend(), 3);
                    CardCmd.Upgrade(galaxy);
                    Check("Galaxy upgraded cost", galaxy.EnergyCost.GetAmountToSpend(), 1);
                    await ManualBalance(galaxy);
                    Check("Galaxy raises the hand limit", Owner.GetPower<GalaxyCollapsePower>()!.ModifyMaxHandSizeLate(player,10), 13);
                    foreach (bool upgraded in new[] {false, true})
                    {
                        var form = await Add<ModForm>(upgrade:upgraded);
                        Check("Mod Form costs one", form.EnergyCost.GetAmountToSpend(), 1);
                        await ManualBalance(form);
                    }
                    Check("No instant Mod", State.Hand.Cards.OfType<PippiModCard>().Count(), 0);
                    foreach (var card in State.DrawPile.Cards.ToArray()) await CardPileCmd.Add(card, PileType.Discard);
                    for (int i=0; i<16; i++) await Add<DefendPippi>(PileType.Draw);
                    await CreatureCmd.GainBlock(Owner, 300, ValueProp.Unpowered, null);
                    await AdvanceBalance();
                    Check("Galaxy refills four energy", State.Energy, 4);
                    Check("Galaxy draws six", State.Hand.Cards.OfType<DefendPippi>().Count(), 6);
                    var mods = State.Hand.Cards.OfType<PippiModCard>().ToArray();
                    Check("One Mod per Form", mods.Length, 2);
                    Check("Only one Mod upgraded", mods.Count(c => c.IsUpgraded), 1);
                    Yes("Both free this turn", mods.All(c => c.EnergyCost.GetAmountToSpend() == 0));
                    var keep = mods.First(c => !c.IsUpgraded);
                    keep.GiveSingleTurnRetain();
                    await CreatureCmd.GainBlock(Owner, 300, ValueProp.Unpowered, null);
                    await AdvanceBalance();
                    Yes("Last turn's Mod costs energy again", keep.EnergyCost.GetAmountToSpend() > 0);
                    var fresh = State.Hand.Cards.OfType<PippiModCard>().Except(mods).ToArray();
                    Check("Next turn gives two new Mods", fresh.Length, 2);
                    Yes("Both new Mods free", fresh.All(c => c.EnergyCost.GetAmountToSpend() == 0));
                    break;
                }
                case "sequence":
                {
                    var zxz = await Add<KeySequence>(upgrade:true);
                    SetReviewedCombo(30);
                    await PlayerCmd.SetEnergy(0, player);
                    Yes("Z X Z+ cannot start for free at baseline BPM", !zxz.CanPlay());
                    await PlayerCmd.SetEnergy(1, player);
                    Yes("Z X Z spells out the sequence", Face(zxz).Contains(Text("连续打出一张攻击牌、一张技能牌和一张攻击牌", "an Attack, a Skill and an Attack in succession")));
                    await ManualBalance(zxz);
                    Check("Z X Z+ requires one energy", State.Energy, 0);
                    await ManualBalance(await Add<Jump>());
                    Check("First Jump spends thirty then earns twenty", ComboAmount, 20);
                    await ManualBalance(await Add<NewCombo>());
                    await ManualBalance(await Add<Jump>());
                    Check("First free Attack Skill Attack", State.Energy, 2);
                    await ManualBalance(await Add<PenLift>());
                    await ManualBalance(await Add<Jump>());
                    Check("Overlapping free sequence", State.Energy, 4);
                    break;
                }
                case "streamx":
                {
                    foreach (var (combo, energy, upgrade, hits) in new[]
                        { (44, 3, false, 2), (44, 2, true, 4), (14, 1, false, 0), (90, 0, false, 0) })
                    {
                        var stream = await Add<StreamAttack>(upgrade:upgrade);
                        SetReviewedCombo(combo);
                        await PlayerCmd.SetEnergy(energy, player);
                        Yes("Normal Stream Attack costs X", stream.EnergyCost.CostsX);
                        Check("X ignores the BPM reserve", stream.EnergyCost.GetAmountToSpend(), energy);
                        string desc = Face(stream);
                        Yes("Preview keeps formula and shows per-hit damage", desc.Contains("8×X")
                            && desc.Contains(Text($"每次造成{8*energy}点伤害，共{hits}次", $"{8*energy} damage per hit, {hits} hits")));
                        int hp = AllHp29(), before = Hits();
                        await ManualBalance(stream);
                        Check("Spend actual energy", State.Energy, 0);
                        Check("X captured before energy was spent", stream.EnergyCost.CapturedXValue, energy);
                        Check("Resolve hits from starting Combo", Hits()-before, hits);
                        Check("Damage is eight times X per hit", hp-AllHp29(), 8 * energy * hits);
                        Check("Combo is not spent", ComboAmount, combo + hits * 20);
                    }
                    await PlayerCmd.SetEnergy(4, player);
                    SetReviewedCombo(60);
                    int n = Hits();
                    await Play<StreamAttack>();
                    Check("An ordinary free autoplay spends no X", Hits()-n, 0);
                    Check("Autoplay leaves actual energy alone", State.Energy, 4);
                    break;
                }
                case "black":
                {
                    int targets = Combat.HittableEnemies.Count;
                    foreach (bool upgraded in new[] {false, true})
                    {
                        await EmptyHand();
                        var black = await Add<TheBigBlack>(upgrade:upgraded);
                        int hits = upgraded ? 20 : 15;
                        int hp = AllHp29(), before = Hits();
                        Check("Big Black costs three", black.EnergyCost.GetAmountToSpend(), 3);
                        await ManualBalance(black);
                        Check("Big Black hits each enemy", Hits()-before, hits*targets);
                        Check("Big Black deals three per hit", hp-AllHp29(), 3*hits*targets);
                    }
                    break;
                }
                case "moon":
                {
                    int targets = Combat.HittableEnemies.Count;
                    Yes("Multiple live enemies", targets > 1);
                    foreach (bool upgraded in new[] {false, true})
                    {
                        var moon = await Add<AFoolMoonNight>(upgrade:upgraded);
                        Yes("Each attack targets a random enemy", moon.TargetType == TargetType.RandomEnemy);
                        int n = Hits(), hp = AllHp29(), combo = ComboAmount;
                        await ManualBalance(moon);
                        Check("Three hits total across the group", Hits()-n, 3);
                        Check("Total damage", hp-AllHp29(), upgraded ? 27 : 18);
                        Check("Earn Combo for exactly three hits", ComboAmount-combo, 60);
                    }
                    int before = Hits();
                    await ManualBalance(await Add<RepeatSlider>());
                    Check("Repeat Slider still attacks every enemy four times", Hits()-before, 4 * targets);
                    break;
                }
                case "replay":
                {
                    var gum = await Add<Gumbarlzo>();
                    var window = await Add<HitWindow>();
                    for(int i=0;i<8;i++) await Add<StrikePippi>(PileType.Draw);
                    int draws = Draws();
                    int energy = State.Energy;
                    await ManualBalance(window);
                    Check("Hit Window spends two energy", energy - State.Energy, 2);
                    Check("Window draws four", Draws()-draws, 4);
                    Yes("Replay names the skill",Face(gum).Contains(window.Title));
                    await ManualBalance(gum);
                    Check("Replay draws another four",Draws()-draws,8);
                    Yes("The original stays discarded",window.Pile?.Type == PileType.Discard);
                    foreach (bool upgraded in new[] {false, true})
                    {
                        await EmptyHand();
                        var fuel = await Add<DefendPippi>();
                        var miss = await Add<Miss>(upgrade:upgraded);
                        choices.Preferred = fuel;
                        draws = Draws();
                        energy = State.Energy;
                        await ManualBalance(miss);
                        Check("Miss spends one energy", energy - State.Energy, 1);
                        Check("Miss draws after exhausting", Draws()-draws, upgraded ? 3 : 2);
                        Yes("Miss exhausts the chosen card", fuel.Pile?.Type == PileType.Exhaust);
                    }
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
                    Check("Six cards plus song change and Combo draw",Draws()-draws,8);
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
                    Yes("Flashlight is deleted after play",flash.Keywords.Contains(PippiCard.Delete) && flash.Pile == null);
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
                    string expected = Text($"{block + 12}点伤害", $"{block + 12} damage");
                    Yes("Lionheart uses resulting Block", Face(lion).Contains(expected));
                    await Face29(lion, expected, "Repaint held Lionheart after Block changes");
                    int hp = Enemy.CurrentHp;
                    await ManualBalance(lion);
                    Check("Lionheart works at 0 Combo", Owner.Block, block + 12);
                    Check("Aimed preview matches HP lost", hp - Enemy.CurrentHp, Owner.Block);
                    Check("No hidden Combo charge", ComboAmount, 20);
                    await PowerCmd.Apply<DexterityPower>(_context,Owner,3,Owner,null);
                    var plus = await Add<Lionheart>(upgrade:true);
                    block = Owner.Block;
                    hp = Enemy.CurrentHp;
                    Yes("Lionheart+ includes Dexterity", Face(plus).Contains(Text($"{block + 18}点伤害", $"{block + 18} damage")));
                    await ManualBalance(plus);
                    Check("Upgraded Block", Owner.Block, block + 18);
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
                case "twosongs":
                {
                    // At baseline BPM, empty draw and discard piles used to let
                    // these attacks redraw one another indefinitely at zero energy.
                    await CardPileCmd.RemoveFromCombat(State.AllCards.ToArray(),skipVisuals:true);
                    for (int i = 0; i < 8; i++) await Add<DefendPippi>();
                    var bass = await Add<BassdropFreaks>();
                    var ascent = await Add<AscensionToHeaven>();
                    await PlayerCmd.SetEnergy(0,player);
                    Check("No reserve at the start",Bpm,150);
                    Yes("Neither attack can start at zero",!bass.CanPlay() && !ascent.CanPlay());
                    await PlayerCmd.SetEnergy(2,player);
                    await ManualBalance(bass);
                    Check("First chart costs one",State.Energy,1);
                    await ManualBalance(ascent);
                    Check("New chart returns its cost once",State.Energy,1);
                    Yes("Bassdrop redraw is intact",bass.Pile == State.Hand);
                    await ManualBalance(bass);
                    Check("Repeated chart spends real energy",State.Energy,0);
                    Yes("Ascent is back but no longer playable",ascent.Pile == State.Hand && !ascent.CanPlay());
                    break;
                }
                case "prices":
                {
                    var originals = ModelDb.All.OfType<CardModel>().Where(c => c.GetType().Name is
                        "FlashOfSteel" or "PommelStrike" or "Impervious" or "Deflect" or "GoodInstincts" or
                        "Finesse" or "SecretWeapon" or "Hologram" or "Backflip" or "PanicButton").ToArray();
                    foreach (var source in originals)
                    {
                        var original = player.RunState.CreateCard(source, player);
                        for (int i = 0; i < 2; i++)
                        {
                            if (i > 0 && original.IsUpgradable) CardCmd.Upgrade(original);
                            string face = PlainCardText(original.GetDescriptionForPile(PileType.Deck, Enemy));
                            ReportLine($"BASEGAME {source.GetType().Name} {i} {original.EnergyCost.GetWithModifiers(CostModifiers.Local)} {original.Title} {face.Replace('\n',' ')}");
                        }
                    }
                    var affected = ModelDb.All.OfType<PippiCard>().Where(c => c is GenryuuKaiko or RuleCut
                        or EverythingWillFreeze or Quaver or MouIiKai or Uta or Bookmark or SongSelect or NumberOne
                        or AscensionToHeaven or BassdropFreaks or Gumbarlzo or NoTitle or TrueDjMag or HeatAbnormal
                        or DiscoPrince or YuuakuNoInori or KeySequence or SoundChimera or SuddenDeathMod or SkipIntro).ToArray();
                    Check("Twenty adjusted cards plus unchanged #1", affected.Length, 21);
                    foreach (var source in affected)
                    {
                        var card = player.RunState.CreateCard(source, player);
                        bool costUpgrade = card is YuuakuNoInori or KeySequence or SoundChimera or SuddenDeathMod or SkipIntro;
                        Check("Base price " + card.Id, card.EnergyCost.GetWithModifiers(CostModifiers.Local), costUpgrade ? 2 : 1);
                        string original = card.GetDescriptionForPile(PileType.Deck, Enemy);
                        CardCmd.Upgrade(card);
                        Check("Upgraded price " + card.Id, card.EnergyCost.GetWithModifiers(CostModifiers.Local), card is NumberOne ? 0 : 1);
                        if (card is not NumberOne && !costUpgrade)
                            Yes("Upgrade has a visible benefit " + card.Id, original != card.GetDescriptionForPile(PileType.Deck, Enemy));
                    }
                    foreach (bool up in new[] {false, true})
                    {
                        var save = await Add<SaveMe>(upgrade:up);
                        Check("Save Me still costs zero",save.EnergyCost.GetAmountToSpend(),0);
                        Yes("Save Me retains and deletes",save.Keywords.Contains(CardKeyword.Retain) && save.Keywords.Contains(PippiCard.Delete));
                        int block = Owner.Block;
                        await ManualBalance(save);
                        Check("Save Me actual block",Owner.Block-block,up ? 16 : 12);
                        Yes("Save Me leaves combat",save.Pile == null);
                    }
                    var mark = await Add<Bookmark>(upgrade:true);
                    Yes("Bookmark+ retains",mark.Keywords.Contains(CardKeyword.Retain));
                    await ManualBalance(mark);
                    Check("Bookmark+ keeps fifty percent",Enemy.GetPowerAmount<BookmarkPower>(),50);
                    break;
                }
                case "targets":
                {
                    int old = Owner.Block, draws = Draws();
                    var mark = await Add<Bookmark>(upgrade:true);
                    Check("Upgraded mark stays at one energy", mark.EnergyCost.GetAmountToSpend(), 1);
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
