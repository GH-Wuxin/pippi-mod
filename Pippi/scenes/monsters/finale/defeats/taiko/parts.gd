extends RefCounted
## Shared atlas boundaries for live and falling parts. Exclude neighbouring
## ink from the head socket and the corners above each mechanical leg.
const DIR = "res://Pippi/scenes/monsters/finale/defeats/taiko/textures/"
const OUTLINES = {
	"base_face": [0,6, 282,6, 282,196, 236,211, 201,245, 177,260, 0,260],
	"base_hull": [148,0, 996,0, 996,486, 777,505, 654,508, 518,515,
			408,513, 368,531, 237,510, 148,494],
	"base_shin_0": [0,0, 192,0, 192,133, 0,133],
	"base_shin_1": [34,15, 216,9, 196,38, 246,93, 246,160, 0,160, 0,74, 59,61],
	"base_shin_2": [65,17, 252,17, 252,143, 65,143],
	"base_thigh_1": [16,33, 38,0, 173,0, 203,26, 198,73, 21,73],
	"base_thigh_2": [5,0, 204,0, 204,82, 12,82]
}

var texture: Texture2D
var outline := PackedVector2Array()
var uv := PackedVector2Array()

func _init(id: String) -> void:
	texture = load(DIR + id + ".png")
	if OUTLINES.has(id):
		var coords: Array = OUTLINES[id]
		for j in range(0, coords.size(), 2):
			var point := Vector2(coords[j], coords[j+1])
			outline.append(point)
			uv.append(point / texture.get_size())

func draw(canvas: Node2D, tint: Color) -> void:
	if outline.is_empty():
		canvas.draw_texture(texture, Vector2.ZERO, tint)
	else:
		canvas.draw_polygon(outline, PackedColorArray([tint]), uv, texture)
