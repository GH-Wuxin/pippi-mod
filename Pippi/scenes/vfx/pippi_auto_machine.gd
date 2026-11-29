extends "res://Pippi/scenes/vfx/pippi_skill_ink.gd"

const CASING := Color("#4b3e50")
const METAL := Color("#af8b70")
const AMBER := Color("#e4bc93")
const INK_PINK := Color("#c98da5")
const OPEN_DELAY := 0.12
const CLOSE_TIME := 0.22
const PAGE_TIME := 0.46

var age := 0.0
var stopped_at := -1.0
var pages: Array[float] = []

func advance(to_time: float) -> void:
	age = to_time
	queue_redraw()

func dispense() -> void:
	pages.append(age)

func stop() -> void:
	if stopped_at < 0.0:
		stopped_at = maxf(age, 0.54)
		if not pages.is_empty():
			stopped_at = maxf(stopped_at, pages[-1] + 0.20)

func _draw() -> void:
	var shutdown := age - stopped_at if stopped_at >= 0.0 else -1.0
	var deployed := smoothstep(OPEN_DELAY, 0.41, age)
	var closing := 0.0 if shutdown < 0.0 else smoothstep(0.01, CLOSE_TIME, shutdown)
	var a := smoothstep(0.02, 0.14, age) * (1.0 - smoothstep(0.45, 0.79, shutdown))
	if a <= 0.002:
		return
	var open := deployed * (1.0 - closing)
	var flash := 0.0 if pages.is_empty() else 1.0 - smoothstep(0.0, 0.15, age - pages[-1])
	var p := Vector2(12, 3 + (1.0 - deployed) * 8)
	var height := lerpf(79.0, 122.0, open)
	var slot := p + Vector2(37, -height * 0.82)
	var page_from := slot if open >= 0.76 else p + Vector2(37, -112)
	_poly(_circle_path(p + Vector2(0, -1), Vector2(100, 8)).slice(0, 36), Color(SHADOW, a * 0.51))
	_dust(Vector2(-111, 4), (age - 0.13) / 0.31, Color(CREAM, a), 42.0)
	_pedal(a)
	if not _paint(Art.FRAME, p - Vector2(0, height * 0.5), Vector2(158, height), Color(Color.WHITE, a)):
		_plate(p - Vector2(0, height * 0.5), Vector2(150, height), Color(CASING, a), Color(METAL, a))
	_drive(p, height, open, a)
	var cap_size := Vector2(153, lerpf(21.0, 40.0, open))
	var cap := p - Vector2(1.0, height + 9.0 * open)
	_paint(Art.LID, cap, cap_size, Color(Color.WHITE, a), -0.037 * open)
	if flash > 0.01:
		_paint(Art.BRUSH, slot + Vector2(4, 0), Vector2(34, 6), Color(AMBER, flash * a * 0.91), -0.11)
		_disc(slot + Vector2(14, 0), 2.1, Color(CREAM, flash * a * 0.83))
	for index in range(pages.size() - 1, -1, -1):
		var t := (age - pages[index]) / PAGE_TIME
		if t >= 1.0:
			break
		_eject(page_from, t, index, a)
	if shutdown >= 0.14:
		_dust(p + Vector2(-23, 1), (shutdown - 0.14) / 0.36, Color(CREAM, a * 0.68), 61.0)
		_chimney(p + Vector2(-37, -height), shutdown - 0.18, a, -1.0)
		_chimney(p + Vector2(42, -height), shutdown - 0.25, a, 1.0)

func _pedal(a: float) -> void:
	var press := 1.0 - absf(clampf((age - 0.10) / 0.21, 0.0, 1.0) * 2.0 - 1.0)
	var end := Vector2(-81, -11.0 + 4.0 * press)
	if not _paint(Art.PEDAL, end, Vector2(104, 28), Color(Color.WHITE, a), 0.13 * (1.0 - press)):
		_plate(end, Vector2(83, 13), Color(CASING, a), Color(METAL, a), 0.07)

func _drive(p: Vector2, height: float, open: float, a: float) -> void:
	var visible := smoothstep(0.13, 0.58, open)
	if visible <= 0.002:
		return
	var turning := age * lerpf(2.6, 6.3, smoothstep(0.23, 0.94, age))
	var bay := p + Vector2(0, -height * 0.48)
	_paint(Art.GEAR, bay + Vector2(-19, -2), Vector2(46, 46), Color(Color.WHITE, visible * a), turning)
	_paint(Art.GEAR, bay + Vector2(17, -7), Vector2(32, 32), Color(AMBER, visible * a), -turning * 1.43)
	_paint(Art.GEAR, bay + Vector2(21, 14), Vector2(17, 17), Color(SILVER, visible * a * 0.85), turning * 1.81)

func _eject(from: Vector2, t: float, index: int, a: float) -> void:
	var point := from + Vector2(48.0 + (index % 3) * 7.0, -57.0) * t
	point.y -= 60.0 * sin(PI * t)
	var fade := a * (1.0 - smoothstep(0.55, 1.0, t))
	var width := 29.0 * maxf(0.17, absf(cos(t * TAU)))
	_page(point, lerpf(-0.72, 0.30, t), Color(INK_PINK if index % 2 == 0 else AMBER, fade), width, 38.0)
	_chips(point + Vector2(-7, 13), t, Color(CREAM, fade * 0.66), 30.0, 5)

func _chimney(at: Vector2, time: float, a: float, side: float) -> void:
	for i in range(3):
		var t := (time - i * 0.052) / 0.42
		if t >= 0.0 and t < 1.0:
			var p := at + Vector2(side * sin(t * 3.7) * 9.0, -t * 44.0)
			var opacity := a * sin(PI * t) * 0.27
			_paint(Art.BRUSH, p, Vector2(17.0 + t * 22.0, 12.0 + t * 9.0),
				Color(CREAM.lerp(SILVER, 0.40), opacity), side * 0.55)
