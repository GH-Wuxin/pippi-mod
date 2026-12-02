extends "res://Pippi/scenes/vfx/pippi_skill_ink.gd"

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Ballistic := preload("res://Pippi/scenes/creature_visuals/pippi_ballistic.gd")
const CASING := Color("#4b3e50")
const METAL := Color("#af8b70")
const AMBER := Color("#e4bc93")
const INK_PINK := Color("#c98da5")
const PEDAL_X := -81.0
const REST_SURFACE := -12.0
const PEDAL_TRAVEL := 6.0
const PEDAL_ART_OFFSET := Vector2(31.4, 5.0)
const FRAME_ORIGIN := Vector2(12, 3)
const FRAME_HEIGHT := 106.0
const SLOT := FRAME_ORIGIN + Vector2(37, -FRAME_HEIGHT * 0.82)
const OPEN_TIME := 0.25
const CLOSE_TIME := 0.22
const PAGE_TIME := 0.46
const PAGE_SPACING := 0.070
const MAX_PAGE_LAG := 0.34

var age := 0.0
var stopped_at := -1.0
var pressed_at := -1.0
var pages: Array[float] = []
var _dispensed := 0
var _waiting := 0
var _pedal_depth := 0.0

func advance(to_time: float, sole: Vector2) -> void:
	var delta := maxf(0.0, to_time - age)
	age = to_time
	if sole.is_finite() and absf(sole.x - PEDAL_X) < 16.0 and sole.y >= REST_SURFACE:
		_pedal_depth = clampf(sole.y - REST_SURFACE, 0.0, PEDAL_TRAVEL)
		if pressed_at < 0.0:
			pressed_at = age
			for i in range(_waiting):
				dispense()
			_waiting = 0
	else:
		_pedal_depth = move_toward(_pedal_depth, 0.0, delta * 56.0)
	while not pages.is_empty() and pages[0] + PAGE_TIME < age:
		pages.pop_front()
	queue_redraw()

func dispense() -> void:
	if pressed_at < 0.0:
		_waiting = mini(_waiting + 1, 5)
		return
	var launch := maxf(age, pressed_at + 0.13)
	if not pages.is_empty():
		launch = maxf(launch, pages[-1] + PAGE_SPACING)
	if launch > age + MAX_PAGE_LAG:
		return
	pages.append(launch)
	_dispensed += 1
	if stopped_at >= 0.0:
		stopped_at = maxf(stopped_at, launch + 0.20)

func stop() -> void:
	if stopped_at < 0.0:
		stopped_at = maxf(age, 0.54)
		if not pages.is_empty():
			stopped_at = maxf(stopped_at, pages[-1] + 0.20)

func _deployment(at: float) -> float:
	return smoothstep(pressed_at, pressed_at + OPEN_TIME, at) if pressed_at >= 0.0 else 0.0

func _draw() -> void:
	var shutdown := age - stopped_at if stopped_at >= 0.0 else -1.0
	var deployed := _deployment(age)
	var closing := 0.0 if shutdown < 0.0 else smoothstep(0.01, CLOSE_TIME, shutdown)
	var a := smoothstep(0.02, 0.14, age) * (1.0 - smoothstep(0.45, 0.79, shutdown))
	if a <= 0.002:
		return
	var open := deployed * (1.0 - closing)
	var since_page := PAGE_TIME
	for index in range(pages.size() - 1, -1, -1):
		if pages[index] <= age:
			since_page = age - pages[index]
			break
	var flash := smoothstep(0.0, 0.034, since_page) * (1.0 - smoothstep(0.053, 0.17, since_page))
	var p := FRAME_ORIGIN
	var height := FRAME_HEIGHT
	var slot := SLOT
	_poly(_circle_path(p + Vector2(0, -1), Vector2(100, 8)).slice(0, 36), Color(SHADOW, a * 0.51))
	_pedal(a)
	if not _paint(Art.FRAME, p - Vector2(0, height * 0.5), Vector2(158, height), Color(Color.WHITE, a)):
		_plate(p - Vector2(0, height * 0.5), Vector2(150, height), Color(CASING, a), Color(METAL, a))
	_drive(p, height, open, a)
	_lid(p - Vector2(1.0, height - 0.8), open, a)
	var lamp := p + Vector2(58.0, -height * 0.64)
	var lit := (0.40 * open + 0.60 * flash) * a
	_disc(lamp, 7.3, Color(SHADOW, a * 0.91))
	_disc(lamp, 4.6, Color(AMBER, lit))
	_star(lamp, 4.7, Color(CREAM, lit * 0.78), 0.13)
	if flash > 0.01:
		_paint(Art.BRUSH, slot + Vector2(4, 0), Vector2(34, 6), Color(AMBER, flash * a * 0.91), -0.11)
		_glint(slot + Vector2(17, -3), Vector2(24, -6), 2.45, Color(AMBER, flash * a))
	for index in range(pages.size() - 1, -1, -1):
		var t := (age - pages[index]) / PAGE_TIME
		if t < 0.0:
			continue
		if t >= 1.0:
			break
		_eject(slot, t, _dispensed - pages.size() + index, a)
	if shutdown >= 0.14:
		_dust(p + Vector2(-23, 1), (shutdown - 0.14) / 0.36, Color(CREAM, a * 0.68), 61.0)
		_chimney(p + Vector2(-37, -height), shutdown - 0.18, a, -1.0)
		_chimney(p + Vector2(42, -height), shutdown - 0.25, a, 1.0)

func _pedal(a: float) -> void:
	var press := _pedal_depth / PEDAL_TRAVEL
	var tread := Vector2(PEDAL_X, REST_SURFACE + _pedal_depth)
	var end := tread + PEDAL_ART_OFFSET
	if not _paint(Art.PEDAL, end, Vector2(104, 28), Color(Color.WHITE, a)):
		_plate(tread + Vector2(18, 9), Vector2(83, 18), Color(CASING, a), Color(METAL, a))
	_glint(tread + Vector2(-12, -2), Vector2(-17, -4), 2.0, Color(AMBER, a * press * 0.71))

func _lid(hinge: Vector2, open: float, a: float) -> void:
	var sheet := Paint.get_sheet(Art.LID)
	var projection := 61.0 * sin(0.35 - open * 1.15)
	var height := maxf(1.6, absf(projection))
	var flip_y := 1.0 if projection >= 0.0 else -1.0
	var ink := Color(Color.WHITE.lerp(Color("#d2b3a7"), open * 0.44), a)
	# The upper edge is the hinge. Only the projected depth changes as it turns.
	draw_set_transform(hinge, 0.0, Vector2(1, flip_y))
	if sheet != null:
		draw_texture_rect_region(sheet, Rect2(-76.5, -2.0, 153, height), Rect2(Paint.CELLS[Art.LID]), ink, false)
	else:
		draw_rect(Rect2(-76.5, -2.0, 153, height), Color(METAL, a))
	draw_set_transform(Vector2.ZERO)

func _drive(p: Vector2, height: float, open: float, a: float) -> void:
	var visible := smoothstep(0.13, 0.58, open)
	if visible <= 0.002:
		return
	var turning := maxf(0.0, age - pressed_at) * 6.3
	var bay := p + Vector2(0, -height * 0.48)
	_paint(Art.GEAR, bay + Vector2(-19, -2), Vector2(46, 46), Color(Color.WHITE, visible * a), turning)
	_paint(Art.GEAR, bay + Vector2(17, -7), Vector2(32, 32), Color(AMBER, visible * a), -turning * 1.43)
	_paint(Art.GEAR, bay + Vector2(21, 14), Vector2(17, 17), Color(SILVER, visible * a * 0.85), turning * 1.81)

func _eject(from: Vector2, t: float, index: int, a: float) -> void:
	var exit_path := Vector2(54.0 + (index % 3) * 11.0, -46.0 - (index % 2) * 15.0)
	var velocity := Ballistic.launch_velocity(from, from + exit_path, PAGE_TIME, Ballistic.GRAVITY)
	var point := Ballistic.point(from, velocity, Ballistic.GRAVITY, t * PAGE_TIME)
	var trail := Ballistic.point(from, velocity, Ballistic.GRAVITY, maxf(0.0, t - 0.13) * PAGE_TIME)
	var fade := a * smoothstep(0.0, 0.15, t) * (1.0 - smoothstep(0.56, 1.0, t))
	var width := 30.0 * maxf(0.45, absf(cos(t * PI * 1.12)))
	var ink := Color(INK_PINK if index % 2 == 0 else AMBER, fade)
	Pigment.tapered_line(self, trail, point, 5.0, ink.lightened(0.28))
	_page(point, lerpf(-0.73, 0.40, t), ink, width * 1.21, 50.0)
	_glint(point + Vector2(-4, 6), exit_path.normalized() * 29.0, 2.5, Color(CREAM, fade * 0.77))

func _chimney(at: Vector2, time: float, a: float, side: float) -> void:
	for i in range(3):
		var t := (time - i * 0.052) / 0.42
		if t >= 0.0 and t < 1.0:
			var p := at + Vector2(side * sin(t * 3.7) * 9.0, -t * 44.0)
			var opacity := a * sin(PI * t) * 0.27
			_paint(Art.BRUSH, p, Vector2(17.0 + t * 22.0, 12.0 + t * 9.0),
				Color(CREAM.lerp(SILVER, 0.40), opacity), side * 0.55)
