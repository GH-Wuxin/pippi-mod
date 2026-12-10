extends "res://Pippi/scenes/monsters/ensemble/puppet.gd"

# Opt-in director for the eight Act I ensemble animals only. Shared monster
# painting code is deliberately left intact for other acts and mini-bosses.
const DEFEAT_DETAILS := preload("res://Pippi/images/monsters/ensemble/ensemble_defeat_details.png")
const DEFEAT_CELS := preload("res://Pippi/images/monsters/ensemble/ensemble_defeat_faces.png")
const CEL_SIZE := Vector2(128,116)
const CEL_PADDING := Vector2(1,1)

func draw_frame(actor) -> void:
    if not actor.dead:
        super.draw_frame(actor)
        return
    n=actor
    tex=actor.texture
    clock=actor.clock
    kind=actor.motion
    u=actor.phase()
    if kind in ["bite","snap","down","encore","hop_back","finale_back"]:u=actor.stroke(u,.49)
    dying=actor.death_age if actor.dead else 0.0
    hit=pulse(actor.hit_age,0,.042,.09,.29)
    breath=sin(clock*3.2+actor.seed_phase)
    beat=pulse(u,.58,1.0,1.06,1.73)
    recoil=pulse(u,.0,.48,.52,.99)
    if kind in ["slide","bite","snap","bounce","jump","base","keep","stamp","peck","clap","overhead","down","encore","crash","leap","hop","hop_back","finale","finale_back"]:
        var quick:=kind in ["snap","jump","peck","down","encore","hop","hop_back"]
        beat=Strike.strike(u,.51 if quick else .70,1.74,.085,.93)
        recoil=Strike.wind(u,.39 if quick else .54,.48 if quick else .62)
    travel=V
    anchor=Vector2(0,-92)
    width=70
    var shift := Vector2(hit*12,-hit*6)
    var roll := 9.0*hit
    # Never rotate or squash the complete animal for defeat. Species rigs take
    # over from their actual frozen pose; shadow stays registered to the stage.
    if actor.dead:
        var rest := 1.0-smoothstep(0.0,.12,dying)
        shift *= rest
        roll *= rest
    root=Transform2D.IDENTITY
    oval(Vector2(shift.x,1),Vector2(actor.radius,10),Color(0,0,0,.33))
    root=pose_at(shift,roll)
    paint()
    root=Transform2D.IDENTITY
    if not actor.dead: feedback()
    n.draw_set_transform(V)

# Local seconds from the real fall() signal. Always zero on a live actor.
func defeat_phase(a: float,b: float) -> float:
    return smoothstep(a,b,dying) if n.dead else 0.0

func lift_d(a: float,b: float) -> float:
    if not n.dead or dying<=a or dying>=b:return 0.0
    return sin(PI*(dying-a)/(b-a))

func art_bit(rect: Rect2,at: Transform2D,size: Vector2,alpha: float) -> void:
    if alpha<=.002:return
    n.draw_set_transform_matrix(root*at)
    n.draw_texture_rect_region(DEFEAT_DETAILS,Rect2(-size*.5,size),rect,Color(1,1,1,alpha))

# Two registered inset art cels per facial actor, with a short blend into the
# impact expression, followed by residual motion out of the grimace into
# the shutdown. The living head, all horns, fur, feathers and outer lines
# stay exactly in the normal atlas. Expression overlays do not move pivots.
func death_face(row:int,bounds:Rect2,pivot:Vector2,at:Transform2D,scale:float,strike_by:float,relax_by:float)->void:
    if not n.dead or dying<=.004:return
    n.draw_set_transform_matrix(root*at.scaled_local(Vector2.ONE*scale))
    var shock:=smoothstep(.004,strike_by,dying)
    var soften:=smoothstep(strike_by+.017,relax_by,dying)
    var where:=Rect2(bounds.position-pivot,bounds.size)
    if soften<.9999:
        var cell:=Rect2(Vector2(0,row)*CEL_SIZE+CEL_PADDING,CEL_SIZE-2.*CEL_PADDING)
        n.draw_texture_rect_region(DEFEAT_CELS,where,cell,Color(1,1,1,shock))
    if soften>.0001:
        var cell:=Rect2(Vector2(1,row)*CEL_SIZE+CEL_PADDING,CEL_SIZE-2.*CEL_PADDING)
        n.draw_texture_rect_region(DEFEAT_CELS,where,cell,Color(1,1,1,soften))
