using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using Stream = Pippi.PippiCode.Cards.Stream;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task CheckCharacterR3(string suite)
        {
            bool chinese = LocManager.Instance.Language == "zhs";
            void Yes(string label, bool predicate) => Check(label, predicate ? 1 : 0, 1);
            async Task SetTempo(int v)
            {
                if (v != Bpm)
                    await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, v - Bpm, Owner, null);
            }
            async Task Hit(int amount = 1, bool pierce = false) =>
                await CreatureCmd.Damage(_context, Owner, amount,
                    pierce ? ValueProp.Unpowered | ValueProp.Unblockable : ValueProp.Unpowered, Enemy);
            async Task ClearBlock() => await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
            async Task Next()
            {
                await CreatureCmd.GainBlock(Owner, 500, ValueProp.Unpowered, null);
                await AdvanceBalance();
                await EmptyHand();
                await PlayerCmd.GainEnergy(30, player);
            }
            var draw = PileType.Draw.GetPile(player);
            async Task EmptyDraw()
            {
                foreach (var card in draw.Cards.ToArray()) await CardPileCmd.Add(card, PileType.Discard);
            }
            int Str() => Owner.GetPowerAmount<StrengthPower>();
            int Dex() => Owner.GetPowerAmount<DexterityPower>();
            if (suite.StartsWith("light-"))
            {
                Check("One Note opening BPM", Bpm, 140);
                Check("One Note opening Combo", ComboAmount, 20);
            }
            switch (suite.Split('-')[^1])
            {
                case "tempo":
                {
                    await RelicCmd.Obtain<WootingKeyboard>(player);
                    await SetTempo(259);
                    int energy = State.Energy;
                    await SetTempo(260);
                    Check("Wooting exact threshold", State.Energy, energy + 1);
                    await SetTempo(275);
                    Check("No new credit above threshold", State.Energy, energy + 1);
                    await ManualBalance(await Add<Quaver>());
                    Check("Quaver paid before skill gain", Bpm, 260);
                    Check("Same card recross", State.Energy, energy + 2);
                    await SetTempo(259);
                    await SetTempo(330);
                    Check("Wooting over threshold", State.Energy, energy + 3);
                    await SetTempo(260);
                    Check("Falling not rising", State.Energy, energy + 3);
                    await Next();
                    Check("No legacy Wooting turn bonus", Bpm, 260);
                    await RelicCmd.Obtain<TabletStylus>(player);
                    await Play<DefendPippi>(extra: 1);
                    Check("Stylus counts replayed skills", Bpm, 280);
                    break;
                }
                case "tablet":
                {
                    var note = player.GetRelic<OneNote>()!;
                    await RelicCmd.Replace(note, note.GetUpgradeReplacement());
                    Yes("One Note replaced", player.GetRelic<OneNote>() == null && player.GetRelic<DrawingTablet>() != null);
                    await Next();
                    Check("Tablet turn 2 BPM", Bpm, 160);
                    Check("Tablet turn 2 Combo", ComboAmount, 40);
                    await Next();
                    Check("Tablet turn 3 BPM", Bpm, 180);
                    Check("Tablet turn 3 Combo", ComboAmount, 60);
                    break;
                }
                case "asa":
                {
                    await RelicCmd.Obtain<SayoKeypad>(player);
                    await Play<StrikePippi>();
                    await Play<DefendPippi>();
                    await Play<StrikePippi>();
                    Check("Autoplay ignored", Str() + Dex(), 0);
                    await ManualBalance(await Add<StrikePippi>());
                    await ManualBalance(await Add<DefendPippi>());
                    await Next();
                    await ManualBalance(await Add<StrikePippi>());
                    Check("No cross-turn sequence", Str() + Dex(), 0);
                    var repeat = await Add<DefendPippi>();
                    repeat.BaseReplayCount = 1;
                    await ManualBalance(repeat);
                    await CreatureCmd.LoseBlock(_context, Enemy, Enemy.Block, null);
                    await PowerCmd.Remove<WeakPower>(Owner);
                    int hp = Enemy.CurrentHp;
                    await ManualBalance(await Add<Stream>());
                    Check("Third attack already strengthened", hp - Enemy.CurrentHp, 16);
                    Check("O3C Strength", Str(), 1);
                    Check("O3C Dexterity", Dex(), 1);
                    await ManualBalance(await Add<StrikePippi>());
                    await ManualBalance(await Add<DefendPippi>());
                    await ManualBalance(await Add<StrikePippi>());
                    Check("No second award", Str() + Dex(), 2);
                    await Next();
                    Check("O3C persists", Str() + Dex(), 2);
                    break;
                }
                case "hits":
                {
                    await RelicCmd.Obtain<Mouse>(player);
                    var mouse = player.GetRelic<Mouse>()!;
                    await mouse.BeforeCombatStart();
                    Check("No flat Mouse Combo", ComboAmount, 20);
                    await Play<Stream>();
                    Check("Mouse + Stream", ComboAmount, 70);
                    Check("Mouse first group", mouse.DisplayAmount, 0);
                    await Play<StrikePippi>();
                    await Next();
                    Check("Mouse remainder persists", mouse.DisplayAmount, 1);
                    await Play<StrikePippi>(extra: 2);
                    Check("Fourth hit across turns and replays", ComboAmount, 130);
                    await RelicCmd.Obtain<DrumRoll>(player);
                    int before = ComboAmount;
                    await Play<Stream>();
                    Check("Mouse + Drum Roll + Stream", ComboAmount - before, 80);
                    int n = Combat.HittableEnemies.Count();
                    before = ComboAmount;
                    await Play<CrossScreen>();
                    Check("Hits count each enemy", ComboAmount - before, 10 * n + 20 * (n / 4));
                    Check("Area hit remainder", mouse.DisplayAmount, n % 4);
                    break;
                }
                case "roll":
                {
                    await RelicCmd.Obtain<DrumRoll>(player);
                    await RelicCmd.Obtain<Mouse>(player);
                    var mouse = player.GetRelic<Mouse>()!;
                    await ClearBlock();
                    await Play<SnapStop>();
                    Check("Zero damage earns no Drum Roll", ComboAmount, 20);
                    Check("Zero damage earns no Mouse", mouse.DisplayAmount, 0);
                    foreach (var target in Combat.HittableEnemies.ToArray())
                        await CardCmd.AutoPlay(_context, await Add<Overaim>(), target);
                    Check("Two attacks and one Overaim splash; recoil excluded", ComboAmount, 50);
                    Check("Mouse includes splash, excludes recoil", mouse.DisplayAmount, 3);
                    await Play<StrikePippi>();
                    Check("Fourth hit credits both", ComboAmount, 80);
                    SetReviewedCombo(190);
                    int hp = Combat.HittableEnemies.Sum(e => e.CurrentHp);
                    await Play<SideToSide>();
                    Check("Roll credit after both attacks", hp - Combat.HittableEnemies.Sum(e => e.CurrentHp), 16);
                    Check("Roll credited once on resolution", ComboAmount, 210);
                    Check("Strength earned after play", Str(), 1);
                    break;
                }
                case "songs":
                {
                    await RelicCmd.Obtain<OsuStable>(player);
                    await RelicCmd.Obtain<Headphones>(player);
                    await EmptyDraw();
                    var leading = await Add<CycleHit>(PileType.Draw);
                    var skip = await Add<NewBeginnings>(PileType.Draw);
                    var filler = await Add<DefendPippi>(PileType.Draw);
                    var next = await Add<Quaver>(PileType.Draw);
                    var other = await Add<Circles>(PileType.Draw);
                    await Play<NewBeginnings>();
                    Yes("Base draw resolves before osu!", leading.Pile == State.Hand && next.Pile == State.Hand);
                    Yes("Same song skipped, order preserved", draw.Cards.SequenceEqual(new[] {skip, filler, other}));
                    Check("First song does not switch", Bpm, 145);
                    await Play<Circles>();
                    Yes("Only once per turn", other.Pile == draw);
                    Check("First switch", Bpm, 155);
                    await Play<Circles>();
                    Check("Same song does not switch", Bpm, 155);
                    await Play<CycleHit>();
                    Check("Second switch", Bpm, 170);
                    await Next();
                    await EmptyDraw();
                    var same = await Add<Circles>(PileType.Draw);
                    await Play<Circles>();
                    Yes("No target: no shuffle", draw.Cards.Count == 1 && same.Pile == draw);
                    await Play<CycleHit>();
                    Yes("21 a miss preserves the opportunity", same.Pile == State.Hand);
                    break;
                }
                case "fusion":
                {
                    await RelicCmd.Obtain<Lazer>(player);
                    await PowerCmd.Apply<DexterityPower>(_context, Owner, 4, Owner, null);
                    SetReviewedCombo(199);
                    await ClearBlock();
                    await HookEndForCharts();
                    Check("Lazer ignores Dexterity", Owner.Block, 3);
                    Check("Lazer does not spend Combo", ComboAmount, 199);
                    await Hit(pierce: true);
                    Check("Lazer does not protect", ComboAmount, 194);
                    await RelicCmd.Obtain<OsuStable>(player);
                    Yes("peppy fusion", player.GetRelic<Peppy>() != null && player.GetRelic<OsuStable>() == null && player.GetRelic<Lazer>() == null);
                    await EmptyDraw();
                    var beat = await Add<CycleHit>(PileType.Draw);
                    var second = await Add<CycleHit>(PileType.Draw);
                    await Play<Circles>(extra: 1);
                    Yes("Inherits single draw", beat.Pile == State.Hand && second.Pile == draw);
                    Check("No same-song Combo", ComboAmount, 214);
                    await Play<CycleHit>();
                    Check("Switch reward", ComboAmount, 234);
                    await Hit(pierce: true);
                    Check("peppy prevents injury", ComboAmount, 234);
                    await Play<NewCombo>();
                    Check("peppy does not prevent payment", ComboAmount, 184);
                    await ClearBlock();
                    await HookEndForCharts();
                    Check("Inherits Lazer once, uses current Combo", Owner.Block, 3);
                    break;
                }
                case "retry":
                {
                    await RelicCmd.Obtain<RetryRelic>(player);
                    var retry = player.GetRelic<RetryRelic>()!;
                    foreach (int count in new [] { 0, 1, 3 })
                    {
                        await EmptyHand();
                        await EmptyDraw();
                        for (int i=0;i<4;i++) { await Add<StrikePippi>(); await Add<DefendPippi>(PileType.Draw); }
                        choices.Count = count;
                        await retry.AfterPlayerTurnStartLate(_context, player);
                        Check("Retry maximum", choices.LastLimit, 3);
                        Check($"Retry exhausted {count}", State.Hand.Cards.OfType<StrikePippi>().Count(), 4 - count);
                        Check($"Retry drew {count}", State.Hand.Cards.OfType<DefendPippi>().Count(), count);
                    }
                    choices.Count = null;
                    await Next();
                    await Add<StrikePippi>();
                    int calls = choices.Requests;
                    await retry.AfterPlayerTurnStartLate(_context, player);
                    Check("Retry only first turn", choices.Requests, calls);
                    break;
                }
                case "guard":
                {
                    await ClearBlock();
                    int hp = Enemy.CurrentHp;
                    await Play<SnapStop>();
                    Check("No base damage", hp - Enemy.CurrentHp, 0);
                    Check("Weak with no Block", Enemy.GetPowerAmount<WeakPower>(), 1);
                    await CreatureCmd.GainBlock(Owner, 11, ValueProp.Unpowered, null);
                    hp = Enemy.CurrentHp;
                    await Play<SnapStop>(true);
                    Check("Actual block damage", hp - Enemy.CurrentHp, 11);
                    Check("Snap Stop keeps Block", Owner.Block, 11);
                    Check("Upgraded Weak", Enemy.GetPowerAmount<WeakPower>(), 3);
                    SetReviewedCombo(110);
                    for (int i=0;i<5;i++) await Hit(4);
                    Check("11 block vs five x 4", ComboAmount, 95);
                    SetReviewedCombo(110);
                    await CreatureCmd.GainBlock(Owner, 12, ValueProp.Unpowered, null);
                    for (int i=0;i<5;i++) await Hit(4);
                    Check("12 block vs five x 4", ComboAmount, 100);
                    SetReviewedCombo(110);
                    await Hit(20);
                    Check("One big hit", ComboAmount, 105);
                    SetReviewedCombo(3);
                    await Hit();
                    Check("Combo never negative", ComboAmount, 0);
                    break;
                }
                case "normal":
                {
                    await RelicCmd.Obtain<WootingKeyboard>(player);
                    int energy = State.Energy;
                    await SetTempo(260);
                    Check("Normal Wooting not on crossing", State.Energy, energy);
                    await Next();
                    Check("Normal Wooting start of turn", Bpm, 270);
                    SetReviewedCombo(100);
                    await Hit(pierce:true);
                    await Hit(pierce:true);
                    Check("Normal injury only once per cycle", ComboAmount, 80);
                    break;
                }
                case "text":
                {
                    Yes("Requested language", chinese != suite.Contains("-english-"));
                    void Text<T>(string zh, string en) where T : RelicModel
                    {
                        var text = ModelDb.Relic<T>().DynamicDescription.GetFormattedText();
                        Yes("Light text " + typeof(T).Name, text.Contains(chinese ? zh : en) && !text.Contains("MISSING"));
                        ReportLine("RELIC " + typeof(T).Name + " " + text);
                    }
                    Text<WootingKeyboard>("260", "260");
                    Text<OsuStable>("不同曲目", "different song");
                    Text<Lazer>("50", "50");
                    Text<Mouse>("命中", "hits");
                    Text<Headphones>("10 BPM", "10 BPM");
                    Text<SayoKeypad>("攻击→技能→攻击", "Attack → Skill → Attack");
                    Text<TabletStylus>("改为获得10 BPM", "10 BPM total");
                    Text<DrumRoll>("每次命中获得10 Combo", "10 Combo per hit");
                    Text<OneNote>("20 Combo", "20 Combo");
                    Text<DrawingTablet>("20 Combo", "20 Combo");
                    Text<RetryRelic>("等量", "that many");
                    Text<Peppy>("20 Combo", "20 Combo");
                    Text<Peppy>("受伤不再失去 Combo", "Taking damage no longer costs Combo");
                    foreach (bool upgrade in new [] {false, true})
                    {
                        var snap = await Add<SnapStop>(upgrade:upgrade);
                        string text = snap.GetDescriptionForPile(PileType.Hand,Enemy);
                        Check("Snap Stop cost", snap.EnergyCost.GetWithModifiers(CostModifiers.All), 1);
                        Yes("Snap Stop Weak",text.Contains(chinese ? "虚弱" : "Weak") && text.Contains(upgrade ? "2" : "1"));
                        ReportLine("SNAP " + text.Replace('\n',' '));
                    }
                    break;
                }
                default: throw new ArgumentException(suite);
            }
        }
    }
}
