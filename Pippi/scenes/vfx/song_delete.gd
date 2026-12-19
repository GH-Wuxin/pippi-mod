extends Node2D

const MAPS = preload("res://Pippi/scenes/vfx/song_catalog.gd").MAPS
const PANEL = preload("res://Pippi/images/vfx/song_delete/menu-button-background.png")
const CURSOR = preload("res://Pippi/images/vfx/song_delete/cursor.png")
const TRAIL = preload("res://Pippi/images/vfx/song_delete/cursortrail.png")
const STAR = preload("res://Pippi/images/vfx/song_delete/star.png")
const CUES = [preload("res://Pippi/audio/monsters/main_menu/slide.wav"),
    preload("res://Pippi/audio/monsters/main_menu/select.wav"),
    preload("res://Pippi/audio/monsters/main_menu/close.wav")]
const TIMES = [.066, .417, .480]
const GAINS = [.76, .84, 1.08]
const WHITE = Color.WHITE
const PINK = Color("ff619f")
var songs: Array = []
var covers: Array[Texture2D] = []
var elapsed := 0.0
var speed := 1.0
var vanish := false
var cue := 0
var audio_bus: StringName
var destination := Vector2.ZERO
var start_delta := Vector2.ZERO
var rng := RandomNumberGenerator.new()
var sparks: Array[Vector4] = []
var quiet := false
var font: Font

func begin(key: String, title: String, portrait: Texture2D, origin: Vector2, exhaust: Vector2,
        light: bool, bus: String, rate: float, visual_seed: int, overlapping: bool):
    rng.seed = visual_seed
    speed = rate
    vanish = light
    audio_bus = bus
    quiet = overlapping
    font = ThemeDB.fallback_font
    var bounds: Rect2 = get_parent().get_global_rect()
    if bounds.size.x < 320 or bounds.size.y < 240:
        bounds = get_viewport_rect()
    var k := clampf(minf(bounds.size.x / 1920.0, bounds.size.y / 1080.0), .35, 1.25) * .74
    global_position = origin.clamp(bounds.position + Vector2(540, 255) * k, bounds.end - Vector2(560, 255) * k)
    scale = Vector2.ONE * k
    start_delta = to_local(origin)
    destination = to_local(exhaust)
    songs.append(MAPS.get(key, [title, "", "", 0.0]))
    covers.append(portrait)
    # Draw without replacement from the installed charts. Never touch the run RNG.
    var pool := MAPS.keys()
    pool.erase(key)
    while songs.size() < 3 and not pool.is_empty():
        var side: String = pool.pop_at(rng.randi_range(0, pool.size()-1))
        var path := "res://Pippi/images/card_portraits/" + side + ".png"
        if not ResourceLoader.exists(path): continue
        var art := load(path) as Texture2D
        if art == null: continue
        songs.append(MAPS[side])
        covers.append(art)
    for i in 39:
        sparks.append(Vector4(rng.randf_range(-310,350), rng.randf_range(-66,66),
            rng.randf_range(130,550), rng.randf_range(-140,140)))
    queue_redraw()

func _process(delta: float):
    elapsed += delta * speed
    if elapsed > 1.04:
        queue_free()
        return
    while cue < 3 and elapsed >= TIMES[cue]:
        if not quiet or cue == 1:
            var player := AudioStreamPlayer.new()
            player.stream = CUES[cue]
            player.bus = audio_bus
            player.volume_db = linear_to_db(GAINS[cue] * (.42 if quiet else 1.0))
            player.pitch_scale = minf(1.2, speed)
            add_child(player)
            player.play()
        cue += 1
    queue_redraw()

func _photo(pic: Texture2D, rect: Rect2, alpha: float):
    var size := pic.get_size()
    var src := rect.size * minf(size.x/rect.size.x, size.y/rect.size.y)
    draw_texture_rect_region(pic, rect, Rect2((size-src)*.5,src), Color(1,1,1,alpha))

func _text(s: String, y: float, size: int, alpha: float, bold := false):
    if s.is_empty(): return
    var pos := Vector2(-257,y)
    var px := size
    while px > 17 and font.get_string_size(s,HORIZONTAL_ALIGNMENT_LEFT,-1,px).x > 690:
        px -= 1
    draw_string_outline(font,pos,s,HORIZONTAL_ALIGNMENT_LEFT,686,px,4,Color(.07,.02,.07,alpha*.75))
    draw_string(font,pos,s,HORIZONTAL_ALIGNMENT_LEFT,686,px,Color(1,1,1,alpha))
    if bold: draw_string(font,pos+Vector2(.9,0),s,HORIZONTAL_ALIGNMENT_LEFT,686,px,Color(1,1,1,alpha))

func _row(index: int, at: Vector2, alpha: float, fold := 1.0, red := 0.0, press := 0.0, drive := 0.0):
    if index >= songs.size() or alpha <= .002: return
    var data: Array = songs[index]
    var half := Vector2(lerpf(182,465,fold),lerpf(249,70,fold))
    draw_set_transform(at,-.023*drive,Vector2(1.0-.03*press+.075*sin(drive*PI),1.0-.06*press-.44*drive))
    var rect := Rect2(-half,2*half)
    var img := Rect2(-half,Vector2(lerpf(364,183,fold),half.y*2))
    draw_texture_rect_region(PANEL,rect,Rect2(9,21,568,86),Color(1,1,1,alpha))
    _photo(covers[index],img,alpha)
    draw_rect(rect,Color(.04,.016,.06,alpha*(.22 if index==0 else .39)))
    if red>0: draw_rect(rect,Color(1,.036,.16,red*alpha*.64))
    draw_line(Vector2(-half.x,-half.y),Vector2(half.x,-half.y),Color(1,1,1,.24*alpha),1.4)
    draw_line(Vector2(-half.x,half.y),half,Color(1,1,1,.24*alpha),1.4)
    var a := alpha*smoothstep(.55,.97,fold)
    if a <= .001: return
    _text(data[0],-30 if data[1] else 12,34,a)
    _text(data[1],-3,24,a)
    _text(data[2],24,24,a,true)
    for i in 10:
        if data[3] <= 0.0: break
        var v: float = data[3]-i
        var d := smoothstep(.58+i*.023,.75+i*.023,fold)*(24.0+i*.86 if v>=1 else maxf(11,v*30) if v>0 else 14.0)
        var p := Vector2(-241+i*43,48)
        draw_texture_rect(STAR,Rect2(p-Vector2.ONE*d*.5,Vector2.ONE*d),false,Color(1,1,1,a*(1.0 if v>0 else .25)))

func _pointer(t: float) -> Vector2:
    var q := smoothstep(.181,.355,t)
    var f := smoothstep(.353,.546,t)
    return Vector2(-493+706*q-40*sin(f*PI)+217*f*f,132-149*q-63*sin(q*PI)+17*sin(q*TAU)+32*sin(f*TAU)-81*f)

func _draw():
    if songs.is_empty(): return
    var t := elapsed-.066
    var fold := smoothstep(.032,.18,t)
    var snap := smoothstep(.435,.622,t)
    var show := smoothstep(.119,.206,t)
    var opacity := show*(1.0-smoothstep(.498,.711,t))
    if opacity>.001:
        var x := 119+(1-show)*121
        _row(1,Vector2(x+11*snap,-143*show+9*snap),opacity*.64*(1-.57*snap))
        _row(2,Vector2(x-136*snap,143*show-143*snap),opacity*(.64+.29*snap))
    var q := clampf((t-.416)/.138,0,1)
    var drive := pow(q,2.16)
    var press := smoothstep(.354,.378,t)*(1.0-smoothstep(.378,.446,t))
    var center := start_delta*(1-fold)+Vector2(1160*drive-44*smoothstep(.355,.420,t),-14*drive)
    _row(0,center,smoothstep(.025,.108,t)*(1.0-smoothstep(.486,.555,t)),fold,smoothstep(.349,.367,t),press,drive)
    draw_set_transform(Vector2.ZERO)
    if t>.35 and t<.84:
        var f := smoothstep(.35,.84,t)
        for i in sparks.size():
            var s := sparks[i]
            var p := Vector2(s.x,s.y)+Vector2(s.z,s.w)*f
            var a := (1-f)*smoothstep(.35,.405,t)
            var col := WHITE if i%3==0 else PINK
            var side := Vector2.from_angle(i*1.73+f*4.0)*(4+i%9)
            draw_colored_polygon(PackedVector2Array([p+side,p+side.rotated(2.094),p+side.rotated(4.189)]),Color(col,a))
            if i%4==0: draw_line(p,p+Vector2(360,-8),Color(col,a*.34),1.6,true)
    if t>.18 and t<.58:
        var a := smoothstep(.181,.211,t)*(1.0-smoothstep(.483,.57,t))
        for i in 22:
            var f := float(i)/22.0
            var p := _pointer(t-.066*(1-f))
            draw_texture_rect(TRAIL,Rect2(p-Vector2.ONE*26,Vector2.ONE*52),false,Color(1,1,1,f*a*.65))
        var d := 182-36*press
        draw_texture_rect(CURSOR,Rect2(_pointer(t)-Vector2.ONE*d*.5,Vector2.ONE*d),false,Color(1,1,1,a))
    if not vanish and t>.46 and t<.9:
        var f := smoothstep(.46,.9,t)
        var p := Vector2(240,0).lerp(destination,f)+Vector2(92,-170)*sin(f*PI)
        var d := 17.0*(1-f)
        draw_colored_polygon(PackedVector2Array([p+Vector2(d,0),p+Vector2(-d,d),p+Vector2(-d,-d)]),PINK)
