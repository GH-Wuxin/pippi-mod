extends RefCounted

const Plate=preload("res://Pippi/scenes/monsters/stage_plate.gd")
const Strike=preload("res://Pippi/scenes/monsters/strike_motion.gd")

const BASE="res://Pippi/images/monsters/main_menu/"
const LOGO=preload(BASE+"cookie.png")
const BUTTON_MOVES=["","edit","options","exit_hit"]
# Four counterweighted ivory switches carry the old hit/hover information.
# The only beatmap is now the one embedded in the wall, not a second UI.
const WHITE=Color("fff0cb")
const STEEL=Color("1b2a30")
const COAL=Color("101821")
const BRASS=Color("88603e")
const BRONZE=Color("ac8053")
const LIP=Color("e5bd72")
const VERD=Color("48706a")
const CHALK=Color("f1d9a0")
const ROWS=["Play","Edit","Options","Exit"]
const LIGHTS=[Color("64e0cc"),Color("ff845e"),Color("80bcf3"),Color("ec616e")]
const DARK=Color("20182c")
const PINK=Color("f8849a")
const AQUA=Color("93e4d2")
const GOLD=Color("ffc662")
const V=Vector2.ZERO
var n
var centre:=V
var scale:=1.0
var alpha:=1.0
var spread:=1.0
var u:=0.0
var kind:=""
var hit:=0.0
var tick:=0.0
var launch:=V
var body_u:=0.0
var pressed_row:=-1
var press_depth:=0.0
# A physical sun / moon detent is coupled to the shutters, not to selection.
var shutter:=0.
var to_daylight:=false
const MOON=Color("80ece2")
const DUSK=Color("413250")

static func smooth(x:float)->float:return smoothstep(0,1,x)
static func bell(x:float)->float:
    x=clampf(x,0,1)
    return 4*x*(1-x)
static func pulse(t:float,a:float,b:float,c:float,d:float)->float:return smoothstep(a,b,t)*(1-smoothstep(c,d,t))
func color(c:Color,a:float)->Color:return Color(c,clampf(c.a*a*alpha,0,1))
func dot(p:Vector2,r:float,c:Color):n.draw_circle(p,maxf(.01,r),c,true,-1,true)
func ring(p:Vector2,r:float,c:Color,w:float):n.draw_arc(p,maxf(.1,r),0,TAU,80,c,w,true)
func line(a:Vector2,b:Vector2,c:Color,w:float):n.draw_line(a,b,c,w,true)
func tex(t:Texture2D,p:Vector2,size:Vector2,c:=WHITE):
    if size.x>.01 and size.y>.01:n.draw_texture_rect(t,Rect2(p-size*.5,size),false,c)
func spark(p:Vector2,t:float,c:Color,count:=12):
    if t<0 or t>=1:return
    for i in count:
        var axis:=Vector2.from_angle(TAU*i/count+.33)
        var q:=p+axis*(12+(42+9*(i%3))*(1-pow(1-t,3)))
        line(q,q+axis*(1-t)*13,color(c if i%2 else WHITE,1-t),2.6)
func render(actor):
    n=actor
    u=n.phase()
    kind=n.motion
    var death:float=n.death_age
    var t:float=n.intro if n.opening else (0.0 if n.waiting else 2.0)
    var open:=smoothstep(.42,1.05,t)
    var close:=smoothstep(.63,1.24,death)
    # Hold the collapsed menu through both Whitecar hits. Only the travelling
    # note resets between beats; the buttons reopen after the final impact.
    body_u=n.body_phase(u) if kind!="idle" else 0.0
    var slam:=pulse(body_u,.58,1.0,1.09,1.91) if kind=="exit_hit" else 0.0
    pressed_row=0 if kind.begins_with("hit") else BUTTON_MOVES.find(kind)
    press_depth=pulse(body_u,.025,.18,.24,.49) if pressed_row>=0 else 0.0
    spread=open*(1-close)*(1-slam)
    alpha=1-smoothstep(1.48,2.28,death)
    if alpha<.001:return
    var greeting:=bell(t/.47)
    var pulse_beat:float=exp(-n.beat*8)*smoothstep(0,.055,n.beat)
    var kick:=pulse(body_u,.74,1,1.04,1.48)
    hit=pulse(n.hurt_age,0,.036,.076,.26)
    tick=pulse_beat
    var recoil:=pulse(body_u,.12,.57,.64,1)
    if kind.begins_with("hit") or kind in ["click","edit"]:
        var stroke:float=n.stroke(u,.51)
        recoil=Strike.wind(body_u,.56,.66)
        kick=Strike.strike(stroke,.63,2.26)+.34*Strike.settle(stroke)
    var bob:=sin(n.clock*2.14)*3.0
    var jitter:=sin(n.hurt_age*86)*hit
    centre=Vector2(lerpf(0,-109,spread)+hit*13+6*jitter+recoil*17-kick*15,
        -185+bob-11*recoil+7*kick-16*greeting)
    scale=(.97+.038*pulse_beat+.032*n.energy+.039*recoil-.058*kick-.055*hit)*(1+.065*greeting)
    if n.dead:scale*=1+.07*bell((death-1.16)/.55)-.83*smoothstep(1.49,2.27,death)
    if kind=="exit_hit":
        centre.x+=slam*6*sin(n.clock*78)
        scale*=1+.08*recoil-.16*slam
    # A seal returns into the gate's circular socket at actual defeat,
    # a heavy drop and latch on a non-lethal Exit.
    if kind=="exit_hit":
        centre.y+=23.*slam
    if n.dead:
        var fall_u:=smoothstep(.93,1.64,death)
        centre.y+=26.*fall_u-12.*bell(clampf((death-1.59)/.28,0.,1.))
        centre.x+=2.2*sin(54.*death)*(1.-smoothstep(1.55,1.95,death))*fall_u
        scale=.96-.17*fall_u-.08*smoothstep(1.49,2.1,death)
    if not n.dead:
        # The toggle has weight: the rim follows the wheel down and the
        # counterweight takes it up again on the return stroke.
        if kind=="options":
            centre.y+=(1.-2.*float(to_daylight))*12.*bell(shutter)
    launch=centre+Vector2(-137.,8.)
    n.draw_set_transform(Vector2(centre.x+48.*spread,0.),0.,Vector2(190.+39.*spread,15.+6.*slam))
    dot(V,1.,color(Color.BLACK,.33))
    n.draw_set_transform(V)
    buttons()
    disc()
    if not n.dead:
        if kind.begins_with("hit") or kind=="click":play_move()
        elif kind=="edit":edit_move()
        elif kind=="options":options_move()
        elif kind=="exit_hit":exit_move()
        contacts()

func arc(p:Vector2,r:float,a:float,b:float,col:Color,w:float):
    if col.a>.004:n.draw_arc(p,r,a,b,maxi(5,roundi((b-a)*r*.31)),col,w,true)
func patch(pts:PackedVector2Array,c:Color):
    if c.a>.004:n.draw_colored_polygon(pts,c)
func strip(pts:PackedVector2Array,c:Color,w:float):
    if c.a>.004:n.draw_polyline(pts,c,w,true)
func oval(p:Vector2,r:Vector2,rot:float,c:Color):
    var pts:=PackedVector2Array()
    for j in 16:pts.append(p+(Vector2.from_angle(TAU*j/16.)*r).rotated(rot))
    patch(pts,c)
func bolt(p:Vector2,r:float,ax:float=0.,a:float=1.):
    dot(p+Vector2(1.2,2.2),r+1.3,color(COAL,a))
    dot(p,r,color(BRONZE,a))
    arc(p,r*.76,3.4,5.1,color(LIP,a),r*.24)
    var d:=Vector2.from_angle(ax)*r*.63
    line(p-d,p+d,color(Color("422e2d"),a*.89),r*.30)

func disc():
    # The actor and the three notches still show the unmodified move count.
    var p:=centre
    var tilt:float=-.033+sin(n.clock*.86)*.01+sin(n.hurt_age*41.)*hit*.044
    n.draw_set_transform(p,tilt,Vector2.ONE*scale)
    if n.dead or hit>.001 or kind=="options" or n.stamp.shutter!=shutter or n.stamped_count!=n.filled:
        enamel(n.filled)
    else:
        n.draw_texture_rect(n.enamel.texture,n.DISC_AREA,false)
        if shutter>.001:
            arc(V,136.,2.96,5.57,color(MOON,.29*shutter*tick),3.7)
    if n.click_age<.27:
        var z:float=n.click_age/.27
        arc(V,150.+20.*z,2.8,5.7,color(GOLD,(1.-z)*.66),4.4)
    if hit>.01:arc(V,117.,-.8,4.8,color(WHITE,hit*.85),6.)
    n.draw_set_transform(V)

func enamel(count:int):
    dot(Vector2(4.,10.),164.,color(COAL,1.))
    dot(Vector2(4.,8.),160.,color(Color("3d3232"),1.))
    dot(V,163.,color(COAL,1.))
    dot(V,159.,color(BRASS,1.))
    arc(V,155.,2.92,5.50,color(Color("cd995a"),1.),7.)
    arc(V,154.,3.48,4.61,color(Color("fae0a2"),1.),4.)
    arc(V,154.,5.9,7.08,color(Color("554334"),1.),8.)
    arc(V,154.,1.22,2.8,color(VERD,.84),9.)
    dot(V,147.,color(Color("2c2931"),1.))
    # Supplied in-project cookie, inset in the enamel, not a second logo.
    var tint:=Color(1.,.84,.714).lerp(Color(.82,.64,1.04),shutter).lerp(Color(1.22,1.11,1.08),hit)
    tex(LOGO,V,Vector2.ONE*290.,color(tint,1.))
    ring(V,137.,color(Color("703f40"),1.),4.)
    arc(V,134.,.06,2.66,color(Color("a95747"),.82),6.)
    arc(V,127.,2.87,5.19,color(Color("ffefc7").lerp(MOON,shutter),.82),7.)
    arc(V,119.,2.69,6.11,color(Color("892941"),.51),5.)
    arc(V,112.,.54,1.90,color(Color("f8b883"),.55),4.)
    # In darkness the phosphor in the cracked bezel is its own light.
    if shutter>.001:
        var glow:=shutter*(.64+tick*.29)
        arc(V,136.,3.03,5.45,color(MOON,.30*glow),11.)
        arc(V,136.,2.96,5.57,color(MOON,.97*glow),3.7)
        arc(V,125.,5.32,6.88,color(MOON,.60*glow),3.)
        arc(V,118.,.67,2.63,color(Color("ffe5ec"),.38*glow),3.7)
    # Chipped enamel, a diagonal glaze bloom and two hairline fractures.
    var shield:=PackedVector2Array([Vector2(-107,-37),Vector2(-97,-62),Vector2(-74,-87),Vector2(-48,-102),Vector2(-16,-111),Vector2(6,-110),Vector2(22,-103),Vector2(-14,-88),Vector2(-60,-74),Vector2(-82,-54)])
    patch(shield,color(Color("ffedca"),.19+.055*tick))
    oval(Vector2(-72,-80),Vector2(21,5),-.69,color(WHITE,.77))
    oval(Vector2(-96,-53),Vector2(7,3),-.94,color(WHITE,.50))
    var fracture:=PackedVector2Array([Vector2(90,89),Vector2(82,75),Vector2(68,71),Vector2(70,64),Vector2(54,56)])
    strip(fracture,color(Color("723e42"),.86),3.1)
    line(Vector2(81,74),Vector2(80,60),color(Color("9c5147"),.71),1.8)
    patch(PackedVector2Array([Vector2(80,105),Vector2(82,88),Vector2(89,91),Vector2(95,80),Vector2(103,83),Vector2(95,99)]),color(Color("714d3e"),.97))
    line(Vector2(-106,44),Vector2(-97,57),color(Color("ad4a55"),.78),2.)
    for i in 4:
        var angle:=.64+PI*.5*i
        var d:=Vector2.from_angle(angle)
        var h:=d.orthogonal()
        var lip:=PackedVector2Array([d*126.-h*8.,d*143.-h*16.,d*165.-h*14.,d*169.+h*10.,d*152.+h*16.,d*126.+h*9.])
        patch(lip,color(COAL,1.))
        patch(PackedVector2Array([d*129.-h*6.,d*145.-h*12.,d*162.-h*11.,d*165.+h*8.,d*151.+h*12.,d*129.+h*6.]),color(BRASS,1.))
        line(d*129.-h*6.,d*158.-h*11.,color(LIP,.8),2.6)
        bolt(d*151.,7.,angle*.81)
    light_detent()
    for j in 3:
        var theta:=PI*(.5+(float(j)-1.)*.113)
        var q:=Vector2.from_angle(theta)*149.
        var lit:bool=j<count
        dot(q,13.,color(COAL,1.))
        dot(q,9.,color(BRONZE,1.))
        dot(q,6.9,color(GOLD if lit else STEEL,1.))
        if lit:dot(q-Vector2(1.8,2.2),3.5,color(WHITE,.95))

func light_detent():
    # A single crown pin travels in an old brass guide. It is distinct from
    # the three move-count pearls at the bottom. No input or intent changes.
    var mid:float=PI*1.5
    var side:=.365
    var progress:=shutter
    var q:=Vector2.from_angle(mid+lerpf(side,-side,progress))*151.
    var tint:=GOLD.lerp(MOON,shutter)
    arc(V,151.,mid-side,mid+side,color(COAL,.97),12.)
    arc(V,151.,mid-side,mid+side,color(LIP,.62),6.)
    arc(V,151.,mid-side,mid+side,color(COAL,.90),3.)
    for dir in [-1.,1.]:
        var end:=Vector2.from_angle(mid+dir*side)*151.
        dot(end,8.4,color(COAL,1.))
        dot(end,5.1,color(BRONZE,1.))
        dot(end,3.4,color(STEEL,1.))
    dot(q+Vector2(0.,3.),22.,color(COAL,.96))
    dot(q,20.5,color(COAL,1.))
    dot(q,17.4,color(BRONZE.lerp(VERD,shutter),1.))
    arc(q,17.5,3.26,5.36,color(tint,.92),3.3)
    dot(q,14.8,color(DUSK,1.))
    # A waxing occluder, not a mid-motion texture swap.
    var sun:=1.-smoothstep(0.,.68,shutter)
    if sun>.01:
        for j in 8:
            var v:=Vector2.from_angle(j*PI*.25+shutter*.37)
            line(q+v*9.6,q+v*13.,color(GOLD,sun),2.5)
    dot(q,7.+3.65*shutter,color(tint,1.))
    if shutter>.02:
        dot(q+Vector2(1.,-.66)*(16.8-11.4*shutter),9.6*shutter,color(DUSK,1.))
        dot(q+Vector2(6.,-3.),1.9,color(WHITE,shutter))
    if kind=="options":
        var hit_t:=pulse(u,.83,.99,1.01,1.43)
        if hit_t>.01:ring(q,21.+9.*(1.-hit_t),color(tint,hit_t),3.8)

func mark(index:int,p:Vector2,c:Color):
    match index:
        0:
            patch(PackedVector2Array([p+Vector2(-6,-10),p+Vector2(10,0),p+Vector2(-6,10)]),c)
        1:
            line(p-Vector2(5,-5),p+Vector2(7,-7),c,7.)
            patch(PackedVector2Array([p+Vector2(-10,10),p+Vector2(-8,2),p+Vector2(-2,8)]),c)
        2:
            for k in 6:line(p,p+Vector2.from_angle(float(k)*PI/3.)*11.,c,4.)
            ring(p,6.,c,4.)
            dot(p,3.,color(STEEL,c.a))
        _:
            line(p+Vector2(-9,0),p+Vector2(9,0),c,3.)
            strip(PackedVector2Array([p+Vector2(2,-7),p+Vector2(10,0),p+Vector2(2,7)]),c,3.)
            line(p+Vector2(-9,-9),p+Vector2(-9,9),c,3.)

const CELL:=Vector2(344.,68.)
const PIN:=Vector2(330.,34.)
func slab_sheet(canvas:Node2D):
    n=canvas
    for i in 4:
        for f in 2:
            n.draw_set_transform(PIN+Vector2(CELL.x*f,CELL.y*i))
            slab(i,-296.-27.*f,float(f),1.)
    n.draw_set_transform(V)
    n=null

func slab(i:int,left:float,focus:float,draw_alpha:float):
    var skin:Color=LIGHTS[i]
    var outer:=PackedVector2Array([Vector2(left,-29),Vector2(-28,-29),Vector2(-8,-22),Vector2(4,-5),Vector2(3,12),Vector2(-14,30),Vector2(left,29)])
    var layer:=PackedVector2Array([Vector2(left,-24),Vector2(-29,-24),Vector2(-12,-19),Vector2(-2,-5),Vector2(-4,9),Vector2(-15,22),Vector2(left,22)])
    var inner:=PackedVector2Array([Vector2(left,-19),Vector2(-30,-19),Vector2(-16,-13),Vector2(-10,-5),Vector2(-12,7),Vector2(-20,16),Vector2(left,16)])
    patch(outer,color(COAL,draw_alpha))
    patch(layer,color(BRASS.lerp(VERD,.81*shutter).lerp(LIP,focus*.83),draw_alpha))
    patch(inner,color(Color("263438").lerp(Color("445048"),focus*.6).lerp(skin,focus*.16),draw_alpha))
    line(Vector2(left,24),Vector2(-19,24),color(Color("543735"),draw_alpha),4.)
    line(Vector2(left,-24),Vector2(-27,-24),color(CHALK.lerp(MOON,shutter),draw_alpha*(.47+.53*focus)),3.1)
    line(Vector2(-47,-17),Vector2(-47,16),color(COAL,.85*draw_alpha),3.2)
    var a:=Vector2(-29,-1)
    dot(a,14.,color(COAL,draw_alpha))
    ring(a,13.,color(BRONZE,draw_alpha),2.)
    mark(i,a,color(Color("b7a17f").lerp(skin,focus),draw_alpha))
    var font:=ThemeDB.fallback_font
    var text_pos:=Vector2(-186,8)
    n.draw_string_outline(font,text_pos,ROWS[i],HORIZONTAL_ALIGNMENT_CENTER,139.,27,3,color(COAL,draw_alpha))
    n.draw_string(font,text_pos,ROWS[i],HORIZONTAL_ALIGNMENT_CENTER,139.,27,color(Color("b2a582").lerp(WHITE,focus),draw_alpha))
    var pearl:=Vector2(-186,-1)
    dot(pearl,9.,color(COAL,draw_alpha))
    if focus>.01:
        dot(pearl,7.2,color(skin,draw_alpha*focus))
        dot(pearl-Vector2(1.7,2.),3.6,color(WHITE,draw_alpha*focus))
        line(Vector2(-184.,17.),Vector2(-51.,17.),color(skin,draw_alpha*focus*.85),2.3)

func buttons():
    if n.waiting:return
    for i in 4:
        var ease_in:=smoothstep(.39+.082*i,.88+.082*i,n.intro) if n.opening else 1.
        var retire:=1.-smoothstep(.54+(3-i)*.066,1.08+(3-i)*.066,n.death_age)
        if kind=="exit_hit":
            var j:=float(3-i)
            retire*=1.-pulse(body_u,.38+.074*j,.735+.068*j,1.1+.036*i,1.64+.084*i)
        var slid:=ease_in*retire
        if slid<.01:continue
        var focus:=smooth(n.lit[i])
        var contact:=pulse(n.click_age,0.,.04,.06,.17) if n.click_row==i else 0.
        if i==pressed_row:contact=maxf(press_depth,contact)
        if kind=="options" and (i<2 or (n.white and i==2)):
            var step_i:float=(2 if n.white else 1)-i if to_daylight else i
            contact=maxf(contact,pulse(u,.16+.25*step_i,.32+.25*step_i,.43+.25*step_i,.65+.25*step_i))
        var y:=centre.y+(float(i)-1.5)*64.+3.*contact
        var x:=centre.x+78.+(278.+27.*focus-33.*contact+9.*bell(ease_in))*slid
        # Slide the complete slab into its socket behind the disc.
        var draw_alpha:=smoothstep(.08,.35,slid)*(.48 if n.row==3 and i<3 else 1.)
        if draw_alpha<.001:continue
        var base:=Vector2(x,y)
        n.draw_set_transform(base,0.,Vector2.ONE)
        # A settled slab and its text translate as one piece. Keep the
        # cursor and aim highlight live, including while the hover changes.
        if slid==1. and contact==0. and (focus==0. or focus==1.) and draw_alpha==1. and n.slabs!=null and n.tab_paint.shutter==shutter:
            var cell:=Vector2(CELL.x*focus,CELL.y*i)
            n.draw_texture_rect_region(n.slabs.texture,Rect2(-PIN,CELL),Rect2(cell*Plate.DENSITY,CELL*Plate.DENSITY))
        else:
            slab(i,centre.x+60.-x,focus,draw_alpha)
        var pearl:=Vector2(-186,-1)
        if n.aiming and focus>.05:
            strip(PackedVector2Array([Vector2(-18,-28),Vector2(8,0),Vector2(-13,26)]),color(WHITE,draw_alpha*focus),4.)
        if n.aiming and i==n.row:dot(pearl,3.5,color(WHITE,draw_alpha))
        n.draw_set_transform(V)

func target_note(target:Vector2,i:int)->Vector2:
    return target+Vector2([55.,49.,50.][clampi(i,0,2)],[-15.,19.,-40.][clampi(i,0,2)])
func cursor(p:Vector2,a:float,r:=1.):
    dot(p,21.*r,color(Color("ff895b"),.31*a))
    dot(p,13.*r,color(COAL,.92*a))
    dot(p,10.8*r,color(GOLD,a))
    dot(p-Vector2(1.2,1.),6.4*r,color(Color("fff49b"),a))
    dot(p-Vector2(2.3,1.7),3.6*r,color(Color.WHITE,a))

func play_move():
    if u>=1:return
    if kind.begins_with("hit"):
        # The chamber draws a single chart between actor and player.
        # This little follower leaves the enamel exactly where the chart starts.
        if n.beat_no==1:
            var power:=pulse(u,.01,.08,.12,.33)
            arc(centre,143.,2.56,3.71,color(Color("fffacc"),power),7.)
            spark(centre+Vector2(-142.,0.),clampf(u/.39,.0,1.),GOLD,7)
        return
    for target in n.targets:
        var dest:=target_note(target,0)
        var f:=Strike.rush(u,.11)
        var ink:=GOLD
        var power:=pulse(u,.03,.3,.9,1.)
        arc(dest,27.+27.*(1.-u),1.4,5.81,color(ink,power*.73),3.6)
        var p:=launch.lerp(dest,f)-Vector2(0.,51.*bell(f))
        for i in 10:
            var y:=maxf(0.,f-i*.032)
            var q:=launch.lerp(dest,y)-Vector2(0.,51.*bell(y))
            dot(q,10.-i*.88,color(ink,(1.-i*.1)*power*.8))
        cursor(p,power)

func pin(p:Vector2,a:float,d:float,fill:Color):
    var rect:=Rect2(p-Vector2.ONE*d,Vector2.ONE*2.*d)
    n.draw_rect(rect.grow(3.),color(COAL,.84*a))
    n.draw_rect(rect,color(fill,a))
    n.draw_rect(rect.grow(-3.7),color(WHITE,.89*a))

func edit_move():
    if u>=1.44:return
    var alpha_t:=pulse(u,.06,.26,1.04,1.4)
    var run:=smoothstep(.21,1.,u)
    # Sample the committed chamber, including the second (falling) edit.
    # Isolated bestiary poses may not have a matching room.
    var knot:=Vector2(956.,540.).lerp(Vector2(1003.,149.),smoothstep(.13,.95,u))
    for wall in n.get_tree().get_nodes_in_group("pippi_osu_backstage"):
        if wall.get("actor")==n:
            knot=wall.get("knot")
            break
    if alpha_t<.01:return
    for target in n.targets:
        for j in (2 if n.white else 1):
            var a:=launch+Vector2(-39.,7.)
            var b:Vector2=target+Vector2(77.,-5.)
            var frac:=clampf((knot.x-831.)/270.,.14,.86)
            var q:=a.lerp(b,frac)+Vector2(.0,(knot.y-lerpf(327.,291.,frac))*(.90 if j==0 else -.75))
            var path:=PackedVector2Array()
            var ink:=Color("ff735b")
            var cut:=clampi(ceili(run*39.),1,39)
            strip(PackedVector2Array([a,q,b]),color(Color("200e1a"),alpha_t*.72),5.)
            strip(PackedVector2Array([a,q,b]),color(Color("ec7152"),alpha_t*.74),2.7)
            for kn in 40:
                var f:=float(kn)/39.
                path.append(a.lerp(q,f).lerp(q.lerp(b,f),f))
            strip(path,color(COAL,.65*alpha_t),17.)
            strip(path,color(WHITE,.47*alpha_t),12.)
            strip(path,color(ink,.87*alpha_t),7.)
            strip(path.slice(0,cut+1),color(Color("ffe3a6"),alpha_t),5.4)
            for i in 8:
                var w:=maxf(.0,run-.023*i)
                var p:=a.lerp(q,w).lerp(q.lerp(b,w),w)
                dot(p,11.-i*.9,color(ink,alpha_t*(1.-i*.125)*.85))
            pin(a,alpha_t,8.,ink)
            pin(b,alpha_t,9.,ink)
            pin(q,alpha_t,10.,Color("f55052"))
            var nib:=path[cut]
            var dir:=Vector2(38.,-63.)
            var h:=dir.orthogonal().normalized()*7.
            patch(PackedVector2Array([nib,nib+dir*.35-h,nib+dir-h*.67,nib+dir+h*.67,nib+dir*.35+h]),color(COAL,alpha_t))
            line(nib+dir*.14,nib+dir*.35,color(WHITE,alpha_t),4.4)
            line(nib+dir*.38,nib+dir*.93,color(PINK,alpha_t),8.1)
            cursor(nib,alpha_t,.8)

func options_move():
    var env:=pulse(u,.03,.24,1.09,1.8)
    if env<.02:return
    # Same physical dimmer in both directions. A lift on the return stroke.
    var dial:=shutter
    var target:=GOLD if to_daylight else AQUA
    var a:=2.55
    var b:=4.15
    var x:=lerpf(b,a,dial)
    var radius:=185.*scale
    arc(centre,radius,a,b,color(COAL,.92*env),21.)
    arc(centre,radius,a,b,color(WHITE,.85*env),15.)
    arc(centre,radius,a,b,color(STEEL,env),9.)
    if x>a+.002:arc(centre,radius,a,x,color(GOLD,env),10.)
    if b>x+.002:arc(centre,radius,x,b,color(AQUA,env),10.)
    for i in 9:
        var ray:=Vector2.from_angle(lerpf(a,b,float(i)/8.))
        line(centre+ray*(radius+15.),centre+ray*(radius+22.+(i%2)*4.),color(WHITE,.72*env),3.1)
    var p:=centre+Vector2.from_angle(x)*radius
    dot(p,23.,color(COAL,env))
    ring(p,21.,color(target,env),4.2)
    cursor(p,env)
    for j in (3 if n.white else 2):
        var lead:=.13+.24*j
        var z:=smoothstep(lead,lead+.28,u)
        var tone:Color=[AQUA,PINK,GOLD][j]
        var angle:=lerpf(2.71,3.98,float(j)/(2. if n.white else 1.))
        var q:=centre+Vector2.from_angle(angle if to_daylight else 6.69-angle)*radius
        if z>.97:spark(q,clampf((u-lead-.28)*1.9,0.,1.),tone,6)

func exit_move():
    # Spinner circles the physical seal and releases a finisher on contact.
    var strength:=pulse(body_u,.0,.18,1.01,1.56)
    if strength<.01:return
    var z:=clampf(body_u,0.,1.)
    var r:=174.*scale
    var phi:float=.2+TAU*(.70*z+1.8*z*z)
    var axis:=Vector2.from_angle(phi)
    ring(centre,r+34.*(1.-z),color(PINK,strength*.84),4.4)
    arc(centre,r,PI*.5,PI*.5+TAU*z,color(COAL,strength),14.)
    arc(centre,r,PI*.5,PI*.5+TAU*z,color(WHITE,strength),9.)
    arc(centre,r,PI*.5,PI*.5+TAU*z,color(PINK,strength),5.)
    arc(centre,r-5.,phi-.85,phi+.01,color(WHITE,strength),5.)
    arc(centre,r-4.,phi+PI-.82,phi+PI,color(AQUA,strength),4.)
    var orbit:=centre+axis*r
    for i in range(1,11):
        var q:=centre+Vector2.from_angle(phi-.11*i)*r
        dot(q,13.-i,color(GOLD,(1.-float(i)/11.)*strength*.66))
    cursor(orbit,strength*(1.-smoothstep(.67,.88,u)),1.26)
    if u>=1:return
    for target in n.targets:
        var aim:Vector2=target+Vector2(59,-12)
        var rush:=Strike.rush(u,.64)
        var launch_t:=smoothstep(.636,.768,u)
        var ori:=centre-Vector2(r-7.,0.)
        var pos:=ori.lerp(aim,rush)
        ring(aim,33.+89.*(1.-rush),color(PINK,launch_t*.81),4.8)
        for i in 12:
            var f:=maxf(0.,rush-i*.023)
            dot(ori.lerp(aim,f),16.-i,color(PINK,launch_t*(1.-i/12.)*.79))
        cursor(pos,launch_t,1.37)

func contacts():
    var t:float=n.echo_age
    if t>.34:return
    var z:float=t/.34
    if n.echo=="options":
        arc(centre,(160.+75.*z)*scale,2.6,4.6,color(GOLD if to_daylight else AQUA,.89*(1.-z)),4.)
        return
    for target in n.echo_targets:
        var dest:Vector2=target+Vector2(47.,-9.)
        var tint:=GOLD
        if n.echo.begins_with("hit"):
            var i:=int(n.echo.right(1))-1
            dest=target_note(target,i)
            tint=[PINK,AQUA,GOLD][i]
        elif n.echo=="edit":
            dest=target+Vector2(77.,-5.)
            tint=Color("ff9169")
            for j in (2 if n.white else 1):
                var dir:=Vector2.from_angle(-.8+j*1.6)
                line(dest-dir*52.,dest+dir*52.,color(tint,1.-z),6.*(1.-z))
        elif n.echo=="exit_hit":
            tint=PINK
        ring(dest,10.+36.*smooth(z),color(tint,1.-z),2.9)
        spark(dest,z,tint,8)