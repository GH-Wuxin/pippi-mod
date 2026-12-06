extends RefCounted

const Strike=preload("res://Pippi/scenes/monsters/strike_motion.gd")

# Local joint tracks in seconds. Body = displacement, roll (degrees), height
# change (%). Feet = displacement of the sole, ankle angle, exposed underside.
# Tangents go to zero at reversals. A passing key keeps its velocity.
static func _value(k: Array) -> Vector4:
    return Vector4(k[1],k[2],k[3],k[4])

static func _tangent(keys: Array, i: int) -> Vector4:
    if i == 0 or i == keys.size()-1:
        return Vector4.ZERO
    var a := (_value(keys[i])-_value(keys[i-1])) / float(keys[i][0]-keys[i-1][0])
    var b := (_value(keys[i+1])-_value(keys[i])) / float(keys[i+1][0]-keys[i][0])
    var v := Vector4.ZERO
    for axis in 4:
        if a[axis]*b[axis] > 0:
            v[axis] = 2.0*a[axis]*b[axis]/(a[axis]+b[axis])
    return v

static func track(t: float, keys: Array) -> Vector4:
    if t <= keys[0][0]: return _value(keys[0])
    for i in range(1,keys.size()):
        if t > keys[i][0]: continue
        var dt: float = keys[i][0]-keys[i-1][0]
        var u: float = (t-keys[i-1][0])/dt
        var u2 := u*u
        var u3 := u2*u
        return _value(keys[i-1])*(2*u3-3*u2+1) + _value(keys[i])*(3*u2-2*u3) + dt*(
            _tangent(keys,i-1)*(u3-2*u2+u) + _tangent(keys,i)*(u3-u2))
    return _value(keys.back())

static func pulse(t: float, a: float, b: float, c: float, d: float) -> float:
    return smoothstep(a,b,t)*(1.0-smoothstep(c,d,t))

const DON_BODY := [[0,0,0,0,0],[.068,4,5,2,-3],[.21,13,-10,9,4],[.264,12,-12,8,3],
    [.337,-5,-1,-4,1],[.377,-13,14,-10,-8],[.433,-10,9,-6,-3],
    [.535,1,-3,2,2],[.615,1,1,.6,-.6],[.69,0,0,0,0]]
const DON_FRONT := [[0,0,0,0,0],[.06,0,0,0,0],[.16,-13,-31,-19,.3],[.247,-24,-59,-34,.91],
    [.286,-27,-55,-31,.84],[.332,-25,-25,-12,.37],[.36,-22,0,0,0],
    [.47,-22,0,0,0],[.548,-11,-8,8,.12],[.614,0,0,0,0],[.69,0,0,0,0]]
const DON_BACK := [[0,0,0,0,0],[.29,0,0,0,0],[.398,12,-19,24,.08],
    [.454,11,-16,19,.08],[.536,0,0,0,0],[.69,0,0,0,0]]
const GATHER := [[0,0,0,0,0],[.044,-3,8,-4,-4],[.115,0,-2,0,2],
    [.168,4,9,4,-5],[.232,1,-1,0,1],[.296,-2,15,-3,-7],[.365,0,14,0,-6],
    [.493,4,-15,6,7],[.59,3,-9,4,3],[.72,0,2,-1,-1],[.85,0,0,0,0]]
const BIG_BODY := [[0,0,0,0,0],[.10,1,8,-3,-4],[.169,0,22,-6,-10],
    [.205,0,13,-4,-5],[.255,0,-2,2,6],[.36,0,3,6,1],[.456,0,10,1,-2],
    [.565,0,0,-4,3],[.635,0,-3,-2,3],[.66,0,0,0,0],[.707,0,27,1,-14],
    [.778,0,20,-1,-8],[.919,0,-6,2,4],[1.035,0,2,-1,-1],[1.16,0,0,0,0]]
const BIG_LEG := [[0,0,0,0,0],[.205,0,0,0,0],[.256,1,9,4,0],
    [.373,4,-18,-12,.68],[.462,7,-29,-19,.95],[.56,12,-12,-9,.62],
    [.63,13,2,-2,.14],[.66,13,0,0,0],[.814,13,0,0,0],
    [.937,5,-6,3,.08],[1.016,0,0,0,0],[1.16,0,0,0,0]]
const BRACE_BODY := [[0,0,0,0,0],[.10,0,-7,0,4],[.215,0,-3,0,1],
    [.37,-2,14,-2,-8],[.45,-2,10,-1,-4],[.58,-2,9,-1,-3],
    [.708,0,-4,1,2],[.79,0,1,0,-.5],[.84,0,0,0,0]]
const CLAP_BODY := [[0,0,0,0,0],[.083,-3,-4,-3,2],[.12,-1,-3,-1,2],
    [.182,7,6,5,-4],[.223,5,3,3,-2],[.278,-1,-2,-1,1],[.32,0,0,0,0]]
const RIM_BODY := [[0,0,0,0,0],[.093,0,7,-2,-4],[.229,0,-13,3,5],
    [.309,0,-15,2,5],[.397,-2,0,-2,0],[.448,-4,16,-3,-9],
    [.54,-2,6,-2,-2],[.637,1,-5,2,3],[.736,0,1,0,-1],[.81,0,0,0,0]]
# Ear tracks are four successive tangent angles along a strip of leather.
# The base starts moving first and the padded tip catches up last.
const FLICK := [[0,0,0,0,0],[.029,-5,-7,-7,-6],[.062,12,5,-6,-9],
    [.106,43,49,28,9],[.15,62,95,93,64],[.17,61,105,128,129],
    [.191,54,101,126,136],[.224,29,61,88,107],[.267,3,6,18,34],
    [.298,-3,-6,-7,-4],[.32,0,0,0,0]]
const FREE_EAR := [[0,0,0,0,0],[.10,7,13,15,19],[.18,-9,-16,-31,-51],
    [.218,-5,-14,-28,-39],[.28,3,5,9,11],[.32,0,0,0,0]]
const CROSS := [[0,0,0,0,0],[.11,-8,-20,-38,-52],[.185,41,34,29,22],
    [.25,76,100,96,88],[.315,96,158,175,156],[.36,100,177,199,186],
    [.42,98,173,195,181],[.536,98,173,195,181],[.625,77,126,142,147],
    [.736,17,23,41,69],[.798,-6,-12,-16,-14],[.84,0,0,0,0]]
const BOTH := [[0,0,0,0,0],[.102,18,28,30,36],[.22,-4,-16,-28,-45],
    [.294,0,-9,-21,-33],[.361,45,45,17,-1],[.42,61,105,128,129],
    [.447,59,108,138,142],[.512,46,85,101,126],[.628,43,37,8,-15],
    [.703,12,9,-15,-27],[.761,-2,-5,-5,-4],[.81,0,0,0,0]]
const RECOIL := [[0,0,0,0,0],[.048,14,-6,13,-3],[.088,16,-4,14,-2],
    [.197,-2,3,-3,-1],[.264,1,-1,.5,1],[.32,0,0,0,0]]
const TIP := [[0,0,0,0,0],[.067,9,-5,10,-2],[.172,19,-12,26,1],
    [.256,30,9,46,1],[.32,37,38,63,-5],[.379,40,29,69,0],
    [.46,43,39,65,-2],[.545,43,37,66,0],[.65,43,38,66,0]]

var body := Vector4.ZERO
var feet := [Vector4.ZERO,Vector4.ZERO]
var ears := [Vector4.ZERO,Vector4.ZERO]
var length := [1.0,1.0]
var rim_contact := [0.0,0.0]
var guard := [0.0,0.0]
var tassel := 0.0
var face := Vector4.ZERO # mouth opening, left and right eyelid closure, cheek puff
var hurt := 0.0
var broken := 0.0
var airborne := 0.0
var alpha := 1.0
var energy := 0.0
var _fall_from: Array = []

func start_fall() -> void:
    _fall_from = [body,feet.duplicate(),ears.duplicate(),length.duplicate(),tassel,face,airborne,hurt,
        rim_contact.duplicate(),guard.duplicate()]

func sample(blue: bool, kind: String, t: float, clock: float, hit_age: float, charge: float) -> void:
    if kind == "dead":
        _death(blue,t)
        return
    var p := clock*(3.55 if blue else 3.06)+(1.7 if blue else 0.0)
    var breath := sin(p)
    var blink := pulse(fmod(clock+(1.28 if blue else 0.0),4.13),.01,.065,.094,.163)
    body = Vector4(1.3*sin(p*.5),2.5*breath-4*charge,1.5*sin(p-.4)+2.0*charge,-1.2*breath)
    face = Vector4(.045+.34*charge+.023*sin(p-.5),blink,blink,0)
    feet[0] = Vector4.ZERO
    feet[1] = Vector4.ZERO
    length[0] = 1.0
    length[1] = 1.0
    tassel = 5.0*sin(p-1.0)
    airborne = 0.0
    alpha = 1.0
    broken = 0.0
    energy = charge
    for i in 2:
        rim_contact[i] = 0.0
        guard[i] = 0.0
        var q := p+i*.66
        ears[i] = Vector4(17+4*sin(q),29+6*sin(q-.28),52+9*sin(q-.51),76+12*sin(q-.8))
    if blue: _blue(kind,t)
    else: _red(kind,t)
    hurt = pulse(hit_age,0,.041,.10,.275)
    if hit_age < .32:
        body += track(hit_age,RECOIL)
        var flinch := pulse(hit_age,0,.068,.09,.236)
        feet[0] += Vector4(-6,-16,-23,.36)*flinch
        tassel -= 31.0*pulse(hit_age,.015,.107,.13,.30)
        ears[0] += Vector4(-26,-42,-75,-78)*flinch
        ears[1] += Vector4(21,32,41,36)*flinch

func _red(kind: String, t: float) -> void:
    match kind:
        "don":
            body += track(t,DON_BODY)
            feet[0] = track(t,DON_FRONT)
            # The foot is stopped by the floor, not by easing the last key
            # to zero speed. Body weight follows through after the sole lands.
            if t>=.247 and t<.36:
                var fall:=Strike.drive(t/.36,.79,1.65)
                feet[0].y=-59*(1-fall)
                feet[0].z=-34*(1-fall)
                feet[0].w=.91*(1-fall)
            body.y+=6*pulse(t,.352,.392,.406,.504)
            feet[1] = track(t,DON_BACK)
            face.x += .83*pulse(t,.245,.36,.42,.62)
            tassel += 24*pulse(t,.12,.26,.28,.38)-42*pulse(t,.33,.41,.45,.56)+12*pulse(t,.48,.58,.59,.68)
        "gather":
            body += track(t,GATHER)
            face.w = pulse(t,0,.14,.31,.46)
            face.x += .49*pulse(t,.37,.49,.57,.84)
            face.y = maxf(face.y,face.w)
            face.z = maxf(face.z,face.w)
            feet[0].y = -7.0*pulse(t,.052,.10,.11,.153)
            feet[1].y = -7.0*pulse(t,.174,.211,.22,.273)
            tassel += 12*sin(PI*5*clampf(t/.48,0,1))*pulse(t,0,.1,.34,.48)-31*pulse(t,.37,.53,.56,.77)
        "big":
            body += track(t,BIG_BODY)
            var air := clampf((t-.21)/.45,0,1)
            airborne = 127.0*(1-pow(1-clampf(air/.57,0,1),2))*(1-Strike.drive(air,.71,1.91))
            body.y+=6*pulse(t,.658,.704,.732,.84)
            body.y -= airborne
            for i in 2:
                var leg := track(t,BIG_LEG)
                leg.x *= -1.0 if i == 0 else 1.0
                leg.z *= 1.0 if i == 0 else -1.0
                leg.y -= airborne
                feet[i] = leg
            face.x = lerpf(face.x,1.0,pulse(t,.19,.35,.78,1.07))
            var squeeze := pulse(t,.61,.664,.762,.90)
            face.y = maxf(face.y,squeeze)
            face.z = maxf(face.z,squeeze)
            tassel += 31*pulse(t,.17,.30,.38,.52)-102*pulse(t,.40,.63,.666,.80)+30*pulse(t,.68,.82,.84,.95)-10*pulse(t,.86,.98,1.0,1.15)

func _blue(kind: String, t: float) -> void:
    match kind:
        "left","right":
            var i := 0 if kind == "left" else 1
            var swing := track(t,CLAP_BODY)
            var side := -1.0 if i == 0 else 1.0
            swing.x *= side
            swing.z *= side
            body += swing
            var snap:=.055+.115*Strike.drive(t/.17,.59,1.69) if t>.055 and t<.17 else t
            ears[i] += track(snap,FLICK)
            ears[1-i] += track(t,FREE_EAR)
            length[i] += .13*pulse(t,.09,.167,.205,.286)
            rim_contact[i] = Strike.drive(t/.17,.60,1.73)*(1-smoothstep(.185,.304,t))
            face.x += .78*pulse(t,.08,.165,.227,.316)
            face[i+1] = maxf(face[i+1],pulse(t,.104,.165,.215,.299))
            tassel += side*24*pulse(t,.118,.207,.215,.32)
        "brace":
            body += track(t,BRACE_BODY)
            for i in 2:
                var u := t-(.014 if i==1 else 0.0)*pulse(t,.11,.22,.59,.78)
                ears[i] += track(u,CROSS)
                length[i] += .54*pulse(u,.182,.363,.568,.746)
                guard[i] = pulse(u,.213,.352,.54,.75)
                var wide := pulse(t,.089,.30,.55,.774)
                feet[i].x = (-13.0 if i==0 else 13.0)*wide
                feet[i].y = -5.0*(pulse(t,.09,.18,.19,.31)+pulse(t,.58,.68,.70,.774))
            tassel += -46*pulse(t,.25,.39,.401,.56)+17*pulse(t,.48,.60,.65,.79)
        "rim":
            body += track(t,RIM_BODY)
            var sweep:=.294+.126*Strike.drive(t/.42,.79,1.63) if t>.294 and t<.42 else t
            for i in 2:
                ears[i] += track(sweep,BOTH)
                length[i] += .15*pulse(t,.34,.415,.48,.60)
                rim_contact[i] = Strike.drive(t/.42,.67,2.34)*(1-smoothstep(.455,.598,t))
                feet[i].z = 9.0*pulse(t,.12,.24,.29,.40)
            face.x += .89*pulse(t,.18,.32,.57,.77)
            var shut := pulse(t,.35,.419,.54,.69)
            face.y = maxf(face.y,shut)
            face.z = maxf(face.z,shut)
            tassel -= 57*pulse(t,.31,.46,.483,.646)

func _death(blue: bool, t: float) -> void:
    var u := smoothstep(0,.30,t)
    var drop := track(t,TIP)
    drop.y *= .56 if blue else .64
    body = _fall_from[0].lerp(Vector4.ZERO,u)+drop
    airborne = lerpf(_fall_from[6],0.0,u)+16.0*sin(PI*clampf(t/.32,0,1))
    var hop := pulse(t,.32,.375,.378,.46)
    for i in 2:
        var end := Vector4(-31 if i==0 else -89,-12 if i==0 else -47,-66,.62)
        if blue: end.y += 5
        feet[i] = _fall_from[1][i].lerp(end,u)
        feet[i].y -= (36.0 if i==0 else 28.0)*sin(PI*clampf(t/.32,0,1))+6*hop
        ears[i] = _fall_from[2][i].lerp(Vector4(-42,-62,-99,-119) if i==0 else Vector4(67,109,141,166),smoothstep(.025,.42,t))
        length[i] = lerpf(_fall_from[3][i],1.0,u)
        rim_contact[i] = _fall_from[8][i]*(1.0-u)
        guard[i] = _fall_from[9][i]*(1.0-u)
    tassel = lerpf(_fall_from[4],-75.0,u) + 28*hop
    hurt = lerpf(_fall_from[7],1.0,smoothstep(0,.068,t))
    face = _fall_from[5].lerp(Vector4(.2,1,1,0),smoothstep(0,.16,t))
    broken = smoothstep(.305,.34,t)
    energy = 0.0
    alpha = 1.0-smoothstep(.60,.83,t)
