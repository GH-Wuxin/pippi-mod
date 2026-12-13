extends "res://Pippi/scenes/monsters/finale/actor.gd"
## All scheduling, damage targets, FL masking, native sounds and animation handshakes
## stay in the original class. Only this one encounter opts in to the new artists.
const Rig=preload("res://Pippi/scenes/monsters/chirou_lab/rig.gd")
const Taiko=preload("res://Pippi/scenes/monsters/chirou_lab/drum.gd")
const BeatPainter=preload("res://Pippi/scenes/monsters/chirou_lab/painter.gd")
const Props=preload("res://Pippi/scenes/monsters/chirou_lab/props.gd")
var limbs
var instrument
var scoreprops
var entered:=0.
var sampled := 0.0
var last_strike := Vector2.ZERO
func _ready():
	super()
	species="chirou";art=BeatPainter.new()
	instrument=Taiko.new();instrument.z_index=-11;instrument.name="FestivalDrum";add_child(instrument)
	limbs=Rig.new();limbs.z_index=-10;limbs.name="ChirouSkeletalPerformer";add_child(limbs)
	scoreprops=Props.new();scoreprops.z_index=-1;scoreprops.name="RubyMusicStand";add_child(scoreprops)
	limbs.pose("enter",0.,0.,1)
func _process(dt:float):
	if dead:
		# Original actor flattened and stopped itself in 0.89s; use an authored knee,
		# drooping bachi and settling garment. Gameplay still decides room lifetime.
		clock+=dt;death_age+=dt
		modulate.a=1.-smoothstep(1.72,2.12,death_age)
		if death_age>2.14:set_process(false)
	else:
		super(dt)
	entered += dt
	# Restrict only a quiet idle. Carry the fractional interval at 60/90/144 Hz.
	if not dead and motion=="idle" and entered>=1.29 and hurt_age>=.53 and limbs.signal_motion=="idle":
		sampled += dt
		if sampled < 1.0/30.0: return
		sampled = fmod(sampled,1.0/30.0)
	else:
		sampled = 0.0
	sample_visual()

func contact(id:int):
	var allowed:=not dead and not landed and id==ticket and motion!="idle"
	super(id)
	if not allowed:return
	if limbs:
		sample_visual()
		limbs.remember_contact()
		last_strike = limbs.striking_tip()
	if instrument and motion in ["don","rim","facet"]:
		instrument.strike(motion)
	if is_inside_tree():get_tree().call_group("chorus_chirou_clockwork_stage","impact")
func fall():
	if dead:return
	super();set_process(true);sample_visual()
func sample_visual():
	if not limbs:return
	var key:String=motion
	var ph:float=phase()
	if dead:
		key="defeat";ph=death_age/.92 if death_age<.92 else 1+clampf((death_age-.92)/1.03,0,1)
	elif hurt_age<.53 and motion=="idle":
		key="hurt";ph=hurt_age/.13 if hurt_age<.13 else 1.+clampf((hurt_age-.13)/.40,0,1)
	elif entered<1.29 and motion=="idle":
		key="enter";ph=entered/.70 if entered<.70 else 1.+clampf((entered-.70)/.59,0,1)
	limbs.pose(key,ph,clock,beat_no,beat_count>1)
	instrument.advance(clock)
	scoreprops.update_visual(key,ph,clock,limbs.near_tip,limbs.far_tip,beat_no,masked,since)
	get_tree().call_group("chorus_chirou_clockwork_stage","cue",key,ph,beat_no)
	queue_redraw()
