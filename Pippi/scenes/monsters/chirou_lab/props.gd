extends Node2D
const SCORE=preload("res://Pippi/scenes/monsters/chirou_lab/prop_score.gd")
var cmds:=[]
func update_visual(kind:String,t:float,clock:float,near:Vector2,far:Vector2,n:int,hidden:bool,hit:float):
	cmds=SCORE.build(kind,t,clock,n,near,far,hidden,hit);queue_redraw()
func v(x:Array)->Vector2:return Vector2(x[0],x[1])
func c(x:Array)->Color:return Color(x[0],x[1],x[2],x[3])
func _draw():
	for o in cmds:
		match o[0]:
			"l":draw_line(v(o[1]),v(o[2]),c(o[3]),o[4],true)
			"p":
				var pts:=PackedVector2Array()
				for point in o[1]:pts.append(v(point))
				draw_colored_polygon(pts,c(o[2]))
			"a":
				var pts:=PackedVector2Array();var cent:=v(o[1]);var rad:=v(o[2]);var n:=maxi(7,ceili(absf(o[4]-o[3])*10))
				for j in n+1:pts.append(cent+Vector2.from_angle(lerpf(o[3],o[4],j/float(n)))*rad)
				draw_polyline(pts,c(o[5]),o[6],true)
