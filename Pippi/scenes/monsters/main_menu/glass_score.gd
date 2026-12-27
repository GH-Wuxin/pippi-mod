extends RefCounted
const Plate=preload("res://Pippi/scenes/monsters/stage_plate.gd")

# The three settings of the blade are art cues; nothing in this file inspects
# the battle or handles input. One Bézier is both the slot and the actual play.
const COAL:=Color("0e171c")
const BLACK:=Color("080f16")
const IRON:=Color("223338")
const EDGE:=Color("496263")
const BRASS:=Color("865e3c")
const WARM:=Color("dcb570")
const IVORY:=Color("fff0c8")
const CORAL:=Color("fa8292")
const PIN:=Color("e94742")
const GLASS:=Color("75dfca")
const V:=Vector2.ZERO
const A:=Vector2(593.,327.)
const B:=Vector2(703.,211.)
const C:=Vector2(831.,327.)
const D:=Vector2(1101.,291.)
var n
var canvas:CanvasItem
var t:float
var scale:float
var off:Vector2
var slot:float
var path:=PackedVector2Array()
var live:=0.
var fire:=0.
var beam:=0.
var big_a:=V
var big_b:=V
var big_c:=V
var big_d:=V
var tallest:=0.
var stamp:=0.
var grey:=0.

func col(c:Color,a:float)->Color:
    return Color(c,clampf(a,0.,1.))

func dot(q:Vector2,r:float,c:Color):
    if r<=7.: Plate.speck(canvas,q,r,c)
    elif c.a>.003: canvas.draw_circle(q,r,c,true,-1.,true)
func edge(p:Vector2,q:Vector2,c:Color,w:float):
    if c.a>.003 and w>.01: canvas.draw_line(p,q,c,w,true)
func poly(pts:PackedVector2Array,c:Color,w:float):
    if c.a>.003 and w>.01: canvas.draw_polyline(pts,c,w,true)
func arc(p:Vector2,r:float,a:float,b:float,c:Color,w:float):
    if c.a>.003 and w>.01 and r>.1 and b-a>.002:
        canvas.draw_arc(p,r,a,b,clampi(ceili((b-a)*r*.28),9,128),c,w,true)
func ring(p:Vector2,r:float,c:Color,w:float):
    arc(p,r,0.,TAU,c,w)
func rect(r:Rect2,c:Color):
    if c.a>.003 and r.size.x>.01 and r.size.y>.01: canvas.draw_rect(r,c)
func fill(pts:PackedVector2Array,c:Color):
    if c.a>.003:canvas.draw_colored_polygon(pts,c)

func space(p:=Vector2.ZERO,sz:=Vector2.ONE,rot:=0.):
    canvas.draw_set_transform(off+p*scale,rot,sz*scale)

func beatmap_point(v:float)->Vector2:
    var q:Vector2 = n.play_knot if n.mode==0 else n.knot
    return C.lerp(q,v).lerp(q.lerp(D,v),v)

func path_pos(v:float)->Vector2:
    # Advance at uniform arc length across strong upward and downward bends.
    var target:float=slot*clampf(v,0.,1.)
    var prev:=path[0]
    for i in range(1,path.size()):
        var stop:=path[i]
        var edge_len:=prev.distance_to(stop)
        if target<=edge_len:return prev.lerp(stop,target/maxf(.001,edge_len))
        target-=edge_len
        prev=stop
    return path[-1]


# Static plates and live cues use the same drawing code. The cached
# version uses local coordinates so resizing never stretches the path.
enum Part { STAGE, MOUNT, CHART, PADS, CUES }
func paint(owner, part:=Part.STAGE, target:CanvasItem=null):
    n=owner
    canvas=target if target!=null else owner
    scale=n.fit
    off=n.off
    t=n.elapsed
    live=(1.-n.quiet)*(1.-.78*n.collapse)
    beam=n.ball if n.death<.0 else .0
    fire=beam*(.28 if n.cast_marks.size()>0 else 1.)
    stamp=n.rail
    grey=1.-.43*n.dim-.31*n.collapse
    if part==Part.CUES:
        space(n.score_off,Vector2.ONE*n.score_scale)
        sample_path()
        lights()
        space()
        if beam>.01 and n.cast_marks.size()>0:cast()
    elif target!=null:
        scale=1.
        off=V
        live=1.-.78*n.baked_light.y
        beam=0.
        fire=0.
        stamp=0.
        grey=1.-.43*n.baked_light.x-.31*n.baked_light.y
        if part==Part.MOUNT:
            live=1.
            socket()
        elif part==Part.PADS:pads()
        else:
            course()
            pads()
            lights()
    else:
        space()
        sluice()
        if not n.mount.visible:
            space(n.seat,Vector2.ONE*n.seal_span)
            socket()
        if n.moving_path or n.death>=0.:
            space(n.score_off,Vector2.ONE*n.score_scale)
            course()
            if n.death>=0.:
                pads()
                lights()
        space()
    canvas=null
    n=null

func bracket():
    # Socket is the mouth of a heavy tapering housing. Its heel shares the
    # actor's original contact line. These are never re-anchored to an attack.
    var shadow:=PackedVector2Array([Vector2(-202,152),Vector2(-121,105),Vector2(153,72),Vector2(252,103),Vector2(189,147),Vector2(54,165)])
    fill(shadow,col(BLACK,.56))
    # Two old guide rails disappear into the larger oak gate in perspective.
    for k in 2:
        var p:=Vector2(96.,-74.+146.*k)
        var q:=Vector2(293.,-95.+104.*k)
        var h:=Vector2(0.,21.-3.*k)
        fill(PackedVector2Array([p-h,p+h,q+h*.52,q-h*.52]),col(BLACK,.94))
        fill(PackedVector2Array([p-h*.76,p+h*.47,q+h*.25,q-h*.4]),col(Color("393b33"),.98))
        edge(p-h*.76,q-h*.4,col(Color("9b8051"),.53),3.)
        edge(p+h*.35,q+h*.19,col(COAL,.85),4.)
        for i in 4:
            var a:=p.lerp(q,.24+i*.235)
            dot(a,6.-.64*i,col(BLACK,.93))
            dot(a-Vector2(.67,1.),4.-.5*i,col(Color("7d6848"),.76))
    var rock:=PackedVector2Array([Vector2(-166,146),Vector2(-158,122),Vector2(-142,112),Vector2(-134,73),Vector2(-117,50),Vector2(126,21),Vector2(156,61),Vector2(166,86),Vector2(188,97),Vector2(182,122),Vector2(143,140),Vector2(107,155),Vector2(-127,157)])
    fill(rock,col(BLACK,.96))
    fill(PackedVector2Array([Vector2(-158,146),Vector2(-151,125),Vector2(-136,114),Vector2(-129,78),Vector2(-103,64),Vector2(115,63),Vector2(151,90),Vector2(176,103),Vector2(174,119),Vector2(105,148),Vector2(-132,152)]),col(Color("25353a"),1.))
    fill(PackedVector2Array([Vector2(92,133),Vector2(176,102),Vector2(149,91),Vector2(132,63),Vector2(90,64)]),col(Color("435052"),.75))
    fill(PackedVector2Array([Vector2(-120,151),Vector2(-146,150),Vector2(-137,131),Vector2(-126,127),Vector2(-106,96),Vector2(-90,146)]),col(EDGE,.5))
    poly(PackedVector2Array([Vector2(-154,128),Vector2(-135,114),Vector2(-129,79),Vector2(-110,61)]),col(Color("78908a"),.52),3.7)
    poly(PackedVector2Array([Vector2(107,148),Vector2(116,126),Vector2(134,115),Vector2(150,93),Vector2(171,102)]),col(Color("72827b"),.60),3.)
    poly(PackedVector2Array([Vector2(131,117),Vector2(157,120),Vector2(167,131)]),col(BLACK,.70),3.1)
    for i in 3:
        var a:=Vector2(117.+i*15.,129.-i*5.)
        edge(a,a+Vector2(-1.,10.+i%2*7.),col(Color("4c613e"),.82),5.)
    # Accent passes under the housing; the empty socket remains readable.
    edge(Vector2(-110,156),Vector2(-22,158),col(EDGE,.64),1.7)
    edge(Vector2(39,157),Vector2(111,153),col(EDGE,.54),2.7)

func undercut(p:Vector2,index:int):
    # Hand-varied broken outline and the brighter lip of the chisel cut.
    var pts:=PackedVector2Array()
    for k in 15:
        var a:=TAU*k/15.+index*.711
        var r:=40.+sin(k*1.51+index*1.15)*3.+cos(index*3.92+k*3.51)*2.
        pts.append(p+Vector2(-1.,.7)+Vector2.from_angle(a)*r)
    fill(pts,col(COAL,.48*grey))
    var b:=float(index)*.17
    arc(p-Vector2(1.7,1.2),36.,2.91+b,4.91+b,col(BLACK,.62*grey),5.1)
    arc(p+Vector2(.4,1.9),36.,.20+b,1.03+b,col(EDGE,.55*grey),3.7)
    for side in 2:
        var az:float=[2.83,4.12,1.89,5.34][index]+side*2.91
        var v:=Vector2.from_angle(az)
        var h:=v.orthogonal()
        var a:=p+v*32.
        var cut:=PackedVector2Array([a,a+v*14.-h*2.,a+v*18.+h*3.,a+v*(34.-index*2.)-h*(4.+side*4.)])
        poly(cut,col(BLACK,.58*grey),2.8)
        edge(a+v*18.+h*5.,a+v*27.+h*.5,col(EDGE,.31*grey),2.2)
        if side==0:edge(a+v*11.,a+v*16.-h*14.,col(COAL,.64*grey),2.1)

func socket():
    bracket()
    # The round mortise stays put through recoil, shutdown and death.
    var shut:float=n.collapse
    var dark:float=.65+.22*shut
    dot(Vector2(1,8),151.,col(BLACK,.62))
    dot(V,148.,col(COAL,.93))
    ring(V,137.,col(Color("3e3731"),.95),14.)
    arc(V,142.,.1,2.66,col(Color("745439"),.75),6.)
    ring(V,130.,col(BLACK,.9),9.)
    dot(V,125.,col(BLACK,dark))
    arc(V,124.,-.79,2.56,col(EDGE,.44),3.)
    arc(V,106.,3.8,5.4,col(IRON,.62),6.)
    for i in 4:
        var arm:=Vector2.from_angle(float(i)*PI*.5+.64)
        var h:=arm.orthogonal()
        var p:=arm*(140.-36.*shut)
        var grip:=PackedVector2Array([p+h*19.-arm*21.,p-h*20.-arm*21.,p-h*24.+arm*15.,p-h*17.+arm*26.,p+h*8.+arm*26.,p+h*21.+arm*13.])
        fill(grip,col(COAL,.96))
        fill(PackedVector2Array([p+h*15.-arm*16.,p-h*15.-arm*16.,p-h*19.+arm*13.,p-h*11.+arm*20.,p+h*7.+arm*21.,p+h*15.+arm*11.]),col(BRASS,.72))
        edge(p-arm*14.-h*13.,p+arm*15.-h*15.,col(WARM,.68),3.4)
        dot(p,9.,col(BLACK,.95))
        dot(p,6.,col(WARM,.4))
        var k:=arm*(94.-35.*shut)
        edge(k,k+arm*19.,col(IRON,.8),8.)
        edge(k,k+arm*19.,col(CORAL,(.29+.33*shut)*live),3.5)
    if shut>.30:
        var s:=smoothstep(.30,.99,shut)
        for i in 6:
            var a:=float(i)*PI/3.+.7
            var b:=Vector2.from_angle(a)
            var f:=b.orthogonal()
            var r:=114.-76.*s
            fill(PackedVector2Array([b*r+f*21.,b*139.+f*41.,b*120.-f*75.]),col(Color("363b36"),s*.94))
            edge(b*r+f*21.,b*139.+f*41.,col(WARM,s*.47),2.7)
        ring(V,138.,col(WARM,s*.83),4.)
    if n.death>1.42 and n.death<2.52:
        var q:float=clampf((n.death-1.42)/1.10,0.,1.)
        for i in 12:
            var j:=i*1.73
            var p:=Vector2.from_angle(j)*(65.+q*138.)
            p.y+=q*q*152.
            edge(p,p+Vector2(6.*sin(j),12.*q),col(WARM,(1.-q)*.96),2.7)
    if n.quiet>.01:
        var z:=fposmod(maxf(0.,float(n.death)-1.85)*1.48,1.)
        var y:float=100.+z*z*104.
        var point:=Vector2(27.,y)
        if z<.77:
            edge(point,point+Vector2(.4,7.+10.*z),col(GLASS,.85*n.quiet),3.6)
            dot(point+Vector2(.4,7.+10.*z),3.3,col(IVORY,.92*n.quiet))
        else:
            var k:=clampf((z-.77)/.23,0.,1.)
            space(n.seat+Vector2(27.,166.)*n.seal_span,Vector2(1.,.23)*n.seal_span)
            arc(V,8.+29.*k,.06,5.5,col(GLASS,(1.-k)*.65),5.1)
            space(n.seat,Vector2.ONE*n.seal_span)

func sluice():
    var dull:float=(1.-n.dim*.91)*(1.-n.collapse*.45)
    for i in 24:
        var phi:=i*17.13
        var z:=fposmod(.053*t+.031*t*float(i%4)+i*.317,1.)
        var p:=Vector2(231.+172.*sin(phi)+123.*z,553.-z*253.+36.*cos(phi)+8.*sin(phi+.8*t))
        var alpha:=.47*pow(maxf(.0,sin(z*PI)),2.)*dull
        dot(p,1.3+float(i%3)*.62,col(IVORY,alpha))
        if i%4==1:dot(p,6.2,col(WARM,.22*alpha))
    for i in 4:
        var axis:Vector2=[Vector2(224.,644.),Vector2(126.,703.),Vector2(588.,636.),Vector2(111.,623.)][i]
        var z:=fposmod(t*(.29+.05*i)+i*.58,1.)
        var bottom:float=[261.,204.,94.,392.][i]
        if z<.37:
            var v:=z/.37
            var p:=Vector2(axis.x,lerpf(bottom,axis.y,v*v))
            edge(p-Vector2(.6,8.+11.*v),p,col(GLASS,.57*dull*smoothstep(.0,.12,z)),1.75)
        else:
            var v:=(z-.37)/.63
            space(axis,Vector2(1.,.139))
            arc(V,6.+51.*sqrt(v),.42,2.92,col(GLASS,(1.-v)*.52*dull),5.)
            arc(V,6.+51.*sqrt(v),3.80,5.89,col(GLASS,(1.-v)*.38*dull),3.6)
            space()
    for i in 13:
        var p:=Vector2(62.+float(i)*31.+21.*sin(3.16*i+.59*t),604.+57.*cos(1.73*i+.21*sin(.71*t)))
        edge(p,p+Vector2(15.+10.*sin(i*23.61+t),-1.),col(GLASS,(.11+.09*sin(1.42*t+.91*i))*dull),1.9)

func trace(a:Vector2,b:Vector2,from:float):
    var uv:=a.direction_to(b)
    var norm:=uv.orthogonal()
    var age:float=n.cmd_age
    edge(a+Vector2(0.,2.7),b+Vector2(0.,2.7),col(EDGE,.56*grey),6.)
    edge(a,b,col(BLACK,.89),6.)
    for i in 6:
        var f:=(float(i)+.5)/6.
        var p:=a.lerp(b,f)
        var boost:=clampf(1.-absf((age-from)*8.-f)*1.2,0.,1.)*fire
        dot(p,4.2,col(COAL,.83))
        dot(p,2.9,col(EDGE,.73*grey))
        dot(p-Vector2(.7,1.),2.1+2.2*boost,col(IVORY,.10*live+boost))
        if i==2:
            edge(p-uv*4.+norm*4.,p+uv*3.,col(WARM,.35*grey+boost*.48),2.)
            edge(p-uv*4.-norm*4.,p+uv*3.,col(WARM,.35*grey+boost*.48),2.)

func pad_light(p:Vector2,index:int):
    var tint:Color=[GLASS,GLASS,CORAL,WARM][index]
    var age:float=n.cmd_age
    var stroke:float=[.09,.199,.31,.51][index]
    var d:=age-stroke
    var hot:=fire*(1.-smoothstep(.0,.19,absf(d)))
    if index>=2:hot=maxf(hot,fire*.50)
    if index==2 and n.reversed:hot=maxf(hot,fire)
    if index==3:hot=maxf(hot,fire*(1.-smoothstep(.0,.33,absf(float(n.play_u)-1.))))

    dot(p,17.8,col(tint,.08*live+hot*.79))
    ring(p,22.4,col(tint,.11*live+.81*hot),3.)
    arc(p,15.4,3.34,5.1,col(IVORY,.28*live+.66*hot),2.2)
    if index<3 and fire>.02 and n.cast_marks.is_empty():
        canvas.draw_string_outline(ThemeDB.fallback_font,p+Vector2(-19.,9.),str(1+index),HORIZONTAL_ALIGNMENT_CENTER,38.,26,3,col(COAL,fire))
        canvas.draw_string(ThemeDB.fallback_font,p+Vector2(-19.,9.),str(1+index),HORIZONTAL_ALIGNMENT_CENTER,38.,26,col(IVORY,fire))
        if d<0. and d>-.223:
            ring(p,35.-162.*d,col(tint,.93*fire),3.6)
        if d>=0. and d<.2:
            ring(p,35.+121.*d,col(tint,(1.-d*5.)*.92*fire),3.5)
    if index==3:
        var dir:Vector2=path[-3].direction_to(path[-1])
        var side:=dir.orthogonal()
        poly(PackedVector2Array([p+dir*7.+side*10.,p-dir*6.,p+dir*7.-side*10.]),col(IVORY,.35*grey+.61*fire+.26*stamp),5.1)

var path_knot:=Vector2.INF
func sample_path():
    var q:Vector2=n.play_knot if n.mode==0 else n.knot
    if q==path_knot:return
    path_knot=q
    path.resize(41)
    slot=0.
    for i in path.size():
        path[i]=beatmap_point(float(i)/40.)
        if i>0:slot+=path[i-1].distance_to(path[i])

func groove():
    sample_path()
    var lip:=path.duplicate()
    for i in lip.size():lip[i]+=Vector2(.4,4.)
    poly(lip,col(EDGE,.52*grey),43.)
    poly(path,col(BLACK,.89),45.)
    poly(path,col(Color("6a6048"),.55*grey),37.)
    poly(path,col(COAL,1.),31.)
    poly(path,col(IRON,.81*grey),19.)
    poly(path,col(WARM,.078*live+.45*fire+.16*stamp),17.)
    poly(path,col(BLACK,.47),8.)
    poly(path,col(IVORY,.68*fire+.24*stamp),3.3)
    for i in range(5,37,5):
        var p:=path[i]
        var normal:=path[i-1].direction_to(path[i+1]).orthogonal()
        for side in [-1.,1.]:
            var shift:Vector2=normal*side
            var q:=p+shift*17.3
            edge(q-shift*2.5,q+shift*3.2,col(COAL,.80),3.1)
            dot(q,1.62,col(WARM,.4*grey+.54*fire))

func red_pin():
    var p:Vector2=n.knot
    if stamp>.01:
        for rim in [C,D]:
            edge(rim,p,col(BLACK,.89*stamp),5.9)
            edge(rim,p,col(Color("ef9468"),.85*stamp),2.9)
        for old in [n.source_knot,n.target_knot]:
            dot(old,10.,col(BLACK,.80*stamp))
            arc(old,10.,.21,2.36,col(WARM,.58*stamp),2.8)
    var a:=.48*live+.51*stamp
    var s:=.79+stamp*.55
    dot(p+Vector2(1,4),11.*s,col(BLACK,a))
    dot(p,11.*s,col(BRASS,a))
    dot(p,8.*s,col(PIN,a))
    dot(p-Vector2(2.,3.),3.*s,col(IVORY,.69*a))
    if stamp>.02:
        ring(p,18.+2.*sin(9.*t),col(PIN,stamp*.8),3.4)
        if n.land_age<.45 and not n.active:chips(p,clampf(n.land_age/.45,.0,1.),stamp)

func chips(p:Vector2,u:float,strength:float):
    for i in 8:
        var a:=Vector2.from_angle(2.11*i-.46)
        var q:=p+a*(18.+(44.+10.*(i%3))*sqrt(u))+Vector2(0.,55.*u*u)
        edge(q,q+Vector2(a.x,1.6*u+a.y)*11.*(1.-u),col(IVORY if i%2 else WARM,(1.-u)*strength),4.3)

func course():
    trace(A,B,.041)
    trace(B,C,.161)
    groove()
    red_pin()

const PADS:=[A,B,C,D]
func pads():
    for index in PADS.size():
        var p:Vector2=PADS[index]
        undercut(p,index)
        dot(p+Vector2(.0,3.),35.,col(EDGE,.54*grey))
        dot(p,35.,col(BLACK,.91))
        dot(p,30.,col(IRON,grey))
        ring(p,29.,col(Color("776142"),.49*grey),3.3)
        arc(p,31.,2.84,4.89,col(Color("b39669"),.60*grey),3.9)
        arc(p,28.,.65,2.35,col(EDGE,.76*grey),4.9)
        dot(p,23.8,col(BLACK,.95))
        dot(p,19.2,col(Color("263638"),.89*grey))

func lights():
    for i in PADS.size():pad_light(PADS[i],i)
    if not n.cast_marks.is_empty() or fire<.01 or n.cmd_age<.22:return
    var v:=clampf(1.-absf(float(n.play_u)-1.),0.,1.)
    var q:=path_pos(v)
    var direction:=1. if n.play_u<=1. else -1.
    var above:float=smoothstep(.22,.31,n.cmd_age)*fire
    for i in 7:
        var fade:float=1.-float(i)/7.
        dot(path_pos(v-direction*i*.023),12.*fade,col(WARM,above*fade*.59))
    ring(q,33.,col(IVORY,.80*above),3.)
    dot(q,17.,col(BLACK,above))
    dot(q,15.,col(CORAL,above))
    dot(q-Vector2(2.,2.),11.,col(IVORY,above))
    if n.reversed and n.land_age<.48:
        var z:float=n.land_age/.48
        chips(C,z,(1.-z)*live)
        ring(C,35.+z*36.,col(CORAL,(1.-z)*live),4.7)

# The world-space stencil is a reversal of the *same* sampled wall path.
# It is cast into the space between the combatants, behind characters and UI.
# There are no hit tests or input objects in this effect.
func project(q:Vector2)->Vector2:
    var s:=clampf((q.x-C.x)/(D.x-C.x),0.,1.)
    return big_c.lerp(big_d,s)+Vector2(0.,(q.y-lerpf(C.y,D.y,s))*tallest)

func leap(a:Vector2,b:Vector2,v:float)->Vector2:
    return a.lerp(b,smoothstep(.0,1.,v))+Vector2(0.,-13.*sin(PI*clampf(v,0.,1.)))

func sweep(z:float)->Vector2:
    if z<.118:return leap(n.cast_origin,big_a,z/.118)
    if z<.322:return leap(big_a,big_b,(z-.118)/.204)
    if z<.535:return leap(big_b,big_c,(z-.322)/.213)
    return project(path_pos(1.-absf(z-.535-1.)))

# Preserve the same six triangles as the flare shrinks. Triangulating
# the almost-coincident world points can fail on the last visible frame.
static var star_indices:=PackedInt32Array([7,0,1, 1,2,3, 3,4,5, 5,6,7, 7,1,3, 3,5,7])
func flourish(q:Vector2,r:float,k:Color,a:float):
    if a<.003 or r<.25:return
    var t1:=PackedVector2Array([q+Vector2(0.,-r),q+Vector2(r*.18,-r*.21),q+Vector2(r*.7,0.),q+Vector2(r*.18,r*.2),q+Vector2(.0,r),q+Vector2(-r*.18,r*.2),q+Vector2(-r*.7,0.),q+Vector2(-r*.18,-r*.21)])
    RenderingServer.canvas_item_add_triangle_array(canvas.get_canvas_item(),star_indices,t1,PackedColorArray([col(k,a)]))

func studs(a:Vector2,b:Vector2,index:int):
    var d:float=n.jump_time
    var t0:=.118 if index==0 else .322
    for i in 5:
        var f:=.25+.125*i
        var p:=leap(a,b,f)
        var a1:float=beam*smoothstep(t0-.21,t0,d)*(1.-smoothstep(t0+f*.202,t0+f*.202+.16,d))
        dot(p,4.9,col(BLACK,.75*a1))
        dot(p,3.25,col(IVORY,.91*a1))

func approach(p:Vector2,index:int,accent:Color):
    var now:float=n.jump_time
    var at:float=[.118,.322,.535][index]
    var left:=at-now
    var radius:=39.
    var release:=1.-smoothstep(.01,.245,-left)
    var enter:=smoothstep(-.05+.058*index,.047+.066*index,now)
    var a:=beam*enter*release
    if a>.01:
        dot(p,radius+5.,col(COAL,.84*a))
        dot(p,radius+1.,col(accent,.90*a))
        dot(p-Vector2(3.,4.),radius*.83,col(Color("432735") if index==2 else Color("194657"),.43*a))
        ring(p,radius,col(IVORY,.97*a),5.7)
        arc(p,radius-8.,3.28,5.63,col(IVORY,.40*a),3.4)
        canvas.draw_string_outline(ThemeDB.fallback_font,p+Vector2(-24.,12.),str(index+1),HORIZONTAL_ALIGNMENT_CENTER,48.,37,5,col(COAL,a))
        canvas.draw_string(ThemeDB.fallback_font,p+Vector2(-24.,12.),str(index+1),HORIZONTAL_ALIGNMENT_CENTER,48.,37,col(Color.WHITE,a))
        if left>0.:
            var approach_r:=radius+4.+57.*minf(1.,left/(.14+.133*index))
            ring(p,approach_r,col(COAL,.48*a),6.5)
            ring(p,approach_r,col(accent,.92*a),4.3)
    if left<0. and left>-.30:
        var k:=-left/.30
        ring(p,radius+31.*k,col(IVORY,(1.-k)*beam),5.3)
        flourish(p+Vector2(-23.-15.*k,-24.-22.*k),17.*(1.-k),IVORY,beam*(1.-k))

func lane():
    var z:float=n.jump_time
    var a:=smoothstep(.12,.32,z)*beam
    if a<=.01:return
    var s:=PackedVector2Array()
    var lay:=roundi(40.*smoothstep(.115,.459,z))
    for j in range(lay+1):s.append(project(path[j]))
    if lay<1:return
    # Embossed skin, ivory line, painted inner bed. No laser or damage text.
    for band in 4:
        var col_a:Color=[BLACK,IVORY,Color("5c3247"),Color("96415b")][band]
        var width:float=[89.,79.,69.,48.][band]
        var c:=col(col_a,[.8,.96,.96,.43][band]*a)
        poly(s,c,width)
        dot(s[-1],width*.5,c)
        dot(s[0],width*.5,c)
    for j in range(9,mini(34,lay),8):dot(s[j],4.,col(IVORY,a*.67))
    if lay>=38:
        var tip:=s[-1]
        var axis:=tip.direction_to(s[-4])
        var norm:=axis.orthogonal()
        var head:=tip+axis*(4.+4.*sin(18.*t))
        var sharp:=PackedVector2Array([head-axis*14.+norm*15.,head+axis*9.,head-axis*14.-norm*15.])
        poly(sharp,col(BLACK,.76*a),14.)
        poly(sharp,col(Color.WHITE,.94*a),9.)
        if n.play_u>.93:
            var k:=clampf((n.play_u-.93)/.54,.0,1.)
            ring(tip,42.+37.*k,col(WARM,(1.-k)*a),5.8)
            flourish(tip+norm*27.,21.*(1.-k),IVORY,a)

func cast():
    var origin:Vector2=n.cast_origin
    big_d=n.cast_marks[0]
    # Project towards the foremost party member; the others receive the
    # native contact flashes rather than stacking multiple unreadable maps.
    for mark in n.cast_marks:
        if mark.x>big_d.x:big_d=mark
    if origin.distance_to(big_d)<190.:return
    var stretch:=clampf(origin.distance_to(big_d)/639.,.48,1.18)
    big_a=origin.lerp(big_d,.14)+Vector2(0.,-27.*stretch)
    big_b=origin.lerp(big_d,.346)+Vector2(0.,-166.*stretch)
    big_c=origin.lerp(big_d,.565)+Vector2(0.,14.*stretch)
    tallest=clampf(big_c.distance_to(big_d)/(D.x-C.x),.45,1.)
    studs(big_a,big_b,0)
    studs(big_b,big_c,1)
    lane()
    approach(big_a,0,GLASS)
    approach(big_b,1,GLASS)
    approach(big_c,2,CORAL)
    var clock:float=minf(n.jump_time,.535)+n.play_u
    var q:=sweep(clock)
    var fading:=1.-smoothstep(.05,.34,float(n.land_age)) if n.reversed else 1.
    var ink:=beam*fading
    for i in range(14,0,-1):
        var k:=1.-i/15.
        var step:=.011 if clock<=.535 else .032
        var p:=sweep(maxf(.0,clock-i*step))
        dot(p,4.+k*8.,col(Color("ffaf4d"),ink*k*.47))
        if i%3==0:dot(p,2.+k*4.,col(IVORY,ink*.79*k))
    if clock>=.535:
        dot(q,31.,col(CORAL,.47*ink))
        ring(q,32.,col(IVORY,.97*ink),5.2)
        ring(q,55.,col(CORAL,.82*ink),3.6)
    dot(q,21.,col(Color("ff8746"),.37*ink))
    dot(q,13.6,col(COAL,.88*ink))
    dot(q,11.,col(Color("ffba3b"),ink))
    dot(q-Vector2(.9,1.6),7.7,col(Color("fff89f"),ink))
    dot(q-Vector2(2.,2.),3.3,col(Color.WHITE,.94*ink))
    if n.reversed:
        var k:=clampf(float(n.land_age)/.46,0.,1.)
        chips(big_c,k,1.-k)
        ring(big_c,40.+42.*k,col(CORAL,(1.-k)*.81),5.)
        flourish(big_c+Vector2(16.,-53.-42.*k),28.*(1.-k),IVORY,1.-k)
