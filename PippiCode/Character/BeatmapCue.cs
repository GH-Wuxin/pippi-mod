using BaseLib.Extensions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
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
    private LightBeatmapPlayerStrip? _playerStrip;
    private bool _pippiListener;
    // Null identifies our own soundtrack; empty is an unnamed remote player.
    private string? _allyName;
    private bool _locked;
    // Retain one prior stream for back-and-forth switches.
    private string? _lastPath;
    private AudioStream? _lastTrack;

    public override void _EnterTree()
    {
        Bus = _pippiListener ? BeatmapSfxBus.GetChartBus() : BeatmapSfxBus.GetOrCreate();
        SetCueVolume(PippiAudioSettings.BeatmapVolume);
        PippiAudioSettings.BeatmapVolumeChanged += SetCueVolume;
        if (_pippiListener) PippiAudioSettings.BeatmapListeningChanged += OnListeningChanged;
        CombatManager.Instance.CombatEnded += OnCombatEnded;
        Finished += OnFinished;
    }

    public override void _ExitTree()
    {
        CombatManager.Instance.CombatEnded -= OnCombatEnded;
        PippiAudioSettings.BeatmapVolumeChanged -= SetCueVolume;
        if (_pippiListener) PippiAudioSettings.BeatmapListeningChanged -= OnListeningChanged;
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
            // Presentation follows the listener, not the owner of the chart.
            // Keep the original panel and audio bus on a non-Pippi teammate's client.
            bool pippiListener = LocalContext.GetMe(combat)?.Character is Pippi;
            var cue = GetCue(room, pippiListener);
            string path = $"{MainFile.ResPath}/audio/beatmaps/{play.Card.Id.Entry.RemovePrefix().ToLowerInvariant()}.ogg";
            string title = play.Card.CanonicalInstance.Title;
            if (cue._pippiListener) cue.PlayPlayerTrack(combat, path, title, play.Player);
            else cue.PlayTrack(combat, path, title, LocalContext.IsMe(play.Player));
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[Pippi] Could not present music for {play.Card.Id.Entry}: {ex.Message}");
        }
    }

    private static BeatmapCue GetCue(NCombatRoom room, bool pippiListener)
    {
        if (room.GetNodeOrNull<BeatmapCue>(CueName) is { } existing) return existing;
        var cue = new BeatmapCue { Name = CueName, _pippiListener = pippiListener };
        room.AddChild(cue);
        return cue;
    }

    // Called after the one authoritative model increment. Do not recompute
    // song-change rules for the UI or let presentation affect a combat hook.
    internal static void ShowChangeCount(Player owner, ICombatState combat, int count) =>
        PresentPlayerHud(owner, combat, count);

    private static void PresentPlayerHud(Player owner, ICombatState combat, int? count = null)
    {
        if (owner.Character is not Pippi || !LocalContext.IsMe(owner) ||
            NCombatRoom.Instance is not { } room || !room.IsInsideTree()) return;
        try
        {
            var cue = GetCue(room, pippiListener: true);
            cue.SetCombat(combat);
            cue.EnsurePlayerStrip(combat);
            if (count is { } changes) cue._playerStrip!.ShowChanges(changes);
            cue.RefreshPlayerStrip();
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[Pippi] Could not present Pippi player HUD: {ex.Message}");
        }
    }

    private void SetCombat(ICombatState combat)
    {
        if (_combat == combat) return;
        ClearCombat();
        _combat = combat;
    }

    private void EnsurePlayerStrip(ICombatState combat)
    {
        if (IsInstanceValid(_playerStrip)) return;
        _playerStrip = new LightBeatmapPlayerStrip { Name = "PippiNowPlaying" };
        _playerStrip.Attach(this, PlayerAction);
        GetParent().AddChild(_playerStrip);
        if (LocalContext.GetMe(combat) is { PlayerCombatState: not null } owner)
            _playerStrip.ShowChanges(ChartRules.For(owner).Changes, animate: false);
    }

    private void PlayPlayerTrack(ICombatState combat, string path, string title, Player source)
    {
        SetCombat(combat);
        EnsurePlayerStrip(combat);
        bool local = LocalContext.IsMe(source);
        if (local)
        {
            _chartPath = path;
            _chartTitle = title;
        }

        // Lock wins over both the chart owner and this listener's preference.
        if (!_locked && (local || AllowAllyAudio) && StartAudio(path, title))
            _allyName = local ? null : GetAllyName(source);
        RefreshPlayerStrip();
    }

    private bool AllowAllyAudio => PippiAudioSettings.BeatmapListening switch
    {
        BeatmapListeningMode.Everyone => true,
        BeatmapListeningMode.PreferOwn => _chartPath == null,
        _ => false
    };

    private void OnListeningChanged()
    {
        if (_combat == null || _locked || _allyName == null || AllowAllyAudio) return;
        FollowOwnOrClearAudio();
        RefreshPlayerStrip();
    }

    private void FollowOwnOrClearAudio()
    {
        if (_chartPath != null && StartAudio(_chartPath, _chartTitle))
        {
            _allyName = null;
            return;
        }
        Stop();
        Stream = null;
        _trackPath = null;
        _trackTitle = "";
        _allyName = null;
    }

    private static string GetAllyName(Player source)
    {
        try
        {
            return PlatformUtil.GetPlayerName(RunManager.Instance.NetService.Platform, source.NetId)?.Trim() ?? "";
        }
        catch
        {
            // Standalone and disconnected peers may not have a platform name.
            return "";
        }
    }

    private bool StartAudio(string path, string title)
    {
        if (_trackPath == path && Stream != null)
        {
            if (!Playing) Play();
            return true;
        }
        var track = path == _lastPath ? _lastTrack as AudioStreamOggVorbis :
            ResourceLoader.Exists(path) ? GD.Load<AudioStreamOggVorbis>(path) : null;
        if (track == null) return false;

        _lastPath = _trackPath;
        _lastTrack = Stream;
        Stop();
        // Keep locked looping local to this cue; never edit the imported resource.
        if (track.Loop)
        {
            track = (AudioStreamOggVorbis)track.Duplicate();
            track.Loop = false;
        }
        Stream = track;
        _trackPath = path;
        _trackTitle = title;
        Play();
        return true;
    }

    private void RefreshPlayerStrip()
    {
        if (IsInstanceValid(_playerStrip))
            _playerStrip!.ShowChart(_chartTitle, _trackTitle, _allyName,
                (_chartPath != null && _trackPath == _chartPath) || (_chartPath == null && _allyName != null), _locked, _trackPath != null);
    }

    private void PlayerAction()
    {
        if (_trackPath == null || _combat == null || Stream == null) return;
        if (!Playing && !_locked)
        {
            // The ended cue owns its stream. Replaying it is not playing a card.
            Play();
        }
        else
        {
            _locked = !_locked;
            // Unpinning always goes back to the current own chart (without
            // restarting if it is already audible). A later play can interrupt.
            if (!_locked && (_chartPath != null || (_allyName != null && !AllowAllyAudio)))
                FollowOwnOrClearAudio();
        }
        RefreshPlayerStrip();
    }

    // Non-Pippi listeners only get the passive teammate panel.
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
        if (_pippiListener) RefreshPlayerStrip();
        else ClearPlayback();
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
        _allyName = null;
        _locked = false;
        if (IsInstanceValid(_strip))
        {
            _strip!.Hide();
            _strip.QueueFree();
        }
        _strip = null;
        if (IsInstanceValid(_playerStrip))
        {
            _playerStrip!.Hide();
            _playerStrip.QueueFree();
        }
        _playerStrip = null;
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterPlayerTurnStart))]
    private static class ShowAtTurnStart
    {
        private static void Postfix(ICombatState combatState, Player player)
        {
            PresentPlayerHud(player, combatState);
        }
    }

    // Victory can wait on card choices before CombatEnded is raised.
    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
    private static class StopBeforeRewards
    {
        private static void Prefix(CombatRoom room) =>
            NCombatRoom.Instance?.GetNodeOrNull<BeatmapCue>(CueName)?.OnCombatEnded(room);
    }
}
