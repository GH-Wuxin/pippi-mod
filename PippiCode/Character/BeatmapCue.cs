using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using Pippi.PippiCode.Cards;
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
    private Player? _listener;
    private BeatmapLibrary? _library;
    private bool _manual;
    private record Request(string Path, string Title, string? Ally, bool Manual);
    private Request? _pending;
    private readonly HashSet<string> _loading = [];

    internal int DeckSize => _listener?.Deck.Cards.Count ?? 0;
    internal string TrackTitle => _trackTitle;
    internal string? Track => _trackPath;
    internal bool Locked => _locked;
    internal static string SongPath(BeatmapCard card) =>
        $"{MainFile.ResPath}/audio/beatmaps/{card.Id.Entry.RemovePrefix().ToLowerInvariant()}.ogg";
    internal IEnumerable<BeatmapCard> Songs => _listener?.Deck.Cards.OfType<BeatmapCard>()
        .DistinctBy(card => card.Id).Where(card => BeatmapLibrary.HasTrack(SongPath(card)))
        .OrderBy(card => card.CanonicalInstance.Title, StringComparer.OrdinalIgnoreCase) ?? Enumerable.Empty<BeatmapCard>();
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
        _locked = false;
        ClearCombat();
        foreach (var path in _loading) ResourceLoader.LoadThreadedGet(path);
        _loading.Clear();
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
            var cue = GetCue(room, pippiListener, LocalContext.GetMe(combat));
            string path = SongPath((BeatmapCard)play.Card);
            string title = play.Card.CanonicalInstance.Title;
            if (cue._pippiListener) cue.PlayPlayerTrack(combat, path, title, play.Player);
            else cue.PlayTrack(combat, path, title, LocalContext.IsMe(play.Player));
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[Pippi] Could not present music for {play.Card.Id.Entry}: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(NGlobalUi), nameof(NGlobalUi.Initialize))]
    private static class StartPlayer
    {
        private static void Postfix(NGlobalUi __instance, RunState runState)
        {
            if (LocalContext.GetMe(runState) is not { Character: Pippi } me) return;
            try { GetCue(__instance, true, me).EnsurePlayerStrip(); }
            catch (Exception e) { GD.PushWarning($"[Pippi] Player unavailable: {e.Message}"); }
        }
    }

    private static BeatmapCue GetCue(Node room, bool pippiListener, Player? listener)
    {
        Node parent = pippiListener && NRun.Instance?.GlobalUi is { } ui ? ui : room;
        if (parent.GetNodeOrNull<BeatmapCue>(CueName) is { } existing) return existing;
        var cue = new BeatmapCue { Name = CueName, _pippiListener = pippiListener, _listener = listener };
        parent.AddChild(cue);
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
            var cue = GetCue(room, true, owner);
            cue.SetCombat(combat);
            cue.EnsurePlayerStrip();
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
        RefreshPlayerStrip();
    }

    private void EnsurePlayerStrip()
    {
        if (IsInstanceValid(_playerStrip)) return;
        _playerStrip = new LightBeatmapPlayerStrip { Name = "PippiNowPlaying" };
        _library = new BeatmapLibrary { Name = "PippiLibrary", Visible = false };
        _playerStrip.Attach(this, PlayerAction, () => _library.Toggle(this, _playerStrip));
        GetParent().AddChild(_playerStrip);
        GetParent().AddChild(_library);
        RefreshPlayerStrip();
        if (_listener is { PlayerCombatState: not null } owner && _combat != null)
            _playerStrip.ShowChanges(ChartRules.For(owner).Changes, animate: false);
    }

    private void PlayPlayerTrack(ICombatState combat, string path, string title, Player source)
    {
        SetCombat(combat);
        EnsurePlayerStrip();
        bool local = LocalContext.IsMe(source);
        if (local)
        {
            _chartPath = path;
            _chartTitle = title;
            // While pinned, warm only this listener's newest battle chart.
            if (_locked && path != _trackPath && path != _lastPath && !_loading.Contains(path) &&
                ResourceLoader.Exists(path) && ResourceLoader.LoadThreadedRequest(path,"AudioStreamOggVorbis") == Error.Ok)
            {
                _loading.Add(path);
                SetProcess(true);
            }
        }

        // Lock wins over both the chart owner and this listener's preference.
        if (!_locked && _pending?.Manual != true && (local || AllowAllyAudio)) RequestTrack(path, title, local ? null : GetAllyName(source));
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
        if (_combat == null || _locked || (_allyName == null && _pending?.Ally == null) || AllowAllyAudio) return;
        FollowOwnOrClearAudio();
        RefreshPlayerStrip();
    }

    private void FollowOwnOrClearAudio()
    {
        if (_chartPath != null) RequestTrack(_chartPath, _chartTitle, null);
        else ClearPlayback();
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

    internal void SelectSong(BeatmapCard card)
    {
        if (Songs.Contains(card)) RequestTrack(SongPath(card), card.CanonicalInstance.Title, null, true);
    }

    internal void PauseOrPlay()
    {
        if (Stream == null)
        {
            if (Songs.FirstOrDefault() is { } song) SelectSong(song);
            return;
        }
        if (!Playing) Play();
        else StreamPaused = !StreamPaused;
        RefreshPlayerStrip();
    }

    private void RequestTrack(string path, string title, string? ally, bool manual = false)
    {
        _pending = null;
        if (!ResourceLoader.Exists(path)) return;
        if (_trackPath == path && Stream != null)
        {
            if (manual) _manual = _locked = true;
            _allyName = ally;
            if (manual || !Playing) { StreamPaused = false; Play(); }
            RefreshPlayerStrip();
            return;
        }
        var request = new Request(path,title,ally,manual);
        if (path == _lastPath && _lastTrack is AudioStreamOggVorbis previous)
        {
            StartAudio(request, previous);
            return;
        }
        if (!_loading.Contains(path))
        {
            if (ResourceLoader.LoadThreadedRequest(path, "AudioStreamOggVorbis") != Error.Ok) return;
            _loading.Add(path);
        }
        _pending = request;
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        // Drain all loads in autoplay bursts. Only the latest eligible one may play.
        if (_loading.Count != 0)
        foreach (string path in _loading.ToArray())
        {
            if (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress) continue;
            _loading.Remove(path);
            var stream = ResourceLoader.LoadThreadedGet(path);
            if (_pending is not { } request || request.Path != path)
            {
                if (_locked && _chartPath == path && stream is AudioStreamOggVorbis cached)
                    (_lastPath, _lastTrack) = (path, cached);
                continue;
            }
            _pending = null;
            if (stream is AudioStreamOggVorbis track) StartAudio(request, track);
            else GD.PushWarning($"[Pippi] Unable to load {path}");
        }
        if (_loading.Count == 0) SetProcess(false);
    }

    private void StartAudio(Request request, AudioStreamOggVorbis track)
    {
        _lastPath = _trackPath;
        _lastTrack = Stream;
        if (Playing && !StreamPaused && Stream != null && VolumeLinear > .001f)
        {
            var tail = new AudioStreamPlayer { Stream = Stream, Bus = Bus, VolumeLinear = VolumeLinear };
            AddChild(tail);
            tail.Play(GetPlaybackPosition());
            var fade = tail.CreateTween();
            fade.TweenProperty(tail, "volume_linear", 0f, .18);
            fade.TweenCallback(Callable.From(tail.QueueFree));
        }
        Stop();
        StreamPaused = false;
        if (track.Loop)
        {
            track = (AudioStreamOggVorbis)track.Duplicate();
            track.Loop = false;
        }
        Stream = track;
        _trackPath = request.Path;
        _trackTitle = request.Title;
        _allyName = request.Ally;
        if (request.Manual) _locked = _manual = true;
        float offset = request.Manual ? 0f : BeatmapLibrary.Preview(request.Path);
        Play(offset < track.GetLength() ? offset : 0f);
        RefreshPlayerStrip();
    }

    private void RefreshPlayerStrip()
    {
        if (IsInstanceValid(_library) && _library!.Visible && _library.IsInsideTree())
            _library.UpdateControls();
        if (IsInstanceValid(_playerStrip))
            _playerStrip!.ShowChart(_chartTitle, _trackTitle, _allyName,
                _trackPath == _chartPath || _chartPath == null, _locked, _trackPath != null, _combat != null);
    }

    internal void PlayerAction()
    {
        if (_trackPath == null || Stream == null) return;
        if (!Playing && !_locked)
        {
            // The ended cue owns its stream. Replaying it is not playing a card.
            Play();
        }
        else
        {
            _locked = !_locked;
            if (_locked) _pending = null;
            bool manual = _manual;
            _manual = false;
            // Unpinning always goes back to the current own chart (without
            // restarting if it is already audible). A later play can interrupt.
            if (!_locked && (manual || _combat == null || _chartPath != null || (_allyName != null && !AllowAllyAudio)))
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
        Play(BeatmapLibrary.Preview(path));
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
        if (_locked && _trackPath != null && (_pippiListener || (_combat != null && CombatManager.Instance.IsInProgress)))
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
        if ((!_pippiListener || !_locked) && _pending?.Manual != true) ClearPlayback();
        _combat = null;
        _chartPath = null;
        _chartTitle = "";
        if (IsInstanceValid(_playerStrip) && _playerStrip!.IsInsideTree())
        {
            _playerStrip.ShowChanges(0, false);
            RefreshPlayerStrip();
        }
        if (IsInstanceValid(_library)) _library!.Hide();
    }

    private void ClearPlayback()
    {
        _pending = null;
        _manual = false;
        Stop();
        StreamPaused = false;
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
        private static void Prefix(CombatRoom room)
        {
            NRun.Instance?.GlobalUi?.GetNodeOrNull<BeatmapCue>(CueName)?.OnCombatEnded(room);
            NCombatRoom.Instance?.GetNodeOrNull<BeatmapCue>(CueName)?.OnCombatEnded(room);
        }
    }
}
