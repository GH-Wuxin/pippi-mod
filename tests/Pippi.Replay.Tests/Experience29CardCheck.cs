using Godot;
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
        private async Task Tempo29(int bpm) =>
            await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, bpm - Bpm, Owner, null);
        private int AllHp29() => Combat.HittableEnemies.Sum(creature => creature.CurrentHp);

        private async Task Face29(CardModel card, string text, string label)
        {
            await WaitFor(() => NCard.FindOnTable(card, PileType.Hand)?.GetNodeOrNull<RichTextLabel>("%DescriptionLabel")
                is { } view && PlainCardText(view.Text).Contains(text, StringComparison.Ordinal), "live face: " + label + " [" + text + "]");
            var face = NCard.FindOnTable(card, PileType.Hand)!.GetNode<RichTextLabel>("%DescriptionLabel");
            ReportLine("FACE " + label + ": " + PlainCardText(face.Text).Replace('\n', ' '));
            Check(label, 1, 1);
        }

        private async Task VerifyExperience29(string suite)
        {
            bool english = suite.Contains("-english-");
            string Which(string en, string zh) => english ? en : zh;
            switch (suite.Split('-')[^1])
            {
                case "preview":
                {
                    await Tempo29(347);
                    await PowerCmd.Remove<DexterityPower>(Owner);
                    var heaven = await Add<AscensionToHeaven>();
                    await Face29(heaven, Which("4 damage 6 times", "4点伤害6次"), "02 Ascent 347 BPM");
                    int hp = Enemy.CurrentHp;
                    await ManualBalance(heaven);
                    Check("02 Ascent actual 4 x 6", hp - Enemy.CurrentHp, 24);
                    await ManualBalance(await Add<NewBeginnings>());
                    await ManualBalance(await Add<Circles>());
                    var love = await Add<MyLove>();
                    var finish = await Add<OperationZenithfall>(upgrade:true);
                    await Face29(love, Which("3 Block 5 times", "格挡5次"), "02 My Love anticipates switch three");
                    await Face29(finish, Which("9 damage 9 times", "9点伤害9次"), "02 Zenithfall+ anticipates switch three");
                    int block = Owner.Block;
                    await ManualBalance(love);
                    Check("02 My Love actual five grants plus song Block", Owner.Block - block, 17);
                    await Face29(finish, Which("9 damage 11 times", "9点伤害11次"), "02 held Zenithfall+ refreshes");
                    hp = Enemy.CurrentHp;
                    await ManualBalance(finish);
                    Check("02 Zenithfall actual 9 x 11", hp - Enemy.CurrentHp, 99);

                    await Add<DefendPippi>(PileType.Exhaust);
                    await Add<StrikePippi>(PileType.Exhaust);
                    var upload = await Add<Reupload>();
                    int hits = 1 + PileType.Exhaust.GetPile(player).Cards.Count;
                    await Face29(upload, Which($"5 damage {hits} times", $"5点伤害{hits}次"), "02 Reupload reads current Exhaust");
                    hp = Enemy.CurrentHp;
                    await ManualBalance(upload);
                    Check("02 Reupload actual segments", hp - Enemy.CurrentHp, 5 * hits);
                    break;
                }
                case "variables":
                {
                    var ar = await Add<HighAr>();
                    await Face29(ar, Which("16 damage", "16点伤害"), "03 High AR base while held");
                    await ManualBalance(await Add<Quaver>());
                    await ManualBalance(await Add<Down>());
                    await Face29(ar, Which("32 damage", "32点伤害"), "03 High AR after two BPM payments");
                    int hp = Enemy.CurrentHp;
                    Check("03 High AR printed value not overwritten", ar.DynamicVars.Damage.IntValue, 16);
                    await ManualBalance(ar);
                    Check("03 High AR actual damage", hp - Enemy.CurrentHp, 32);

                    await EmptyHand();
                    var rest = await Add<BreakSection>();
                    var hold = await Add<DefendPippi>();
                    hold.GiveSingleTurnRetain();
                    await Face29(rest, Which("11 Block", "11点格挡"), "03 Break Section previews retained card");
                    int block = Owner.Block;
                    await ManualBalance(rest);
                    Check("03 Break Section actual Block", Owner.Block - block, 11);
                    break;
                }
                case "glow":
                {
                    await ManualBalance(await Add<NewBeginnings>());
                    await CreatureCmd.GainBlock(Owner, 500, ValueProp.Unpowered, null);
                    await AdvanceBalance();
                    await EmptyHand();
                    await PlayerCmd.GainEnergy(10, player);
                    await PowerCmd.Remove<WeakPower>(Owner);
                    foreach (var enemy in Combat.HittableEnemies)
                        await CreatureCmd.LoseBlock(_context, enemy, enemy.Block, null);
                    var storm = await Add<FirstStorm>();
                    var cycle = await Add<CycleHit>();
                    Check("04 First Storm glows before changing prior-turn song", storm.ShouldGlowGold ? 1 : 0, 1);
                    Check("04 Cycle Hit never glows merely for a switch", cycle.ShouldGlowGold ? 1 : 0, 0);
                    int hp = AllHp29();
                    int enemies = Combat.HittableEnemies.Count;
                    await ManualBalance(storm);
                    Check("04 First Storm deals both hit waves", hp - AllHp29(), 12 * enemies);
                    storm = await Add<FirstStorm>();
                    Check("04 First Storm stops glowing after first play", storm.ShouldGlowGold ? 1 : 0, 0);

                    // Exercise the real hand-bound property for each registered
                    // Pippi card, including unconditional cards and target gates.
                    var cards = ModelDb.All.OfType<PippiCard>().ToArray();
                    int seen = 0;
                    foreach (var printed in cards)
                    {
                        await EmptyHand();
                        var copy = Combat.CreateCard(printed, player);
                        var moved = await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, player);
                        if (!moved.success) continue;
                        _ = copy.ShouldGlowGold;
                        seen++;
                    }
                    Check("04 all Light cards evaluated for hand glow", seen, 157);
                    break;
                }
                case "legal":
                {
                    await EmptyHand();
                    var del = await Add<DeleteBeatmap>();
                    int energy = State.Energy;
                    Check("05 lone Delete Beatmap blocked", del.CanPlay() ? 1 : 0, 0);
                    Check("05 manual action refuses illegal play", del.TryManualPlay(null) ? 1 : 0, 0);
                    Check("05 no energy spent", State.Energy, energy);
                    Check("05 no self-exhaust", del.Pile?.Type == PileType.Hand ? 1 : 0, 1);
                    var other = await Add<DefendPippi>();
                    Check("05 valid hand restores play", del.CanPlay() ? 1 : 0, 1);
                    await ManualBalance(del);
                    Check("05 other card exhausted", other.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);

                    await EmptyHand();
                    var blue = await Add<BlueZenith>();
                    await Tempo29(347);
                    SetReviewedCombo(379);
                    Check("Blue Zenith 726 blocked", blue.CanPlay() ? 1 : 0, 0);
                    SetReviewedCombo(380);
                    Check("Blue Zenith 727 allowed", blue.CanPlay() ? 1 : 0, 1);
                    int before = player.Deck.Cards.Count;
                    await ManualBalance(blue);
                    Check("Blue Zenith contract active after playing", Owner.GetPowerAmount<BlueZenithPower>(), 1);
                    Check("Temporary Blue Zenith no other deck edits", player.Deck.Cards.Count, before);
                    break;
                }
                case "swap":
                {
                    await Play<PpRework>(upgrade:true);
                    for (int i = 0; i < 3; i++)
                    {
                        await EmptyHand();
                        await ManualBalance(await Add<StrikePippi>());
                        await ManualBalance(await Add<DefendPippi>());
                        await EmptyHand();
                        foreach (var c in CardPile.GetCards(player, PileType.Draw, PileType.Discard).ToArray())
                            await CardPileCmd.Add(c, PileType.Exhaust);
                        var a = await Add<NewBeginnings>(PileType.Draw);
                        var b = i == 2 ? await Add<NewBeginnings>(PileType.Draw) : await Add<OperationZenithfall>(PileType.Draw);
                        int requests = choices.Requests;
                        choices.CancelNext = i == 0;
                        try { await ManualBalance(await Add<StrikePippi>()); }
                        finally { choices.CancelNext = false; }
                        Check("06 Draw first, always " + i, State.Hand.Cards.Count, 2);
                        Check("06 Exact pair asks; equal costs don't " + i, choices.Requests - requests, i < 2 ? 1 : 0);
                        if (i < 2)
                        {
                            Check("06 No single-card confirmation " + i, choices.LastMin, 2);
                            Check("06 Select exactly two " + i, choices.LastLimit, 2);
                        }
                        Check("06 Card A after " + i, a.EnergyCost.GetWithModifiers(CostModifiers.All), i == 1 ? 3 : 0);
                        Check("06 Card B after " + i, b.EnergyCost.GetWithModifiers(CostModifiers.All), i == 0 ? 3 : 0);
                    }
                    break;
                }
                case "tips":
                {
                    string bpm = PlainCardText(Owner.GetPower<BpmPower>()!.Description.GetFormattedText());
                    string combo = PlainCardText(Owner.GetPower<ComboPower>()!.Description.GetFormattedText());
                    Check("10 BPM base source", bpm.Contains(Which("gain 5 BPM","获得5 BPM")) ? 1 : 0, 1);
                    Check("12 BPM cap", bpm.Contains(Which("Maximum BPM: 600", "上限600")) ? 1 : 0, 1);
                    Check("10 Combo base source", combo.Contains(Which("gain 10 Combo", "获得10 Combo")) ? 1 : 0, 1);
                    Check("12 Combo cap", combo.Contains(Which("Maximum Combo: 10000", "上限10000")) ? 1 : 0, 1);
                    string prompt = new LocString("cards", "PIPPI-COMMUNITY_RHYTHM_GAME.lightSelectionScreenPrompt").GetFormattedText();
                    Check("07 Community Rhythm Game exact Light prompt",
                        prompt == Which("Choose 1 Rare Power to play for free.", "选择1张稀有能力牌，免费打出。") ? 1 : 0, 1);
                    var community = await Add<CommunityRhythmGame>();
                    int before = State.Hand.Cards.Count, selected = choices.Requests;
                    await ManualBalance(community);
                    Check("07 Community asks one choice", choices.Requests - selected, 1);
                    Check("07 Community plays the choice instead of adding it", State.Hand.Cards.Count, before - 1);
                    break;
                }
                case "replays":
                {
                    async Task CheckYomi(string source, Func<Task> prepare, bool furioso = false, int native = 0, int count = 2)
                    {
                        await EmptyHand();
                        SetReviewedCombo(100);
                        await prepare();
                        var yomi = await Add<YomiYori>();
                        yomi.BaseReplayCount = native;
                        int before = AllHp29();
                        if (furioso)
                        {
                            choices.Preferred = yomi;
                            await ManualBalance(await Add<FuriosoMelodia>());
                        }
                        else
                            await ManualBalance(yomi);
                        Check("08 " + source + " native series", Plays(yomi), count);
                        Check("08 " + source + " full damage after one payment", before - AllHp29(), 48 * count);
                        Check("08 " + source + " Combo after per-play gains", ComboAmount, 10 * count);
                        await CardPileCmd.Add(yomi, PileType.Hand);
                        Check("08 " + source + " retrieved card must pay again", yomi.CanPlay() ? 1 : 0, 0);
                    }

                    await CheckYomi("Doubletap", async () => { await ManualBalance(await Add<Doubletap>()); });
                    await CheckYomi("Furioso", () => Task.CompletedTask, furioso:true);
                    await CheckYomi("DT+", async () => { await ManualBalance(await Add<DoubleTimeMod>(upgrade:true)); });
                    await CheckYomi("Doubletap + DT+ + Furioso + native",
                        async () => { await ManualBalance(await Add<DoubleTimeMod>(upgrade:true)); await ManualBalance(await Add<Doubletap>()); },
                        furioso:true, native:1, count:5);
                    await RelicCmd.Obtain<BigNote>(player);
                    await CheckYomi("Big Note", async () =>
                    {
                        // Last test ended with an Attack; reset the pattern without spending Big Note.
                        await ManualBalance(await Add<DefendPippi>());
                        await ManualBalance(await Add<StrikePippi>());
                        SetReviewedCombo(100);
                    });
                    break;
                }
                case "payment":
                {
                    await Tempo29(290);
                    int hp = Enemy.CurrentHp;
                    var down = await Play<Down>(extra:1);
                    Check("08 Down replay really attacks", hp - Enemy.CurrentHp, 32);
                    Check("08 Down uses BPM once", Bpm, 260);
                    Check("08 Down twice", Plays(down), 2);
                    var ar = await Add<HighAr>();
                    await Face29(ar, Which("24 damage", "24点伤害"), "08 payment counter increased once");
                    await EmptyHand();
                    await ManualBalance(await Add<FreedomDive>());
                    await ManualBalance(await Add<SlashAlt>());
                    await Tempo29(222);
                    await EmptyHand();
                    hp = Enemy.CurrentHp;
                    await Play<Down>(extra:1);
                    Check("09 floor Down both attacks", hp - Enemy.CurrentHp, 32);
                    Check("09 floor stays 222 despite nominal payment", Bpm, 222);
                    Check("09 Slash Alt drew once from two replays", State.Hand.Cards.Count, 2);
                    break;
                }
                case "branches":
                {
                    await Tempo29(35);
                    int block = Owner.Block;
                    var brake = await Play<TempoBrake>(extra:1);
                    Check("08 failed first payment doesn't start paying on replay", Bpm, 45);
                    Check("08 failed first payment doesn't grant bonus Block", Owner.Block - block, 12);
                    Check("08 Tempo Brake both resolutions", Plays(brake), 2);
                    SetReviewedCombo(99);
                    await Play<NewCombo>(extra:1);
                    Check("08 New Combo repeats gain branch across 100", ComboAmount, 159);
                    SetReviewedCombo(100);
                    await EmptyHand();
                    await Play<NewCombo>(extra:1);
                    Check("08 New Combo paid branch retains initial result", ComboAmount, 50);
                    Check("08 New Combo uses paid draw branch twice", State.Hand.Cards.Count, 4);
                    SetReviewedCombo(130);
                    int tempo = Bpm;
                    await Play<ScorePush>(extra:1);
                    Check("08 Score Push pays 100 Combo once", ComboAmount, 30);
                    Check("08 Score Push converts same two groups both times plus per-play BPM", Bpm - tempo, 90);
                    break;
                }
                default: throw new InvalidOperationException(suite);
            }
        }
    }

}
