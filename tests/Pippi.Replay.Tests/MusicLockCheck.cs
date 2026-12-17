using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task VerifyMusic(string suite, bool light)
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            var room = NCombatRoom.Instance!;
            var settings = AccessTools.Property(ModType("Settings.PippiAudioSettings"),"BeatmapVolume");
            bool muted=suite.Contains("mute"), follow=suite.Contains("follow"), pair=suite.Contains("pair");
            async Task Frame(int count=1) {
                for(int i=0;i<count;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            }
            async Task Capture(string tag) {
                if (!suite.Contains("screen")) return;
                await Frame(3);
                var img=tree.Root.GetTexture().GetImage();
                img.SavePng(Path.Combine(Path.GetDirectoryName(Report!)!,tag+".png"));
            }
            await WaitFor(()=>State.Phase==PlayerTurnPhase.Play,"music player turn");
            await EmptyHand();
            foreach(var mob in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.GainMaxHp(mob,15000);
                await CreatureCmd.Heal(mob,15000);
            }
            int oldVolume=(int)settings.GetValue(null)!;
            settings.SetValue(null,muted ? 0 : 67);
            var ally = pair ? Combat.Players.First(p => p != player) : null;
            async Task PlayAlly<T>() where T : CardModel
            {
                var card = Combat.CreateCard<T>(ally!);
                await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, ally!);
                await CardCmd.AutoPlay(_context, card, Enemy);
            }
            if (ally != null)
            {
                await PlayAlly<Circles>();
                var remoteStrip = room.GetNode<Control>("PippiNowPlaying");
                var shown = remoteStrip.GetNode<Label>("TitleWindow/TrackTitle").Text;
                Check("No local chart yet despite ally audio", shown is "尚未选择曲目" or "No chart selected" ? 1 : 0, 1);
            }
            var first = await Play<NewBeginnings>();
            await Frame(3);
            var cue = room.GetNode<AudioStreamPlayer>("PippiBeatmapSfx");
            var strip = room.GetNode<Control>("PippiNowPlaying");
            var button = strip.GetNode<Button>("LockMusic");
            var title = strip.GetNode<Label>("TitleWindow/TrackTitle");
            string firstTitle = title.Text;
            var a = cue.Stream;
            var state = AccessTools.Method(ModType("Character.ChartRules"),"For").Invoke(null,[player])!;
            int Changes()=> (int)AccessTools.Property(state.GetType(),"Changes").GetValue(state)!;
            string Track()=> (string?)AccessTools.Field(cue.GetType(),"_trackPath").GetValue(cue)??"";
            bool Locked()=> (bool)AccessTools.Field(cue.GetType(),"_locked").GetValue(cue)!;
            bool Progress(Control panel)=> (bool)AccessTools.Field(panel.GetType(),"_showAudioProgress").GetValue(panel)!;
            void Toggle()=>button.EmitSignal(Button.SignalName.Pressed);
            void Submit(string path,string text)=>AccessTools.Method(cue.GetType(),"PlayTrack").Invoke(cue,[Combat,path,text,true]);
            void Mark(string label)=>ReportLine($"METRIC {label} title={title.Text} changes={Changes()} block={player.Creature.Block} hand={State.Hand.Cards.Count} bpm={Bpm} combo={ComboAmount} path={Track()} locked={Locked()}");
            ReportLine($"PROBE viewport={room.GetViewport().GetVisibleRect()} strip={strip.GetGlobalRect()} button={button.GetGlobalRect()} title={title.GetGlobalRect()} text={button.Text}");
            Check("First chart starts playback",cue.Playing && firstTitle==first.CanonicalInstance.Title ?1:0,1);
            Check("Initial chart and audio progress match",Progress(strip)?1:0,1);
            Check("Volume follows local configuration",Mathf.RoundToInt(cue.VolumeLinear*100),muted?0:67);
            Check("A changes",Changes(),0);
            Mark("A");
            int startingBlock=player.Creature.Block;
            if (!follow)
            {
                // Use an actual pointer event: a drawing above a blocked input layer isn't a button.
                var point = button.GetGlobalRect().GetCenter();
                foreach(bool down in new[]{true,false})
                {
                    room.GetViewport().PushInput(new InputEventMouseButton
                    {
                        ButtonIndex=MouseButton.Left, Position=point, GlobalPosition=point, Pressed=down
                    },true);
                    await Frame();
                }
                Check("Lock accepts pointer",Locked()?1:0,1);
                if(!Locked()) Toggle();
            }
            await Capture("song-a");
            Check("Toggle is local",Locked()?1:0,follow?0:1);
            if (ally != null)
            {
                await PlayAlly<Circles>();
                Check("Remote card can't interrupt local lock",cue.Stream==a && title.Text==firstTitle?1:0,1);
                Check("Remote chart not counted locally",Changes(),0);
            }
            var second = await Play<Circles>();
            string secondTitle = second.CanonicalInstance.Title;
            Mark("AB");
            Check("A to B counted",Changes(),1);
            Check("A to B audible switch",cue.Stream==a?0:1,follow?1:0);
            Check("Main title is the current chart even when locked",title.Text==secondTitle?1:0,1);
            Check("Never pass another track's progress off as this chart",Progress(strip)?1:0,follow?1:0);
            var audibleTitle = follow ? secondTitle : firstTitle;
            Check("Tooltip identifies actual audio",button.TooltipText.Split('\n').Any(
                ln => ln == "正在播放：" + audibleTitle || ln == "Audio playing: " + audibleTitle) ? 1 : 0,1);
            var lastAudio = cue.Stream;
            await Capture("song-b");
            await Play<Circles>();
            Mark("ABB");
            Check("B to B not counted",Changes(),1);
            Check("B repeated keeps B title and does not replace audio",title.Text==secondTitle && cue.Stream==lastAudio ?1:0,1);
            await Play<NewBeginnings>();
            Mark("ABBA");
            Check("Two song changes give the same block", player.Creature.Block-startingBlock,light?4:0);
            Check("B to A counted",Changes(),2);
            Check("A chart title restored",title.Text==firstTitle?1:0,1);
            if (!follow) Check("Locked ABBA never switches audio",cue.Stream==a?1:0,1);
            Check("Progress restored when chart matches audio",Progress(strip)?1:0,1);
            Check("Short titles don't drift",Mathf.RoundToInt(title.Position.X),0);

            if(!follow)
            {
                var original=cue.Stream;
                float end=(float)original.GetLength();
                cue.Seek(end-.12f);
                await WaitFor(()=>cue.Playing && cue.GetPlaybackPosition()<1.5f, "locked EOF loop");
                Check("Loop returned to start",cue.GetPlaybackPosition()<1.5f?1:0,1);
                Check("Loop kept original stream",cue.Stream==original&&Locked()?1:0,1);
                Check("Loop isn't a switch", Changes(),2);
                await Play<Circles>();
                Check("Lock still shows B with no progress",title.Text==secondTitle && !Progress(strip) && cue.Stream==original?1:0,1);
                float pos=cue.GetPlaybackPosition();
                Toggle();
                Check("Unlock does not replay or seek",!Locked() && cue.Stream==original && Mathf.Abs(cue.GetPlaybackPosition()-pos)<.08f ?1:0,1);
                Check("Unlock keeps B title and hides old audio's progress",title.Text==secondTitle && !Progress(strip)?1:0,1);
                await Play<Circles>();
                Check("Unlocked follows next chart even if logically same",cue.Stream!=original && title.Text==secondTitle && Progress(strip)?1:0,1);
                Check("B to B catch-up has no switch",Changes(),3);
            }
            var active=cue.Stream;
            string current=title.Text;
            Submit("res://Pippi/audio/beatmaps/__no_audio__.ogg","Missing");
            Check("Missing audio keeps old audio but displays new chart",cue.Stream==active && title.Text=="Missing" && !Progress(strip)?1:0,1);
            Submit(Track(),current);
            cue.Seek((float)active.GetLength()-.12f);
            await WaitFor(()=>cue.Stream==null,"unlocked EOF clears state");
            await Frame(2);
            Check("EOF removes strip",room.GetNodeOrNull("PippiNowPlaying")==null?1:0,1);
            if (ally != null)
            {
                await PlayAlly<NewBeginnings>();
                var remoteStrip = room.GetNode<Control>("PippiNowPlaying");
                var shown = remoteStrip.GetNode<Label>("TitleWindow/TrackTitle").Text;
                Check("Ally audio after an EOF preserves local chart",shown==current && !Progress(remoteStrip)?1:0,1);
            }
            await Play<Circles>();
            Check("Play after end",cue.Playing&& !Locked()?1:0,1);
            await EmptyHand();
            var longSong = await Play<ThroughTheFireAndFlames>();
            var newStrip = room.GetNode<Control>("PippiNowPlaying");
            var now=newStrip.GetNode<Label>("TitleWindow/TrackTitle");
            Check("Real long chart title", now.Text==longSong.CanonicalInstance.Title ? 1 : 0,1);
            await Capture("song-long");
            await WaitFor(()=>now.Position.X < -4,"long title scrolls");
            Check("Long title clipped",now.GetParent<Control>().ClipContents?1:0,1);
            Check("Long title scrolls",now.Position.X < 0?1:0,1);
            await Capture("song-scroll");
            newStrip.GetNode<Button>("LockMusic").EmitSignal(Button.SignalName.Pressed);
            await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(()=>!cue.Playing && cue.Stream==null,"victory clears playback");
            Check("End of battle resets lock",Locked()?1:0,0);
            settings.SetValue(null,oldVolume);
        }
    }
}
