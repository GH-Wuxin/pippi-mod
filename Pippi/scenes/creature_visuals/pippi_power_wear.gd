extends Node2D

const Power := preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd").Power
const Skill := preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd").Style
const STYLES := [Power.BP_FIFTY, Power.SLASH_ALT,
	Power.BACKHAND_FLICK, Power.SUPPORTER, Power.AI_NO_SUKIMA, Power.AUTOPILOT, Power.MOD_FORM, Power.PP_REWORK,
	Power.SEE_YOU_NEXT_TIME, Power.VIBRO, Power.FREEDOM_DIVE, Power.BLUE_ZENITH, Power.HARUMACHI]
const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")

class Piece:
	var count: int
	var state: int
	var before: int
	var age := 1.0
	var opacity := 0.0
	var kick := 0.0
	var leaving := false

	func _init(amount: int, condition: int) -> void:
		count = amount
		state = condition
		before = amount

var _parts: Dictionary[int, Piece] = {}
var _skill_parts: Dictionary[int, Array] = {}
var _mounts := PackedVector2Array()
var _turn := 0.0
var _wrist_angle := 0.0
var _head_angle := 0.0
var _collar_visible := true
var _mod_choices := 0
var _tray_open := 0.0
var _clock := 0.0


func update_piece(kind: int, count: int, state: int, kick: float, delta: float) -> void:
	var piece: Piece = _parts.get(kind)
	if piece == null:
		if count < 0:
			return
		piece = Piece.new(count, state)
		_parts[kind] = piece
	if count < 0 and not piece.leaving and kind == Power.HARUMACHI:
		piece.before = piece.count
		piece.age = 0.0
	piece.leaving = count < 0
	piece.opacity = move_toward(piece.opacity, 0.0 if piece.leaving else 1.0, delta * (3.2 if piece.leaving else 7.2))
	if piece.leaving and piece.opacity <= 0.0 and kick <= 0.002 and (kind != Power.HARUMACHI or piece.age >= 0.75):
		_parts.erase(kind)
		return
	piece.age = minf(1.0, piece.age + delta)
	if count >= 0 and (piece.count != count or piece.state != state):
		piece.before = piece.count
		piece.count = count
		piece.state = state
		piece.age = 0.0
	piece.kick = kick


func set_skill_piece(kind: int, amount: int, react: bool) -> void:
	if not _skill_parts.has(kind) and amount <= 0:
		return
	var piece: Array = _skill_parts.get(kind, [0, 0.0, 0.0])
	piece[0] = amount
	if react:
		piece[2] = 1.0
	_skill_parts[kind] = piece


func advance_skill_pieces(delta: float) -> void:
	for kind in _skill_parts.keys():
		var piece: Array = _skill_parts[kind]
		var on := int(piece[0]) > 0
		piece[1] = move_toward(float(piece[1]), 1.0 if on else 0.0, delta * (5.9 if on else 6.9))
		piece[2] = move_toward(float(piece[2]), 0.0, delta * 3.25)
		if not on and float(piece[1]) == 0.0:
			_skill_parts.erase(kind)


func has_pieces() -> bool:
	return not _parts.is_empty() or not _skill_parts.is_empty()


func show_pieces(shown: bool) -> void:
	visible = shown


func locate(mounts: PackedVector2Array, turn: float, delta: float, wrist_angle: float, collar_visible: bool, head_angle := 0.0) -> void:
	_head_angle = head_angle
	_wrist_angle = wrist_angle
	_collar_visible = collar_visible
	_mounts = mounts
	_turn = turn
	_clock = fposmod(_clock + delta, 512.0)
	_tray_open = move_toward(_tray_open, 1.0 if _mod_choices > 0 else 0.0, delta * 5.4)
	queue_redraw()


func show_mod_choices(count: int) -> void:
	_mod_choices = count




func _draw() -> void:
	if _mounts.size() < 8:
		return
	var wrist := _mounts[0]
	var collar := _mounts[1]
	var shoulder := _mounts[2]
	var belt := _mounts[3]
	var skirt := _mounts[4]
	var head := _mounts[7]
	var cape: Array = _skill_parts.get(Skill.UNFORGIVING, [])
	if not cape.is_empty() and _collar_visible:
		var close := float(cape[2])
		Art.stamp(self, &"Cape", collar + Vector2(-5, 15), Vector2(69, 47) * (1.0 - close * 0.08),
			_turn, float(cape[1]))
	for kind in STYLES:
		if not _parts.has(kind):
			continue
		var piece: Piece = _parts[kind]
		var a := piece.opacity
		var kick := piece.kick
		var release := 1.0 - a if piece.leaving else 0.0
		match kind:
			Power.BP_FIFTY:
				_receipt_pocket(belt + Vector2(18, 6), piece)
			Power.SLASH_ALT:
				for shoe in [5, 6]:
					var at := _mounts[shoe] + Vector2(-3, -6)
					var light := 0.88 if piece.count > 0 else 0.26
					var color := Color("80ecff") if shoe == 5 else Color("ff92b9")
					Art.stamp(self, &"DirectionSpark", at, Vector2(35, 28), _turn - 0.19, a * light, false, color)
					if kick > 0.01:
						var wake := at + Vector2(-36, -13) * (1.0 - kick)
						Art.stamp(self, &"SlashAlt", wake, Vector2(50, 24), _turn, a * kick, shoe == 5)
			Power.BACKHAND_FLICK:
				var at := belt + Vector2(-21, 7)
				Art.stamp(self, &"Keeper", at, Vector2(16, 22), _turn + 0.21 + kick * 0.46, a)
				if piece.count > 0:
					Art.stamp(self, &"PowerGlint", at, Vector2(18, 18), _clock, a * 0.77)
			Power.SUPPORTER:
				if _collar_visible:
					var at := shoulder + Vector2(6, -3 + 8 * release)
					Art.stamp(self, &"HeartPin", at, Vector2(18, 16), _turn - 0.10, a)
					_glint(at + Vector2(3, -3), a, 3.7)
			Power.AI_NO_SUKIMA:
				_petals(skirt, piece)
			Power.AUTOPILOT:
				var at := wrist + Vector2(13, 0).rotated(_wrist_angle + PI * 0.5)
				Art.stamp(self, &"Lens", at, Vector2(14, 13), _wrist_angle - 0.3, a)
				Art.stamp(self, &"PowerGlint", at, Vector2(15 + 28 * kick, 19), _clock, a * (0.53 + 0.44 * kick))
			Power.MOD_FORM:
				_mod_holder(belt + Vector2(-19, 20), piece)
			Power.PP_REWORK:
				var at := belt + Vector2(5, 11)
				var turn := _turn + 0.18 * sin(_clock * 2.8) + kick * TAU
				var width := 17.0 * (0.38 + 0.62 * absf(cos(turn)))
				Art.stamp(self, &"PpRework", at, Vector2(width, 21), turn, a * (1.0 if piece.state > 0 else 0.44))
				_glint(at, a * kick, 8.3)
			Power.SEE_YOU_NEXT_TIME:
				_recovery_bloom(collar + Vector2(15, 14), piece)
			Power.VIBRO:
				var speed := _clock * (28.0 + minf(piece.count, 320) * 0.052)
				var offset := Vector2(0, (0.7 + 3.5 * kick) * sin(speed))
				Art.stamp(self, &"Switches", wrist + offset, Vector2(27, 21), _wrist_angle, a)
			Power.FREEDOM_DIVE:
				for shoe in [5, 6]:
					var at := _mounts[shoe] + Vector2(-13, -12 - 6 * kick)
					var angle := _turn + 0.12 * sin(_clock * 3.0 + shoe) + 0.59 * kick
					var tint := Color.WHITE if piece.state > 0 else Color("99bde0")
					Art.stamp(self, &"Wing", at, Vector2(27, 18 + kick * 9), angle, a, true, tint)
			Power.BLUE_ZENITH:
				_zenith_crystals(head + Vector2(-29, 8).rotated(_head_angle), piece)
			Power.HARUMACHI:
				_clover(head + Vector2(-25, -17).rotated(_head_angle), piece)
	for kind in _skill_parts:
		var part: Array = _skill_parts[kind]
		var amount := int(part[0])
		var a := float(part[1])
		var kick := float(part[2])
		match kind:
			Skill.TSUKINAMI:
				var sway := 0.13 * sin(_clock * 3.0) + 0.49 * kick
				var at := belt + Vector2(-24, 15)
				Art.stamp(self, &"PaperCharm", at, Vector2(17, 26), _turn + sway, a)
				if amount > 1:
					_glint(at - Vector2(0, 9), a, 3.1)
			Skill.CINEMA:
				var at := belt + Vector2(22, 11)
				Art.stamp(self, &"FilmReel", at, Vector2(22, 20), _turn + kick * TAU, a,
					false, Color.WHITE if amount > 1 else Color("c7bdd9"))
			Skill.PEN_DEFENSE:
				for i in range(3):
					var at := wrist + Vector2((i - 1) * 5.0, -10.0 - kick * 4).rotated(_wrist_angle)
					Art.stamp(self, &"Sapphire", at, Vector2(6, 12), _wrist_angle, a * (1.0 if i < amount - 1 else 0.23))
			Skill.SALVAGE:
				for i in range(3):
					var at := skirt + Vector2((i - 1) * (10 + 27 * kick), -4 - kick * 15)
					Art.stamp(self, &"Frost", at, Vector2(10, 15), _turn + (i - 1) * 0.47, a)
			Skill.SCORE_V2:
				_score_meter(belt + Vector2(0, 1), amount > 1, kick, a)
	draw_set_transform(Vector2.ZERO)


func _glint(at: Vector2, opacity: float, speed: float) -> void:
	var light := pow(maxf(0.0, sin(_clock * speed)), 5.0)
	Art.stamp(self, &"PowerGlint", at, Vector2(22, 17), _turn + 0.22 * light, opacity * light)


func _receipt_pocket(at: Vector2, piece: Piece) -> void:
	var t := clampf(piece.age / 0.49, 0.0, 1.0)
	var a := piece.opacity
	if piece.count > piece.before and t < 1.0:
		var paper := at + Vector2(17 * (1.0 - t), -34 * sin(PI * t) - 3)
		Art.stamp(self, &"Ticket", paper, Vector2(23, 15), _turn + t * 0.73, a * (1.0 - t * t))
	var tint := Color.WHITE if piece.state > 0 else Color("b49bb3")
	Art.stamp(self, &"Wallet", at, Vector2(27, 23), _turn - 0.15, a, false, tint)


func _petals(at: Vector2, piece: Piece) -> void:
	var total := clampi(piece.state, 1, 9)
	var active := ceili(float(piece.count * total) / maxf(1.0, float(piece.state)))
	var center := at + Vector2(-15, -7)
	for i in range(active):
		var angle := TAU * i / total + _turn
		var lift := 0.8 * sin(_clock * 3.2 + angle)
		var point := center + Vector2.from_angle(angle) * (6.4 + lift)
		Art.stamp(self, &"Blossom", point, Vector2(8, 10), angle + 0.61, piece.opacity)
	if active > 0:
		_glint(center, piece.opacity, 3.4)


func _mod_holder(at: Vector2, piece: Piece) -> void:
	var open := _tray_open
	var center := at + Vector2(-21, -19) * open
	var size := 23.0 + open * 25.0
	Art.stamp(self, &"Case", center, Vector2(size, size * 0.86), _turn - 0.15, piece.opacity)
	var count := clampi(piece.state, 1, 3)
	for i in range(count):
		var side := float(i) - (count - 1) * 0.5
		var offset := Vector2(side * (4 + 10 * open), -2 - 15 * open - piece.kick * 6)
		Art.stamp(self, &"RetrievalCard", center + offset, Vector2(7, 10) * (1.0 + open * 1.4),
			_turn + side * 0.37, piece.opacity)


func _recovery_bloom(at: Vector2, piece: Piece) -> void:
	if not _collar_visible:
		return
	for i in range(clampi(piece.count, 0, 6)):
		var angle := i * TAU / 6.0 + 0.16 * sin(_clock * 2.0)
		var point := at + Vector2.from_angle(angle) * (5.6 + 2 * piece.kick)
		Art.stamp(self, &"Blossom", point, Vector2(9, 11), angle + 0.62, piece.opacity)
	Art.stamp(self, &"Stud", at, Vector2(6, 6), 0, piece.opacity)


func _zenith_crystals(at: Vector2, piece: Piece) -> void:
	var count := clampi(piece.count, 1, 4)
	for i in range(count):
		var angle := 0.29 * sin(_clock * 2.7 - i * 0.41) - 0.54 + i * 0.29
		var beat := at + Vector2((i - (count - 1) * 0.5) * 5, 7 - 2 * i).rotated(angle)
		Art.stamp(self, &"Sapphire", beat, Vector2(10, 20 - i), angle, piece.opacity)
		_glint(beat, piece.opacity, 2.6 + 0.37 * i)


func _clover(at: Vector2, piece: Piece) -> void:
	var count := 0 if piece.leaving else clampi(piece.count, 0, 4)
	var sway := _turn + sin(_clock * 2.7) * 0.13
	for i in range(count):
		var angle := sway + i * PI * 0.5
		var point := at + Vector2(0, -7.0).rotated(angle)
		Art.stamp(self, &"Leaf", point, Vector2(15, 15), angle, piece.opacity)
	if piece.before > count and piece.age < 0.75:
		var t := piece.age / 0.75
		var drift := Vector2(-42 * t - 16 * sin(PI * t), 108 * t * t - 11 * sin(PI * t))
		Art.stamp(self, &"Leaf", at + drift, Vector2(18, 18), sway - 4.6 * t, 1.0 - smoothstep(0.46, 1.0, t))


func _score_meter(at: Vector2, doubled: bool, kick: float, a: float) -> void:
	var angle := (-0.42 if doubled else -1.69) + 0.29 * sin(kick * TAU * 2.0) * kick
	Art.stamp(self, &"Meter", at, Vector2(25, 14), _turn, a)
	var pivot := at + Vector2(0, 4).rotated(_turn)
	Art.stamp(self, &"Needle", pivot + Vector2.from_angle(angle + _turn) * 4.1, Vector2(12, 4), angle + _turn, a)
