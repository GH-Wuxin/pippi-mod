extends Node

# The game owns the FMOD banks and their SFX mixer. Only the six short
# percussion accents ship with Pippi, on the same SFX bus as its other cues.
const ROOT := "event:/sfx/enemy/"
const PUSH := ROOT + "enemy_attacks/workbug_rock/workbug_rock_attack"
const CURL := ROOT + "enemy_attacks/giant_louse/giant_louse_curl"
const ROLL := ROOT + "enemy_attacks/slumbering_beetle/slumbering_beetle_roll"
const DIE := ROOT + "enemy_attacks/roaches/roaches_die"
const LIGHT_HIT := ROOT + "enemy_impact_dmg_value/enemy_impact_insect_dmg"
const HEAVY_HIT := ROOT + "enemy_impact_enemy_size/enemy_impact_insect"
const STOP_IMMEDIATE := 1
const TRIM_DB := -3.0
const ROLL_DB := -7.8
const TAPS := [
    preload("res://Pippi/audio/monsters/approach_bug/tap_1.wav"),
    preload("res://Pippi/audio/monsters/approach_bug/tap_2.wav"),
]
const LOCK := preload("res://Pippi/audio/monsters/approach_bug/lock.wav")
const JUDGE := preload("res://Pippi/audio/monsters/approach_bug/judge.wav")
const CRACK := preload("res://Pippi/audio/monsters/approach_bug/crack.wav")
const SETTLE := preload("res://Pippi/audio/monsters/approach_bug/settle.wav")

var bus := ""
var second := false
var server: Object
var windup: Object
var tap_index := 0
var last_attack := -10.0
var follow_up_db := 0.0
var push_pending := false
var fall_step := 0

func setup(index: int, audio_bus: String) -> void:
    bus = audio_bus
    second = index == 2
    tap_index = 1 if second else 0
    if Engine.has_singleton("FmodServer"):
        server = Engine.get_singleton("FmodServer")

func _accent(clip: AudioStream, db: float, pitch := 1.0) -> void:
    if bus.is_empty() or not is_inside_tree():
        return
    var player := AudioStreamPlayer.new()
    player.stream = clip
    player.bus = bus
    player.pitch_scale = pitch
    player.volume_db = db + TRIM_DB
    add_child(player)
    player.finished.connect(player.queue_free)
    player.play()

func _event(path: String, pitch: float, db: float, hold := false) -> void:
    # The standalone art preview has no game extension or banks.
    if bus.is_empty() or not is_instance_valid(server) or not server.check_event_path(path):
        return
    var event: Object = server.create_event_instance(path)
    if not is_instance_valid(event) or not event.is_valid():
        return
    event.set_pitch(pitch)
    event.set_volume(db_to_linear(db + TRIM_DB))
    if path == HEAVY_HIT:
        event.set_parameter_by_name("EnemyImpact_Intensity", 2.0)
    event.start()
    if hold:
        windup = event
    else:
        event.release()

func _finish_windup(interrupted: bool) -> void:
    push_pending = false
    if is_instance_valid(windup) and windup.is_valid():
        if interrupted:
            windup.stop(STOP_IMMEDIATE)
        windup.release()
    windup = null

func _exit_tree() -> void:
    _finish_windup(true)

func begin(kind: String, pace: float, clock: float) -> void:
    _finish_windup(true)
    match kind:
        "tap":
            # Soften closely spaced DT/NC repeats without querying or advancing combat RNG.
            follow_up_db = -1.4 if clock - last_attack < 1.5 else 0.0
            push_pending = true
            if pace > 1.0:
                _push(1.23)
        "close":
            _event(CURL, (1.21 if second else 1.16) * pace, -7.4, true)
        "perfect":
            _event(ROLL, (1.27 if second else 1.23) * pace, ROLL_DB, true)

func _push(speed: float) -> void:
    push_pending = false
    _event(PUSH, (1.12 if tap_index == 0 else 1.06) * speed, -5.2 + follow_up_db, true)

func contact(kind: String, clock: float) -> void:
    # Commit the short transient on the same callback as damage / Strength.
    # Each attack makes one sound even when it has multiple targets.
    if kind != "perfect":
        _finish_windup(false)
    match kind:
        "tap":
            last_attack = clock
            _event(LIGHT_HIT, 1.08 if tap_index == 0 else 1.13, -5.0 + follow_up_db)
            _accent(TAPS[tap_index], (-1.14 if tap_index == 0 else -2.52) + follow_up_db)
            tap_index = 1 - tap_index
        "close":
            _accent(LOCK, -2.7)
        "perfect":
            last_attack = clock
            _event(HEAVY_HIT, 0.93 if second else 0.96, -2.8)
            _accent(JUDGE, 2.3)

func fall() -> void:
    _finish_windup(true)
    fall_step = 0
    _event(DIE, 1.17 if second else 1.13, -6.3)

func advance(kind: String, age: float, since_contact: float) -> void:
    if push_pending and age >= 0.058:
        _push(1.0)
    if kind == "dead":
        # The last hit already has a native impact. Wait for the painted crack
        # and the second landing, even if a slow frame crosses both thresholds.
        if fall_step == 0 and age >= 0.29:
            fall_step = 1
            _accent(CRACK, -3.05, 1.035 if second else 1.0)
        if fall_step == 1 and age >= 0.455:
            fall_step = 2
            _accent(SETTLE, -8.5, 0.96 if second else 1.0)
    elif is_instance_valid(windup) and (since_contact >= 0.0 or kind == "idle"):
        # Stop just this beetle's roll. The full native event lasts well past the bounce.
        if kind != "perfect" or since_contact >= 0.075 or not windup.is_valid():
            _finish_windup(true)
        else:
            windup.set_volume(db_to_linear(ROLL_DB + TRIM_DB) * (1.0 - smoothstep(-0.013, 0.075, since_contact)))
