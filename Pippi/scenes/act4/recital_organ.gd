extends Node2D
## Hand-drawn register, articulated sunburst, and the theatre's suspended
## conductor. Wood, brass and enamel have separate silhouette and bevel.
const SUN := Vector2(836,411)
const INK := Color("312337")
const LACQUER := Color("382438")
const WINE := Color("663751")
const EDGE := Color("ab6953")
const BRASS := Color("dba264")
const GILT := Color("f1c68a")
const BLUE := Color("2c2943")
const COAL := Color("382839")
const TEETH := 30
var music
const Plate = preload("res://Pippi/scenes/monsters/stage_plate.gd")
var wheel: Plate
var tooth_key := GILT
var paint_age := 0.0
var extra := PackedFloat32Array()
var pipe_y := PackedFloat32Array()
var elapsed := 0.0
var active := 1.0
var key := GILT
var tint := WINE
var rate := 0.0
var light := 0.0
var spin := 0.0
var hint := 0.0
var level := Vector4(1,0,0,0)

func _ready() -> void:
	music = get_parent()
	var fixed := Plate.new(Rect2(472,-6,728,530), _arch)
	fixed.name = "Proscenium"
	fixed.show_behind_parent = true
	add_child(fixed)
	wheel = Plate.new(Rect2(-94,-94,188,188), _teeth)
	wheel.position = SUN
	wheel.show_behind_parent = true
	add_child(wheel)
	for i in 16:
		pipe_y.append(17.0)
		extra.append(0.0)

func strike(index: int, heavy: bool) -> void:
	var k := (index * 5 + 3) % 8
	for j in 16:
		var distance := absf(float(j%8-k))
		extra[j] = maxf(extra[j], 1.0 if heavy else exp(-distance*.77) * (1.0 if (j/8)==(index%2) else .48))

func tick(dt: float) -> void:
	# The pipes' springs lag both the attack clock and each other.
	# Each rank is limited to the clearance under its arch keystone.
	elapsed = music.t
	rate = music.phasor
	spin = music.rotor
	level = music.weights
	light = music.blow
	hint = music.wind
	active = 1.0-smoothstep(0.0,1.0,music.curtain)*(1.0-music.coda*.43)
	key = BRASS.lerp(music.key, .84*active)
	tint = WINE.lerp(music.glass, .81*active)
	for i in 16:
		var n := i%8
		var speed := rate * PI - .53*n + (.77 if i>=8 else 0.0)
		var chord := .52 + .19*cos(speed) + .16*sin(.52*speed+.68*n) + .13*sin(.63*speed+2.17*n)
		var length_max := 151.0 - n*9.0 - maxf(n-3.0,0.0)*5.3
		var energy := minf(1.0, (.30 + .60*chord + .41*extra[i] + .24*hint)*active)
		var target := 14.0 + (length_max-14.0)*energy
		pipe_y[i] = lerpf(pipe_y[i],target,1.0-exp(-dt*(15.2 if target>pipe_y[i] else 7.2)))
		extra[i] *= exp(-dt*4.6)
	# The wheel rotates every frame. Its brasswork only changes with phase.
	wheel.rotation = spin*.24
	if absf(key.r-tooth_key.r)+absf(key.g-tooth_key.g)+absf(key.b-tooth_key.b) > .08:
		tooth_key = key
		wheel.refresh()
	paint_age += dt
	if light > .04 or hint > .03 or music.rose > .0 or paint_age >= 1.0/30.0:
		paint_age = fmod(paint_age, 1.0/30.0)
		queue_redraw()

func _facet(canvas: Node2D, points: Array, fill: Color) -> void:
	canvas.draw_colored_polygon(PackedVector2Array(points),fill)

func _diamond(canvas: Node2D, pos: Vector2, w: float, h: float, fill: Color) -> void:
	_facet(canvas,[pos-Vector2(w,0),pos-Vector2(0,h),pos+Vector2(w,0),pos+Vector2(0,h)],fill)

func _arch_pos(u: float) -> Vector2:
	return Vector2(836+312.0*sin(u),476.0-201.0*cos(u))

func _arch(arch: Node2D) -> void:
	# Fasten the crown and the two brass rails to the original voussoirs.
	var a := PackedVector2Array()
	var b := PackedVector2Array()
	for j in 101:
		var v := _arch_pos(-1.37+2.74*j/100.0)
		a.append(v)
		b.append(v+Vector2(0,4))
	arch.draw_polyline(b, INK, 5.4, true)
	arch.draw_polyline(a, INK, 6.0, true)
	arch.draw_polyline(a, EDGE, 3.4, true)
	arch.draw_polyline(a, GILT, 1.0, true)
	for k in range(-9,10):
		var q := _arch_pos(float(k)*.145)
		arch.draw_circle(q,4.7,INK,true,-1,true)
		arch.draw_circle(q,3.1,BRASS,true,-1,true)
		arch.draw_circle(q+Vector2(-.3,-1),1.1,GILT)
	for u in [-1.37,1.37]:
		var foot := _arch_pos(u)
		arch.draw_circle(foot,9,INK,true,-1,true)
		arch.draw_circle(foot,6,EDGE,true,-1,true)
		arch.draw_circle(foot,4.2,BRASS,true,-1,true)
		arch.draw_circle(foot-Vector2(1,1),1.75,GILT,true,-1,true)
	# Wood-block plinth, suspended chain swags and etched hammer housings.
	for side in [-1,1]:
		var s := float(side)
		arch.draw_set_transform(Vector2(836,0),0,Vector2(s,1))
		for j in 2:
			var chain := PackedVector2Array()
			for i in 41:
				var f := i/40.0
				var x := lerpf(29,337.0 if j==1 else 306.0,f)
				var y := lerpf(206,34.0+j*41.0,f) + 41.0*sin(PI*f)
				chain.append(Vector2(x,y))
			arch.draw_polyline(chain, INK,3.7,true)
			arch.draw_polyline(chain, Color("ad735e"),1.35,true)
			for n in range(2,39,3):
				arch.draw_circle(chain[n],2.1,LACQUER)
				arch.draw_circle(chain[n]-Vector2(.2,.54),1.4,BRASS)
		for k in 3:
			var x := 126.0+k*48.0
			var u := (x-29.0)/308.0
			var root := Vector2(x,lerpf(206.0,75.0,u)+41.0*sin(PI*u))
			var tip := root + Vector2(0,23.0+k*6.0)
			arch.draw_line(root,tip,BRASS,1.25,true)
			_diamond(arch,tip,5,10,INK)
			_diamond(arch,tip,3,7,BRASS)
		_facet(arch,[Vector2(59,493),Vector2(85,459),Vector2(232,462),Vector2(252,494),Vector2(250,502),Vector2(59,502)],INK)
		arch.draw_rect(Rect2(77,475,162,22),LACQUER)
		arch.draw_rect(Rect2(79,480,158,2),EDGE)
		arch.draw_rect(Rect2(72,494,175,3),BRASS)
		for k in 3:
			var lift := Vector2(212+5*k,450-24*k)
			_facet(arch,[lift+Vector2(0,13),lift-Vector2(4,8),lift+Vector2(27,-30),lift+Vector2(20,0)],INK)
			_facet(arch,[lift+Vector2(1,9),lift-Vector2(1,7),lift+Vector2(24,-26),lift+Vector2(18,-1)],EDGE)
			arch.draw_line(lift+Vector2(-1,-7),lift+Vector2(24,-26),GILT,1.0,true)
	arch.draw_set_transform(Vector2.ZERO)
	# Segmented cradle with a central keystone, not a freestanding HUD ring.
	arch.draw_arc(SUN+Vector2(0,4),84,0,TAU,128,INK,28,true)
	arch.draw_arc(SUN,84,0,TAU,128,LACQUER,25,true)
	arch.draw_arc(SUN,94,0,TAU,128,EDGE,3,true)
	arch.draw_arc(SUN,92,0,TAU,128,BRASS,1.6,true)
	for j in 12:
		var ang := j*TAU/12.0
		arch.draw_set_transform(SUN,ang)
		_diamond(arch,Vector2(94,0),10,6,INK)
		_diamond(arch,Vector2(94,0),7,3.8,BRASS)
	arch.draw_set_transform(Vector2.ZERO)
	# The winged waveform at the top of the room echoes the pennant motif.
	var c := Vector2(836,203)
	for s in [-1.0,1.0]:
		arch.draw_set_transform(c,0,Vector2(s,1))
		for j in 3:
			var g := Vector2(20,8-j*8)
			var edge := g+Vector2(33+j*11,-6-j*9)
			_facet(arch,[g+Vector2(0,15),g-Vector2(0,2),edge,edge+Vector2(-14,17)],INK)
			_facet(arch,[g+Vector2(1,13),g+Vector2(1,1),edge+Vector2(-4,4),edge+Vector2(-15,15)],EDGE)
			arch.draw_line(g+Vector2(1,1),edge+Vector2(-4,4),GILT,1.4,true)
	arch.draw_set_transform(Vector2.ZERO)
	arch.draw_line(Vector2(836,0),Vector2(836,267),INK,8.0)
	arch.draw_line(Vector2(836,0),Vector2(836,267),EDGE,3.5)
	arch.draw_line(Vector2(835,0),Vector2(835,267),GILT,1.0)
	_diamond(arch,c,44,54,INK)
	_diamond(arch,c,40,50,BRASS)
	_diamond(arch,c,38,46,LACQUER)
	arch.draw_circle(c,34,INK,true,-1,true)
	arch.draw_arc(c,31,0,TAU,72,EDGE,2.0,true)
	arch.draw_arc(c,28,0,TAU,72,BRASS,1.2,true)
	_diamond(arch,Vector2(836,276),15,19,INK)
	_diamond(arch,Vector2(836,276),12,15,BRASS)
	_diamond(arch,Vector2(836,276),9,11,LACQUER)


func _rank() -> void:
	for i in 16:
		var j := i%8
		var s := 1.0 if i>=8 else -1.0
		var x := 836.0 + s*(103.0+14.9*j)
		var y := 486.0-pipe_y[i]
		var h := 488.0-y
		var glint := .33+.27*active+.40*extra[i]
		var shine := key.lerp(GILT,.24)
		draw_rect(Rect2(x-7,y-2,14,h+5),COAL)
		draw_rect(Rect2(x-5.5,y,11,h),EDGE.lerp(tint,.12))
		draw_rect(Rect2(x-4.2,y+2,7.5,h-3),LACQUER)
		draw_rect(Rect2(x-2.2,y+2,4.6,h-3),WINE.lerp(tint,.39))
		draw_rect(Rect2(x-4.0,y+1,1.1,h-5),BRASS)
		draw_rect(Rect2(x+3.1,y+2,1.25,h-4),BRASS.lerp(EDGE,.32))
		draw_rect(Rect2(x-5.8,y+1,11.6,2.0),shine)
		draw_rect(Rect2(x-4,y+5,8,5),INK)
		draw_rect(Rect2(x-4,y+10,8,2),BRASS)
		var lit := minf(h-12.0,7.0+(.45+.52*extra[i])*(h-12.0))
		draw_rect(Rect2(x-1.8,y+12,3.6,lit),tint.lerp(shine,.29)*Color(1,1,1,glint))
		draw_rect(Rect2(x-5.6,468+2*(j%3),11.2,3.2),INK)
		draw_rect(Rect2(x-5.6,469+2*(j%3),11.2,1.0),BRASS)
	# Stop rail and sixteen little ivory notes, each physically lifts.
	for s in [-1.0,1.0]:
		draw_set_transform(Vector2(836,0),0,Vector2(s,1))
		draw_rect(Rect2(59,482,172,10),INK)
		draw_rect(Rect2(59,482,172,3),EDGE)
		draw_rect(Rect2(59,483,172,1),GILT)
		for i in 16:
			var response := extra[mini(7,i/2)+(8 if s>0 else 0)]
			var x := 67+i*9.8
			var y := 486+response*3.2
			draw_rect(Rect2(x,y,8.6,6.0-response*2.0),EDGE.lerp(key,.33+.46*response))
			if i%7 not in [2,6]:
				draw_rect(Rect2(x+6.7,y,4.2,3.5),INK)
	draw_set_transform(Vector2.ZERO)

func _teeth(canvas: Node2D) -> void:
	for j in TEETH:
		canvas.draw_set_transform(Vector2.ZERO,j*TAU/TEETH)
		_facet(canvas,[Vector2(73,-4.6),Vector2(85,-3),Vector2(86,3),Vector2(73,4.6)],INK)
		_facet(canvas,[Vector2(74,-4),Vector2(83,-2),Vector2(84,2),Vector2(74,3)],EDGE.lerp(tooth_key,.33))
		canvas.draw_line(Vector2(74,-3),Vector2(83,-2),BRASS,1.3,true)

func _wheel() -> void:
	draw_arc(SUN,74,0,TAU,120,INK,5,true)
	draw_arc(SUN,73,0,TAU,120,BRASS,2.5,true)
	draw_arc(SUN,70,0,TAU,120,key,1.35,true)
	draw_arc(SUN,87,0,TAU,120,INK,4,true)
	draw_arc(SUN,87,0,TAU,120,EDGE,2,true)
	# Spin: deploy the twelve gold vanes. Rank: turn them into a serrated crown.
	var bloom := (level.z+level.w)*active
	if bloom>.01:
		for j in 12:
			var angle := j*TAU/12.0 - spin*.71
			draw_set_transform(SUN,angle)
			var reach := minf(116.0,86.0+bloom*(17.0+10.0*level.w+8.0*light))
			var tip := Vector2(reach,10.0-17.0*level.w)
			_facet(self,[Vector2(82,-10),tip,Vector2(79,8)],INK)
			_facet(self,[Vector2(82,-8),tip-Vector2(3,0),Vector2(81,6)],EDGE.lerp(tint,.61))
			draw_line(Vector2(82,-8),tip-Vector2(3,0),key,1.5,true)
	draw_set_transform(Vector2.ZERO)
	for k in 3:
		var a := k*TAU/3.0-spin*.72
		draw_arc(SUN,66.6,a,a+.99,31,Color(key,.50+.24*light),1.65,true)
		var tip := SUN + Vector2.from_angle(a)*66.6
		draw_circle(tip,2.6,key,true,-1,true)
	# Timing: the pendulum reverses exactly at each half beat.
	if level.y>.01:
		var alpha := level.y*active
		var pivot := SUN-Vector2(0,64)
		var weight := pivot + Vector2(0,101).rotated(.39*cos(rate*PI))
		draw_line(pivot,weight,Color(INK,alpha),6,true)
		draw_line(pivot,weight,Color(key,alpha),2.1,true)
		draw_circle(weight,11,Color(INK,alpha),true,-1,true)
		draw_circle(weight,8,Color(key,alpha),true,-1,true)
		draw_circle(weight,5.7,Color(BLUE,alpha),true,-1,true)
		_diamond(self,weight,3.5,5.0,Color(key,alpha))
	# Foreground scallop and the lower gear's feet.
	for s in [-1.0,1.0]:
		draw_set_transform(SUN,0,Vector2(s,1))
		for k in 3:
			var o := Vector2(4.5,85+k*3.4)
			var t := o+Vector2(47-k*8,-12+k*4)
			draw_line(o,t,INK,5,true)
			draw_line(o,t,BRASS if k==0 else EDGE,2.8,true)
	draw_set_transform(Vector2.ZERO)
	_diamond(self,SUN+Vector2(0,84),10.0,13.0,INK)
	_diamond(self,SUN+Vector2(0,84),7.0,9.0,key)

func _gems() -> void:
	for j in 4:
		var at := _arch_pos((j-1.5)*.295)
		var touched := clampf(level[j]*active,0.0,1.0)
		var lit := 0.0
		for k in range(j+1):
			lit += level[k]
		lit *= active
		_diamond(self,at,13,16,INK)
		_diamond(self,at,10,13,BRASS)
		_diamond(self,at,8,11,INK)
		_diamond(self,at,6,8.7,LACQUER.lerp(tint,lit).lerp(key,touched))
		_diamond(self,at+Vector2(-1,-3),2,3,GILT.lerp(Color.WHITE,lit)*Color(1,1,1,.15+.76*lit))
		if touched>.01:
			draw_circle(at,19,Color(tint,.11*touched),true,-1,true)
			draw_circle(at,23,Color(tint,.05*touched),true,-1,true)
	# The five brass tongues in the suspended lozenge mirror the pennants.
	for n in 5:
		var v := Vector2(836+(n-2)*8,203)
		var reach := (4.0+(2-absi(n-2))*3.0)+active*(3.45+2.7*cos(rate*PI-n*1.15)+3.2*light)
		draw_line(v-Vector2(0,reach),v+Vector2(0,reach),key,4.2,true)
		draw_circle(v+Vector2(0,reach),2.1,key)
		draw_circle(v-Vector2(0,reach),2.1,key)
	_diamond(self,Vector2(836,276),5,7,tint)
	# Small burnished reflections chase the stone arch.
	for i in 2:
		var s := -1.0 if i==0 else 1.0
		var u := fposmod(spin*.74,1.7)
		for k in 9:
			var v := u-.028*k
			if v < 0 or v>1.33: continue
			var a := active*(1.0-k*.1)*smoothstep(0.0,.13,v)*(1.0-smoothstep(1.05,1.33,v))
			var at := _arch_pos(s*v)
			Plate.speck(self,at,2.8,Color(key,a*.84))
			Plate.speck(self,at,6.0,Color(key,a*.15))

func _dust() -> void:
	# Fixed low-discrepancy paths leave gameplay entropy untouched.
	for j in 56:
		var i := float(j)
		var f := fposmod(i*.61803399+elapsed*(.046+.011*(j%4)),1.0)
		var a := sin(f*PI)*(.48+.26*sin(.92*elapsed+i))*active
		var x := 836.0 + (1.0 if j%2==0 else -1.0)*(94+fposmod(i*123.47,247.0))
		var p := Vector2(x+sin(1.25*elapsed+i)*12.0,513.0-f*236.0)
		if j%6==0:
			_diamond(self,p,1.7,3.9,Color(key,a))
			Plate.speck(self,p,5.3,Color(tint,a*.11))
		else:
			Plate.speck(self,p,1.2,Color(key,a))

func _draw() -> void:
	if pipe_y.size()!=16: return
	_rank()
	_wheel()
	_gems()
	_dust()


