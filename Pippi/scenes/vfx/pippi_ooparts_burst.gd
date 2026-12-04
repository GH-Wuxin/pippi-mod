extends Node2D

const ATLAS := preload("res://Pippi/images/vfx/ooparts_motion_atlas.png")
const SPACING := 0.105
const LIFETIME := 0.44
const DRAG := 3.1
const GRAVITY := 780.0

enum Part { SHOCK, FLASH, STREAK, SHARD_A, SHARD_B, SHARD_C, SHARD_D, SHARD_E, VAPOR }

# Source rectangles include the soft edges but trim the transparent gutters.
const ATLAS_REGIONS := [
	Rect2(6, 39, 409, 380),
	Rect2(481, 70, 285, 301),
	Rect2(831, 193, 416, 82),
	Rect2(64, 475, 309, 337),
	Rect2(471, 514, 320, 271),
	Rect2(956, 482, 215, 322),
	Rect2(135, 986, 183, 161),
	Rect2(501, 1006, 192, 105),
	Rect2(861, 880, 375, 350),
]


class Shard:
	var part: int
	var launch: Vector2
	var velocity: Vector2
	var delay: float
	var life: float
	var width: float
	var roll: float
	var spin: float

	func _init(texture_part: int, origin: Vector2, velocity_at_launch: Vector2,
			size: float, rng: RandomNumberGenerator) -> void:
		part = texture_part
		launch = origin
		velocity = velocity_at_launch
		width = size
		delay = rng.randf_range(0.002, 0.044)
		life = rng.randf_range(0.245, 0.38)
		roll = rng.randf_range(-0.7, 0.7)
		spin = rng.randf_range(5.0, 14.0) * (-1.0 if rng.randf() < 0.5 else 1.0)


class Burst:
	var at: Vector2
	var bounds: Rect2
	var start: float
	var direction: float
	var group_hit: bool
	var size_scale: float
	var shards: Array[Shard] = []

	func _init(point: Vector2, body: Rect2, time: float, index: int, wide: bool) -> void:
		at = point
		bounds = body
		start = time
		group_hit = wide
		direction = -1.0 if index % 2 == 1 else 1.0
		size_scale = clampf(maxf(body.size.x, body.size.y) / 176.0, 0.76, 1.55)
		var rng := RandomNumberGenerator.new()
		rng.seed = 2468099 + index * 6301 + roundi(point.x) * 83
		var count := 12 if group_hit else 7
		for i in range(count):
			var spread := (float(i) + 0.5) / float(count)
			var side := direction
			var angle := lerpf(-1.34, 0.34, spread) + rng.randf_range(-0.13, 0.13)
			if group_hit:
				side = -1.0 if i < count / 2.0 else 1.0
				angle = lerpf(-1.52, 0.33, fmod(spread * 2.0, 1.0)) + rng.randf_range(-0.19, 0.19)
			var axis := Vector2(side * cos(angle), sin(angle))
			var edge := 0.18 if group_hit else 0.37
			var origin := at + Vector2(side * body.size.x * edge, -body.size.y * 0.07)
			var speed := rng.randf_range(392.0, 760.0) * size_scale * (1.15 if group_hit else 1.0)
			var kind := Part.SHARD_A + (i + index) % 5
			var next_width := rng.randf_range(21.0, 49.0) * size_scale
			shards.append(Shard.new(kind, origin, axis * speed, next_width, rng))


var _age := 0.0
var _next_start := 0.0
var _sequence := 0
var _bursts: Array[Burst] = []
var _backdrop: Node2D
var _hitbox: Control


func attach_backdrop(container: Control, hitbox: Control) -> void:
	_hitbox = hitbox
	_backdrop = Node2D.new()
	_backdrop.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_backdrop.draw.connect(_draw_backdrop)
	container.add_child(_backdrop)


func enqueue(center: Vector2, group_hit: bool) -> void:
	var start := maxf(_age, _next_start)
	var body := Rect2(center - Vector2(69, 59), Vector2(138, 118))
	if is_instance_valid(_hitbox):
		var current := _hitbox.get_global_rect().abs()
		if current.has_area():
			body = current
	_bursts.append(Burst.new(center, body, start, _sequence, group_hit))
	_sequence += 1
	var spacing := float(get_meta("pippi_spacing", 0.0))
	_next_start = start + (0.146 if group_hit else (spacing if spacing > 0.0 else SPACING))


func _process(delta: float) -> void:
	_age += delta
	while not _bursts.is_empty() and _age - _bursts[0].start >= LIFETIME:
		_bursts.pop_front()
	if _bursts.is_empty():
		queue_free()
		return
	queue_redraw()
	if is_instance_valid(_backdrop):
		_backdrop.queue_redraw()


func _exit_tree() -> void:
	if is_instance_valid(_backdrop) and not _backdrop.is_queued_for_deletion():
		_backdrop.queue_free()


func _draw() -> void:
	if not is_instance_valid(_hitbox):
		return
	var rect := _hitbox.get_global_rect().abs()
	if not rect.has_area():
		return
	var near := to_local(rect.position)
	var far := to_local(rect.end)
	var body := Rect2(near, far - near).abs()
	for burst in _bursts:
		var time := _age - burst.start
		if time < 0.0:
			break
		var flash := smoothstep(0.0, 0.012, time) * (1.0 - smoothstep(0.030, 0.091, time))
		if flash <= 0.01:
			continue
		var span := (82.0 if burst.group_hit else 59.0) * burst.size_scale
		_edge_flash(body, burst.direction, span, time, flash)
		if burst.group_hit:
			_edge_flash(body, -burst.direction, span, time, flash)


func _edge_flash(body: Rect2, side: float, span: float, time: float, opacity: float) -> void:
	var size := Vector2(0.91, 1.0) * span * lerpf(0.68, 1.0, smoothstep(0.0, 0.04, time))
	# The short flash starts on the shoulder. The longer cloud spreads behind the target.
	var travel := smoothstep(0.0, 0.091, time)
	var reach := minf(body.size.x * 0.18, 55.0) + travel * span * 0.48
	var center := body.get_center() + Vector2(side * reach, -body.size.y * 0.07 - 23.0 * travel)
	var sweep := Vector2(1.66, 1.07) * span * (0.71 + 0.57 * travel)
	_stamp(self, Part.SHOCK, center, sweep, side * (0.41 - 0.95 * travel), opacity * 0.74, side > 0.0)
	_stamp(self, Part.FLASH, center, size, side * (0.28 + time * 3.4), opacity)


func _draw_backdrop() -> void:
	for burst in _bursts:
		var time := _age - burst.start
		if time < 0.0:
			break
		_paint_wave(burst, burst.direction, time)
		if burst.group_hit and time >= 0.038:
			_paint_wave(burst, -burst.direction, time - 0.038, true)
		for shard in burst.shards:
			_paint_shard(shard, time)


func _paint_wave(burst: Burst, side: float, time: float, reflection := false) -> void:
	var spread := 1.0 - exp(-15.0 * time)
	var base_span := (266.0 if burst.group_hit else 188.0) * burst.size_scale
	if reflection:
		base_span *= 0.69
	var offset := burst.bounds.size.x * (0.13 if burst.group_hit else 0.26)
	var lift := 36.0 if reflection else 10.0
	var shock_center := burst.at + Vector2(side * (offset + 106.0 * spread), -lift - 61.0 * spread)
	var wave_size := Vector2(lerpf(0.42, 1.20, spread), lerpf(0.45, 0.75, spread)) * base_span
	var opacity := smoothstep(0.0, 0.016, time) * (1.0 - smoothstep(0.052, 0.197, time))
	var angle := side * lerpf(0.32, -0.60, spread)
	_stamp(_backdrop, Part.SHOCK, _backdrop.to_local(shock_center), wave_size,
		angle, opacity * (0.68 if reflection else 0.98), side > 0.0)

	var smoke := smoothstep(0.028, 0.132, time) * (1.0 - smoothstep(0.17, LIFETIME, time))
	var drift := clampf(time / LIFETIME, 0.0, 1.0)
	var wake := burst.at + Vector2(side * (offset + 94.0 * spread + 31.0 * drift), -lift - 66.0 * drift)
	_stamp(_backdrop, Part.VAPOR, _backdrop.to_local(wake),
		Vector2(0.92 + 0.29 * drift, 0.69 + 0.33 * drift) * base_span,
		side * (0.41 - 1.12 * drift), 0.46 * smoke, side < 0.0)


func _paint_shard(shard: Shard, time: float) -> void:
	var t := time - shard.delay
	if t < 0.0 or t >= shard.life:
		return
	var drag := exp(-DRAG * t)
	var position := shard.launch + shard.velocity * ((1.0 - drag) / DRAG) + Vector2(0.0, 0.5 * GRAVITY * t * t)
	var velocity := shard.velocity * drag + Vector2(0.0, GRAVITY * t)
	var alpha := smoothstep(0.0, 0.027, t) * (1.0 - smoothstep(shard.life * 0.49, shard.life, t))
	var travel_tail := 0.85 * alpha * (1.0 - smoothstep(0.073, 0.188, t))
	var trace := clampf(velocity.length() * 0.16, 17.0, 105.0)
	_stamp(_backdrop, Part.STREAK,
		_backdrop.to_local(position - velocity.normalized() * trace * 0.43),
		Vector2(trace, lerpf(6.0, 1.1, t / shard.life)), velocity.angle(), travel_tail)

	var silhouette := lerpf(0.42, 1.0, absf(cos(shard.roll + shard.spin * t)))
	var size := Vector2(shard.width * silhouette, shard.width * 0.76)
	_stamp(_backdrop, shard.part, _backdrop.to_local(position), size,
		shard.velocity.angle() + 0.67 + shard.spin * t, alpha)


func _stamp(canvas: Node2D, part: int, at: Vector2, size: Vector2, angle: float, alpha: float, mirror := false) -> void:
	if alpha < 0.01:
		return
	canvas.draw_set_transform(at, angle, Vector2(-1.0 if mirror else 1.0, 1.0))
	canvas.draw_texture_rect_region(ATLAS, Rect2(-size * 0.5, size), ATLAS_REGIONS[part], Color(1, 1, 1, alpha))
	canvas.draw_set_transform(Vector2.ZERO)
