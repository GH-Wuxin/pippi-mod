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
using Pippi.PippiCode.Character;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Ancients;

public sealed class Yuzu : CustomAncientModel
{
    private const string Images = MainFile.ResPath + "/images/ancients/yuzu_";
    private const string Audio = MainFile.ResPath + "/audio/ancients/yuzu_";
    private const string CatchSound = Audio + "catch.wav";
    private const string DashSound = Audio + "dash.wav";
    private AudioStreamPlayer? _roomCue;

    public override string CustomScenePath => MainFile.ResPath + "/scenes/ancients/yuzu.tscn";
    public override string CustomMapIconPath => Images + "map.png";
    public override string CustomMapIconOutlinePath => Images + "map_outline.png";
    public override string CustomRunHistoryIconPath => Images + "portrait.png";
    public override string CustomRunHistoryIconOutlinePath => Images + "portrait_outline.png";
    public override IEnumerable<CharacterModel> AnyCharacterDialogueBlacklist =>
        [ModelDb.Character<PippiCharacter>()];

    public override bool IsValidForAct(ActModel act) =>
        act is Glory && CurrentGeneratingRunState.State is { } run && ManiMari.EligibleForPippiAncients(run);

    protected override AncientDialogueSet DefineDialogues() => new()
    {
        FirstVisitEverDialogue = new AncientDialogue(CatchSound),
        AgnosticDialogues = [new AncientDialogue(CatchSound) { IsRepeating = true }],
        CharacterDialogues = [],
    };

    private static YuzuRelic[][] Gifts() =>
    [
        [ModelDb.Relic<CatcherPlatter>(), ModelDb.Relic<FreshBox>(), ModelDb.Relic<Pitting>()],
        [ModelDb.Relic<Hyperdash>(), ModelDb.Relic<FullPlatter>(), ModelDb.Relic<EmptyPlatter>()],
        [ModelDb.Relic<BananaShower>(), ModelDb.Relic<Harvest>(), ModelDb.Relic<FinishLine>()],
    ];

    protected override OptionPools MakeOptionPools
    {
        get
        {
            var pools = Gifts();
            return new OptionPools(MakePool(pools[0]), MakePool(pools[1]), MakePool(pools[2]));
        }
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var owner = Owner ?? throw new InvalidOperationException("Yuzu needs a player before rolling gifts.");
        var pools = Gifts();
        if (LightHandLimit.Enabled(owner))
        {
            var rolled = RankedGifts.ThreeWithGuest<YuzuRelic>(pools.SelectMany(x => x),
                ModelDb.Relic<FruitBasket>(), Rng, true);
            return rolled.Select(r => Gift(owner, r.ToMutable())).ToList();
        }
        return GetOptionsFromThreePools(Options(owner, pools[0]), Options(owner, pools[1]), Options(owner, pools[2]));
    }

    private List<EventOption> Options(Player owner, IEnumerable<YuzuRelic> pool) =>
        pool.Select(relic => Gift(owner, relic.ToMutable())).ToList();

    private EventOption Gift(Player owner, RelicModel relic) => RelicOption(relic, async () =>
    {
        PlayCue(DashSound);
        await RelicCmd.Obtain(relic, owner);
        Done();
    });

    public override void ConfigureBackgroundScene(Control backgroundScene)
    {
        string bus = BeatmapSfxBus.GetOrCreate();
        _roomCue = backgroundScene.GetNode<AudioStreamPlayer>("YuzuRoomCue");
        _roomCue.Bus = bus;
        var breeze = backgroundScene.GetNode<AudioStreamPlayer>("YuzuBreeze");
        breeze.Bus = bus;
        if (breeze.Stream is AudioStreamWav wind)
        {
            wind.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wind.LoopBegin = 0;
            wind.LoopEnd = (int)Math.Round(wind.GetLength() * wind.MixRate);
        }

        backgroundScene.Ready += () => AnimateCatch(backgroundScene);
    }

    private void AnimateCatch(Control scene)
    {
        var actor = scene.GetNode<Control>("StageFrame/Stage/Actor/YuzuActor");
        var platter = scene.GetNode<Control>("StageFrame/Stage/Catcher/YuzuPlatter");
        var fruit = scene.GetNode<Control>("StageFrame/Stage/Fruit/YuzuOrange");
        actor.Position = new Vector2(-15, 0);
        platter.Position = new Vector2(-41, 1);
        fruit.Position = new Vector2(10, -390);
        fruit.Modulate = Colors.Transparent;

        var tween = scene.CreateTween();
        tween.TweenProperty(fruit, "position", Vector2.Zero, 0.62)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(fruit, "modulate", Colors.White, 0.11);
        tween.Parallel().TweenProperty(actor, "position", Vector2.Zero, 0.33)
            .SetDelay(0.10).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(platter, "position", Vector2.Zero, 0.41)
            .SetDelay(0.09).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => PlayCue(CatchSound)));
        tween.TweenProperty(platter, "position:y", 9.0f, 0.075);
        tween.Parallel().TweenProperty(fruit, "position:y", 9.0f, 0.075);
        tween.TweenProperty(platter, "position:y", 0.0f, 0.21)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(fruit, "position:y", 0.0f, 0.21)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    private void PlayCue(string path)
    {
        if (_roomCue is not { } cue || !GodotObject.IsInstanceValid(cue) || !cue.IsInsideTree())
            return;
        cue.Stream = GD.Load<AudioStream>(path);
        cue.Play();
    }

    [HarmonyPatch(typeof(NAncientDialogueLine), nameof(NAncientDialogueLine.PlaySfx))]
    private static class DialogueSound
    {
        private static bool Prefix(AncientEventModel ____ancient, AncientDialogueLine ____line)
        {
            if (____ancient is not Yuzu yuzu)
                return true;

            string path = ____line.GetSfxOrFallbackPath();
            if (!path.StartsWith(Audio, StringComparison.Ordinal))
                return true;

            // The opening catch plays when the fruit reaches the disc.
            if (path != CatchSound)
                yuzu.PlayCue(path);
            return false;
        }
    }
}
