extends Node2D

const Keyboard = preload("res://Pippi/audio/vfx/command_delete.wav")
const Chime = preload("res://Pippi/audio/vfx/deck_remove.wav")
const DeckLock = preload("res://Pippi/scenes/vfx/deck_lock.gd")
const GLYPHS = [
	[0,0,0,0,0,12,12], # .
	[0,0,4,0,0,4,0], # :
	[0,0,0,14,0,0,0], # -
	[0,4,4,31,4,4,0], # +
	[0,0,31,0,31,0,0], # =
	[4,12,4,4,4,4,14], # 1
	[0,17,10,4,10,17,0], # x
	[14,17,19,21,25,17,14], # 0
	[10,31,10,10,31,10,10], # #
	[17,10,31,14,31,10,17], # *
	[14,17,23,21,23,16,15], # @
	[14,31,27,31,27,31,14]
]


static var glyphs: ImageTexture
static var mono: SystemFont
static var chinese: SystemFont
var is_purge := false
var card_title := ""
var elapsed := 0.0
var duration := 0.0
var rate := 1.0
var deck_lock: Node2D
var face: Sprite2D
var sound: AudioStreamPlayer

static func glyph_table() -> ImageTexture:
	var atlas = Image.create(72,8,false,Image.FORMAT_RGBA8)
	atlas.fill(Color.BLACK)
	for k in GLYPHS.size():
		for y in 7:
			for x in 5:
				if int(GLYPHS[k][y]) & (16 >> x):
					atlas.set_pixel(k*6+x,y,Color.WHITE)
	return ImageTexture.create_from_image(atlas)


static func terminal_font(italic := false) -> SystemFont:
	var font := SystemFont.new()
	font.font_names = PackedStringArray(["Consolas","Cascadia Mono","Menlo","DejaVu Sans Mono","Liberation Mono","monospace"])
	font.font_weight = 700
	font.font_italic = italic
	return font

func begin(tex: Texture2D, title: String, origin: Vector2, deck: Vector2, bus: String, speed: float, overlapping: bool, warm_only := false):
	if glyphs == null: glyphs = glyph_table()
	if mono == null:
		mono = terminal_font()
		chinese = SystemFont.new()
		chinese.font_names = PackedStringArray(["Microsoft YaHei","PingFang SC","Noto Sans CJK SC","WenQuanYi Micro Hei"])
		chinese.font_weight = 700
		mono.fallbacks = [chinese]
	var bounds: Rect2 = get_parent().get_global_rect()
	if bounds.size.x < 320 or bounds.size.y < 240: bounds = get_viewport_rect()
	var k := clampf(minf(bounds.size.x / 1920., bounds.size.y / 1080.), .35, 1.25)
	var pad := Vector2(285, 203) * k
	global_position = origin.clamp(bounds.position + pad, bounds.end - pad)
	scale = Vector2.ONE * k
	rate = speed
	card_title = title.replace("\n"," ").replace("\r","").replace('"','’')
	if card_title.length() > 28: card_title = card_title.left(18) + "…" + card_title.right(8)
	setup(tex, card_title)
	if is_purge and deck != Vector2.ZERO:
		deck_lock = DeckLock.new()
		add_child(deck_lock)
		deck_lock.global_position = deck
		deck_lock.halo = get("halo_tex")
	set_process(false)
	if warm_only:
		sample(.195)
		return
	sample(0.0)
	sound = AudioStreamPlayer.new()
	sound.bus = bus
	sound.stream = Chime if is_purge else Keyboard
	sound.pitch_scale = speed
	sound.volume_db = -10.0 if overlapping else -4.0
	add_child(sound)
	# Do not bill scene loading, offscreen card rendering or the first
	# shader compilation to this effect's playback clock.
	if DisplayServer.get_name() == "headless": set_process(true)
	else: RenderingServer.frame_post_draw.connect(_first_draw, CONNECT_ONE_SHOT)

func _first_draw():
	if not is_inside_tree(): return
	sound.play()
	set_process(true)

func setup(_tex: Texture2D, _title: String):
	pass

func sample(_t: float):
	pass

func _process(delta: float):
	var step := minf(delta * rate, .05)
	elapsed += step
	if delta * rate > .08 and sound.playing:
		sound.seek(elapsed)
	sample(elapsed)
	if deck_lock != null: deck_lock.sample(elapsed)
	# The last chime decays after the display clears.
	if elapsed >= duration: queue_free()
