using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Ancients;

public sealed class Mocha : CustomAncientModel
{
    private const string Images = MainFile.ResPath + "/images/ancients/";
    private const string Audio = MainFile.ResPath + "/audio/ancients/mocha_";
    private AudioStreamPlayer? _cue;

    public override string CustomScenePath => MainFile.ResPath + "/scenes/ancients/mocha.tscn";
    public override string CustomMapIconPath => Images + "mocha_map.png";
    public override string CustomMapIconOutlinePath => Images + "mocha_map_outline.png";
    public override string CustomRunHistoryIconPath => Images + "mocha_portrait.png";
    public override string CustomRunHistoryIconOutlinePath => Images + "mocha_portrait_outline.png";

    public override bool IsValidForAct(ActModel act) =>
        act is Hive && CurrentGeneratingRunState.State is { } run && ManiMari.EligibleForPippiAncients(run);

    [HarmonyPatch(typeof(NMapScreen), "GetLineEndpoint")]
    private static class MapPathAnchor
    {
        private static void Postfix(NMapPoint point, IRunState ____runState, ref Vector2 __result)
        {
            // Start the dotted branches above the raised drumsticks.
            if (point is NAncientMapPoint && ____runState.Act.Ancient is Mocha)
                __result.Y -= point.Size.Y * 0.45f;
        }
    }

    protected override AncientDialogueSet DefineDialogues() => new()
    {
        FirstVisitEverDialogue = new AncientDialogue(Audio + "greeting.wav"),
        AgnosticDialogues = [new AncientDialogue(Audio + "greeting.wav") { IsRepeating = true }],
        CharacterDialogues = [],
    };

    private static MochaRelic[][] Gifts() =>
    [
        [ModelDb.Relic<ScoreSwap>(), ModelDb.Relic<Tuning>(), ModelDb.Relic<FirstPick>()],
        [ModelDb.Relic<DonKat>(), ModelDb.Relic<BigNote>(), ModelDb.Relic<DrumRoll>()],
        [ModelDb.Relic<Kiai>(), ModelDb.Relic<TwinSticks>(), ModelDb.Relic<Rehearsal>(), ModelDb.Relic<PerformanceFee>()],
    ];

    protected override OptionPools MakeOptionPools
    {
        get
        {
            var gifts = Gifts();
            return new OptionPools(MakePool(gifts[0]), MakePool(gifts[1]), MakePool(gifts[2]));
        }
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var owner = Owner ?? throw new InvalidOperationException("mocha needs a player before rolling gifts.");
        var gifts = Gifts();
        return GetOptionsFromThreePools(Options(owner, gifts[0]), Options(owner, gifts[1]), Options(owner, gifts[2]));
    }

    private List<EventOption> Options(Player owner, IEnumerable<MochaRelic> pool) =>
        pool.Where(relic => relic.CanOffer(owner)).Select(relic => Gift(owner, relic.ToMutable())).ToList();

    private EventOption Gift(Player owner, RelicModel relic) => RelicOption(relic, async () =>
    {
        PlayCue(Audio + "confirm.wav");
        await RelicCmd.Obtain(relic, owner);
        Done();
    });

    public override void ConfigureBackgroundScene(Control backgroundScene)
    {
        string bus = BeatmapSfxBus.GetOrCreate();
        _cue = backgroundScene.GetNodeOrNull<AudioStreamPlayer>("MochaRoomCue");
        if (_cue is not null)
            _cue.Bus = bus;
        if (backgroundScene.GetNodeOrNull<AudioStreamPlayer>("MochaRoomTone") is { Stream: AudioStreamWav wave } tone)
        {
            wave.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wave.LoopBegin = 0;
            wave.LoopEnd = (int)Math.Round(wave.GetLength() * wave.MixRate);
            tone.Bus = bus;
        }
    }

    private void PlayCue(string path)
    {
        if (_cue is not { } cue || !GodotObject.IsInstanceValid(cue) || !cue.IsInsideTree())
            return;
        cue.Stream = GD.Load<AudioStream>(path);
        cue.Play();
    }

    [HarmonyPatch(typeof(NAncientDialogueLine), nameof(NAncientDialogueLine.PlaySfx))]
    private static class MochaDialogueSound
    {
        private static bool Prefix(AncientEventModel ____ancient, AncientDialogueLine ____line)
        {
            if (____ancient is not Mocha mocha)
                return true;
            string path = ____line.GetSfxOrFallbackPath();
            if (!path.StartsWith(Audio, StringComparison.Ordinal))
                return true;
            mocha.PlayCue(path);
            return false;
        }
    }
}
