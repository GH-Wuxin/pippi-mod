extends RefCounted

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const PRESSURE := preload("res://Pippi/scenes/vfx/pippi_black_pressure.gdshader")
const FIELD_SIZE := Vector2(352, 286)
const VIOLET := Color("#a69bff")
const BLUE := Color("#62c3ee")
const PINK := Color("#ed83c9")
const GOLD := Color("#ffc19f")
const SILVER := Color("#efe8ff")
const SHADOW := Color("#151020")


class Field:
	var point: Vector2
	var surface: ColorRect
	var material: ShaderMaterial
	var last_hit := -1.0
	var index: int

	func _init(at: Vector2, target_layer: Node2D, order: int) -> void:
		point = at
		index = order
		if target_layer == null:
			return
		surface = ColorRect.new()
		surface.name = &"BlackPressure"
		surface.mouse_filter = Control.MOUSE_FILTER_IGNORE
		surface.size = FIELD_SIZE
		surface.position = target_layer.to_local(at) - FIELD_SIZE * 0.5
		material = ShaderMaterial.new()
		material.shader = PRESSURE
		material.set_shader_parameter(&"phase", at.x * 0.012 + order * 1.37)
		surface.material = material
		target_layer.add_child(surface)


var _fields: Array[Field] = []


func add_target(point: Vector2, layer: Node2D) -> void:
	_fields.append(Field.new(point, layer, _fields.size()))


func hit(point: Vector2, time: float) -> void:
	var nearest: Field = null
	var distance := 132.0 * 132.0
	for field in _fields:
		var delta := field.point.distance_squared_to(point)
		if delta < distance:
			nearest = field
			distance = delta
	if nearest == null:
		nearest = Field.new(point, null, _fields.size())
		_fields.append(nearest)
	nearest.last_hit = time


func update(time: float, finished: float) -> void:
	for field in _fields:
		if not is_instance_valid(field.surface):
			continue
		var outro := -1.0 if finished < 0.0 else time - finished
		field.material.set_shader_parameter(&"clock", time)
		field.material.set_shader_parameter(&"hit_age", 4.0 if field.last_hit < 0.0 else time - field.last_hit)
		field.material.set_shader_parameter(&"outro", outro)
		field.material.set_shader_parameter(&"has_contact", field.last_hit >= 0.0)


static func contact(canvas: Node2D, point: Vector2, source: Vector2, age: float, beat: int) -> void:
	if age < 0.0 or age > 0.29:
		return
	var t := age / 0.29
	var opacity := smoothstep(0.0, 0.065, t) * (1.0 - smoothstep(0.31, 1.0, t))
	var heading := (point - source).angle()
	var rotation := heading + fposmod(beat * 2.39996, TAU)
	var color := VIOLET.lerp(BLUE, 0.36 + 0.34 * sin(float(beat) * 0.83))
	for side: float in [-1.0, 1.0]:
		var at := point + Vector2(6.0 * side, 4.0).rotated(rotation)
		var curve := PackedVector2Array()
		var center_angle := rotation + side * (0.92 + 3.6 * age)
		var radius := lerpf(34.0, 95.0, 1.0 - exp(-6.3 * age))
		var length := lerpf(1.44, 0.62, smoothstep(0.10, 1.0, t))
		for index in range(12):
			var u := float(index) / 11.0
			var angle := center_angle + side * (u - 0.55) * length
			var reach := radius * (0.73 + 0.40 * u + 0.08 * sin(angle * 4.1 + beat))
			var offset := Vector2.from_angle(angle) * reach * Vector2(1.0, 0.73)
			curve.append(at + offset)
		canvas.draw_polyline(curve, Color(SHADOW, opacity * 0.84), 5.4, true)
		canvas.draw_polyline(curve, Color(color.lerp(PINK, 0.30 if side > 0 else 0.05), opacity * 0.88), 2.0, true)
	for i in range(4):
		var angle := rotation + (i - 1.5) * 0.74
		var hue := VIOLET.lerp(GOLD if i == 2 else BLUE, 0.42)
		_filament(canvas, point, angle, 14.0 + i * 6.0, 155.0 + i * 32.0, age, opacity, hue)


func draw_release(canvas: Node2D, age: float) -> void:
	if age < 0.0 or age > 0.71:
		return
	var opacity := smoothstep(0.0, 0.035, age) * (1.0 - smoothstep(0.19, 0.71, age))
	for field in _fields:
		if field.last_hit < 0.0:
			continue
		var point := canvas.to_local(field.point)
		for i in range(13):
			var turn := float(i) * TAU / 13.0 + float(field.index) * 0.41
			var shade := VIOLET.lerp(BLUE if i % 3 != 1 else PINK, float(i % 4) * 0.24)
			_filament(canvas, point, turn, 37.0 + float(i % 3) * 9.0, 180.0 + float(i % 5) * 48.0,
				age, opacity, shade)


static func _filament(canvas: Node2D, center: Vector2, angle: float, radius: float, speed: float,
		age: float, opacity: float, shade: Color) -> void:
	var head := _flight(center, angle, radius, speed, age)
	var tail := _flight(center, angle, radius, speed, maxf(0.0, age - 0.076))
	if head.distance_squared_to(tail) < 4.0:
		return
	canvas.draw_line(tail, head, Color(shade, opacity * 0.28), 4.5, true)
	Pigment.tapered_line(canvas, tail, head, 1.8, Color(shade.lerp(SILVER, 0.28), opacity * 0.94))


static func _flight(center: Vector2, angle: float, radius: float, speed: float, time: float) -> Vector2:
	var travel := speed * (1.0 - exp(-3.1 * time)) / 3.1
	var axis := Vector2.from_angle(angle + 1.24 * time)
	return center + axis * (radius + travel) * Vector2(1.0, 0.67) + Vector2(0, 57.0 * time * time)
