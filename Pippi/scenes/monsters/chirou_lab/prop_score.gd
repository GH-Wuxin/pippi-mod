extends RefCounted
const D=preload("res://Pippi/scenes/monsters/chirou_lab/stage_score.gd")
const RUBY=Color("#ff6479");const BLUE=Color("#70d7ef");const GOLD=Color("#f6d38f");const PALE=Color("#f5e1c0")
static func build(k:String,t:float,clock:float,n:int,near:Vector2,far:Vector2,hidden:bool,h:float)->Array:
	var a:=[];var s:=sin(PI*clampf(t*.5,0.,1.))
	if k=="cut":
		var rise:=smoothstep(0,.52,t);var end:=smoothstep(1.6,2,t);var p:=Vector2(-153,-191-22*rise);var split:=smoothstep(.94,1.33,t)
		D.sector(a,p+Vector2(0,19),Vector2(17+split*6,4),0,TAU,GOLD,s*.62,1.6)
		if t<=1.:D.gem(a,p,9.8,16.5,-.1+.13*t,PALE if hidden else RUBY,rise)
		else:
			for sd in [-1,1]:D.gem(a,p+Vector2(sd*split*15.,sin(split*PI)*-8.+split*3),6.3,11.5,sd*(.1+.34*split),PALE if hidden else (BLUE if sd>0 else RUBY),(1.-end)*.95)
		D.line(a,p+Vector2(-9,-12)*s,p+Vector2(11,14)*s,PALE,clampf(1.-absf(t-1.)*4.,0,1),1.35)
	elif k=="gem":
		var col:=BLUE if n%2==0 else RUBY
		var p:=(Vector2(-131,-256) if n%2 else Vector2(-108,-190))
		var q:=clampf(t,0,1);var after:=clampf(t-1,0,1)
		D.gem(a,p+Vector2(-5*q,-6*sin(q*PI)),5+6*q,8+7*q,-.18+q*.33,PALE if hidden else col,clampf(q*3.,0,1)*(1.-after))
		if absf(t-1)<.23:D.line(a,near if n%2 else far,p,col,.5*(1.-absf(t-1)/.23),2)
	elif k in ["don","rim","facet"] and h<.25:
		var f:=clampf(h/.25,0,1)
		var spot:=Vector2(-133,-148) if k!="rim" else (Vector2(-153,-159) if n%2 else Vector2(-100,-141))
		var reach:=12. if k=="don" else 6. if k=="rim" else 20.
		D.sector(a,spot,Vector2(4+reach*f,1+3.5*f),.35,4.85,GOLD,.88*(1.-f),1.4)
	elif k=="perfect":
		for j in 3:
			var angle:=j*TAU/3+clock*.53;var pt:=Vector2(-94,-193)+Vector2(cos(angle)*17,sin(angle)*6)
			D.line(a,pt-Vector2(2,0),pt+Vector2(2,0),GOLD,s*.7,1.3)
	elif k=="defeat":
		var f:=clampf((t-.44)/.82,0,1);var z:=smoothstep(0,1,f);var bounce:=sin(clampf((t-1.25)/.35,0,1)*PI)*4.
		for sd in [-1,1]:
			var pos:=Vector2(-107-18*z+sd*14*z,-204+198*z-sin(z*PI)*34.-bounce)
			var basis:=Vector2.from_angle(sd*(.32+z*1.22));var normal:=basis.orthogonal()
			var p1:=pos-9*basis;var p2:=pos+basis*5+normal*4;var p3:=pos+basis*10-normal*3
			D.poly(a,[p1,p2,p3],RUBY if sd<0 else BLUE,smoothstep(.20,.5,t)*.96)
			D.line(a,p1,p2,PALE,.68*smoothstep(.2,.5,t),1.2)
	return a
