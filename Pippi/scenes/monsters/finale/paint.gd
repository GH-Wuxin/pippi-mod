extends "res://Pippi/scenes/monsters/ensemble/puppet.gd"

const RED:=Color("ff555b")
const BLUE:=Color("42dfff")
const DARK:=Color("201827")
const LIME:=Color("a0ff9a")
const MISS=preload("res://Pippi/images/monsters/hive_elites/miss.png")
var enter:=0.0
var swing:=0.0
var snap:=0.0
var follow:=0.0
var pull:=0.0
var pressure:=0.0
var lift:=0.0
var nod:=0.0
var kick:=0.0
var drop:=0.0
var head:=V
var marker:=V
var origin:=V
var red:=true
var accent:=IVORY
var indices:=PackedInt32Array()

func tint(c:Color,a:float)->Color:return Color(c,clampf(a,0,1))
func spin(p:Vector2,deg:float)->Vector2:return p.rotated(deg_to_rad(deg))
func star(p:Vector2,r:float,c:Color,angle:=0.0):
    var pts:=PackedVector2Array()
    for i in 10:pts.append(p+Vector2.from_angle(angle-PI/2+i*PI/5)*r*(1.0 if i%2==0 else .46))
    n.draw_set_transform_matrix(root)
    if r>.1:n.draw_colored_polygon(pts,c)
func shard(p:Vector2,r:float,c:Color):
    n.draw_set_transform_matrix(root)
    if r>.1:n.draw_colored_polygon(PackedVector2Array([p+Vector2(0,-r),p+Vector2(.75*r,0),p+Vector2(0,r),p-Vector2(.75*r,0)]),c)
func disc(p:Vector2,r:float,c:Color,face:=true):
    dot(p,r+3,DARK);dot(p,r,WHITE);dot(p,r*.86,c)
    if face:
        for x in [-1,1]:oval(p+Vector2(x*r*.36,-r*.12),Vector2(r*.083,r*.16),DARK)
        line(p+Vector2(-r*.18,r*.18),p+Vector2(0,r*.29),DARK,1.7)
        line(p+Vector2(0,r*.29),p+Vector2(r*.18,r*.18),DARK,1.7)
func colour(a)->Color:
    if a.species=="agent":return GOLD
    if a.species=="mage":return BLUE if a.motion=="early" else ROSE
    if a.species in ["long","short"]:return AQUA
    if a.species.begins_with("guard"):return BLUE if a.val(0) in [0,3] else ROSE
    if a.motion=="gem":
        var left:int=a.beat_no-(1 if a.val(4)>0 else 0)
        for j in a.val(0):
            if a.val(2)&(1<<j):continue
            left-=1
            if left==0:return BLUE if a.val(3)&(1<<j) else RED
    if a.motion in ["rim","jab"] or (a.motion in ["pair","roll"] and a.beat_no%2==0):return BLUE
    return RED
func destination(a,q:Vector2)->Vector2:
    var j:int=a.beat_no-1
    match a.motion:
        "gem":return q+Vector2([74,-54,31,-67,82][j%5],[-52,-13,65,-74,15][j%5])
        "dance","cheer","roll","rim","pair":return q+Vector2(-37 if j%2 else 47,-56+j%3*47)
        "drop","jack","key","lift":return q+Vector2(12,56)
        _:return q+Vector2(25,0)

var overlays_only:=false
func render(actor):
    n=actor
    tex=n.sheet
    kind=n.motion
    clock=n.clock+n.y_phase
    breath=sin(clock*3.2)
    dying=n.death_age
    drop=smoothstep(.13,.79,dying)
    hit=pulse(n.hurt_age,0,.027,.061,.22) if not n.dead else 0
    u=n.phase()
    enter=n.body_phase(u) if kind!="idle" else 0.0
    swing=n.stroke(u,.43) if kind!="idle" else 0.0
    pull=Strike.wind(enter,.56,.77)
    snap=Strike.strike(swing,.65,1.69,.09,.89)
    follow=Strike.settle(swing)
    pressure=Strike.strike(enter,.72,1.58,.18,.88)
    lift=arc(clampf(enter/2,0,1))
    kick=1-smoothstep(0,.087,n.since)
    accent=colour(n)
    red=accent!=BLUE
    origin=Vector2(-80,-148)
    root=Transform2D.IDENTITY
    var w:=105.0 if n.species in ["chirou","agent","ryuta","mage"] else 164.0 if n.species=="taiko" else 68.0
    if not overlays_only:oval(Vector2(0,1),Vector2(w*(1-.4*drop),10),Color(0,0,0,.33))
    root=pose_at(Vector2(17*hit+32*drop,drop*54),2*hit+drop*16,1-.3*drop,1-.68*drop)
    match n.species:
        "short","long":notes()
        "mage":mage()
        "chirou":chirou()
        "taiko":machine()
        "ryuta","agent":dancers()
        _:guard()
    root=Transform2D.IDENTITY
    if n.dead:
        glints(marker,dying/.64,accent,156)
        for j in 12:
            var v:=Vector2.from_angle(j*TAU/12)*dying*260
            v.y+=380*dying*dying-120*dying
            shard(marker+v,11*(1-drop),GOLD if j%2 else accent)
    else:
        attack_fx()
        if n.cue_age<.32:glints(head,n.cue_age/.32,GOLD if n.signal_kind in ["clear","pop"] else accent,61)
    for e in n.echoes:
        var f:float=e[1]/(.29 if e[3] else .16)
        if f>=1:continue
        var p:Vector2=e[0]
        var c:Color=e[2]
        var r:=91.0 if e[3] else 52.0
        ring(p,18+r*(1-pow(1-f,3)),tint(c,1-f),2+6*(1-f))
        glints(p,f,c,r)
        if e[3]:ring(p,14+.8*r*soft(f*1.8),tint(IVORY,(1-f)*(1-f)),3)
    n.draw_set_transform(V)

func notes():
    var short_note:bool=n.species=="short"
    var hold:float=n.charge
    var broken:bool=n.val(1)>0
    var tap:=kind in ["jack","drop","lift","loose","tail"]
    var hop:=0.0
    if tap:hop=-39*Strike.wind(swing,.49,.72)+11*follow-11*arc(maxf(0,swing-1))
    if short_note:
        marker=Vector2(6*breath-18*snap,-57+hop)
        if not overlays_only:part(Rect2(16,486,448,328),Vector2(238,658),pose_at(marker,4*breath-13*pull+9*snap,1+.19*follow,1-.19*follow),.394)
        head=marker-Vector2(0,78)
        if not n.masked:
            for j in n.val(0):
                var q:=head+Vector2((j-(n.val(0)-1)*.5)*17,0)
                line(q-Vector2(5,0),q+Vector2(5,0),IVORY,5)
    else:
        var stretch:=1+.11*hold-.37*float(broken)+.035*breath+.18*pull-.12*follow
        if kind=="hold":stretch+=.12*pressure
        var lash:=snap if kind=="tail" else 0.0
        marker=Vector2(5*breath-55*lash,-121+hop)
        # Pin the cap to the lane. The head hangs below it and swings on release.
        var cap:=marker-Vector2(0,135+14*hold)
        if not overlays_only:
            var pts:=PackedVector2Array()
            var uv:=PackedVector2Array()
            var ids:=PackedInt32Array()
            for i in 25:
                var t:=i/24.0
                var mid:=cap+Vector2(14*sin(clock*3+t*4)*t-116*lash*t*t+39*float(broken)*sin(t*PI),t*252*stretch)
                for side in [-1,1]:
                    pts.append(root*(mid+Vector2(side*83,0).rotated(lash*t*.42)))
                    uv.append(Vector2(814+side*268,815*t)/tex.get_size())
                if i>0:
                    var j:=2*i
                    ids.append_array(PackedInt32Array([j-2,j-1,j,j,j-1,j+1]))
            n.draw_set_transform(V)
            RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),ids,pts,PackedColorArray([WHITE]),uv,PackedInt32Array(),PackedFloat32Array(),tex.get_rid())
        head=cap+Vector2(0,-10)
        if hold>.01:
            var c:=RED if broken else AQUA
            line(head-Vector2(65,0),head+Vector2(65,0),tint(c,hold),5)
            if broken:
                for i in [-1,1]:line(head+Vector2(-13,i*12),head+Vector2(13,-i*12),RED,6)
    origin=marker+Vector2(-41,0)

func mage():
    var heavy:=kind=="late"
    var sign_x:float=n.swing
    var a:=sign_x*31+2*breath+(-65 if heavy else 55)*snap
    if kind=="tune":a=42*sin(enter*TAU)*lift
    var pose:=pose_at(Vector2(14*pull-19*snap,0),3*pull-5*snap,1+.045*follow,1+.014*breath-.06*follow)
    root=root*pose
    if not overlays_only:part(Rect2(1110,0,810,819),Vector2(1519,795),Transform2D.IDENTITY,.362)
    var pivot:=Vector2(4,-191)
    var bob:=pivot+spin(Vector2(0,-52),a)
    var watch:=Vector2(-43,-90)
    if not overlays_only:
        line(pivot,bob,GOLD,5);dot(pivot,6,DARK);dot(bob,9,GOLD);dot(bob,4,IVORY)
        for j in 12:
            var v:=Vector2.from_angle(j*PI/6)
            line(watch+v*19,watch+v*22,DARK,2)
        var angle:=clock*.9+sign_x+.45*snap+TAU*soft(enter*.5)*float(kind=="tune")
        line(watch,watch+Vector2.from_angle(angle)*19,DARK,3)
        line(watch,watch+Vector2.from_angle(angle*2.1)*14,Color("9e3729"),2.7)
        dot(watch,3,DARK)
    marker=Vector2(0,-143);head=bob;origin=pose*watch
    if not n.masked:
        var next:float={"EARLY_MOVE":0,"LATER_MOVE":1,"LATE_MOVE":1,"LATE_AGAIN_MOVE":0,"EARLIER_MOVE":-1,"EARLY_AGAIN_MOVE":-1}.get(n.intent,0)
        for j in [-1,0,1]:
            var q:=Vector2(-34+34*j,-170)
            var c:=BLUE if j<0 else RED if j>0 else GOLD
            ring(q,8,c,2)
            if j==next:shard(q,6,c)

func guard():
    var lane:int="dfjk".find(n.species.right(1))
    var c:=BLUE if lane in [0,3] else ROSE
    var down:=snap*23-15*pull+5*follow
    var pos:=Vector2(0,-78+down*.46)
    var tr:=pose_at(pos,1.6*breath-3*snap,1+.07*follow,1-down/160+.013*breath)
    if not overlays_only:part(Rect2(0,0,1312,1199),Vector2(650,620),tr,.137)
    var key:=tr*Vector2(-5,-52)
    if not overlays_only:label(key+Vector2(0,11),"DFJK"[lane],37,INK)
    head=key;marker=pos;origin=key
    if n.masked:return
    for j in 2:
        var note:int=n.val(j+1)
        var p:=Vector2(-3,(-268 if overlays_only else -176)-j*29+snap*17*(1-j))
        var ink:=tint(c,1-.42*j)
        line(p-Vector2(37,0),p+Vector2(37,0),Color(0,0,0,.56),20)
        if note in [1,2,3,4]:
            line(p-Vector2(27,0),p+Vector2(27,0),ink,6)
            if note==3:line(p+Vector2(-27,-8),p+Vector2(27,-8),ink,4)
            if note in [2,4]:line(p,p+Vector2(0,-15 if note==2 else 14),ink,12)
        if note==5:star(p,12,GOLD)

# Character sheets have independent limbs. Warp the coat, ribbons and cape
# with a weighted mesh. The same function supplies the actual shoulder joints.
var shift:=V
var lean:=0.0
var hip:=0.0
var cloth:=0.0
var feet:=V
var scale_body:=.34
func joint(p:Vector2)->Vector2:
    var v:=(p-feet)*scale_body
    var w:=clampf(-v.y/195,0,1)
    var q:=v+shift*w+Vector2(hip*sin(w*PI),0)
    q+=Vector2(-v.y*lean*w,0)
    var fabric:=smoothstep(52,148,v.x)*smoothstep(21,111,-v.y)
    if n.species=="agent":fabric=0
    q.y+=fabric*cloth*(.62+.38*sin(clock*5.7+v.x*.034))
    if n.species=="ryuta":q.y+=smoothstep(30,105,v.x)*smoothstep(222,257,-v.y)*cloth*.75
    return q
func fabric_mesh(rect:Rect2):
    var pts:=PackedVector2Array()
    var uv:=PackedVector2Array()
    var build:=indices.is_empty()
    for y in 27:
        for x in 21:
            var p:=rect.position+rect.size*Vector2(x/20.0,y/26.0)
            pts.append(root*joint(p));uv.append(p/tex.get_size())
            if build and x*y>0:
                var k:=y*21+x
                indices.append_array(PackedInt32Array([k-22,k-21,k,k-22,k,k-1]))
    n.draw_set_transform(V)
    RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),indices,pts,PackedColorArray([WHITE]),uv,PackedInt32Array(),PackedFloat32Array(),tex.get_rid())

# Continuous left/right hand transfer between native contacts.
func alternate()->float:
    var sign_x:=1.0 if n.beat_no%2==1 else -1.0
    if n.beat_no==1 or u>=1:return sign_x
    return sign_x*lerpf(-1,1,smoothstep(.08,.86,u))

func dancers():
    var agent:bool=n.species=="agent"
    var bow:=Strike.strike(enter,.22,1.45,.25,.93) if kind in ["bow","freeze"] else 0.0
    var change:=alternate()
    var side:=change*pressure
    var cross:=float(kind in ["dance","cheer"])
    var pose:=float(kind in ["pose","shout","rally"])
    var turn:=sin(PI*enter)*lift if kind=="spin" else 0.0
    feet=Vector2(428,1006) if agent else Vector2(345,1006)
    scale_body=.341 if agent else .334
    shift=Vector2(7*breath+24*pull-18*pressure+side*cross*26+turn*47,4*breath+13*follow+24*bow+12*pull-17*pose*pressure)
    lean=.07*pull-.14*snap-.28*bow+.095*turn
    hip=22*side+11*sin(clock*3.5)
    cloth=10+26*pressure+19*follow-13*pull+17*bow
    var far:=joint(Vector2(515,252) if agent else Vector2(298,322))
    var near:=joint(Vector2(306,247) if agent else Vector2(461,323))
    var ready:=.5+.5*breath
    marker=joint(feet-Vector2(0,490))
    head=joint(feet-Vector2(0,843))
    if agent:
        # The mic stays in the far hand. Tilt the shoulder to bring it
        # toward his mouth, then lead the next beat with the free hand.
        var mic_angle:float=-12+7*ready-21*pose*pressure-14*cross*side+14*turn
        part(Rect2(1004,301,407,337),Vector2(1342,471),pose_at(far,mic_angle,-1,1),.305)
        fabric_mesh(Rect2(0,0,742,675))
        fabric_mesh(Rect2(0,675,900,349))
        if kind=="dance" and n.intent=="POSE_MOVE":
            for j in [2,1]:
                part(Rect2(773,73,653,182),Vector2(1341,174),pose_at(near+Vector2(j*8,0),-26+24*side-j*12),.322,tint(GOLD,.15*(3-j)))
        var angle:float=-52+6*ready-18*pull+55*snap+48*pose*pressure+39*side*cross+39*bow+51*turn
        if kind in ["spin","freeze"]:
            part(Rect2(),Vector2(1352,788),pose_at(near,angle),.32,WHITE,
                PackedVector2Array([Vector2(902,615),Vector2(1055,615),Vector2(1166,708),Vector2(1460,701),Vector2(1460,963),Vector2(900,963)]))
        else:
            part(Rect2(773,73,653,182),Vector2(1341,174),pose_at(near,angle),.322)
        origin=near+spin(Vector2(-177,-5),angle)
    else:
        var far_angle:float=-45+7*ready+42*snap+7*pose*pressure-36*side*cross
        if not overlays_only:part(Rect2(1080,311,418,354),Vector2(1406,512),pose_at(far,far_angle),.32,Color(.84,.84,.89))
        if not overlays_only:fabric_mesh(Rect2(0,0,849,1024))
        var angle:float=-58+5*ready-13*pull+56*snap-7*pose*pressure+30*cross*side-9*bow
        if kind in ["stomp","bow"]:
            if not overlays_only:part(Rect2(830,683,705,198),Vector2(1449,779),pose_at(near,angle),.308)
        else:
            if not overlays_only:part(Rect2(878,110,649,204),Vector2(1440,206),pose_at(near,angle),.31)
        origin=near+spin(Vector2(-169,0),angle)
    if n.masked:return
    var count:int=n.val(0)
    if agent and n.values.size()>3:
        var players:int=n.values.size()-2
        for i in players:
            var mark:=Vector2((i-(players-1)*.5)*25,-51)
            dot(mark,10,DARK)
            star(mark,9,GOLD if n.val(i+2)>0 else Color("6b6580"))
    if not agent:
        if n.val(2)<=0:return
        # One row of three, three and seven lamps. The active group lights
        # from left to right on contact and stays lit through recovery.
        for i in 3:
            var group_size:=7 if i==2 else 3
            var active:bool=i+1==n.val(2)
            var played:int=n.beat_no-(0 if n.landed else 1) if kind=="cheer" else 0
            for k in group_size:
                var mark:=Vector2([-105,-43,51][i]+(k-(group_size-1)*.5)*15,-18)
                var lit:bool=i+1<n.val(2) or (active and k<played)
                dot(mark,8,DARK)
                dot(mark,5.8,GOLD if lit else RED if active else Color("695665"))
                if active:ring(mark,7,IVORY,1.3)
                if active and k==played-1 and n.since<.16:ring(mark,9+52*n.since,tint(GOLD,1-n.since/.16),2)
        return
    if count<=0:return
    var on:int=n.val(1)
    for j in count:
        var p:=Vector2((j-(count-1)*.5)*39,-14)
        var lit:bool=j<on
        dot(p,16,DARK)
        star(p,15 if lit else 11,GOLD if lit else Color("6b6580"),-.2+turn)
        if j==on-1 and n.cue_age<.29:glints(p,n.cue_age/.29,GOLD,21)

func gem(p:Vector2,blue:bool,s:float,angle:=0.0,a:=1.0):
    var x:=1303 if blue else 922
    part(Rect2(x,548,303,270),Vector2(x+150,671),pose_at(p,angle),s/280,tint(WHITE,a))
func chirou():
    var nod_down:=pulse(enter,.03,.85,1.23,1.93) if kind=="perfect" else 0.0
    var cutting:=kind=="cut"
    var big:=kind=="facet"
    var both:=float(cutting or big or kind=="gem")
    var alt:=alternate()
    var focus:float=n.gear
    feet=Vector2(363,879)
    scale_body=.429
    shift=Vector2(4*breath+14*pull-17*pressure,4*breath+9*follow+11*nod_down-6*lift)
    lean=.041*pull-.064*snap-.07*nod_down
    hip=3*breath-6*pressure
    cloth=12+8*focus-21*pull+46*pressure+18*follow
    var far:=joint(Vector2(310,401))
    var near:=joint(Vector2(393,412))
    var playing:=float(kind in ["rim","don","facet","gem","cut"])
    var far_hit:float=snap*playing*(1 if both>0 else clampf(.5+.5*alt,0,1))
    var near_hit:float=snap*playing*(1 if both>0 else clampf(.5-.5*alt,0,1))
    var fa:float=-24+3*breath+49*pull-42*far_hit+12*focus-13*nod_down
    var na:float=-61+4*sin(clock*2.9)+62*pull-37*near_hit+16*focus-8*nod_down
    # Both roots sit under the cape clasp. The far stick reaches the rim
    # from behind the silhouette. The close wrist is bent above the skirt.
    fabric_mesh(Rect2(112,0,683,897))
    part(Rect2(798,181,449,270),Vector2(1187,249),pose_at(far,fa),.315,Color(.93,.93,1))
    part(Rect2(1342,31,266,402),Vector2(1543,262),pose_at(near,na),.30)
    # The cape overlaps both shoulder pivots.
    part(Rect2(),Vector2(364,388),pose_at(joint(Vector2(364,388))),scale_body,WHITE,
        PackedVector2Array([Vector2(314,360),Vector2(385,347),Vector2(437,372),Vector2(466,421),Vector2(421,417),Vector2(353,383),Vector2(303,419),Vector2(275,441)]))
    marker=joint(Vector2(360,430));head=joint(Vector2(359,237))
    origin=far+spin(Vector2(-113,-10),fa) if alt>0 else near+spin(Vector2(-39,-62),na)
    # A taiko judgement ring and a short lane, kept below the face.
    var drum:=Vector2(-143,-149)
    for i in range(4,0,-1):
        var q:=drum-Vector2(31*i,0)
        line(q-Vector2(15,0),q+Vector2(16,0),tint(DARK,.22+.1*(4-i)),30)
    ring(drum,28,IVORY,3);ring(drum,21,IVORY,2)
    if playing>0 and kind!="gem" and not cutting:
        var f:=clampf(u,0,1)
        if f<1:disc(drum-Vector2(121*(1-f),0),23 if big else 15,accent)
        if n.since<.18:glints(drum,n.since/.18,GOLD,41)
        origin=drum
    if focus>.01:
        for j in 2:
            var q:=Vector2(92+28*j,-245+11*sin(clock*3+j))
            gem(q,j==1,30*focus,12*sin(clock+j))
    if n.masked:return
    var size:int=n.val(0)
    var judged:int=n.val(1)
    var matches:int=n.val(2)
    var first_note:bool=n.val(4)>0
    var offset:=30 if first_note else -30
    if size>0:
        var note:=Vector2((-1 if first_note else 1)*(size*28+4),-35)
        ring(note,31+breath*2,GOLD,2.5)
        disc(note,26,RED)
    for j in size:
        var p:=Vector2((j-(size-1)*.5)*56+offset,-35)
        var blue:bool=(n.val(3)&(1<<j))!=0
        var col:=BLUE if blue else RED
        var good:bool=(matches&(1<<j))!=0
        dot(p,24,tint(DARK,.89))
        if good:
            ring(p,16,GOLD,3)
            star(p,13,GOLD,.23*clock)
            if kind=="perfect":glints(p,clampf(enter-j*.055,0,1),GOLD,55)
        else:
            gem(p,blue,39,0,.48 if j<judged else 1.0)
            if blue:ring(p,23,col,2)
            else:dot(p+Vector2(0,17),3,IVORY)
            if j<judged:
                line(p+Vector2(0,-18),p+Vector2(-5,1),IVORY,3)
                line(p+Vector2(-5,1),p+Vector2(6,-3),IVORY,3)
                line(p+Vector2(6,-3),p+Vector2(1,17),IVORY,3)
        if j==judged:ring(p,27+2*breath,IVORY,3)
        if j==judged-1 and n.cue_age<.29:glints(p,n.cue_age/.29,GOLD if good else col,24)

func hose(socket:Vector2,fist:Vector2,side:int,reach:float,slack:=0.0):
    var droop:float=-48*slack
    var end:=fist+spin(Vector2(47,0),droop)
    var bend:=socket.lerp(end,.47)+Vector2(45*side,-137-26*breath-40*n.gear)*(1-.71*reach)
    bend+=Vector2(23,49)*slack
    if side<0:bend=socket.lerp(end,.42)+Vector2(-9,92-29*reach)
    var pts:=PackedVector2Array()
    for j in 33:
        var t:=j/32.0
        pts.append(socket.lerp(bend,t).lerp(bend.lerp(end,t),t))
    strip(pts,Rect2(1155,689,465,122),21)
    ring(socket,24,Color("da9a28"),5)
    var rect:=Rect2(1180,27,424,305) if side<0 else Rect2(1173,336,422,321)
    var pivot:=Vector2(1371,179) if side<0 else Vector2(1372,486)
    part(rect,pivot,pose_at(fist,droop-8+8*reach+4*breath,1+.13*reach,1-.11*reach),.308)
    if reach>.57:
        for j in 3:
            line(fist+Vector2(63,19*j-22),fist+Vector2(108+34*j,19*j-22),tint(IVORY,.63*reach),3)
func machine():
    var gear:float=n.gear
    var vent:=lift if kind=="vent" else 0.0
    var double:=kind=="bass"
    var flat:bool=n.val(0)>0 and n.val(1)>=n.val(0) and not n.masked
    var alt:=alternate()
    var in_attack:=kind in ["roll","pair","jab","crush","bass"]
    var l:float=snap*(1 if double else (.5+.5*alt)) if in_attack else 0.0
    var r:float=snap*(1 if double else (.5-.5*alt)) if in_attack else 0.0
    if kind=="crush":
        l=snap if n.beat_no==1 else 0.0
        r=snap if n.beat_no==2 else 0.0
    var sq:=.013*breath+.095*follow+.13*vent+.07*pull
    var frame:=pose_at(Vector2(28*pull-14*snap+6*kick,0),3*pull-2.8*snap,1+sq*.32,1-sq)
    marker=frame*Vector2(0,-119)
    head=frame*Vector2(-138,-169)
    var left:=frame*Vector2(-36,-137)
    var right:=frame*Vector2(95,-137)
    var a:=left+Vector2(-151+39*pull-(171 if double else 138)*l,59+7*breath-35*pull+18*vent-32*l)
    var b:=right+Vector2(-27+39*pull-(334 if double else 289)*r,68-6*breath-65*pull+14*vent-21*r)
    var drop_t:float=smoothstep(0,.24,n.cue_age) if flat else 0.0
    if flat:
        b+=Vector2(73,4+3*sin(clock*5))*drop_t
        a+=Vector2(17,-16)*(1-l)
        if n.cue_age<.55:glints(b,n.cue_age/.55,IVORY,59)
    if not overlays_only:part(Rect2(),Vector2(582,794),frame,.348,WHITE,PackedVector2Array([Vector2(61,101),Vector2(1113,101),Vector2(1113,652),Vector2(1002,652),Vector2(1002,849),Vector2(61,849)]))
    if not overlays_only:hose(left,a,-1,l);hose(right,b,1,r,drop_t)
    origin=(a if l>=r else b)-Vector2(52,0)
    if not overlays_only:
        for j in 3:
            var q:=frame*Vector2(-26+j*18,-115)
            dot(q,7,DARK);dot(q,5,[LIME,GOLD,RED][j] if j<=roundi(gear) else Color("484655"))
    if not overlays_only and (vent>0 or gear>.5):
        for j in 5:
            var t:=fmod(clock*1.8+j*.2,1)
            dot(frame*Vector2(177+39*t,-179-57*t),4+13*t,tint(IVORY,(1-t)*(.18*gear+.45*vent)))
    if n.masked:return
    var total:int=n.val(0)
    var count:int=n.val(1)
    var balloon:=Vector2(141,-246+5*breath)
    if kind=="roll" and n.val(3)==2 and n.beat_no>=n.beat_count-2:
        var size:float=9+9*(n.beat_no+2-n.beat_count)+4*snap
        line(balloon,frame*Vector2(131,-151),IVORY,2)
        dot(balloon,size+2,DARK)
        dot(balloon,size,Color("ff9029"))
        dot(balloon+Vector2(-size*.33,-size*.45),size*.16,IVORY)
    if total>0 and count<total and kind!="bass":
        var rad:=33+15*count/float(total)+6*(1-smoothstep(0,.19,n.cue_age))
        line(balloon+Vector2(0,rad),frame*Vector2(131,-151),IVORY,2)
        oval(balloon,Vector2(rad,rad*1.13),DARK)
        oval(balloon,Vector2(rad-3,rad*1.13-3),Color("ff9029"))
        oval(balloon+Vector2(-rad*.4,-rad*.58),Vector2(7,4),IVORY,-.47)
        for j in total:
            var q:=balloon+Vector2.from_angle(-PI/2+TAU*j/total)*(rad+11)
            dot(q,6,DARK);dot(q,4,GOLD if j<count else IVORY)
        label(balloon+Vector2(0,13),str(total-count),32,WHITE)
    elif n.signal_kind=="pop" and n.cue_age<.52:
        glints(balloon,n.cue_age/.52,GOLD,105)

func attack_fx():
    if kind=="idle" or kind in n.AUX or u>=1:return
    for q in n.targets:
        var dest:=destination(n,q)
        var first:bool=n.beat_no==1
        var f:=Strike.rush(u,.70 if first else .15)
        var line_a:=smoothstep(.18,.69,u) if first else 1.0
        if kind in ["drop","jack","key","lift","loose"]:
            var height:=215.0
            line(dest-Vector2(0,height),dest,tint(DARK,.35*line_a),71)
            line(dest-Vector2(46,0),dest+Vector2(46,0),tint(IVORY,line_a),3)
            var p:=dest-Vector2(0,height*(1-f))
            if kind=="lift":line(p,p-Vector2(0,79),tint(AQUA,line_a*.82),45)
            line(p-Vector2(27,0),p+Vector2(27,0),tint(DARK,line_a),22)
            line(p-Vector2(25,0),p+Vector2(25,0),tint(accent,line_a),15)
        elif kind=="gem":
            var start:=Vector2(-124,-213)+Vector2(21*(n.beat_no%2),-21*n.beat_no)
            var p:=start.lerp(dest,f)
            ring(dest,35+65*(1-u),tint(accent,line_a),3)
            line(start,p,tint(accent,.63*f),5)
            gem(p,not red,55+15*f,-22-49*f,line_a)
        elif kind in ["early","late"]:
            ring(dest,57,tint(GOLD,line_a),4)
            var a:float=lerpf(-PI*1.4 if kind=="late" else -.56,-PI/2,f)
            line(dest,dest+Vector2.from_angle(a)*53,tint(IVORY,line_a),5)
            if kind=="late":ring(dest,59+71*(1-f),tint(RED,line_a),6)
        elif n.species=="agent":
            var lamp:=dest+Vector2(209,-465)
            var c:=tint(GOLD,.09+.15*f)
            n.draw_set_transform_matrix(root)
            n.draw_colored_polygon(PackedVector2Array([lamp,dest+Vector2(-61,62),dest+Vector2(63,62)]),c)
            var p:=origin.lerp(dest,f)
            star(p,10+36*f,tint(GOLD,line_a),f*PI)
            line(p,p.lerp(origin,.22),tint(IVORY,.79*f),4)
        elif n.species in ["chirou","taiko"]:
            var big:=kind in ["facet","bass","crush"]
            var p:=origin.lerp(dest,f)
            if u>.35 or not first:
                ring(dest,35+39*(1-f),tint(IVORY,.66*line_a),3)
                disc(p,39 if big else 19,BLUE if kind=="crush" and n.beat_no==2 else accent)
                if kind=="roll":line(p+Vector2(27,0),p+Vector2(88,0),GOLD,11)
        else:
            var p:=origin.lerp(dest,f)
            if f>0:
                for j in 3:
                    var a:=p+Vector2(29*j,0)
                    n.draw_set_transform_matrix(root)
                    n.draw_arc(a,37+11*j,2.1,4.2,26,tint(accent,1-j*.24),6-j,true)
            if kind=="stomp":line(dest+Vector2(-52,92),dest+Vector2(52,92),tint(RED,line_a),4)
