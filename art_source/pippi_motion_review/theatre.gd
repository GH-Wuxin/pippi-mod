extends Node2D

# A review-only stage. All poses, traces, accessories and moving pens come
# from the combat scene. This layer supplies a floor and simple stand-ins
# for key caps and target positions without loading a combat room.
const Sim=preload("res://simulation.gd")
const Ink=preload("res://Pippi/scenes/creature_visuals/performer/ink.gd")
const Pad=preload("res://Pippi/scenes/creature_visuals/performer/inputs.gd")
const W=1280
const H=720
const FLOOR=640.0
const INTRO=9
const OUTRO=12
var light:=ShaderMaterial.new()
var backdrop:=ColorRect.new()
var floor_layer:=Node2D.new()
var shots:=Node2D.new()
var sim:Sim
var view:=Vector2.ZERO
var zoom:=1.0
var hue:=Color.WHITE
var glyphs:=[]
var id:StringName
var current_frame:=0
var capture_hz:=60
var intro_length:=INTRO
var tail_length:=OUTRO
var finish_frame:=-1
var input_times:=[-999,-999]
var struck:=-1
var beat:=-1
var marks:=[]
var impacts:=[]
var hand:=[]
var head:=[]
var launch:=-1
var caught:=-1
var actual_contact:=-1
var stopped:=false
var idle:=false
var actor_key:StringName

static func fit(root:Node,key:StringName,opt:PackedStringArray)->Rect2:
	var trial:=Sim.new()
	root.add_child(trial)
	trial.start(key,opt)
	var area:=Rect2(-75,-287,205,292)
	for i in 1400:
		var offset:=trial.body._footwork.offset
		var d:=trial.actor.d
		for mark in ["nib","tail","handF","toeF","toeN","handN","tuft","elbowN"]:
			var q:Vector2=d[mark]+offset
			area=area.expand(q-Vector2(17,17)).expand(q+Vector2(17,12))
		var center:Vector2=d.head+offset
		area=area.expand(center-Vector2(54,51)).expand(center+Vector2(44,30))
		if trial.end():break
		trial.advance()
	if key in trial.actor.Direction.FREE or key in trial.actor.Direction.HELD or key in trial.actor.Direction.ACCENTS:
		area=area.merge(Rect2(-151,-326,417,342))
	trial.free()
	return area

func configure(key:StringName,opt:PackedStringArray):
	id=key
	capture_hz=120 if "120" in opt else 60
	intro_length=roundi(INTRO*capture_hz/60.0)
	tail_length=roundi(OUTRO*capture_hz/60.0)
	idle=key==&"idle"
	actor_key=key if not idle else &"strike_pippi"
	var box:=fit(self,actor_key,opt) if not idle else Rect2(-74,-301,317,306)
	zoom=minf(2.025,minf((FLOOR-44.0)/-box.position.y,(W-154.0)/box.size.x))
	var x:float=(.40 if Sim.Catalog.attack(key) else .444)*W
	if key==&"overaim":x=.172*W
	elif Sim.Flights.SPANS.has(key):x=.345*W
	elif key in [&"full_screen_jump",&"yomi_yori",&"cross_screen",&"ending_spike"]:x=.321*W
	view=Vector2(roundf(clampf(x,68-box.position.x*zoom,W-78-box.end.x*zoom)),FLOOR)
	# The close-up is a second run at 120 Hz. Change only the viewport to
	# preserve the world coordinates used by the airborne stylus.
	if "detail" in opt:
		var camera:Vector3={
			&"repeat_slider":Vector3(643,258,1.65),
			&"overaim":Vector3(357,272,2.014),
			&"miss":Vector3(663,278,1.82)
		}.get(key,Vector3(view.x+38,265,1.79))
		var crop:=Transform2D.IDENTITY.scaled(Vector2.ONE*camera.z)
		crop.origin=Vector2(W,H)*.5-Vector2(camera.x,camera.y)*camera.z
		get_viewport().canvas_transform=crop
	hue=Ink.pigment(key)
	light.shader=preload("res://studio_light.gdshader")
	light.set_shader_parameter("floor_v",FLOOR/H)
	light.set_shader_parameter("center_u",view.x/W)
	light.set_shader_parameter("accent",hue)
	backdrop.material=light
	backdrop.size=Vector2(W,H)
	add_child(backdrop)
	add_child(floor_layer)
	floor_layer.draw.connect(draw_stage)
	var scene:=Node2D.new()
	scene.position=view
	scene.scale=Vector2.ONE*zoom
	add_child(scene)
	scene.add_child(shots)
	shots.draw.connect(draw_keys)
	sim=Sim.new()
	scene.add_child(sim)
	sim.actor.face_frame=0.0
	sim.body._process(0.0)
	sim.fps=capture_hz
	sim.step_time=1.0/capture_hz
	sim.frame=0
	sim.done=true
	for j in 48:
		var v:=float(j)
		var q:=Vector2(fposmod(v*331.07+123,W),fposmod(v*159.02+35,FLOOR-44))
		if abs(q.x-view.x)<196.0:continue
		glyphs.append([q,.63+fposmod(v*1.71,1.63),v])
	if idle:
		sim.actor.idle_time=0.0
		finish_frame=335

func draw_stage():
	var c:=floor_layer
	var base:=view
	var cx:float=base.x
	var fx:=float(current_frame)*60.0/capture_hz
	# Quiet vinyl grooves and scattered light from the rhythm track.
	var origin:=Vector2(cx+34,341)
	var ink:=Color("edecff")
	for radius:float in [263.0,271.0,365.0,492.0]:
		var u:=radius*.033
		c.draw_arc(origin,radius,3.14+u*.046,6.8,160,Color(ink,.065),1.18,true)
		c.draw_arc(origin,radius,2.16,2.64,48,Color(ink,.10),1.21,true)
		var theta:=3.87+u*.34
		c.draw_arc(origin,radius,theta,theta+.16,18,Color(hue,.38),2.08,true)
	c.draw_line(Vector2(0,FLOOR-22),Vector2(W,FLOOR-22),Color("f3d7fa14"),1,true)
	for i in range(2,104):
		var p:=Vector2(i*12.4,FLOOR-21)
		c.draw_line(p,p+Vector2(0,3.0 if i%4 else 6.0),Color(ink,.13 if i%4 else .23),1.14,true)
	for g in glyphs:
		var strength:=.52+.48*cos(fx*.032+g[2])
		c.draw_circle(g[0],g[1],Color(ink,.18+.32*strength),true,-1,true)
		if int(g[2])%5==0:
			var r:float=g[1]*(1.0+.94*strength)
			var delta:=Vector2(0,1)*r
			c.draw_line(g[0]-delta*2,g[0]+delta*2,Color(ink,.29),1.24,true)
			c.draw_line(g[0]-delta.orthogonal(),g[0]+delta.orthogonal(),Color(ink,.24),1.24,true)
	var mid:=sim.body._footwork.offset
	var shade:=1.0-smoothstep(0,108,-mid.y)*.79
	var offset:float=sim.actor.d.hips.x
	for i in 16:
		var ff:=i/16.0
		var extent:float=zoom*(79-53*ff)*(1-.15*shade)
		c.draw_set_transform(base+Vector2((mid.x+offset*.6+10)*zoom,4),0,Vector2(1,.118))
		c.draw_circle(Vector2.ZERO,extent,Color("161328",.025*shade),true,-1,true)
		c.draw_set_transform(Vector2.ZERO)
	var feet:=sim.body._stylus.shoes()
	for j in feet.size():
		var side:="N" if j==0 else "F"
		var sole:Vector2=feet[j]
		var center:Vector2=sim.actor.d["ankle"+side].lerp(sim.actor.d["toe"+side],.4)
		var pad:Vector2=Vector2(lerpf(center.x,sole.x,.17),sole.y)+mid
		var shadow:=1.0-smoothstep(-2.0,18.0,-pad.y)
		if shadow<=.01:continue
		c.draw_set_transform(base+Vector2(pad.x*zoom,.25),0,Vector2(1,.18))
		c.draw_circle(Vector2.ZERO,16*zoom,Color("191426",shadow*.25),true,-1,true)
		c.draw_set_transform(Vector2.ZERO)

func draw_keys():
	if idle or current_frame<intro_length or stopped:return
	var p:=sim.actor.play
	if not p.active():return
	var c:=shots
	if id in [&"warmup",&"key_sequence",&"slash_alt",&"muscle_memory",&"finger_switch",&"chord_snap",&"mmmmmmm"]:
		var alpha:=smoothstep(1,9,p.tick)*(1.0-smoothstep(p.track.duration-18,p.track.duration-8,p.tick))
		if alpha<.006:return
		var pair:bool=id!=&"chord_snap" and id!=&"warmup"
		for i in (2 if pair else 1):
			var key:Vector2=Pad.PADS[i] if id!=&"chord_snap" else Vector2(76,-120)
			var down:=1.0-smoothstep(0.0,5.8,float(current_frame-input_times[i])*60.0/capture_hz)
			var tint:Color=Ink.ROSE if i==0 else Ink.AQUA
			c.draw_set_transform(key+Vector2(0,2+down),0,Vector2(1,.37))
			c.draw_circle(Vector2(0,9),16,Color("28233f",alpha*.93),true,-1,true)
			c.draw_circle(Vector2.ZERO,16,Color(Color("343454").lerp(tint,.21+.58*down),alpha),true,-1,true)
			c.draw_arc(Vector2.ZERO,16,0,TAU,32,Color(tint.lightened(.23),alpha*.92),1.8,true)
			if down>.01:c.draw_arc(Vector2.ZERO,25-7*down,0,TAU,32,Color("fff1f5",alpha*down),1.5,true)
			c.draw_set_transform(Vector2.ZERO)
	if id==&"overaim":
		var prop:=sim.body._tossed_stylus
		for i in (1 if sim.solo else 2):
			var point:=sim.target if i==0 else sim.bounce
			var alpha:=smoothstep(1,9,p.tick)*(1.0-smoothstep(36,42,p.tick))
			var k:float=1.0-smoothstep(0,12,float(current_frame-impacts[i])*60.0/capture_hz) if impacts.size()>i else 0.0
			var tint:=Ink.ROSE if i==0 else Ink.AQUA
			c.draw_circle(point,15+7*k,Color(tint,(.18+k*.53)*alpha),true,-1,true)
			c.draw_arc(point,15,0,TAU,48,Color(tint.lightened(.42),.88*alpha),1.5,true)
			c.draw_circle(point,3.8,Color(tint.lightened(.68),alpha),true,-1,true)
			c.draw_arc(point,33-15*k,0,TAU,54,Color(tint,k*alpha),1.9,true)
		if not prop.visible:return

func tick(opt:PackedStringArray):
	if idle:
		if current_frame>0:sim.advance()
	elif current_frame==intro_length:
		sim.start(id,opt)
	else:
		sim.advance()
	var a:=sim.actor
	var p:=a.play
	var d:=a.d
	if p.active():
		if actual_contact<0 and p.tick>=p.track.contact-.01:
			actual_contact=current_frame
		if a.inputs.channel>=0:
			input_times[0 if id==&"chord_snap" else a.inputs.channel]=current_frame
			if a.inputs.channel!=struck and Pad.TAPS.has(id):marks.append(current_frame)
		struck=a.inputs.channel
		if id==&"overaim":
			var prop:=sim.body._tossed_stylus
			if prop._launched:
				var played:float=(1 if sim.solo else 2)-prop._contacts.size()
				if played>impacts.size():
					impacts.append(current_frame)
					marks.append(current_frame)
		elif p.beat>beat:
			beat=p.beat
			marks.append(current_frame)
		if a.rig.afloat and launch<0:launch=current_frame
		if not a.rig.afloat and launch>=0 and caught<0:caught=current_frame
	elif not idle and current_frame>intro_length and finish_frame<0 and sim.end():
		stopped=true
		finish_frame=current_frame+tail_length
	var at:Vector2=d.handN.lerp(d.handF,.49)+sim.body._footwork.offset
	var center:Vector2=d.head+sim.body._footwork.offset
	hand.append(roundi(view.x+zoom*at.x))
	hand.append(roundi(view.y+zoom*(at.y-9)))
	head.append(roundi(view.x+zoom*center.x))
	head.append(roundi(view.y+zoom*center.y))
	light.set_shader_parameter("power",a.rig.strength)
	floor_layer.queue_redraw()
	shots.queue_redraw()

func summary()->Dictionary:
	if marks.is_empty() and actual_contact>=0:marks.append(actual_contact)
	return {"name":id,"anchor":[view.x,view.y],"zoom":zoom,"frames":current_frame,"fps":capture_hz,
		"launch":launch,"catch":caught,"contact":actual_contact,"marks":marks,"hand":hand,"head":head}
