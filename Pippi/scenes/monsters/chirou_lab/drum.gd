extends Node2D
const ART="res://Pippi/scenes/monsters/chirou_lab/nagado.png"
var tex:Texture2D
var pulse:=0.
func _ready():
	tex=load(ART);texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR
func _draw():
	if tex:draw_texture_rect(tex,Rect2(-204,-168,142,170),false)
