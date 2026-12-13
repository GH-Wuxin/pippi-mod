extends Node2D
## These small areas of the old cutouts belonged to the next layer. Keep
## animation tracks on the original Sprite2D and draw only its own ink.
const OUTLINES := {
	"Art_face_hair": [0,0, 421,0, 421,225, 133,225, 122,207, 114,195,
		106,190, 102,182, 94,187, 86,181, 80,187, 65,182, 0,160],
	"Art_lead_hand": [0,0, 141,0, 141,110, 66,110, 51,92, 38,89, 28,91, 20,87, 13,77, 0,77],
	"Art_support_hand": [0,0, 141,0, 143,49, 153,77, 154,100, 120,102,
		97,108, 79,104, 59,133, 0,133],
	"Art_watch_case": [0,59, 83,56, 81,48, 67,40, 67,22, 81,13, 89,12,
		90,6, 125,6, 125,12, 142,21, 143,42, 125,49, 124,55, 205,59, 205,261, 0,261]
}

func _ready() -> void:
	for id in OUTLINES:
		var layer := find_child(id, true, false) as Sprite2D
		var ink := Polygon2D.new()
		var path := PackedVector2Array()
		var coords: Array = OUTLINES[id]
		for i in range(0, coords.size(), 2):
			path.append(Vector2(coords[i], coords[i+1]))
		ink.texture = layer.texture
		ink.polygon = path
		ink.uv = path
		ink.position = -0.5 * layer.texture.get_size()
		layer.texture = null
		layer.add_child(ink)
