extends RefCounted
## Astrarium score, in the 1120 × 624 master. All light stays in the architecture.
## Never subscribes to or publishes game state. The live actor supplies cosmetic cues.
const SHELL=Color("#b99562")
const GOLD=Color("#efc47d")
const RUBY=Color("#ed6484")
const AZUR=Color("#68d3ee")
const COLD=Color("#577bc9")
const GLASS=Color("#223252")
static func col(c:Color,a:float)->Array:return [c.r,c.g,c.b,clampf(a,0,1)]
static func vec(p:Vector2)->Array:return [p.x,p.y]
static func line(o:Array,a:Vector2,b:Vector2,c:Color,alpha:float,w:float):
	if alpha>.004:o.append(["l",vec(a),vec(b),col(c,alpha),w])
static func poly(o:Array,pts:Array,c:Color,alpha:float):
	if alpha<.005:return
	var v:=[];for p in pts:v.append(vec(p))
	o.append(["p",v,col(c,alpha)])
static func sector(o:Array,cen:Vector2,rad:Vector2,a:float,b:float,c:Color,alpha:float,w:float):
	if alpha>.004:o.append(["a",vec(cen),vec(rad),a,b,col(c,alpha),w])
static func gem(o:Array,cen:Vector2,w:float,h:float,tilt:float,c:Color,s:float):
	var a:=cen+Vector2(-w*.22,-h).rotated(tilt);var b:=cen+Vector2(w,-h*.16).rotated(tilt)
	var d:=cen+Vector2(w*.14,h).rotated(tilt);var e:=cen+Vector2(-w,-h*.18).rotated(tilt)
	var axis:=cen+Vector2(w*.16,-h*.31).rotated(tilt)
	poly(o,[a,b,d,e],GLASS,.77*s);poly(o,[e,a,axis,d],c,.71*s);poly(o,[axis,b,d],c,.39*s)
	line(o,a,e,GOLD,.50*s,1.4);line(o,e,d,c,.87*s,1.5);line(o,a,axis,Color.WHITE,.56*s,1.0);line(o,axis,d,c,.80*s,1.1)
static func gate_goal(k:String,p:float)->float:
	var reach:=sin(PI*clampf(p*.5,0.,1.))
	match k:
		"cut":return .14+.52*reach
		"gem":return .22+.43*reach
		"facet":return .27+.71*smoothstep(.23,1.12,p)*(1.-smoothstep(1.61,2.,p))
		"perfect":return .22+.51*reach
		"defeat":return .15*(1.-smoothstep(0,.72,p))
		_:return .12
static func gate_step(x:float,k:String,p:float,dt:float)->float:
	return lerpf(x,gate_goal(k,p),1.-exp(-dt*(6.3 if k in ["gem","facet","cut"] else 2.9)))
static func image(o:Array,id:String,x:float,y:float,w:float,h:float):o.append(["i",id,[x,y,w,h]])
static func gallery(o:Array,opened:float,closed:float):
	var x:=354.;var y:=256.;var w:=88.;var h:=114.;var anchor:=Vector2(x+w*.5,y+h)
	# Far gallery: light can only leave the resonator when the pair of slatted
	# cabinet doors physically foreshorten away from its brass pipes and keybed.
	var st:=smoothstep(.1,.85,opened);var wing:=.12+.83*(1.-opened)
	for j in 5:
		var f:=j/4.;var yo:=f*2.8
		poly(o,[anchor+Vector2(-w*.26,1),anchor+Vector2(w*.32,1),Vector2(558+17*f,429+yo),Vector2(447-14*f,437+yo)],GOLD,(.018+.033*st)*st*(1.-closed))
	image(o,"organ-case",x-2,y-2,w+4,h+4)
	var left:=x+4.;var right:=x+w-4.;var width:=(w-8.)*.505*wing
	image(o,"organ-left",left,y+8,width,h-17.)
	image(o,"organ-right",right-width,y+8,width,h-17.)
	line(o,Vector2(x+5,y+h-7),Vector2(x+w-6,y+h-7),GOLD,.17+.55*st,1.4)
static func compose(kind:String,t:float,clock:float,stroke:int,impact_age:float,after:float)->Array:
	var o:=[];var pulse:=exp(-maxf(0,impact_age)*6.0) if impact_age<4 else 0.
	var closed:=smoothstep(.4,1.8,t) if kind=="defeat" else 0.
	var spread:=sin(PI*clampf(t*.5,0,1)) if kind in ["cut","perfect","facet","gem"] else 0.
	var intensity:=1.-closed*.88;var active:=AZUR if kind=="rim" or (kind=="gem" and stroke%2==0) else RUBY
	if kind in ["cut","perfect"]:active=GOLD
	var cx:=Vector2(617,33)
	# Celestial shutter: opening leaves rotate across the actual upper oculus,
	# not in front of the character. There is no full-screen coloured flash.
	var aperture:=.42+.075*sin(clock*.46)+spread*.37+pulse*.12-closed*.48
	for i in 8:
		var a:=i*TAU/8-.12+aperture*.18
		var r:=26.8;var na:=Vector2.from_angle(a);var nb:=Vector2.from_angle(a+TAU/8)
		poly(o,[cx+r*na,cx+r*nb,cx+Vector2.from_angle(a+.36+aperture*.09)*(14.+aperture*10.)],GLASS,.49)
		line(o,cx+r*na,cx+Vector2.from_angle(a+.36+aperture*.09)*(14.+aperture*10.),SHELL,.41,1.0)
	sector(o,cx,Vector2(27,27),-.7,2.8,GOLD,.26+spread*.35,1.4)
	gallery(o,after,closed)
	# Paired actual stone windows: shaped panes illuminate, in sequence, when the lead changes.
	var panes:=[[Vector2(48,285),Vector2(91,308),Vector2(85,349),Vector2(51,321)],
			[Vector2(65,107),Vector2(84,138),Vector2(82,210),Vector2(59,185)],
			[Vector2(36,230),Vector2(55,251),Vector2(53,305),Vector2(37,291)],
			[Vector2(1044,193),Vector2(1064,121),Vector2(1080,175),Vector2(1074,229)],
			[Vector2(1089,283),Vector2(1109,256),Vector2(1110,315),Vector2(1094,340)]]
	for j in panes.size():
		var side:=j>=3;var beat_side:bool=(stroke%2==0)==side
		var loc:=.035+.026*sin(clock*.7+j*1.8)
		var fill:Color=AZUR if j in [1,3,4] else RUBY
		poly(o,panes[j],fill,(loc+(pulse*(.16 if beat_side else .042))+spread*.07)*intensity)
		var pts:Array=panes[j]
		line(o,pts[0],pts[1],fill,(.18+(.40 if beat_side else .13)*pulse)*intensity,1.65)
	# A practical second depth plane: two suspended faceted weights swing around
	# fixed gold pivots, at unequal periods, with genuine pendulum aftertravel.
	for j in 2:
		var pivot:=Vector2(216,203) if j==0 else Vector2(911,214)
		var length:=77. if j==0 else 63.;var sd:=1. if j==0 else -1.
		var drift:=.030*sin(clock*(1.61 if j==0 else 1.37)+j*2)
		var kick:=sin(maxf(0,impact_age)*9)*exp(-maxf(0,impact_age)*2.8) if impact_age<4 else 0.
		var ang:float=sd*(drift+.10*spread+.09*kick)*(1.-closed)
		var end:=pivot+Vector2(sin(ang),cos(ang))*length
		line(o,pivot,end,SHELL,.64,1.5);sector(o,pivot,Vector2(3,3),0,TAU,GOLD,.66,1.1)
		gem(o,end,6.5 if j==0 else 5,12.5 if j==0 else 10,ang,AZUR if j==0 else RUBY,.78)
	# Existing bronze rings pick up the strike in the floor. Short arcs leave
	# the middle and the whole card/HUD lower quarter quiet, even on a big note.
	var floor_c:=Vector2(566,483)
	var radii:=[Vector2(121,22),Vector2(209,38),Vector2(286,61)]
	for j in radii.size():
		var r:Vector2=radii[j];var lag:=maxf(0,impact_age-.055*j)
		var wave:float=sin(clampf(lag/.50,0,1)*PI)*exp(-3.*lag) if impact_age>=.055*j and impact_age<.8 else 0.
		var rotation:=.13*sin(clock*.33+j*.4)
		sector(o,floor_c,r,3.47+rotation,4.63+rotation,GOLD,(.093+.48*wave)*intensity,1.4)
		sector(o,floor_c,r,-.82-rotation,-.09-rotation,active,(.03+.61*wave+spread*.16)*intensity,1.9)
	# Tiny drifting dust only inside the distant light shafts; never on the face lane.
	for j in 26:
		var side:=j%2;var x:=87.+fposmod(j*41.17+clock*(.6+j%3),137.)
		if side:x=1120.-x
		var y:=106.+fposmod(19.28*j+clock*(4.+j%4),249.)
		var a:float=maxf(0,sin(clock*.62+j*1.33))*.17*intensity
		line(o,Vector2(x,y),Vector2(x+.7,y+.65),GOLD,a,1.2)
	# Performance ending: the small oculus closes and the paired rails lose their highlights.
	if closed>.01:
		poly(o,[Vector2(0,0),Vector2(1120,0),Vector2(1120,392),Vector2(0,392)],Color("#16182c"),closed*.12)
	return o
