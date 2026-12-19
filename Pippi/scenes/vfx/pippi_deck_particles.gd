extends Node2D

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const INK := preload("res://Pippi/scenes/vfx/pippi_painted_motion.gdshader")
enum Path { CUT, IMPACT, RISE, GATHER, TURN, CARRY, FALL, SKIM, ORBIT, PRESS, HEARTH }
enum Reveal { SOLID, ACROSS, OUT, UP, IN, DIAGONAL, FLAME }

class Fleck:
	var velocity: Vector2
	var spin: float
	var size: float
	var delay: float

	func _init(index: int, count: int, rng: RandomNumberGenerator) -> void:
		var angle := lerpf(-3.0, 0.23, (index + 0.5) / count) + rng.randf_range(-0.19, 0.19)
		velocity = Vector2.from_angle(angle) * rng.randf_range(35.0, 99.0)
		spin = rng.randf_range(-11.0, 11.0)
		size = rng.randf_range(9.0, 24.0)
		delay = rng.randf_range(0.018, 0.087)

class Stroke:
	var image: StringName
	var path: int
	var origin: Vector2
	var destination: Vector2
	var size: Vector2
	var duration: float
	var start: float
	var angle: float
	var opacity := 1.0
	var mirror := false
	var seed_value: int
	var debris: StringName
	var grains: Array[Fleck] = []

	func scatter(key: StringName, count: int) -> void:
		debris = key
		var rng := RandomNumberGenerator.new()
		rng.seed = seed_value
		for i in range(count):
			grains.append(Fleck.new(i, count, rng))

static var _ink: ShaderMaterial
var _time := 0.0
var _serial := 0
var _strokes: Array[Stroke] = []


func _ready() -> void:
	if _ink == null:
		_ink = ShaderMaterial.new()
		_ink.shader = INK
	material = _ink
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	set_process(not _strokes.is_empty())


func play(key: StringName, path: int, origin: Vector2, destination: Vector2,
		size: Vector2, duration: float, angle := 0.0, delay := 0.0) -> Stroke:
	var stroke := Stroke.new()
	stroke.image = key
	stroke.path = path
	stroke.origin = origin
	stroke.destination = destination
	stroke.size = size
	stroke.duration = duration
	stroke.start = _time + delay
	stroke.angle = angle
	stroke.seed_value = _serial * 1267 + int(absf(destination.x * 83.0 + destination.y * 17.0))
	_serial += 1
	_strokes.append(stroke)
	set_process(true)
	return stroke


func _process(delta: float) -> void:
	_time += delta
	for i in range(_strokes.size() - 1, -1, -1):
		var stroke := _strokes[i]
		var life := stroke.duration if stroke.grains.is_empty() else maxf(stroke.duration, 0.49)
		if _time - stroke.start >= life:
			_strokes.remove_at(i)
	queue_redraw()
	if _strokes.is_empty():
		set_process(false)


func _draw() -> void:
	for stroke in _strokes:
		var elapsed := _time - stroke.start
		if elapsed < 0.0:
			continue
		if elapsed < stroke.duration:
			_paint_stroke(stroke, elapsed / stroke.duration)
		for grain in stroke.grains:
			_paint_grain(stroke, grain, elapsed - grain.delay)
	draw_set_transform(Vector2.ZERO)


func _paint_stroke(s: Stroke, t: float) -> void:
	var travel := 1.0 - pow(1.0 - t, 2.45)
	var bell := sin(PI * t)
	var scale_by := Vector2.ONE
	var angle := s.angle
	var at := s.origin.lerp(s.destination, travel)
	var reveal := Reveal.SOLID
	var side := -1.0 if s.mirror else 1.0
	var opacity := smoothstep(0.0, 0.065, t) * (1.0 - smoothstep(0.56, 1.0, t))
	match s.path:
		Path.CUT:
			reveal = Reveal.ACROSS
			scale_by = Vector2(0.68 + 0.46 * travel, 0.78 + 0.26 * bell)
			angle += side * (travel - 0.45) * 0.19
		Path.IMPACT:
			reveal = Reveal.OUT
			# A fast expansion gives way to a softer rebound instead of a held stamp.
			var kick := smoothstep(0.0, 0.29, t)
			var settle := smoothstep(0.24, 0.61, t)
			scale_by *= 0.53 + 0.65 * kick - 0.18 * settle + 0.21 * smoothstep(0.58, 1.0, t)
			if s.image == &"GroundFracture":
				scale_by.y = 0.82 + 0.16 * bell
			else:
				angle += side * (0.19 * kick - 0.34 * settle + 0.18 * t)
				at.y -= 7.0 * t * t
		Path.RISE:
			reveal = Reveal.UP
			scale_by *= 0.76 + 0.29 * travel
			at.x += side * 9.0 * bell
			angle += side * 0.21 * bell
		Path.GATHER:
			reveal = Reveal.IN
			at = s.origin.lerp(s.destination, t * t)
			scale_by *= 1.14 - 0.88 * t * t
			angle += side * 0.59 * travel
		Path.TURN:
			scale_by.x = 0.24 + 0.76 * absf(cos(PI * (t * 0.83 + 0.18)))
			at.y -= 23.0 * bell
			angle += side * (0.45 * travel - 0.21)
		Path.CARRY:
			at = s.origin.lerp(s.destination, smoothstep(0.0, 1.0, t))
			at.y -= 36.0 * bell
			angle += side * (t - 0.5) * 0.75
			scale_by *= 0.88 + 0.12 * bell
		Path.FALL:
			at = s.origin + (s.destination - s.origin) * Vector2(travel, t * t)
			angle += side * 2.75 * t
			scale_by.x = 0.38 + 0.62 * absf(cos(t * 5.4))
		Path.SKIM:
			reveal = Reveal.DIAGONAL
			at.y -= bell * 18.0
			angle += side * (travel - 0.5) * 0.92
		Path.ORBIT:
			reveal = Reveal.OUT
			angle += side * (2.5 * travel - 0.87)
			scale_by *= 0.69 + 0.39 * bell
		Path.HEARTH:
			reveal = Reveal.FLAME
			var flicker := sin(t * 13.8 + s.seed_value % 7)
			scale_by.y = 0.90 + 0.10 * smoothstep(0.0, 0.12, t) + 0.055 * flicker
			at += Vector2(3.0 * flicker, -8.0 * bell)
			angle += 0.045 * flicker
			opacity = smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.79, 1.0, t))
		Path.PRESS:
			var press := smoothstep(0.0, 0.19, t) * (1.0 - smoothstep(0.21, 0.54, t))
			at = s.origin.lerp(s.destination, press)
			at.y -= 18.0 * smoothstep(0.5, 1.0, t)
			scale_by.y = 1.0 - 0.16 * press
			angle += side * (1.0 - press) * 0.09
	var data := Color(t, float(reveal) / 8.0, float(s.seed_value % 251) / 251.0, opacity * s.opacity)
	_paint(s.image, at, s.size * scale_by, angle, s.mirror, data)


func _paint_grain(s: Stroke, grain: Fleck, age: float) -> void:
	if age <= 0.0 or age >= 0.40:
		return
	var t := age / 0.40
	var offset := grain.velocity * (1.0 - exp(-6.8 * age))
	offset.y += 465.0 * age * age
	var origin := s.origin.lerp(s.destination, 0.48)
	var size := grain.size * (1.0 - 0.48 * t)
	var extent := Vector2(size * (0.37 + 0.63 * absf(cos(grain.spin * age))), size)
	var opacity := smoothstep(0.0, 0.09, t) * (1.0 - smoothstep(0.35, 1.0, t))
	_paint(s.debris, origin + offset, extent, grain.spin * (0.18 + age), false, Color(0, 0, 0, opacity * s.opacity))


func _paint(key: StringName, at: Vector2, extent: Vector2, angle: float, flip: bool, data: Color) -> void:
	var art := Art.region(key)
	draw_set_transform(at, angle, Vector2(-1 if flip else 1, 1))
	draw_texture_rect_region(art.atlas, Rect2(-extent * 0.5, extent), art.region, data, false, true)
