extends Node2D
const ART="res://Pippi/scenes/monsters/chirou_lab/nagado.png"
var tex:Texture2D
var amplitude := 0.0
var last_beat := -10.0
var played_at := 0.0
func _ready():
	tex=load(ART);texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR
func strike(kind: String):
	last_beat = played_at
	amplitude = 3.7 if kind == "facet" else 2.15 if kind == "don" else 1.2
	queue_redraw()

func advance(clock: float):
	if played_at - last_beat < .32:
		queue_redraw()
	played_at = clock

func _draw():
	if not tex: return
	var elapsed := played_at - last_beat
	var sink := amplitude * sin(43.0*elapsed) * exp(-16.0*elapsed)
	draw_texture_rect(tex,Rect2(-204,-168+sink,142,170-sink),false)
