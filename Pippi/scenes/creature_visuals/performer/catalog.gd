extends RefCounted
const Track=preload("res://Pippi/scenes/creature_visuals/performer/track.gd")
const Attacks=preload("res://Pippi/scenes/creature_visuals/performer/attacks.gd")
const Skills=preload("res://Pippi/scenes/creature_visuals/performer/skills.gd")
const Powers=preload("res://Pippi/scenes/creature_visuals/performer/powers.gd")
const Light=preload("res://Pippi/scenes/creature_visuals/performer/variations.gd")
const ALL=[Attacks.MOVES,Skills.MOVES,Powers.MOVES]
static var cache:Dictionary={}
static var light_cache:Dictionary={}

static func score(key:StringName,light:bool)->Track:
	if light and Light.MOVES.has(key):
		if not light_cache.has(key):light_cache[key]=Track.new(Light.MOVES[key])
		return light_cache[key]
	if cache.has(key):return cache[key]
	for book:Dictionary in ALL:
		if book.has(key):
			var track:=Track.new(book[key])
			cache[key]=track
			return track
	return null

# The same wind-up clock drives all three basic attack variants.
static var second:Track
static var third:Track
static func strike(variant:int)->Track:
	if variant==1:
		if second==null:
			second=Track.new([58,18,"target","heavy",[
				[5,"check","pull_in","guard_fist"],[9,"coil","upstroke","balance"],
				[12,"suspend","high_arc","outstretched"],[15,"push","mid_arc","tucked"],
				[18,"swing_finish","smash","tucked"],[22,"swing_finish","low_end","tucked"],
				[32,"pause","low_lift","guard_fist"],[42,"still","pull_in","balance"],[51,"ready","return"]]])
		return second
	if variant==2:
		if third==null:
			third=Track.new([58,18,"target","sweep",[
				[6,"check","across"],[11,"edge","wind_far"],[15,"coil","swipe"],
				[18,"push","flat_sweep"],[24,"swing_finish","arc_end"],[32,"finish_turn","turn_in"],
				[42,"still","across"],[50,"ready","return"]]])
		return third
	return score(&"strike_pippi",false)

static func attack(key:StringName)->bool:
	return Attacks.MOVES.has(key)
