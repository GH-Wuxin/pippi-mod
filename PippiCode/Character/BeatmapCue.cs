using BaseLib.Extensions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using Pippi.PippiCode.Settings;

namespace Pippi.PippiCode.Character;

internal sealed partial class BeatmapCue : AudioStreamPlayer
{
    private const string CueName = "PippiBeatmapSfx";
    private static readonly Vector2[] RingPoints = Enumerable.Range(0, 49)
        .Select(i => Vector2.FromAngle(Mathf.Tau * i / 48) * 38f).ToArray();
    private ICombatState? _combat;
    private string? _trackPath;

    public override void _EnterTree()
    {
        Bus = BeatmapSfxBus.GetOrCreate();
        SetCueVolume(PippiAudioSettings.BeatmapVolume);
        PippiAudioSettings.BeatmapVolumeChanged += SetCueVolume;
        CombatManager.Instance.CombatEnded += OnCombatEnded;
        Finished += ClearTrack;
    }

    public override void _ExitTree()
    {
        CombatManager.Instance.CombatEnded -= OnCombatEnded;
        PippiAudioSettings.BeatmapVolumeChanged -= SetCueVolume;
        Finished -= ClearTrack;
        ClearTrack();
    }

    private void SetCueVolume(int percent) => VolumeLinear = percent / 100f;

    internal static void Trigger(CardPlay play)
    {
        if (!CombatManager.Instance.IsInProgress || play.Player.Creature.CombatState is not { } combat ||
            NCombatRoom.Instance is not { } room || !room.IsInsideTree())
            return;

        if (play.IsFirstInSeries && !PippiSkillDisplay.Supports(play) && !PippiPowerDisplay.Supports(play) &&
            !PippiCardMotion.HasPresentation(play) && room.GetCreatureNode(play.Player.Creature) is { } actor)
        {
            var ring = new Line2D { Points = RingPoints, Width = 4, Antialiased = true,
                DefaultColor = new Color("#ff83bb"), ZIndex = 4, Scale = Vector2.One * 1.4f };
            room.AddChild(ring);
            ring.GlobalPosition = actor.VfxSpawnPosition;
            var tween = ring.CreateTween();
            tween.TweenProperty(ring, "scale", Vector2.One * 0.55f, 0.32f);
            tween.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.32f);
            tween.TweenCallback(Callable.From(ring.QueueFree));
        }

        var cue = room.GetNodeOrNull<BeatmapCue>(CueName);
        if (cue is null)
        {
            cue = new BeatmapCue { Name = CueName };
            room.AddChild(cue);
        }
        string path = $"{MainFile.ResPath}/audio/beatmaps/{play.Card.Id.Entry.RemovePrefix().ToLowerInvariant()}.ogg";
        cue.PlayTrack(combat, path);
    }

    private void PlayTrack(ICombatState combat, string path)
    {
        if (_combat == combat && _trackPath == path) return;
        if (!ResourceLoader.Exists(path) || GD.Load<AudioStreamOggVorbis>(path) is not { } track) return;

        Stop();
        track.Loop = false;
        Stream = track;
        _combat = combat;
        _trackPath = path;
        Play();
    }

    private void OnCombatEnded(CombatRoom room)
    {
        if (_combat == room.CombatState) ClearTrack();
    }

    private void ClearTrack()
    {
        Stop();
        Stream = null;
        _trackPath = null;
        _combat = null;
    }

    // Victory can wait on card choices before CombatEnded is raised.
    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
    private static class StopBeforeRewards
    {
        private static void Prefix(CombatRoom room) =>
            NCombatRoom.Instance?.GetNodeOrNull<BeatmapCue>(CueName)?.OnCombatEnded(room);
    }
}
