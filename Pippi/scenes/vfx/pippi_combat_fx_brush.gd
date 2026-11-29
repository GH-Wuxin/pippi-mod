extends RefCounted

const MASK := preload("res://Pippi/scenes/vfx/pippi_combat_fx_mask.gdshader")
const DUST := "res://images/vfx/common/common_round_smoke_a.png"
const GROUND_DUST := "res://images/vfx/common/common_horizontal_smoke.png"
const SLASH := "res://images/vfx/slash/slash_quick_flat.png"

static var _textures: Dictionary = {}
static var _material: ShaderMaterial


static func prepare(canvas: CanvasItem) -> void:
	if _material == null:
		_material = ShaderMaterial.new()
		_material.shader = MASK
	canvas.material = _material


static func texture(path: String) -> Texture2D:
	if not _textures.has(path):
		_textures[path] = load(path) if ResourceLoader.exists(path) else null
	return _textures[path] as Texture2D


static func stamp(canvas: CanvasItem, bitmap: Texture2D, at: Vector2, size: Vector2, tint: Color,
		angle := 0.0, frame := -1) -> void:
	if bitmap == null or tint.a <= 0.0:
		return
	canvas.draw_set_transform(at, angle)
	var bounds := Rect2(-size * 0.5, size)
	if frame < 0:
		canvas.draw_texture_rect(bitmap, bounds, false, tint)
	else:
		var tile := bitmap.get_size() * 0.5
		var origin := tile * Vector2(frame % 2, floori(frame * 0.5))
		canvas.draw_texture_rect_region(bitmap, bounds, Rect2(origin, tile), tint)
	canvas.draw_set_transform(Vector2.ZERO)
