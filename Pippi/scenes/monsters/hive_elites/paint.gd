extends "res://Pippi/scenes/monsters/ensemble/puppet.gd"

const MENU="res://Pippi/images/monsters/main_menu/"
const CIRCLE=preload(MENU+"circle.png")
const OVER=preload(MENU+"overlay.png")
const APPROACH=preload(MENU+"approach.png")
const CURSOR=preload(MENU+"cursor.png")
const MISS=preload("res://Pippi/images/monsters/hive_elites/miss.png")
const SUN:=Color("ffce47")
const HOT:=Color("ff536d")
const SKY:=Color("70dafa")
const VIOLET:=Color("b694ff")
var death:=0.0
var sink:=0.0
var drift:=0.0

func poly(values:Array)->PackedVector2Array:
    var path:=PackedVector2Array()
    for i in range(0,values.size(),2):path.append(Vector2(values[i],values[i+1]))
    return path
func tint(c:Color,a:float)->Color:return Color(c,clampf(a,0,1))
func stamp(image:Texture2D,p:Vector2,size:float,c:Color,angle:=0.0):
    if c.a<=0 or size<=0:return
    n.draw_set_transform_matrix(root*pose_at(p,angle))
    n.draw_texture_rect(image,Rect2(Vector2.ONE*(-size*.5),Vector2.ONE*size),false,c)
func render(actor):
    n=actor
    tex=n.texture
    clock=n.clock
    u=n.phase()
    kind=n.motion
    death=n.death_age
    sink=smoothstep(.15,.86,death)
    breath=sin(clock*3.08)
    drift=sin(clock*1.91)
    hit=pulse(n.hit_age,0,.029,.058,.22) if not n.dead else 0
    root=pose_at(Vector2(11*hit,0),2*hit)
    match n.species:
        "plate":platter()
        "cherry":cherry()
        "cursor":ghost()
    n.draw_set_transform(V)

func cherry():
    var p:=Vector2(3*drift,-69+5*breath)
    var s:=1.0
    var rot:=6*drift-19*hit
    var glow:=1.0
    var host=n.plate.get_ref() if n.plate else null
    if is_instance_valid(host) and host.is_inside_tree() and host.motion=="swallow":
        var t:=Strike.drive(host.phase(),.07,2.03)
        p=p.lerp(n.to_local(host.to_global(host.mouth))+Vector2(0,16),t)+Vector2(-41*arc(t),0)
        rot-=106*t
        glow=1-smoothstep(.18,.71,t)
        s=1-.96*smoothstep(.56,1,t)
    if n.toss_age<.53 and not n.dead:
        airborne_cherry(n.toss_origin,p,rot)
        return
    if n.dead:
        var t:=clampf(death/.62,0,1)
        p+=Vector2(31*t,-67*arc(t)+33*t)
        s*=1-.95*soft(t)
        rot+=96*t
        glints(Vector2(0,-68),t,HOT,94)
        for j in 9:
            var axis:=Vector2.from_angle(j*TAU/9)
            dot(Vector2(0,-68)+axis*(45+50*t)+Vector2(0,72*t*t),6*(1-t),tint(HOT,1-t))
    n.marker=p
    draw_cherry(p,s,rot,glow)

func airborne_cherry(start:Vector2,end:Vector2,angle:float):
    var f:float=clampf(n.toss_age/.53,0,1)
    var p:=start.lerp(end,1-(1-f)*(1-f))+Vector2(0,-62*arc(f))
    if n.species=="cherry":n.marker=p
    draw_cherry(p,.44+.56*soft(f),angle-360*(1-f)*(1-f),smoothstep(.04,.64,f))

func draw_cherry(p:Vector2,s:float,rot:float,glow:float):
    for i in 4:dot(p,(57+6*i+2*breath)*s,tint(HOT,.11*glow))
    ring(p,(58+4*breath)*s,tint(HOT,.86*glow),3)
    for j in 6:
        var f:=fmod(clock*.51+j/6.0,1)
        var k:=p+Vector2.from_angle(j*2.4)*(60+16*f)*s+Vector2(0,14*f)
        dot(k,(1.7+arc(f))*s,tint(IVORY,arc(f)*glow))
    part(Rect2(874,77,380,597),Vector2(1062,493),pose_at(p,rot),.238*s,WHITE,
        poly([1016,67,1254,67,1254,675,871,675,871,403,972,315,995,276]))

func leg(base:Vector2,side:int,flying:float,coil:float):
    var foot:=base+Vector2(side*(79+11*flying),61-19*flying)
    var rot:=1.35*breath+side*(17*flying-6*coil)+side*death*197
    foot+=Vector2(side*155*death,58*sink-83*arc(death/.68))
    part(Rect2(),Vector2(969,1174),pose_at(foot,rot,1.0,1.0-.12*coil),.192*(1-.55*sink),
        Color(.79,.79,.86) if side<0 else WHITE,
        poly([797,1122,913,1041,926,770,1064,723,1254,724,1254,1254,801,1254]))

var _front_rim:=PackedVector2Array([
    Vector2(0,212),Vector2(50,256),Vector2(74,276),Vector2(86,247),Vector2(108,222),
    Vector2(135,207),Vector2(164,199),Vector2(170,203),Vector2(157,259),Vector2(189,236),
    Vector2(202,239),Vector2(219,262),Vector2(242,329),Vector2(245,348),Vector2(263,323),
    Vector2(307,295),Vector2(322,296),Vector2(339,352),Vector2(344,377),Vector2(390,385),
    Vector2(401,331),Vector2(411,325),Vector2(437,339),Vector2(466,370),Vector2(471,389),
    Vector2(593,377),Vector2(604,338),Vector2(626,256),Vector2(636,253),Vector2(671,278),
    Vector2(691,304),Vector2(707,340),Vector2(726,329),Vector2(738,263),Vector2(757,255),
    Vector2(771,256),Vector2(793,272),Vector2(803,274),Vector2(797,244),Vector2(802,197),
    Vector2(815,195),Vector2(841,210),Vector2(860,238),Vector2(902,203),Vector2(921,267),
    Vector2(849,518),Vector2(608,531),Vector2(193,531),Vector2(0,375)])

# Extend the painted inside of the bowl to the hinge on either side. Both
# edges follow the same lid transform as the teeth, including recoil.
func palate(jaw:Transform2D):
    var vertices:=PackedVector2Array()
    var uv:=PackedVector2Array()
    var colors:=PackedColorArray()
    var indices:=PackedInt32Array()
    for i in 25:
        var x:=i/12.0-1.0
        var edge:=x*x
        var top:=jaw*Vector2(129*x,-39+45*edge)
        var bottom:=Vector2(134*x,-22+26*edge)
        for j in 4:
            var f:=j/3.0
            var q:=top.lerp(bottom,f)
            q.x+=sin(f*PI)*7*x
            vertices.append(root*q)
            uv.append(Vector2(453+x*(239+63*f),116+22*edge+65*f)/1254.0)
            var light:=.63+.38*f+.36*edge-.42*pow(edge,9)
            colors.append(Color(light,light*.96,light))
            if i>0 and j>0:
                var k:=i*4+j
                indices.append_array(PackedInt32Array([k-5,k-4,k-1,k-1,k-4,k]))
    n.draw_set_transform(V)
    RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),indices,vertices,colors,uv,
        PackedInt32Array(),PackedFloat32Array(),tex.get_rid())

func platter():
    var bite:=kind=="pounce"
    var lash:=kind in ["catch","graze"]
    var eat:=kind=="swallow"
    var toss:=kind=="toss"
    var hungry:float=n.fed
    var miss:=pulse(n.miss_age,0,.063,.13,.47)
    # One hop for the entire meal. Feet stay planted during the bites.
    var body_u:float=n.body_phase(u)
    var jaw_u:float=n.stroke(u,.53)
    var lunge:=Strike.rush(body_u,.755) if bite else 0.0
    var home:=Strike.retreat(body_u) if bite else 0.0
    var travel:=lunge*(1-home)
    var wind:=Strike.wind(body_u,.52,.75) if bite else Strike.wind(u,.52,.77) if lash else 0.0
    var lift:=arc(lunge)*(1-home)+.51*arc(home)
    var reach:=270.0
    if not n.targets.is_empty():
        reach=INF
        for target in n.targets:reach=minf(reach,maxf(120,-target.x-168))
    var recoil:=Strike.settle(u) if bite or lash or eat else 0.0
    var chew:=0.0
    if bite and n.beat_no>1 and u<1:
        chew=sin(PI*smoothstep(0,.98,u))
        recoil=Strike.settle(1.0+u)*(.96+.04*cos(n.beat_no*PI))
        recoil=lerpf(recoil,Strike.settle(u),smoothstep(.55,.96,u))
    var up:=Strike.strike(u,.58,2.14,.07,.84) if toss else 0.0
    var coil:=wind+.72*recoil+(.7*Strike.wind(u) if toss else 0.0)
    # The feet travel during the jump only. The jaw can draw back for the
    # next bite while the soles remain planted on the same patch of floor.
    var jump_x:float=-reach*travel
    var stance:=Vector2(jump_x+14.0*arc(travel)*(1-2*home),-65-56*lift)
    var y:float=10*coil-lift*68-9*chew-22*up
    var ground:=Vector2(29*wind+jump_x+23*chew-8*recoil,y)
    var body:=ground+Vector2(0,-65)
    oval(Vector2(jump_x,0),Vector2(121-42*lift,11),Color(0,0,0,.30-.1*lift))
    if bite and body_u>.8 and body_u<1.18 and n.beat_no<=2:
        var a:float=1-smoothstep(.99,1.18,body_u) if n.beat_no==1 else 1-smoothstep(0,.32,u)
        for j in 4:line(body+Vector2(88,-57+24*j),body+Vector2(135+55*j,-49+24*j),tint(IVORY,.46*a),3)
    for side in [-1,1]:leg(stance,side,lift,coil)
    var p:=body+Vector2(0,-38+2.7*breath+13*recoil+85*sink)
    var tilt:=2*drift-8*wind+12*travel-10*chew+6*miss+4*up+3.6*recoil
    var open:=.34+.052*breath+.08*hungry
    if eat:open+=.57*smoothstep(0,.54,u)-.98*Strike.strike(u,.84,2.13,.19,.92)
    var gape:=.72 if bite and n.progress!=2 else .57
    if bite:open+=gape*smoothstep(0,.57,jaw_u)-1.03*Strike.strike(jaw_u,.76,1.45,.15,.90)
    if lash:open+=.42*pulse(u,0,.60,1.15,1.84)
    if toss:open+=.55*pulse(u,.2,.94,1.11,1.67)
    if bite or eat:open-=gape*smoothstep(1.18,1.90,body_u)
    open=clampf(open-.42*miss,0,1)
    var scale:=1.0+.07*hungry-.47*sink
    var frame:=pose_at(p,tilt,scale*(1+.048*coil),scale*(1-.055*coil))
    n.mouth=frame*Vector2(-4,-19)
    n.marker=n.mouth
    var close:=Strike.strike(jaw_u,.76,1.45,.15,.90) if bite else Strike.strike(u,.84,2.13,.19,.92) if eat else miss
    var jaw_y:=-2-79*open+((29 if n.progress!=2 else 23) if bite else 14)*close
    if hungry>.01:
        for j in 7:
            var f:=fmod(clock*.79+j*.271,1)
            var q:=frame*Vector2((j-3)*42+6*sin(7*f+j),-30-116*f)
            var glow:=arc(f)*hungry
            dot(q,8*glow,tint(HOT,.23*glow))
            oval(q,Vector2(2.8,6.5)*glow,tint(HOT,glow),12*sin(clock+j))
            dot(q,1.8*glow,tint(IVORY,glow))
    if bite and travel>.26 and home<.01:
        for j in 3:
            var q:=p+Vector2(105,-43+j*31)
            line(q,q+Vector2(33+105*travel,8-7*j),tint(HOT,.63*travel),3.2)
    # The outside corners must stay inside the rim when the lid comes down.
    var seated:=smoothstep(-39,12,jaw_y)
    var jaw:=pose_at(Vector2(lerpf(-5+6*chew,-1,seated),jaw_y)+Vector2(-105*death,-105*arc(death/.72)),
        (7*wind-6*recoil-4*chew)*(1-seated)-68*death,1-.118*seated,1)
    var old:=root
    root=old*frame
    var fold:=smoothstep(-58,6,jaw_y)
    var bowl:=poly([0,195+50*fold,71,161+108*fold,154,144+62*fold,220,137+62*fold,468,105+40*fold,
        756,132+65*fold,846,156+100*fold,918,190+60*fold,918,328,814,519,608,531,196,531,0,355])
    part(Rect2(),Vector2(453,272),pose_at(V),.326,WHITE,bowl)
    if not n.dead and seated<.98:palate(jaw)
    if n.progress==1:
        oval(Vector2(1,-8),Vector2(27+2*breath,8),Color("6c1426"))
        ring(Vector2(1,-10),12+2*breath,tint(HOT,.65),2)
    if lash:
        var t:=Strike.rush(u,.76)*(1-Strike.release(u,.055,.88))
        var end:=Vector2(-71,-18)
        if not n.targets.is_empty():end=frame.affine_inverse()*(n.targets[0]+Vector2(41,0))
        var tip:=Vector2(-85,-23).lerp(end,t)
        var path:=PackedVector2Array()
        for j in 25:
            var f:=j/24.0
            path.append(tip.lerp(Vector2(39,12),f)+Vector2(0,-arc(f)*(16+42*arc(t))))
        strip(path,Rect2(0,920,795,328),19+8*(1-t))
    part(Rect2(0,535,879,359),Vector2(425,789),jaw,.331,WHITE.lerp(Color(1.22,.83,.77),hungry))
    # Real tooth silhouettes occlude the tongue and the tucked lid. Blending
    # the whole front rim here used to leave a second row of translucent teeth.
    part(Rect2(),Vector2(453,272),pose_at(V),.326,WHITE,_front_rim)
    if hungry>.01:
        for x in [-47,57]:
            var eye:=jaw*Vector2(x,-61)
            dot(eye,12,tint(HOT,hungry*.18))
            dot(eye,3.0,tint(SUN,hungry*.95))
    root=old
    # Start the toss on the release sound. The real target takes over at
    # exactly this flight time once the native block and buff hooks finish.
    if n.throwing and not n.dead:airborne_cherry(n.toss_origin,Vector2(122,-383),0)
    if n.dead:
        glints(n.marker,death/.55,SKY,142)
        for j in 8:
            var f:=clampf(death/.78,0,1)
            var q:Vector2=n.marker+Vector2((j-3.5)*46*f,142*f*f-(75+25*sin(j))*arc(f))
            line(q,q+Vector2.from_angle(7*f+j)*17,tint(IVORY,1-f),8)
    if n.echo_age<.28:
        var t:float=n.echo_age/.28
        if n.echo in ["catch","graze","pounce"]:
            for q in n.echo_targets:
                var dest:Vector2=q+Vector2(40,0)
                ring(dest,13+57*soft(t),tint(HOT,1-t),4)
                glints(dest,t,IVORY,63)
        elif n.echo in ["swallow","toss"]:glints(n.mouth,t,SUN,80)


func tail(frame:Transform2D,lag:float):
    # The painted ribbon bends over its length. Trim the head's lower point
    # out of the source strip, leaving the tip free to follow the body.
    var pts:=PackedVector2Array()
    var uv:=PackedVector2Array()
    var ids:=PackedInt32Array()
    for i in 37:
        var t:=i/36.0
        var bend:=smoothstep(.05,1,t)
        var cut:=914.0 if t<.39 and t>.246 else 864.0
        for j in 5:
            var h:=j/4.0
            var y:=lerpf(cut,1254,h)
            var p:=Vector2(27+t*184+lag*t*26,22+(y-1065)*.20)
            var drag:=lag*(1.0-.44*t)+.6*sin(clock*3.08-2.4*t)
            p.y+=bend*(24*sin(clock*3.8-t*5)+17*sin(clock*2.6-t*7)-53*t+drag*22)
            pts.append(root*frame*p)
            uv.append(Vector2(1253*t,y)/1254.0)
            if i>0 and j>0:
                var k:=i*5+j
                ids.append_array(PackedInt32Array([k-6,k-5,k-1,k-1,k-5,k]))
    n.draw_set_transform(V)
    RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),ids,pts,PackedColorArray([WHITE]),uv,
        PackedInt32Array(),PackedFloat32Array(),tex.get_rid())

func flame(p:Vector2,size:float,angle:float,a:float):
    if size<=0 or a<=0:return
    part(Rect2(899,275,290,410),Vector2(1013,546),pose_at(p,angle),size,tint(WHITE,a))

func ghost():
    var active:=kind in ["point","stream","finale"]
    # One wind-up and one follow-through for the entire run. Repeating the
    # full body lunge for each note made the cursor appear to stop and restart.
    var wind:=0.0
    var snap:=0.0
    var shock:=0.0
    if active:
        var time:float=n.cursor_time()
        var approach:float=n.TIMES[kind].x
        var entry:=clampf(1+time/approach,0,1)
        var end_time:float=time-(n.hits-1)*n.gap()
        var back:=clampf(end_time/n.times().y,0,1)
        wind=Strike.wind(entry,.26,.40)
        snap=Strike.drive(entry,.43,1.93)*(1-smoothstep(.04,.80,back))
        var beat_age:float=n.since_note if n.last_note>0 else 9.0
        shock=(1-smoothstep(.0,.105,beat_age))*(.58 if n.last_note<n.hits else 1.25)
        snap+=.18*shock-.16*pulse(back,.52,.73,.81,1.0)
    var broken:=pulse(n.break_age,0,.058,.13,.54)
    var loss:float=sin(minf(n.break_age,.81)*15.5)*exp(-4.9*n.break_age)
    var p:=Vector2(-32+6*drift+20*wind-32*snap+16*broken,-142+7*breath-8*wind+6*shock+21*broken+111*sink)
    p+=Vector2(8*loss,12*loss)
    n.marker=p
    var size:=1-.88*sink
    var frame:=pose_at(p,3*drift+8*wind-12*snap+9*broken+6*loss+100*death,size*(1+.05*snap),size*(1-.065*shock))
    oval(Vector2(-6,0),Vector2(83+4*breath,9),Color(0,0,0,.29))
    tail(frame,snap-.52*wind+.58*loss)
    var hood:=poly([4,0,1055,0,1055,245,900,310,862,494,818,607,714,628,642,852,493,853,415,917,387,917,342,856,199,820,28,570])
    part(Rect2(),Vector2(405,546),frame,.247,WHITE.lerp(Color(.76,.64,.94),broken),hood)
    var gain:float=n.progress/float(n.limit)
    var r:float=(55+3*breath+6*wind)*size
    for i in 5:dot(p,r+i*4*size,tint(SUN,(.036+.045*gain)*(1-broken)))
    if n.dead:
        glints(p,death/.61,SUN,129)
        for j in 9:
            var f:=clampf(death/.76,0,1)
            var q:=p+Vector2.from_angle(TAU*j/9+f)*131*f-Vector2(0,110*f)
            flame(q,.13*(1-f),j*47,1-f)
        return
    # A row of sockets remains legible even without colour. Only lit sockets
    # grow a flame. The marker belongs to this monster and never to a player.
    for j in n.limit:
        var offset:float=j-(n.limit-1)*.5
        var q:=Vector2(-25+42*offset,-22-3*absf(offset)+2*breath)
        oval(q,Vector2(15,10),INK)
        ring(q,10,Color("a68965"),2)
        if j<n.progress:
            var birth:float=smoothstep(.035*(j-n.old_combo),.20+.035*(j-n.old_combo),n.lit_age) if j>=n.old_combo else 1.0
            var f:float=.5+.5*sin(clock*7+j*1.6)
            dot(q,16+3*f,tint(SUN,.28*birth))
            flame(q+Vector2(-3,-6-2*f),(.118+.009*f)*birth,-18+6*sin(clock*4+j),birth)
            if birth<1:glints(q,birth,SUN,31)
        elif j<n.old_combo and n.break_age<.38:
            var f:float=n.break_age/.38
            flame(q+Vector2(offset*19*f,-44*f),.12*(1-f),-22+140*offset*f,1-f)
            glints(q,f,SKY,29)
    if n.break_age<.70:
        var t:float=n.break_age/.70
        stamp(MISS,p+Vector2(0,-10-39*t),95+17*arc(clampf(t*4,0,1)),tint(WHITE,1-smoothstep(.58,1,t)),9*t)
    if active:trace(p)

# Spread the run across the player so even a four-frame jump has a direction.
# There is enough space to see the next circles before the burst starts.
const STREAM:=[Vector2(159,29),Vector2(87,-63),Vector2(-19,-102),Vector2(-119,-44)]
const FINALE:=[Vector2(164,-72),Vector2(20,47),Vector2(-121,-62),Vector2(47,-135),Vector2(189,43),Vector2(-75,68)]

func lane(goal:Vector2,index:int)->Vector2:
    if kind=="point":return goal+Vector2(48,-9)
    return goal+(STREAM if kind=="stream" else FINALE)[clampi(index-1,0,5)]

func circle(at:Vector2,index:int,a:float,shrink:float,focus:float):
    if a<.005:return
    var col:=VIOLET if kind=="finale" else SKY
    var diameter:=84.0
    stamp(CIRCLE,at,diameter,tint(col,a))
    stamp(OVER,at,diameter,tint(WHITE,a))
    label(at,str(index),27,tint(WHITE,a))
    if focus>.01:stamp(APPROACH,at,diameter*(.96+1.12*shrink),tint(col,a*focus))

func route(p:Vector2,goal:Vector2,time:float)->Vector2:
    var spacing:float=n.gap()
    if time<0:
        var t:=clampf(1+time/float(n.TIMES[kind].x),0,1)
        # Pull the light back into the core, then send it towards the first note.
        var launch:=Strike.drive(t,.13,2.04)
        return p.lerp(lane(goal,1),launch)+Vector2(21*pulse(t,.01,.22,.28,.56),-78*arc(launch))
    var last:float=(n.hits-1)*spacing
    if time>=last:
        var t:=clampf((time-last)/n.times().y,0,1)
        var back:=smoothstep(.10,.98,t)
        return lane(goal,n.hits).lerp(p,back)+Vector2(0,78*arc(back))
    var i:=floori(time/spacing)+1
    var f:=clampf(time/spacing-(i-1),0,1)
    # No ease to zero at a note. The pointer changes direction at its centre.
    var travel:=f*(.74+.26*f)
    return lane(goal,i).lerp(lane(goal,mini(i+1,n.hits)),travel)

func paint_notes(goal:Vector2,time:float):
    var spacing:float=n.gap()
    var lead:float=n.TIMES[kind].x
    var next:int=n.last_note+1
    # Reveal the pattern during approach. A short look-ahead keeps the last
    # two crossings readable, without replaying a full approach for each hit.
    for i in range(n.hits,next-1,-1):
        var ahead:=i-next
        var due:float=(i-1)*spacing-time
        var show:=smoothstep(-lead+.035*i,-lead+.035*i+.16,time)
        var focus:=1-smoothstep(0,spacing,due) if i>1 else 1.0
        var a:=show*(1.0 if ahead==0 else (.69 if ahead==1 else .45 if ahead==2 else .26))
        var shrink:=clampf(due/(lead if i==1 else spacing),0,1)
        if ahead==0 and i>1:focus=1
        var point:=lane(goal,i)
        if i<n.hits and ahead<=1:
            var to:=lane(goal,i+1)
            var steps:=maxi(2,roundi(point.distance_to(to)/18))
            for j in range(1,steps):
                var q:=point.lerp(to,j/float(steps))
                if q.distance_to(point)>46 and q.distance_to(to)>46:dot(q,2.4,tint(IVORY,.64*a))
        if kind=="finale" and i>=n.hits-1:
            ring(point,54+6*focus,tint(SUN,a),4)
        circle(point,i,a,shrink,focus)
    for i in range(1,next):
        var age:float=maxf(time-(i-1)*spacing,n.since_note+(n.last_note-i)*spacing)
        var final_hit:bool=i==n.hits or (kind=="finale" and i==n.hits-1)
        var t:=age/(.26 if final_hit else .14)
        if t<0 or t>=1:continue
        var at:=lane(goal,i)
        var col:=SUN if final_hit else (VIOLET if kind=="finale" else SKY)
        var energy:=1-t
        dot(at,33*energy,tint(IVORY,.62*energy))
        ring(at,30+soft(t)*(69 if final_hit else 32),tint(col,energy),2+4*energy)
        glints(at,t,col,93 if final_hit else 47)
        if final_hit:
            ring(at,22+67*soft(t),tint(WHITE,energy*energy),3)
            for j in 4:
                var axis:=Vector2.from_angle(.32+j*PI*.5)
                line(at+axis*12,at+axis*(26+46*energy),tint(SUN,energy*energy),4)

func trace(p:Vector2):
    var time:float=n.cursor_time()
    var spacing:float=n.gap()
    var last:float=(n.hits-1)*spacing
    var back:=clampf((time-last)/n.times().y,0,1)
    var alpha:float=smoothstep(-n.TIMES[kind].x,-n.TIMES[kind].x*.78,time)*(1-smoothstep(.8,1,back))
    var length:=.075 if time<0 else minf(.138,spacing*1.82)
    for goal in n.targets:
        paint_notes(goal,time)
        # Include each corner explicitly, so even at low frame rates the
        # taper runs through the previous circle rather than cutting across it.
        var ts:=PackedFloat32Array()
        for j in 23:ts.append(time-length*(1-j/22.0))
        for i in n.hits:
            var beat:float=i*spacing
            if beat>time-length and beat<time:ts.append(beat)
        ts.sort()
        var prev:=route(p,goal,ts[0])
        for j in range(1,ts.size()):
            var at:=route(p,goal,ts[j])
            var t:=clampf(1-(time-ts[j])/length,0,1)
            if at.distance_to(prev)>.08:
                line(prev,at,tint(Color("ff971a"),.25*t*alpha),5+24*t)
                line(prev,at,tint(SUN,.94*t*alpha),2+13*t)
                line(prev,at,tint(IVORY,t*t*alpha),1+4*t)
            prev=at
        var pos:=route(p,goal,time)
        var flash:=1-smoothstep(0,.055,n.since_note) if n.last_note>0 else 0.0
        dot(pos,23+8*flash,tint(SUN,(.25+.22*flash)*alpha))
        stamp(CURSOR,pos,48+8*flash,tint(WHITE,alpha))
        dot(pos,4+3*flash,tint(IVORY,alpha))
