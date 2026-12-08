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
    internal const int FinalLine = 5;
    internal const int SkipIndex = 1;
    private int _line;
    private bool _leaving;
    private NSpeechBubbleVfx? _bubble;

    public override EventLayoutType LayoutType => EventLayoutType.Combat;
    public override EncounterModel CanonicalEncounter => ModelDb.Encounter<PpyDialogueEncounter>();
    public override bool IsShared => true;
    public override IEnumerable<LocString> GameInfoOptions => [];

    private bool AfterCombat => this is PpyAfterFourthAct;
    private bool ReadyToLeave => AfterCombat || _line == FinalLine;
    internal bool CanSkip => !ReadyToLeave && !IsFinished;
    private static bool IsPippiLine(int line) => (line & 1) != 0;
    private static LocString Blank => new("events", "PIPPI_ACT4_EMPTY");

    protected override void SetInitialEventState(bool isPreFinished) => SetEventState(Blank, GenerateInitialOptions());

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        LocString title = ReadyToLeave
            ? new("events", "PIPPI_ACT4_NEXT")
            : new("ancients", IsPippiLine(_line + 1) ? "THE_ARCHITECT.RESPOND" : "THE_ARCHITECT.CONTINUE");
        var next = Option(Advance, title, Blank).ThatWontSaveToChoiceHistory();
        return ReadyToLeave ? [next] :
            [next, Option(() => Reveal(true), new LocString("events", "PIPPI_ACT4_SKIP"), Blank).ThatWontSaveToChoiceHistory()];
    }

    public override Task AfterEventStarted()
    {
        if (AfterCombat)
            TaskHelper.RunSafely(PlayEscape(false));
        else
            Speak(false);
        return Task.CompletedTask;
    }

    private Task Advance()
    {
        if (ReadyToLeave)
        {
            if (_leaving) return Task.CompletedTask;
            _leaving = true;
            if (Owner is { } owner && LocalContext.IsMe(owner))
            {
                CloseBubble();
                Callable.From(() => { TaskHelper.RunSafely(RunManager.Instance.EnterNextAct()); }).CallDeferred();
            }
            SetEventFinished(Blank);
            return Task.CompletedTask;
        }
        return Reveal(false);
    }

    private Task Reveal(bool skip)
    {
        if (!CanSkip) return Task.CompletedTask;
        _line = skip ? FinalLine : _line + 1;
        SetEventState(Blank, GenerateInitialOptions());
        if (Owner is { } local && LocalContext.IsMe(local))
        {
            Speak(skip);
            if (_line == FinalLine) TaskHelper.RunSafely(PlayEscape(skip));
        }
        return Task.CompletedTask;
    }

    private static Creature? FindPpy() =>
        NCombatRoom.Instance?.CreatureNodes.FirstOrDefault(node => node.Entity.Monster is Ppy)?.Entity;

    private void Speak(bool skip)
    {
        CloseBubble();
        if (Owner is not { } owner) return;
        var pippi = owner.Character is PippiCharacter ? owner :
            owner.RunState.Players.FirstOrDefault(player => player.Character is PippiCharacter);
        var ppy = FindPpy();
        var speaker = IsPippiLine(_line) ? pippi?.Creature : ppy;
        if (_line == 0 && ppy != null)
            PpyPresentation.SetDialoguePose(ppy, "smirk");
        else if (_line == FinalLine)
        {
            if (speaker?.GetCreatureNode()?.Body is { } rig && rig.HasMethod("wind_up_summit_attack"))
                rig.Call("wind_up_summit_attack");
            if (ppy != null) PpyPresentation.SetDialoguePose(ppy, "surprise");
        }
        if (skip || speaker == null) return;
        var text = new LocString("events", Id.Entry + ".dialogue." + _line);
        _bubble = TalkCmd.Play(text, speaker,
            speaker.IsMonster ? VfxColor.DarkGray : pippi!.Character.SpeechBubbleColor, VfxDuration.Forever);
    }

    private async Task PlayEscape(bool skip)
    {
        var room = NEventRoom.Instance;
        var options = room?.Layout?.GetNodeOrNull<Control>("%OptionsContainer");
        var ppy = FindPpy();
        options?.Hide();
        try
        {
            if (room == null || ppy == null) return;
            if (AfterCombat) PpyPresentation.SetDialoguePose(ppy, PpyPresentation.GroundedPose);
            var timer = room.GetTree().CreateTimer(AfterCombat ? 0.56 : skip ? 0.36 : 1.55);
            await room.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
            CloseBubble();
            if (NEventRoom.Instance == room && !_leaving) await PpyPresentation.Escape(ppy, AfterCombat);
        }
        finally
        {
            if (AfterCombat)
            {
                // Legacy saves may still contain the old post-fight event.
                if (GodotObject.IsInstanceValid(options) && options!.IsInsideTree()) options.Show();
            }
            else if (!_leaving && !IsFinished && NEventRoom.Instance == room &&
                     RunManager.Instance.EventSynchronizer.GetLocalEvent() == this)
            {
                // Every peer acknowledges the animation using the same shared event page.
                // The last acknowledgement advances all players without another click.
                RunManager.Instance.EventSynchronizer.ChooseLocalOption(0);
            }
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

internal static class PpyDialogue
{
    private static Creature? Speaker(Ppy boss)
    {
        if (boss.Creature.CombatState is not { Encounter: PpyEncounter } combat) return null;
        var local = LocalContext.GetMe(combat);
        return (local?.Character is PippiCharacter ? local : combat.Players.FirstOrDefault(p => p.Character is PippiCharacter))?.Creature;
    }

    internal static NSpeechBubbleVfx? Say(Creature speaker, string key, double seconds)
    {
        if (speaker.GetCreatureNode() is not { } node || speaker.GetVfxContainer() is not { } parent) return null;
        var color = speaker.Player?.Character.SpeechBubbleColor ?? VfxColor.DarkGray;
        // ppy is already at zero HP on the last line, so TalkCmd would suppress it.
        string text = new LocString("events", "PIPPI_PPY." + key).GetFormattedText();
        // Leave the attack and bonus intents above his head readable during the opening exchange.
        var bubble = speaker.IsMonster && NCombatRoom.Instance is { } room
            ? NSpeechBubbleVfx.Create(text, DialogueSide.Left,
                new Vector2(Math.Min(node.VfxSpawnPosition.X + 196, room.GetGlobalRect().End.X - 232),
                    node.Visuals.TalkPosition?.GlobalPosition.Y ?? node.VfxSpawnPosition.Y - 260), seconds, color)
            : NSpeechBubbleVfx.Create(text, speaker, seconds, color);
        if (bubble != null) parent.AddChild(bubble);
        return bubble;
    }

    internal static void Meet(Ppy boss)
    {
        if (Speaker(boss) is { } pippi) boss.Banter.Meet(pippi);
    }

    internal static async Task Farewell(Ppy boss, (Creature? Speaker, string Ending) ending)
    {
        if (ending.Speaker is not { } pippi || boss.Creature.GetCreatureNode() is not { } node) return;
        var tree = node.GetTree();
        string[] lines = ending.Ending switch
        {
            "DEFAULT" => ["DEFEAT", "REPLY"],
            "WYSI" => ["WYSI.0", "WYSI.1", "WYSI.2", "WYSI.3"],
            "WHITE" => ["WHITE.0", "WHITE.1", "WHITE.2"],
            var key => [key + ".0", key + ".1"]
        };
        for (int i = 0; i < lines.Length; i++)
        {
            if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree()) return;
            Say(i % 2 == 0 ? boss.Creature : pippi, lines[i], i == lines.Length - 1 ? 2.8 : 2.05);
            double gap = i == lines.Length - 1 ? .85 : ending.Ending == "WYSI" && i < 2 ? .85 : 1.12;
            await tree.ToSignal(tree.CreateTimer(gap), SceneTreeTimer.SignalName.Timeout);
        }
    }
}

public sealed class PpyBeforeFourthAct : PpyTransition;
public sealed class PpyAfterFourthAct : PpyTransition;
