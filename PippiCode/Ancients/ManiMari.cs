using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Settings;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Ancients;

public sealed class ManiMari : CustomAncientModel
{
    private const string Icon = MainFile.ResPath + "/images/ancients/mani_mari_portrait.png";
    private const string IconOutline = MainFile.ResPath + "/images/ancients/mani_mari_outline.svg";
    private const string MapArtworkPath = MainFile.ResPath + "/images/ancients/mani_mari_map.png";
    private const string MapOutlinePath = MainFile.ResPath + "/images/ancients/mani_mari_map_outline.png";
    private const string AudioRoot = MainFile.ResPath + "/audio/ancients/";
    private AudioStreamPlayer? _roomCue;

    public override string CustomScenePath => MainFile.ResPath + "/scenes/ancients/mani_mari.tscn";
    public override string CustomMapIconPath => MapArtworkPath;
    public override string CustomMapIconOutlinePath => MapOutlinePath;
    public override string CustomRunHistoryIconPath => Icon;
    public override string CustomRunHistoryIconOutlinePath => IconOutline;

    public override bool IsValidForAct(ActModel act) => false;

    protected override AncientDialogueSet DefineDialogues() => new()
    {
        FirstVisitEverDialogue = new AncientDialogue(AudioRoot + "mani_reply.wav"),
        AgnosticDialogues = [new AncientDialogue(AudioRoot + "mari_reply.wav") { IsRepeating = true }],
        // BaseLib fills the character-specific variants from the localization table.
        CharacterDialogues = [],
    };

    public override void ConfigureBackgroundScene(Control backgroundScene)
    {
        string bus = BeatmapSfxBus.GetOrCreate();
        var roomTone = backgroundScene.GetNodeOrNull<AudioStreamPlayer>("TwinRoomTone");
        if (roomTone is { Stream: AudioStreamWav wave })
        {
            wave.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wave.LoopBegin = 0;
            wave.LoopEnd = (int)Math.Round(wave.GetLength() * wave.MixRate);
            roomTone.Bus = bus;
        }
        _roomCue = backgroundScene.GetNodeOrNull<AudioStreamPlayer>("TwinRoomCue");
        if (_roomCue is not null)
            _roomCue.Bus = bus;
    }

    private void PlayRoomCue(string path)
    {
        if (_roomCue is not { } cue || !GodotObject.IsInstanceValid(cue) || !cue.IsInsideTree())
            return;
        cue.Stream = GD.Load<AudioStream>(path);
        cue.Play();
    }

    // The native dialogue layout calls this when the line actually appears.
    [HarmonyPatch(typeof(NAncientDialogueLine), nameof(NAncientDialogueLine.PlaySfx))]
    private static class DialogueSound
    {
        private static bool Prefix(AncientEventModel ____ancient, AncientDialogueLine ____line)
        {
            if (____ancient is not ManiMari twins)
                return true;
            var path = ____line.GetSfxOrFallbackPath();
            if (!path.StartsWith(AudioRoot, StringComparison.Ordinal))
                return true;
            twins.PlayRoomCue(path);
            return false;
        }
    }

    protected override OptionPools MakeOptionPools
    {
        get
        {
            var pools = GiftPools();
            return new OptionPools(MakePool(pools[0]), MakePool(pools[1]), MakePool(pools[2]));
        }
    }

    private static RelicModel[][] GiftPools() =>
    [
        [ModelDb.Relic<MagneticSwitch>(), ModelDb.Relic<FourKey>(), ModelDb.Relic<Rice>(),
            ModelDb.Relic<Stacking>()],
        [ModelDb.Relic<SevenKey>(), ModelDb.Relic<LongNote>(), ModelDb.Relic<JudgmentLine>(),
            ModelDb.Relic<PracticeTicket>()],
        [ModelDb.Relic<Chord>(), ModelDb.Relic<MissingKeys>(), ModelDb.Relic<DanTrial>(),
            ModelDb.Relic<MechanicalKeyboard>()],
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var owner = Owner ?? throw new InvalidOperationException("The twins need a player before rolling gifts.");
        var pools = GiftPools();
        if (LightHandLimit.Enabled(owner))
            return RankedGifts.Draw(pools.SelectMany(pool => pool).Where(r => r.IsAllowedAtNeow(owner)), Rng, 3)
                .Select(r => GiftOption(owner, r.ToMutable())).ToList();
        return GetOptionsFromThreePools(Options(owner, pools[0]), Options(owner, pools[1]), Options(owner, pools[2]));
    }

    private List<EventOption> Options(Player owner, IEnumerable<RelicModel> pool) =>
        pool.Where(relic => relic.IsAllowedAtNeow(owner)).Select(relic => GiftOption(owner, relic.ToMutable())).ToList();

    private EventOption GiftOption(Player owner, RelicModel relic) => RelicOption(relic, async () =>
    {
        PlayRoomCue(AudioRoot + "gift_confirm.wav");
        await RelicCmd.Obtain(relic, owner);
        Done();
    });

    // Choose once while generating a new run. RoomSet already saves the chosen ancient
    // and is rebuilt from the same run seed on every peer.
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.GenerateRooms))]
    private static class Opening
    {
        private static readonly AccessTools.FieldRef<ActModel, RoomSet> Rooms =
            AccessTools.FieldRefAccess<ActModel, RoomSet>("_rooms");

        [HarmonyPriority(Priority.Last)]
        private static void Postfix(RunManager __instance)
        {
            if (__instance.DebugOnlyGetState() is not { } run || !EligibleForPippiAncients(run))
                return;

            bool forced = Forced(run);
            var rooms = Rooms(run.Acts[0]);
            if (forced || (rooms.HasAncient && rooms.Ancient is Neow && RollsTwins(run.Rng.Seed)))
                rooms.Ancient = ModelDb.AncientEvent<ManiMari>();
            if (forced && run.Acts.Count > 1)
                Rooms(run.Acts[1]).Ancient = ModelDb.AncientEvent<Mocha>();
            if (forced && run.Acts.Count > 2 && run.Acts[2] is Glory)
                Rooms(run.Acts[2]).Ancient = ModelDb.AncientEvent<Yuzu>();
        }
    }

    internal static bool EligibleForPippiAncients(RunState run) =>
        run.CurrentActIndex == 0 && run.Acts.Count > 0 &&
        run.GameMode is (GameMode.Standard or GameMode.Dread) &&
        !run.IsCustomGame && run.Modifiers.All(LightMode.IsPippiConfig) &&
        !EncounterSettings.Blocks(run, ExcludedEncounter.Ancients) &&
        (Forced(run) || run.Players.Any(player => player.Character is PippiCharacter));

    private static bool Forced(RunState run) => run.Modifiers.Any(m => m is PippiAncientRules);

    internal static bool RollsTwins(ulong seed) => new Rng(seed, "Pippi.ManiMari.Opening").NextInt(2) == 0;
}

public sealed class PippiAncientRules : ModifierModel
{
    public override bool ShouldReceiveCombatHooks => false;
    protected override string IconPath => MainFile.ResPath + "/images/ui/pippi_ancients.png";
}
