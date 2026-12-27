extends Sprite2D
## Rasterize a fixed set of vector commands on the GPU. The plate stays in
## design coordinates and inherits stage parallax, zoom and visibility.
const DENSITY := 1.5
var _view := SubViewport.new()
var canvas := Node2D.new()

func _init(bounds: Rect2, painter: Callable):
	centered = false
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	var blend := CanvasItemMaterial.new()
	blend.blend_mode = CanvasItemMaterial.BLEND_MODE_PREMULT_ALPHA
	material = blend
	offset = bounds.position * DENSITY
	scale = Vector2.ONE / DENSITY
	_view.size = Vector2i((bounds.size * DENSITY).ceil())
	_view.disable_3d = true
	_view.transparent_bg = true
	_view.gui_disable_input = true
	_view.render_target_update_mode = SubViewport.UPDATE_ONCE
	canvas.position = -offset
	canvas.scale = Vector2.ONE * DENSITY
	canvas.draw.connect(painter.bind(canvas))
	add_child(_view)
	_view.add_child(canvas)
	texture = _view.get_texture()

func refresh():
	canvas.queue_redraw()
	_view.render_target_update_mode = SubViewport.UPDATE_ONCE

# Small, animated specks can share one radial mask. A row of tinted quads
# batches together and keeps a soft edge without tessellating each speck.
static var _speck: GradientTexture2D

static func speck(target: CanvasItem, center: Vector2, radius: float, tint: Color) -> void:
	if tint.a < .003 or radius < .03: return
	if _speck == null:
		_speck = GradientTexture2D.new()
		_speck.width = 64
		_speck.height = 64
		_speck.fill = GradientTexture2D.FILL_RADIAL
		_speck.fill_from = Vector2(.5,.5)
		_speck.fill_to = Vector2(1,.5)
		_speck.gradient = Gradient.new()
		_speck.gradient.offsets = PackedFloat32Array([.0,.74,1.0])
		_speck.gradient.colors = PackedColorArray([Color.WHITE,Color.WHITE,Color(1,1,1,0)])
	var span := Vector2.ONE * (radius / .87)
	target.draw_texture_rect(_speck, Rect2(center-span,span*2.0), false, tint)
