using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Cards;
using Stream = Pippi.PippiCode.Cards.Stream;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        // Exercise the exported pack with real model IDs. The animation code
        // has no dependency on these tests or on the editor review project.
        private async Task VerifyPerformer(string suite, bool light, PippiCard[] cards)
        {
            var rig = (Node2D)Owner.GetCreatureNode()!.Body!;
            var actor = rig.GetNode<Node2D>("Stylus/Pippi");
            var play = actor.Get("play").AsGodotObject();
            var bones = actor.Get("rig").AsGodotObject();
            var target = Enemy.GetCreatureNode()!;
            var clock = (SceneTree)Engine.GetMainLoop();
            var settings = SaveManager.Instance.PrefsSave;
            var previousSpeed = Engine.TimeScale;
            var previousMode = settings.FastMode;
            var solo = ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!;
            var previousSolo = solo.GetValue(null);
            var fast = suite.EndsWith("-fast");
            string Key(CardModel card) => card.Id.Entry.RemovePrefix().ToLowerInvariant();
            string Id() => play.Get("id").AsStringName().ToString();
            int flights = 0, props = 0;
            bool sceneDemo = suite.Contains("-performer-scenes-");
            var acted = new HashSet<string>();
            var ids = new HashSet<string>();
            var seen = new HashSet<string>();
            var cardsInPlay = new HashSet<string>();
            int rendered = 0, detached = 0, contacts = 0;
            int catchingIdleSpin = 0;
            int index = 0;
            // A long setlist before Zenithfall can trigger Kiai and over twenty attacks.
            int frameLimit = suite.Contains("-performer-venue-") ? 5400 : 3600;
            var frames = suite.EndsWith("-capture") ? System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR") : null;
            var lastKey = "";
            var lastBeat = -1;
            bool lastFlight = false;
            void Observe()
            {
                ReadFrame();
                if (frames == null || index >= frameLimit) return;
                var key = Id();
                bool air = bones.Get("afloat").AsBool();
                int beat = play.Get("beat").AsInt32();
                if (key != lastKey || beat != lastBeat || air != lastFlight)
                {
                    var gaze = actor.Get("look").AsGodotObject().Get("fixation").AsVector2();
                    ReportLine($"FRAME {index} {key} hit={beat} air={air} t={play.Get("tick").AsSingle():F1} gaze={gaze}");
                    lastKey = key;
                    lastBeat = beat;
                    lastFlight = air;
                }
                using var image = clock.Root.GetTexture().GetImage();
                if (image != null && !image.IsEmpty() && image.SaveJpg(Path.Combine(frames, $"{index:D4}.jpg"), .98f) == Error.Ok)
                    index++;
            }
            void ReadFrame()
            {
                var id = Id();
                if (string.IsNullOrEmpty(id)) return;
                seen.Add(id);
                if (sceneDemo && actor.Get("direction").AsGodotObject().Get("weight").AsSingle() > .8f)
                    acted.Add(id);
                rendered++;
                if (bones.Get("afloat").AsBool())
                {
                    detached++;
                    // An idle spin may still be in the air as a card starts. Only
                    // count a catch during a transition from an airborne snapshot.
                    var from = actor.Get("transition").AsGodotDictionary();
                    if (from.TryGetValue("flight", out var air) && air.AsBool() &&
                        actor.Get("transition_age").AsSingle() < .19f && !play.Call("flies").AsBool())
                        catchingIdleSpin++;
                }
                if (play.Get("beat").AsInt32() >= 0) contacts++;
            }
            try
            {
                Engine.TimeScale = 1;
                settings.FastMode = FastModeType.Normal;
                solo.SetValue(null, fast);
                Check("performer bones", bones.Get("nodes").AsGodotDictionary().Count, 43);
                // Scores can be valid even when a concrete OnPlay override was
                // missed. Check the loaded Harmony table, including shared maps.
                var routes = new HashSet<System.Reflection.MethodInfo>();
                var folio = ModType("Character.PippiCardFolio");
                foreach (var card in cards)
                {
                    var key = Key(card);
                    if (suite.EndsWith("-registry"))
                    {
                        // A reflected subclass MethodInfo is a different dictionary
                        // key from the one Harmony patched on BeatmapCard itself.
                        var owner = HarmonyLib.AccessTools.Method(card.GetType(), "OnPlay").DeclaringType!;
                        var method = HarmonyLib.AccessTools.DeclaredMethod(owner, "OnPlay");
                        var hooks = HarmonyLib.Harmony.GetPatchInfo(method);
                        if (hooks?.Prefixes.Count(p => p.PatchMethod.DeclaringType?.DeclaringType == folio) != 1)
                        {
                            var found = hooks == null ? "unpatched" :
                                string.Join(", ", hooks.Prefixes.Select(p => p.PatchMethod.DeclaringType?.FullName));
                            throw new Exception($"Expected one performer entry for {key} on {owner}.OnPlay, found {found}");
                        }
                        routes.Add(method);
                    }
                    if (!ids.Add(key)) throw new Exception($"Duplicate id {key}");
                    if (rig.Call("has_card_props", key).AsBool()) props++;
                    foreach (bool plus in new[] { false, true })
                    {
                        rig.Call("begin_card_motion", key, light, plus, target.VfxSpawnPosition, true, target);
                        if (Id() != key || play.Get("light").AsBool() != light || play.Get("plus").AsBool() != plus)
                            throw new Exception($"Unresolved motion {key} Light={light} upgraded={plus}, got {Id()}");
                        if (play.Get("attack").AsBool() != (card.Type == CardType.Attack))
                            throw new Exception($"Wrong motion type for {key} ({card.Type})");
                        bool flying = play.Call("flies").AsBool();
                        if (flying != (key is "auto_mod" or "overaim" or "repeat_slider" or "backhand_flick"))
                            throw new Exception($"Unexpected pen ownership for {key}");
                        if (!plus && flying) flights++;
                    }
                }
                actor.Call("reset");
                rig.Call("play_motion", "idle");
                Check("distinct runtime scores", ids.Count, cards.Length);
                Check("cards with pen flights", flights, 4);
                Check("cards with local props", props, 109);
                Check("no generated motion assets in PCK", ResourceLoader.Exists("res://art_source/pippi_motion_review/review.gd") ? 1 : 0, 0);
                ReportLine($"PERFORMER registered={ids.Count} forms={ids.Count * 2} flights={flights} grounded={ids.Count-flights}");
                if (suite.EndsWith("-registry"))
                {
                    // Review pages and the game consume the same titles through different formatters.
                    string one = cards.Single(c => c is NumberOne).Title;
                    string normalPower = new MegaCrit.Sts2.Core.Localization.LocString("powers", "PIPPI-NUMBER_ONE_POWER.title").GetFormattedText();
                    string lightPower = new MegaCrit.Sts2.Core.Localization.LocString("powers", "PIPPI-CROSS_HUNDRED_POWER.title").GetFormattedText();
                    ReportLine($"NUMBER_ONE card={one} normal={normalPower} light={lightPower}");
                    Check("Number One keeps the hash in card and both powers", one == "#1" && normalPower == "#1" && lightPower == "#1" ? 1 : 0, 1);
                    ReportLine($"PERFORMER routed={ids.Count} different OnPlay methods={routes.Count}");
                    return;
                }

                async Task Pause(double seconds) => await clock.ToSignal(clock.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
                async Task Show<T>(bool plus = false) where T : CardModel
                {
                    var card = await Add<T>(upgrade: plus);
                    string expected = Key(card);
                    cardsInPlay.Add(expected);
                    int start = rendered;
                    seen.Remove(expected);
                    ReportLine($"ACTION begin {expected}");
                    await Play(card);
                    ReadFrame();
                    await Pause(fast ? .14 : .32);
                    ReportLine($"ACTION end {expected} active={Id()} ticks={rendered-start} beat={play.Get("beat").AsInt32()}");
                    Check("runtime " + expected, seen.Contains(expected) ? 1 : 0, 1);
                }
                clock.ProcessFrame += Observe;
                await Pause(.25);
                if (suite.Contains("-performer-reel-"))
                {
                    async Task Take<T>() where T : CardModel
                    {
                        await EmptyHand();
                        await PlayerCmd.SetEnergy(3,player);
                        await Pause(.28);
                        ReportLine($"TAKE {index} {typeof(T).Name}");
                        await Show<T>();
                        await Pause(1.05);
                    }
                    await Pause(.85);
                    await Take<StrikePippi>();
                    await Take<DefendPippi>();
                    await Take<RepeatSlider>();
                    await Take<Stream>();
                    await Take<PenDefense>();
                    await Take<HandSpeed>();
                    await Take<FullScreenJump>();
                    await Take<ComboX2>();
                    await Take<Marathon>();
                    await Take<LongStreamPractice>();
                    await Take<ModForm>();
                    await Take<AFoolMoonNight>();
                    await Take<SpunOutMod>();
                    await Take<SoundChimera>();
                    await Take<GalaxyCollapse>();
                    await Take<CapriccioInBlue>();
                    await Pause(.75);
                    ReportLine($"REEL {index}");
                    if (frames != null) Check("recorded entire reel",index>300 && index<frameLimit?1:0,1);
                    return;
                }
                bool contactReview = suite.Contains("-performer-contact-");
                if (contactReview || suite.Contains("-performer-encore-") || suite.Contains("-performer-venue-"))
                {
                    var peaks = new Dictionary<string, float>();
                    var strikes = new Dictionary<string, int>();
                    var direction = actor.Get("direction").AsGodotObject();
                    var veil = false;
                    void OnFrame()
                    {
                        string id = Id();
                        if (id.Length == 0) return;
                        var weight = direction.Get("weight").AsSingle();
                        peaks[id] = Math.Max(weight, peaks.GetValueOrDefault(id));
                        strikes[id] = Math.Max(play.Get("beat").AsInt32() + 1, strikes.GetValueOrDefault(id));
                        if (id == "hidden_mod" && actor.Material is ShaderMaterial shader &&
                            shader.Shader?.ResourcePath.EndsWith("/veil.gdshader") == true) veil = true;
                    }
                    async Task Exhibit<T>(bool plus = false) where T : CardModel
                    {
                        await EmptyHand();
                        if (light && typeof(T)==typeof(NightcoreMod) && Bpm<240)
                            await PowerCmd.ModifyAmount(_context,Owner.GetPower<Pippi.PippiCode.Powers.BpmPower>()!,240-Bpm,Owner,null);
                        await Show<T>(plus);
                        await Pause(fast ? .48 : 1.12);
                    }
                    clock.ProcessFrame += OnFrame;
                    try
                    {
                        SetReviewedCombo(180);
                        if (contactReview)
                        {
                            await Exhibit<DefendPippi>();
                            await Exhibit<Pippi.PippiCode.Cards.Stack>();
                            await Exhibit<PenDefense>();
                            await Exhibit<ChordSnap>();
                            await Exhibit<CrossScreen>();
                            await Exhibit<TempoBrake>();
                            await Exhibit<SlashAlt>();
                            await Exhibit<Supporter>();
                            await Exhibit<Reupload>();
                            await Exhibit<Down>();
                            await Exhibit<HitSound>();
                            await Exhibit<GripTape>();
                            await Exhibit<HeatAbnormal>();
                        }
                        else if (suite.Contains("-performer-encore-"))
                        {
                            await Exhibit<KeySequence>();
                            await Exhibit<Combo>();
                            await Exhibit<HitWindow>();
                            await Exhibit<FingerSwitch>();
                            // Standard Pen Pry only attacks when it removes block.
                            await CreatureCmd.GainBlock(Enemy, 18, ValueProp.Unpowered, null);
                            await Exhibit<PenPry>();
                            await Exhibit<NewCombo>();
                            await Exhibit<NightcoreMod>();
                            await Exhibit<Quaver>();
                            await Exhibit<AngeDuBlancPur>();
                            await Exhibit<HitSound>();
                            await Exhibit<PerfectMod>();
                            await Exhibit<SuddenDeathMod>();
                            await Exhibit<HiddenMod>();
                        }
                        else
                        {
                            await Exhibit<NightcoreMod>();
                            await Exhibit<Ooparts>();
                            await Exhibit<MyLove>();
                            await Exhibit<Lionheart>();
                            await Exhibit<DaidaiGenome>();
                            await Exhibit<FirstStorm>();
                            await Exhibit<Uta>();
                            await Exhibit<BassdropFreaks>();
                            await Exhibit<YuuakuNoInori>();
                            await Exhibit<AscensionToHeaven>();
                            SetReviewedCombo(260);
                            await Exhibit<YomiYori>();
                            await Exhibit<KiaiTime>();
                            await Exhibit<OperationZenithfall>();
                        }
                        await Pause(1.0);
                    }
                    finally { clock.ProcessFrame -= OnFrame; }
                    foreach (string key in cardsInPlay)
                    {
                        ReportLine($"ENCORE {key} peak={peaks.GetValueOrDefault(key):F2} hits={strikes.GetValueOrDefault(key)}");
                        Check("local effect " + key, peaks.GetValueOrDefault(key) >= .6f ? 1 : 0, 1);
                    }
                    if (cardsInPlay.Contains("hidden_mod"))
                    {
                        Check("veil active", veil ? 1 : 0, 1);
                        Check("veil released", actor.Material is ShaderMaterial sh &&
                            sh.Shader?.ResourcePath.EndsWith("/veil.gdshader") == true ? 1 : 0, 0);
                    }
                    Check("card selection", cardsInPlay.Count, 13);
                    ReportLine($"ENCORE inherited catch frames={catchingIdleSpin} in air={detached}");
                    Check("no new throws", detached - catchingIdleSpin, 0);
                    Check("stage cleared", Id().Length == 0 ? 1 : 0, 1);
                    Check("grip restored", bones.Get("stowed").AsSingle() < .001f ? 1 : 0, 1);
                    if (frames != null) Check("complete capture", index > 300 && index < frameLimit ? 1 : 0, 1);
                    return;
                }
                if (suite.Contains("-performer-review-"))
                {
                    var hits = new Dictionary<string, int>();
                    var hands = new HashSet<string>();
                    var doubleGrip = new HashSet<string>();
                    void OnSample()
                    {
                        string id = Id();
                        int beat = play.Get("beat").AsInt32();
                        if (beat < 0 || id.Length == 0) return;
                        hits[id] = Math.Max(beat + 1, hits.GetValueOrDefault(id));
                        if (play.Get("impact_age").AsSingle() > .045f) return;
                        if (bones.Get("release").AsSingle() > .97f) hands.Add(id);
                        if (!bones.Get("is_open").AsBool()) doubleGrip.Add(id);
                    }
                    async Task Review<T>() where T : CardModel
                    {
                        await EmptyHand();
                        await Show<T>();
                        await Pause(fast ? .38 : 1.12);
                    }
                    clock.ProcessFrame += OnSample;
                    try
                    {
                        SetReviewedCombo(180);
                        await Review<StrikePippi>();
                        await Review<HighAr>();
                        await Review<HardRockMod>();
                        await Review<Stream>();
                        await Review<CrossScreen>();
                        await Review<Jump>();
                        await Review<TheBigBlack>();
                        await Review<BreakSection>();
                        await Review<SpunOutMod>();
                        await Review<EverythingWillFreeze>();
                        await Review<SoundChimera>();
                        await Review<PpRework>();
                        await Review<ModForm>();
                        await Review<GalaxyCollapse>();
                        await Pause(1.0);
                    }
                    finally { clock.ProcessFrame -= OnSample; }
                    ReportLine($"REVIEW singles={string.Join(",", hands)} both={string.Join(",", doubleGrip)} beats={string.Join(",", hits)}");
                    foreach (var single in new[] { "high_ar", "hard_rock_mod", "stream", "jump", "the_big_black" })
                        Check("one hand " + single, hands.Contains(single) ? 1 : 0, 1);
                    Check("two hands sweep", doubleGrip.Contains("cross_screen") ? 1 : 0, 1);
                    Check("twelve cards and two guests", cardsInPlay.Count, 14);
                    Check("no throws", detached, 0);
                    Check("settled after performance", string.IsNullOrEmpty(Id()) ? 1 : 0, 1);
                    Check("pen back", bones.Get("stowed").AsSingle() < .001f ? 1 : 0, 1);
                    if (frames != null) Check("capture complete", index is > 300 and < 3600 ? 1 : 0, 1);
                    return;
                }
                if (sceneDemo)
                {
                    async Task Scene<T>() where T : CardModel
                    {
                        await Show<T>();
                        await Pause(fast ? .38 : 1.15);
                    }
                    await EmptyHand();
                    await Scene<HandSpeed>();
                    await Scene<BreakSection>();
                    choices.Preferred = await Add<StrikePippi>(PileType.Exhaust);
                    await Scene<Replay>();
                    await Scene<CycleHit>();
                    await Scene<Padoru>();
                    await Scene<TearRain>();
                    await EmptyHand();
                    await Scene<AFoolMoonNight>();
                    await Scene<EverythingWillFreeze>();
                    await Scene<CinemaMod>();
                    await Scene<SpunOutMod>();
                    await Scene<ModForm>();
                    await Scene<SoundChimera>();
                    await Scene<GalaxyCollapse>();
                    await Scene<PpRework>();
                    await Pause(.8);
                    ReportLine($"SCENES observed={string.Join(",", acted)} frames={rendered} airborne={detached}");
                    foreach (string key in cardsInPlay)
                        Check("scene visible " + key, acted.Contains(key) ? 1 : 0, 1);
                    Check("no toss", detached, 0);
                    Check("released prop", bones.Get("stowed").AsSingle() < .001f ? 0 : 1, 0);
                    Check("all settled", string.IsNullOrEmpty(Id()) ? 1 : 0, 1);
                    return;
                }
                if (suite.Contains("-performer-auto-"))
                {
                    await VerifyAutoMotion(light, fast, rig, play, bones, clock);
                    Check("only Auto performed", seen.SetEquals(["auto_mod"]) ? 1 : 0, 1);
                    await Show<StrikePippi>();
                    await Pause(1.25);
                    Check("settled after next play", string.IsNullOrEmpty(Id()) ? 1 : 0, 1);
                    return;
                }
                await Show<DefendPippi>();
                await Show<HandSpeed>(true);
                await Show<PenDefense>();
                await Show<StrikePippi>();
                await Show<RepeatSlider>();
                await Show<Stream>();
                await Show<Overaim>();
                await Pause(1.1);
                if (suite.EndsWith("-capture"))
                {
                    await EmptyHand();
                    await Show<CountIn>();
                    await Show<FullScreenJump>();
                    await Show<TouchDeviceMod>();
                    await Pause(.6);
                    await Show<SideToSide>();
                    await EmptyHand();
                    choices.Preferred = await Add<StrikePippi>();
                    await Show<Miss>();
                    await EmptyHand();
                    await Show<DiscoPrince>();
                    await Show<CinemaMod>();
                    await EmptyHand();
                }
                await Show<HitSound>();
                await Show<GripTape>();
                await Show<Circles>();
                await Show<NumberOne>(true);
                await Show<SpunOutMod>();
                if (suite.EndsWith("-capture"))
                {
                    await Show<HiddenMod>();
                    await Show<StrikePippi>();
                    await Show<DefendPippi>();
                }
                await Pause(2.3);
                if (frames != null) Check("captured samples", index is > 300 and < 3600 ? 1 : 0, 1);
                Check("runtime flight", detached > 0 ? 1 : 0, 1);
                Check("runtime impacts", contacts > 0 ? 1 : 0, 1);
                Check("settled", string.IsNullOrEmpty(Id()) ? 1 : 0, 1);
                Check("returns pen", bones.Get("air_prop").AsBool() ? 0 : 1, 1);
                ReportLine($"PERFORMER sampled={rendered} incoming={cardsInPlay.Count} seen={seen.Count} airborne={detached} struck={contacts}");
            }
            finally
            {
                clock.ProcessFrame -= Observe;
                Engine.TimeScale = previousSpeed;
                settings.FastMode = previousMode;
                solo.SetValue(null, previousSolo);
            }
        }
    }
}
