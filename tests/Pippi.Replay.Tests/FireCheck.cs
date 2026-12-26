using Godot;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyFirePlayback(string suite, bool light)
        {
            await CardPileCmd.RemoveFromCombat(State.AllCards.ToArray(), skipVisuals: true);
            int count = suite.EndsWith("firelarge") ? 96 : 24;
            bool fast = suite.EndsWith("firefast"), instant = suite.EndsWith("fireinstant");
            var card = await Add<ThroughTheFireAndFlames>(upgrade: fast);
            await Add<StrikePippi>();
            await Add<DefendPippi>();
            await Add<StreamAttack>();
            await Add<PenDefense>();
            for (int i = 4; i < count; ++i)
                await Add<DefendPippi>(i % 3 == 0 ? PileType.Discard : PileType.Draw);

            var tree = (SceneTree)Engine.GetMainLoop();
            var rig = (Node2D)Owner.GetCreatureNode()!.Body!;
            var play = rig.GetNode<Node2D>("Stylus/Pippi").Get("play").AsGodotObject();
            var frames = System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
            var prefs = SaveManager.Instance.PrefsSave;
            var speed = prefs.FastMode;
            var rate = Engine.TimeScale;
            var solo = ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!;
            var previous = solo.GetValue(null);
            var exhaust = PileType.Exhaust.GetPile(player);
            int Hp() => Combat.HittableEnemies.Sum(e => e.CurrentHp);
            int hp = Hp(), frame = 0, waves = 0, lost = 0, spent = 0;
            double peak = 0, first = -1, gap = 0, afterStart = 0;
            bool pagesSeen = false;
            bool dragonSeen = false, breathing = false, covered = false;
            var layer = NCombatRoom.Instance!.CombatVfxContainer;
            Node2D? Dragon() => layer.GetNodeOrNull<Node2D>("PippiFolio/EmberDragon");
            ulong start = 0, last = 0;
            var events = new List<string>();
            var audio = new List<string>();
            var settings = SaveManager.Instance.SettingsSave;
            var savedSfx = settings.VolumeSfx;
            int bus = -1;
            float peakDb = -200;
            bool routed = true;
            void Sound(Node node)
            {
                if (node is not AudioStreamPlayer cue || cue.GetParent()?.Name != "EmberDragon") return;
                bus = AudioServer.GetBusIndex(cue.Bus);
                routed &= cue.Bus == "PippiBeatmapSfx" && bus >= 0 && cue.Stream.GetLength() > .15;
                audio.Add(cue.Stream.ResourcePath);
                events.Add(FormattableString.Invariant($"CUE frame={frame} tick={play.Get("tick").AsDouble():F2} gain={cue.VolumeDb:F2} rate={cue.PitchScale:F4} bus={cue.Bus} file={cue.Stream.ResourcePath}"));
            }
            int drawn = Engine.GetFramesDrawn();
            void Present()
            {
                int now = Engine.GetFramesDrawn();
                if (now == drawn || !DisplayServer.WindowCanDraw()) RenderingServer.ForceDraw(false, 1.0 / 60);
                drawn = now;
            }
            void Measure()
            {
                ulong now = Time.GetTicksUsec();
                if (bus >= 0) peakDb = Math.Max(peakDb, AudioServer.GetBusPeakVolumeLeftDb(bus, 0));
                int loss = hp - Hp(), burnt = exhaust.Cards.Count;
                double tick = play.Get("id").AsStringName().ToString() == "through_the_fire_and_flames"
                    ? play.Get("tick").AsDouble() : -1;
                peak = Math.Max(peak, tick);
                gap = Math.Max(gap, (now - last) / 1000d);
                if (last != start && tick > 0) afterStart = Math.Max(afterStart, (now - last) / 1000d);
                if (Dragon() is { } dragon)
                {
                    dragonSeen = true;
                    pagesSeen |= dragon.Get("pages").AsGodotArray().Count > 0;
                    breathing |= dragon.Get("power").AsDouble() > 0;
                    if (tick is >= 60 and <= 115 && NCard.FindOnTable(card, PileType.Play) is { } view)
                        covered |= view.Modulate.A > .1f;
                }
                if (loss != lost || burnt != spent)
                {
                    events.Add($"FIRE frame={frame} ms={(now-start)/1000d:F1} gap={(now-last)/1000d:F1} tick={tick:F1} exhausted={burnt} lost={loss}");
                    if (loss > lost && waves++ == 0) first = tick;
                    spent = burnt;
                    lost = loss;
                }
                last = now;
            }
            void Grab()
            {
                if (frames == null || frame >= 360) return;
                using var image = tree.Root.GetTexture().GetImage();
                image.SaveJpg(Path.Combine(frames, $"{frame++:D4}.jpg"), .97f);
            }
            async Task Pause(double seconds) =>
                await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
            try
            {
                prefs.FastMode = instant ? FastModeType.Instant : FastModeType.Normal;
                Engine.TimeScale = 1;
                solo.SetValue(null, fast);
                if (light) settings.VolumeSfx = .75f;
                tree.NodeAdded += Sound;
                await Pause(.7);
                if (frames != null) RenderingServer.FramePostDraw += Grab;
                if (DisplayServer.GetName() != "headless") tree.ProcessFrame += Present;
                await Pause(.45);
                last = start = Time.GetTicksUsec();
                tree.ProcessFrame += Measure;
                await ManualBalance(card);
                var elapsed = (Time.GetTicksUsec() - start) / 1000d;
                await Pause(1.4);
                foreach (string line in events) ReportLine(line);
                ReportLine($"FIRE {suite} frames={frame} waves={waves} first={first:F1} peak={peak:F1} elapsed={elapsed:F1} gap={gap:F1} afterStart={afterStart:F1}");
                if (light)
                {
                    var suffix = fast || instant ? "_fast.wav" : ".wav";
                    string[] names = ["gather", "wings", "breath", "finish"];
                    Check("Fire sound sequence", audio.SequenceEqual(names.Select(name =>
                        $"res://Pippi/audio/vfx/ember_{name}{suffix}")) ? 1 : 0, 1);
                    Check("Dragon uses game SFX", routed && bus >= 0 ? 1 : 0, 1);
                    ReportLine($"FIRE SFX peak={peakDb:F1} dB");
                    if (bus >= 0 && NDebugAudioManager.Instance is { } sound)
                    {
                        Check("SFX level", Mathf.IsEqualApprox(Mathf.DbToLinear(AudioServer.GetBusVolumeDb(bus)), .75f*.75f) ? 1 : 0, 1);
                        settings.VolumeSfx = 0;
                        sound.SetSfxAudioVolume(0);
                        Check("SFX mute", Mathf.DbToLinear(AudioServer.GetBusVolumeDb(bus)) < .0001f ? 1 : 0, 1);
                    }
                    Check("Fire visual run exhaust count", spent, count);
                    Check("Fire visual run HP loss", hp-Hp(), count * (fast ? 8 : 6));
                    if (!instant)
                    {
                        Check("Fire separate HP pulses", waves >= 2 ? 1 : 0, 1);
                        Check("HP loss during fire breath", first is >= 60 and <= 80 ? 1 : 0, 1);
                        Check("Hand cards become burning pages", pagesSeen ? 1 : 0, 1);
                        Check("Dragon present and breathing", dragonSeen && breathing ? 1 : 0, 1);
                        Check("Played card clears the dragon", covered ? 1 : 0, 0);
                        Check("Sustained fire and recovery", peak > 130 ? 1 : 0, 1);
                    }
                    Check("Dragon stage removed", Dragon() is null ? 1 : 0, 1);
                }
                if (!instant) Check("Fire contact and follow-through", peak > 40 ? 1 : 0, 1);
            }
            finally
            {
                tree.NodeAdded -= Sound;
                settings.VolumeSfx = savedSfx;
                if (light) NDebugAudioManager.Instance?.SetSfxAudioVolume(savedSfx);
                tree.ProcessFrame -= Measure;
                if (DisplayServer.GetName() != "headless") tree.ProcessFrame -= Present;
                if (frames != null) RenderingServer.FramePostDraw -= Grab;
                prefs.FastMode = speed;
                Engine.TimeScale = rate;
                solo.SetValue(null, previous);
            }
        }
    }
}
