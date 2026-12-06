extends Node2D

const Strike=preload("res://Pippi/scenes/monsters/strike_motion.gd")

# The two painted sheets share a pivot on the face of the shell. Each entry
# records the source rectangle, centre of the numbered disc and its Y radius.
const SHEETS := [
    preload("res://Pippi/images/monsters/approach_bug/actions.png"),
    preload("res://Pippi/images/monsters/approach_bug/transitions.png"),
]
const BugAudio := preload("res://Pippi/scenes/monsters/approach_bug_audio.gd")
enum Pose { STAND, RISE, LOW, JAB, LEAP, LAND, ROLL, HIT, BROKEN,
    SQUINT, BLINK, ALERT, REAR, FOLD, CURL, LAUNCH, TIP, DOWN }
const CEL := [
    [Rect2(36,53,330,337), Vector2(248,189), 102.0],
    [Rect2(440,40,327,347), Vector2(650,176), 100.0],
    [Rect2(852,81,349,305), Vector2(1081,216), 101.0],
    [Rect2(14,459,368,331), Vector2(257,593), 100.0],
    [Rect2(406,424,407,349), Vector2(667,559), 101.0],
    [Rect2(859,474,377,322), Vector2(1085,608), 100.0],
    [Rect2(41,893,324,311), Vector2(242,1041), 109.0],
    [Rect2(427,851,379,360), Vector2(686,994), 103.0],
    [Rect2(837,903,388,309), Vector2(1090,1091), 97.0],
    [Rect2(31,52,336,340), Vector2(248,188), 101.0],
    [Rect2(434,40,335,351), Vector2(651,176), 100.0],
    [Rect2(857,81,344,310), Vector2(1081,212), 97.0],
    [Rect2(55,460,342,326), Vector2(284,594), 98.0],
    [Rect2(461,469,323,317), Vector2(663,605), 101.0],
    [Rect2(908,489,292,298), Vector2(1075,624), 101.0],
    [Rect2(23,882,344,323), Vector2(235,1022), 104.0],
    [Rect2(452,852,349,336), Vector2(682,1034), 100.0],
    [Rect2(841,910,385,305), Vector2(1090,1093), 96.0],
]
const PINK := Color("ff78ab")
const CREAM := Color("fff2cf")
const INK := Color("32142f")
const HOME := Vector2(20, -100)
const IMPACT := {"tap": 0.27, "close": 0.50, "perfect": 0.46}
const END := {"tap": 0.58, "close": 0.76, "perfect": 0.93}
var number := 1
var sound := BugAudio.new()
var ticket := 0
var motion := "idle"
var clock := 0.0
var age := 0.0
var pace := 1.0
var landed := false
var charged := false
var hit_age := 9.0
var burst_age := 9.0
var burst_kind := ""
var targets := PackedVector2Array()
var travel := -145.0
var lift := 0.0
var death_from := HOME
var shell := HOME
var tilt := 0.0
var pose := Pose.STAND
var halo := 1.46
var shadow_x := 0.0
var elevation := 0.0
var opacity := 1.0
var numeral := 1.0

func _init() -> void:
    add_child(sound)

func setup(index: int, audio_bus: String) -> void:
    number = index
    sound.setup(index, audio_bus)
    queue_redraw()

func begin_move(kind: String, points: PackedVector2Array, fast: bool) -> int:
    if motion == "dead":
        return -1
    ticket += 1
    motion = kind
    age = 0.0
    pace = 1.54 if fast else 1.0
    landed = false
    hit_age = 9.0
    burst_age = 9.0
    targets = points
    # Approach the nearest player. The impact is separately drawn at every
    # receiver, so a party never needs several copies of the attacking bug.
    var nearest := Vector2(-385, -115)
    if not targets.is_empty():
        nearest = targets[0]
        for point in targets:
            if absf(point.x) < absf(nearest.x):
                nearest = point
    var reach := maxf(62.0, -nearest.x - 102.0)
    travel = -reach
    lift = clampf(nearest.y - HOME.y, -95.0, 8.0)
    sound.begin(kind, pace, clock)
    _sample()
    return ticket

func winding_up(id: int) -> bool:
    return id == ticket and IMPACT.has(motion) and not landed and age < float(IMPACT[motion])

func contact(id: int) -> void:
    if id != ticket or landed or not IMPACT.has(motion):
        return
    landed = true
    age = IMPACT[motion]
    burst_age = 0.0
    burst_kind = motion
    charged = motion == "close"
    sound.contact(motion, clock)
    _sample()

func recovering(id: int) -> bool:
    return id == ticket and END.has(motion) and landed and age < float(END[motion])

func hurt() -> void:
    if motion != "dead":
        hit_age = 0.0
        _sample()

func fall() -> void:
    if motion == "dead":
        return
    ticket += 1
    death_from = shell
    motion = "dead"
    age = 0.0
    pace = 1.0
    hit_age = 9.0
    burst_age = 9.0
    charged = false
    sound.fall()
    _sample()

func _process(delta: float) -> void:
    clock += delta
    hit_age += delta
    burst_age += delta * pace
    age += delta * pace
    # Hold exactly at contact until the native attack or Strength command runs.
    if IMPACT.has(motion):
        if not landed:
            age = minf(age, IMPACT[motion])
        elif age >= float(END[motion]):
            motion = "idle"
            pace = 1.0
    var since_contact := (age - float(IMPACT[motion])) / pace if landed and IMPACT.has(motion) else -1.0
    sound.advance(motion, age, since_contact)
    _sample()
    if motion == "dead" and age > 0.68:
        set_process(false)

func _sample() -> void:
    var breath := sin(clock * 3.3 + float(number) * 2.1)
    pose = Pose.ALERT if charged else Pose.STAND
    shell = HOME + Vector2(0.6 * breath, (7.0 if charged else 0.0) + 1.0 * breath)
    tilt = 0.013 * breath
    halo = 1.045 + 0.018 * breath if charged else 1.45 + 0.035 * breath
    opacity = 1.0
    numeral = 1.0
    shadow_x = 0.0
    elevation = 0.0
    match motion:
        "idle":
            var blink := fmod(clock + number * 1.37, 4.38)
            if blink < 0.17:
                pose = Pose.BLINK if blink > 0.035 and blink < 0.12 else Pose.SQUINT
                shell.y = HOME.y - (7.0 if pose == Pose.BLINK else 1.0)
        "tap": _tap()
        "close": _close()
        "perfect": _perfect()
        "dead": _death()
    if hit_age < 0.26 and motion != "dead":
        var recoil := sin(minf(1.0, hit_age / 0.22) * PI) * (1.0 - hit_age / 0.32)
        if motion == "idle":
            pose = Pose.HIT if hit_age < 0.135 else Pose.LAND
        shell += Vector2(21, -8) * recoil
        tilt += 0.16 * recoil
    queue_redraw()

func _tap() -> void:
    # Push off with the rear legs, then arrest the return on the front claws.
    var back := smoothstep(0.0, 0.115, age)
    var out := Strike.rush(age/.27,.71)
    var home := smoothstep(0.325, 0.52, age)
    var x := lerpf(46.0 * back,maxf(travel,-235.0),out) * (1.0 - home)
    var arc := sin(PI * out) * 25.0 + sin(PI * home) * 18.0
    shell = Vector2(HOME.x + x, HOME.y + 11.0 * back * (1.0 - out) + lift * out * (1.0 - home) - arc)
    shadow_x = x
    elevation = arc
    tilt = 0.07 * back - 0.24 * out + 0.17 * home
    if age < 0.10: pose = Pose.LOW
    elif age < 0.18: pose = Pose.LAUNCH
    elif age < 0.25: pose = Pose.LEAP
    elif age < 0.36: pose = Pose.JAB
    elif age < 0.46: pose = Pose.LEAP
    else:
        pose = Pose.LAND if age < 0.54 else Pose.STAND
        shell.y += 7.0 * (1.0 - smoothstep(0.49, 0.58, age))

func _close() -> void:
    # Rear up on the hind legs. The ring seats on the ivory rim on the buff.
    var up := smoothstep(0.0, 0.21, age)
    var down := smoothstep(0.27, 0.5, age)
    var settle := smoothstep(0.51, 0.76, age)
    shell = HOME + Vector2(9.0 * (up - down), -6.0 * up + 19.0 * down - 6.0 * settle)
    tilt = 0.14 * (up - down) - 0.07 * (down - settle)
    halo = lerpf(1.46 + 0.19 * up, 1.045, smoothstep(0.12, 0.50, age))
    if age < 0.12: pose = Pose.RISE
    elif age < 0.31: pose = Pose.REAR
    elif age < 0.43: pose = Pose.FOLD
    elif age < 0.57: pose = Pose.LOW
    else: pose = Pose.ALERT

func _perfect() -> void:
    # Tuck, launch, spin around the shell hub, open at impact, then spring back.
    var wind := smoothstep(0.0, 0.21, age)
    var out := Strike.rush(age/.46,.765)
    var back := smoothstep(0.525, 0.79, age)
    var dist := lerpf(65.0 * wind, travel, out) * (1.0 - back)
    var landing := smoothstep(0.79, 0.93, age)
    elevation = 73.0 * sin(PI * out) + 49.0 * sin(PI * back)
    shadow_x = dist
    shell = HOME + Vector2(dist, 17.0 * wind * (1.0 - out) + lift * out * (1.0 - back) - elevation + 9.0 * (back - landing))
    halo = lerpf(1.035, 1.46, smoothstep(0.54, 0.89, age))
    tilt = 0.11 * wind - TAU * Strike.drive(age/.455,.21/.455,1.47) - 0.26 * out + 0.15 * back
    if age < 0.08: pose = Pose.LOW
    elif age < 0.15: pose = Pose.FOLD
    elif age < 0.22: pose = Pose.CURL
    elif age < 0.42: pose = Pose.ROLL
    elif age < 0.45: pose = Pose.LAUNCH
    elif age < 0.54: pose = Pose.LEAP
    elif age < 0.60: pose = Pose.JAB
    elif age < 0.73: pose = Pose.CURL
    elif age < 0.79: pose = Pose.LAUNCH
    elif age < 0.88: pose = Pose.LAND
    else: pose = Pose.STAND

func _death() -> void:
    var t := clampf(age / 0.34, 0.0, 1.0)
    var bounce := sin(PI * clampf((age - 0.34) / 0.12, 0.0, 1.0))
    shell = death_from.lerp(Vector2(52, -61), t) - Vector2(0, 43.0 * sin(t * PI) + 8.0 * bounce)
    shadow_x = shell.x - HOME.x
    elevation = 43.0 * sin(t * PI)
    tilt = 0.35 * t if age < 0.29 else -0.06 * bounce
    pose = Pose.HIT if age < 0.09 else (Pose.TIP if age < 0.29 else (Pose.BROKEN if age < 0.40 else Pose.DOWN))
    halo = 0.0
    numeral = 1.0 - smoothstep(0.08, 0.30, age)
    opacity = 1.0 - smoothstep(0.44, 0.64, age)

func _label(text: String, at: Vector2, px: int, color: Color, edge: Color) -> void:
    var font := ThemeDB.fallback_font
    var size := font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, px)
    var base := at + Vector2(-size.x * 0.5, (font.get_ascent(px) - font.get_descent(px)) * 0.5)
    draw_string_outline(font, base, text, HORIZONTAL_ALIGNMENT_LEFT, -1, px, 8, edge)
    draw_string_outline(font, base, text, HORIZONTAL_ALIGNMENT_LEFT, -1, px, 3, color)
    draw_string(font, base, text, HORIZONTAL_ALIGNMENT_LEFT, -1, px, color)

func _draw() -> void:
    if opacity <= 0.0:
        return
    var h := clampf(elevation / 95.0, 0.0, 0.8)
    draw_set_transform(Vector2(shadow_x, -3), 0.0, Vector2(1.0 - 0.36 * h, 0.17))
    draw_circle(Vector2.ZERO, 75.0, Color(0.07, 0.025, 0.08, opacity * (0.36 - 0.22 * h)), true, -1.0, true)
    draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE)
    if motion == "perfect" and age > 0.32 and age < 0.46:
        _streaks()
    var cell: Array = CEL[pose]
    var rect: Rect2 = cell[0]
    var pivot: Vector2 = cell[1]
    var ratio := 52.0 / float(cell[2])
    # The open approach circle passes behind the eyes, mandibles and feet.
    # Only its final, seated rim belongs on the front of the carapace.
    if halo > 1.13:
        _ring()
    var shape:=Vector2.ONE
    if motion in ["tap","perfect"]:
        var k:float=age/IMPACT[motion]
        var thrust:=smoothstep(.72,.96,k)*(1-smoothstep(.96,1.035,k))
        var stop:=smoothstep(.98,1.05,k)*(1-smoothstep(1.05,1.33,k))
        var crouch:=smoothstep(0,.58,k)*(1-smoothstep(.73,.91,k))
        shape=Vector2(1+.22*thrust-.15*stop+.08*crouch,1-.13*thrust+.17*stop-.12*crouch)
    draw_set_transform(shell, tilt, shape)
    var tint := Color(1.0, 1.0, 1.0, opacity)
    if hit_age < 0.07:
        tint = Color(1.55, 1.35, 1.4, opacity)
    draw_texture_rect_region(SHEETS[0 if pose < Pose.SQUINT else 1],
        Rect2((rect.position - pivot) * ratio, rect.size * ratio), rect, tint)
    if numeral > 0.0:
        _label(str(number), Vector2(0, -1), 67, Color(1, 0.985, 0.955, numeral), Color(0.36, 0.04, 0.17, 0.32 * numeral))
    if halo > 0.0 and halo <= 1.13:
        _ring()
    draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE)
    if burst_age < 0.44:
        _burst()

func _ring() -> void:
    draw_set_transform(shell, tilt, Vector2(0.91, 1.0))
    draw_arc(Vector2.ZERO, 62.0 * halo, 0, TAU, 96, Color(0.15, 0.03, 0.13, 0.67), 5.5, true)
    draw_arc(Vector2.ZERO, 62.0 * halo, 0, TAU, 96, CREAM if charged else PINK, 3.2, true)

func _streaks() -> void:
    var length := minf(192.0, absf(travel) * 0.36)*smoothstep(.31,.46,age)
    for i in 5:
        var offset := Vector2(38.0, (i - 2) * 18.0)
        var end := shell + offset + Vector2(length * (0.65 + 0.14 * (i % 3)), 30.0)
        draw_line(shell + offset, end, Color(PINK if i % 2 else CREAM, 0.6), 3.5 - i * 0.37, true)

func _burst() -> void:
    var t := burst_age / 0.44
    var alpha := 1.0 - smoothstep(0.20, 1.0, t)
    if burst_kind == "close":
        draw_set_transform(shell, 0, Vector2(0.91, 1))
        draw_arc(Vector2.ZERO, 62.0 + 19.0 * t, 0, TAU, 80, Color(CREAM, alpha), 4.0 * alpha, true)
        draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE)
        return
    var heavy := burst_kind == "perfect"
    for target in targets:
        var radius := (74.0 if heavy else 42.0) * (1.0 - pow(1.0 - t, 3.0))
        for i in 10:
            var ray := Vector2.RIGHT.rotated(i * TAU / 10.0 + 0.13)
            var size := 19.0 if i % 2 else 35.0
            draw_line(target + ray * radius, target + ray * (radius + size * alpha),
                Color(CREAM if i % 2 else PINK, alpha), 4.0 * alpha, true)
        if heavy:
            # Keep the judgement clear of the native slash, damage and Block.
            var score := target + Vector2(205, -111 - 35 * t)
            _label("300", score, 53, Color(0.55, 0.96, 1, alpha),
                Color(0.06, 0.13, 0.25, alpha))
