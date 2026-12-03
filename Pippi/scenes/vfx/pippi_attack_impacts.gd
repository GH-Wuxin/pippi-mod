extends RefCounted

const Paint := preload("res://Pippi/scenes/vfx/pippi_deck_particles.gd")
const Path := Paint.Path
const Style := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd").Style
const Special := preload("res://Pippi/scenes/vfx/pippi_attack_painting.gd").Signature


static func land(front: Paint, back: Paint, kind: int, point: Vector2, feet: Vector2,
		beat: int, phase: int, ordinal: int) -> void:
	var p := front.to_local(point)
	var behind := back.to_local(point)
	var ground := back.to_local(feet)
	var alternate := -1.0 if ordinal % 2 else 1.0
	match kind:
		Style.STRIKE:
			front.play(&"StrikePippi", Path.CUT, p + Vector2(-22, 12), p + Vector2(32, -16),
				Vector2(155, 119), 0.34).scatter(&"WarmFragment", 3)
		Style.COMBO:
			front.play(&"Combo", Path.CUT, p + Vector2(-37, 17), p + Vector2(13, -7), Vector2(167, 114), 0.34)
			front.play(&"PowerGlint", Path.IMPACT, p + Vector2(27, -17), p + Vector2(35, -22),
				Vector2(70, 70), 0.24, 0.3, 0.075)
		Style.JUMP:
			front.play(&"Jump", Path.SKIM, p + Vector2(-43, 35), p + Vector2(29, -51), Vector2(170, 164), 0.38)
			back.play(&"DustLick", Path.IMPACT, ground, ground + Vector2(0, -11), Vector2(182, 46), 0.44).opacity = 0.57
		Style.FULL_SCREEN_JUMP:
			var direction := 1.0 if beat % 2 == 0 else -1.0
			var landing := front.play(&"FullScreenJump", Path.CUT, p - Vector2(direction * 50, 27), p + Vector2(direction * 8, 9),
				Vector2(198, 127), 0.37, 0.19 * direction)
			landing.mirror = direction < 0.0
			landing.scatter(&"PinkPetal", 4)
			back.play(&"GroundFracture", Path.IMPACT, ground, ground, Vector2(180, 61), 0.50)
		Style.REPEAT_SLIDER:
			var turn := front.play(&"RepeatSlider", Path.SKIM, p + Vector2(-8, -22), p + Vector2(12, 28),
				Vector2(139, 106), 0.30)
			turn.mirror = beat % 2 != 0
			back.play(&"TouchDeviceMod", Path.IMPACT, behind, behind, Vector2(142, 117), 0.28).opacity = 0.55
		Style.RAPID:
			var offset := Vector2(8 * (ordinal % 3 - 1), alternate * 14)
			front.play(&"Stream", Path.CUT, p + offset - Vector2(36, 0), p + offset + Vector2(36, 0),
				Vector2(145, 68), 0.235, alternate * 0.32)
		Special.STREAM:
			var offset := Vector2(0, alternate * 12)
			front.play(&"StreamAttack", Path.CUT, p + offset - Vector2(32, 0), p + offset + Vector2(19, 0),
				Vector2(136, 78), 0.24, alternate * 0.18).scatter(&"ColdFragment", 2)
		Style.FINGER_SWITCH:
			var flick := front.play(&"FingerSwitch", Path.CUT, p + Vector2(-24, 0), p + Vector2(19, alternate * 18),
				Vector2(126, 86), 0.245, alternate * 0.35)
			flick.mirror = alternate < 0
		Style.FINGERLOCK:
			for side in [-1.0, 1.0]:
				var arc := front.play(&"Fingerlock", Path.GATHER, p + Vector2(38 * side, 0), p,
					Vector2(99, 116), 0.37, side * 1.15)
				arc.mirror = side < 0
		Style.HIGH_AR:
			var size := 204.0 if phase > 0 else 158.0
			front.play(&"HighAr", Path.CUT, p - Vector2(48, 0), p + Vector2(12, 0), Vector2(size, 92), 0.31)
			back.play(&"WaitForApproach", Path.GATHER, behind, behind, Vector2.ONE * size, 0.24)
		Special.APPROACH:
			var diameter := 147.0 + 23.0 * clampi(phase, 0, 3)
			back.play(&"WaitForApproach", Path.IMPACT, behind, behind, Vector2.ONE * diameter, 0.42)
			front.play(&"PowerGlint", Path.IMPACT, p, p, Vector2(99, 88), 0.31).scatter(&"WarmFragment", 2 + phase)
		Style.OPENER:
			front.play(&"Opener", Path.CUT, p + Vector2(20, -23), p + Vector2(-19, 15), Vector2(142, 155), 0.34)
			if phase > 0:
				front.play(&"TurnStar", Path.RISE, p, p + Vector2(12, -60), Vector2(61, 61), 0.39, 0.0, 0.08)
		Style.ENDING_SPIKE:
			front.play(&"EndingSpike", Path.IMPACT, p + Vector2(-12, -27), p + Vector2(14, 28),
				Vector2(240, 234), 0.45).scatter(&"BloodShard", 9)
			back.play(&"GroundFracture", Path.IMPACT, ground, ground, Vector2(317, 75), 0.60, 0.0, 0.04)
		Style.FARM_PP:
			front.play(&"FarmPp", Path.CUT, p - Vector2(18, 0), p + Vector2(30, -10), Vector2(181, 121), 0.39).scatter(&"WarmFragment", 5)
		Style.COMBO_X2:
			if phase == 0:
				front.play(&"Combo", Path.CUT, p - Vector2(25, 0), p + Vector2(10, -12), Vector2(161, 105), 0.28)
			else:
				front.play(&"ComboX2", Path.IMPACT, p - Vector2(26, 0), p + Vector2(22, 0), Vector2(199, 137), 0.37)
				back.play(&"VioletPulse", Path.ORBIT, behind, behind, Vector2(179, 119), 0.41)
		Style.SIDE_TO_SIDE:
			var cut := front.play(&"SideToSide", Path.SKIM, p - Vector2(42 * alternate, 0), p + Vector2(36 * alternate, 0),
				Vector2(191, 111), 0.35, -0.32 * alternate)
			cut.mirror = alternate < 0
		Style.HARD_ROCK:
			back.play(&"HardRockMod", Path.IMPACT, behind, behind + Vector2(0, -12), Vector2(261, 206), 0.48)
			front.play(&"AmberWake", Path.CUT, p - Vector2(32, 62), p + Vector2(11, 24), Vector2(197, 79), 0.34, 1.12)
			front.play(&"GroundFracture", Path.IMPACT, front.to_local(feet), front.to_local(feet),
				Vector2(221, 64), 0.51).scatter(&"BloodShard", 9)
		Style.OVERAIM, Style.OVERAIM_BOUNCE:
			front.play(&"Overaim", Path.CUT, p - Vector2(49, 0), p + Vector2(64, -11),
				Vector2(210, 106), 0.29, -0.12).scatter(&"PinkPetal", 3)
		Style.PEN_PRY:
			var plate := front.play(&"PenPry", Path.IMPACT, p, p + Vector2(12, 19), Vector2(164, 156), 0.35)
			plate.scatter(&"ColdFragment", 8)
			for side in [-1.0, 1.0]:
				var chip := front.play(&"Frost", Path.FALL, p, p + Vector2(side * 67, 43), Vector2(33, 48), 0.39, 0.2, 0.064)
				chip.mirror = side < 0
		Style.MAP_BOUNTY:
			front.play(&"MapBounty", Path.GATHER, p + Vector2(-19, -22), p,
				Vector2(143, 125), 0.36, -0.2).scatter(&"WarmFragment", 5)
		Style.DAIDAI_GENOME:
			front.play(&"DaidaiGenome", Path.SKIM, p + Vector2(-24, 20), p + Vector2(14, -24),
				Vector2(203, 175), 0.45, -0.7).scatter(&"WarmFragment", 5)
		Special.YOMI:
			back.play(&"DustLick", Path.RISE, ground, behind - Vector2(0, 27), Vector2(257, 187), 0.55)
			front.play(&"YomiYori", Path.CUT, p + Vector2(-29, 29), p + Vector2(37, -41),
				Vector2(266, 251), 0.41).scatter(&"VioletFragment", 7)
			front.play(&"DirectionSpark", Path.CUT, p, p, Vector2(252, 51), 0.22, -0.76, 0.064)
		Special.FLASHLIGHT:
			front.play(&"PowerGlint", Path.IMPACT, p, p, Vector2(84, 70), 0.21, alternate * 0.4)
		Style.TOUCH:
			front.play(&"TouchDeviceMod", Path.IMPACT, p, p, Vector2(128, 102), 0.33, -0.21)
