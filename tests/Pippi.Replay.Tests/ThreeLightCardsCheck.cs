using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task VerifyThreeLightCards(string suite, bool light)
        {
            bool english = suite.Contains("-english-");
            if (suite.EndsWith("-half"))
            {
                await CreatureCmd.GainMaxHp(Owner, 150);
                await CreatureCmd.Heal(Owner, 150);
                for (int i = 0; i < 2; i++)
                {
                    bool upgraded = i == 1;
                    int reduction = light ? 2 + i : 8 + 4 * i;
                    var half = await Add<HalfTimeMod>(upgrade:upgraded);
                    Check("Half Time printed cost " + i, half.EnergyCost.GetWithModifiers(CostModifiers.Local), light ? 1 : 2);
                    Check("Half Time printed reduction " + i, half.DynamicVars["Reduction"].IntValue, reduction);
                    string rule = PlainCardText(half.GetDescriptionForPile(PileType.Hand, null));
                    if (light)
                        Check("Half Time HP wording " + i, rule.Contains(english ? $"lose {reduction} less" : $"少失去{reduction}点") ? 1 : 0, 1);
                    int energy = State.Energy;
                    await ManualBalance(half);
                    Check("Half Time actual cost " + i, energy - State.Energy, light ? 1 : 2);
                    Check("Half Time power amount " + i, light ? Owner.GetPowerAmount<FirstBeatPower>() :
                        Owner.GetPowerAmount<HalfTimeModPower>(), reduction);
                    int hp = Owner.CurrentHp;
                    await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                    await CreatureCmd.GainBlock(Owner, 16, ValueProp.Unpowered, null, fast:true);
                    await DamageCmd.Attack(16).FromMonster(Enemy.Monster!).WithNoAttackerAnim().Execute(_context);
                    Check("full Block prevents HP loss " + i, hp - Owner.CurrentHp, 0);
                    Check("fully blocked hit spends actual Block " + i, Owner.Block, light ? 0 : reduction);
                    await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                    await CreatureCmd.GainBlock(Owner, 4, ValueProp.Unpowered, null, fast:true);
                    await DamageCmd.Attack(16).FromMonster(Enemy.Monster!).WithNoAttackerAnim().Execute(_context);
                    Check("partial Block resolves before Light mitigation " + i, hp - Owner.CurrentHp, 12 - reduction);
                    Check("partial Block fully spent " + i, Owner.Block, 0);
                    hp = Owner.CurrentHp;
                    await DamageCmd.Attack(16).FromMonster(Enemy.Monster!).WithNoAttackerAnim().WithHitCount(3).Execute(_context);
                    Check("all three hits mitigated independently " + i, hp - Owner.CurrentHp, 3 * (16 - reduction));
                    if (light)
                    {
                        hp = Owner.CurrentHp;
                        await CreatureCmd.Damage(_context, Owner, 6, ValueProp.Unpowered | ValueProp.Unblockable, Owner);
                        Check("unblockable non-attack HP loss " + i, hp - Owner.CurrentHp, 6 - reduction);
                        SetReviewedCombo(100);
                        hp = Owner.CurrentHp;
                        await CreatureCmd.Damage(_context, Owner, reduction, ValueProp.Unpowered | ValueProp.Unblockable, Owner);
                        Check("exactly canceled HP loss " + i, hp - Owner.CurrentHp, 0);
                        Check("zero HP loss keeps Combo " + i, ComboAmount, 100);
                        await CreatureCmd.Damage(_context, Owner, 1, ValueProp.Unpowered | ValueProp.Unblockable, Owner);
                        Check("small HP loss floors at zero " + i, hp - Owner.CurrentHp, 0);
                        await PowerCmd.Remove<FirstBeatPower>(Owner);
                    }
                    else
                        await PowerCmd.Remove<HalfTimeModPower>(Owner);
                }
                return;
            }

            if (suite.EndsWith("-box"))
            {
                for (int i = 0; i < 2; i++)
                {
                    await EmptyHand();
                    var box = await Add<BoxSelect>(upgrade:i == 1);
                    var plain = await Add<DefendPippi>();
                    var song = await Add<NewBeginnings>();
                    int combo = light ? 20 + i * 10 : 40 + i * 20;
                    int block = light ? 8 + i * 4 : 14 + i * 4;
                    Check("Box Select Combo var " + i, box.DynamicVars["Combo"].IntValue, combo);
                    string rule = PlainCardText(box.GetDescriptionForPile(PileType.Hand, null));
                    Check("Box Select text " + i, rule.Contains($"{combo} Combo") ? 1 : 0, 1);
                    int beforeBlock = Owner.Block;
                    int beforeCombo = ComboAmount;
                    choices.Count = 2;
                    try { await ManualBalance(box); }
                    finally { choices.Count = null; }
                    Check("Box Select Combo gained " + i, ComboAmount - beforeCombo, combo * 2);
                    Check("Box Select Block retained " + i, Owner.Block - beforeBlock, block);
                    Check("Box Select ordinary card exhausted " + i, plain.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
                    Check("Box Select chart exhausted " + i, song.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
                    Check("Box Select goes to discard " + i, box.Pile?.Type == PileType.Discard ? 1 : 0, 1);
                    if (i == 0 && light)
                    {
                        await ManualBalance(await Add<Circles>());
                        Check("Exhausted chart still recoverable " + i, song.Pile?.Type == PileType.Hand ? 1 : 0, 1);
                    }
                }
                return;
            }

            // Before these cases the fixture cleared the hand and muted playback
            // but did not touch the actual per-combat song ledger.
            if (suite.EndsWith("-dj"))
            {
                var song = await Add<OperationZenithfall>(PileType.Discard, upgrade:true);
                var dj = await Add<TrueDjMag>();
                int health = Combat.HittableEnemies.Sum(c => c.CurrentHp);
                await ManualBalance(dj);
                Check("DJ MAG really played Zenithfall", Plays(song), 1);
                Check("DJ MAG guest did not add a switch", health - Combat.HittableEnemies.Sum(c => c.CurrentHp), 27);
                var next = await Add<OperationZenithfall>();
                await CheckZenithFace(next, 4, english, "DJ MAG remained the active song");
                health = Enemy.CurrentHp;
                await ManualBalance(next);
                Check("manually switching out of DJ MAG does count", health - Enemy.CurrentHp, 36);
                return;
            }

            int switches = suite.EndsWith("-one") ? 1 : suite.EndsWith("-two") ? 2 : suite.EndsWith("-three") ? 3 : 0;
            bool extraHit = suite.EndsWith("-bonus");
            var basic = await Add<OperationZenithfall>();
            var plus = await Add<OperationZenithfall>(upgrade:true);
            if (light)
            {
                await CheckZenithFace(basic, 3, english, "no chart played");
                await CheckZenithFace(plus, 3, english, "no chart played +");
            }
            if (switches > 0)
            {
                await ManualBalance(await Add<NewBeginnings>());
                if (light)
                {
                    await CheckZenithFace(basic, 4, english, "first song opened; preview anticipates this card's switch");
                    await CheckZenithFace(plus, 5, english, "first song opened +");
                }
            }
            if (switches > 1)
            {
                await ManualBalance(await Add<Circles>());
                if (light)
                {
                    await CheckZenithFace(basic, 5, english, "one switch; preview anticipates a second");
                    await CheckZenithFace(plus, 7, english, "one switch +");
                }
            }
            if (switches > 2)
            {
                await ManualBalance(await Add<TowerOfHeaven>());
                await CheckZenithFace(basic, 6, english, "two counted plus this card's switch");
                await CheckZenithFace(plus, 9, english, "two counted plus this card's switch +");
            }
            if (suite.EndsWith("-synthetic"))
            {
                await RelicCmd.Obtain<DonKat>(player);
                await ManualBalance(await Add<Combo>());
                int shield = Owner.Block;
                await ManualBalance(await Add<DefendPippi>());
                Check("Don Kat produced its synthetic switch Block", Owner.Block - shield, 7);
                await CheckZenithFace(basic, 3, english, "synthetic switch excluded");
                await CheckZenithFace(plus, 3, english, "synthetic switch excluded +");
            }
            if (extraHit)
            {
                await ManualBalance(await Add<DoubleTimeMod>());
                await CheckZenithFace(basic, 4, english, "ready extra hit");
                await CheckZenithFace(plus, 4, english, "ready extra hit +");
            }
            Check("Zenithfall printed damage basic", basic.DynamicVars.Damage.IntValue, light ? 9 : 5);
            Check("Zenithfall printed damage upgraded", plus.DynamicVars.Damage.IntValue, light ? 9 : 7);
            int n = 3 + switches + (extraHit ? 1 : 0);
            int hpBefore = Enemy.CurrentHp;
            await ManualBalance(basic);
            // Normal retains its existing BPM/Combo damage scaling and gains those
            // resources before the hit. The old 1.2.1 build is the reference here.
            Check("Zenithfall actual basic damage " + switches, hpBefore - Enemy.CurrentHp, light ? n * 9 : 50);
            n = 3 + switches * (light ? 2 : 1);
            if (light) await CheckZenithFace(plus, n, english, "same song after basic remains " + switches);
            hpBefore = Enemy.CurrentHp;
            await ManualBalance(plus);
            Check("Zenithfall actual upgraded damage " + switches, hpBefore - Enemy.CurrentHp, light ? n * 9 : 90);
        }

        private static string PlainCardText(string text) => Regex.Replace(text, @"\[[^\]]+\]", "").Trim();

        private async Task CheckZenithFace(CardModel card, int hits, bool english, string state)
        {
            string expected = english ? $"damage {hits} times" : $"点伤害{hits}次";
            string detailExpected = english ? (card.IsUpgraded ? "2 hits" : "1 hit") :
                (card.IsUpgraded ? "多攻击2次" : "多攻击1次");
            string text = PlainCardText(card.GetDescriptionForPile(PileType.Hand, Enemy));
            Check(state + " model description", text.Contains(expected) && text.Contains(detailExpected) ? 1 : 0, 1);
            ReportLine("CARD " + state + " " + text.Replace('\n', ' '));

            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var face = NCard.FindOnTable(card, PileType.Hand);
            var label = face?.GetNodeOrNull<RichTextLabel>("%DescriptionLabel");
            Check(state + " in-game hand label", label != null && PlainCardText(label.Text).Contains(expected) ? 1 : 0, 1);
            if (label != null) ReportLine("LABEL " + state + " " + PlainCardText(label.Text).Replace('\n', ' '));
        }
    }
}
