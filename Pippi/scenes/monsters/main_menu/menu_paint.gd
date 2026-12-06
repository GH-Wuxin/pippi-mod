extends RefCounted

const Strike=preload("res://Pippi/scenes/monsters/strike_motion.gd")

const BASE="res://Pippi/images/monsters/main_menu/"
const LOGO=preload(BASE+"cookie.png")
const WAVE=preload(BASE+"wave.png")
const BUTTONS=[preload(BASE+"play.png"),preload(BASE+"edit.png"),preload(BASE+"options.png"),preload(BASE+"exit.png")]
const CIRCLE=preload(BASE+"circle.png")
const RING=preload(BASE+"approach.png")
const OVERLAY=preload(BASE+"overlay.png")
const WHITE=Color.WHITE
const DARK=Color("20182c")
const PINK=Color("f068a9")
const AQUA=Color("5ee2fa")
const GOLD=Color("ffe75c")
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
func pointer(p:Vector2,a:float,r:=10.0):
    if a<=.01:return
    for i in 6:dot(p,r+3.0*i,color(GOLD,a*.075))
    dot(p,r+1.8,color(DARK,a*.9))
    dot(p,r,color(GOLD,a))
    dot(p,r*.42,color(WHITE,a))
func spark(p:Vector2,t:float,c:Color,count:=12):
    if t<0 or t>=1:return
    for i in count:
        var axis:=Vector2.from_angle(TAU*i/count+.33)
        var q:=p+axis*(12+(42+9*(i%3))*(1-pow(1-t,3)))
        line(q,q+axis*(1-t)*13,color(c if i%2 else WHITE,1-t),2.6)
func number(p:Vector2,k:int,size:int,a:float):
    var font:=ThemeDB.fallback_font
    var s:=str(k)
    var pos:=p+Vector2(-font.get_string_size(s,HORIZONTAL_ALIGNMENT_LEFT,-1,size).x*.5,size*.33)
    n.draw_string_outline(font,pos,s,HORIZONTAL_ALIGNMENT_LEFT,-1,size,3,color(DARK,a*.55))
    n.draw_string(font,pos,s,HORIZONTAL_ALIGNMENT_LEFT,-1,size,color(WHITE,a))

func render(actor):
    n=actor
    u=n.phase()
    kind=n.motion
    var death:float=n.death_age
    var t:float=n.intro if n.opening else (0.0 if n.waiting else 2.0)
    var open:=smoothstep(.42,1.05,t)
    var close:=smoothstep(.63,1.24,death)
    var slam:=pulse(u,.64,1.0,1.09,1.91) if kind=="exit_hit" else 0.0
    spread=open*(1-close)*(1-slam)
    alpha=1-smoothstep(1.48,2.28,death)
    if alpha<.001:return
    var greeting:=bell(t/.47)
    var pulse_beat:float=exp(-n.beat*8)*smoothstep(0,.055,n.beat)
    var kick:=pulse(u,.74,1,1.04,1.48)
    hit=pulse(n.hurt_age,0,.036,.076,.26)
    tick=pulse_beat
    var recoil:=pulse(u,.12,.57,.64,1)
    if kind.begins_with("hit") or kind in ["click","edit"]:
        recoil=Strike.wind(u,.56,.66)
        kick=Strike.strike(u,.63,2.26)+.34*Strike.settle(u)
    var bob:=sin(n.clock*2.14)*3.0
    var jitter:=sin(n.hurt_age*86)*hit
    centre=Vector2(lerpf(0,-109,spread)+hit*13+6*jitter+recoil*5-kick*7,
        -185+bob-8*recoil+5*kick-16*greeting)
    scale=(.97+.038*pulse_beat+.032*n.energy+.018*recoil-.037*kick-.055*hit)*(1+.065*greeting)
    if n.dead:scale*=1+.07*bell((death-1.16)/.55)-.83*smoothstep(1.49,2.27,death)
    if kind=="exit_hit":
        centre.x+=slam*10*sin(n.age*95)
        scale*=1+.08*recoil-.16*slam
    launch=centre+Vector2(-116,0)
    n.draw_set_transform(V)
    n.draw_set_transform(Vector2(0,1),0,Vector2(215-75*(1-spread),12))
    dot(V,1,color(Color.BLACK,.27))
    n.draw_set_transform(V)
    buttons()
    disc()
    if not n.dead:
        if kind.begins_with("hit") or kind=="click":play_move()
        elif kind=="edit":edit_move()
        elif kind=="options":options_move()
        if kind=="exit_hit":
            var rush:=Strike.rush(u,.72)
            for q in n.targets:
                var aim:Vector2=q+Vector2(46,-15)
                var pos:=centre.lerp(aim,rush)
                ring(aim,61+99*(1-rush),color(PINK,1-smoothstep(1,1.3,u)),5)
                dot(pos,43,color(PINK,1-smoothstep(1,1.23,u)))
                ring(pos,43,color(WHITE,1-smoothstep(1,1.23,u)),6)
        contacts()

func disc():
    var r:=162*scale
    dot(centre,r+11,color(DARK,.39))
    # The original cookie sits above the left ends of all four sliding rows.
    for j in 48:
        var a:=TAU*j/48
        var axis:=Vector2.from_angle(a)
        var bars:float=(.5+.5*sin(a*9+n.clock*3.1))*(.6+.4*sin(a*15-n.clock*4.7))
        var size:float=4+bars*(15+16*tick+21*n.energy)
        line(centre+axis*(r+3),centre+axis*(r+size),color(PINK,.19),4.4)
    var w:float=n.beat
    tex(WAVE,centre,Vector2.ONE*(r*2.04+43*w),color(WHITE,.18*(1-w)))
    if n.dead:
        var bye:=smoothstep(1.23,2.27,n.death_age)
        ring(centre,164+75*bye,color(PINK,bye*(1-bye)*2.1),6)
    var shine:=1.0+hit*.36
    tex(LOGO,centre,Vector2.ONE*(r*2.11),color(Color(shine,shine,shine),1.0))
    if not n.dead and n.row>=0:
        for j in 3:
            var start:=PI*.30+j*.15*PI
            var lit:bool=j<n.filled
            n.draw_arc(centre,r+9,start,start+.121*PI,26,color(DARK,.9),10,true)
            n.draw_arc(centre,r+9,start,start+.121*PI,26,color(GOLD if lit else WHITE,1.0 if lit else .34),6,true)
    if hit>.01:ring(centre,r,color(WHITE,hit*.86),5)
    if n.click_age<.28 and n.click_row>=0:
        var c:float=n.click_age/.28
        ring(centre,r+45*c,color(PINK,.65*(1-c)),4)

func buttons():
    if n.waiting:return
    var panel:=pulse(u,0,.38,1.36,1.97) if kind=="options" else 0.0
    for i in 4:
        var vis:=smoothstep(.44+i*.054,.96+i*.054,n.intro) if n.opening else 1.0
        vis*=1-smoothstep(.62+(3-i)*.035,1.19+(3-i)*.035,n.death_age)
        if kind=="exit_hit":vis*=spread
        if vis<.001:continue
        var active:float=n.lit[i]
        var focus:=smooth(active)
        var y:=centre.y+(i-1.5)*66
        var press:=pulse(n.click_age,0,.04,.06,.17) if n.click_row==i else 0.0
        var right:float=centre.x+154+(231+14*focus-9*press)*vis
        var left:=centre.x+41
        var width:=right-left
        var source:Texture2D=BUTTONS[i]
        var a:float=vis*(1-.92*panel)
        var sc:=.311
        var sw:=minf(source.get_width(),width/sc)
        var rect:=Rect2(right-sw*sc,y-27.68,sw*sc,55.36)
        var uv:=Rect2(source.get_width()-sw,0,sw,source.get_height())
        var tint:=Color(.83,.83,.92).lerp(Color(1.68,1.16,1.15),focus)
        if n.row==3 and i<3:tint*=.43
        if i==3:tint=Color(.48,.46,.54).lerp(Color(1.75,1.21,1.18),focus)
        n.draw_texture_rect_region(source,Rect2(rect.position+Vector2(0,4),rect.size),uv,color(DARK,.52*a))
        n.draw_texture_rect_region(source,rect,uv,color(tint,a))
        var high:=a*focus
        if high>.01:
            # Bright edge and extension remain readable without hue.
            line(Vector2(centre.x+143,y+24),Vector2(right-24,y+24),color(GOLD,high),2)
            if n.aiming:
                line(Vector2(centre.x+137,y-25),Vector2(right-16,y-25),color(WHITE,high*.78),2)
        if n.aiming and i==n.row:
            dot(Vector2(centre.x+181,y),4.5,color(WHITE,a))
    if n.pointer>.01 and spread>.1:
        var p:=centre+Vector2(182+3*sin(n.clock*3.5),(n.pointer_y-1.5)*66)
        pointer(p,n.pointer*spread*(1-panel),8.5)
    if n.click_age<.28 and n.click_row>=0:
        var t:float=n.click_age/.28
        var p:=centre+Vector2(182,(n.click_row-1.5)*66)
        ring(p,9+38*t,color(GOLD,1-t),2.6)
        spark(p,t,GOLD,7)

func lane(target:Vector2,index:int)->Vector2:
    var offsets:=[Vector2(105,-51),Vector2(17,21),Vector2(-119,-42)]
    return target+offsets[clampi(index-1,0,2)]
func note(p:Vector2,index:int,size:float,a:float,shrink:float):
    var c:=PINK if index!=2 else AQUA
    tex(CIRCLE,p,Vector2.ONE*size,color(c,a))
    tex(OVERLAY,p,Vector2.ONE*size,color(WHITE,a))
    number(p,index,roundi(size*.36),a)
    if shrink>0:tex(RING,p,Vector2.ONE*size*(.96+1.26*shrink),color(c,a))
func upcoming(p:Vector2,target:Vector2,index:int,a:float,shrink:float):
    if index>=(3 if n.white else 2):return
    var q:=lane(target,index+1)
    for j in range(2,7):
        dot(p.lerp(q,j/8.0),2.3,color(WHITE,a))
    note(q,index+1,83,a,shrink)

func play_move():
    if u>=1:return
    for target in n.targets:
        if kind=="click":
            var dest:Vector2=target+Vector2(51,-14)
            var t:=Strike.rush(u,.57)
            ring(dest,18+52*(1-t),color(GOLD,t),2.2)
            pointer(launch.lerp(dest,t)+Vector2(0,-28*bell(t)),1,10)
            continue
        var index:=int(kind.right(1))
        var p:Vector2=lane(target,index)
        var start:Vector2=launch if index==1 else lane(target,index-1)
        upcoming(p,target,index,.62*smooth(u),1-.46*u)
        var approach:=1-u if index==1 else .36*(1-u)
        note(p,index,83,smoothstep(0,.20,u) if index==1 else .62+.38*smooth(u),approach)
        var f:=Strike.rush(u,.54 if index==1 else .01)
        var origin:=start.lerp(p,f)+Vector2(0,-(63 if index==1 else 17)*bell(f))
        for j in range(6,0,-1):
            var q:=Strike.rush(u-(.024 if index==1 else .11)*j,.54 if index==1 else .01)
            dot(start.lerp(p,q)+Vector2(0,-(63 if index==1 else 17)*bell(q)),7-j*.7,color(GOLD,.4-j*.047))
        pointer(origin,1,10)

func edit_move():
    # Beatmap editor timeline. The marker selects a note, splits it, then
    # sends its pieces to the target before the game's own Wounds appear.
    var a:=pulse(u,.0,.26,1.16,1.86)
    var origin:=centre+Vector2(-274,-8)
    var w:=292.0
    var h:=94.0*a
    if a>.01:
        n.draw_rect(Rect2(origin-Vector2(w*.5,h*.5),Vector2(w,h)),color(Color("231b33"),a*.95),true)
        line(origin+Vector2(-146,-h*.5),origin+Vector2(146,-h*.5),color(PINK,a),3)
        for i in 17:
            var x:float=-128+i*16
            var height:float=31 if i%4==0 else (19 if i%2==0 else 10)
            line(origin+Vector2(x,-37*a),origin+Vector2(x,(-37+height)*a),color(WHITE,a*.52),1.9)
        for i in [-1,1]:
            var pos:Vector2=origin+Vector2(i*91,15*a)
            dot(pos,17*a,color(AQUA,.78*a))
            ring(pos,17*a,color(WHITE,a),2)
        var seek:=smoothstep(.13,.68,u)
        var x:=lerpf(-128,0,seek)
        line(origin+Vector2(x,-45*a),origin+Vector2(x,43*a),color(GOLD,a),2)
        if u<.73:
            dot(origin+Vector2(0,15*a),21*a,color(PINK,a))
            ring(origin+Vector2(0,15*a),21*a,color(WHITE,a),2)
        var box:=origin+Vector2(-30,-15)
        n.draw_dashed_line(box,box+Vector2(60,0),color(WHITE,a*seek),2,6)
        n.draw_dashed_line(box,box+Vector2(0,60),color(WHITE,a*seek),2,6)
        n.draw_dashed_line(box+Vector2(60,60),box+Vector2(60,0),color(WHITE,a*seek),2,6)
        n.draw_dashed_line(box+Vector2(60,60),box+Vector2(0,60),color(WHITE,a*seek),2,6)
        pointer(origin+Vector2(x,15),a*minf(1,1-smoothstep(.71,.93,u)))
    if u<.72 or u>=1:return
    var t:=Strike.rush(u,.80)
    for target in n.targets:
        for i in (2 if n.white else 1):
            var side:float=-1 if i==0 else 1
            var end:Vector2=target+Vector2(43,0)
            var p:Vector2=(origin+Vector2(0,15)).lerp(end,t)+Vector2(0,side*68*bell(t))
            var dir:=Vector2.from_angle(-.85+side*.41*bell(t))
            line(p-dir*26,p+dir*26,PINK,12)
            line(p-dir*27,p+dir*27,WHITE,3)
            spark(p,t,PINK,6)

func options_move():
    var a:=pulse(u,.06,.42,1.4,1.93)
    if a<.01:return
    var x:=centre.x+128
    var count:=3 if n.white else 2
    var top:=centre.y-count*32
    n.draw_rect(Rect2(x,top-9,246,count*64+18),color(Color("221b33"),.97*a))
    line(Vector2(x,top-9),Vector2(x+246,top-9),color(Color("be8cff"),a),3)
    for i in count:
        var c:Color=[AQUA,PINK,GOLD][i]
        var p:=Vector2(x+33,top+31+64*i)
        var f:=smoothstep(.21+i*.27/count,.60+i*.56/count,u)
        var start:=p+Vector2(29,0)
        var end:=p+Vector2(191,0)
        var handle:=start.lerp(end,.18+.69*f)
        if i==0:
            var pts:=PackedVector2Array([p+Vector2(-12,-13),p+Vector2(12,-13),p+Vector2(10,7),p+Vector2(0,16),p+Vector2(-10,7)])
            n.draw_colored_polygon(pts,color(c,a))
            n.draw_polyline(pts+PackedVector2Array([pts[0]]),color(WHITE,a),2,true)
        elif i==1:
            line(p+Vector2(0,-14),p+Vector2(0,15),color(c,a),6)
            line(p+Vector2(-11,-3),p+Vector2(0,-14),color(c,a),6)
            line(p+Vector2(11,-3),p+Vector2(0,-14),color(c,a),6)
        else:
            n.draw_colored_polygon(PackedVector2Array([p+Vector2(4,-15),p+Vector2(-11,3),p+Vector2(0,3),p+Vector2(-4,15),p+Vector2(13,-4),p+Vector2(3,-4)]),color(c,a))
        line(start,end,color(WHITE,a*.25),5)
        line(start,handle,color(c,a),6)
        dot(handle,9,color(WHITE,a))
        dot(handle,6,color(c,a))
        if f>.94:spark(handle,clampf((u-.60-i*.56/count)/.36,0,1),c,6)
        if i==clampi(int((u-.22)*count/.77),0,count-1):pointer(handle+Vector2(0,7),a,7)

func contacts():
    var t:float=n.echo_age
    if t>.42:return
    var f:=t/.42
    if n.echo=="options":
        ring(centre,163+83*f,color(AQUA,.85*(1-f)),4)
        spark(centre+Vector2(0,-143),f,GOLD,10)
        return
    for target in n.echo_targets:
        var dest:Vector2=target+Vector2(51,-14)
        var c:=GOLD
        if n.echo.begins_with("hit"):
            var index:=int(n.echo.right(1))
            dest=lane(target,index)
            c=AQUA if index==2 else PINK
            note(dest,index,83+29*f,(1-f)*(1-f),0)
        elif n.echo=="edit":
            c=PINK
            for j in (2 if n.white else 1):
                var dir:=Vector2.from_angle(-.8+j*1.6)
                line(dest-dir*52,dest+dir*52,color(c,1-f),6*(1-f))
        ring(dest,19+48*smooth(f),color(c,1-f),3)
        spark(dest,f,c,12)
        # Keep the approach circle through the pause between hits.
        if n.echo.begins_with("hit") and (kind==n.echo or kind=="idle"):
            var k:=int(n.echo.right(1))
            var hold:=1-smoothstep(.31,.42,t)
            upcoming(dest,target,k,.62*hold,lerpf(.54,.36,smoothstep(0,.18,t)))
            pointer(dest,hold if k<(3 if n.white else 2) else 1-f,10)
