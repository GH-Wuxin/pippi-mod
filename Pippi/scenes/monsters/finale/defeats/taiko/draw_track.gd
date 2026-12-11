extends Node2D

const PATH := "res://Pippi/scenes/monsters/finale/defeats/taiko/"

var _frames: Array
var _textures: Array[Texture2D] = []
var _fps: float
var _frame := 0

func _ready() -> void:
	var track: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(PATH + "motion.json"))
	_frames = track.frames
	_fps = track.fps
	for texture_name in track.textures:
		_textures.append(load(PATH + "textures/" + str(texture_name) + ".png"))

func sample(age: float) -> void:
	var next := mini(int(age * _fps), _frames.size() - 1)
	if next == _frame:
		return
	_frame = next
	queue_redraw()

func _draw() -> void:
	for item in _frames[_frame]:
		draw_set_transform_matrix(Transform2D(Vector2(item[1], item[2]), Vector2(item[3], item[4]), Vector2(item[5], item[6])))
		draw_texture(_textures[int(item[0])], Vector2.ZERO, Color(1, 1, 1, item[7]))
	draw_set_transform_matrix(Transform2D.IDENTITY)
