extends RefCounted

enum Style {
	DEFEND = 1, HAND_SPEED, WARMUP, SPEED_CHANGE, REPLAY, MISS, STACK, BOX_SELECT, PEN_DEFENSE, FLOW,
	BONUS_PP, LOW_AR, BREAK_SECTION, DELETE_BEATMAP, BOOKMARK, DOUBLETAP, EZ_POWER, SONG_SELECT,
	COLLECTION, SALVAGE, SKIP_INTRO, CAMP_OVERTIME, HIT_300, CYCLE_HIT, SAVE_ME, DOUBLE_TIME,
	RELAX, AUTO, FURIOSO, COMMUNITY, CINEMA, NO_FAIL, SCORE_V2, DISCO, MY_LOVE, SIDETRACKED,
	TSUKINAMI, UNFORGIVING,
}
enum Cue { GUARD = 1, TEMPO, DRAW, SELECT, EXHAUST, QUEUE, EFFECT, HEAL, PAY, RESCUE }

# Duration, free hands, choice hold, then keys (cel atlas, cel time, whole-body x/y, tilt).
# The authored silhouette and the barrel stay rigid throughout.
const PROFILES := {
	Style.DEFEND: [0.44, false, false, [[&"block", 13, 3, 0, 2], [&"block", 25, -15, 3, -5], [&"block", 39, -10, 0, -2]]],
	Style.HAND_SPEED: [0.54, true, false, [[&"power", 10, 11, 4, 6], [&"power", 18, 24, 7, 9], [&"power", 10, 18, 4, 4], [&"power", 23, 27, 2, 7], [&"power", 18, 12, 0, 2]]],
	Style.WARMUP: [0.65, true, false, [[&"power", 10, -14, 0, -9], [&"power", 18, 12, 4, 7], [&"power", 25, 30, -14, 9], [&"power", 15, 8, 3, 2]]],
	Style.SPEED_CHANGE: [0.62, false, false, [[&"cast", 13, -16, 3, -5], [&"cast", 24, -10, 3, -3], [&"cast", 26, -7, 3, -2], [&"cast", 36, 20, -5, 7], [&"cast", 52, 53, -8, 8]]],
	Style.REPLAY: [0.55, false, false, [[&"cast", 48, 20, 0, 6], [&"cast", 40, -4, 2, 2], [&"cast", 24, -23, 7, -5], [&"cast", 15, -32, 4, -6]]],
	Style.MISS: [0.52, false, false, [[&"hurt", 6, -18, -2, -7], [&"hurt", 11, -33, 5, -12], [&"hurt", 24, -24, 0, -6], [&"idle", 84, -8, 0, 2]]],
	Style.STACK: [0.55, false, false, [[&"block", 8, 7, -3, 1], [&"block", 13, 10, 6, 5], [&"block", 19, 5, 9, 1], [&"block", 24, 0, 3, -3], [&"block", 33, 0, 0, 0]]],
	Style.BOX_SELECT: [0.57, false, true, [[&"cast", 17, -6, -1, 3], [&"cast", 27, 18, -9, -1], [&"cast", 40, 36, 9, 10], [&"cast", 53, 31, 6, 5]]],
	Style.PEN_DEFENSE: [0.60, false, false, [[&"block", 8, 11, -9, 2], [&"block", 19, 25, 1, 1], [&"block", 27, 17, 5, -7], [&"block", 40, 10, 0, -1]]],
	Style.FLOW: [0.62, false, false, [[&"cast", 14, -25, 2, -4], [&"cast", 27, -8, -3, 3], [&"cast", 40, 34, -18, 8], [&"cast", 56, 65, -6, 10], [&"cast", 63, 35, 0, 5]]],
	Style.BONUS_PP: [0.54, true, false, [[&"power", 14, 13, 3, 7], [&"power", 24, 21, 0, 3], [&"power", 37, 4, -12, -3], [&"power", 21, 0, 0, 1]]],
	Style.LOW_AR: [0.76, false, false, [[&"cast", 12, -18, 5, -7], [&"cast", 16, -14, 5, -4], [&"cast", 21, -4, 4, 1], [&"cast", 29, 6, 3, 2], [&"cast", 40, 18, 0, 4]]],
	Style.BREAK_SECTION: [0.77, true, false, [[&"block", 8, -6, 3, -6], [&"seat", 0, -13, 7, 0], [&"seat", 0, -13, 7, -1.7], [&"seat", 0, -13, 7, 0]]],
	Style.DELETE_BEATMAP: [0.61, false, true, [[&"cast", 14, 9, -2, 3], [&"cast", 27, 24, 1, 5], [&"block", 18, 34, 12, 10], [&"block", 31, 16, 10, 5]]],
	Style.BOOKMARK: [0.55, false, false, [[&"cast", 19, 12, -9, -1], [&"cast", 35, 44, 4, 6], [&"cast", 45, 28, 3, 2], [&"cast", 47, 15, 0, 1]]],
	Style.DOUBLETAP: [0.53, false, false, [[&"tap", 10, 7, -2, 4], [&"tap", 18, 28, 0, 8], [&"tap", 11, 12, -2, 2], [&"tap", 21, 44, -4, 9], [&"block", 35, 18, 0, 1]]],
	Style.EZ_POWER: [0.58, false, true, [[&"power", 8, -8, 0, -4], [&"power", 13, 3, 3, 2], [&"power", 24, 14, -9, 6], [&"power", 32, 17, -5, 3]]],
	Style.SONG_SELECT: [0.55, false, true, [[&"cast", 23, -16, 1, -3], [&"cast", 29, -2, 3, 1], [&"cast", 38, 18, -5, 4], [&"cast", 43, 24, -2, 5]]],
	Style.COLLECTION: [0.57, true, true, [[&"power", 9, -3, 0, -2], [&"power", 19, 18, 6, 3], [&"power", 26, 26, -7, 5], [&"power", 20, 10, 1, 1]]],
	Style.SALVAGE: [0.66, false, false, [[&"block", 9, 9, 7, 3], [&"block", 23, -4, 10, -6], [&"block", 32, -23, 4, -7], [&"block", 41, -13, -4, -4]]],
	Style.SKIP_INTRO: [0.50, false, true, [[&"cast", 15, -10, 0, -4], [&"cast", 28, 12, -4, 4], [&"cast", 51, 56, -9, 9], [&"cast", 60, 40, 0, 4]]],
	Style.CAMP_OVERTIME: [0.57, true, false, [[&"power", 8, -7, 1, -2], [&"power", 15, 10, 8, 7], [&"power", 21, 26, 5, 7], [&"power", 18, 8, 0, 2]]],
	Style.HIT_300: [0.62, false, false, [[&"hop", 8, 8, -2, 0], [&"hop", 15, 33, -16, 7], [&"hop", 20, 49, 0, 5], [&"hop", 31, 22, -6, 2]]],
	Style.CYCLE_HIT: [0.68, false, false, [[&"arc", 9, -17, -6, -9], [&"arc", 17, 20, -11, 8], [&"arc", 25, 31, -5, 5], [&"arc", 37, 11, 0, -3]]],
	Style.SAVE_ME: [0.54, true, false, [[&"power", 13, -8, 0, -5], [&"power", 19, 14, 3, 6], [&"power", 21, 5, -4, 3], [&"power", 16, -12, 0, -3]]],
	Style.DOUBLE_TIME: [0.62, false, false, [[&"cast", 17, 0, -5, 4], [&"tap", 19, 30, -8, 6], [&"tap", 10, 9, -2, -2], [&"tap", 19, 58, -8, 8], [&"cast", 63, 36, 0, 3]]],
	Style.RELAX: [0.66, true, false, [[&"power", 9, 2, 0, -2], [&"power", 16, -16, 4, -5], [&"power", 22, -14, -4, -2], [&"power", 14, -4, 0, 1]]],
	Style.AUTO: [0.70, true, false, [[&"hop", 12, 16, -5, 4], [&"hop", 19, 40, 6, 8], [&"power", 24, 0, -14, -6], [&"power", 38, -54, -25, -9], [&"power", 53, -71, -6, -7], [&"power", 60, -63, 3, -2]]],
	Style.FURIOSO: [0.69, false, true, [[&"cast", 13, 4, 5, 3], [&"cast", 25, 30, -8, -3], [&"arc", 14, 55, -14, 6], [&"arc", 22, 35, -9, 9], [&"cast", 52, 12, 0, -3]]],
	Style.COMMUNITY: [0.67, true, true, [[&"power", 10, -10, 0, -5], [&"power", 20, 4, -2, 3], [&"power", 31, 35, -9, 8], [&"power", 44, 28, -14, 4], [&"power", 53, 12, -7, 0]]],
	Style.CINEMA: [0.88, true, false, [[&"cast", 21, -14, 0, -3], [&"cast", 37, 20, 15, 10], [&"seat", 0, -10, 8, -1.5], [&"seat", 0, -10, 8, 0]]],
	Style.NO_FAIL: [0.67, false, false, [[&"hurt", 10, -27, 10, -12], [&"hurt", 20, -21, 9, -8], [&"power", 16, -5, -4, 2], [&"power", 29, 18, -22, 7], [&"power", 46, 8, -9, 3]]],
	Style.SCORE_V2: [0.60, true, false, [[&"power", 14, 12, -4, 4], [&"power", 22, 22, 3, 8], [&"power", 26, 13, -10, 2], [&"power", 29, 1, -9, -3]]],
	Style.DISCO: [0.75, true, false, [[&"power", 15, -22, 2, -8], [&"power", 24, -13, -13, -5], [&"power", 33, 21, -6, 9], [&"power", 48, 42, -12, 12], [&"power", 57, 26, -5, 5], [&"power", 67, 6, 3, -1]]],
	Style.MY_LOVE: [0.67, true, false, [[&"power", 14, -5, 5, -3], [&"power", 21, 0, 7, 0], [&"power", 32, 7, -19, 3], [&"power", 48, 9, -20, 1], [&"power", 59, 0, 0, -1]]],
	Style.SIDETRACKED: [0.68, false, false, [[&"block", 13, -21, 5, -9], [&"block", 22, -32, 4, -10], [&"block", 35, -6, -7, 0], [&"block", 26, 29, 1, 9], [&"block", 42, 24, 0, 5]]],
	Style.TSUKINAMI: [0.79, false, false, [[&"block", 12, 2, 5, 2], [&"block", 22, 13, 14, 12], [&"cast", 25, 21, 28, 15], [&"cast", 38, 31, 19, 12], [&"cast", 42, 14, 4, 5]]],
	Style.UNFORGIVING: [0.90, false, false, [[&"block", 12, 2, 2, -2], [&"block", 21, -23, 12, -10], [&"block", 29, -27, 15, -10], [&"block", 39, -20, 6, -6], [&"block", 47, -11, 0, -3]]],
}
const NEUTRAL := [&"idle", 0.0, 0.0, 0.0, 0.0]
const AUTO_RETURN := [[&"power", 18, -29, 4, -7], [&"power", 23, -11, 5, 6], [&"power", 17, 2, 0, 2]]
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
