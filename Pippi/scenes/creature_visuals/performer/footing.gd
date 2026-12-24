extends RefCounted
const Track=preload("res://Pippi/scenes/creature_visuals/performer/track.gd")
# Only these scores use steps from the full-body keys. Everything else
# gets the same planted soles all the way through play, hit and recovery.
const PEDAL_HEIGHT:=14.0
const MOBILE=[&"disco_prince",&"hit_three_hundred",&"miss",&"kyu_kurarin",
	&"full_screen_jump",&"side_to_side",&"yomi_yori",&"first_storm",&"kyouran_hey_kids",
	&"bassdrop_freaks",&"gumbarlzo",&"operation_zenithfall",&"freedom_dive",
	&"cinema_mod",&"camp_overtime",&"save_me"]
const QUIET=[&"spun_out_mod",&"break_section",&"pp_rework",&"galaxy_collapse",&"true_dj_mag",
	&"map_editor",&"box_select",&"sight_read",&"replay",&"bookmark",&"song_select",&"mod_form"]

static func plan(play,k:PackedFloat32Array):
	if play.id in MOBILE:return
	for i in 6:k[Track.BACK_FOOT+i]=Track.Poses.FEET.home[i]
	if play.id in QUIET:
		k[Track.X]*=.34
		k[Track.DROP]*=.42
	if play.id==&"slash_alt":
		# Drive each key from the ankle channel, then solve both knees.
		# One foot must always be on its pedal. Never slide along the floor.
		var tap:float=cos((play.tick-play.track.contact)*PI/8)
		var gain:float=smoothstep(7,17,play.tick)*(1-smoothstep(play.track.duration-21,play.track.duration-10,play.tick))
		# Put the base on the combat floor. Only the cap travels above it,
		# leaving the health bar clear of the pedal silhouette.
		k[Track.BACK_Y]=-gain*(PEDAL_HEIGHT+10*maxf(.0,-tap))
		k[Track.FRONT_Y]=-gain*(PEDAL_HEIGHT+10*maxf(.0,tap))
		k[Track.DROP]=k[Track.DROP]*(1.0-.38*gain)-PEDAL_HEIGHT*gain
		return
	if play.id!=&"jump":return
	# Tie take-off and landing to the same impact clock as the nib. Changing
	# playback speed cannot land early or create a second hop on recovery.
	var t:float=play.tick
	var u:=clampf((t-9.0)/17.0,0,1)
	var arc:=4.0*u*(1-u)
	var fold:=smoothstep(9,16,t)*(1.0-smoothstep(18,25.8,t))
	k[Track.DROP]-=arc*55.0
	k[Track.BACK_FOOT]-=fold*21
	k[Track.BACK_Y]=-arc*55.0-fold*29.0
	k[Track.BACK_ROLL]=fold*41.0
	k[Track.FRONT_FOOT]+=fold*17
	k[Track.FRONT_Y]=-arc*55.0-fold*14.0
	k[Track.FRONT_ROLL]=-fold*19.0
