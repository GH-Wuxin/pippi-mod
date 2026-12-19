extends RefCounted

enum Style {
	DEFEND = 1, HAND_SPEED, WARMUP, SPEED_CHANGE, REPLAY, MISS, STACK, BOX_SELECT, PEN_DEFENSE, FLOW,
	BONUS_PP, LOW_AR, BREAK_SECTION, DELETE_BEATMAP, BOOKMARK, DOUBLETAP, EZ_POWER, SONG_SELECT,
	COLLECTION, SALVAGE, SKIP_INTRO, CAMP_OVERTIME, HIT_300, CYCLE_HIT, SAVE_ME, DOUBLE_TIME,
	RELAX, AUTO, FURIOSO, COMMUNITY, CINEMA, NO_FAIL, SCORE_V2, DISCO, MY_LOVE, SIDETRACKED,
	TSUKINAMI, UNFORGIVING,
}
enum Cue { GUARD = 1, TEMPO, DRAW, SELECT, EXHAUST, QUEUE, EFFECT, HEAL, PAY, RESCUE, ENERGY }

# Duration, free hands, choice hold, then keys (cel atlas, cel time, whole-body x/y, tilt).
# The authored silhouette and the barrel stay rigid throughout.
const PROFILES := {
	Style.DEFEND: [0.60, false, false, [
		[&"guard", 6, 0, 0, -1], [&"guard", 15, 0, 0, -2.5], [&"guard", 22, 0, 0, -4.0],
		[&"guard", 30, 0, 0, -1.4], [&"guard", 39, 0, 0, 0.7], [&"guard", 50, 0, 0, 0]]],
	Style.HAND_SPEED: [0.58, true, false, [[&"key_left", 0, 8, 3, 6], [&"key_right", 0, 17, 3, 7], [&"key_left", 0, 16, 4, 5], [&"key_right", 0, 19, 4, 8], [&"palm_guard", 0, 8, 1, -2]]],
	Style.WARMUP: [0.68, true, false, [[&"gather", 0, -5, 2, -4], [&"open_hands", 0, 1, -1, -1], [&"reach", 0, 8, 0, 2], [&"key_left", 0, 7, 3, 2], [&"key_left", 0, 7, 3, 2], [&"open_hands", 0, 4, 0, 0]]],
	Style.SPEED_CHANGE: [0.67, true, false, [[&"point", 0, 1, 3, -2], [&"reach", 0, 12, 5, 3], [&"key_right", 0, 18, 6, 5], [&"key_right", 0, 18, 6, 5], [&"palm_guard", 0, 17, 3, 3], [&"brace_open", 0, 2, 1, 1]]],
	Style.REPLAY: [0.63, true, true, [[&"gather", 0, -10, 4, -3], [&"point", 0, 1, 3, 1], [&"key_left", 0, 5, 5, 2], [&"key_left", 0, 5, 4, 2], [&"offer", 0, 2, 2, -1]]],
	Style.MISS: [0.59, true, false, [[&"key_left", 0, 0, 0, 0], [&"startled", 0, 0, 0, -3], [&"startled", 0, 0, 0, -1], [&"open_hands", 0, 0, 0, 0]]],
	Style.STACK: [0.67, true, false, [[&"brace_open", 0, -7, 3, -2], [&"reach", 0, 1, 4, 2], [&"palm_guard", 0, 13, 6, 5], [&"offer", 0, 15, 5, 5], [&"open_hands", 0, 11, 3, 2]]],
	Style.BOX_SELECT: [0.63, true, true, [[&"key_left", 0, 0, 0, 0], [&"key_right", 0, 0, 0, 0], [&"key_right", 0, 0, 0, 0], [&"key_right", 0, 0, 0, 0]]],
	Style.PEN_DEFENSE: [0.66, false, false, [
		[&"block", 8, 0, 0, -1.8], [&"block", 14, 0, 0, -2], [&"block", 21, 0, 0, 2.6],
		[&"block", 34, 0, 0, 1], [&"block", 42, 0, 0, -1.5], [&"block", 50, 0, 0, 0]]],
	Style.FLOW: [0.69, false, false, [[&"cast", 10, -19, 2, -5], [&"cast", 24, -9, 2, 0], [&"cast", 42, 20, -6, 6], [&"cast", 58, 32, -4, 8], [&"cast", 66, 22, 0, 3], [&"offer", 0, 13, 0, 1]]],
	Style.BONUS_PP: [0.58, true, false, [[&"brace_open", 0, 1, 4, -3], [&"catch", 0, 6, -6, -6], [&"offer", 0, 20, -10, 3], [&"gather", 0, 7, 0, 0]]],
	Style.LOW_AR: [0.73, true, false, [[&"brace_open", 0, -16, 6, -4], [&"palm_guard", 0, -7, 4, -2], [&"palm_guard", 0, -7, 4, -2], [&"point", 0, 15, 3, 5], [&"offer", 0, 10, 0, 1]]],
	Style.BREAK_SECTION: [0.91, true, false, [[&"gather", 0, -2, 1, -2], [&"offer", 0, 0, 0, 0], [&"offer", 0, 1, -2, -1], [&"offer", 0, 0, 0, -1], [&"gather", 0, -1, 1, 0]]],
	Style.DELETE_BEATMAP: [0.67, false, true, [[&"cast", 12, -7, 0, -4], [&"cast", 37, 8, -4, 3], [&"cast", 30, 25, 2, 6], [&"cast", 23, 16, 3, 3], [&"cast", 15, 4, 1, 1]]],
	Style.BOOKMARK: [0.59, false, false, [[&"cast", 13, -2, -6, -4], [&"tap", 18, 46, 3, 8], [&"tap", 25, 36, 2, 6], [&"tap", 37, 18, 0, 2], [&"offer", 0, 11, 1, 1]]],
	Style.DOUBLETAP: [0.58, true, false, [[&"gather", 0, -3, 4, -2], [&"key_left", 0, 4, 5, 3], [&"offer", 0, 3, 3, 1], [&"key_right", 0, 10, 2, 3], [&"palm_guard", 0, 6, 2, 2]]],
	Style.EZ_POWER: [0.58, true, true, [[&"brace_open", 0, -7, 2, -2], [&"palm_guard", 0, -1, 1, -1], [&"palm_guard", 0, 1, 1, -1], [&"offer", 0, 1, 2, 0]]],
	Style.SONG_SELECT: [0.62, true, true, [[&"gather", 0, -9, 3, -3], [&"offer", 0, 3, 2, 0], [&"offer", 0, 5, 2, 1], [&"reach", 0, 14, 2, 3], [&"offer", 0, 11, 2, 1]]],
	Style.COLLECTION: [0.68, true, true, [[&"offer", 0, -3, 1, -4], [&"gather", 0, 4, 4, 0], [&"gather", 0, 5, 4, 0], [&"catch", 0, 7, 3, 2], [&"gather", 0, 3, 2, 0]]],
	Style.SALVAGE: [0.78, true, false, [[&"brace_open", 0, 3, 3, 4], [&"bend_knees", 0, 0, 4, 1], [&"reach_down", 0, -5, 6, -2], [&"reach_down", 0, -6, 6, -2], [&"bend_knees", 0, -9, 4, 0], [&"palm_guard", 0, -4, 0, 2]]],
	Style.SKIP_INTRO: [0.51, true, true, [[&"reach", 0, -6, 1, -3], [&"release", 0, 6, -2, 3], [&"release", 0, 9, -2, 4], [&"catch", 0, 4, 1, 1]]],
	Style.CAMP_OVERTIME: [0.92, true, false, [[&"gather", 0, -3, 3, -2], [&"bend_knees", 0, -4, 4, 0], [&"reach_down", 0, -6, 6, 1], [&"reach_down", 0, -6, 6, 1], [&"bend_knees", 0, -7, 6, 0], [&"seat", 0, -7, 8, 0], [&"seat", 0, -7, 8, 0]]],
	Style.HIT_300: [0.62, false, false, [[&"block", 8, 0, 4, -3], [&"hop", 9, 4, -3, -2], [&"hop", 15, 17, -31, 2], [&"hop", 20, 30, -11, 6], [&"block", 34, 25, 4, 1], [&"block", 61, 12, 2, -1]]],
	Style.CYCLE_HIT: [0.69, true, false, [[&"fist", 0, -12, 3, -4], [&"brace_open", 0, -17, 5, -5], [&"reach", 0, 15, 1, 7], [&"point", 0, 35, -2, 8], [&"reach", 0, 25, 1, 3], [&"offer", 0, 12, 2, 0]]],
	Style.SAVE_ME: [0.72, true, false, [[&"brace_open", 0, -6, 1, -2], [&"bend_knees", 0, -5, 5, -2], [&"huddle", 0, -5, 8, 1], [&"huddle", 0, -6, 8, 0], [&"bend_knees", 0, -4, 6, -1], [&"gather", 0, -1, 4, -2]]],
	Style.DOUBLE_TIME: [0.64, true, false, [[&"brace_open", 0, -3, 3, -4], [&"pedal", 0, -4, 6, -2], [&"pedal", 0, 10, 6, 5], [&"reach", 0, 35, -2, 8], [&"release", 0, 47, -4, 10], [&"gather", 0, 32, 4, 1]]],
	Style.RELAX: [0.69, true, false, [[&"gather", 0, -4, 3, -3], [&"offer", 0, 3, 2, -2], [&"offer", 0, 4, 2, -2], [&"open_hands", 0, 9, 2, 2], [&"gather", 0, 3, 1, -1]]],
	Style.AUTO: [0.77, true, false, [[&"point", 0, 5, 0, 3], [&"pedal", 0, 14, 4, 5], [&"pedal", 0, 18, 5, 7], [&"pedal", 0, 16, 5, 6], [&"offer", 0, -15, -2, -5], [&"offer", 0, -42, 1, -6]]],
	Style.FURIOSO: [0.72, true, true, [[&"cast", 13, -5, 5, -3], [&"arc", 6, -15, -4, -6], [&"arc", 11, -18, -5, -9], [&"arc", 20, 62, -12, 12], [&"cast", 49, 42, -7, 7], [&"catch", 0, 8, 0, 0]]],
	Style.COMMUNITY: [0.7, true, true, [[&"offer", 0, -19, 2, -5], [&"open_hands", 0, 4, -7, 2], [&"point", 0, 31, -3, 7], [&"offer", 0, 21, 1, 4]]],
	Style.CINEMA: [0.91, true, false, [[&"open_hands", 0, -16, 1, -6], [&"offer", 0, -1, 3, 2], [&"lower_hands", 0, -4, 4, 1], [&"bend_knees", 0, -9, 5, -1], [&"bend_knees", 0, -12, 6, 0], [&"seat", 0, -13, 10, -0.5], [&"seat", 0, -13, 10, -0.5]]],
	Style.NO_FAIL: [0.73, true, false, [[&"gather", 0, -4, 3, -2], [&"offer", 0, 3, -6, 2], [&"open_hands", 0, 5, -3, 1], [&"brace_open", 0, 2, 1, 0], [&"gather", 0, 0, 0, 0]]],
	Style.SCORE_V2: [0.62, true, false, [[&"gather", 0, 6, 5, 2], [&"offer", 0, 14, 0, 6], [&"point", 0, 29, -5, 8], [&"catch", 0, 3, 0, -3]]],
	Style.DISCO: [0.78, true, false, [[&"brace_open", 0, -12, 3, -4], [&"open_hands", 0, -11, 3, -5], [&"pedal", 0, 11, 5, 2], [&"open_hands", 0, 19, 3, 6], [&"offer", 0, 9, 2, 2], [&"brace_open", 0, 4, 1, 0]]],
	Style.MY_LOVE: [0.7, true, false, [[&"gather", 0, -7, 4, -4], [&"gather", 0, 0, 3, -1], [&"open_hands", 0, 11, -9, 4], [&"offer", 0, 11, -4, 3], [&"gather", 0, 0, 1, 0]]],
	Style.SIDETRACKED: [0.74, false, false, [[&"brace_open", 0, -24, 5, -9], [&"block", 8, -32, 5, -10], [&"block", 19, -39, 5, -12], [&"block", 35, -9, -8, 0], [&"block", 24, 38, 0, 12], [&"block", 49, 33, 0, 8], [&"palm_guard", 0, 24, 0, 5]]],
	Style.TSUKINAMI: [0.92, true, false, [[&"offer", 0, 1, 4, 1], [&"lower_hands", 0, 5, 6, 2], [&"bend_knees", 0, 7, 7, 4], [&"reach_down", 0, 12, 10, 5], [&"reach_down", 0, 20, 13, 6], [&"bend_knees", 0, 18, 8, 4], [&"gather", 0, 11, 6, 3]]],
	Style.UNFORGIVING: [0.84, true, false, [[&"reach", 0, -5, 2, -2], [&"palm_guard", 0, -14, 4, -2], [&"bend_knees", 0, -17, 5, -3], [&"huddle", 0, -23, 7, -4], [&"bend_knees", 0, -21, 7, -2], [&"brace_open", 0, -14, 4, -1]]],
}
const NEUTRAL := [&"idle", 0.0, 0.0, 0.0, 0.0]
const AUTO_RETURN := [[&"pedal", 0, -29, 4, -7], [&"gather", 0, -13, 4, 5], [&"offer", 0, 2, 0, 1]]
const SETTLE := 0.26
var kind := 0
var clip: StringName = &"idle"
var frame := 0.0
var shift := Vector2.ZERO
var lean := 0.0
var carry_pen := true
var transition: Array = []
var _time := 0.0
var _settle_at := -1.0
var _duration := 0.0
var _last_beat := -1.0
var _held := false
var _keys: Array = []

static func skill_duration(style: int) -> float:
	return float(PROFILES[style][0]) * 1.08 + 0.055

static func cue_start(style: int, cue: int) -> float:
	var duration := skill_duration(style)
	match cue:
		Cue.GUARD:
			return clampf(duration * (0.39 if style in [Style.DEFEND, Style.PEN_DEFENSE] else 0.28), 0.14, 0.25)
		Cue.TEMPO:
			return clampf(duration * 0.28, 0.13, 0.22)
		Cue.SELECT, Cue.EXHAUST, Cue.EFFECT:
			return clampf(duration * 0.34, 0.16, 0.25)
	return minf(duration * 0.26, 0.21)

func start(style: int, auto_return := false) -> void:
	start_profile(style, PROFILES[style], auto_return)

func start_profile(style: int, profile: Array, auto_return := false) -> void:
	kind = style
	_time = 0.0
	_last_beat = -1.0
	_duration = 0.38 if auto_return else float(profile[0])
	carry_pen = not bool(profile[1])
	_held = bool(profile[2])
	_keys = AUTO_RETURN if auto_return else profile[3]
	_settle_at = _duration if auto_return else -1.0
	advance(0.0)

func beat(cue: int) -> void:
	if cue in [Cue.GUARD, Cue.SELECT, Cue.EXHAUST, Cue.HEAL, Cue.RESCUE]:
		_last_beat = _time

func finish() -> void:
	_settle_at = maxf(_time, _duration)

func advance(delta: float) -> bool:
	_time += delta
	if _settle_at >= 0.0 and _time >= _settle_at + SETTLE:
		return false
	var progress := clampf(_time / _duration, 0.0, 1.0) * (_keys.size() + 0.25)
	var at := mini(floori(progress), _keys.size() - 1)
	var fraction := clampf(progress - at, 0.0, 1.0)
	var before: Array = NEUTRAL if at == 0 else _keys[at - 1]
	var after: Array = _keys[at]
	var mix := smoothstep(0.0, 1.0, fraction)
	var back := 0.0 if _settle_at < 0.0 else smoothstep(_settle_at, _settle_at + SETTLE, _time)
	var recovery: float = {&"block": 65.0, &"cast": 77.0, &"power": 95.0, &"tap": 57.0,
		&"arc": 57.0, &"hop": 57.0, &"hurt": 51.0}.get(after[0], 0.0)
	transition = []
	if before[0] == after[0]:
		clip = after[0]
		frame = lerpf(float(before[1]), float(after[1]), mix)
	else:
		var includes_seat: bool = before[0] == &"seat" or after[0] == &"seat"
		var handoff := smoothstep(0.0, 0.72, fraction)
		var next := fraction > 0.20 if includes_seat else handoff >= 0.5
		var current: Array = after if next else before
		clip = current[0]
		frame = float(current[1])
		if not includes_seat and handoff > 0.0 and handoff < 1.0:
			var adjacent: Array = before if next else after
			transition = [adjacent[0], adjacent[1], 1.0 - handoff if next else handoff]
	if clip != &"seat":
		frame = lerpf(frame, recovery, back)
	elif back > 0.58:
		clip = &"block"
		frame = lerpf(53.0, 66.0, (back - 0.58) / 0.42)
	if back > 0.67 and clip != &"idle":
		var neutral := smoothstep(0.67, 1.0, back)
		if neutral < 0.5:
			transition = [&"idle", 0.0, neutral]
		else:
			transition = [clip, frame, 1.0 - neutral]
			clip = &"idle"
			frame = 0.0
	shift = Vector2(lerpf(float(before[2]), float(after[2]), mix), lerpf(float(before[3]), float(after[3]), mix))
	lean = lerpf(float(before[4]), float(after[4]), mix)
	if _held and _time > _duration and _settle_at < 0.0:
		shift.y += sin((_time - _duration) * 5.0) * 2.3
	if _last_beat >= 0.0:
		var flick := 1.0 - smoothstep(0.0, 0.15, _time - _last_beat)
		shift += Vector2(-2, -3) * flick
		lean -= 2.0 * flick
	shift *= 1.0 - back
	lean *= 1.0 - back
	return true
