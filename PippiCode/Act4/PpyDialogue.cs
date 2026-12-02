using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Act4;

public sealed class PpyDialogueEncounter() : CustomEncounterModel(RoomType.Monster, autoAdd: false)
{
    public override bool IsValidForAct(ActModel act) => false;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Ppy>()];
    public override IEnumerable<string> ExtraAssetPaths => PpyPresentation.EscapeArt;
    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, Rng rng) => PippiFourthAct.Arena();
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<Ppy>().ToMutable(), null)];
}

public abstract class PpyTransition() : CustomEventModel(autoAdd: false)
{
    private const int FinalLine = 3;
    private int _line;
    private NSpeechBubbleVfx? _bubble;

    public override EventLayoutType LayoutType => EventLayoutType.Combat;
    public override EncounterModel CanonicalEncounter => ModelDb.Encounter<PpyDialogueEncounter>();
    public override bool IsShared => true;
    public override IEnumerable<LocString> GameInfoOptions => [];

    private bool AfterCombat => this is PpyAfterFourthAct;
    private bool ReadyToLeave => AfterCombat || _line == FinalLine;
    private static LocString Blank => new("events", "PIPPI_ACT4_EMPTY");

    protected override void SetInitialEventState(bool isPreFinished) => SetEventState(Blank, GenerateInitialOptions());
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => [AdvanceOption()];

    private EventOption AdvanceOption()
    {
        LocString title = ReadyToLeave
            ? new("events", "PIPPI_ACT4_NEXT")
            : new("ancients", _line == 1 ? "THE_ARCHITECT.RESPOND" : "THE_ARCHITECT.CONTINUE");
        return Option(Advance, title, Blank).ThatWontSaveToChoiceHistory();
    }

    public override Task AfterEventStarted()
    {
        if (AfterCombat)
            TaskHelper.RunSafely(PlayEscape());
        else
            Speak();
        return Task.CompletedTask;
    }

    private Task Advance()
    {
        if (ReadyToLeave)
        {
            if (Owner is { } owner && LocalContext.IsMe(owner))
            {
                CloseBubble();
                // The previous boss proceed already used the native act-change vote for this act.
                // Use this dialogue's vote to enter the next room after its options have settled.
                Callable.From(() => { TaskHelper.RunSafely(RunManager.Instance.EnterNextAct()); }).CallDeferred();
            }
            SetEventFinished(Blank);
            return Task.CompletedTask;
        }

        _line++;
        SetEventState(Blank, [AdvanceOption()]);
        if (Owner is { } local && LocalContext.IsMe(local))
        {
            Speak();
            if (_line == FinalLine)
                TaskHelper.RunSafely(PlayEscape());
        }
        return Task.CompletedTask;
    }

    private static Creature? FindPpy() =>
        NCombatRoom.Instance?.CreatureNodes.FirstOrDefault(node => node.Entity.Monster is Ppy)?.Entity;

    private void Speak()
    {
        CloseBubble();
        if (Owner is not { } owner)
            return;
        var pippi = owner.Character is PippiCharacter ? owner :
            owner.RunState.Players.FirstOrDefault(player => player.Character is PippiCharacter);
        var ppy = FindPpy();
        var speaker = _line is 0 or 2 ? pippi?.Creature : ppy;
        if (speaker == null)
            return;

        if (_line == 1 && ppy != null)
            PpyPresentation.SetDialoguePose(ppy, "smirk");
        else if (_line == 2)
        {
            if (speaker.GetCreatureNode()?.Body is { } rig && rig.HasMethod("wind_up_summit_attack"))
                rig.Call("wind_up_summit_attack");
            if (ppy != null)
                PpyPresentation.SetDialoguePose(ppy, "surprise");
        }

        var text = new LocString("events", Id.Entry + ".dialogue." + _line);
        _bubble = TalkCmd.Play(text, speaker,
            speaker.IsMonster ? VfxColor.DarkGray : pippi!.Character.SpeechBubbleColor, VfxDuration.Forever);
    }

    private async Task PlayEscape()
    {
        var options = (NEventRoom.Instance?.Layout as NCombatEventLayout)?.GetNodeOrNull<Control>("%OptionsContainer");
        var ppy = FindPpy();
        if (options == null || ppy == null)
            return;
        options.Hide();
        if (AfterCombat)
            PpyPresentation.SetDialoguePose(ppy, PpyPresentation.GroundedPose);
        var timer = options.GetTree().CreateTimer(AfterCombat ? 0.56 : 0.80);
        await options.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
        CloseBubble();
        await PpyPresentation.Escape(ppy, AfterCombat);
        if (GodotObject.IsInstanceValid(options) && options.IsInsideTree())
        {
            options.Show();
            (NEventRoom.Instance?.Layout as NCombatEventLayout)?.DefaultFocusedControl?.GrabFocus();
        }
    }

    private void CloseBubble()
    {
        if (GodotObject.IsInstanceValid(_bubble) && _bubble!.IsInsideTree())
            TaskHelper.RunSafely(_bubble.AnimOut());
        _bubble = null;
    }

    protected override void OnEventFinished() => CloseBubble();
}

public sealed class PpyBeforeFourthAct : PpyTransition;
public sealed class PpyAfterFourthAct : PpyTransition;
