extends RefCounted
const Silk=preload("res://Pippi/scenes/creature_visuals/performer/silk.gd")
const Track=preload("res://Pippi/scenes/creature_visuals/performer/track.gd")
const BLUSH=Color("ff94c9")
const SKY=Color("ace9ff")
const SUN=Color("ffd28c")
const WHITE=Color("fff9fc")
const LEAF=Color("7de679")

# Local timing is relative to the moment of contact. The shoulder and wrist
# yield after the hit, while both shoes stay at their original ground contacts.
static func pose(d):
	var dt:float=d.beat
	var reach:=smoothstep(-12,-1,dt)
	var recoil:=smoothstep(-1,3,dt)*(1-smoothstep(3,12,dt))
	var settle:=smoothstep(12,28,dt)
	match d.id:
		&"defend_pippi":
			var push:=reach-.22*recoil-.42*settle
			d.mix_to(Track.X,3+4*reach-10*recoil)
			d.mix_to(Track.DROP,7+6*reach+5*recoil-6*settle)
			d.near(12+26*push,-7-8*push,-8,.98)
			d.far("outstretched",48+29*push,-26-25*push,-65)
			d.facing(6+5*push-8*recoil,1-5*reach+4*settle)
			d.mix_to(Track.WIND,-8*reach+17*recoil+4*settle)
			d.look_at=Vector2(157,-176)
		&"pen_defense":
			var press:=smoothstep(-15,-4,dt)
			var rebound:=smoothstep(6,13,dt)*(1.0-smoothstep(14,24,dt))
			var kick:=(.23 if d.light else .43)*rebound
			var raise:=press-.4*settle
			d.mix_to(Track.X,-4+4*raise-10*recoil+9*kick)
			d.mix_to(Track.DROP,7+11*raise+6*recoil-3*kick-9*settle)
			d.facing(4+6*raise-11*recoil+8*kick,2-4*raise+2*kick)
			d.mix_to(Track.GRIP_X,-15+19*raise-3*recoil+12*kick)
			d.mix_to(Track.GRIP_Y,-4-17*raise-4*recoil+4*kick)
			d.mix_to(Track.SPAN,53-6*recoil)
			d.mix_to(Track.PIVOT,54+7*raise)
			d.mix_to(Track.ANGLE,-13-13*raise+6*recoil+5*kick)
			d.mix_to(Track.TILT,-8)
			d.mix_to(Track.RELEASE,0)
			d.mix_to(Track.TURN,0)
			d.mix_to(Track.WIND,-6*raise+19*recoil-8*kick)
			d.look_at=Vector2(156,-188)
		&"stack":
			var n:int=d.guard_layers
			var step:=step_at(dt,n)
			var down:=1.0-pow(sin(PI*clampf(step,0,n-1)),2)
			var start:=smoothstep(-26,-16,dt)
			var end:=smoothstep(4,20,dt)
			var weight:=start*(1-end)
			var lift:=(1.0-down)*weight
			d.mix_to(Track.X,4+3*weight)
			d.mix_to(Track.DROP,8+7*weight-1.7*lift)
			d.facing(9+6*weight,8-5*weight+2*lift)
			d.mix_to(Track.GRIP_X,-9+18*weight-4*lift)
			d.mix_to(Track.GRIP_Y,-7-11*weight-3*lift)
			d.mix_to(Track.ANGLE,-11-3*weight-4.7*lift)
			d.mix_to(Track.SPAN,49)
			d.mix_to(Track.PIVOT,60)
			d.mix_to(Track.TILT,-8)
			d.mix_to(Track.RELEASE,0)
			d.mix_to(Track.TURN,0)
			d.look_at=Vector2(120,-166)

static func surface(a,dt:float):
	var hand:Vector2=a.d.handF
	var other:Vector2=a.d.handN
	var open:=smoothstep(-12,-2,dt)
	var off:=smoothstep(11,23,dt)
	var hit:=smoothstep(-2,0,dt)*(1-smoothstep(0,9,dt))
	var alpha:=open*(1-off)
	if alpha<.01:return
	var p:=hand.lerp(other,.41)+Vector2(5,-5)
	var r:=lerpf(16,66,open)+5*hit-7*off
	var size:=Vector2(r*(.68-.045*hit),r)
	var angle:=.31
	var spot:=p+Vector2(size.x*.98,-size.y*.12).rotated(angle)
	# The rim goes behind the hands. The broad reflected light intersects
	# the palm instead of leaving a detached symbol beside the character.
	Silk.wash(a,Silk.SURFACE,p,size.x,size.y,angle,SKY,.63*alpha)
	Silk.wash(a,Silk.SURFACE,p,size.x-2,size.y-2,angle,BLUSH,.46*alpha)
	Silk.wash(a,Silk.SOFT,p,size.x*1.26,r*1.13,angle,Color("ffcaea"),(.28+hit*.3)*alpha)
	Silk.sheen(a,p,size,angle,-2.08,.78,SKY,alpha,2.27)
	Silk.sheen(a,p,size,angle,.64,3.07,BLUSH,alpha,2)
	Silk.sheen(a,p,size*.907,angle,-1.65,-.68,WHITE,alpha*.88,1.32)
	Silk.sheen(a,p,size*.894,angle,.43,1.27,SKY,alpha*.81,1.71)
	var travel:=smoothstep(-2,18,dt)
	Silk.wash(a,Silk.RIM,p.lerp(spot,.92*(1-travel)),size.x*travel,size.y*travel,angle,WHITE,.67*(1.0-travel)*open)
	impact(a,spot,dt,BLUSH,-.14,false)

static func impact(a,spot:Vector2,dt:float,hue:Color,angle:float,metal:bool):
	if dt< -8 or dt>16:return
	var incoming:=smoothstep(-8,-.5,dt)
	var pulse:=incoming*(1-smoothstep(.3,8.0,dt))
	var dir:=Vector2.from_angle(angle)
	var q:=clampf(dt/15,0,1)
	var end:=spot+dir*73*(1-incoming)
	var length:=51*(1.0-smoothstep(-1.4,2.8,dt))
	Silk.streak(a,end-dir*3,end+dir*length,3.4,hue,pulse)
	Silk.glimmer(a,spot,hue,1.32*pulse,pulse,angle+.29)
	if dt<0:return
	for j in (9 if metal else 6):
		var amt:=fposmod(.38+.618*j,1)
		var ray:=Vector2.from_angle(angle-1.45+2.9*(j+.21)/8)
		if not metal:ray=Vector2.from_angle(angle-1.23+2.46*(j+.13)/5.6)
		var dist:=(21+amt*46)*(1-pow(1-q,3))
		var point:=spot+ray*dist+Vector2(0,q*q*(16 if metal else 5))
		var w:=(1-q)*(1.4+amt)
		Silk.streak(a,point-ray*(3+amt*16)*(1-q),point,w,hue,(1-q)*.98)
		Silk.wash(a,Silk.SOFT,point,1+w,1+w,0,WHITE,1-q)

static func parry(a,dt:float,light:bool):
	if dt< -11 or dt>22:return
	var axis:Vector2=(a.d.nib-a.d.tail).normalized()
	var hand:Vector2=a.d.handF
	var angle:=axis.angle()
	var normal:=axis.orthogonal()
	var spot:=hand.lerp(a.d.nib,.69)+normal*6.3
	var flash:=smoothstep(-2,.1,dt)*(1-smoothstep(3,18,dt))
	var warm:=SUN if light else Color("ffe1a5")
	# Specular reflection runs along the physical barrel from the collision.
	var front:=hand+normal*5.9+axis*5.2
	var tip:Vector2=a.d.nib+normal*5.2-axis*12.0
	Silk.streak(a,front,tip,2.7,warm,flash)
	Silk.wash(a,Silk.SOFT,spot,38,15,angle,SUN,flash*.64)
	var step:=smoothstep(-1,12,dt)
	Silk.streak(a,spot.lerp(front,step),spot.lerp(front,step)+axis*14,2.1,WHITE,flash)
	impact(a,spot,dt,warm,-.86,true)
	if light and dt>5:
		var q:=smoothstep(5,21,dt)
		# A successful guard returns the pulse to Pippi's hand.
		var spark:=spot.lerp(a.d.handN,q)-Vector2(0,sin(q*PI)*19)
		Silk.streak(a,spark+axis*17,spark,3.5,SUN,.82*sin(PI*q))
		Silk.glimmer(a,spark,WHITE,.48,sin(q*PI),angle)

static func layers(play)->int:
	return clampi(play.guard_layers,3,5) if play.guard_layers else (3 if play.light else (5 if play.plus else 4))

static func step_at(dt:float,n:int)->float:
	return (dt+17.0)*(n-1)/17.0

static func stack(a,dt:float):
	var n:int=layers(a.play)
	var step:=step_at(dt,n)
	var center:=Vector2(119,-167)
	var end:=1-smoothstep(9,22,dt)
	if end<.01:return
	var top:=clampi(floori(step+.16),-1,n-1)
	for m in n:
		var i:=n-m-1 if m<n-1-top else m-(n-1-top)
		var offset:float=step-i
		var approach:=smoothstep(-1.02,0,offset)
		var fade:=smoothstep(-2.6,-.75,offset)*end
		if fade<.001:continue
		var hit:=smoothstep(-.19,0,offset)*(1-smoothstep(0,.54,offset))
		var depth:=maxf(0,minf(n-1,step)-i)
		var p:=center+Vector2(7,-6)*(maxf(0,-offset)) - Vector2(3.8,-4.4)*depth
		var ink:=Color("649452").lerp(LEAF,approach)
		if offset>1:ink=ink.darkened(.15)
		Silk.note(a,p,21+hit*1.8,ink,i+1,fade*(.39+.6*approach),1-approach)
		if hit>.02:Silk.glimmer(a,p+Vector2(-19,1),WHITE,.7*hit,hit)
	# The last hit fixes the entire stack into a single, widening shield.
	if dt>0:
		var seal:=smoothstep(0,22,dt)
		Silk.wash(a,Silk.SURFACE,center,22+7*seal,22+38*seal,.25,LEAF,end*.8)
		Silk.sheen(a,center,Vector2(24+7*seal,22+38*seal),.25,-1.87,1.38,WHITE,end,1.8)
