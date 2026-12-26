using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Stream = Pippi.PippiCode.Cards.Stream;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyTsukinami(bool light)
        {
            void Yes(string label, bool value) => Check(label, value ? 1 : 0, 1);
            await PlayerCmd.SetEnergy(12, player);
            var card = await Add<Tsukinami>();
            var upgraded = await Add<Tsukinami>(upgrade: true);
            foreach (var c in new[] { card, upgraded })
            {
                Yes("Rare Beatmap", c.Rarity == CardRarity.Rare && c.Keywords.Contains(BeatmapCard.Beatmap));
                Yes("Type", c.Type == (light ? CardType.Power : CardType.Skill));
                Yes("Keywords", !c.Keywords.Contains(PippiCard.Delete) && c.Keywords.Contains(CardKeyword.Exhaust) == !light
                    && c.Keywords.Contains(CardKeyword.Innate) == (!light && c.IsUpgraded));
                Check("Cost", c.EnergyCost.GetWithModifiers(CostModifiers.Local), light && c.IsUpgraded ? 0 : 1);
                var tips = Tips(c.HoverTips);
                Yes("Stance tip only in Light", (tips.Contains("姿态") || tips.Contains("Stance")) == light);
                if (light && tips.Contains("姿态"))
                    Yes("Chinese Wrath tip", c.HoverTips.OfType<MegaCrit.Sts2.Core.HoverTips.HoverTip>()
                        .Any(tip => tip.Title == "愤怒" && tip.Description == "姿态，你造成和受到的攻击伤害翻倍"));
            }

            var tree = (SceneTree)Engine.GetMainLoop();
            var rig = (Node2D)Owner.GetCreatureNode()!.Body!;
            var frames = System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
            var rate = Engine.TimeScale;
            var prefs = SaveManager.Instance.PrefsSave;
            var speed = prefs.FastMode;
            var solo = ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!;
            var fast = solo.GetValue(null);
            int frame = 0, cues = 0;
            bool recording = false;
            void Cue(Node node)
            {
                if (node is not AudioStreamPlayer sound || sound.Name != "PippiWrathEntry") return;
                ReportLine($"ENTRY frame={frame} cue={sound.Stream.ResourcePath} bus={sound.Bus}");
                if (sound.Stream.ResourcePath == "res://Pippi/audio/vfx/wrath_enter.wav") cues++;
            }
            void Grab()
            {
                if (frames == null || frame >= 450) return;
                using var image = tree.Root.GetTexture().GetImage();
                image.SaveJpg(Path.Combine(frames, $"{frame++:D4}.jpg"), .97f);
            }
            async Task Pause(double seconds)
            {
                if (frames != null)
                    await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
            }

            tree.NodeAdded += Cue;
            try
            {
                if (frames != null)
                {
                    Engine.TimeScale = 1;
                    prefs.FastMode = FastModeType.Normal;
                    solo.SetValue(null, false);
                    await Pause(.75);
                    RenderingServer.FramePostDraw += Grab;
                    recording = true;
                }
                await Pause(.62);
                await ManualBalance(card);
                Check("Ritual", Owner.GetPowerAmount<RitualPower>(), light ? 0 : 3);
                Check("No immediate Strength", Owner.GetPowerAmount<StrengthPower>(), 0);
                Check("Exhaust pile", card.Pile?.Type == PileType.Exhaust ? 1 : 0, light ? 0 : 1);
                if (!light)
                {
                    Check("Normal cue", cues, 0);
                    Yes("No Normal threads", !rig.HasNode("WrathThreads"));
                    return;
                }

                await Pause(1.75);
                Yes("No Wrath power", Owner.Powers.All(p => !p.Id.Entry.Contains("WRATH")));
                Yes("Both thread layers", rig.HasNode("WrathThreads") && rig.HasNode("WrathThreadsBehind"));
                int hp = Enemy.CurrentHp;
                await Play<Stream>();
                Check("Four powered hits", hp - Enemy.CurrentHp, 24);
                await Pause(1.35);
                if (recording)
                {
                    RenderingServer.FramePostDraw -= Grab;
                    recording = false;
                    ReportLine($"CAPTURE frames={frame}");
                    Engine.TimeScale = rate;
                }
                int shield = Owner.Block;
                await Play<Circles>();
                Check("Switch Song", Owner.Block - shield, 1);
                Yes("Circles cannot recover Tsukinami", !State.Hand.Cards.Contains(card));
                int energy = State.Energy;
                await ManualBalance(upgraded);
                Check("Upgraded play spends no Energy", State.Energy, energy);
                await Play<Tsukinami>(extra: 1);
                Check("Only one entry cue including repeats", cues, 1);
                hp = Enemy.CurrentHp;
                await Play<StrikePippi>();
                Check("One multiplier after switches and repeats", hp - Enemy.CurrentHp, 12);
                hp = Enemy.CurrentHp;
                await CreatureCmd.Damage(_context, Enemy, 3, ValueProp.Unpowered, Owner);
                Check("Unpowered damage", hp - Enemy.CurrentHp, 3);
                await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
                await CreatureCmd.GainBlock(Owner, 5, ValueProp.Unpowered, null);
                hp = Owner.CurrentHp;
                await DamageCmd.Attack(4).FromMonster(Enemy.Monster!).WithNoAttackerAnim().WithHitCount(2).Execute(_context);
                Check("Incoming hits doubled before Block", hp - Owner.CurrentHp, 11);
                await CreatureCmd.GainBlock(Owner, 500, ValueProp.Unpowered, null);
                await AdvanceBalance();
                await EmptyHand();
                await CreatureCmd.LoseBlock(_context, Enemy, Enemy.Block, null);
                await PowerCmd.Remove<WeakPower>(Owner);
                await PowerCmd.Remove<VulnerablePower>(Enemy);
                hp = Enemy.CurrentHp;
                await Play<StrikePippi>();
                Check("Wrath persists on the next turn", hp - Enemy.CurrentHp, 12);
            }
            finally
            {
                tree.NodeAdded -= Cue;
                if (frames != null)
                {
                    if (recording) RenderingServer.FramePostDraw -= Grab;
                    prefs.FastMode = speed;
                    solo.SetValue(null, fast);
                    Engine.TimeScale = rate;
                }
            }
        }
    }
}
