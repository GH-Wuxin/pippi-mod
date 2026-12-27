extends Control

# Only listens to the performing character. No NextMove, aiming/hover, RNG,
# game timers, damage callbacks or clickable children are introduced here.
const Glass = preload("res://Pippi/scenes/monsters/main_menu/behind_glass.gd")
const Score = preload("res://Pippi/scenes/monsters/main_menu/glass_score.gd")
const ART := Vector2(1920.,1080.)
const MARKS := [Vector2(956.,540.), Vector2(1003.,149.), Vector2(1077.,500.), Vector2(875.,135.)]
var score = Score.new()
var sky: Sprite2D
var actor: Node2D
var fit := 1.
var off := Vector2.ZERO
var deck := Rect2(Vector2.ZERO,ART)
var elapsed := 0.
var search := 0.
var focus := Vector2(1331.,555.)
var pulse := 0.
var opening := 0.
var intro := -2.
var energy := 0.
var click := 0.
var quiet := 0.
var departure := 0.
var death := -1.
# One detent per encounter. Wind-up previews a turn of the switch;
# only a completed Options commits it. The iris has its own linkage.
var shutters_latched := false
var raising := false
var dim := 0.
var collapse := 0.
var rail := 0.
var ball := 0.
var track := 0.
var play_u := 0.
# A stencil of the exact wall groove is cast between the seal and its target.
# Only the deliberate strike snapshots targets; hovering can't draw a chart.
var jump_time:=0.
var cast_origin:=Vector2.ZERO
var cast_marks:=PackedVector2Array()
var reversed := false
var play_revision := -1
var revision := 0
var knot: Vector2 = MARKS[0]
var play_knot: Vector2 = MARKS[0]
var source_knot: Vector2 = MARKS[0]
var target_knot: Vector2 = MARKS[0]
var mode := -1
var active := false
var last_ticket := 0
var beat_no := 0
var beat_count := 0
var land_age := 15.
var cmd_age := 15.
var progress := 0.
var flash := 0.
var meter := 0.
var scale_dial := 1.
var score_scale := 1.
var score_off := Vector2.ZERO
var tap_age := 12.
var snap := 0.
var hold := 0.
var prev_beat := 0.
var flare_age := 5.
var seat:=Vector2(1440.,580.)
var seal_span:=1.
var got_anchor:=false
const Plate=preload("res://Pippi/scenes/monsters/stage_plate.gd")
var mount:Plate
var chart:Plate
var cues:=Node2D.new()
var baked_knot:=Vector2.INF
var baked_light:=Vector2.ZERO
var water_age:=0.
var moving_path:=false

func draw_mount(canvas:Node2D):
    score.paint(self,Score.Part.MOUNT,canvas)

func draw_chart(canvas:Node2D):
    score.paint(self,Score.Part.PADS if moving_path else Score.Part.CHART,canvas)

func draw_cues():
    score.paint(self,Score.Part.CUES,cues)

func update_plates(dt:float):
    # Play and Edit move the track behind the pads and the lights in front.
    # Fold the track back into the same plate as soon as it settles.
    var moving:=death<0. and (ball>.001 or rail>.001)
    var changed:=moving_path!=moving
    moving_path=moving
    mount.visible=death<0. and collapse<=.001
    mount.position=off+seat*fit
    mount.scale=Vector2.ONE*seal_span*fit/Plate.DENSITY
    cues.visible=moving
    if moving:cues.queue_redraw()
    chart.visible=death<0.
    if chart.visible:
        chart.position=off+score_off*fit
        chart.scale=Vector2.ONE*score_scale*fit/Plate.DENSITY
        # Sample the faint brass tint in steps. The moving shutters and
        # iris still use the exact position on every frame.
        var light:=Vector2(dim,collapse).snapped(Vector2(.125,.125))
        if changed or (not moving and baked_knot!=knot) or light!=baked_light:
            baked_knot=knot
            baked_light=light
            chart.refresh()
    water_age+=dt
    if moving or changed or not mount.visible or active or water_age>=1./24.:
        water_age=fmod(water_age,1./24.)
        queue_redraw()

func _ready():
    mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_to_group("pippi_osu_backstage")
    sky = Glass.new()
    sky.name = "BackGlass"
    sky.centered = false
    sky.z_index = -1
    add_child(sky)
    mount=Plate.new(Rect2(-220,-188,530,380),draw_mount)
    chart=Plate.new(Rect2(494,58,704,559),draw_chart)
    add_child(mount)
    add_child(chart)
    add_child(cues)
    cues.draw.connect(draw_cues)
    mount.hide()
    chart.hide()
    # After the actor advances, but before drawing. A multi-hit callback can
    # directly replace hit1 with hit2; the final contact remains authoritative.
    process_priority = 12
    get_viewport().size_changed.connect(frame_stage)
    frame_stage()
    frame_stage.call_deferred()

func frame_stage():
    if not is_inside_tree(): return
    var screen := get_viewport_rect()
    var inv := get_global_transform_with_canvas().affine_inverse()
    var field := Rect2(inv*screen.position,inv*screen.end-inv*screen.position).abs()
    if field.size.x < 2. or field.size.y < 2.: return
    fit = maxf(field.size.x/ART.x,field.size.y/ART.y)*1.012
    off = field.get_center()-ART*.5*fit
    deck = Rect2((field.position-off)/fit,field.size/fit)
    sky.position = off
    sky.scale = Vector2.ONE*fit*maxf(ART.x/sky.texture.get_width(),ART.y/sky.texture.get_height())
    scale_dial = minf(deck.size.x/1920.,deck.size.y/1080.)*1.012
    score_scale = clampf(scale_dial,.56,1.)
    score_off = Vector2(deck.position.x+deck.size.x*.455,deck.position.y+deck.size.y*.302)-Vector2(855.,307.)*score_scale
    got_anchor=false
    queue_redraw()

func begin_cue(name_of_move:String):
    # A click is only a short generic attack, not a new Edit or Play.
    if name_of_move == "click":
        tap_age = 0.
        return
    var new_mode := -1
    match name_of_move:
        "hit1","hit2","hit3": new_mode = 0
        "edit": new_mode = 1
        "options": new_mode = 2
        "exit_hit": new_mode = 3
    if new_mode < 0: return
    var new_sequence := beat_no <= 1 or mode != new_mode
    mode = new_mode
    if new_sequence:
        cmd_age = 0.
        if mode == 2: raising = shutters_latched
        if mode == 1:
            source_knot = knot
            target_knot = MARKS[(revision+1)%MARKS.size()]
        if mode == 0:
            var basis:=get_global_transform_with_canvas().affine_inverse()*actor.get_global_transform_with_canvas()
            cast_origin=(basis*Vector2(-265.,-186.)-off)/fit
            cast_marks.clear()
            var targets:PackedVector2Array=actor.get("targets")
            for point in targets:
                cast_marks.append((basis*(point+Vector2(79.,-4.))-off)/fit)
            jump_time=0.
            play_revision = revision
            play_knot = knot
            reversed = false
    active = true
    land_age = 0.

func land():
    if not active: return
    active = false
    land_age = 0.
    if mode == 2:
        shutters_latched = not raising
    if mode == 1:
        # Single source of truth: the next Play consumes this exact point.
        revision += 1
        knot = target_knot
    if mode == 0:
        if beat_no >= beat_count:
            play_u = 2.
            reversed = true
    snap = 1.
    flare_age = 0.

func release_actor(a:Node2D):
    # Instant death may remove the actor before the next process tick.
    # Use the same visual finish even if no further actor sample arrives.
    if a==actor:
        if a.get("dead"):
            death=maxf(maxf(death,a.get("death_age")),0.)
            active=false
        actor=null

func observe(dt:float):
    if not is_instance_valid(actor) or not actor.is_inside_tree():
        search -= dt
        if search <= 0. and death < 0.:
            for a in get_tree().get_nodes_in_group("pippi_osu_performer"):
                if a.get_viewport() == get_viewport() and a.is_visible_in_tree():
                    actor = a
                    a.tree_exiting.connect(release_actor.bind(a),CONNECT_ONE_SHOT)
                    break
            search = .08
        return
    var is_dead:bool = actor.get("dead")
    # Transform through the real BaseLib canvas so the spill light follows the
    # live cookie, including the left shift during the native menu opening.
    intro = actor.get("intro")
    opening = smoothstep(-.10,.45,intro)
    var age:float = actor.get("death_age")
    var u:float = actor.call("phase")
    var kind:String = actor.get("motion")
    var body_u:float = actor.call("body_phase",u) if kind != "idle" else 0.
    var slam := smoothstep(.58,1.,body_u)*(1.-smoothstep(1.09,1.91,body_u)) if kind == "exit_hit" else 0.
    var spread := smoothstep(.42,1.05,intro)*(1.-smoothstep(.63,1.24,age))*(1.-slam)
    var basis := get_global_transform_with_canvas().affine_inverse()*actor.get_global_transform_with_canvas()
    var anchor := (basis*Vector2(-109.*spread,-185.+3.*sin(float(actor.get("clock"))*2.14))-off)/fit
    if anchor.is_finite():
        focus = anchor
        var home:Vector2 = (basis*Vector2(0.,-159.)-off)/fit
        if not got_anchor or home.distance_to(seat)>36.:
            seat = home
            seal_span = clampf(basis.get_scale().x/fit,.50,1.65)
            got_anchor = true
    scale_dial = clampf(basis.get_scale().x/fit,.50,1.65)
    var beat:float = actor.get("beat")
    pulse = exp(-beat*7.0)*smoothstep(0.,.052,beat)
    prev_beat = beat
    energy = actor.get("energy")
    click = exp(-float(actor.get("click_age"))*3.8)
    if is_dead:
        death = maxf(death,age)
        active = false
        return
    var tid:int = actor.get("ticket")
    if tid != last_ticket:
        last_ticket = tid
        beat_no = int(actor.get("beat_no"))
        beat_count = int(actor.get("beat_count"))
        begin_cue(kind)
    if not active: return
    progress = clampf(u,0.,1.)
    if mode == 0:
        # On the brief second/third beats the path is already fully drawn.
        # The first contact reaches the reverse arrow. The last reaches head.
        jump_time=progress if beat_no<=1 else 1.
        if beat_count <= 1:
            play_u = 2.*smoothstep(.535,1.,progress)
        elif beat_no == 1:
            play_u = smoothstep(.535,1.,progress)
        else:
            play_u = 1.+(float(beat_no-2)+progress)/float(maxi(1,beat_count-1))
        # Winding-up reaches its last sample one frame before the combat
        # callback. Keep a short lead out, only contact closes the distance.
        if beat_no>=beat_count and not actor.get("landed"):play_u=minf(1.949,play_u)
    elif mode == 1:
        var f := smoothstep(.13,.95,progress)
        knot = source_knot.lerp(target_knot,f)
    if actor.get("landed") and actor.get("echo") == kind:
        progress = 1.
        land()

func _process(dt:float):
    elapsed += dt
    cmd_age += dt
    tap_age += dt
    flare_age += dt
    if not active: land_age += dt
    snap *= exp(-dt*6.)
    if death >= 0.: death += dt
    observe(dt)
    var v := progress if active else 1.
    var tail := land_age if not active else 0.
    var on := opening*(1.-smoothstep(.20,1.04,death))
    var grow := smoothstep(.0,.16,cmd_age)
    hold = grow*(1.-smoothstep(.39,1.54,tail))*on
    # The knob's momentary cue can fade. Neither its fade nor the next
    # Play, Edit or non-lethal Exit may undo the last switch setting.
    var slide := smoothstep(.07,.92,v) if mode == 2 else 0.
    var knob := slide*(1.-smoothstep(.38,1.26,tail))*on
    dim = 1. if shutters_latched else 0.
    if mode == 2 and active: dim = 1.-slide if raising else slide
    dim *= 1.-smoothstep(1.56,2.12,death)
    if is_instance_valid(actor):
        var paint = actor.get("art")
        if paint:
            # Drive both the enamel indicator and the shutters from ONE
            # continuous value, including fast mode and the contact frame.
            paint.shutter = dim
            paint.to_daylight = raising
    rail = smoothstep(0.,.21,v)*(1.-smoothstep(.66,1.45,tail))*on if mode == 1 else 0.
    var iris := 0.
    if mode == 3:
        var close_u := 1. if beat_no>1 else v
        iris = smoothstep(.04,.985,close_u)*(1.-smoothstep(.15,1.23,tail))
    if death >= 0.:
        iris = maxf(iris*(1.-smoothstep(0.,.3,death)),smoothstep(.42,1.60,death)*(1.-smoothstep(1.65,2.12,death)))
    collapse = iris
    quiet = smoothstep(1.55,2.13,death)
    departure = quiet
    ball = (1.-smoothstep(.11,.49,tail))*on if mode == 0 else 0.
    track = maxf(hold,maxf(knob,rail)) if mode in [0,1,2] else 0.
    flash = clampf(maxf(snap,maxf(exp(-tap_age*4.),click))*(1.-quiet),0.,1.)
    meter = clampf((.24+.38*pulse+.34*energy+.48*flash)*on,0.,1.)
    sky.drive(elapsed,pulse*on,clampf(energy*.6+flash*.75,0.,1.)*on,dim,collapse,quiet,focus)
    update_plates(dt)

func _draw():
    if not sky or not is_inside_tree():return
    score.paint(self)