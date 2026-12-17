using BaseLib.Extensions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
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
    private string _trackTitle = "";
    private string? _chartPath;
    private string _chartTitle = "";
    private BeatmapPlayerStrip? _strip;
    private bool _locked;
    // Retain one prior stream for back-and-forth switches.
    private string? _lastPath;
    private AudioStream? _lastTrack;

    public override void _EnterTree()
    {
        Bus = BeatmapSfxBus.GetOrCreate();
        SetCueVolume(PippiAudioSettings.BeatmapVolume);
        PippiAudioSettings.BeatmapVolumeChanged += SetCueVolume;
        CombatManager.Instance.CombatEnded += OnCombatEnded;
        Finished += OnFinished;
    }

    public override void _ExitTree()
    {
        CombatManager.Instance.CombatEnded -= OnCombatEnded;
        PippiAudioSettings.BeatmapVolumeChanged -= SetCueVolume;
        Finished -= OnFinished;
        ClearCombat();
    }

    private void SetCueVolume(int percent) => VolumeLinear = percent / 100f;

    internal static void Trigger(CardPlay play)
    {
        if (!CombatManager.Instance.IsInProgress || play.Player.Creature.CombatState is not { } combat ||
            NCombatRoom.Instance is not { } room || !room.IsInsideTree())
            return;

        if (play.IsFirstInSeries && play.Card is not Cards.SetlistCard && !PippiSkillDisplay.Supports(play) && !PippiPowerDisplay.Supports(play) &&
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

        // Leave both playback and the player's chart label on true DJ MAG.
        if (play.Player.PlayerCombatState != null && ChartRules.For(play.Player).IsDjGuest(play.Card)) return;

        // This machine's audio is presentation only. Even an unavailable stream or HUD
        // must not abort BeatmapCard.OnPlay before it reaches the player's ChartRules.
        try
        {
            var cue = room.GetNodeOrNull<BeatmapCue>(CueName);
            if (cue is null)
            {
                cue = new BeatmapCue { Name = CueName };
                room.AddChild(cue);
            }
            string path = $"{MainFile.ResPath}/audio/beatmaps/{play.Card.Id.Entry.RemovePrefix().ToLowerInvariant()}.ogg";
            cue.PlayTrack(combat, path, play.Card.CanonicalInstance.Title, LocalContext.IsMe(play.Player));
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[Pippi] Could not present music for {play.Card.Id.Entry}: {ex.Message}");
        }
    }

    private void PlayTrack(ICombatState combat, string path, string title, bool local)
    {
        if (_combat != combat)
        {
            ClearCombat();
            _combat = combat;
        }

        // Record the player's chart before applying the audio lock or loading audio.
        // An ally's chart or a missing stream cannot overwrite that player's selection.
        if (local)
        {
            _chartPath = path;
            _chartTitle = title;
        }
        if (_locked || (_trackPath == path && Playing))
        {
            RefreshStrip();
            return;
        }
        var track = path == _lastPath ? _lastTrack as AudioStreamOggVorbis :
            ResourceLoader.Exists(path) ? GD.Load<AudioStreamOggVorbis>(path) : null;
        if (track == null)
        {
            // A missing stream leaves the audio alone, not the current chart.
            RefreshStrip();
            return;
        }

        _lastPath = _trackPath;
        _lastTrack = Stream;
        Stop();
        // The imported resource may be cached elsewhere. Never write the lock into it.
        if (track.Loop)
        {
            track = (AudioStreamOggVorbis)track.Duplicate();
            track.Loop = false;
        }
        Stream = track;
        _trackPath = path;
        _trackTitle = title;
        Play();
        if (!Playing)
        {
            ClearPlayback();
            return;
        }
        if (!IsInstanceValid(_strip))
        {
            _strip = new BeatmapPlayerStrip { Name = "PippiNowPlaying" };
            _strip.Attach(this, ToggleLock);
            GetParent().AddChild(_strip);
        }
        RefreshStrip();
    }

    private void RefreshStrip()
    {
        if (IsInstanceValid(_strip))
            _strip!.ShowChart(_chartTitle, _trackTitle, _chartPath != null && _trackPath == _chartPath, _locked);
    }

    private void ToggleLock()
    {
        if (_trackPath == null || _combat == null) return;
        _locked = !_locked;
        RefreshStrip();
    }

    private void OnFinished()
    {
        if (Playing) return;
        if (_locked && _trackPath != null && _combat != null && CombatManager.Instance.IsInProgress)
        {
            Play();
            return;
        }
        ClearPlayback();
    }

    private void OnCombatEnded(CombatRoom room)
    {
        if (_combat == room.CombatState) ClearCombat();
    }

    private void ClearCombat()
    {
        ClearPlayback();
        _combat = null;
        _chartPath = null;
        _chartTitle = "";
    }

    private void ClearPlayback()
    {
        Stop();
        Stream = null;
        _trackPath = null;
        _lastPath = null;
        _lastTrack = null;
        _trackTitle = "";
        _locked = false;
        if (IsInstanceValid(_strip))
        {
            _strip!.Hide();
            _strip.QueueFree();
        }
        _strip = null;
    }

    // Victory can wait on card choices before CombatEnded is raised.
    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
    private static class StopBeforeRewards
    {
        private static void Prefix(CombatRoom room) =>
            NCombatRoom.Instance?.GetNodeOrNull<BeatmapCue>(CueName)?.OnCombatEnded(room);
    }
}
