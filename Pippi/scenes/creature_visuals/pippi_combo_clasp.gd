extends Node2D

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
# Follow the painted crack, so both halves fit together before the rescue fires.
const FRACTURE := [Vector2(0.57, 0), Vector2(0.47, 0.25), Vector2(0.54, 0.38),
	Vector2(0.45, 0.54), Vector2(0.53, 0.68), Vector2(0.48, 1.0)]

var _presence := 0.0
var _split := 0.0


func hold(presence: float, split: float) -> void:
	_presence = presence
	_split = split
	visible = presence > 0.004 or split > 0.004
	if visible:
		queue_redraw()


func _draw() -> void:
	if _split <= 0.004:
		Art.stamp(self, &"BrokenHeart", Vector2.ZERO, Vector2(19, 17), 0.0, _presence)
		return
	var t := 1.0 - _split
	var size := Vector2(19, 17) * (1.0 + 0.80 * smoothstep(0.0, 0.26, t))
	var heart := Art.region(&"BrokenHeart")
	for side in [-1.0, 1.0]:
		var edge := 0.0 if side < 0.0 else 1.0
		var corners := FRACTURE.duplicate()
		corners.append(Vector2(edge, 1))
		corners.append(Vector2(edge, 0))
		var points := PackedVector2Array()
		var uv := PackedVector2Array()
		var offset := Vector2(side * 63 * (1.0 - pow(1.0 - t, 2.0)), -94 * t + 156 * t * t)
		for corner: Vector2 in corners:
			points.append(offset + ((corner - Vector2(0.5, 0.5)) * size).rotated(side * t * 1.8))
			uv.append((heart.region.position + heart.region.size * corner) / heart.atlas.get_size())
		draw_polygon(points, PackedColorArray([Color(Color.WHITE, 1.0 - smoothstep(0.52, 1.0, t))]), uv, heart.atlas)
	Art.stamp(self, &"GoldDust", Vector2.ZERO, Vector2.ONE * (27 + 97 * t), 0.3 * t, sin(PI * t))
