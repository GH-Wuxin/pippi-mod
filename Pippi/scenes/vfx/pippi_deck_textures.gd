extends RefCounted

# ImageGen sprite sheets, packed left to right and top to bottom.
const ART := "res://Pippi/images/vfx/deck/"
const FITTINGS := preload(ART + "performance.png")
const STAGE_DETAILS := preload(ART + "stage_details.png")
const STAGE_REGIONS := {
	&"FilmReel": Rect2(28, 43, 269, 235),
	&"Meter": Rect2(337, 75, 276, 159),
	&"Needle": Rect2(661, 119, 269, 76),
	&"PaperCharm": Rect2(968, 15, 264, 288),
	&"Frost": Rect2(43, 339, 215, 251),
	&"Cape": Rect2(303, 346, 340, 237),
	&"Tea": Rect2(688, 385, 210, 168),
	&"Blossom": Rect2(1029, 371, 172, 182),
	&"Ribbon": Rect2(35, 631, 239, 269),
	&"Lens": Rect2(350, 654, 242, 230),
	&"Case": Rect2(649, 644, 282, 250),
	&"BrokenHeart": Rect2(985, 663, 245, 226),
	&"AmberWake": Rect2(9, 966, 303, 235),
	&"IceFan": Rect2(322, 933, 296, 309),
	&"RoseMist": Rect2(646, 935, 286, 299),
	&"GoldDust": Rect2(949, 937, 312, 293),
}
const DETAILS := {
	&"WristBand": Rect2(43, 110, 252, 118),
	&"Stud": Rect2(386, 84, 168, 173),
	&"GoldSeal": Rect2(641, 94, 281, 153),
	&"GoldSplinters": Rect2(998, 66, 202, 187),
	&"KeyZ": Rect2(51, 372, 226, 207),
	&"KeyX": Rect2(364, 370, 226, 207),
	&"Switch": Rect2(676, 359, 210, 227),
	&"HeartPin": Rect2(985, 379, 220, 202),
	&"Wallet": Rect2(38, 668, 259, 237),
	&"Ticket": Rect2(353, 689, 244, 187),
	&"Keeper": Rect2(672, 663, 205, 245),
	&"Clover": Rect2(985, 665, 226, 239),
	&"Leaf": Rect2(54, 1010, 214, 193),
	&"Sapphire": Rect2(394, 976, 146, 241),
	&"Wing": Rect2(653, 1001, 247, 194),
	&"Switches": Rect2(961, 994, 259, 210),
}
const SHEETS := [
	preload(ART + "attack_contact.png"),
	preload(ART + "attack_special.png"),
	preload(ART + "skill_guard.png"),
	preload(ART + "skill_select.png"),
	preload(ART + "skill_chart.png"),
	preload(ART + "power_wear.png"),
	preload(ART + "power_chart.png"),
	preload(ART + "combat_props.png"),
]
const GRID := [4, 4, 4, 4, 4, 4, 4, 3]
const REGIONS := {
	&"StrikePippi": Vector2i(0, 0),
	&"Combo": Vector2i(0, 1),
	&"Jump": Vector2i(0, 2),
	&"FullScreenJump": Vector2i(0, 3),
	&"RepeatSlider": Vector2i(0, 4),
	&"Stream": Vector2i(0, 5),
	&"StreamAttack": Vector2i(0, 6),
	&"Opener": Vector2i(0, 7),
	&"HighAr": Vector2i(0, 8),
	&"EndingSpike": Vector2i(0, 9),
	&"FarmPp": Vector2i(0, 10),
	&"ComboX2": Vector2i(0, 11),
	&"SideToSide": Vector2i(0, 12),
	&"AimLock": Vector2i(0, 13),
	&"Fingerlock": Vector2i(0, 14),
	&"FingerSwitch": Vector2i(0, 15),
	&"DaidaiGenome": Vector2i(1, 0),
	&"TheBigBlack": Vector2i(1, 1),
	&"YomiYori": Vector2i(1, 2),
	&"FlashlightMod": Vector2i(1, 3),
	&"HardRockMod": Vector2i(1, 4),
	&"TouchDeviceMod": Vector2i(1, 5),
	&"MapBounty": Vector2i(1, 6),
	&"Overaim": Vector2i(1, 7),
	&"PenPry": Vector2i(1, 8),
	&"WaitForApproach": Vector2i(1, 9),
	&"GroundFracture": Vector2i(1, 10),
	&"SpeedWake": Vector2i(1, 11),
	&"DirectionSpark": Vector2i(1, 12),
	&"LightFan": Vector2i(1, 13),
	&"GlassChip": Vector2i(1, 14),
	&"DustLick": Vector2i(1, 15),
	&"DefendPippi": Vector2i(2, 0),
	&"HandSpeed": Vector2i(2, 1),
	&"Warmup": Vector2i(2, 2),
	&"SpeedChange": Vector2i(2, 3),
	&"Replay": Vector2i(2, 4),
	&"Miss": Vector2i(2, 5),
	&"Stack": Vector2i(2, 6),
	&"BoxSelect": Vector2i(2, 7),
	&"PenDefense": Vector2i(2, 8),
	&"Flow": Vector2i(2, 9),
	&"BonusPp": Vector2i(2, 10),
	&"LowAr": Vector2i(2, 11),
	&"BreakSection": Vector2i(2, 12),
	&"DeleteBeatmap": Vector2i(2, 13),
	&"WaterChip": Vector2i(2, 14),
	&"Steam": Vector2i(2, 15),
	&"Bookmark": Vector2i(3, 0),
	&"Doubletap": Vector2i(3, 1),
	&"EzPower": Vector2i(3, 2),
	&"SongSelect": Vector2i(3, 3),
	&"AddToCollection": Vector2i(3, 4),
	&"SalvageCombo": Vector2i(3, 5),
	&"SkipIntro": Vector2i(3, 6),
	&"CampOvertime": Vector2i(3, 7),
	&"HitThreeHundred": Vector2i(3, 8),
	&"CycleHit": Vector2i(3, 9),
	&"SaveMe": Vector2i(3, 10),
	&"DoubleTimeMod": Vector2i(3, 11),
	&"RelaxMod": Vector2i(3, 12),
	&"AutoMod": Vector2i(3, 13),
	&"FuriosoMelodia": Vector2i(3, 14),
	&"CommunityRhythmGame": Vector2i(3, 15),
	&"CinemaMod": Vector2i(4, 0),
	&"NoFailMod": Vector2i(4, 1),
	&"ScoreV2Mod": Vector2i(4, 2),
	&"DiscoPrince": Vector2i(4, 3),
	&"MyLove": Vector2i(4, 4),
	&"SidetrackedDay": Vector2i(4, 5),
	&"Tsukinami": Vector2i(4, 6),
	&"TheUnforgiving": Vector2i(4, 7),
	&"ColdHeal": Vector2i(4, 8),
	&"BrokenCard": Vector2i(4, 9),
	&"RetrievalCard": Vector2i(4, 10),
	&"TurnStar": Vector2i(4, 11),
	&"Breath": Vector2i(4, 12),
	&"WarmFragment": Vector2i(4, 13),
	&"ColdFragment": Vector2i(4, 14),
	&"VioletFragment": Vector2i(4, 15),
	&"BurningHeart": Vector2i(5, 0),
	&"Burst": Vector2i(5, 1),
	&"BpFifty": Vector2i(5, 2),
	&"SlashAlt": Vector2i(5, 3),
	&"RestSlider": Vector2i(5, 4),
	&"KeySequence": Vector2i(5, 5),
	&"BackhandFlick": Vector2i(5, 6),
	&"Supporter": Vector2i(5, 7),
	&"ComboBreak": Vector2i(5, 8),
	&"AiNoSukima": Vector2i(5, 9),
	&"AutopilotMod": Vector2i(5, 10),
	&"Composure": Vector2i(5, 11),
	&"EasyMod": Vector2i(5, 12),
	&"HalfTimeMod": Vector2i(5, 13),
	&"HiddenMod": Vector2i(5, 14),
	&"ModForm": Vector2i(5, 15),
	&"NightcoreMod": Vector2i(6, 0),
	&"NumberOne": Vector2i(6, 1),
	&"PerfectMod": Vector2i(6, 2),
	&"PpRework": Vector2i(6, 3),
	&"SeeYouNextTime": Vector2i(6, 4),
	&"SpunOutMod": Vector2i(6, 5),
	&"SuddenDeathMod": Vector2i(6, 6),
	&"FreedomDive": Vector2i(6, 7),
	&"BlueZenith": Vector2i(6, 8),
	&"GalaxyCollapse": Vector2i(6, 9),
	&"HarumachiClover": Vector2i(6, 10),
	&"Vibro": Vector2i(6, 11),
	&"EchoCut": Vector2i(6, 12),
	&"VioletPulse": Vector2i(6, 13),
	&"PinkPetal": Vector2i(6, 14),
	&"PowerGlint": Vector2i(6, 15),
	&"TouchTablet": Vector2i(7, 0),
	&"CinemaSeat": Vector2i(7, 1),
	&"CampLog": Vector2i(7, 2),
	&"StrikeShards": Vector2i(7, 3),
	&"ApproachSnare": Vector2i(7, 4),
	&"StreamCut": Vector2i(7, 5),
	&"BloodShard": Vector2i(7, 6),
	&"ShallowLight": Vector2i(7, 7),
	&"EtchedCardFrame": Vector2i(7, 8),
}
static var _textures: Dictionary[StringName, AtlasTexture] = {}


static func region(key: StringName) -> AtlasTexture:
	if _textures.has(key):
		return _textures[key]
	if DETAILS.has(key) or STAGE_REGIONS.has(key):
		var detail := AtlasTexture.new()
		if DETAILS.has(key):
			detail.atlas = FITTINGS
			detail.region = DETAILS[key]
		else:
			detail.atlas = STAGE_DETAILS
			detail.region = STAGE_REGIONS[key]
		detail.filter_clip = true
		_textures[key] = detail
		return detail
	var index: Vector2i = REGIONS[key]
	var sheet: Texture2D = SHEETS[index.x]
	var grid: int = GRID[index.x]
	var cell := sheet.get_size() / float(grid)
	@warning_ignore("integer_division")
	var top_left := (Vector2(index.y % grid, index.y / grid) * cell).round()
	var bottom_right := (top_left + cell).round()
	var atlas := AtlasTexture.new()
	atlas.atlas = sheet
	atlas.region = Rect2(top_left + Vector2.ONE, bottom_right - top_left - Vector2(2, 2))
	atlas.filter_clip = true
	_textures[key] = atlas
	return atlas


static func stamp(canvas: Node2D, key: StringName, center: Vector2, size: Vector2,
		turn: float, opacity: float, flip := false, light := Color.WHITE) -> void:
	if opacity < 0.012 or size.x < 1.0 or size.y < 1.0:
		return
	var art := region(key)
	canvas.draw_set_transform(center, turn, Vector2(-1.0 if flip else 1.0, 1.0))
	canvas.draw_texture_rect(art, Rect2(-size * 0.5, size), false, Color(light, opacity))
	canvas.draw_set_transform(Vector2.ZERO)


static func stamp_aligned(canvas: Node2D, key: StringName, placement: Transform2D, size: Vector2, opacity: float) -> void:
	if opacity < 0.012:
		return
	canvas.draw_set_transform_matrix(placement)
	canvas.draw_texture_rect(region(key), Rect2(-size * 0.5, size), false, Color(1, 1, 1, opacity))
	canvas.draw_set_transform(Vector2.ZERO)
