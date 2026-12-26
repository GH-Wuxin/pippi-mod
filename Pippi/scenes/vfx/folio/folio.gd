extends Node2D
# Set lists are the art dispatch table. The game passes the same logical key it uses for portraits.
const Attacks := preload("res://Pippi/scenes/vfx/folio/attacks.gd")
const Skills := preload("res://Pippi/scenes/vfx/folio/skills.gd")
const Party := preload("res://Pippi/scenes/vfx/folio/party.gd")
const Powers := preload("res://Pippi/scenes/vfx/folio/powers.gd")
const Expansion := preload("res://Pippi/scenes/vfx/folio/expansion.gd")
const Charts := preload("res://Pippi/scenes/vfx/folio/charts.gd")
const Dragon := preload("res://Pippi/scenes/vfx/folio/ember_dragon.gd")
const Flights := preload("res://Pippi/scenes/creature_visuals/performer/flights.gd")
const CAP := 12

# Local to the 1.25x battle rig. Only self-casts use these anchors. The
# disc turns at the same hub as the pen. The small readouts stay beside
# the shoulder, where neither hand can cover their numbers.
const MARKS := {
	"spun_out_mod": Flights.SPINNER,
	"number_one": Vector2(-100, -195),
	"count_in": Vector2(-102, -202),
	"hit_sound": Vector2(-92, -184),
	"grip_tape": Vector2(-81, -164),
}
const SEQUENCES := [
	"strike_pippi combo jump repeat_slider high_ar stream opener full_screen_jump ending_spike farm_pp finger_switch pen_pry combo_x2 side_to_side aim_lock overaim map_bounty fingerlock wait_for_approach hard_rock_mod flashlight_mod touch_device_mod daidai_genome ooparts the_big_black yomi_yori stream_attack",
	"defend_pippi hand_speed warmup speed_change replay miss stack box_select pen_defense flow bonus_pp low_ar break_section delete_beatmap bookmark doubletap ez_power song_select add_to_collection salvage_combo skip_intro camp_overtime hit_three_hundred cycle_hit save_me double_time_mod relax_mod auto_mod furioso_melodia community_rhythm_game cinema_mod no_fail_mod score_v2_mod disco_prince my_love sidetracked_day tsukinami the_unforgiving",
	"host_rotate spectate mutual multiplayer tag_co_op ready collab",
	"burning_heart burst bp_fifty slash_alt rest_slider key_sequence backhand_flick supporter combo_break ai_no_sukima autopilot_mod composure easy_mod half_time_mod hidden_mod mod_form nightcore_mod number_one perfect_mod pp_rework see_you_next_time spun_out_mod sudden_death_mod freedom_dive blue_zenith galaxy_collapse harumachi_clover vibro",
	"snap_stop accelerando off_beat follow_points double_note cross_screen kiai_time slider_tick pen_lift grip_tape count_in tempo_brake hit_window guide_ring new_combo reupload chord_snap slider_tail sight_read practice_loop offset_shift score_push map_editor hit_sound muscle_memory",
	"new_beginnings circles kyu_kurarin quaver padoru tear_rain tower_of_heaven ange_du_blanc_pur down a_fool_moon_night cant_defeat_airman lionheart first_storm kyouran_hey_kids no_title mou_ii_kai heat_abnormal everything_will_freeze true_dj_mag genryuu_kaiko rule_cut uta ascension_to_heaven bassdrop_freaks gumbarlzo mmmmmmm image_material sound_chimera capriccio_in_blue through_the_fire_and_flames operation_zenithfall yuuaku_no_inori",
]
const HERO := ["operation_zenithfall", "through_the_fire_and_flames", "yuuaku_no_inori", "sound_chimera", "yomi_yori", "the_big_black", "auto_mod", "ooparts", "furioso_melodia", "freedom_dive",
	"harumachi_clover", "vibro", "galaxy_collapse", "blue_zenith", "the_unforgiving", "tsukinami", "kiai_time"]
const QUICK := ["circles", "new_beginnings", "uta", "heat_abnormal", "mmmmmmm", "quaver", "strike_pippi", "defend_pippi", "combo", "opener", "jump", "hand_speed", "warmup",
	"stream_attack", "stream", "slider_tick", "follow_points", "pen_lift", "double_note", "finger_switch"]
class Impression extends Node2D:
	var painter: RefCounted
	var src: Vector2
	var group := -1
	var key: String
	var start: Vector2
	var at: Vector2
	var index: int
	var flags: int
	var age := 0.0
	var life: float
	var rate: float
	var volume := 1.0
	var fading := false

	func _draw() -> void:
		if painter != null:
			painter.call("paint", key, clampf(age / life, 0.0, 1.0), src, index, flags)

var _pool: Array[Impression] = []
var _brushes := [Attacks, Skills, Party, Powers, Expansion, Charts]
var _set: Dictionary[String, int] = {}
var _live: Array[Impression] = []

func _ready() -> void:
	for group in SEQUENCES.size():
		for key in SEQUENCES[group].split(" "):
			assert(not _set.has(key), "duplicate folio: " + key)
			_set[key] = group
	_set["song_change"] = 1
	set_process(false)

func duration(key: String) -> float:
	if key in HERO:
		return 0.93
	if key in QUICK:
		return 0.51
	return [0.63, 0.71, 0.78, 0.79, 0.66, 0.69][_set.get(key, 0)]

func begin_fire(start: Vector2, center: Vector2, body: Node, audio_bus: StringName) -> Node2D:
	var flight := Dragon.new()
	flight.audio_bus = audio_bus
	add_child(flight)
	flight.start(to_local(start), to_local(center), body, float(get_meta(&"pippi_motion_rate", 1.0)))
	return flight

func inscribe(key: String, start: Vector2, at: Vector2, index: int, flags: int) -> void:
	if not _set.has(key):
		return
	# Allocate at most CAP canvases for the entire room. The tail opacity is local to its canvas.
	var item: Impression
	if _live.size() >= CAP:
		item = _live.pop_front()
	elif not _pool.is_empty():
		item = _pool.pop_back()
	else:
		item = Impression.new()
		add_child(item)
	move_child(item, -1)
	item.show()
	item.age = 0.0
	item.fading = false
	item.volume = 1.0
	if item.group != _set[key]:
		item.group = _set[key]
		item.painter = _brushes[item.group].new(item)
	item.key = key
	if show_behind_parent:
		item.start = to_local(start)
		item.at = MARKS.get(key, to_local(at))
	else:
		item.start = start
		item.at = at
	item.index = index
	item.flags = flags
	item.life = duration(key) * (0.6 if flags & 1024 else 1.0)
	item.rate = clampf(float(get_meta(&"pippi_motion_rate", 1.0)), 0.5, 3.0)
	# Successive impacts retire their own tail without cutting away a neighbouring target.
	for prev in _live:
		# A triggered reaction may sit above the main cast without erasing it.
		if flags & 1024 and not (prev.flags & 1024): continue
		if prev.at.distance_squared_to(at) < 90.0 * 90.0:
			prev.fading = true
		elif prev.start.distance_squared_to(start) < 32.0 * 32.0 and prev.key != key:
			prev.fading = true
	_live.append(item)
	set_process(true)
	_place(item)

func _process(delta: float) -> void:
	for i in range(_live.size() - 1, -1, -1):
		var item := _live[i]
		item.age += delta * item.rate
		if item.fading:
			item.volume = maxf(0.0, item.volume - 8.0 * delta * item.rate)
		if item.age >= item.life or item.volume <= 0.0:
			item.hide()
			_live.remove_at(i)
			_pool.append(item)
		else:
			_place(item)
	set_process(not _live.is_empty())

func _place(item: Impression) -> void:
	var small := bool(item.flags & 1024)
	var s := 0.64 if small else 1.0
	if show_behind_parent:
		s *= 0.65 if MARKS.has(item.key) else 0.80
		item.position = item.at
		item.src = (item.start - item.at) / s
	else:
		item.position = to_local(item.at)
		item.src = (to_local(item.start) - item.position) / s
	item.scale = Vector2.ONE * s
	var t := item.age / item.life
	var volume := item.volume * (1.0 - smoothstep(0.78, 1.0, t))
	if item.group != 4 and item.group != 2:
		volume *= 0.89  # Leave room for the actor's existing brush and particle layers.
	item.modulate = Color(1.0, 1.0, 1.0, volume)
	item.queue_redraw()

# Exact same drawing code as a live beat; only the clock is stepped for inspectors.
func sample(key: String, start: Vector2, at: Vector2, index: int, flags: int, t: float) -> void:
	for old in _live:
		old.hide()
		_pool.append(old)
	_live.clear()
	inscribe(key, start, at, index, flags)
	set_process(false)
	if not _live.is_empty():
		_live[0].age = t * _live[0].life
		_place(_live[0])
