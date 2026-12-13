extends Sprite2D
const Chamber=preload("res://Pippi/scenes/monsters/main_menu/echo_chamber.png")
const Light=preload("res://Pippi/scenes/monsters/main_menu/blue_hour.gdshader")
var glass:ShaderMaterial
var last_t:=0.
var wall_t:=0.
func _ready():
    centered=false
    texture=Chamber
    texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
    glass=ShaderMaterial.new()
    glass.shader=Light
    material=glass
func drive(t:float,pulse:float,energy:float,dim:float,collapse:float,quiet:float,focus:Vector2):
    if not glass:return
    # The sluice still drips and catches daylight after defeat.
    wall_t+=maxf(.0,t-last_t)
    last_t=t
    glass.set_shader_parameter("tick",wall_t)
    glass.set_shader_parameter("beat",pulse)
    glass.set_shader_parameter("surge",energy)
    glass.set_shader_parameter("dim",dim)
    glass.set_shader_parameter("iris",collapse)
    glass.set_shader_parameter("still",quiet)
    glass.set_shader_parameter("heart",focus/Vector2(1920.,1080.))
