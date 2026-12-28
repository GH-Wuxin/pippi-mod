using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    private static RelicModel? _musicDonKat;
    private static int _musicFlashes;
    public static void CountMusicFlash(RelicModel __instance)
    {
        if (ReferenceEquals(__instance, _musicDonKat)) _musicFlashes++;
    }

    private sealed partial class CombatCheck
    {
        internal async Task VerifyMixedMusicUi29()
        {
            var room = NCombatRoom.Instance!;
            var ally = Combat.Players.Single(p => p != player);
            Check("41 reverse simulated seats are Ironclad host and Pippi ally",
                player.Character is MegaCrit.Sts2.Core.Models.Characters.Ironclad &&
                ally.Character is Pippi.PippiCode.Character.Pippi ? 1 : 0, 1);
            Check("41 no new Pippi HUD before the Ironclad hears a chart",
                room.GetNodeOrNull<Control>("PippiNowPlaying") == null ? 1 : 0, 1);
            async Task Song<T>(MegaCrit.Sts2.Core.Entities.Players.Player owner) where T : CardModel
            {
                var c = Combat.CreateCard<T>(owner);
                await CardPileCmd.AddGeneratedCardToCombat(c, PileType.Hand, owner);
                await CardCmd.AutoPlay(_context,c,c.TargetType == TargetType.AnyEnemy ? Enemy : null);
            }
            await Song<Circles>(ally);
            await WaitFor(() => room.GetNodeOrNull<AudioStreamPlayer>("PippiBeatmapSfx") is { Playing: true },
                "legacy teammate audio plays");
            var cue = room.GetNode<AudioStreamPlayer>("PippiBeatmapSfx");
            var panel = room.GetNode<Control>("PippiNowPlaying");
            var before = cue.Stream;
            Check("41 non-Pippi listener gets the legacy player after the ally's chart",
                panel.GetType().Name == "BeatmapPlayerStrip" && panel.FindChild("SongChangeCount", true, false) == null ? 1 : 0, 1);
            await Song<Quaver>(player);
            await Song<CycleHit>(player);
            var panels = room.GetChildren().Where(n => n.GetType().Name is "BeatmapPlayerStrip" or "LightBeatmapPlayerStrip").ToArray();
            Check("41 borrowed charts cannot replace or duplicate the original panel",
                panels.Length == 1 && panels[0] == panel ? 1 : 0, 1);
            Check("41 borrowed charts still play through the legacy cue",
                cue.Playing && cue.Stream != null && cue.Stream != before ? 1 : 0, 1);
        }

        internal void VerifyLightMusicPersistence()
        {
            var cfg = BaseLib.Config.ModConfigRegistry.Get("Pippi")
                ?? throw new InvalidOperationException("Missing actual Pippi mod configuration");
            var prop = AccessTools.Property(cfg.GetType(),"BeatmapListening");
            var path = (string)AccessTools.Field(typeof(BaseLib.Config.ModConfig),"_path").GetValue(cfg)!;
            var root = Path.GetFullPath(Path.GetDirectoryName(Report!)!);
            var data = Path.GetFullPath(OS.GetUserDataDir());
            var prefix = Path.TrimEndingDirectorySeparator(data) + Path.DirectorySeparatorChar;
            var file = Path.GetFullPath(path);
            if (!data.Equals(Path.Combine(root,"PippiReplayCheck"),StringComparison.OrdinalIgnoreCase) ||
                !file.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refuse to write outside the isolated QA profile");
            static object Parse(System.Reflection.PropertyInfo method, string name) => Enum.Parse(method.PropertyType,name);
            string[] choices = ["OwnOnly","PreferOwn","Everyone"];
            for (int i = 0; i < choices.Length; i++)
            {
                prop.SetValue(null,Parse(prop,choices[i]));
                cfg.Save();
                using (var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file)))
                    Check("Native config saves " + choices[i],
                        doc.RootElement.GetProperty("BeatmapListening").GetString() == choices[i] ? 1 : 0,1);
                prop.SetValue(null,Parse(prop,choices[(i+1)%choices.Length]));
                cfg.Load();
                Check("Native config reloads " + choices[i],prop.GetValue(null)?.ToString() == choices[i] ? 1 : 0,1);
            }
            prop.SetValue(null,Parse(prop,"PreferOwn"));
        }

        internal async Task VerifyMusic(string suite, bool light)
        {
            bool pair = suite.Contains("-pair"), crowded = suite.Contains("relics");
            bool capture = System.Environment.GetEnvironmentVariable("PIPPI_MUSIC_HUD_SCREEN") == "1";
            bool audioFocused = suite.Contains("volume") || suite.Contains("mute"), countFocused = suite.Contains("count");
            bool chinese = LocManager.Instance.Language == "zhs";
            var tree = (SceneTree)Engine.GetMainLoop();
            var room = NCombatRoom.Instance!;
            var hud = NRun.Instance!.GlobalUi;
            async Task Frame(int n = 1)
            {
                for (int i = 0; i < n; ++i) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            async Task Shot(string name)
            {
                if (!capture) return;
                await Frame(6);
                var image = tree.Root.GetTexture().GetImage();
                if (image == null || image.IsEmpty())
                {
                    Check("Render target " + name, 0, 1);
                    return;
                }
                string dir = Path.GetDirectoryName(Report!)!;
                Check("Native screenshot " + name, (int)image.SavePng(Path.Combine(dir,name+".png")), (int)Error.Ok);
                var panel = hud.GetNode<Control>("PippiNowPlaying").GetGlobalRect();
                var scale = (Vector2)image.GetSize() / room.GetViewport().GetVisibleRect().Size;
                var start = (Vector2I)((panel.Position - new Vector2(16,16))*scale);
                var end = (Vector2I)((panel.End + new Vector2(20,20))*scale);
                var box = new Rect2I(start,end-start).Intersection(new Rect2I(Vector2I.Zero,image.GetSize()));
                Check("Native HUD crop " + name, (int)image.GetRegion(box).SavePng(Path.Combine(dir,name+"-hud.png")), (int)Error.Ok);
            }
            void Expect(string check, bool value) => Check(check, value ? 1 : 0, 1);
            async Task Click(Button b)
            {
                // Real GUI hit at the transparent inset, not on the lock/replay glyph.
                var rect = b.GetGlobalRect();
                var p = new Vector2(rect.Position.X + 4, rect.GetCenter().Y);
                room.GetViewport().PushInput(new InputEventMouseMotion { Position=p, GlobalPosition=p }, true);
                await Frame();
                Expect("Native pointer reaches integrated action", room.GetViewport().GuiGetHoveredControl() == b);
                Expect("Player action preserves the slot used by the game's custom cursor",
                    b.MouseDefaultCursorShape == Control.CursorShape.Arrow);
                foreach (bool down in new[] { true,false })
                {
                    room.GetViewport().PushInput(new InputEventMouseButton { Position=p, GlobalPosition=p,
                        Pressed=down, ButtonIndex=MouseButton.Left }, true);
                    await Frame();
                }
            }
            async Task QuietHover(Button b)
            {
                b.ReleaseFocus();
                var p = b.GetGlobalRect().Position - new Vector2(140,0);
                room.GetViewport().PushInput(new InputEventMouseMotion { Position=p, GlobalPosition=p }, true);
                await Frame();
            }
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "Music first turn");
            await EmptyHand();
            foreach (var mob in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.GainMaxHp(mob, 15000);
                await CreatureCmd.Heal(mob,15000);
            }
            await WaitFor(() => hud.HasNode("PippiNowPlaying"), "Player HUD present before first chart");
            var cue = hud.GetNode<AudioStreamPlayer>("PippiBeatmapSfx");
            var strip = hud.GetNode<Control>("PippiNowPlaying");
            var button = strip.GetNode<Button>("LockMusic");
            var title = strip.GetNode<Label>("TitleWindow/TrackTitle");
            var mode = strip.GetNode<Label>("LockState");
            var count = strip.GetNode<Label>("SongChangeCount");
            var inventory = NRun.Instance!.GlobalUi.RelicInventory;
            var chart = AccessTools.Method(ModType("Character.ChartRules"), "For").Invoke(null, [player])!;
            int Changes() => (int)AccessTools.Property(chart.GetType(),"Changes").GetValue(chart)!;
            int RealChanges() => (int)AccessTools.Field(chart.GetType(),"_actualSongChanges").GetValue(chart)!;
            string Track() => (string?)AccessTools.Field(cue.GetType(),"_trackPath").GetValue(cue) ?? "";
            bool Locked() => (bool)AccessTools.Field(cue.GetType(),"_locked").GetValue(cue)!;
            bool Progress() => (bool)AccessTools.Field(strip.GetType(),"_showAudioProgress").GetValue(strip)!;
            object? CounterTween() => AccessTools.Field(strip.GetType(),"_countTween").GetValue(strip);
            string FormatCount(int n)
            {
                var text = new LocString("gameplay_ui","PIPPI_PLAYER.count");
                text.Add("Count", n);
                return text.GetFormattedText();
            }
            void Count(string check, int n)
            {
                Check(check + " model", Changes(), n);
                Expect(check + " HUD", count.Text == FormatCount(n));
            }

            Expect("01 Player appears before an actual song", title.Text == (chinese ? "尚未选择曲目" : "No chart selected")
                && button.Disabled && !cue.Playing);
            Count("01 new battle",0);

            if (crowded)
            {
                for (int i=0;i<42;i++) player.AddRelicInternal(ModelDb.Relic<Anchor>().ToMutable());
                await Frame(14);
                Expect("Inventory genuinely wraps", inventory.GetLineCount()>1);
                var end = inventory.RelicNodes.Max(holder => holder.GetGlobalRect().End.Y);
                ReportLine($"NATIVE INVENTORY Y {end}; HUD {strip.GetGlobalRect()}");
                Expect("Entire capsule clears native relic rows", strip.GetGlobalRect().Position.Y > end);
                var last = inventory.RelicNodes[^1];
                var p = last.GetGlobalRect().GetCenter();
                room.GetViewport().PushInput(new InputEventMouseMotion { Position=p, GlobalPosition=p }, true);
                await Frame();
                var hover = room.GetViewport().GuiGetHoveredControl();
                Expect("Native relic still takes hover", hover == last || hover != null && last.IsAncestorOf(hover));
            }
            var rect = button.GetGlobalRect();
            Expect("osu capsule keeps 69x48 real target and click-through title", strip.GetGlobalRect().Encloses(rect)
                && button.Size == new Vector2(69,48) && title.GetParent<Control>().GetGlobalRect().End.X < rect.Position.X
                && title.MouseFilter == Control.MouseFilterEnum.Ignore && button.GetThemeStylebox("normal") is StyleBoxEmpty);

            if (pair)
            {
                var seats = NRun.Instance!.GlobalUi.MultiplayerPlayerContainer.GetChildren().OfType<NMultiplayerPlayerState>()
                    .Where(seat => seat.Hitbox?.IsVisibleInTree() == true).ToArray();
                Expect("Capsule clears the offline party panes", seats.Length > 0
                    && strip.GetGlobalRect().Position.Y > seats.Max(seat=>seat.Hitbox.GetGlobalRect().End.Y));
            }
            var maxAct = pair ? Combat.Players.Single(p => p != player) : null;
            async Task<T> Ally<T>() where T : CardModel
            {
                var beatmap = Combat.CreateCard<T>(maxAct!);
                await CardPileCmd.AddGeneratedCardToCombat(beatmap, PileType.Hand, maxAct!);
                await CardCmd.AutoPlay(_context,beatmap, beatmap.TargetType == TargetType.AnyEnemy ? Enemy : null);
                return beatmap;
            }
            var listening = AccessTools.Property(ModType("Settings.PippiAudioSettings"), "BeatmapListening");
            void SetListening(string name) => listening.SetValue(null, Enum.Parse(listening.PropertyType, name));
            AudioStream? allyAudio = null;
            if (pair)
            {
                Expect("41 before any local config edit PreferOwn is the default",
                    listening.GetValue(null)?.ToString() == "PreferOwn");
                try
                {
                    SetListening("OwnOnly");
                    await Ally<Circles>();
                    Expect("41 OwnOnly ignores a teammate even before the first local chart",
                        cue.Stream == null && !cue.Playing && button.Disabled);
                    Count("01 OwnOnly remote does not start local song accounting",0);
                }
                finally { SetListening("PreferOwn"); }
                var ally = await Ally<Circles>();
                string who = PlatformUtil.GetPlayerName(RunManager.Instance.NetService.Platform,maxAct!.NetId)?.Trim() ?? "";
                if (who.Length == 0) who = chinese ? "队友" : "Teammate";
                allyAudio = cue.Stream;
                Expect("42 remote chart shows actual player name and chart", title.Text == who + " · " + ally.CanonicalInstance.Title);
                Expect("41 42 before own song the audible teammate track can play", cue.Playing && Progress());
                Count("01 42 ally is not own opening",0);
                await Click(button);
                Expect("41 local user can lock the teammate audio", Locked());
            }
            var first = await Play<NewBeginnings>();
            var aTitle = first.CanonicalInstance.Title;
            Expect("42 first local chart owns the title immediately", title.Text == aTitle);
            Count("01 actual first chart",0);
            if (pair)
            {
                Expect("41 explicit teammate audio lock outranks own first chart",
                    cue.Stream == allyAudio && !Progress() && button.TooltipText.Contains(aTitle));
                await Click(button);
                await WaitFor(() => cue.Stream != allyAudio && Progress(), "Unlocked local chart loads");
                Expect("40 41 unlock switches to own chart", cue.Stream != allyAudio && Progress() && !Locked());
                var firstStream = cue.Stream;
                await Ally<Circles>();
                Expect("41 unlocked own chart cannot be interrupted by teammate", cue.Stream==firstStream && title.Text==aTitle && Progress());
                Count("01 41 later remote song unaffected",0);
            }
            await VerifyLockInputs(room, cue, button, title, Locked, Progress, aTitle);
            var a = cue.Stream;
            await Play<NewBeginnings>();
            Count("01 same chart again",0);
            Expect("01 same chart reuses audible stream", cue.Stream == a && Progress());
            await Shot("01-own-first");
            await Click(button);
            await QuietHover(button);
            await Shot("40-a-locked");
            var second = await Play<Circles>();
            var bTitle = second.CanonicalInstance.Title;
            Expect("40 mixed chart/audio info visual is truthful", Locked() && cue.Stream == a && title.Text == bTitle
                && !Progress() && button.TooltipText.Contains(aTitle) && button.TooltipText.Contains(bTitle));
            Count("01 B while locked",1);
            await Shot("40-b-while-a-locked");
            if (pair)
            {
                await Ally<TowerOfHeaven>();
                Expect("41 locked audio and own title safe from another teammate song", cue.Stream == a && title.Text == bTitle);
                Count("01 ally cannot increase own count",1);
            }
            await Click(button);
            var b = cue.Stream;
            Expect("40 new own chart immediately audible on unlock", b != a && cue.Playing && title.Text == bTitle && Progress() && !Locked());
            Count("40 unlock does not count as play",1);
            if (pair)
            {
                try
                {
                    SetListening("Everyone");
                    await Ally<TowerOfHeaven>();
                    var teammate = cue.Stream;
                    Expect("41 Everyone permits remote audio override but never replaces own chart title",
                        teammate != b && cue.Playing && title.Text == bTitle && !Progress());
                    Count("01 41 Everyone remote still is not a local song change",1);
                    await Click(button);
                    SetListening("OwnOnly");
                    await Ally<NewBeginnings>();
                    Expect("41 explicit lock outranks an updated preference and all later remote plays",
                        Locked() && cue.Stream == teammate && title.Text == bTitle && !Progress());
                    await Click(button);
                    Expect("40 41 unlocking after preference change returns to the local chart",
                        !Locked() && cue.Stream == b && Progress() && title.Text == bTitle);
                    await Ally<NewBeginnings>();
                    Expect("41 OwnOnly protects local audio after own opening", cue.Stream == b && Progress());
                    SetListening("Everyone");
                    await Ally<TowerOfHeaven>();
                    Expect("41 Everyone can interrupt again", cue.Stream == teammate && !Progress());
                    SetListening("PreferOwn");
                    Expect("41 changing from Everyone to PreferOwn immediately returns to own unlocked audio",
                        cue.Stream == b && Progress() && title.Text == bTitle);
                    Count("01 preference and lock are presentation only",1);
                }
                finally { SetListening("PreferOwn"); }
            }
            await Click(button);
            cue.Seek(0.93f);
            await WaitFor(() => cue.GetPlaybackPosition() >= 0.84f, "engine applied seek before same-track unlock");
            float beforeUnlock = cue.GetPlaybackPosition();
            await Click(button);
            Expect("40 same audio unlock keeps native playback position", !Locked() && cue.Stream == b
                && cue.GetPlaybackPosition() >= beforeUnlock - .07f);

            cue.Seek((float)b!.GetLength()-.09f);
            await WaitFor(() => !cue.Playing && mode.Text == (chinese ? "重播" : "Replay"), "43 real Godot Finished");
            Expect("43 EOF keeps chart stream, panel and localized replay action", cue.Stream == b && title.Text == bTitle
                && !Progress() && !Locked() && button.AccessibilityName == (chinese ? "重播" : "Replay"));
            Count("01 43 EOF is not a song change",1);
            await QuietHover(button);
            await Shot("43-replay-ready");
            await Click(button);
            Expect("43 native replay only restarts the same Ogg", cue.Playing && cue.GetPlaybackPosition()<2
                && cue.Stream == b && !Locked() && Progress());
            Count("01 43 manual replay doesn't count",1);
            await Click(button);
            cue.Seek((float)b.GetLength()-.09f);
            await WaitFor(() => cue.Playing && cue.GetPlaybackPosition()<1.5f, "Passive locked loop rolled over");
            Expect("43 lock still loops original audio", cue.Stream == b && Locked());
            Count("43 locked loop does not count",1);
            await Click(button);

            if (countFocused)
            {
                int turn = State.TurnNumber;
                PlayerCmd.EndTurn(player, canBackOut:false);
                await WaitFor(() => State.TurnNumber > turn && State.Phase == PlayerTurnPhase.Play, "Native next turn");
                Count("01 across a real turn boundary",1);

            }
            if (countFocused && light)
            {
                await Play<NewBeginnings>(); // Light DonKat also awards synthetic song changes.
                await RelicCmd.Obtain<DonKat>(player);
                var flash = AccessTools.Method(typeof(RelicModel), nameof(RelicModel.Flash));
                var instrument = new Harmony("qa.lightmusic.donkat");
                instrument.Patch(flash, prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(CountMusicFlash)));
                _musicDonKat = player.GetRelic<DonKat>();
                _musicFlashes = 0;
                try
                {
                    var tune = cue.Stream;
                    string path = Track();
                    int expected = Changes(), real = RealChanges();
                    object? lastAnimation = CounterTween();
                    await Play<Opener>();
                    Count("15 alternating manual-type play adds a synthetic switch", ++expected);
                    Check("15 synthetic DonKat visibly fires", _musicFlashes, 1);
                    Check("15 synthetic keeps real transition ledger", RealChanges(), real);
                    Expect("15 synthetic preserves actual chart/title/audio and creates HUD jump",
                        cue.Stream == tune && title.Text == aTitle && Track() == path && CounterTween() != lastAnimation && CounterTween() != null);
                    var def = await Play<DefendPippi>();
                    Count("15 second alternation remains a single event", ++expected);
                    Check("15 next alternate also fires once", _musicFlashes, 2);
                    lastAnimation = CounterTween();
                    await Play<Circles>(); // Skill → attack AND a genuine change on the same card.
                    Count("15 real + alternating on one card coalesce", ++expected);
                    Check("15 coalesced card flashes exactly once", _musicFlashes,3);
                    Check("15 coalesced card increments real ledger once", RealChanges(), real+1);
                    Expect("15 coalesced card plays actual new tune",
                        cue.Stream != tune && title.Text == bTitle && Track() != path && CounterTween() != lastAnimation);
                    await Shot("15-real-and-alternate-one-switch");
                }
                finally
                {
                    instrument.Unpatch(flash,HarmonyPatchType.Prefix,instrument.Id);
                    _musicDonKat = null;
                }
            }

            if (audioFocused)
            {
                var gameSound = NDebugAudioManager.Instance ?? throw new InvalidOperationException("No native audio settings");
                var setting = AccessTools.Property(ModType("Settings.PippiAudioSettings"), "BeatmapVolume");
                int chartVol = (int)setting.GetValue(null)!;
                float oldSfx = SaveManager.Instance.SettingsSave.VolumeSfx;
                int master = AudioServer.GetBusIndex("Master"), sfx = AudioServer.GetBusIndex("SFX");
                int routing = AudioServer.GetBusIndex(cue.Bus);
                float oldMaster = AudioServer.GetBusVolumeDb(master);
                float Amp(int index) => Mathf.DbToLinear(AudioServer.GetBusVolumeDb(index));
                try
                {
                    gameSound.SetMasterAudioVolume(1);
                    SaveManager.Instance.SettingsSave.VolumeSfx = 0;
                    gameSound.SetSfxAudioVolume(0);
                    setting.SetValue(null,67);
                    var before = cue.GetPlaybackPosition();
                    await WaitFor(() => cue.GetPlaybackPosition()>before+.08f, "Cue moves while SFX is disabled");
                    Expect("44 Chart audio is independent of disabled native SFX bus", routing != sfx && Amp(sfx)<.0001f
                        && AudioServer.GetBusSend(routing).ToString()=="Master" && Mathf.IsEqualApprox(Amp(routing),1)
                        && cue.Playing && Mathf.IsEqualApprox(cue.VolumeLinear,.67f));
                    setting.SetValue(null,0);
                    int switches = Changes();
                    await Play<NewBeginnings>();
                    Expect("44 chart-slider zero attenuates native source but not its playback clock", cue.Playing && cue.VolumeLinear<.0001f);
                    Count("44 switching still works with chart volume zero",switches+1);
                    setting.SetValue(null,67);
                    gameSound.SetMasterAudioVolume(0);
                    await Play<Circles>();
                    Expect("44 global native Master zero attenuates the independent cue", cue.Playing && Amp(master)<.0001f
                        && routing == AudioServer.GetBusIndex(cue.Bus) && Mathf.IsEqualApprox(cue.VolumeLinear,.67f));
                    Count("44 master zero does not change actual switch accounting", switches+2);
                    ReportLine("NATIVE VOLUME routing uses real Godot master/SFX setters; no physical speaker I/O");
                }
                finally
                {
                    setting.SetValue(null,chartVol);
                    SaveManager.Instance.SettingsSave.VolumeSfx = oldSfx;
                    gameSound.SetSfxAudioVolume(oldSfx);
                    AudioServer.SetBusVolumeDb(master,oldMaster);
                }
            }

            await EmptyHand();
            var longCard = await Play<ThroughTheFireAndFlames>();
            Expect("Marquee still shows full actual chart", title.Text == longCard.CanonicalInstance.Title);
            await WaitFor(() => title.Position.X < -5, "Title actually scrolls");
            Expect("The actual scrolling title is clipped inside unified capsule", title.GetParent<Control>().ClipContents);
            await Shot("long-track-scrolling");
            await CreatureCmd.Kill(Combat.Enemies.Where(enemy=>enemy.IsAlive).ToArray(),force:true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(() => cue.Stream == null && hud.HasNode("PippiNowPlaying"), "Combat ends and HUD remains available");
            Expect("43 victory clears unpinned audio and combat count", !Locked() && !cue.Playing);

            if (countFocused)
            {
                await RunManager.Instance.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,
                    ModelDb.Encounter<BowlbugsWeak>().ToMutable(),false);
                await WaitFor(() => NCombatRoom.Instance is { } next && next != room && hud.HasNode("PippiNowPlaying")
                    && State.Phase == PlayerTurnPhase.Play, "Second native battle opens cleanly");
                var newPanel = hud.GetNode<Control>("PippiNowPlaying");
                Expect("01 next real fight HUD starts at zero with no previous track",
                    newPanel.GetNode<Label>("SongChangeCount").Text == FormatCount(0)
                    && hud.GetNode<AudioStreamPlayer>("PippiBeatmapSfx").Stream == null);
            }
        }
    }
}
