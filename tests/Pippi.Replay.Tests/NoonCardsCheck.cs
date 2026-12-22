using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyNoonCards(string suite)
        {
            bool en = LocManager.Instance.Language == "eng";
            string Text(string english, string zh) => en ? english : zh;
            string Face(CardModel c) => PlainCardText(c.GetDescriptionForPile(PileType.Hand, Enemy));
            void Yes(string label, bool condition) => Check(label, condition ? 1 : 0, 1);

            switch (suite.Split('-')[^1])
            {
                case "number":
                {
                    SetReviewedCombo(300);
                    await ManualBalance(await Add<NumberOne>());
                    int hit = Owner.GetPowerAmount<CrossHundredPower>();
                    Yes("#1 native Power active", hit > 0);
                    var combo = Owner.GetPower<ComboPower>()!;
                    var earn = AccessTools.Method(typeof(ComboPower), "GainCombo");
                    var fightType = ModType("Character.PippiFight");
                    var fight = AccessTools.Method(fightType, "For").Invoke(null,[Owner])!;
                    var lose = AccessTools.Method(fightType, "LoseCombo");
                    Task Gain(int amount) => (Task)earn.Invoke(combo,[_context,amount,null])!;
                    int foes = Combat.HittableEnemies.Count;
                    int hp = AllHp29();
                    await Gain(40);
                    Check("#1 40 Combo without crossing any earned hundred", hp - AllHp29(), 0);
                    Check("#1 real Combo loss", await (Task<int>)lose.Invoke(fight,[Owner,60])!, 60);
                    await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);
                    await AdvanceBalance();
                    foreach (var target in Combat.HittableEnemies)
                        await CreatureCmd.LoseBlock(_context,target,target.Block,null);
                    hp = AllHp29();
                    await Gain(60);
                    Check("#1 40 and 60 across a turn/loss pulse once", hp - AllHp29(), hit * foes);
                    hp = AllHp29();
                    await Gain(250);
                    Check("#1 250 pulses twice", hp - AllHp29(), hit * foes * 2);
                    hp = AllHp29();
                    await Gain(50);
                    Check("#1 250 carries its 50 remainder", hp - AllHp29(), hit * foes);
                    SetReviewedCombo(9990);
                    hp = AllHp29();
                    await Gain(1000);
                    Check("#1 gains actually capped at 10", ComboAmount, 10000);
                    Check("#1 overcap amount does not advance progress", hp - AllHp29(), 0);
                    SetReviewedCombo(200);
                    await Gain(90);
                    Check("#1 10 actual plus 90 pulses", hp - AllHp29(), hit * foes);
                    break;
                }

                case "kiai":
                {
                    SetReviewedCombo(0);
                    var kiai = await Add<KiaiTime>();
                    if (suite.StartsWith("normal-"))
                    {
                        Yes("Normal Kiai names its trigger", Face(kiai).Contains(Text("song change", "切歌")));
                        await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, 450-Bpm, Owner, null);
                        int before = AllHp29();
                        await ManualBalance(kiai);
                        Check("No peak bonus at 450 BPM", before - AllHp29(), 18);
                        Yes("Normal Kiai still exhausts", kiai.Pile?.Type == PileType.Exhaust);
                        int start = AllHp29();
                        await CardCmd.Exhaust(_context,await Add<DefendPippi>(PileType.Draw));
                        await CardCmd.Exhaust(_context,await Add<DefendPippi>(PileType.Discard));
                        Check("Normal has no Kiai follow-up damage", start - AllHp29(), 0);
                        var upgraded = await Add<KiaiTime>(upgrade:true);
                        before = AllHp29();
                        await ManualBalance(upgraded);
                        Check("Upgraded Kiai at 450 BPM", before - AllHp29(), 24);
                        await Play<TowerOfHeaven>();
                        await PowerCmd.Apply<StrengthPower>(_context, Owner, 2, Owner, null);
                        before = AllHp29();
                        await Play<AngeDuBlancPur>();
                        Check("Song change plays both with Strength", before - AllHp29(), 20 + 26);
                        Check("Both return to the Exhaust Pile", new[] { kiai, upgraded }.Count(c => c.Pile?.Type == PileType.Exhaust), 2);
                        break;
                    }
                    string Rule(int hit) => Text($"While in your Exhaust Pile, deal {hit} damage to a random enemy whenever you Exhaust another card.",
                        $"在消耗牌堆时，你每消耗一张牌，对随机敌人造成{hit}点伤害。");
                    await Face29(kiai, Rule(4), "Kiai hand shows the short rule");
                    int damage = kiai.DynamicVars.Damage.IntValue, echo = kiai.DynamicVars["Echo"].IntValue;
                    Check("base attack", damage, 22);
                    Check("base echo", echo, 4);
                    int hp = AllHp29();
                    await ManualBalance(kiai);
                    Yes("Kiai enters the real exhaust pile", kiai.Pile?.Type == PileType.Exhaust);
                    Check("Kiai does not trigger on itself", hp - AllHp29(), damage);
                    await EmptyHand();
                    var skill = await Add<Warmup>();
                    hp = AllHp29();
                    await ManualBalance(skill);
                    Yes("played exhaust enters the exhaust pile", skill.Pile?.Type == PileType.Exhaust);
                    Check("Kiai procs for hand card played then exhausted", hp - AllHp29(), echo);

                    await EmptyHand();
                    var fuel = await Add<DefendPippi>();
                    hp = AllHp29();
                    await CardCmd.Exhaust(_context,fuel);
                    Check("Kiai still procs when a hand card is directly exhausted", hp - AllHp29(), echo);

                    async Task ExhaustFrom(PileType pile, int expected)
                    {
                        var other = await Add<DefendPippi>(pile);
                        int before = AllHp29();
                        await CardCmd.Exhaust(_context,other);
                        Yes("actual exhaust from " + pile, other.Pile?.Type == PileType.Exhaust);
                        Check("total Kiai damage from " + pile, before - AllHp29(), expected);
                    }
                    await ExhaustFrom(PileType.Draw, echo);
                    await ExhaustFrom(PileType.Discard, echo);

                    await EmptyHand();
                    await Tempo29(200);
                    var down = await Add<Down>();
                    down.BaseReplayCount = 1;
                    var amount = down.DynamicVars.Damage.IntValue;
                    hp = AllHp29();
                    await ManualBalance(down);
                    Check("native Down replay resolves twice", Plays(down),2);
                    Yes("native replay series moves to the exhaust pile once", down.Pile?.Type == PileType.Exhaust);
                    Check("Kiai handles actual replay-series exhaust once", hp - AllHp29(), 4 * amount + echo);

                    await EmptyHand();
                    hp = AllHp29();
                    var purge = await Add<HeatAbnormal>();
                    await ManualBalance(purge);
                    Yes("heat anomaly remains removed, not exhausted", purge.Pile?.Type != PileType.Exhaust);
                    Check("combat removal triggers no Kiai echo", hp - AllHp29(),0);

                    await EmptyHand();
                    var plus = await Add<KiaiTime>(upgrade:true);
                    await Face29(plus, Rule(5), "Kiai+ hand shows the short rule");
                    Check("upgraded attack", plus.DynamicVars.Damage.IntValue, 28);
                    Check("upgraded echo", plus.DynamicVars["Echo"].IntValue, 5);
                    hp = AllHp29();
                    await CardCmd.Exhaust(_context,plus);
                    Check("only the earlier copy reacts when Kiai+ itself is exhausted", hp - AllHp29(), echo);
                    await ExhaustFrom(PileType.Draw, 9);
                    await CardPileCmd.Add(kiai, PileType.Hand);
                    Yes("first copy left the exhaust pile", kiai.Pile?.Type == PileType.Hand);
                    await ExhaustFrom(PileType.Discard, 5);
                    await CardPileCmd.Add(plus, PileType.Discard);
                    await ExhaustFrom(PileType.Hand, 0);
                    hp = AllHp29();
                    await CardCmd.Exhaust(_context,plus);
                    Check("returning Kiai+ cannot trigger on itself", hp - AllHp29(), 0);
                    await ExhaustFrom(PileType.Draw, 5);
                    break;
                }

                case "inline":
                {
                    bool light = suite.StartsWith("light-");
                    int Contacts() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                        .Count(e => e.Dealer == Owner && e.Receiver.Side != Owner.Side);
                    string RandomHits(int n) => Text($"damage to a random enemy {n} times", $"点伤害{n}次");
                    var song = await Add<Mmmmmmm>(upgrade:true);
                    var other = await Add<Mmmmmmm>();
                    var strike = await Add<StrikePippi>();
                    await Face29(song, RandomHits(7), "Mmmmmmm+ starts with seven random hits");
                    await ManualBalance(await Add<SoundChimera>());
                    await ManualBalance(await Add<TowerOfHeaven>());
                    await Face29(song, light ? Text("3 damage to a random enemy 8 times","造成3点伤害8次") : RandomHits(8),
                        "Chimera updates the printed damage clause in the held hand");
                    await Face29(other, RandomHits(8), "base copy updates independently");
                    Yes("no second line to add by hand", !Face(song).Contains(Text("additional","多攻击"))
                        && !Face(song).Contains("Chimera") && !Face(song).Contains(RandomHits(7)));
                    if (!light) Yes("Normal has no second volley", !Face(song).Contains(Text("ALL enemies","所有敌人")));
                    int hp = AllHp29(), before = Contacts(), enemies = Combat.HittableEnemies.Count;
                    await ManualBalance(song);
                    Check("Eight random hits only", Contacts() - before, 8);
                    Check("Displayed damage matches eight actual hits", hp - AllHp29(), 8 * (light ? 3 : 7));
                    // The change caused by Mmmmmmm belongs to the next Attack.
                    await Face29(other, RandomHits(light ? 8 : 9), "next song change assigned once");
                    await ManualBalance(strike);
                    await Face29(other, RandomHits(light ? 7 : 9), "Light consumes and Normal keeps the bonus");
                    await ManualBalance(await Add<Quaver>());
                    await ManualBalance(await Add<NewBeginnings>());
                    await Face29(other, RandomHits(light ? 9 : 11), "stacked layers folded into same clause");
                    Yes("no preview changed the printed base damage", other.DynamicVars.Damage.BaseValue == (light ? 2 : 5));
                    break;
                }
                case "pry":
                {
                    bool light = suite.StartsWith("light-");
                    var bare = Combat.HittableEnemies.Last();
                    Yes("two separate preview targets", bare != Enemy && bare.Block == 0);
                    string Rule(bool plus) => light ? Text("plus the amount of Block removed", "加上移除的格挡值")
                        : plus ? Text("twice that much damage", "所移除格挡值两倍的伤害") : Text("that much damage", "等量伤害");
                    string Strike(int amount, int hits = 1) => Text($"Deal {amount} damage" +
                        (hits == 1 ? "." : $" {hits} times."), $"造成{amount}点伤害" + (hits == 1 ? "。" : $"{hits}次。"));

                    async Task CheckPry(bool plus, int shield, int expected, int unguarded, int hits = 1)
                    {
                        SetReviewedCombo(0);
                        if (shield > 0) await CreatureCmd.GainBlock(Enemy, shield, ValueProp.Unpowered, null);
                        var pry = await Add<PenPry>(upgrade:plus);
                        await Face29(pry, Rule(plus), "hand explains the calculation");
                        var view = NCard.FindOnTable(pry, PileType.Hand)!;
                        string Read() => PlainCardText(view.GetNode<RichTextLabel>("%DescriptionLabel").Text);
                        string before = Read();
                        int hp = Enemy.CurrentHp;
                        void Aim(MegaCrit.Sts2.Core.Entities.Creatures.Creature target, int damage, int count)
                        {
                            view.SetPreviewTarget(target);
                            string actual = Read();
                            ReportLine("AIM " + target.Block + " " + actual.Replace('\n',' '));
                            Yes("aim replaces the formula with " + Strike(damage,count),
                                actual.Contains(Strike(damage,count)) && !actual.Contains(Rule(plus)) &&
                                actual.Contains(Text("Remove all Block", "移除敌人的所有格挡")));
                        }
                        Aim(Enemy, expected, hits);
                        Aim(bare, unguarded, light ? hits : 1);
                        view.SetPreviewTarget(null);
                        Yes("cancel restores the entire original hand text", Read() == before);
                        Aim(Enemy, expected, hits);
                        Check("preview leaves block intact", Enemy.Block, shield);
                        Check("preview leaves HP intact", Enemy.CurrentHp, hp);
                        Check("preview does not earn Combo", ComboAmount, 0);
                        await ManualBalance(pry);
                        Check("actual strike after stripping block", hp - Enemy.CurrentHp, expected * hits);
                        Check("actual play removes block", Enemy.Block, 0);
                        Yes("discard restores the rule", PlainCardText(pry.GetDescriptionForPile(PileType.Discard)).Contains(Rule(plus)));
                    }

                    var deck = player.RunState.CreateCard(ModelDb.Card<PenPry>(), player);
                    foreach (bool plus in new[] { false, true })
                    {
                        if (plus) CardCmd.Upgrade(deck);
                        string face = PlainCardText(deck.GetDescriptionForPile(PileType.Deck));
                        ReportLine("DECK " + face.Replace('\n',' '));
                        Yes("deck explains the calculation", face.Contains(Rule(plus)));
                        await CheckPry(plus, 12, light ? (plus ? 24 : 20) : (plus ? 24 : 12), light ? (plus ? 12 : 8) : 0);
                    }
                    await PowerCmd.Apply<StrengthPower>(_context,Owner,2,Owner,null);
                    await CheckPry(false, 0, light ? 10 : 0, light ? 10 : 0);
                    await PowerCmd.Apply<VulnerablePower>(_context,Enemy,1,Owner,null);
                    await CheckPry(false, 10, light ? 30 : 18, light ? 10 : 0);
                    await PowerCmd.Remove<VulnerablePower>(Enemy);
                    await PowerCmd.Remove<StrengthPower>(Owner);
                    await PowerCmd.Apply<IntangiblePower>(_context,Enemy,1,Owner,null);
                    await CheckPry(false, 12, 1, light ? 8 : 0);
                    await PowerCmd.Remove<IntangiblePower>(Enemy);
                    await Play<SoundChimera>();
                    await Play<TowerOfHeaven>();
                    // Normal's two songs can grant Strength before we aim.
                    await PowerCmd.Remove<StrengthPower>(Owner);
                    await CheckPry(false, 12, light ? 20 : 12, light ? 8 : 0, 2);
                    break;
                }
                case "target":
                {
                    var chord = await Add<ChordSnap>();
                    await Play<SoundChimera>();
                    await Play<TowerOfHeaven>();
                    var clean = Combat.HittableEnemies.Last();
                    Yes("two enemies to aim at", clean != Enemy);
                    await PowerCmd.Apply<WeakPower>(_context, Enemy, 3, Owner, null);
                    await PowerCmd.Apply<VulnerablePower>(_context, Enemy, 1, Owner, null);
                    void Aim(MegaCrit.Sts2.Core.Entities.Creatures.Creature target, int hits)
                    {
                        chord.UpdateDynamicVarPreview(CardPreviewMode.Normal, target, chord.DynamicVars);
                        var face = PlainCardText(chord.GetDescriptionForPile(PileType.Hand, target));
                        ReportLine("AIM " + face);
                        Yes($"target debuffs and pending hit total {hits}",
                            face.Contains(Text($"damage {hits} times",$"点伤害{hits}次")));
                    }
                    Aim(Enemy, 5);
                    Aim(clean, 3);
                    Aim(Enemy, 5);
                    int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                        .Count(e => e.Dealer == Owner && e.Receiver.Side != Owner.Side);
                    int before = Hits();
                    await ManualBalance(chord);
                    Check("hover never spends the bonus and actual hits match", Hits() - before, 5);
                    if (suite.StartsWith("light-"))
                    {
                        var one = await Add<StrikePippi>();
                        var two = await Add<StrikePippi>();
                        await RelicCmd.Obtain<TwinSticks>(player);
                        await Play<DoubleTimeMod>();
                        await Face29(one, Text("damage 3 times","点伤害3次"), "single hit with Sticks and DT");
                        before = Hits();
                        await ManualBalance(one);
                        Check("Sticks and DT consumed just once", Hits() - before,3);
                        await Face29(two, Text("damage.","点伤害。"), "no stale Sticks hit on remaining Strike");
                    }
                    break;
                }
                case "matrix":
                {
                    await Play<SoundChimera>();
                    await Play<TowerOfHeaven>();
                    SetReviewedCombo(125);
                    int scanned = 0;
                    foreach (var source in ModelDb.All.OfType<PippiCard>().Where(c => c.Type == CardType.Attack))
                    {
                        var copy = Combat.CreateCard(source, player);
                        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Discard, player);
                        for (int i = 0; i < 2; ++i)
                        {
                            if (i == 1 && copy.IsUpgradable) CardCmd.Upgrade(copy);
                            string text = PlainCardText(copy.GetDescriptionForPile(PileType.Discard, Enemy));
                            if (suite.StartsWith("normal-") && source is Lionheart) Yes("Off-hand Lionheart describes Block instead of displaying zero", text.Contains(en ? "equal to your Block" : "等同于你格挡值"));
                            ReportLine($"HITS {source.GetType().Name} {i} {text.Replace('\n',' ')}");
                            Yes($"inline hits {source.Id} {i}", !text.Contains('{') && !text.Contains("MISSING")
                                && !text.Contains("Chimera") && !text.Contains("additional time")
                                && !text.Contains("\n多攻击")
                                && System.Text.RegularExpressions.Regex.IsMatch(text,
                                    en ? @"damage[^.\n]*?\b(?:[2-9]|[1-9]\d+) times" : @"伤害(?:[2-9]|[1-9]\d+)次"));
                        }
                        ++scanned;
                    }
                    Check("all attack templates, base and upgraded", scanned, suite.StartsWith("light-") ? 54 : 53);
                    break;
                }
                case "hits":
                {
                    var strike = await Add<StrikePippi>();
                    var spare = await Add<StrikePippi>();
                    var down = await Add<Down>();
                    var mixed = await Add<Overaim>();
                    var zenith = await Add<OperationZenithfall>(upgrade:true);
                    int strikeDamage = strike.DynamicVars.Damage.IntValue;
                    int downDamage = down.DynamicVars.Damage.IntValue;
                    await ManualBalance(await Add<SoundChimera>());
                    await ManualBalance(await Add<Quaver>());
                    // Circles! is an Attack; use a second Skill so the first bonus survives.
                    await ManualBalance(await Add<TowerOfHeaven>());
                    ReportLine("model before check: " + Face(strike));
                    await Face29(strike,Text($"{strikeDamage} damage 3 times",$"{strikeDamage}点伤害3次"),
                        "Sound Chimera updates existing single-hit hand UI");
                    await Face29(down,Text($"{downDamage} damage 4 times",$"{downDamage}点伤害4次"),
                        "Sound Chimera updates existing multi-hit hand UI");
                    await Face29(mixed,Text("damage 3 times","点伤害3次"),
                        "Overaim shows total hits on its primary target");
                    Yes("Overaim splash stays at one hit", Face(mixed).Contains(Text("Deal 16 to","造成16点伤害。"))
                        && !Face(mixed).Contains(Text("additional time","多攻击")));
                    await Face29(zenith,Text("9 damage 11 times","9点伤害11次"),
                        "Zenith combines imminent song change and additional hits once");
                    Yes("Zenith explanation drops the base-three and actual qualifier",
                        !Face(zenith).Contains(Text("base 3 hits","基础3次"))
                        && !Face(zenith).Contains(Text("actual song","实际切歌")));
                    int hp = Enemy.CurrentHp;
                    await ManualBalance(strike);
                    Check("shown three hits match actual native damage", hp-Enemy.CurrentHp,strikeDamage*3);

                    await Face29(spare,Text($"{strikeDamage} damage.",$"{strikeDamage}点伤害。"),
                        "pending hit bonus removed from cards after use");
                    await Face29(mixed,Text("damage. Deal 16 to","点伤害。对目标右侧"),
                        "Overaim reverts to its original damage line");
                    await Face29(zenith,Text("9 damage 9 times","9点伤害9次"),
                        "Zenith count no longer includes consumed bonus");
                    await ManualBalance(await Add<DoubleTimeMod>(upgrade:true));
                    Yes("DT+ whole replay not folded into a single card hit count",
                        !Face(spare).Contains(Text("damage 2 times","点伤害2次")));
                    hp = Enemy.CurrentHp;
                    await ManualBalance(spare);
                    Check("DT+ still replays the whole Attack", hp-Enemy.CurrentHp,strikeDamage*2);
                    break;
                }

                case "stream":
                {
                    var stream = await Add<StreamAttack>();
                    SetReviewedCombo(1);
                    await ManualBalance(await Add<SoundChimera>());
                    await ManualBalance(await Add<Quaver>());
                    int hitDamage = stream.DynamicVars["HitDamage"].IntValue;
                    await Face29(stream,Text($"{hitDamage} damage to a random enemy 0 times",$"随机对敌人造成{hitDamage}点伤害0次"),
                        "zero-base Stream does not invent a hit");
                    Yes("zero-base Stream does not advertise unusable additional hits",
                        !Face(stream).Contains(Text("additional time","多攻击")));
                    SetReviewedCombo(40);
                    await Face29(stream,Text($"{hitDamage} damage to a random enemy 3 times",$"随机对敌人造成{hitDamage}点伤害3次"),
                        "Stream folds the two valid base hits and one bonus");
                    int hp = AllHp29();
                    await ManualBalance(stream);
                    Check("Stream tooltip and native hits match", hp - AllHp29(),3*hitDamage);
                    break;
                }

                case "kyu":
                {
                    for (int upgrade = 0; upgrade < 2; upgrade++)
                    {
                        await EmptyHand();
                        foreach (var c in CardPile.GetCards(player,PileType.Draw,PileType.Discard).ToArray())
                            await CardPileCmd.Add(c,PileType.Exhaust);
                        for (int i = 0; i < 6; i++) await Add<DefendPippi>(PileType.Draw);
                        var song = await Add<KyuKurarin>(upgrade:upgrade>0);
                        // Standard first-song and repeat behavior, no unrelated sources.
                        int before = Owner.CurrentHp, expected = 3 + upgrade;
                        Check("Kyu-kurarin printed draw", song.DynamicVars["Cards"].IntValue,expected);
                        await ManualBalance(song);
                        Check("Kyu-kurarin actual draw", State.Hand.Cards.Count,expected);
                        Check("Kyu-kurarin HP cost unchanged", before-Owner.CurrentHp,2);
                    }
                    break;
                }
                default: throw new InvalidOperationException("Unexpected noon card suite " + suite);
            }
        }
    }
}
