extends RefCounted

enum Sprite { FRAME, LID, PEDAL, GEAR, MICA, SLATE, PAGE, PETAL, BRUSH, FLECKS, CURTAIN, LANTERN, SEAT, TICKET, MIRROR, KEYPAD }

const FOLDER := "res://Pippi/images/vfx/skill/"
const SHEETS := ["dealer.png", "combat.png", "props.png"]
const SHEET_FOR := [0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2]
const CELLS := [
	Rect2i(19, 122, 587, 439), Rect2i(647, 236, 590, 219), Rect2i(24, 874, 580, 183), Rect2i(720, 708, 452, 448),
	Rect2i(78, 62, 286, 550), Rect2i(429, 236, 402, 250), Rect2i(906, 129, 290, 399),
	Rect2i(74, 751, 263, 349), Rect2i(432, 809, 396, 214), Rect2i(887, 767, 327, 297),
	Rect2i(36, 38, 452, 494), Rect2i(610, 15, 304, 509), Rect2i(1005, 172, 501, 313),
	Rect2i(32, 635, 455, 329), Rect2i(576, 535, 348, 453), Rect2i(985, 638, 539, 320),
]
static var _textures: Array[Texture2D] = []
static var _attempted := PackedByteArray()

static func get_sheet(sprite_id: int) -> Texture2D:
	var index: int = SHEET_FOR[sprite_id]
	if _textures.is_empty():
		_textures.resize(SHEETS.size())
		_attempted.resize(SHEETS.size())
	if _attempted[index] == 0:
		_attempted[index] = 1
		var path: String = FOLDER + SHEETS[index]
		if ResourceLoader.exists(path, "Texture2D"):
			_textures[index] = load(path) as Texture2D
		elif FileAccess.file_exists(path):
			# Raw PNGs can also be loaded from a local test pack.
			var image := Image.load_from_file(path)
			if image != null and not image.is_empty():
				_textures[index] = ImageTexture.create_from_image(image)
	return _textures[index]
